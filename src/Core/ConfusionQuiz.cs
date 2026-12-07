using System.Text.RegularExpressions;

namespace MemoLex.Core;

public static class ConfusionQuizMode
{
    public const string MeaningToWord = "meaning-to-word";
    public const string WordToMeaning = "word-to-meaning";
    public const string Spelling = "spelling";
    public const string Mixed = "mixed";

    public static string Normalize(string? mode) => (mode ?? "").Trim().ToLowerInvariant() switch
    {
        WordToMeaning => WordToMeaning,
        Spelling => Spelling,
        Mixed => Mixed,
        _ => MeaningToWord
    };

    public static string Label(string? mode) => Normalize(mode) switch
    {
        WordToMeaning => "看词选义",
        Spelling => "拼写区分",
        Mixed => "混合抽测",
        _ => "看义选词"
    };
}

public static class ConfusionQuizScope
{
    public const string Mine = "mine";
    public const string Common = "common";
    public const string Group = "group";
}

public sealed record ConfusionQuizOption(
    string Word,
    string Phonetic,
    string Meaning,
    string PromptMeaning,
    string Hook,
    bool IsPartner);

public sealed record ConfusionQuizDiffPair(
    string PartnerWord,
    string PartnerMeaning,
    string PartnerHook,
    LetterSpan[] AnswerSpans,
    LetterSpan[] PartnerSpans);

public sealed record ConfusionSpellingStep(
    string Word,
    string Phonetic,
    string Meaning,
    string PromptMeaning,
    string SpellingHint);

public sealed record ConfusionQuizQuestion(
    string Id,
    string Kind,
    string AnswerWord,
    string AnswerPhonetic,
    string AnswerMeaning,
    string PromptMeaning,
    string AnswerHook,
    string GroupAnchor,
    string[] SourcePartners,
    ConfusionQuizOption[] Options,
    ConfusionQuizDiffPair[] Diffs,
    string SpellingHint,
    bool IsInMyConfusions,
    string? GroupKey = null,
    ConfusionSpellingStep[]? SpellingSteps = null);

public sealed record QuickSimilarCandidate(
    string Word,
    string Meaning,
    string SourceTag);

public sealed record GroupMemberDisplay(
    string Word,
    string Meaning,
    int Weight,
    LetterSpan[] DiffSpans);

public sealed record ConfusionQuizRound(
    string Title,
    string Scope,
    string Mode,
    int PoolPairCount,
    ConfusionQuizQuestion[] Questions);

public sealed record CommonConfusionMemberView(
    string Word,
    string Meaning,
    string Hook,
    LetterSpan[] DiffSpans);

public sealed record CommonConfusionGroupView(
    int Index,
    string SharedAnchor,
    CommonConfusionMemberView[] Members,
    bool IsTwoWordPair,
    bool IsAddedToMine);

public static partial class ConfusionQuiz
{
    public const int MaxChoices = 4;
    public const int MaxMineChoices = 7;
    public const int MaxCommonAllLimit = 30;

