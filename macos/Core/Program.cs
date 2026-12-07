using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using MemoLex.Core;
using MemoLex.Services;

internal static class Program
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }, MaxDepth = 32
    };
    private static readonly SemaphoreSlim Output = new(1, 1);

    private static async Task Main(string[] args)
    {
        Console.InputEncoding = Console.OutputEncoding = new UTF8Encoding(false);
        var resources = Environment.GetEnvironmentVariable("MEMOLEX_RESOURCES") ?? AppContext.BaseDirectory;
        var profile = Environment.GetEnvironmentVariable("MEMOLEX_PROFILE") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MemoLex");
        Directory.CreateDirectory(profile);
        using var service = new CoreService(resources, profile);
        if (args.Contains("--smoke-test"))
        {
            try { await Write(new { ok = true, result = await service.Handle("initialize", default, CancellationToken.None) }); }
            catch { await Write(new { ok = false }); Environment.ExitCode = 1; }
            return;
        }
        // Earlier versions' unpacked runtimes under DOTNET_BUNDLE_EXTRACT_BASE_DIR are removed once this one is up.
        BundleRuntimeCleanup.StartInBackground(TimeSpan.FromSeconds(20));
        var running = new ConcurrentDictionary<string, CancellationTokenSource>();
        var tasks = new ConcurrentDictionary<string, Task>();
        while (await Console.In.ReadLineAsync() is { } line)
        {
            if (line.Length > 2_000_000) continue;
            JsonDocument document;
            try { document = JsonDocument.Parse(line); } catch (JsonException) { continue; }
            using (document)
            {
                var root = document.RootElement;
                var id = Text(root, "id"); var method = Text(root, "method");
                if (id.Length is 0 or > 128 || method.Length is 0 or > 80) continue;
                var parameters = root.TryGetProperty("params", out var value) ? value.Clone() : default;
                if (method == "cancel")
                {
                    if (running.TryGetValue(Text(parameters, "id"), out var previous)) Cancel(previous);
                    continue;
                }
                if (method == "callback.result")
                {
                    if (Callbacks.TryRemove(Text(parameters, "id"), out var waiting))
                    {
                        if (parameters.TryGetProperty("error", out var failure) && failure.ValueKind == JsonValueKind.String)
                            waiting.TrySetException(new TranslationException(failure.GetString() ?? "基础离线引擎翻译失败，请重试。"));
                        else waiting.TrySetResult(parameters.TryGetProperty("result", out var answer) ? answer.Clone() : default);
                    }
                    continue;
                }
                var cancellation = new CancellationTokenSource(TimeSpan.FromMinutes(4));
                if (!running.TryAdd(id, cancellation)) { cancellation.Dispose(); continue; }
                var task = Run(id, method, parameters, cancellation);
                tasks[id] = task;
                _ = task.ContinueWith(completed => { tasks.TryRemove(id, out _); }, TaskScheduler.Default);
            }
        }
        foreach (var cancellation in running.Values) Cancel(cancellation);
        await Task.WhenAll(tasks.Values);

        async Task Run(string id, string method, JsonElement parameters, CancellationTokenSource cancellation)
        {
            try { await Write(new { id, result = await service.Handle(method, parameters, cancellation.Token) }); }
            catch (OperationCanceledException) { await Write(new { id, error = new { code = "cancelled", message = "操作已取消。" } }); }
            catch (Exception error)
            {
                var message = error is MaiMemoException or TranslationException or ExampleLookupException or ArgumentException or IOException or InvalidOperationException ? error.Message : "操作未完成，请重试。";
                var code = error switch
                {
                    MaiMemoException { StatusCode: HttpStatusCode.Unauthorized } => "unauthorized",
                    MaiMemoException { StatusCode: HttpStatusCode.Forbidden } => "permission_denied",
                    EmptyNotepadException => "empty_notepad",
                    _ => "operation_failed"
                };
                await Write(new { id, error = new { code, message, accountKey = Text(parameters, "accountKey") } });
            }
            finally { running.TryRemove(id, out _); cancellation.Dispose(); }
        }
    }
    private static readonly ConcurrentDictionary<string, TaskCompletionSource<JsonElement>> Callbacks = new();

    /// <summary>Asks the app (Swift) to do something only it can do, such as running the offline engine in a web view.</summary>
    internal static async Task<JsonElement> CallAppAsync(string method, object parameters, TimeSpan timeout, CancellationToken token)
    {
        var id = "cb-" + Guid.NewGuid().ToString("N");
        var waiting = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        Callbacks[id] = waiting;
        try
        {
            await Write(new { callback = id, method, @params = parameters });
            return await waiting.Task.WaitAsync(timeout, token);
        }
        catch (TimeoutException) { throw new TranslationException("基础离线引擎未能及时完成翻译，请重试。"); }
        finally { Callbacks.TryRemove(id, out _); }
    }

    /// <summary>A one-way notice for the app, such as model download progress.</summary>
    internal static Task Notify(string name, object payload) => Write(new { @event = name, payload });

    private static void Cancel(CancellationTokenSource source)
    {
        try { source.Cancel(); }
        catch (ObjectDisposedException) { /* The request completed concurrently. */ }
    }
    private static async Task Write(object value)
    {
        var line = JsonSerializer.Serialize(value, Json);
        await Output.WaitAsync();
        try { await Console.Out.WriteLineAsync(line); await Console.Out.FlushAsync(); }
        finally { Output.Release(); }
    }
    internal static string Text(JsonElement value, string name, string fallback = "") => value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var field) && field.ValueKind == JsonValueKind.String ? field.GetString() ?? fallback : fallback;
    internal static T Decode<T>(JsonElement value) => value.Deserialize<T>(Json) ?? throw new ArgumentException("数据不完整，请重新加载。");
}

internal sealed class CoreService : IDisposable
{
    private readonly string _profile;
    private readonly LocalDictionary _dictionary;
    private readonly RelatedWords _related;
    private readonly ChineseReverseSearch _chinese;
    private readonly MnemonicStore _notes;
    private readonly ContextSentenceStore _contextSentences;
    private readonly SpellingMistakeStore _spellingMistakes;
    private readonly MistakeBookStore _mistakeBook;
    private readonly RootAffixQuizProgressStore _quizProgress;
    private readonly UserConfusionStore _myConfusions;
    private readonly TokenStore _tokens = new();
    private readonly MaiMemoClient _api;
    private readonly ExampleSentenceClient _examples = new();
    private readonly TranslationClient _translation;
    private readonly OfflineModelStore _models;
    private TranslationApiConfig? _translationApi;
    private string _updateSource = "cnb";
    private readonly PronunciationClient _pronunciation = new();
    private readonly OnlineDictionaryClient _onlineDictionary;
    private readonly Lazy<Task> _ready;
    private readonly object _accountGate = new();
    private readonly ConcurrentDictionary<string, (DateTime Time, Vocabulary? Voc)> _vocCache = new(StringComparer.OrdinalIgnoreCase);

