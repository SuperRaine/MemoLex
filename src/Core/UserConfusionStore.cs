using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MemoLex.Core;

public sealed record UserConfusionPair(
    string A,
    string B,
    DateTimeOffset Added,
    int WrongCount = 0,
    int RightCount = 0,
    DateTimeOffset? LastTested = null,
    int? Weight = null,
    string[]? Words = null,
    Dictionary<string, int>? WordWeights = null)
{
    /// <summary>All distinct words in this confusion group (2 or more). Falls back to [A, B] for legacy records.</summary>
    [JsonIgnore]
    public string[] MemberWords => Words is { Length: >= 2 } list ? list : [A, B];

    [JsonIgnore]
    public bool IsMultiWord => MemberWords.Length > 2;

    [JsonIgnore]
    public string GroupKey => UserConfusionStore.GroupKey(MemberWords);

    /// <summary>
    /// Mastery weight matching MistakeBook (+3 on wrong, -1 on right, clamped to 0..99, never auto-removed).
    /// Legacy records without an explicit weight derive it from WrongCount * 3 - RightCount.
    /// </summary>
    public int EffectiveWeight => Weight is { } stored
        ? Math.Clamp(stored, 0, UserConfusionStore.MaxWeight)
        : Math.Clamp(WrongCount * UserConfusionStore.WrongDelta - RightCount * UserConfusionStore.RightDelta, 0, UserConfusionStore.MaxWeight);

    public bool IsUntested => WrongCount == 0 && RightCount == 0;

    /// <summary>Remaining correct answers needed before this group counts as 「已掌握」 (at least 3 correct answers and weight 0).</summary>
    [JsonIgnore]
    public int RemainingToMaster =>
        IsUntested ? UserConfusionStore.MasteredMinRightCount
        : Math.Max(EffectiveWeight, Math.Max(0, UserConfusionStore.MasteredMinRightCount - RightCount));

    /// <summary>True only when weight is 0 AND the group has been answered correctly at least 3 times.</summary>
    [JsonIgnore]
    public bool IsMastered => !IsUntested && EffectiveWeight == 0 && RightCount >= UserConfusionStore.MasteredMinRightCount;

    public bool IsTestedToday(DateTimeOffset? now = null) =>
        LastTested is { } tested && tested.ToLocalTime().Date == (now ?? DateTimeOffset.Now).ToLocalTime().Date;

    /// <summary>
    /// Priority weight for quiz selection.
    /// Untested groups start at 3 (same priority as 待巩固); 快掌握 stays at 1..2 (ranked above 已掌握 via RemainingToMaster); mastered groups stay at floor 1.
    /// </summary>
    public int SamplingWeight =>
        EffectiveWeight > 0 ? EffectiveWeight
        : IsUntested ? UserConfusionStore.WrongDelta
        : IsMastered ? 1
        : Math.Max(1, RemainingToMaster);

    public bool ContainsWord(string word)
    {
        var clean = (word ?? "").Trim();
        return clean.Length > 0 && MemberWords.Any(m => m.Equals(clean, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Per-word weight inside the group (falls back to EffectiveWeight if not individually tracked yet).</summary>
    public int WordWeight(string word)
    {
        var clean = (word ?? "").Trim();
        if (clean.Length > 0 && WordWeights != null)
        {
            foreach (var kv in WordWeights)
                if (kv.Key.Equals(clean, StringComparison.OrdinalIgnoreCase))
                    return Math.Clamp(kv.Value, 0, UserConfusionStore.MaxWeight);
        }
        return EffectiveWeight;
    }

    /// <summary>Per-word sampling priority when selecting target words or capping options to 7 in large groups.</summary>
    public int WordSamplingWeight(string word)
    {
        var w = WordWeight(word);
        return w > 0 ? w : (IsUntested ? UserConfusionStore.WrongDelta : 1);
    }
}

/// <summary>
/// 「我的形近词」: look-alike pairs or multi-word groups the user added manually, from 常用形近词, 形近区分, or sentence quiz.
/// Every change is pushed into <see cref="WordConfusionBank"/>, so member words list each other first
/// among their 形近词 and the sentence quiz can use them as distractors.
/// </summary>
public sealed class UserConfusionStore
{
    public const int WrongDelta = MistakeBookStore.WrongDelta;
    public const int RightDelta = MistakeBookStore.RightDelta;
    public const int MaxWeight = MistakeBookStore.MaxWeight;
    public const int MaxGroupSize = 20;
    public const int MasteredMinRightCount = 3;
    public const int CriticalWeightThreshold = MistakeBookStore.CriticalWeightThreshold;
    public const int VeryHighWeightThreshold = MistakeBookStore.VeryHighWeightThreshold;
    public const int HighWeightThreshold = MistakeBookStore.HighWeightThreshold;
    public const int MediumWeightThreshold = MistakeBookStore.MediumWeightThreshold;

    public static string LevelLabel(UserConfusionPair pair)
    {
        var w = pair.EffectiveWeight;
        if (w > 0) return MistakeBookStore.LevelLabel(w);
        if (pair.IsUntested) return "未抽测";
        return pair.IsMastered ? "已掌握" : "快掌握";
    }

    public static string LevelKey(UserConfusionPair pair)
    {
        var w = pair.EffectiveWeight;
        if (w > 0) return MistakeBookStore.LevelKey(w);
        if (pair.IsUntested) return "untested";
        return pair.IsMastered ? "mastered" : "low";
    }

    public static string LevelTooltip(UserConfusionPair pair)
    {
        var w = pair.EffectiveWeight;
        if (w >= CriticalWeightThreshold) return "屡次答错（最高优先级），抽测时最优先出现；连续答对会逐步降级，不会自动移出";
        if (w >= VeryHighWeightThreshold) return "高频答错，抽测时会最先安排巩固；多次答对会逐步降级，不会自动移出";
        if (w >= HighWeightThreshold) return "多次答错，抽测时会优先出现；多次答对后会逐步降低频率，不会自动移出";
        if (w >= MediumWeightThreshold) return "抽测时会优先巩固；连续答对后会降低出现频率，不会自动移出";
        if (pair.IsUntested) return "尚未抽测，抽测时会优先安排，累计答对至少 3 次且无待巩固错题后归入已掌握";
        if (!pair.IsMastered) return $"已经快掌握了，还需再答对 {pair.RemainingToMaster} 次即可归入已掌握，不会自动移出";
        return "已掌握（累计答对至少 3 次且无待巩固错题），仍保留在列表中并在抽测时低频抽检，不会自动移出";
    }

    public static string StatsLabel(UserConfusionPair pair) =>
        pair.WrongCount > 0 && pair.RightCount > 0 ? $"错 {pair.WrongCount} · 对 {pair.RightCount}"
        : pair.WrongCount > 0 ? $"错 {pair.WrongCount} 次"
        : pair.RightCount > 0 ? $"对 {pair.RightCount} 次"
        : "";

    /// <summary>Newest-added groups first (「最新加入」 ordering in 我的形近词).</summary>
    public static IReadOnlyList<UserConfusionPair> SortByNewest(IEnumerable<UserConfusionPair> pairs) =>
        pairs.OrderByDescending(p => p.Added)
            .ThenBy(p => p.GroupKey, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    public static IReadOnlyList<UserConfusionPair> SortByPriority(IEnumerable<UserConfusionPair> pairs) =>
        pairs
            .OrderByDescending(p => p.SamplingWeight)
            .ThenByDescending(p => p.EffectiveWeight)
            .ThenByDescending(p => p.RemainingToMaster)
            .ThenByDescending(p => p.LastTested ?? p.Added)
            .ThenByDescending(p => p.Added)
            .ToArray();

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private readonly string _path;
    private readonly object _gate = new();
    private List<UserConfusionPair> _pairs = [];

    public UserConfusionStore(string path)
    {
        _path = path;
        Reload();
    }

    public string FilePath => _path;

    /// <summary>Reads the file again (after an import replaced it) and passes the groups on.</summary>
    public void Reload()
    {
        lock (_gate)
        {
            try
            {
                var raw = File.Exists(_path)
                    ? JsonSerializer.Deserialize<List<UserConfusionPair>>(File.ReadAllText(_path), Json) ?? []
                    : [];
                var cleaned = new List<UserConfusionPair>(raw.Count);
                foreach (var item in raw)
                {
                    if (item == null) continue;
                    var normalized = NormalizeRecord(item);
                    if (normalized != null) cleaned.Add(normalized);
                }
                _pairs = cleaned;
                if (MergeAllOverlappingLocked()) Save();
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
            {
                _pairs = [];
            }
            Publish();
        }
    }

    private static UserConfusionPair? NormalizeRecord(UserConfusionPair item)
    {
        var source = item.Words is { Length: >= 2 } w ? w : new[] { item.A, item.B };
        var members = NormalizeWords(source);
        if (members.Length < 2) return null;
        Dictionary<string, int>? weights = null;
        if (item.WordWeights is { Count: > 0 })
        {
            weights = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var member in members)
            {
                foreach (var kv in item.WordWeights)
                {
                    if (kv.Key.Equals(member, StringComparison.OrdinalIgnoreCase))
                    {
                        weights[member] = Math.Clamp(kv.Value, 0, MaxWeight);
                        break;
                    }
                }
            }
            if (weights.Count == 0) weights = null;
        }
        return item with
        {
            A = members[0],
            B = members[1],
            Words = members.Length > 2 ? members : null,
            WordWeights = weights
        };
    }

    public IReadOnlyList<UserConfusionPair> All { get { lock (_gate) return _pairs.ToArray(); } }

    public int Count { get { lock (_gate) return _pairs.Count; } }

    public long FileSizeBytes
    {
        get
        {
            try { return File.Exists(_path) ? new FileInfo(_path).Length : 0; }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return 0; }
        }
    }

    /// <summary>Removes the pair (preferring an exact 2-word pair; otherwise any group containing both words).</summary>
    public bool Remove(string a, string b)
    {
        lock (_gate)
        {
            var removed = _pairs.RemoveAll(p => !p.IsMultiWord && MatchesPair(p, a, b));
            if (removed == 0) removed = _pairs.RemoveAll(p => MatchesPair(p, a, b));
            if (removed == 0) return false;
            Save();
            Publish();
            return true;
        }
    }

    /// <summary>Removes the exact group identified by <paramref name="groupKey"/>.</summary>
    public bool RemoveGroup(string groupKey)
    {
        if (string.IsNullOrEmpty(groupKey)) return false;
        lock (_gate)
        {
            if (_pairs.RemoveAll(p => p.GroupKey == groupKey) == 0) return false;
            Save();
            Publish();
            return true;
        }
    }

    public int Clear()
    {
        lock (_gate)
        {
            var removed = _pairs.Count;
            _pairs = [];
            try { if (File.Exists(_path)) File.Delete(_path); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
            Publish();
            return removed;
        }
    }

    public bool Contains(string a, string b)
    {
        lock (_gate) return _pairs.Any(p => MatchesPair(p, a, b));
    }

    /// <summary>Returns true when a saved group already covers every word in <paramref name="words"/>.</summary>
    public bool ContainsGroup(IEnumerable<string> words)
    {
        var members = NormalizeWords(words);
        if (members.Length < 2) return false;
        lock (_gate) return _pairs.Any(p => members.All(p.ContainsWord));
    }

    /// <summary>Returns true when a saved group has the exact same word set.</summary>
    public bool ContainsExactGroup(IEnumerable<string> words)
    {
        var members = NormalizeWords(words);
        if (members.Length < 2) return false;
        var key = GroupKey(members);
        lock (_gate) return _pairs.Any(p => p.GroupKey == key);
    }

    /// <summary>Adds a 2-word pair if valid; auto-merges into any existing group sharing a word.</summary>
    public bool Add(string a, string b) => AddGroup([a, b], out _, out _);

    /// <summary>Adds a 2..N word confusion group if valid; auto-merges with any existing groups sharing a word.</summary>
    public bool AddGroup(IEnumerable<string> words) => AddGroup(words, out _, out _);

    /// <summary>
    /// Adds a 2..N word confusion group; automatically merges with any existing group(s) sharing at least one word
    /// (up to <see cref="MaxGroupSize"/>). Returns false only when invalid or already fully covered by an existing group.
    /// </summary>
    public bool AddGroup(IEnumerable<string> words, out string[] mergedWords, out bool wasMerged)
    {
        mergedWords = [];
        wasMerged = false;
        var members = NormalizeWords(words);
        if (members.Length < 2) return false;
        lock (_gate)
        {
            if (_pairs.Any(p => members.All(p.ContainsWord))) return false;
            var overlappingIndexes = new List<int>();
            for (var i = 0; i < _pairs.Count; i++)
                if (members.Any(_pairs[i].ContainsWord)) overlappingIndexes.Add(i);

            if (overlappingIndexes.Count > 0)
            {
                var overlappingGroups = overlappingIndexes.Select(i => _pairs[i]).ToList();
                var unionWords = NormalizeWords(overlappingGroups.SelectMany(g => g.MemberWords).Concat(members));
                if (unionWords.Length <= MaxGroupSize)
                {
                    var combined = CombineGroups(overlappingGroups, members);
                    _pairs[overlappingIndexes[0]] = combined;
                    for (var k = overlappingIndexes.Count - 1; k >= 1; k--)
                        _pairs.RemoveAt(overlappingIndexes[k]);
                    MergeAllOverlappingLocked();
                    Save();
                    Publish();
                    mergedWords = combined.MemberWords;
                    wasMerged = true;
                    return true;
                }
            }

            _pairs.Add(new UserConfusionPair(
                members[0],
                members[1],
                DateTimeOffset.Now,
                Weight: 0,
                Words: members.Length > 2 ? members : null));
            Save();
            Publish();
            mergedWords = members;
            wasMerged = false;
            return true;
        }
    }

    /// <summary>Updates an existing group's member words while preserving study stats and per-word weights; auto-merges if overlapping other groups.</summary>
    public bool UpdateGroup(string oldGroupKey, IEnumerable<string> newWords) => UpdateGroup(oldGroupKey, newWords, out _, out _);

    /// <summary>Updates an existing group's member words; automatically merges with any other group sharing a word.</summary>
    public bool UpdateGroup(string oldGroupKey, IEnumerable<string> newWords, out string[] mergedWords, out bool wasMerged)
    {
        mergedWords = [];
        wasMerged = false;
        if (string.IsNullOrEmpty(oldGroupKey)) return false;
        var members = NormalizeWords(newWords);
        if (members.Length < 2) return false;
        lock (_gate)
        {
            var index = _pairs.FindIndex(p => p.GroupKey == oldGroupKey);
            if (index < 0) return false;
            var current = _pairs[index];

            var otherOverlapping = new List<int>();
            for (var i = 0; i < _pairs.Count; i++)
                if (i != index && members.Any(_pairs[i].ContainsWord)) otherOverlapping.Add(i);

            if (otherOverlapping.Count > 0)
            {
                var targetGroups = new List<UserConfusionPair> { current };
                targetGroups.AddRange(otherOverlapping.Select(i => _pairs[i]));
                var unionWords = NormalizeWords(members.Concat(otherOverlapping.SelectMany(i => _pairs[i].MemberWords)));
                if (unionWords.Length <= MaxGroupSize)
                {
                    // Build updated current with requested member list first, then merge with overlapping groups.
                    var editedCurrent = ReplaceMembersPreservingStats(current, members);
                    var mergeList = new List<UserConfusionPair> { editedCurrent };
                    mergeList.AddRange(otherOverlapping.Select(i => _pairs[i]));
                    var combined = CombineGroups(mergeList);
                    var allIndexes = otherOverlapping.Append(index).OrderBy(i => i).ToList();
                    _pairs[allIndexes[0]] = combined;
                    for (var k = allIndexes.Count - 1; k >= 1; k--)
                        _pairs.RemoveAt(allIndexes[k]);
                    MergeAllOverlappingLocked();
                    Save();
                    Publish();
                    mergedWords = combined.MemberWords;
                    wasMerged = true;
                    return true;
                }
            }

            var newKey = GroupKey(members);
            if (newKey != oldGroupKey && _pairs.Any(p => p.GroupKey == newKey)) return false;
            _pairs[index] = ReplaceMembersPreservingStats(current, members);
            Save();
            Publish();
            mergedWords = members;
            wasMerged = false;
            return true;
        }
    }

    /// <summary>Toggles a group (removes if already covered; otherwise adds and auto-merges overlapping groups). Returns whether it is now added.</summary>
    public bool ToggleGroup(IEnumerable<string> words) => ToggleGroup(words, out _, out _);

    /// <summary>Toggles a group and reports merged words when auto-merged on add.</summary>
    public bool ToggleGroup(IEnumerable<string> words, out string[] mergedWords, out bool wasMerged)
    {
        mergedWords = [];
        wasMerged = false;
        var members = NormalizeWords(words);
        if (members.Length < 2) return false;
        var key = GroupKey(members);
        lock (_gate)
        {
            var removed = _pairs.RemoveAll(p => p.GroupKey == key);
            if (removed == 0) removed = _pairs.RemoveAll(p => members.All(p.ContainsWord));
            if (removed > 0)
            {
                Save();
                Publish();
                mergedWords = members;
                return false;
            }
        }
        return AddGroup(members, out mergedWords, out wasMerged);
    }

    private static UserConfusionPair ReplaceMembersPreservingStats(UserConfusionPair current, string[] members)
    {
        Dictionary<string, int>? nextWeights = null;
        if (current.WordWeights is { Count: > 0 })
        {
            nextWeights = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var m in members)
                foreach (var kv in current.WordWeights)
                    if (kv.Key.Equals(m, StringComparison.OrdinalIgnoreCase))
                    {
                        nextWeights[m] = kv.Value;
                        break;
                    }
            if (nextWeights.Count == 0) nextWeights = null;
        }
        return current with
        {
            A = members[0],
            B = members[1],
            Words = members.Length > 2 ? members : null,
            WordWeights = nextWeights
        };
    }

    private static UserConfusionPair CombineGroups(IReadOnlyList<UserConfusionPair> groups, IEnumerable<string>? extraWords = null)
    {
        var mergedWords = NormalizeWords(groups.SelectMany(g => g.MemberWords).Concat(extraWords ?? []));
        var earliestAdded = groups.Min(g => g.Added);
        var totalWrong = groups.Sum(g => g.WrongCount);
        var hasNewWords = extraWords != null && extraWords.Any(w => !groups.Any(g => g.ContainsWord(w)));
        var minRight = hasNewWords ? 0 : groups.Min(g => g.RightCount);
        var maxWeight = Math.Clamp(groups.Max(g => g.EffectiveWeight), 0, MaxWeight);
        DateTimeOffset? lastTested = !hasNewWords && groups.All(g => g.IsTestedToday())
            ? groups.Max(g => g.LastTested)
            : null;

        var wordWeights = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var member in mergedWords)
        {
            var best = 0;
            var hasTracked = false;
            foreach (var g in groups)
            {
                if (!g.ContainsWord(member)) continue;
                var w = g.WordWeight(member);
                if (w > 0 || (g.WordWeights != null && g.WordWeights.Keys.Any(k => k.Equals(member, StringComparison.OrdinalIgnoreCase))))
                {
                    hasTracked = true;
                    if (w > best) best = w;
                }
            }
            if (hasTracked) wordWeights[member] = Math.Clamp(best, 0, MaxWeight);
        }

        return new UserConfusionPair(
            A: mergedWords[0],
            B: mergedWords[1],
            Added: earliestAdded,
            WrongCount: totalWrong,
            RightCount: minRight,
            LastTested: lastTested,
            Weight: maxWeight,
            Words: mergedWords.Length > 2 ? mergedWords : null,
            WordWeights: wordWeights.Count > 0 ? wordWeights : null);
    }

    private bool MergeAllOverlappingLocked()
    {
        var mergedAny = false;
        var changed = true;
        while (changed)
        {
            changed = false;
            for (var i = 0; i < _pairs.Count && !changed; i++)
            {
                var setI = new HashSet<string>(_pairs[i].MemberWords, StringComparer.OrdinalIgnoreCase);
                for (var j = i + 1; j < _pairs.Count; j++)
                {
                    if (!_pairs[j].MemberWords.Any(setI.Contains)) continue;
                    var combinedWords = NormalizeWords(_pairs[i].MemberWords.Concat(_pairs[j].MemberWords));
                    if (combinedWords.Length > MaxGroupSize) continue;
                    _pairs[i] = CombineGroups([_pairs[i], _pairs[j]]);
                    _pairs.RemoveAt(j);
                    mergedAny = true;
                    changed = true;
                    break;
                }
            }
        }
        return mergedAny;
    }

    private static UserConfusionPair ApplyOutcome(
        UserConfusionPair current,
        bool correct,
        DateTimeOffset now,
        string? targetWord = null,
        string? wrongChoice = null,
        IEnumerable<string>? missedWords = null,
        IEnumerable<string>? masteredStepWords = null)
    {
        var nextWeight = correct
            ? Math.Max(0, current.EffectiveWeight - RightDelta)
            : Math.Min(MaxWeight, current.EffectiveWeight + WrongDelta);

        var nextWordWeights = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        if (current.WordWeights != null)
        {
            foreach (var member in current.MemberWords)
                foreach (var kv in current.WordWeights)
                    if (kv.Key.Equals(member, StringComparison.OrdinalIgnoreCase))
                    {
                        nextWordWeights[member] = Math.Clamp(kv.Value, 0, MaxWeight);
                        break;
                    }
        }

        var updatedWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void UpdateWord(string? rawWord, bool wordCorrect)
        {
            var clean = (rawWord ?? "").Trim();
            if (clean.Length == 0) return;
            var canonical = current.MemberWords.FirstOrDefault(m => m.Equals(clean, StringComparison.OrdinalIgnoreCase));
            if (canonical == null || !updatedWords.Add(canonical)) return;
            var cur = nextWordWeights.TryGetValue(canonical, out var existing) ? existing : current.WordWeight(canonical);
            nextWordWeights[canonical] = wordCorrect
                ? Math.Max(0, cur - RightDelta)
                : Math.Min(MaxWeight, cur + WrongDelta);
        }

        if (missedWords != null)
        {
            foreach (var mw in missedWords)
                UpdateWord(mw, wordCorrect: false);
        }

        if (masteredStepWords != null)
        {
            foreach (var sw in masteredStepWords)
                UpdateWord(sw, wordCorrect: true);
        }

        UpdateWord(targetWord, correct);
        if (!correct && !string.IsNullOrWhiteSpace(wrongChoice)
            && !string.Equals(targetWord?.Trim(), wrongChoice.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            UpdateWord(wrongChoice, wordCorrect: false);
        }

        return current with
        {
            WrongCount = current.WrongCount + (correct ? 0 : 1),
            RightCount = current.RightCount + (correct ? 1 : 0),
            LastTested = now,
            Weight = nextWeight,
            WordWeights = nextWordWeights.Count > 0 ? nextWordWeights : current.WordWeights
        };
    }

    /// <summary>Records one quiz attempt for the pair if it is in 「我的形近词」. Never auto-removes mastered groups.</summary>
    public bool RecordResult(string a, string b, bool correct)
    {
        a = (a ?? "").Trim();
        b = (b ?? "").Trim();
        if (!Valid(a) || !Valid(b) || Same(a, b)) return false;
        lock (_gate)
        {
            var index = _pairs.FindIndex(p => !p.IsMultiWord && MatchesPair(p, a, b));
            if (index < 0) index = _pairs.FindIndex(p => MatchesPair(p, a, b));
            if (index < 0) return false;
            _pairs[index] = ApplyOutcome(_pairs[index], correct, DateTimeOffset.Now, a, correct ? null : b);
            Save();
            return true;
        }
    }

    /// <summary>Records a quiz outcome against the matching stored group(s), updating both group and per-word weights. Never auto-removes.</summary>
    public int RecordWordResult(
        string word,
        IEnumerable<string> partners,
        bool correct,
        string? wrongChoice = null,
        string? groupKey = null,
        IEnumerable<string>? missedWords = null,
        IEnumerable<string>? masteredStepWords = null)
    {
        word = (word ?? "").Trim();
        if (!Valid(word) || partners == null) return 0;
        var partnerSet = partners
            .Where(p => Valid(p) && !Same(word, p))
            .Select(p => p.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        lock (_gate)
        {
            var updated = 0;
            var now = DateTimeOffset.Now;
            if (!string.IsNullOrEmpty(groupKey))
            {
                var exactIdx = _pairs.FindIndex(p => p.GroupKey == groupKey);
                if (exactIdx >= 0)
                {
                    _pairs[exactIdx] = ApplyOutcome(_pairs[exactIdx], correct, now, word, wrongChoice, missedWords, masteredStepWords);
                    Save();
                    return 1;
                }
            }
            if (partnerSet.Length == 0) return 0;
            for (var i = 0; i < _pairs.Count; i++)
            {
                var pair = _pairs[i];
                if (!partnerSet.Any(partner => MatchesPair(pair, word, partner))) continue;
                _pairs[i] = ApplyOutcome(pair, correct, now, word, wrongChoice, missedWords, masteredStepWords);
                updated++;
            }
            if (updated > 0) Save();
            return updated;
        }
    }

    /// <summary>Adds the pair (auto-merging overlapping groups), or removes it when already covered. Returns whether it is now added.</summary>
    public bool Toggle(string a, string b) => ToggleGroup([a, b], out _, out _);

    public static string[] NormalizeWords(IEnumerable<string>? words)
    {
        if (words == null) return [];
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var list = new List<string>();
        foreach (var raw in words)
        {
            var clean = (raw ?? "").Trim();
            if (!Valid(clean) || !seen.Add(clean)) continue;
            list.Add(clean);
            if (list.Count >= MaxGroupSize) break;
        }
        return list.ToArray();
    }

    public static string PairKey(string a, string b) => GroupKey([a, b]);

    public static string GroupKey(IEnumerable<string> words) =>
        string.Join('\u0001', words
            .Select(w => (w ?? "").Trim().ToLowerInvariant())
            .Where(w => w.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(w => w, StringComparer.Ordinal));

    private static bool Valid(string? word) => !string.IsNullOrWhiteSpace(word) && word.Trim().Length <= 40;
    private static bool Same(string a, string b) => a.Trim().Equals(b.Trim(), StringComparison.OrdinalIgnoreCase);
    private static bool MatchesPair(UserConfusionPair p, string a, string b) =>
        Valid(a) && Valid(b) && !Same(a, b) && p.ContainsWord(a) && p.ContainsWord(b);

    private void Publish()
    {
        var edges = new List<(string A, string B)>();
        foreach (var group in _pairs)
        {
            var members = group.MemberWords;
            for (var i = 0; i < members.Length; i++)
                for (var j = i + 1; j < members.Length; j++)
                    edges.Add((members[i], members[j]));
        }
        WordConfusionBank.SetUserPairs(edges);
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
            var temp = _path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(_pairs, Json));
            File.Move(temp, _path, true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // The pair still applies for this session; it is saved again with the next change.
        }
    }
}

/// <summary>「我的形近词」 wording, shared by both apps (the Mac view gets it with confusion.text).</summary>
public static class UserConfusionText
{
    public const string Add = "＋ 加入我的形近词";
    public const string Added = "✓ 我的形近词";
    public const string AddTooltip = "加入「我的形近词」：以后查这两个词时，对方会排在形近词最前面，例句自测也会把它放进选项里";
    public const string AddedTooltip = "已在「我的形近词」中，点击移除";

    /// <summary>The button under a wrong pick of a look-alike word in the sentence quiz.</summary>
    public static string QuizAdd(string answer, string chosen) => $"＋ 把 {answer} / {chosen} 加入我的形近词";
    public static string QuizAdded(string answer, string chosen) => $"✓ 已加入我的形近词：{answer} / {chosen}（点击移除）";

    // The 「我的形近词」 feature window, opened from the sidebar and 形近区分.
    public const string ListTitle = "我的形近词";
    public const string ListOpenTooltip = "管理自己的形近词组、浏览常用形近词并发起形近词抽测";
    public const string ListIntro = "支持把 2 个或多个易混形近词收藏为一组，抽测仅涉及已加入的形近词组并可自由多选分类范围；每组单题至多 7 个选项（超 7 词优先抽高权重词），当天做过的不重复抽。";
    public const string ListEmpty = "还没有加入形近词。点右上角「＋ 添加形近词」录入或快捷选词入组，或切换到「常用形近词」整组收藏，也可以在查词「形近区分」和例句自测中一键加入。";
    public const string ListSearch = "筛选单词、释义或巧记";
    public const string ListNoMatch = "没有符合当前筛选条件的形近词。";
    public const string Compare = "形近区分";
    public const string Remove = "移除";
    public const string CommonTab = "常用形近词";
    public const string CommonIntro = "精选常见易混形近词，支持按单词、释义或巧记搜索，可整组一键加入「我的形近词」后参与抽测。";
    public const string AddPairButton = "＋ 添加形近词";
    public const string QuizButton = "形近词抽测";
    public const string PracticeGroup = "练这组";
    public const string QuizCommonButton = "抽测常用形近词";
    public const string QuizMineButton = "抽测我的形近词";
    public static string ListCount(int count) => $"共 {count} 组";
    public static string AddedOn(DateTimeOffset added) => $"{added.LocalDateTime:yyyy-MM-dd} 加入";
    public static string FormatGroup(IEnumerable<string> words)
    {
        var arr = words.Where(w => !string.IsNullOrWhiteSpace(w)).ToArray();
        return arr.Length <= 4 ? string.Join(" / ", arr) : $"{string.Join(" / ", arr.Take(3))} 等 {arr.Length} 词";
    }
    public static string Removed(string a, string b) => $"已从我的形近词移除 {a} / {b}。";
    public static string RemovedGroup(IEnumerable<string> words) => $"已从我的形近词移除 {FormatGroup(words)}。";
    public static string AddedMessage(string a, string b) => $"已将 {a} / {b} 加入我的形近词。";
    public static string AddedGroupMessage(IEnumerable<string> words) => $"已将 {FormatGroup(words)} 加入我的形近词。";
    public static string MergedGroupMessage(IEnumerable<string> words) => $"检测到相同单词，已自动合并为：{FormatGroup(words)}。";
    public static string UpdatedGroupMessage(IEnumerable<string> words) => $"已更新形近词组：{FormatGroup(words)}。";
    public static string AlreadyExistsMessage(string a, string b) => $"{a} / {b} 已在我的形近词中。";
    public static string AlreadyExistsGroupMessage(IEnumerable<string> words) => $"{FormatGroup(words)} 已在我的形近词中。";

    public static object ForClient() => new
    {
        add = Add, added = Added, addTooltip = AddTooltip, addedTooltip = AddedTooltip,
        quizAdd = QuizAdd("{answer}", "{chosen}"), quizAdded = QuizAdded("{answer}", "{chosen}"),
        listTitle = ListTitle, listOpenTooltip = ListOpenTooltip, listIntro = ListIntro,
        listEmpty = ListEmpty, listSearch = ListSearch, listNoMatch = ListNoMatch, compare = Compare, remove = Remove,
        commonTab = CommonTab, commonIntro = CommonIntro, addPairButton = AddPairButton,
        quizButton = QuizButton, practiceGroup = PracticeGroup,
        quizCommonButton = QuizCommonButton, quizMineButton = QuizMineButton,
        listCount = ListCount(0).Replace("0", "{count}"), removed = Removed("{a}", "{b}"),
        addedMessage = AddedMessage("{a}", "{b}"), alreadyExistsMessage = AlreadyExistsMessage("{a}", "{b}")
    };
}