    [GeneratedRegex(@"\b(?:n|v|vt|vi|adj|adv|prep|conj|pron|num|art|interj|abbr)\.\s*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PosTagPattern();

    [GeneratedRegex(@"[a-zA-Z]{2,}", RegexOptions.CultureInvariant)]
    private static partial Regex LatinWordPattern();

    private static readonly HashSet<string> CommonBigrams =
        ["状态", "性质", "事物", "行为", "动作", "过程", "结果", "东西", "有关", "相关", "方面", "能够", "可以", "进行", "使得", "使成", "成为", "一种", "一个", "某种", "具有", "表示"];
    private static readonly HashSet<char> BigramFiller = [.. "的地得之或与和及等某这那其些着了把被将也所以于在中里"];

    /// <summary>
    /// Builds a quiz round from 「我的形近词」 pairs.
    /// Strictly prioritizes higher-weight weak pairs first (random tie-break within equal weight),
    /// and skips pairs already tested today when <paramref name="excludeTestedToday"/> is true.
    /// </summary>
    public static async Task<ConfusionQuizRound?> BuildMineAsync(
        IReadOnlyList<UserConfusionPair> pairs,
        LocalDictionary dictionary,
        RelatedWords? relatedWords = null,
        MnemonicStore? mnemonics = null,
        string? accountKey = null,
        string mode = ConfusionQuizMode.MeaningToWord,
        int questionCount = 10,
        Random? random = null,
        bool excludeTestedToday = true,
        DateTimeOffset? now = null,
        CancellationToken cancellationToken = default)
    {
        if (pairs == null || pairs.Count == 0) return null;
        random ??= Random.Shared;
        var current = now ?? DateTimeOffset.Now;
        var eligiblePairs = excludeTestedToday
            ? pairs.Where(p => !p.IsTestedToday(current)).ToArray()
            : pairs.ToArray();
        if (eligiblePairs.Length == 0) return null;

        var normalizedMode = ConfusionQuizMode.Normalize(mode);

        // Strictly highest weight first, with random tie-break among equal weights; 1 question per user group.
        var orderedGroups = eligiblePairs
            .OrderByDescending(p => p.SamplingWeight)
            .ThenByDescending(p => p.EffectiveWeight)
            .ThenByDescending(p => p.RemainingToMaster)
            .ThenBy(_ => random.Next())
            .ToList();

        var limit = questionCount <= 0 ? orderedGroups.Count : Math.Min(questionCount, orderedGroups.Count);
        var questions = new List<ConfusionQuizQuestion>(limit);
        var usedAnswers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var group in orderedGroups)
        {
            if (questions.Count >= limit) break;
            cancellationToken.ThrowIfCancellationRequested();

            var members = group.MemberWords;
            if (members.Length < 2) continue;

            // Step 1: Select the active pool for this group (up to 7 words; if >7, prioritize higher-weight words).
            var weightRanked = members
                .OrderByDescending(w => group.WordSamplingWeight(w))
                .ThenByDescending(w => group.WordWeight(w))
                .ThenBy(_ => random.Next())
                .ToArray();
            var poolSize = Math.Min(MaxMineChoices, weightRanked.Length);
            var activePool = weightRanked[..poolSize];
            var reserve = weightRanked[poolSize..];

            // Step 2: Randomly draw the target word from the active pool (preferring words not yet quizzed in this round).
            var targetCandidates = activePool
                .OrderBy(w => usedAnswers.Contains(w) ? 1 : 0)
                .ThenBy(_ => random.Next())
                .Concat(reserve.OrderBy(w => usedAnswers.Contains(w) ? 1 : 0).ThenBy(_ => random.Next()))
                .ToArray();

            foreach (var target in targetCandidates)
            {
                // Draw distractors strictly from THIS group: remaining words in the active pool first, then reserve as backfill.
                var orderedPartners = activePool
                    .Where(w => !w.Equals(target, StringComparison.OrdinalIgnoreCase))
                    .Concat(reserve.Where(w => !w.Equals(target, StringComparison.OrdinalIgnoreCase)))
                    .ToList();
                if (orderedPartners.Count == 0) continue;

                var sharedGroup = orderedPartners
                    .Select(p => WordConfusionBank.FindSharedGroup(target, p))
                    .FirstOrDefault(g => g != null);
                var anchor = sharedGroup?.SharedAnchor
                    ?? (members.Length <= 3
                        ? string.Join(" / ", members)
                        : $"{string.Join(" / ", members.Take(3))} 等 {members.Length} 词");

                var q = await BuildQuestionAsync(
                    target,
                    orderedPartners,
                    anchor,
                    sharedGroup,
                    dictionary,
                    relatedWords: null,
                    mnemonics,
                    accountKey,
                    isInMyConfusions: true,
                    normalizedMode,
                    random,
                    cancellationToken,
                    strictPartnersOnly: true,
                    maxChoices: MaxMineChoices,
                    preservePartnerOrder: true,
                    groupKey: group.GroupKey);
                if (q != null)
                {
                    usedAnswers.Add(q.AnswerWord);
                    questions.Add(q);
                    break;
                }
            }
        }

        if (questions.Count == 0) return null;
        return new ConfusionQuizRound(
            Title: "我的形近词 · 抽测",
            Scope: ConfusionQuizScope.Mine,
            Mode: normalizedMode,
            PoolPairCount: eligiblePairs.Length,
            Questions: questions.ToArray());
    }

    /// <summary>Builds a quiz round from common look-alike groups (WordConfusionBank).</summary>
    public static async Task<ConfusionQuizRound?> BuildCommonAsync(
        IReadOnlyList<ConfusionGroup> groups,
        LocalDictionary dictionary,
        RelatedWords? relatedWords = null,
        MnemonicStore? mnemonics = null,
        string? accountKey = null,
        UserConfusionStore? myConfusions = null,
        string mode = ConfusionQuizMode.MeaningToWord,
        int questionCount = 10,
        string? title = null,
        Random? random = null,
        CancellationToken cancellationToken = default)
    {
        if (groups == null || groups.Count == 0) return null;
        random ??= Random.Shared;
        var normalizedMode = ConfusionQuizMode.Normalize(mode);

        var maxQuestions = questionCount <= 0
            ? Math.Min(MaxCommonAllLimit, groups.Sum(g => g.Members.Length))
            : Math.Clamp(questionCount, 1, 50);

        var shuffledGroups = groups.OrderBy(_ => random.Next()).ToList();
        var usedWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var questions = new List<ConfusionQuizQuestion>(maxQuestions);

        // Pass 1: at most 1 word per group so a round covers as many distinct look-alike groups as possible.
        foreach (var group in shuffledGroups)
        {
            if (questions.Count >= maxQuestions) break;
            cancellationToken.ThrowIfCancellationRequested();
            var candidates = group.Members.Select(m => m.Word).OrderBy(_ => random.Next()).ToArray();
            foreach (var target in candidates)
            {
                if (!usedWords.Add(target)) continue;
                var partners = group.Members.Select(m => m.Word)
                    .Where(w => !w.Equals(target, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(_ => random.Next())
                    .ToArray();
                var inMine = myConfusions != null && partners.Any(p => myConfusions.Contains(target, p));
                var q = await BuildQuestionAsync(
                    target, partners, group.SharedAnchor, group,
                    dictionary, relatedWords, mnemonics, accountKey,
                    inMine, normalizedMode, random, cancellationToken);
                if (q != null)
                {
                    questions.Add(q);
                    break;
                }
            }
        }

        // Pass 2: if caller filtered down to only a few groups, fill remaining slots with other members.
        if (questions.Count < maxQuestions)
        {
            foreach (var group in shuffledGroups)
            {
                if (questions.Count >= maxQuestions) break;
                foreach (var member in group.Members.OrderBy(_ => random.Next()))
                {
                    if (questions.Count >= maxQuestions) break;
                    cancellationToken.ThrowIfCancellationRequested();
                    if (!usedWords.Add(member.Word)) continue;
                    var partners = group.Members.Select(m => m.Word)
                        .Where(w => !w.Equals(member.Word, StringComparison.OrdinalIgnoreCase))
                        .OrderBy(_ => random.Next())
                        .ToArray();
                    var inMine = myConfusions != null && partners.Any(p => myConfusions.Contains(member.Word, p));
                    var q = await BuildQuestionAsync(
                        member.Word, partners, group.SharedAnchor, group,
                        dictionary, relatedWords, mnemonics, accountKey,
                        inMine, normalizedMode, random, cancellationToken);
                    if (q != null) questions.Add(q);
                }
            }
        }

        if (questions.Count == 0) return null;
        return new ConfusionQuizRound(
            Title: title ?? "常用形近词 · 抽测",
            Scope: groups.Count == 1 ? ConfusionQuizScope.Group : ConfusionQuizScope.Common,
            Mode: normalizedMode,
            PoolPairCount: groups.Count,
            Questions: questions.ToArray());
    }

    /// <summary>Builds a focused drill for a single common look-alike group.</summary>
    public static Task<ConfusionQuizRound?> BuildGroupAsync(
        ConfusionGroup group,
        LocalDictionary dictionary,
        RelatedWords? relatedWords = null,
        MnemonicStore? mnemonics = null,
        string? accountKey = null,
        UserConfusionStore? myConfusions = null,
        string mode = ConfusionQuizMode.MeaningToWord,
        int questionCount = 0,
        Random? random = null,
        CancellationToken cancellationToken = default)
    {
        var count = questionCount > 0 ? questionCount : group.Members.Length;
        var head = string.Join(" / ", group.Members.Take(3).Select(m => m.Word)) + (group.Members.Length > 3 ? " …" : "");
        return BuildCommonAsync(
            [group], dictionary, relatedWords, mnemonics, accountKey, myConfusions,
            mode, count, title: $"形近组抽测 · {head}", random, cancellationToken);
    }

    /// <summary>Rebuilds a retry round from the questions missed in the previous round.</summary>
    public static async Task<ConfusionQuizRound?> BuildRetryAsync(
        IReadOnlyList<ConfusionQuizQuestion> missedQuestions,
        LocalDictionary dictionary,
        RelatedWords? relatedWords = null,
        MnemonicStore? mnemonics = null,
        string? accountKey = null,
        UserConfusionStore? myConfusions = null,
        string mode = ConfusionQuizMode.MeaningToWord,
        string? title = null,
        Random? random = null,
        CancellationToken cancellationToken = default)
    {
        if (missedQuestions == null || missedQuestions.Count == 0) return null;
        random ??= Random.Shared;
        var normalizedMode = ConfusionQuizMode.Normalize(mode);
        var questions = new List<ConfusionQuizQuestion>(missedQuestions.Count);

        foreach (var prev in missedQuestions.OrderBy(_ => random.Next()))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var sharedGroup = prev.SourcePartners
                .Select(p => WordConfusionBank.FindSharedGroup(prev.AnswerWord, p))
                .FirstOrDefault(g => g != null)
                ?? WordConfusionBank.FindGroup(prev.AnswerWord);
            var inMine = prev.IsInMyConfusions || (myConfusions != null && prev.SourcePartners.Any(p => myConfusions.Contains(prev.AnswerWord, p)));
            var rebuilt = await BuildQuestionAsync(
                prev.AnswerWord,
                prev.SourcePartners,
                prev.GroupAnchor,
                sharedGroup,
                dictionary,
                inMine ? null : relatedWords,
                mnemonics,
                accountKey,
                inMine,
                normalizedMode,
                random,
                cancellationToken,
                strictPartnersOnly: inMine,
                maxChoices: inMine ? MaxMineChoices : MaxChoices,
                preservePartnerOrder: inMine,
                groupKey: prev.GroupKey);
            if (rebuilt != null) questions.Add(rebuilt);
        }

        if (questions.Count == 0) return null;
        return new ConfusionQuizRound(
            Title: title ?? "形近词错题 · 重练",
            Scope: ConfusionQuizScope.Mine,
            Mode: normalizedMode,
            PoolPairCount: questions.Count,
            Questions: questions.ToArray());
    }

    /// <summary>Builds display-ready cards for all curated common look-alike groups.</summary>
    public static IReadOnlyList<CommonConfusionGroupView> BuildCommonGroupViews(
        LocalDictionary dictionary,
        UserConfusionStore? myConfusions = null)
    {
        var groups = WordConfusionBank.AllGroups;
        var views = new List<CommonConfusionGroupView>(groups.Count);
        for (var i = 0; i < groups.Count; i++)
        {
            var g = groups[i];
            var anchorWord = g.Members[0].Word;
            var secondWord = g.Members.Length > 1 ? g.Members[1].Word : "";
            var members = new CommonConfusionMemberView[g.Members.Length];
            var groupWords = g.Members.Select(m => m.Word).ToArray();
            var fallbackGroupSpans = g.Members.Length >= 3
                ? WordContrast.BuildGroupSpellingSpans(groupWords, g)
                : null;
            for (var j = 0; j < g.Members.Length; j++)
            {
                var m = g.Members[j];
                var meaning = CompactMeaning(dictionary.Lookup(m.Word)?.DisplayMeaning);
                LetterSpan[] spans;
                if (g.Members.Length == 2)
                {
                    var (s0, s1, _) = WordContrast.BuildPairwiseSpellingComparison(anchorWord, secondWord, g);
                    spans = j == 0 ? s0 : s1;
                }
                else if (m.HighlightPart is { Length: > 0 } part)
                {
                    var commonPrefix = g.Members
                        .Where(other => !other.Word.Equals(m.Word, StringComparison.OrdinalIgnoreCase))
                        .Select(other => CommonPrefixLength(m.Word, other.Word))
                        .DefaultIfEmpty(0)
                        .Max();
                    spans = HighlightSubstring(m.Word, part, commonPrefix);
                }
                else if (fallbackGroupSpans != null && j < fallbackGroupSpans.Length)
                {
                    spans = fallbackGroupSpans[j];
                }
                else
                {
                    spans = [new LetterSpan(m.Word, false)];
                }
                members[j] = new CommonConfusionMemberView(m.Word, meaning, m.Hook, spans);
            }
            var isPair = g.Members.Length == 2;
            var added = myConfusions != null && myConfusions.ContainsGroup(groupWords);
            views.Add(new CommonConfusionGroupView(i, g.SharedAnchor, members, isPair, added));
        }
        return views;
    }

    /// <summary>Computes multi-word LCS-aligned diff spans and compact meanings for a user confusion group.</summary>
    public static GroupMemberDisplay[] BuildGroupMemberDisplays(UserConfusionPair group, LocalDictionary dictionary)
    {
        var words = group.MemberWords;
        if (words.Length == 0) return [];
        var sharedGroup = words.Length == 2 ? WordConfusionBank.FindSharedGroup(words[0], words[1]) : null;
        var allSpans = WordContrast.BuildGroupSpellingSpans(words, sharedGroup);
        var result = new GroupMemberDisplay[words.Length];
        for (var i = 0; i < words.Length; i++)
        {
            var word = words[i];
            var meaning = CompactMeaning(dictionary.Lookup(word)?.DisplayMeaning);
            var spans = i < allSpans.Length ? allSpans[i] : [new LetterSpan(word, false)];
            result[i] = new GroupMemberDisplay(word, meaning, group.WordWeight(word), spans);
        }
        return result;
    }

    /// <summary>
    /// Suggests both look-alike (形近词) and derivative (派生词) candidate words to quickly add into a group in 「我的形近词」.
    /// Aggregates across all seeds fairly (curated first, then multi-seed consensus, then round-robin by rank across every seed)
    /// and reserves dedicated slots for BOTH categories so neither category nor later seeds are crowded out.
    /// </summary>
    public static async Task<IReadOnlyList<QuickSimilarCandidate>> SuggestSimilarForGroupAsync(
        IReadOnlyList<string> seedWords,
        LocalDictionary dictionary,
        RelatedWords? relatedWords,
        int maxSimilar = int.MaxValue,
        int maxDerivatives = 20,
        CancellationToken cancellationToken = default)
    {
        var seeds = UserConfusionStore.NormalizeWords(seedWords);
        if (seeds.Length == 0 || (maxSimilar <= 0 && maxDerivatives <= 0)) return [];

        var excluded = new HashSet<string>(seeds, StringComparer.OrdinalIgnoreCase);
        var simCandidates = new Dictionary<string, (string Word, string Meaning, bool Curated, int Hits, int BestRank, int FirstOrder)>(StringComparer.OrdinalIgnoreCase);
        var derivCandidates = new Dictionary<string, (string Word, string Meaning, int Hits, int BestRank, int FirstOrder)>(StringComparer.OrdinalIgnoreCase);
        var seq = 0;

        (string Canonical, string Meaning)? ResolveCandidate(string rawWord)
        {
            var clean = (rawWord ?? "").Trim();
            if (clean.Length < 2 || clean.Length > 40 || !clean.Any(char.IsAsciiLetter)) return null;
            var entry = dictionary.Lookup(clean);
            var canonical = entry?.word ?? clean;
            if (excluded.Contains(canonical) || excluded.Contains(clean)) return null;
            var meaning = CompactMeaning(entry?.DisplayMeaning);
            if (meaning.Length == 0) return null;
            return (canonical, meaning);
        }

        void RecordSimilar(string rawWord, bool curated, int rank)
        {
            if (maxSimilar <= 0) return;
            var resolved = ResolveCandidate(rawWord);
            if (resolved is not { } r) return;
            if (simCandidates.TryGetValue(r.Canonical, out var prev))
            {
                simCandidates[r.Canonical] = (
                    prev.Word,
                    prev.Meaning,
                    prev.Curated || curated,
                    prev.Hits + 1,
                    Math.Min(prev.BestRank, rank),
                    prev.FirstOrder);
            }
            else
            {
                simCandidates[r.Canonical] = (r.Canonical, r.Meaning, curated, 1, rank, seq++);
            }
        }

        void RecordDerivative(string rawWord, int rank)
        {
            if (maxDerivatives <= 0) return;
            var resolved = ResolveCandidate(rawWord);
            if (resolved is not { } r) return;
            if (derivCandidates.TryGetValue(r.Canonical, out var prev))
            {
                derivCandidates[r.Canonical] = (
                    prev.Word,
                    prev.Meaning,
                    prev.Hits + 1,
                    Math.Min(prev.BestRank, rank),
                    prev.FirstOrder);
            }
            else
            {
                derivCandidates[r.Canonical] = (r.Canonical, r.Meaning, 1, rank, seq++);
            }
        }

        // Query up to 6 seeds (most recent first, always keeping the first seed covered).
        var orderedSeeds = seeds.Length <= 6
            ? seeds.Reverse().ToArray()
            : seeds.Reverse().Take(5).Append(seeds[0]).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

        // Priority 1 (形近词): curated look-alike siblings from WordConfusionBank across all seeds.
        foreach (var seed in orderedSeeds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var rank = 0;
            var curated = WordConfusionBank.FindGroup(seed);
            if (curated != null)
            {
                foreach (var member in curated.Members)
                    RecordSimilar(member.Word, curated: true, rank++);
            }
            foreach (var sib in WordConfusionBank.GetSiblings(seed))
                RecordSimilar(sib, curated: true, rank++);
        }

        // Priority 2 (形近词 + 派生词): offline RelatedWords across every selected seed so no single seed crowds out others.
        if (relatedWords is { Available: true })
        {
            foreach (var seed in orderedSeeds)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var (simWords, derivWords) = await relatedWords.LookupQuickPickAsync(seed, maxSimilar: int.MaxValue, maxDerivatives: 16, cancellationToken);
                    for (var i = 0; i < simWords.Count; i++)
                        RecordSimilar(simWords[i].Word, curated: false, rank: i);
                    for (var i = 0; i < derivWords.Count; i++)
                        RecordDerivative(derivWords[i].Word, rank: i);
                }
                catch (OperationCanceledException) { throw; }
                catch { }
            }
        }

        var similarList = simCandidates.Values
            .OrderByDescending(c => c.Curated ? 1 : 0)
            .ThenByDescending(c => c.Hits)
            .ThenBy(c => c.BestRank)
            .ThenBy(c => c.FirstOrder)
            .Take(Math.Max(0, maxSimilar))
            .Select(c => new QuickSimilarCandidate(c.Word, c.Meaning, "形近"))
            .ToList();

        var pickedSimilar = new HashSet<string>(similarList.Select(c => c.Word), StringComparer.OrdinalIgnoreCase);

        var derivativeList = derivCandidates.Values
            .Where(c => !pickedSimilar.Contains(c.Word))
            .OrderByDescending(c => c.Hits)
            .ThenBy(c => c.BestRank)
            .ThenBy(c => c.FirstOrder)
            .Take(Math.Max(0, maxDerivatives))
            .Select(c => new QuickSimilarCandidate(c.Word, c.Meaning, "派生"))
            .ToList();

        similarList.AddRange(derivativeList);
        return similarList;
    }