    internal CoreService(string resources, string profile)
    {
        _profile = profile;
        Environment.SetEnvironmentVariable("MEMOLEX_RESOURCES", resources);
        var data = Path.Combine(resources, "data");
        _dictionary = new(data);
        _related = new(_dictionary, data); _chinese = new(_dictionary, data);
        _related.AttachChineseSearch(_chinese);
        _notes = new(Path.Combine(profile, "mnemonics.user.json"), Path.Combine(data, "mnemonics.json"));
        _contextSentences = new(Path.Combine(profile, "context-sentences.json"));
        _spellingMistakes = new(Path.Combine(profile, "spelling-mistakes.json"));
        _mistakeBook = new(Path.Combine(profile, "mistake-book.json"));
        _quizProgress = new(Path.Combine(profile, "root-affix-quiz.json"));
        // 「我的形近词」: loading it pushes the pairs into WordConfusionBank before the first lookup.
        _myConfusions = new(Path.Combine(profile, "confusion-pairs.json"));
        _api = new(_tokens);
        _models = new(Path.Combine(data, "translation", "models"), Path.Combine(profile, "translation-models"), () => _updateSource);
        _translation = new(() => _translationApi, new AppOfflineEngine(_models));
        _onlineDictionary = new(_translation);
        _ready = new(async () =>
        {
            await _dictionary.LoadAsync();
            await Task.WhenAll(_related.LoadAsync(), _chinese.LoadAsync(), _notes.LoadAsync());
            // The handbook and 词族 menus then open without building the family index first.
            _ = Task.Run(_notes.WarmUpFamilies);
        });
    }
    internal async Task<object?> Handle(string method, JsonElement p, CancellationToken cancellation)
    {
        if (method == "account.set")
        {
            lock (_accountGate)
            {
                _tokens.Set(string.IsNullOrWhiteSpace(T(p, "token")) ? null : T(p, "token"));
                _api.ExpectedCredentialKey = _tokens.CredentialKey;
                _vocCache.Clear();
                return new { authenticated = _tokens.HasToken, accountKey = _tokens.CredentialKey };
            }
        }
        if (method == "login.inspect") return OfficialLoginProtocol.Parse(T(p, "url"), T(p, "content"), DateTimeOffset.UtcNow);
        if (method == "login.allowed") return new { allowed = OfficialLoginProtocol.AllowedNavigation(T(p, "url")), tokenDocument = OfficialLoginProtocol.IsTokenDocument(T(p, "url")), startUrl = OfficialLoginProtocol.StartUrl };
        if (method == "login.validate")
        {
            var temporary = new TokenStore(); temporary.Set(T(p, "token"));
            using var client = new MaiMemoClient(temporary);
            return await client.ResolveWordAsync("hello", cancellation) ?? throw new MaiMemoException("暂时无法确认登录信息。");
        }
        if (method == "account.validate")
        {
            using var validation = _api.BindNativeAccount(T(p, "accountKey"));
            return await _api.ResolveWordAsync("hello", cancellation) ?? throw new MaiMemoException("暂时无法确认登录信息。");
        }
        if (method == "translate")
        {
            var status = new Progress<string>(message => _ = Program.Notify("translation.status", new { message }));
            return await _translation.TranslateAsync(T(p, "text"), T(p, "direction", "en|zh-CN"), cancellation, status);
        }
        if (method == "translation.configure")
        {
            _translationApi = p.ValueKind == JsonValueKind.Object && p.TryGetProperty("config", out var config) ? TranslationApiConfig.Parse(config) : null;
            if (T(p, "updateSource") is { Length: > 0 } source) _updateSource = source;
            _translation.ResetOnlinePause(); _translation.ClearCache();
            return TranslationState();
        }
        if (method == "translation.state") return TranslationState();
        if (method == "translation.test")
        {
            var config = p.ValueKind == JsonValueKind.Object && p.TryGetProperty("config", out var draft) ? TranslationApiConfig.Parse(draft) : null;
            if (config == null) throw new ArgumentException("请先选择翻译服务。");
            return new { text = await _translation.TestAsync(config, cancellation) };
        }
        if (method == "translation.models.download")
        {
            if (T(p, "updateSource") is { Length: > 0 } source) _updateSource = source;
            var status = new Progress<string>(message => _ = Program.Notify("translation.models.status", new { message }));
            await _models.EnsureAsync(OfflineModels.ChineseToEnglish, status, cancellation);
            return TranslationState();
        }
        if (method == "translation.models.remove")
        {
            _models.Remove(OfflineModels.ChineseToEnglish);
            return TranslationState();
        }
        if (method == "examples.pronunciation")
            return new { audio = await _pronunciation.DownloadSentenceAsync(T(p, "text"), cancellation) };
        if (method == "pronunciation")
        {
            var accent = T(p, "accent") switch
            {
                "en-GB" => EnglishAccent.British,
                "en-US" => EnglishAccent.American,
                _ => throw new ArgumentException("请选择英音或美音。")
            };
            return new { audio = await _pronunciation.DownloadAsync(T(p, "word"), accent, cancellation) };
        }
        await _ready.Value.WaitAsync(cancellation);
        var authenticated = method.StartsWith("notepads.", StringComparison.Ordinal)
            || method.StartsWith("study.", StringComparison.Ordinal)
            || method is "notes.cloud" or "notes.publish" or "stubborn"
                or "contextSentences.cloud" or "contextSentences.publish" or "contextSentences.deleteCloud";
        var accountKey = _tokens.CredentialKey;
        using var scope = authenticated ? _api.BindNativeAccount(T(p, "accountKey")) : null;
        var word = T(p, "word").Trim();
        switch (method)
        {
            case "initialize": return new { version = typeof(CoreService).Assembly.GetName().Version?.ToString(3), wordCount = _dictionary.Count, localMnemonicCount = _notes.BundledCount, warning = _notes.LoadWarning, mnemonicTypes = MnemonicTypes.All, translationProvider = _translation.PreferredProvider, offlineModelBundled = _models.IsBundled(OfflineModels.EnglishToChinese) };
            case "dictionary.lookup":
            {
                word = ExampleText.ResolveLookupWord(word, candidate => _dictionary.Lookup(candidate) != null);
                var entry = _dictionary.Lookup(word);
                var testMeaning = entry == null ? "" : QuizMeaningSanitizer.Sanitize(entry.DisplayMeaning, entry.word, entry.exchange);
                if (entry != null) entry.translation = entry.DisplayMeaning;
                var spellingSuggestions = string.IsNullOrWhiteSpace(entry?.translation) ? _dictionary.SuggestSpellingCorrections(word, 5) : Array.Empty<string>();
                return new { entry, word, testMeaning, notes = DisplayNotes(word, _tokens.CredentialKey), suggestions = _dictionary.Suggest(word, 24), spellingSuggestions };
            }
            case "mnemonic.quickLookup":
                return _notes.QuickLookup(T(p, "form"), T(p, "meaning"), candidate => _dictionary.Lookup(candidate)?.DisplayMeaning);
            case "mnemonic.family":
                return _notes.FindMorphemeFamily(
                    T(p, "form"), T(p, "meaning"), T(p, "excludeWord"),
                    candidate => _dictionary.Lookup(candidate)?.DisplayMeaning,
                    Number(p, "limit", int.MaxValue, 1, int.MaxValue));
            case "mnemonic.guide":
                return new
                {
                    lessons = RootAffixGuide.Lessons,
                    text = RootAffixGuideText.ForClient(),
                    // familyCount covers every sense of the form; practice uses the entry's own sense.
                    entries = RootAffixGuide.Entries.Select(entry => new
                    {
                        entry,
                        extended = RootAffixGuide.IsExtended(entry),
                        familyCount = _notes.CountMorphemeFamily(entry.PrimaryKey, ""),
                        practiceCount = MorphemeGroupPractice.PracticeCount(_notes, entry, entry.Meaning),
                        practiceMeaning = entry.Meaning
                    }).ToArray()
                };
            case "confusion.state":
                return new
                {
                    text = UserConfusionText.ForClient(),
                    source = WordConfusionBank.PairSource(T(p, "a"), T(p, "b")),
                    added = _myConfusions.Contains(T(p, "a"), T(p, "b"))
                };
            case "confusion.text":
                return UserConfusionText.ForClient();
            case "confusion.list":
                return new
                {
                    text = UserConfusionText.ForClient(),
                    commonCount = WordConfusionBank.AllGroups.Count,
                    pairs = UserConfusionStore.SortByPriority(_myConfusions.All).Select(pair =>
                    {
                        var displays = ConfusionQuiz.BuildGroupMemberDisplays(pair, _dictionary);
                        var spansA = displays.Length > 0 ? displays[0].DiffSpans : [];
                        var spansB = displays.Length > 1 ? displays[1].DiffSpans : [];
                        return new
                        {
                            groupKey = pair.GroupKey,
                            a = pair.A, b = pair.B,
                            words = pair.MemberWords,
                            isMultiWord = pair.IsMultiWord,
                            members = displays.Select(d => new { word = d.Word, meaning = d.Meaning, weight = d.Weight, spans = d.DiffSpans }).ToArray(),
                            meaningA = _dictionary.Lookup(pair.A)?.DisplayMeaning ?? "",
                            meaningB = _dictionary.Lookup(pair.B)?.DisplayMeaning ?? "",
                            added = UserConfusionText.AddedOn(pair.Added),
                            addedAt = pair.Added.ToUnixTimeMilliseconds(),
                            wrongCount = pair.WrongCount,
                            rightCount = pair.RightCount,
                            weight = pair.EffectiveWeight,
                            isUntested = pair.IsUntested,
                            levelLabel = UserConfusionStore.LevelLabel(pair),
                            levelKey = UserConfusionStore.LevelKey(pair),
                            levelTip = UserConfusionStore.LevelTooltip(pair),
                            statsLabel = UserConfusionStore.StatsLabel(pair),
                            testedToday = pair.IsTestedToday(),
                            spansA,
                            spansB
                        };
                    })
                };
            case "confusion.add":
            {
                var rawA = T(p, "a").Trim();
                var rawB = T(p, "b").Trim();
                if (rawA.Length == 0 || rawB.Length == 0)
                    return new { ok = false, added = false, exists = false, a = rawA, b = rawB, error = "请输入两个需要对比区分的英文单词。" };
                if (rawA.Equals(rawB, StringComparison.OrdinalIgnoreCase))
                    return new { ok = false, added = false, exists = false, a = rawA, b = rawB, error = "两个单词不能相同，请输入不同的形近词。" };
                if (rawA.Length > 40 || rawB.Length > 40 || !rawA.Any(char.IsAsciiLetter) || !rawB.Any(char.IsAsciiLetter))
                    return new { ok = false, added = false, exists = false, a = rawA, b = rawB, error = "请输入有效的英文单词（最多 40 个字符）。" };
                var normA = _dictionary.Lookup(rawA)?.word ?? rawA;
                var normB = _dictionary.Lookup(rawB)?.word ?? rawB;
                if (_myConfusions.Contains(normA, normB))
                    return new { ok = false, added = false, exists = true, a = normA, b = normB, error = UserConfusionText.AlreadyExistsMessage(normA, normB) };
                var addedOk = _myConfusions.Add(normA, normB);
                return new { ok = addedOk, added = addedOk, exists = false, a = normA, b = normB, error = "" };
            }
            case "confusion.addGroup":
            {
                var rawWords = p.ValueKind == JsonValueKind.Object && p.TryGetProperty("words", out var arr) && arr.ValueKind == JsonValueKind.Array
                    ? arr.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => (e.GetString() ?? "").Trim()).Where(s => s.Length > 0).ToArray()
                    : Array.Empty<string>();
                if (rawWords.Any(w => w.Length > 40 || !w.Any(char.IsAsciiLetter)))
                    return new { ok = false, words = Array.Empty<string>(), error = "请输入有效的英文单词（最多 40 个字符）。" };
                var normalized = UserConfusionStore.NormalizeWords(rawWords.Select(w => _dictionary.Lookup(w)?.word ?? w));
                if (normalized.Length < 2)
                    return new { ok = false, words = normalized, error = "请至少添加 2 个不同的英文单词组成一组。" };
                if (_myConfusions.ContainsGroup(normalized))
                    return new { ok = false, words = normalized, error = UserConfusionText.AlreadyExistsGroupMessage(normalized) };
                var ok = _myConfusions.AddGroup(normalized, out var mergedWords, out var wasMerged);
                var msg = !ok ? "" : (wasMerged ? UserConfusionText.MergedGroupMessage(mergedWords) : UserConfusionText.AddedGroupMessage(mergedWords));
                return new { ok, words = mergedWords, merged = wasMerged, message = msg, error = ok ? "" : "添加失败，请重试。" };
            }
            case "confusion.updateGroup":
            {
                var oldKey = T(p, "groupKey");
                var rawWords = p.ValueKind == JsonValueKind.Object && p.TryGetProperty("words", out var arr) && arr.ValueKind == JsonValueKind.Array
                    ? arr.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => (e.GetString() ?? "").Trim()).Where(s => s.Length > 0).ToArray()
                    : Array.Empty<string>();
                if (rawWords.Any(w => w.Length > 40 || !w.Any(char.IsAsciiLetter)))
                    return new { ok = false, words = Array.Empty<string>(), error = "请输入有效的英文单词（最多 40 个字符）。" };
                var normalized = UserConfusionStore.NormalizeWords(rawWords.Select(w => _dictionary.Lookup(w)?.word ?? w));
                if (normalized.Length < 2)
                    return new { ok = false, words = normalized, error = "每组至少需要保留 2 个不同的英文单词。" };
                var ok = _myConfusions.UpdateGroup(oldKey, normalized, out var mergedWords, out var wasMerged);
                var msg = !ok ? "" : (wasMerged ? UserConfusionText.MergedGroupMessage(mergedWords) : UserConfusionText.UpdatedGroupMessage(mergedWords));
                return new { ok, words = mergedWords, merged = wasMerged, message = msg, error = ok ? "" : "未能更新此形近词组。" };
            }
            case "confusion.removeGroup":
            {
                var key = T(p, "groupKey");
                return new { removed = _myConfusions.RemoveGroup(key) };
            }
            case "confusion.toggleGroup":
            {
                var rawWords = p.ValueKind == JsonValueKind.Object && p.TryGetProperty("words", out var arr) && arr.ValueKind == JsonValueKind.Array
                    ? arr.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => (e.GetString() ?? "").Trim()).Where(s => s.Length > 0).ToArray()
                    : Array.Empty<string>();
                var normalized = UserConfusionStore.NormalizeWords(rawWords.Select(w => _dictionary.Lookup(w)?.word ?? w));
                var added = _myConfusions.ToggleGroup(normalized, out var mergedWords, out var wasMerged);
                var msg = added
                    ? (wasMerged ? UserConfusionText.MergedGroupMessage(mergedWords) : UserConfusionText.AddedGroupMessage(mergedWords))
                    : UserConfusionText.RemovedGroup(mergedWords);
                return new { added, words = mergedWords, merged = wasMerged, message = msg };
            }
            case "confusion.suggestSimilar":
            {
                var seedWords = p.ValueKind == JsonValueKind.Object && p.TryGetProperty("words", out var arr) && arr.ValueKind == JsonValueKind.Array
                    ? arr.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => (e.GetString() ?? "").Trim()).Where(s => s.Length > 0).ToArray()
                    : Array.Empty<string>();
                return await ConfusionQuiz.SuggestSimilarForGroupAsync(seedWords, _dictionary, _related, cancellationToken: cancellation);
            }
            case "confusion.preview":
            {
                var queryWord = T(p, "word").Trim();
                var found = queryWord.Length >= 2 ? _dictionary.Lookup(queryWord) : null;
                return new
                {
                    found = found != null && !string.IsNullOrWhiteSpace(found.DisplayMeaning),
                    word = found?.word ?? queryWord,
                    meaning = found?.DisplayMeaning ?? ""
                };
            }
            case "confusion.commonGroups":
                return ConfusionQuiz.BuildCommonGroupViews(_dictionary, _myConfusions);
            case "confusion.buildQuiz":
            {
                var quizScope = T(p, "scope", ConfusionQuizScope.Mine);
                var mode = ConfusionQuizMode.Normalize(T(p, "mode", ConfusionQuizMode.MeaningToWord));
                var limit = Number(p, "limit", 10, 0, 100);
                if (quizScope == "retry")
                {
                    var missed = new List<ConfusionQuizQuestion>();
                    if (p.ValueKind == JsonValueKind.Object && p.TryGetProperty("missed", out var missedEl) && missedEl.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var item in missedEl.EnumerateArray())
                        {
                            var ans = T(item, "answerWord");
                            if (string.IsNullOrWhiteSpace(ans)) continue;
                            var partners = item.TryGetProperty("sourcePartners", out var sp) && sp.ValueKind == JsonValueKind.Array
                                ? sp.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString() ?? "").Where(s => s.Length > 0).ToArray()
                                : Array.Empty<string>();
                            var inMine = (item.TryGetProperty("isInMyConfusions", out var mineEl) && mineEl.ValueKind == JsonValueKind.True)
                                || partners.Any(partner => _myConfusions.Contains(ans, partner));
                            missed.Add(new ConfusionQuizQuestion(
                                T(item, "id"), mode, ans, "", "", "", "", T(item, "groupAnchor"),
                                partners, [], [], "", inMine, Null(T(item, "groupKey"))));
                        }
                    }
                    return await ConfusionQuiz.BuildRetryAsync(missed, _dictionary, _related, _notes, _tokens.CredentialKey, _myConfusions, mode, Null(T(p, "title")), null, cancellation);
                }
                if (quizScope == ConfusionQuizScope.Group)
                {
                    var idx = Number(p, "groupIndex", -1, -1, WordConfusionBank.AllGroups.Count - 1);
                    if (idx < 0 || idx >= WordConfusionBank.AllGroups.Count) return null;
                    return await ConfusionQuiz.BuildGroupAsync(WordConfusionBank.AllGroups[idx], _dictionary, _related, _notes, _tokens.CredentialKey, _myConfusions, mode, limit, null, cancellation);
                }
                if (quizScope == ConfusionQuizScope.Common)
                {
                    IReadOnlyList<ConfusionGroup> groups = WordConfusionBank.AllGroups;
                    if (p.ValueKind == JsonValueKind.Object && p.TryGetProperty("groupIndexes", out var idxEl) && idxEl.ValueKind == JsonValueKind.Array)
                    {
                        var picked = idxEl.EnumerateArray()
                            .Where(e => e.ValueKind == JsonValueKind.Number && e.TryGetInt32(out _))
                            .Select(e => e.GetInt32())
                            .Where(i => i >= 0 && i < WordConfusionBank.AllGroups.Count)
                            .Distinct()
                            .Select(i => WordConfusionBank.AllGroups[i])
                            .ToArray();
                        if (picked.Length > 0) groups = picked;
                    }
                    return await ConfusionQuiz.BuildCommonAsync(groups, _dictionary, _related, _notes, _tokens.CredentialKey, _myConfusions, mode, limit, Null(T(p, "title")), null, cancellation);
                }
                // Default: scope == "mine"
                IReadOnlyList<UserConfusionPair> selectedPairs = _myConfusions.All;
                if (p.ValueKind == JsonValueKind.Object && p.TryGetProperty("groupKeys", out var keysEl) && keysEl.ValueKind == JsonValueKind.Array)
                {
                    var wantedKeys = keysEl.EnumerateArray()
                        .Where(e => e.ValueKind == JsonValueKind.String)
                        .Select(e => e.GetString() ?? "")
                        .Where(s => s.Length > 0)
                        .ToHashSet(StringComparer.Ordinal);
                    if (wantedKeys.Count > 0)
                        selectedPairs = selectedPairs.Where(pair => wantedKeys.Contains(pair.GroupKey)).ToArray();
                }
                else if (p.ValueKind == JsonValueKind.Object && p.TryGetProperty("pairs", out var pairsEl) && pairsEl.ValueKind == JsonValueKind.Array)
                {
                    var wanted = new List<(string A, string B)>();
                    foreach (var el in pairsEl.EnumerateArray())
                    {
                        var a = T(el, "a").Trim();
                        var b = T(el, "b").Trim();
                        if (a.Length > 0 && b.Length > 0) wanted.Add((a, b));
                    }
                    if (wanted.Count > 0)
                    {
                        selectedPairs = selectedPairs.Where(pair => wanted.Any(w =>
                            (pair.A.Equals(w.A, StringComparison.OrdinalIgnoreCase) && pair.B.Equals(w.B, StringComparison.OrdinalIgnoreCase))
                            || (pair.A.Equals(w.B, StringComparison.OrdinalIgnoreCase) && pair.B.Equals(w.A, StringComparison.OrdinalIgnoreCase)))).ToArray();
                    }
                }
                return await ConfusionQuiz.BuildMineAsync(selectedPairs, _dictionary, _related, _notes, _tokens.CredentialKey, mode, limit, cancellationToken: cancellation);
            }
            case "confusion.recordResult":
            {
                string[] ReadStringList(string prop) =>
                    p.ValueKind == JsonValueKind.Object && p.TryGetProperty(prop, out var arr) && arr.ValueKind == JsonValueKind.Array
                        ? arr.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString() ?? "").Where(s => s.Length > 0).ToArray()
                        : Array.Empty<string>();
                var partners = ReadStringList("partners");
                var missedWords = ReadStringList("missedWords");
                var masteredStepWords = ReadStringList("masteredStepWords");
                var correct = p.ValueKind == JsonValueKind.Object && p.TryGetProperty("correct", out var okEl) && okEl.ValueKind == JsonValueKind.True;
                return new
                {
                    updated = _myConfusions.RecordWordResult(
                        T(p, "word"),
                        partners,
                        correct,
                        Null(T(p, "wrongChoice")),
                        Null(T(p, "groupKey")),
                        missedWords.Length > 0 ? missedWords : null,
                        masteredStepWords.Length > 0 ? masteredStepWords : null)
                };
            }
            case "confusion.remove":
                return new { removed = _myConfusions.Remove(T(p, "a"), T(p, "b")) };
            case "confusion.clear":
                return new { removed = _myConfusions.Clear() };
            case "dashboard.summary":
            {
                var historyList = new List<SearchHistoryStatEntry>();
                if (p.ValueKind == JsonValueKind.Object && p.TryGetProperty("history", out var histEl) && histEl.ValueKind == JsonValueKind.Array)
                {
                    foreach (var h in histEl.EnumerateArray())
                    {
                        var w = T(h, "word").Trim();
                        if (w.Length == 0) continue;
                        var cnt = Number(h, "count", 1, 1, 100000);
                        DateTimeOffset? searched = null;
                        if (h.TryGetProperty("timestamp", out var tsEl) && tsEl.ValueKind == JsonValueKind.Number && tsEl.TryGetDouble(out var sec))
                            searched = DateTimeOffset.FromUnixTimeSeconds((long)sec);
                        else if (DateTimeOffset.TryParse(T(h, "date"), out var parsedDate))
                            searched = parsedDate;
                        var disp = T(h, "displayTime");
                        if (disp.Length == 0 && searched is { } dt) disp = dt.ToLocalTime().ToString("MM/dd HH:mm");
                        historyList.Add(new SearchHistoryStatEntry(w, cnt, searched, disp));
                    }
                }
                var flashMastered = Number(p, "flashcardMastered", 0, 0, 100000);
                var stubbornTotal = Number(p, "stubbornTotal", 0, 0, 100000);
                var validSentenceIds = _contextSentences.List(null, accountKey)
                    .Select(s => s.Id)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                var contextQuizProgress = ContextQuizProgressStore.Load(_profile, accountKey, validSentenceIds);
                return LearningStats.Build(
                    historyList,
                    _mistakeBook,
                    _myConfusions,
                    _contextSentences,
                    contextQuizProgress,
                    _spellingMistakes,
                    _notes,
                    _quizProgress.Load(),
                    accountKey,
                    flashMastered,
                    stubbornTotal);
            }
            case "localData.export":
            {
                // The zip travels as base64, so the app writes it where the save panel says.
                var bytes = LocalDataArchive.Export(LocalDataParts(), out var exported);
                return new
                {
                    data = bytes == null ? "" : Convert.ToBase64String(bytes),
                    fileName = LocalDataText.BackupFileName(DateTime.Now),
                    message = LocalDataText.Exported(exported, "{file}")
                };
            }
            case "localData.import":
                try
                {
                    var result = LocalDataArchive.Import(Convert.FromBase64String(T(p, "data")), LocalDataParts());
                    return new { ok = true, message = LocalDataText.Imported(result.Imported) };
                }
                catch (Exception error) when (error is LocalDataImportException or FormatException)
                {
                    return new { ok = false, message = error is LocalDataImportException ? error.Message : LocalDataText.ImportNotBackup };
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    return new { ok = false, message = LocalDataText.Failed(error.Message) };
                }
            case "confusion.toggle":
                return new { added = _myConfusions.Toggle(T(p, "a"), T(p, "b")) };
            case "mnemonic.guideWord":
            {
                // A word typed in the handbook search lists the blocks of its own breakdown first.
                var guideWord = T(p, "word").Trim();
                var match = _notes.HandbookEntriesForWord(guideWord);
                return new
                {
                    word = guideWord,
                    header = match is { } m ? RootAffixGuideText.WordMatch(guideWord, m.Formula, m.Entries.Count) : "",
                    entryIds = match?.Entries.Select(e => e.Id).ToArray() ?? []
                };
            }
            case "mnemonic.guideFor":
            {
                var guideEntry = _notes.HandbookEntryFor(T(p, "form"), T(p, "role"), T(p, "meaning"));
                return new
                {
                    entry = guideEntry,
                    familyCount = _notes.CountMorphemeFamily(guideEntry.PrimaryKey, ""),
                    practiceCount = _notes.CountMorphemeFamily(guideEntry.PrimaryKey, T(p, "meaning")),
                    practiceMeaning = T(p, "meaning")
                };
            }
            case "mnemonic.guideQuiz":
                if (T(p, "scope") == "mistakes")
                    return RootAffixGuide.BuildMistakeQuiz(_mistakeBook.List(MistakeBookStore.CategoryMorpheme), Number(p, "count", 8, 0, 1000));
                return RootAffixGuide.BuildStarterQuiz(
                    T(p, "scope", "starter"),
                    T(p, "scope") == "mistakes" ? Number(p, "count", 8, 0, 1000) : Number(p, "count", 8, 4, 12),
                    null,
                    RootAffixGuide.MistakeEntryIds(_mistakeBook.List(MistakeBookStore.CategoryMorpheme).Where(i => !i.IsReviewedToday())));
            case "mnemonic.guideEntry":
                return RootAffixGuide.FindById(T(p, "id"));
            case "mistakes.groupQuiz":
            {
                var picked = p.TryGetProperty("words", out var wordList) && wordList.ValueKind == JsonValueKind.Array
                    ? wordList.EnumerateArray().Select(e => e.GetString() ?? "").ToHashSet(StringComparer.OrdinalIgnoreCase)
                    : null;
                var limit = Number(p, "count", 10, 0, 1000);
                var filtered = _mistakeBook.List(MistakeBookStore.CategoryGroup).Where(i => picked == null || picked.Contains(i.Word));
                var items = MistakeBookStore.PickPriorityItems(filtered, limit, excludeReviewedToday: true);
                return items.Count == 0
                    ? null
                    : MorphemeGroupPractice.BuildMistakeRound(_notes, items, candidate => _dictionary.Lookup(candidate)?.DisplayMeaning, items.Count);
            }
            case "mistakes.guideQuiz":
            {
                var picked = p.TryGetProperty("words", out var guideWords) && guideWords.ValueKind == JsonValueKind.Array
                    ? guideWords.EnumerateArray().Select(e => e.GetString() ?? "").ToHashSet(StringComparer.OrdinalIgnoreCase)
                    : null;
                var limit = Number(p, "count", 8, 0, 1000);
                // perEntry > 1: the 「练这组」 of one mistake, several questions from its family.
                var perEntry = Number(p, "perEntry", 1, 1, 30);
                var filtered = _mistakeBook.List(MistakeBookStore.CategoryMorpheme).Where(i => picked == null || picked.Contains(i.Word));
                var items = MistakeBookStore.PickPriorityItems(filtered, limit, excludeReviewedToday: perEntry <= 1);
                return items.Count == 0
                    ? null
                    : MorphemeGroupPractice.BuildGuideMistakeRound(_notes, items, candidate => _dictionary.Lookup(candidate)?.DisplayMeaning, items.Count, null, perEntry);
            }
            case "guideQuiz.state":
                return new
                {
                    progress = _quizProgress.Load(),
                    mistakeCount = RootAffixGuide.MistakeEntryIds(_mistakeBook.List(MistakeBookStore.CategoryMorpheme).Where(i => !i.IsReviewedToday())).Count
                };
            case "guideQuiz.saveProgress":
            {
                var questions = p.TryGetProperty("questions", out var list)
                    ? list.Deserialize<RootAffixQuizQuestion[]>(new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? [] : [];
                var progress = new RootAffixQuizProgress(T(p, "scope", "starter"), questions,
                    Number(p, "index", 0, 0, 100), Number(p, "correct", 0, 0, 100), Number(p, "selected", -1, -1, 3));
                if (questions.Length == 0 || progress.Index >= questions.Length) _quizProgress.Clear();
                else _quizProgress.Save(progress);
                return new { ok = true };
            }
            case "guideQuiz.clearProgress":
                _quizProgress.Clear();
                return new { ok = true };
            case "guideQuiz.record":
            {
                // One mistake-book item per handbook entry, named the same way on both platforms.
                if (RootAffixGuide.FindById(T(p, "entryId")) is not { } quizEntry) return new { ok = false };
                var label = RootAffixGuide.MistakeLabel(quizEntry);
                if (p.TryGetProperty("correct", out var ok) && ok.ValueKind == JsonValueKind.True)
                    _mistakeBook.RecordRight(label, MistakeBookStore.CategoryMorpheme);
                else
                {
                    // The options shown, so the review asks the question the same way.
                    var shown = p.TryGetProperty("options", out var opts) && opts.ValueKind == JsonValueKind.Array
                        ? opts.EnumerateArray().Select(e => e.GetString() ?? "").ToArray() : null;
                    _mistakeBook.RecordWrong(label, MistakeBookStore.CategoryMorpheme, Null(T(p, "chosen")),
                        Null(T(p, "prompt")), Null(T(p, "answer")) is { } answer ? "正确答案：" + answer : null,
                        MistakeBookStore.GuideItemPrefix + quizEntry.Id,
                        shown, Null(T(p, "answer")), T(p, "kind", "text"));
                }
                return new { ok = true };
            }
            case "mnemonic.preview":
            {
                var previewPos = MnemonicParts.ExtractPrimaryPos(_dictionary.Lookup(word)?.DisplayMeaning);
                return MnemonicParts.Analyze(word, T(p, "noteType", "词根词缀"), T(p, "text"), wordPrimaryPos: previewPos);
            }
            case "mnemonic.practiceGroup":
            {
                HashSet<string>? priority = null;
                if (p.ValueKind == JsonValueKind.Object && p.TryGetProperty("priorityWords", out var pw) && pw.ValueKind == JsonValueKind.Array)
                    priority = pw.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!).Where(s => !string.IsNullOrWhiteSpace(s)).ToHashSet(StringComparer.OrdinalIgnoreCase);
                return MorphemeGroupPractice.Build(
                    _notes,
                    T(p, "form"), T(p, "meaning"), T(p, "currentWord"),
                    candidate => _dictionary.Lookup(candidate)?.DisplayMeaning,
                    priority,
                    Number(p, "questions", 10, 1, 30));
            }
            case "contextSentences.list":
                return _contextSentences.List(Null(T(p, "word")), _tokens.CredentialKey);
            case "contextSentences.extract":
            {
                var paragraph = T(p, "paragraph");
                var matchedForm = Null(T(p, "matchedForm"));
                var extracted = ContextSentenceHelper.ExtractSentenceForWord(paragraph, word, matchedForm);
                var trans = ContextSentenceHelper.ExtractTranslationHint(paragraph, T(p, "translation"), extracted);
                return new { sentence = extracted, translation = trans, saved = _contextSentences.Contains(word, extracted, _tokens.CredentialKey) };
            }
            case "contextSentences.save":
            {
                var sentence = T(p, "sentence");
                var paragraph = T(p, "paragraph");
                var matchedForm = Null(T(p, "matchedForm"));
                if (string.IsNullOrWhiteSpace(sentence) && !string.IsNullOrWhiteSpace(paragraph))
                    sentence = ContextSentenceHelper.ExtractSentenceForWord(paragraph, word, matchedForm);
                var translation = T(p, "translation");
                if (!string.IsNullOrWhiteSpace(paragraph) && !string.IsNullOrWhiteSpace(translation))
                    translation = ContextSentenceHelper.ExtractTranslationHint(paragraph, translation, sentence);
                return _contextSentences.Save(word, sentence, translation, T(p, "source", "查词保存"), matchedForm, _tokens.CredentialKey, ReadTags(p));
            }
            case "contextSentences.update":
            {
                var id = Null(T(p, "id"));
                var existing = id != null ? _contextSentences.FindById(id) : null;
                var cloudId = existing != null && existing.AccountKey == _tokens.CredentialKey ? existing.CloudId : null;
                var savedItem = _contextSentences.SaveEdit(
                    id,
                    word,
                    T(p, "sentence"),
                    T(p, "translation"),
                    T(p, "source", "自建例句"),
                    ReadTags(p),
                    cloudId: cloudId,
                    origin: "local",
                    accountKey: cloudId != null ? _tokens.CredentialKey : null);
                return new { item = savedItem, items = _contextSentences.List(null, _tokens.CredentialKey) };
            }
            case "contextSentences.cloud":
            {
                var phraseVoc = await ResolveCachedWordAsync(word, accountKey!, cancellation);
                if (phraseVoc == null)
                    return new { items = _contextSentences.List(null, accountKey), wordItems = _contextSentences.List(word, accountKey) };
                var cloudPhrases = await _api.GetPhrasesAsync(phraseVoc.Id, cancellation);
                lock (_accountGate)
                {
                    _api.CheckNativeAccount(accountKey!);
                    var records = cloudPhrases
                        .Select(item => new CloudPhraseRecord(item.Id, item.Text, item.Interpretation, item.Origin, item.Tags))
                        .ToArray();
                    var wordItems = _contextSentences.MergeCloud(word, records, accountKey!);
                    return new { items = _contextSentences.List(null, accountKey), wordItems };
                }
            }
            case "contextSentences.publish":
            {
                var id = Null(T(p, "id"));
                var sentence = T(p, "sentence");
                var translation = T(p, "translation");
                var source = T(p, "source", "自建例句");
                var tags = ReadTags(p);
                var existing = id != null ? _contextSentences.FindById(id) : null;
                var existingCloudId = Null(T(p, "cloudId")) ?? (existing != null && existing.AccountKey == accountKey ? existing.CloudId : null);
                var localSaved = _contextSentences.SaveEdit(
                    id,
                    word,
                    sentence,
                    translation,
                    source,
                    tags,
                    cloudId: existingCloudId,
                    origin: "local",
                    accountKey: existingCloudId != null ? accountKey : null);
                try
                {
                    var publishVoc = await RequireWord(word, cancellation);
                    var synced = await _api.SavePhraseAsync(publishVoc.Id, existingCloudId, localSaved.Sentence, localSaved.Translation, localSaved.Tags, localSaved.Source, cancellation);
                    lock (_accountGate)
                    {
                        _api.CheckNativeAccount(accountKey!);
                        var finalItem = _contextSentences.SaveEdit(
                            localSaved.Id,
                            word,
                            synced.Text,
                            synced.Interpretation,
                            synced.Origin,
                            synced.Tags,
                            cloudId: synced.Id,
                            origin: "cloud",
                            accountKey: accountKey);
                        return new { item = finalItem, items = _contextSentences.List(null, accountKey) };
                    }
                }
                catch (MaiMemoException error)
                {
                    throw new MaiMemoException("已保存到本地，未能同步到墨墨：" + error.Message, error.StatusCode);
                }
            }
            case "contextSentences.deleteCloud":
            {
                var id = T(p, "id");
                var existing = _contextSentences.FindById(id);
                var cloudId = Null(T(p, "cloudId")) ?? existing?.CloudId;
                if (string.IsNullOrWhiteSpace(cloudId))
                {
                    var removedLocal = _contextSentences.Remove(id);
                    return new { removed = removedLocal, items = _contextSentences.List(null, accountKey) };
                }
                var deleteVoc = string.IsNullOrWhiteSpace(word) ? null : await ResolveCachedWordAsync(word, accountKey!, cancellation);
                await _api.DeletePhraseAsync(cloudId, deleteVoc?.Id, cancellation);
                lock (_accountGate)
                {
                    _api.CheckNativeAccount(accountKey!);
                    _contextSentences.Remove(id);
                    return new { removed = true, items = _contextSentences.List(null, accountKey) };
                }
            }
            case "contextSentences.remove":
                return new { removed = _contextSentences.Remove(T(p, "id")) };
            case "contextSentences.clear":
                return new { cleared = _contextSentences.Clear() };
            case "contextSentences.review":
                return _contextSentences.RecordReview(T(p, "id"));
            case "contextSentences.buildQuiz":
            {
                var visible = _contextSentences.List(null, _tokens.CredentialKey);
                IReadOnlyList<ContextSentenceItem> selected = visible;
                if (p.ValueKind == JsonValueKind.Object && p.TryGetProperty("ids", out var idsEl) && idsEl.ValueKind == JsonValueKind.Array)
                {
                    var idSet = idsEl.EnumerateArray()
                        .Where(e => e.ValueKind == JsonValueKind.String)
                        .Select(e => e.GetString()!)
                        .Where(s => !string.IsNullOrWhiteSpace(s))
                        .ToHashSet(StringComparer.OrdinalIgnoreCase);
                    if (idSet.Count > 0)
                        selected = visible.Where(item => idSet.Contains(item.Id)).ToArray();
                }
                return await ContextSentenceQuiz.BuildQuestionsAsync(selected, _dictionary, _related, _notes, _tokens.CredentialKey, cancellation);
            }
            case "contextQuiz.load":
            {
                var validIds = _contextSentences.List(null, _tokens.CredentialKey)
                    .Select(item => item.Id)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                return ContextQuizProgressStore.Load(_profile, _tokens.CredentialKey, validIds);
            }
            case "contextQuiz.save":
            {
                var snapshot = Program.Decode<ContextQuizProgressSnapshot>(p);
                ContextQuizProgressStore.Save(_profile, _tokens.CredentialKey, snapshot);
                return new { ok = true };
            }
            case "contextQuiz.clear":
            {
                var clearAll = p.ValueKind == JsonValueKind.Object && p.TryGetProperty("all", out var allEl) && allEl.ValueKind == JsonValueKind.True;
                if (clearAll) ContextQuizProgressStore.RemoveAll(_profile);
                else ContextQuizProgressStore.Remove(_profile, _tokens.CredentialKey);
                return new { ok = true };
            }
            case "spelling.getDrill":
                return _spellingMistakes.GetActiveDrill(word);
            case "spelling.recordMistake":
                return _spellingMistakes.RecordMistake(word, T(p, "typed"));
            case "spelling.recordSuccess":
                _spellingMistakes.RecordCleanSuccess(word);
                return new { ok = true };
            case "spelling.active":
                return _spellingMistakes.ListActive();
            case "spelling.clear":
                return new { cleared = _spellingMistakes.Clear() };
            case "mistakes.list":
                return _mistakeBook.List(Null(T(p, "category"))).Select(item =>
                {
                    var entry = _dictionary.Lookup(item.Word);
                    return new
                    {
                        item.Word,
                        item.Category,
                        item.Weight,
                        item.WrongCount,
                        item.RightCount,
                        item.LastReason,
                        item.LastWrongInput,
                        item.ContextSentence,
                        item.ContextTranslation,
                        item.ContextItemId,
                        item.FirstWrongAt,
                        item.UpdatedAt,
                        LevelLabel = MistakeBookStore.LevelLabel(item.Weight),
                        LevelKey = MistakeBookStore.LevelKey(item.Weight),
                        LevelTip = MistakeBookStore.LevelTooltip(item.Weight),
                        ReviewedToday = item.IsReviewedToday(),
                        Phonetic = string.IsNullOrWhiteSpace(entry?.phonetic) ? "" : "/" + entry.phonetic.Trim().Trim('/') + "/",
                        Meaning = entry?.DisplayMeaning ?? ""
                    };
                }).ToArray();
            case "mistakes.get":
                return _mistakeBook.Get(word, Null(T(p, "category")));
            case "mistakes.status":
                return new { count = _mistakeBook.Count, hasUnread = _mistakeBook.HasUnread };
            case "mistakes.markViewed":
                _mistakeBook.MarkViewed();
                return new { ok = true, hasUnread = _mistakeBook.HasUnread };
            case "mistakes.recordWrong":
                return _mistakeBook.RecordWrong(
                    word,
                    T(p, "reason", "拼写错误"),
                    Null(T(p, "wrongInput")),
                    Null(T(p, "contextSentence")),
                    Null(T(p, "contextTranslation")),
                    Null(T(p, "contextItemId")));
            case "mistakes.recordRight":
                return _mistakeBook.RecordRight(word, Null(T(p, "category")));
            case "mistakes.remove":
                return new { removed = _mistakeBook.Remove(word, Null(T(p, "category"))) };
            case "mistakes.clear":
                return new { cleared = _mistakeBook.Clear() };
            case "mistakes.sample":
            {
                string[]? filter = null;
                if (p.ValueKind == JsonValueKind.Object && p.TryGetProperty("words", out var wf) && wf.ValueKind == JsonValueKind.Array)
                    filter = wf.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!).Where(s => !string.IsNullOrWhiteSpace(s)).ToArray();
                return _mistakeBook.PickWeightedRandom(filter, Number(p, "limit", 0, 0, 1000), Null(T(p, "category")));
            }
            case "mistakes.buildSentenceQuiz":
            {
                string[]? filter = null;
                if (p.ValueKind == JsonValueKind.Object && p.TryGetProperty("words", out var wf) && wf.ValueKind == JsonValueKind.Array)
                    filter = wf.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!).Where(s => !string.IsNullOrWhiteSpace(s)).ToArray();
                var includeReviewedToday = p.ValueKind == JsonValueKind.Object
                    && p.TryGetProperty("includeReviewedToday", out var incEl)
                    && incEl.ValueKind == JsonValueKind.True;
                var limit = Number(p, "limit", 0, 0, 1000);
                var picked = _mistakeBook.PickWeightedRandomItems(MistakeBookStore.CategorySentence, filter, limit, excludeReviewedToday: !includeReviewedToday);
                var deck = MistakeBookStore.BuildSentenceDeck(picked, _contextSentences.List(null, _tokens.CredentialKey));
                return await ContextSentenceQuiz.BuildQuestionsAsync(deck, _dictionary, _related, _notes, _tokens.CredentialKey, cancellation);
            }
            case "cache.stats":
            {
                var (contextQuizCount, contextQuizBytes) = ContextQuizProgressStore.MeasureAll(_profile);
                return new
                {
                    text = LocalDataText.ForClient(),
                    myConfusionCount = _myConfusions.Count,
                    myConfusionBytes = _myConfusions.FileSizeBytes,
                    guideQuizCount = _quizProgress.Exists ? 1 : 0,
                    guideQuizBytes = _quizProgress.FileSizeBytes,
                    contextCount = _contextSentences.CountForAccount(_tokens.CredentialKey),
                    contextBytes = _contextSentences.FileSizeBytes,
                    spellingCount = _spellingMistakes.ActiveCount,
                    spellingBytes = _spellingMistakes.FileSizeBytes,
                    mistakeCount = _mistakeBook.Count,
                    mistakeBytes = _mistakeBook.FileSizeBytes,
                    contextQuizCount,
                    contextQuizBytes,
                    memoryCount = _examples.CachedCount + _onlineDictionary.CachedCount + _translation.CachedCount + _pronunciation.CachedCount,
                    memoryBytes = _pronunciation.CachedBytes
                };
            }
            case "cache.clear":
                _vocCache.Clear();
                return new
                {
                    cleared = _examples.ClearCache() + _onlineDictionary.ClearCache() + _translation.ClearCache() + _pronunciation.ClearCache()
                };
            case "translation.extract":
                return VocabularyExtractor.Extract(T(p, "text"), _dictionary, Number(p, "limit", 24, 1, 60));
            case "dictionary.online":
                return string.IsNullOrEmpty(_dictionary.Lookup(word)?.DisplayMeaning)
                    ? await _onlineDictionary.LookupAsync(word, cancellation) : null;
            case "dictionary.suggest":
            {
                var list = _dictionary.Suggest(word, 30);
                if (list.Count == 0 && word.Length >= 3) list = _dictionary.SuggestSpellingCorrections(word, 10);
                return list;
            }
            case "dictionary.related": return await _related.LookupAsync(word, cancellation);
            case "dictionary.contrast":
                return await WordContrast.BuildAsync(
                    word,
                    T(p, "mode", "synonym"),
                    _dictionary,
                    _related,
                    _notes,
                    _tokens.CredentialKey,
                    Null(T(p, "focusWord")),
                    cancellation);
            case "dictionary.reverse": return await _chinese.SearchAsync(T(p, "query"), Number(p, "limit", 160, 1, 3000), cancellation);
            case "dictionary.batch": return NotepadContent.Describe(T(p, "content"), value => _dictionary.Lookup(value)?.translation, cancellation);
            case "text.classify": return ClipboardLookup.Classify(T(p, "text"), value => _dictionary.Lookup(value) != null);
            case "hover.pick":
                var candidates = Program.Decode<HoverWord[]>(p.GetProperty("candidates"));
                return HoverWords.AtPointer(candidates.Select(value => (Item: value, Word: HoverWords.Normalize(value.Word))).Where(value => value.Word != null).Select(value => value.Item with { Word = value.Word! }), Program.Decode<ScreenPoint>(p.GetProperty("point")));
            case "examples":
                var page = await _examples.SearchAsync(word, T(p, "paperType", "ALL"), Number(p, "offset", 0, 0, 100000), 10, cancellation);
                return new { page.Total, page.Offset, page.ReceivedCount, page.HasMore, items = page.Items.Select(item => new { item.Id, item.English, item.Translation, item.Source, item.OptionLabel, item.ContextEnglish, item.ContextTranslation, item.MatchedWords, translationTerms = TextHighlights.TranslationTerms(item.English, item.Translation, word, item.MatchedWords, value => _dictionary.Lookup(value)?.translation, item.MatchedTranslations, item.TranslationAligned) }) };
            case "notes.local": return DisplayNotes(word, _tokens.CredentialKey);
            case "notes.save":
                var note = Program.Decode<StoredMnemonic>(p.GetProperty("note"));
                _notes.SaveEdit(word, note with { Origin = "local", CloudId = null, AccountKey = null }, _tokens.CredentialKey);
                return DisplayNotes(word, _tokens.CredentialKey);
            case "notes.cloud":
                var vocabulary = await RequireWord(word, cancellation);
                var cloud = await _api.GetNotesAsync(vocabulary.Id, cancellation);
                lock (_accountGate)
                {
                    _api.CheckNativeAccount(accountKey!);
                    _notes.SaveCloud(word, cloud.Select(value => new StoredMnemonic(value.Id, value.NoteType, value.Text, value.Id, "cloud", accountKey)), accountKey!);
                    return DisplayNotes(word, accountKey);
                }
            case "notes.publish":
                var voc = await RequireWord(word, cancellation);
                var saved = await _api.SaveNoteAsync(voc.Id, Null(T(p, "id")), T(p, "noteType"), T(p, "text"), cancellation);
                lock (_accountGate)
                {
                    _api.CheckNativeAccount(accountKey!);
                    _notes.SaveEdit(word, new(saved.Id, saved.NoteType, saved.Text, saved.Id, "cloud", accountKey), accountKey);
                    return DisplayNotes(word, accountKey);
                }
            case "study.status":
                var studyWord = await _api.ResolveWordAsync(word, cancellation);
                return new { status = studyWord == null ? "Missing" : (await _api.GetTodayStudyStatusAsync(studyWord, cancellation)).ToString() };
            case "study.add":
                var verifyOnly = p.ValueKind == JsonValueKind.Object && p.TryGetProperty("verifyOnly", out var verify) && verify.ValueKind == JsonValueKind.True;
                return await _api.AddToTodayAsync(await RequireWord(word, cancellation), verifyOnly, cancellation);
            case "study.todayPlan": return await _api.GetTodayPlanAsync(cancellation);
            case "study.candidates": return await _api.GetTodayCandidatesAsync(Null(T(p, "notepadId")), Null(T(p, "input")), cancellation);
            case "study.addBatch": return await _api.AddTodayBatchAsync(Program.Decode<string[]>(p.GetProperty("ids")), T(p, "day"), cancellation);
            case "stubborn": return await _api.GetStubbornWordsAsync(cancellationToken: cancellation);
            case "notepads.list": return await _api.ListNotepadsAsync(cancellation);
            case "notepads.get": return await _api.GetNotepadAsync(T(p, "id"), cancellation);
            case "notepads.create": return await _api.CreateNotepadAsync(T(p, "title"), Null(word), cancellation);
            case "notepads.add": return await _api.AddToNotepadAsync(T(p, "id"), word, cancellation);
            case "notepads.addWords":
            {
                var padId = T(p, "id");
                var incomingWords = Program.Decode<string[]>(p.GetProperty("words"));
                var currentPad = await _api.GetNotepadAsync(padId, cancellation);
                var existing = new HashSet<string>(NotepadContent.Words(currentPad.Content), StringComparer.OrdinalIgnoreCase);
                var toAdd = new List<string>();
                foreach (var w in incomingWords)
                {
                    if (string.IsNullOrWhiteSpace(w) || existing.Contains(w.Trim())) continue;
                    toAdd.Add(w.Trim());
                    existing.Add(w.Trim());
                }
                if (toAdd.Count == 0) return new { notepad = currentPad, added = 0 };
                var updatedContent = NotepadContent.AddWords(currentPad.Content, toAdd);
                var updatedPad = await _api.UpdateNotepadAsync(currentPad, currentPad.Title, currentPad.Brief, updatedContent, cancellation);
                return new { notepad = updatedPad, added = toAdd.Count };
            }
            case "notepads.addHover":
                return await _api.AddToNotepadAsync(T(p, "id"), (await RequireWord(word, cancellation)).Spelling, cancellation);
            case "notepads.remove": return await _api.RemoveFromNotepadAsync(T(p, "id"), word, cancellation);
            case "notepads.update":
                var original = Program.Decode<CloudNotepad>(p.GetProperty("original"));
                return await _api.UpdateNotepadAsync(original, T(p, "title"), T(p, "brief"), NotepadContent.NormalizeContent(T(p, "content")), cancellation);
            case "notepads.delete": return await _api.DeleteNotepadAsync(Program.Decode<CloudNotepad>(p.GetProperty("original")), cancellation);
            case "notepads.edit":
                var content = T(p, "content"); var words = NotepadContent.ParseWords(T(p, "words"));
                return new { content = T(p, "action") == "remove" ? NotepadContent.RemoveWords(content, words) : NotepadContent.AddWords(content, words) };
            default: throw new ArgumentException("不支持的操作。");
        }
    }
    /// <summary>The learning data 导出 / 导入 carries; the file names match the Windows app.</summary>
    private LocalDataPart[] LocalDataParts() =>
    [
        new("mistake-book.json", _mistakeBook.FilePath, _mistakeBook.Reload),
        new("confusion-pairs.json", _myConfusions.FilePath, _myConfusions.Reload),
        new("spelling-mistakes.json", _spellingMistakes.FilePath, _spellingMistakes.Reload),
        new("root-affix-quiz.json", _quizProgress.FilePath, () => { }),
        new("context-sentences.json", _contextSentences.FilePath, _contextSentences.Reload)
    ];

    private object DisplayNotes(string word, string? accountKey)
    {
        var primaryPos = MnemonicParts.ExtractPrimaryPos(_dictionary.Lookup(word)?.DisplayMeaning);
        return _notes.Get(word, accountKey).Select(note =>
        {
            var analysis = MnemonicParts.Analyze(word, note.NoteType, note.Text,
                (form, meaning, current) => _notes.FindMorphemeExamples(form, meaning, current),
                primaryPos);
            var linkSource = analysis.Breakdowns.Count > 0 ? analysis.RemainingText : note.Text;
            var linkableWords = _dictionary.ExtractMnemonicLinkableWords(linkSource, word);
            return new
            {
                note.Id, note.NoteType, note.Text, note.CloudId, note.Origin, note.AccountKey,
                Breakdowns = analysis.Breakdowns.Select(b =>
                {
                    var parts = b.Parts.Select(part => part with
                    {
                        FamilyCount = part.Meaning.Length == 0 ? 0 : _notes.CountMorphemeFamily(part.Form, part.Meaning),
                        FamilyTotal = part.Meaning.Length == 0 ? 0 : _notes.CountMorphemeFamily(part.Form, "")
                    }).ToArray();
                    var primary = parts.Where(part => part.FamilyCount >= 2)
                        .OrderByDescending(part => part.Role == "词根")
                        .ThenByDescending(part => part.GuideEntryId != null)
                        .ThenByDescending(part => part.FamilyCount)
                        .FirstOrDefault();
                    return new
                    {
                        Parts = parts,
                        b.Explanation,
                        b.Word,
                        PrimaryFamilyForm = primary?.Form,
                        PrimaryFamilyLabel = primary?.FamilyLabel,
                        PrimaryFamilyMeaning = primary?.Meaning,
                        PrimaryFamilyCount = primary?.FamilyCount ?? 0
                    };
                }).ToArray(),
                RemainingText = analysis.RemainingText,
                LinkableWords = linkableWords
            };
        }).ToArray();
    }

    private async Task<Vocabulary?> ResolveCachedWordAsync(string word, string accountKey, CancellationToken cancellation)
    {
        var key = accountKey + ":" + word.Trim().ToLowerInvariant();
        if (_vocCache.TryGetValue(key, out var cached) && DateTime.UtcNow - cached.Time < TimeSpan.FromMinutes(5))
            return cached.Voc;
        var voc = await _api.ResolveWordAsync(word, cancellation);
        _vocCache[key] = (DateTime.UtcNow, voc);
        return voc;
    }

    private async Task<Vocabulary> RequireWord(string word, CancellationToken cancellation)
    {
        var accountKey = _tokens.CredentialKey;
        var voc = !string.IsNullOrWhiteSpace(accountKey)
            ? await ResolveCachedWordAsync(word, accountKey, cancellation)
            : await _api.ResolveWordAsync(word, cancellation);
        return voc ?? throw new MaiMemoException("墨墨暂未收录这个单词。");
    }

    private static IReadOnlyList<string> ReadTags(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty("tags", out var field)) return [];
        if (field.ValueKind == JsonValueKind.Array)
            return field.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!).Where(s => !string.IsNullOrWhiteSpace(s)).ToArray();
        if (field.ValueKind == JsonValueKind.String)
            return ContextSentenceHelper.ParseTags(field.GetString());
        return [];
    }
    private static string T(JsonElement value, string name, string fallback = "") => Program.Text(value, name, fallback);
    private static string? Null(string value) => value.Length == 0 ? null : value;
    private static int Number(JsonElement value, string name, int fallback, int minimum, int maximum) => value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var field) && field.TryGetInt32(out var number) ? Math.Clamp(number, minimum, maximum) : fallback;
    private object TranslationState() => new
    {
        provider = _translation.PreferredProvider,
        online = _translation.HasOnlineApi,
        offlineName = TranslationProviderCatalog.OfflineName,
        hint = TranslationProviderCatalog.BetterQualityHint,
        englishToChinese = _models.Locate(OfflineModels.EnglishToChinese) != null,
        chineseToEnglish = _models.Locate(OfflineModels.ChineseToEnglish) != null,
        chineseToEnglishBundled = _models.IsBundled(OfflineModels.ChineseToEnglish),
        chineseToEnglishMegabytes = OfflineModels.ChineseToEnglish.TotalSize / 1048576 * 3 / 4,
        providers = TranslationProviderCatalog.All
    };
    public void Dispose() { _api.Dispose(); _examples.Dispose(); _onlineDictionary.Dispose(); _translation.Dispose(); _pronunciation.Dispose(); _related.Dispose(); _chinese.Dispose(); _dictionary.Dispose(); }
}

/// <summary>On macOS the offline engine runs in the app's web view; this side finds or downloads the model.</summary>
internal sealed class AppOfflineEngine(OfflineModelStore models) : IOfflineTranslator
{
    public async Task<string[]> TranslateAsync(IReadOnlyList<string> lines, string pair, bool allowDownload,
        IProgress<string>? status, CancellationToken token)
    {
        var model = OfflineModels.For(pair);
        var folder = models.Locate(model);
        if (folder == null)
        {
            if (!allowDownload) throw new OfflineModelMissingException(model.Title + "离线模型尚未下载。");
            folder = await models.EnsureAsync(model, status, token);
        }
        var location = models.IsBundled(model) ? "models" : "downloads";
        var answer = await Program.CallAppAsync("offline.translate", new
        {
            pair, texts = lines,
            model = new { id = model.Id, @base = $"memolex-engine://local/{location}/{model.Id}/", files = model.Files.ToDictionary(file => file.Role, file => file.FileName) }
        }, TimeSpan.FromSeconds(60 + lines.Count), token);
        if (answer.ValueKind != JsonValueKind.Object || !answer.TryGetProperty("texts", out var texts) || texts.ValueKind != JsonValueKind.Array)
            throw new TranslationException("基础离线引擎没有返回完整译文，请重试。");
        return texts.EnumerateArray().Select(item => item.GetString() ?? "").ToArray();
    }
}