    public static string FormatSpellingMask(string word)
    {
        var w = (word ?? "").Trim();
        if (w.Length <= 2) return new string('_', w.Length);
        return w[0] + " " + string.Join(" ", Enumerable.Repeat("_", w.Length - 2)) + " " + w[^1];
    }

    private static async Task<ConfusionQuizQuestion?> BuildQuestionAsync(
        string answerRaw,
        IReadOnlyList<string> directPartners,
        string groupAnchor,
        ConfusionGroup? sharedGroup,
        LocalDictionary dictionary,
        RelatedWords? relatedWords,
        MnemonicStore? mnemonics,
        string? accountKey,
        bool isInMyConfusions,
        string requestedMode,
        Random random,
        CancellationToken cancellationToken,
        bool strictPartnersOnly = false,
        int maxChoices = MaxChoices,
        bool preservePartnerOrder = false,
        string? groupKey = null)
    {
        var choiceCap = Math.Clamp(maxChoices, 2, MaxMineChoices);
        var answerEntry = dictionary.Lookup(answerRaw);
        var answerWord = answerEntry?.word ?? answerRaw.Trim();
        var answerRawMeaning = answerEntry?.DisplayMeaning ?? "";
        var answerHook = ResolveHook(answerWord, sharedGroup, mnemonics, accountKey);
        var answerPrompt = BuildPromptMeaning(answerRawMeaning, answerHook, answerWord, answerEntry?.exchange);
        if (answerPrompt.Length < 2) return null;

        var answerMeaning = CompactMeaning(answerRawMeaning);
        if (answerMeaning.Length == 0) answerMeaning = answerPrompt;
        var answerPhonetic = FormatPhonetic(answerEntry?.phonetic);
        var answerOption = new ConfusionQuizOption(
            answerWord, answerPhonetic, answerMeaning, answerPrompt, answerHook, IsPartner: false);

        var picked = new List<ConfusionQuizOption> { answerOption };
        var seenWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { answerWord };
        var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { SpellingKey(answerWord) };
        var directPartnerSet = new HashSet<string>(directPartners, StringComparer.OrdinalIgnoreCase);

        bool TryAddCandidate(string candidateRaw, bool isDirectPartner, bool strictConflictCheck)
        {
            if (picked.Count >= choiceCap) return false;
            var clean = (candidateRaw ?? "").Trim();
            if (clean.Length == 0 || !seenWords.Add(clean)) return false;

            var entry = dictionary.Lookup(clean);
            var word = entry?.word ?? clean;
            if (!word.Equals(clean, StringComparison.OrdinalIgnoreCase) && !seenWords.Add(word)) return false;

            var key = SpellingKey(word);
            if (!isDirectPartner && !seenKeys.Add(key)) return false;
            seenKeys.Add(key);

            var rawMeaning = entry?.DisplayMeaning ?? "";
            var hook = ResolveHook(word, sharedGroup, mnemonics, accountKey);
            var prompt = BuildPromptMeaning(rawMeaning, hook, word, entry?.exchange);
            if (prompt.Length < 2) return false;

            var compact = CompactMeaning(rawMeaning);
            if (compact.Length == 0) compact = prompt;

            if (strictConflictCheck && picked.Any(existing => MeaningsClash(existing, prompt, compact)))
                return false;

            // Even for direct user pairs, avoid identical prompt text in word-to-meaning mode by expanding if possible.
            if (!strictConflictCheck && picked.Any(e => e.PromptMeaning == prompt))
            {
                var expanded = ExpandDistinctPrompt(rawMeaning, word, entry?.exchange);
                if (expanded.Length >= 2 && !picked.Any(e => e.PromptMeaning == expanded))
                    prompt = expanded;
            }

            picked.Add(new ConfusionQuizOption(
                word, FormatPhonetic(entry?.phonetic), compact, prompt, hook, isDirectPartner));
            return true;
        }

        // Priority 1: direct paired partners (always first, light conflict filter so user groups stay together).
        if (preservePartnerOrder)
        {
            foreach (var partner in directPartners)
                TryAddCandidate(partner, isDirectPartner: true, strictConflictCheck: false);
        }
        else if (directPartners.Count > 0)
        {
            TryAddCandidate(directPartners[0], isDirectPartner: true, strictConflictCheck: false);
            foreach (var partner in directPartners.Skip(1).OrderBy(_ => random.Next()))
                TryAddCandidate(partner, isDirectPartner: true, strictConflictCheck: false);
        }

        if (!strictPartnersOnly)
        {
            // Priority 2: other curated siblings of this word (strict synonym/variant conflict check).
            if (picked.Count < choiceCap)
            {
                foreach (var sib in WordConfusionBank.GetSiblings(answerWord).OrderBy(_ => random.Next()))
                {
                    if (picked.Count >= choiceCap) break;
                    TryAddCandidate(sib, isDirectPartner: directPartnerSet.Contains(sib), strictConflictCheck: true);
                }
            }

            // Priority 3: algorithmic look-alike words from RelatedWords so 2-word pairs can become rich 3-4 option drills.
            if (picked.Count < choiceCap && relatedWords is { Available: true })
            {
                try
                {
                    var rel = await relatedWords.LookupAsync(answerWord, cancellationToken);
                    foreach (var sim in rel.Similar)
                    {
                        if (picked.Count >= choiceCap) break;
                        TryAddCandidate(sim.Word, isDirectPartner: directPartnerSet.Contains(sim.Word), strictConflictCheck: true);
                    }
                }
                catch (OperationCanceledException) { throw; }
                catch { /* Ignore lookup fallback errors; direct partners are already included. */ }
            }
        }

        // Ensure at least 1 other look-alike word exists for choice modes; spelling mode also needs a partner reference.
        var partnerOptions = picked.Skip(1).ToList();
        if (partnerOptions.Count == 0) return null;

        var kind = ChooseQuestionKind(requestedMode, picked.Count, random);
        var options = kind == ConfusionQuizMode.Spelling
            ? Array.Empty<ConfusionQuizOption>()
            : picked.OrderBy(_ => random.Next()).ToArray();

        // Build letter-diff explanations: for multi-word groups align across all words consistently; in spelling mode cover all spelled partners.
        var diffLimit = kind == ConfusionQuizMode.Spelling ? MaxMineChoices - 1 : 3;
        var directDiffs = partnerOptions.Where(o => o.IsPartner).Take(diffLimit).ToArray();
        var diffTargets = directDiffs.Length > 0 ? directDiffs : partnerOptions.Take(1).ToArray();
        var diffs = new ConfusionQuizDiffPair[diffTargets.Length];
        if (diffTargets.Length >= 2)
        {
            var groupWords = new string[diffTargets.Length + 1];
            groupWords[0] = answerWord;
            for (var i = 0; i < diffTargets.Length; i++) groupWords[i + 1] = diffTargets[i].Word;
            var groupSpans = WordContrast.BuildGroupSpellingSpans(groupWords, sharedGroup);
            for (var i = 0; i < diffTargets.Length; i++)
            {
                var partner = diffTargets[i];
                diffs[i] = new ConfusionQuizDiffPair(
                    partner.Word,
                    partner.Meaning,
                    partner.Hook,
                    groupSpans[0],
                    groupSpans[i + 1]);
            }
        }
        else
        {
            for (var i = 0; i < diffTargets.Length; i++)
            {
                var partner = diffTargets[i];
                var pairGroup = WordConfusionBank.FindSharedGroup(answerWord, partner.Word) ?? sharedGroup;
                var (ansSpans, partSpans, _) = WordContrast.BuildPairwiseSpellingComparison(answerWord, partner.Word, pairGroup);
                diffs[i] = new ConfusionQuizDiffPair(
                    partner.Word,
                    partner.Meaning,
                    partner.Hook,
                    ansSpans,
                    partSpans);
            }
        }

        var sourcePartners = partnerOptions
            .OrderByDescending(o => o.IsPartner ? 1 : 0)
            .Select(o => o.Word)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        static string BuildSpellingHintFor(string stepWord, IEnumerable<ConfusionQuizOption> others)
        {
            var otherArr = others.ToArray();
            var cues = otherArr
                .OrderByDescending(o => o.IsPartner ? 1 : 0)
                .Select(o => ShortChineseCue(o.PromptMeaning, o.Meaning))
                .Where(c => c.Length > 0)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            if (cues.Length == 0) return $"{stepWord.Length} 个字母";
            var cuePreview = cues.Length <= 3
                ? string.Join(" / ", cues)
                : $"{string.Join(" / ", cues.Take(3))} 等 {otherArr.Length} 词";
            return $"{stepWord.Length} 个字母 · 易混词词义：{cuePreview}";
        }

        var primaryPartner = sourcePartners[0];
        var spellingHint = BuildSpellingHintFor(answerWord, partnerOptions);

        // In spelling mode, chain the current word followed by the remaining words in this group (already ordered by weight DESC).
        ConfusionSpellingStep[]? spellingSteps = null;
        if (kind == ConfusionQuizMode.Spelling)
        {
            var stepOptions = new List<ConfusionQuizOption>(picked.Count) { answerOption };
            foreach (var p in partnerOptions)
            {
                if (p.IsPartner) stepOptions.Add(p);
            }
            if (stepOptions.Count == 1 && partnerOptions.Count > 0)
                stepOptions.Add(partnerOptions[0]);

            spellingSteps = new ConfusionSpellingStep[stepOptions.Count];
            for (var i = 0; i < stepOptions.Count; i++)
            {
                var cur = stepOptions[i];
                var others = stepOptions.Where((_, idx) => idx != i);
                spellingSteps[i] = new ConfusionSpellingStep(
                    cur.Word,
                    cur.Phonetic,
                    cur.Meaning,
                    cur.PromptMeaning,
                    i == 0 ? spellingHint : BuildSpellingHintFor(cur.Word, others));
            }
        }

        return new ConfusionQuizQuestion(
            Id: $"{answerWord.ToLowerInvariant()}|{primaryPartner.ToLowerInvariant()}|{kind}",
            Kind: kind,
            AnswerWord: answerWord,
            AnswerPhonetic: answerPhonetic,
            AnswerMeaning: answerMeaning,
            PromptMeaning: answerPrompt,
            AnswerHook: answerHook,
            GroupAnchor: groupAnchor,
            SourcePartners: sourcePartners,
            Options: options,
            Diffs: diffs,
            SpellingHint: spellingHint,
            IsInMyConfusions: isInMyConfusions,
            GroupKey: groupKey,
            SpellingSteps: spellingSteps);
    }

    private static string ChooseQuestionKind(string requestedMode, int choiceCount, Random random)
    {
        if (requestedMode != ConfusionQuizMode.Mixed) return requestedMode;
        var roll = random.NextDouble();
        if (choiceCount <= 2)
        {
            if (roll < 0.40) return ConfusionQuizMode.MeaningToWord;
            if (roll < 0.70) return ConfusionQuizMode.WordToMeaning;
            return ConfusionQuizMode.Spelling;
        }
        if (roll < 0.50) return ConfusionQuizMode.MeaningToWord;
        if (roll < 0.80) return ConfusionQuizMode.WordToMeaning;
        return ConfusionQuizMode.Spelling;
    }

    private static string ResolveHook(string word, ConfusionGroup? sharedGroup, MnemonicStore? mnemonics, string? accountKey)
    {
        var fromShared = sharedGroup?.Members.FirstOrDefault(m => m.Word.Equals(word, StringComparison.OrdinalIgnoreCase))?.Hook;
        if (!string.IsNullOrWhiteSpace(fromShared)) return fromShared.Trim();
        var fromBank = WordConfusionBank.FindHook(word)?.Hook;
        if (!string.IsNullOrWhiteSpace(fromBank)) return fromBank.Trim();
        var fromMnemonic = mnemonics?.Get(word, accountKey).FirstOrDefault()?.Text;
        if (string.IsNullOrWhiteSpace(fromMnemonic)) return "";
        var firstLine = fromMnemonic.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault() ?? "";
        var clean = Regex.Replace(firstLine, @"\s+", " ").Trim();
        return clean.Length <= 90 ? clean : clean[..87] + "…";
    }

    private static string BuildPromptMeaning(string rawMeaning, string fallbackHook, string word, string? exchange)
    {
        var candidate = CleanForPrompt(rawMeaning, word, exchange, maxClauses: 2, maxLen: 34);
        if (candidate.Length >= 2) return candidate;
        if (!string.IsNullOrWhiteSpace(fallbackHook))
        {
            var arrow = fallbackHook.LastIndexOf('→');
            if (arrow >= 0 && arrow + 1 < fallbackHook.Length)
            {
                var afterArrow = fallbackHook[(arrow + 1)..].Split('｜')[0].Trim();
                var fromHook = CleanForPrompt(afterArrow, word, exchange, maxClauses: 2, maxLen: 34);
                if (fromHook.Length >= 2) return fromHook;
            }
        }
        return "";
    }

    private static string ExpandDistinctPrompt(string rawMeaning, string word, string? exchange) =>
        CleanForPrompt(rawMeaning, word, exchange, maxClauses: 4, maxLen: 46);

    private static string CleanForPrompt(string? text, string word, string? exchange, int maxClauses, int maxLen)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        var sanitized = QuizMeaningSanitizer.Sanitize(text, word, exchange);
        if (string.IsNullOrWhiteSpace(sanitized)) return "";
        var lines = sanitized.Replace("\r\n", "\n").Replace('\r', '\n')
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var chosen = lines.FirstOrDefault() ?? "";
        chosen = PosTagPattern().Replace(chosen, "").Trim();
        chosen = LatinWordPattern().Replace(chosen, match =>
            match.Value.Equals(word, StringComparison.OrdinalIgnoreCase) ? "" : match.Value).Trim();
        chosen = Regex.Replace(chosen, @"[（(]\s*[)）]", "").Trim('；', ';', '，', ',', '、', ' ');
        var clauses = chosen.Split(['；', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var concise = string.Join("；", clauses.Take(maxClauses));
        if (concise.Length > maxLen) concise = concise[..maxLen].TrimEnd('，', '、', '；', ' ') + "…";
        return concise;
    }

    private static string CompactMeaning(string? displayMeaning)
    {
        if (string.IsNullOrWhiteSpace(displayMeaning)) return "";
        var lines = displayMeaning.Replace("\r\n", "\n").Replace('\r', '\n')
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var joined = string.Join("；", lines.Take(2));
        return joined.Length <= 68 ? joined : joined[..66].TrimEnd('；', '，', '、', ' ') + "…";
    }

    /// <summary>Extracts a concise Chinese-only cue for spelling hints so no look-alike English spelling leaks.</summary>
    private static string ShortChineseCue(string promptMeaning, string fallbackMeaning)
    {
        var raw = !string.IsNullOrWhiteSpace(promptMeaning) ? promptMeaning : fallbackMeaning;
        if (string.IsNullOrWhiteSpace(raw)) return "";
        var clean = PosTagPattern().Replace(raw, " ");
        clean = Regex.Replace(clean, @"[A-Za-z]+", " ");
        clean = Regex.Replace(clean, @"[（(]\s*[)）]", "");
        clean = Regex.Replace(clean, @"\s+", " ").Trim('；', ';', '，', ',', '、', ' ', '.', '。', '/');
        if (clean.Length == 0 || !clean.Any(c => c is >= '\u4E00' and <= '\u9FFF')) return "";
        var clauses = clean.Split(['；', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var cue = clauses.Length > 0 ? clauses[0] : clean;
        if (cue.Length <= 4 && clauses.Length > 1 && cue.Length + 1 + clauses[1].Length <= 14)
            cue = $"{cue}；{clauses[1]}";
        if (cue.Length > 14) cue = cue[..13].TrimEnd('，', ',', '、', ' ', '…') + "…";
        return cue;
    }

    private static string FormatPhonetic(string? phonetic) =>
        string.IsNullOrWhiteSpace(phonetic) ? "" : "/" + phonetic.Trim().Trim('/') + "/";

    private static int CommonPrefixLength(string a, string b)
    {
        var n = Math.Min(a.Length, b.Length);
        var i = 0;
        while (i < n && char.ToLowerInvariant(a[i]) == char.ToLowerInvariant(b[i])) i++;
        return i;
    }

    private static LetterSpan[] HighlightSubstring(string word, string part, int commonPrefix = 0)
    {
        if (part.Length >= word.Length) return [new LetterSpan(word, false)];
        var startSearch = commonPrefix >= 2 && commonPrefix < word.Length ? commonPrefix : 0;
        var idx = word.IndexOf(part, startSearch, StringComparison.OrdinalIgnoreCase);
        if (idx < 0 && startSearch > 0)
            idx = word.IndexOf(part, 0, StringComparison.OrdinalIgnoreCase);
        if (idx < 0) return [new LetterSpan(word, false)];
        var list = new List<LetterSpan>(3);
        if (idx > 0) list.Add(new LetterSpan(word[..idx], false));
        list.Add(new LetterSpan(word.Substring(idx, part.Length), true));
        var end = idx + part.Length;
        if (end < word.Length) list.Add(new LetterSpan(word[end..], false));
        return list.ToArray();
    }

    private static string SpellingKey(string word)
    {
        var w = word.Trim().ToLowerInvariant();
        w = Regex.Replace(w, "(?<=[a-z])is(?=(e|ed|es|ing|ation|ations|er|ers)$)", "iz");
        w = Regex.Replace(w, "(?<=[a-z])ys(?=(e|ed|es|ing)$)", "yz");
        w = Regex.Replace(w, "our(?=(s|ed|ing|ful|less|able|ite|er|ers)?$)", "or");
        w = Regex.Replace(w, "(?<=[bcdfghklmnpstv])re(?=(s|d)?$)", "er");
        w = Regex.Replace(w, "logue(?=s?$)", "log");
        w = Regex.Replace(w, "(?<=[aeiou])ll(?=(ed|ing|er|ers)$)", "l");
        w = Regex.Replace(w, "ence$", "ense");
        return w;
    }

    private static HashSet<string> MeaningBigrams(string text)
    {
        var set = new HashSet<string>();
        var clean = PosTagPattern().Replace(text ?? "", " ");
        foreach (var clause in clean.Split(['；', ';', '，', ',', '、', ' ', '（', '）', '(', ')', '/'], StringSplitOptions.RemoveEmptyEntries))
            for (var i = 0; i + 1 < clause.Length; i++)
            {
                char a = clause[i], b = clause[i + 1];
                if (a is < '\u4E00' or > '\u9FFF' || b is < '\u4E00' or > '\u9FFF' || BigramFiller.Contains(a) || BigramFiller.Contains(b)) continue;
                var bigram = string.Concat(a, b);
                if (!CommonBigrams.Contains(bigram)) set.Add(bigram);
            }
        return set;
    }

    private static bool MeaningsClash(ConfusionQuizOption existing, string candPrompt, string candMeaning)
    {
        if (existing.PromptMeaning.Length > 0 && existing.PromptMeaning == candPrompt) return true;
        var left = MeaningBigrams(existing.Meaning + "；" + existing.PromptMeaning);
        var right = MeaningBigrams(candMeaning + "；" + candPrompt);
        return left.Any(right.Contains);
    }
}
