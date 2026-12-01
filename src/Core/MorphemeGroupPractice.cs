using System.Text.RegularExpressions;

namespace MemoLex.Core;

public sealed record MorphemeSegment(string Form, string Meaning, bool IsTargetRoot, string Role = "词根");

public sealed record MorphemePracticeMember(
    string Word,
    string Meaning,
    string PromptMeaning,
    string Explanation,
    IReadOnlyList<MorphemeSegment> Segments,
    bool IsUserWord,
    string? GroupForm = null,
    string? GroupMeaning = null,
    string? GuideEntryId = null,
    // A handbook-quiz option (a Chinese meaning) rather than an English word.
    bool IsText = false);

/// <summary>
/// One question: the member at <see cref="Answer"/> is asked for. <see cref="Choices"/>
/// lists the member indexes shown as options; it is empty for a spelling question.
/// </summary>
public sealed record MorphemePracticeQuestion(int Answer, IReadOnlyList<int> Choices, string? Prompt = null)
{
    public bool IsSpelling => Choices.Count == 0;
}

public sealed record MorphemePracticeGroup(
    string RootForm,
    string RootMeaning,
    IReadOnlyList<MorphemePracticeMember> Members,
    int FamilyCount,
    IReadOnlyList<MorphemePracticeQuestion> Questions,
    string? Title = null)
{
    public string FormKind => RootForm.EndsWith('-') ? "前缀" : RootForm.StartsWith('-') ? "后缀" : "词根";

    /// <summary>For each member, the members that must not share a question with it (synonyms, spelling variants).</summary>
    public IReadOnlyList<IReadOnlyList<int>> Clashes
    {
        get
        {
            var test = MorphemeGroupPractice.SynonymTest(Members, RootMeaning);
            return Members.Select((m, i) => (IReadOnlyList<int>)Members.Select((o, j) => (o, j))
                .Where(x => x.j != i && test(m, x.o)).Select(x => x.j).ToArray()).ToArray();
        }
    }
}

public static partial class MorphemeGroupPractice
{
    [GeneratedRegex(@"\b(?:n|v|vt|vi|adj|adv|prep|conj|pron|num|art|interj|abbr)\.\s*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PosTagPattern();

    [GeneratedRegex(@"[a-zA-Z]{2,}", RegexOptions.CultureInvariant)]
    private static partial Regex LatinWordPattern();

    public static MorphemePracticeGroup? Build(
        MnemonicStore store,
        string rootForm,
        string rootMeaning,
        string currentWord,
        Func<string, string?> lookupMeaning,
        IReadOnlySet<string>? priorityWords = null,
        int questionCount = 10,
        Random? random = null,
        IReadOnlyCollection<string>? extraWords = null)
    {
        random ??= Random.Shared;
        // A small family borrows its handbook entry's examples so it can still be practised.
        if (extraWords == null && store.CountMorphemeFamily(rootForm, rootMeaning) < 4)
        {
            var entry = RootAffixGuide.FindByForm(rootForm, rootMeaning)
                ?? RootAffixGuide.Entries.FirstOrDefault(e => MnemonicParts.NormalizeFormKey(e.PrimaryKey) == MnemonicParts.NormalizeFormKey(rootForm));
            extraWords = entry?.Examples.Select(e => e.Word).ToArray();
        }
        var members = store.FindMorphemePracticeMembers(
            rootForm,
            rootMeaning,
            currentWord,
            lookupMeaning,
            priorityWords,
            random: random,
            extraWords: extraWords);
        if (members.Count < 2) return null;
        return new MorphemePracticeGroup(rootForm.Trim(), rootMeaning.Trim(), members,
            Math.Max(members.Count, store.CountMorphemeFamily(rootForm, rootMeaning)),
            BuildRound(members.Count, questionCount, random, ClashByIndex(members, rootMeaning)));
    }

    // Bigrams that many unrelated glosses share, so they say nothing about the meaning.
    private static readonly HashSet<string> CommonBigrams =
        ["状态", "性质", "事物", "行为", "动作", "过程", "结果", "东西", "有关", "相关", "方面", "能够", "可以", "进行", "使得", "使成", "成为", "一种", "一个", "某种", "具有", "表示"];
    private static readonly HashSet<char> BigramFiller = [.. "的地得之或与和及等某这那其些着了把被将也所以于在中里"];

    private static HashSet<string> MeaningBigrams(string text)
    {
        var set = new HashSet<string>();
        var clean = PosTagPattern().Replace(text ?? "", " ");
        foreach (var clause in clean.Split(['；', ';', '，', ',', '、', ' ', '（', '）', '(', ')', '/'], StringSplitOptions.RemoveEmptyEntries))
            for (var i = 0; i + 1 < clause.Length; i++)
            {
                char a = clause[i], b = clause[i + 1];
                if (a is < '一' or > '鿿' || b is < '一' or > '鿿' || BigramFiller.Contains(a) || BigramFiller.Contains(b)) continue;
                var bigram = string.Concat(a, b);
                if (!CommonBigrams.Contains(bigram)) set.Add(bigram);
            }
        return set;
    }

    /// <summary>One spelling for British and American variants: sympathise ~ sympathize, colour ~ color, centre ~ center.</summary>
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

    private static HashSet<string> MemberBigrams(MorphemePracticeMember m) => MeaningBigrams(m.Meaning + "；" + m.PromptMeaning);

    /// <summary>
    /// Whether two words of a family would both read as the answer: spelling variants of one word, or
    /// words whose glosses share a two-character term (同情 in 同情；共鸣 and 同情，支持). Terms of the
    /// morpheme's own meaning (主义 for -ism) and terms most of the family shares (学家 for -ist) are
    /// what the family has in common, so they do not make two words synonyms.
    /// </summary>
    public static Func<MorphemePracticeMember, MorphemePracticeMember, bool> SynonymTest(
        IReadOnlyList<MorphemePracticeMember> family, string? morphemeMeaning)
    {
        var bigrams = family.ToDictionary(m => m, MemberBigrams);
        var shared = MeaningBigrams(morphemeMeaning ?? "");
        foreach (var m in family) if (m.GroupMeaning is { Length: > 0 } g) shared.UnionWith(MeaningBigrams(g));
        var threshold = Math.Max(4, (int)Math.Ceiling(family.Count * 0.15));
        foreach (var hit in bigrams.Values.SelectMany(b => b).GroupBy(b => b).Where(g => g.Count() >= threshold))
            shared.Add(hit.Key);
        return (a, b) =>
        {
            if (a.Word.Equals(b.Word, StringComparison.OrdinalIgnoreCase)) return true;
            if (SpellingKey(a.Word) == SpellingKey(b.Word)) return true;
            if (a.PromptMeaning.Length > 0 && a.PromptMeaning == b.PromptMeaning) return true;
            var left = bigrams.TryGetValue(a, out var x) ? x : MemberBigrams(a);
            var right = bigrams.TryGetValue(b, out var y) ? y : MemberBigrams(b);
            return left.Any(t => !shared.Contains(t) && right.Contains(t));
        };
    }

    /// <summary>SynonymTest over member indexes, for <see cref="BuildRound"/>.</summary>
    public static Func<int, int, bool> ClashByIndex(IReadOnlyList<MorphemePracticeMember> members, string? morphemeMeaning)
    {
        var test = SynonymTest(members, morphemeMeaning);
        var cache = new Dictionary<(int, int), bool>();
        return (i, j) =>
        {
            var key = i < j ? (i, j) : (j, i);
            if (!cache.TryGetValue(key, out var hit)) cache[key] = hit = test(members[i], members[j]);
            return hit;
        };
    }

    /// <summary>Up to MaxChoices - 1 options for the answer, none a synonym of the answer or of each other.</summary>
    public static MorphemePracticeMember[] PickOptions(MorphemePracticeMember answer, IReadOnlyList<MorphemePracticeMember> family,
        string? morphemeMeaning, Random random)
    {
        var synonyms = SynonymTest(family, morphemeMeaning);
        var picked = new List<MorphemePracticeMember>(MaxChoices - 1);
        foreach (var m in family.OrderBy(_ => random.Next()))
        {
            if (picked.Count >= MaxChoices - 1) break;
            if (m == answer || synonyms(m, answer) || picked.Any(p => synonyms(p, m))) continue;
            picked.Add(m);
        }
        return picked.ToArray();
    }

    public const int MaxChoices = 4;

    /// <summary>
    /// A random review of handbook-quiz mistakes in the 「练这组」 style: each question asks for one word
    /// of a missed entry's family, with options from the same family (plus the entry's examples when the
    /// family is small). Members carry GuideEntryId, so answers count toward that entry's mistake.
    /// </summary>
    public static MorphemePracticeGroup? BuildGuideMistakeRound(
        MnemonicStore store,
        IReadOnlyList<MistakeBookItem> mistakes,
        Func<string, string?> lookupMeaning,
        int questionCount = 8,
        Random? random = null,
        int questionsPerEntry = 1)
    {
        random ??= Random.Shared;
        var members = new List<MorphemePracticeMember>();
        var index = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var questions = new List<MorphemePracticeQuestion>();
        RootAffixEntry? only = null;
        foreach (var item in mistakes.OrderByDescending(m => m.Weight + random.NextDouble() * 3).Take(Math.Max(1, questionCount)))
        {
            var id = item.ContextItemId ?? "";
            if (!id.StartsWith(MistakeBookStore.GuideItemPrefix, StringComparison.Ordinal)) continue;
            if (RootAffixGuide.FindById(id[MistakeBookStore.GuideItemPrefix.Length..]) is not { } entry) continue;
            var extra = store.CountMorphemeFamily(entry.PrimaryKey, entry.Meaning) < 4 ? entry.Examples.Select(e => e.Word).ToArray() : null;
            // Members are keyed by entry, so a word or option shared by two entries counts toward its own.
            int Add(MorphemePracticeMember member)
            {
                var key = entry.Id + "\u0001" + (member.IsText ? "t:" : "w:") + member.Word;
                if (index.TryGetValue(key, out var at)) return at;
                members.Add(member with { GroupForm = entry.PrimaryKey, GroupMeaning = entry.Meaning, GuideEntryId = entry.Id });
                return index[key] = members.Count - 1;
            }
            var startCount = questions.Count;
            only = startCount == 0 ? entry : null;

            // The missed question comes back with the options it had then.
            var replay = ReplayQuestion(store, item, entry, lookupMeaning, random, extra, Add);
            if (replay != null) questions.Add(replay);
            var remaining = Math.Max(1, questionsPerEntry) - (replay != null ? 1 : 0);
            if (remaining <= 0) continue;

            var family = store.FindMorphemePracticeMembers(entry.PrimaryKey, entry.Meaning, "", lookupMeaning, null, int.MaxValue, random, extra);
            if (family.Count < 2) continue;
            // Every word comes up before any repeats (a small family goes round twice at most);
            // options are drawn again for every question.
            var wanted = Math.Min(remaining, family.Count * 2);
            var answers = new List<MorphemePracticeMember>(wanted);
            while (answers.Count < wanted)
                foreach (var next in family.OrderBy(_ => random.Next()))
                    if (answers.Count < wanted && (answers.Count == 0 || answers[^1] != next)) answers.Add(next);
            foreach (var answer in answers)
            {
                var others = PickOptions(answer, family.ToArray(), entry.Meaning, random);
                var answerAt = Add(answer);
                // With a single other word a choice gives the answer away, so ask for the spelling.
                int[] choices = others.Length <= 1 ? [] : others.Select(Add).Append(answerAt).OrderBy(_ => random.Next()).ToArray();
                questions.Add(new(answerAt, choices));
            }
        }
        if (questions.Count == 0) return null;
        if (questions.Select(q => members[q.Answer].GuideEntryId).Distinct().Count() > 1) only = null;
        var title = questionsPerEntry > 1 && only != null ? $"词根词缀错题 · 「{only.Form}」练这组" : "词根词缀错题 · 随机抽测";
        // A single entry keeps its no-repeat-in-a-row order; a mixed review is shuffled.
        return new MorphemePracticeGroup("词根词缀错题", "", members, members.Count,
            only != null ? questions.ToArray() : questions.OrderBy(_ => random.Next()).ToArray(), title);
    }

    /// <summary>
    /// The question a 词根词缀 mistake was missed on, with the same options (in a new order):
    /// English words of the family, or the handbook quiz's meaning options shown as text cards.
    /// </summary>
    private static MorphemePracticeQuestion? ReplayQuestion(
        MnemonicStore store, MistakeBookItem item, RootAffixEntry entry, Func<string, string?> lookupMeaning,
        Random random, IReadOnlyCollection<string>? extra, Func<MorphemePracticeMember, int> add)
    {
        if (item.QuizOptions is not { Count: >= 2 } options || item.QuizAnswer is not { } answer || !options.Contains(answer)) return null;
        var prompt = string.IsNullOrWhiteSpace(item.ContextSentence) ? null : item.ContextSentence;
        var indexes = new List<int>(options.Count);
        int answerAt = -1;
        if (item.QuizKind == "word")
        {
            var found = store.FindMorphemePracticeMembers(entry.PrimaryKey, entry.Meaning, "", lookupMeaning, null, int.MaxValue, random,
                    (extra ?? []).Concat(options).ToArray())
                .ToDictionary(m => m.Word, StringComparer.OrdinalIgnoreCase);
            foreach (var word in options)
            {
                if (!found.TryGetValue(word, out var member))
                {
                    var gloss = lookupMeaning(word) ?? "";
                    member = new MorphemePracticeMember(word, gloss, BuildPromptMeaning(gloss, gloss, word), gloss, [], false);
                }
                var at = add(member);
                indexes.Add(at);
                if (word.Equals(answer, StringComparison.OrdinalIgnoreCase)) answerAt = at;
            }
        }
        else
        {
            foreach (var text in options)
            {
                var explanation = text == answer ? $"「{entry.Form}」{entry.Role}，表示「{entry.Meaning}」。{entry.BeginnerTip}" : "";
                var at = add(new MorphemePracticeMember(text, "", "", explanation, [], false, IsText: true));
                indexes.Add(at);
                if (text == answer) answerAt = at;
            }
        }
        if (answerAt < 0) return null;
        return new MorphemePracticeQuestion(answerAt, indexes.OrderBy(_ => random.Next()).ToArray(), prompt);
    }

    /// <summary>Words a handbook entry can be practised with: its family, or its examples when the family is small.</summary>
    public static int PracticeCount(MnemonicStore store, RootAffixEntry entry, string meaning)
    {
        var family = store.FindMorphemeFamily(entry.PrimaryKey, meaning, "").Select(m => m.Word);
        return family.Count() >= 4 ? family.Count()
            : family.Concat(entry.Examples.Select(e => e.Word)).Distinct(StringComparer.OrdinalIgnoreCase).Count();
    }

    /// <summary>
    /// A random review of 「练这组」 mistakes: each question asks for one missed word, with options drawn
    /// from that word's own family, so words from different families can share a round. Each member
    /// keeps the family it came from in GroupForm / GroupMeaning for the mistake book.
    /// </summary>
    public static MorphemePracticeGroup? BuildMistakeRound(
        MnemonicStore store,
        IReadOnlyList<MistakeBookItem> mistakes,
        Func<string, string?> lookupMeaning,
        int questionCount = 10,
        Random? random = null)
    {
        random ??= Random.Shared;
        var members = new List<MorphemePracticeMember>();
        var index = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        int Add(MorphemePracticeMember member, string form, string meaning)
        {
            if (index.TryGetValue(member.Word, out var at)) return at;
            members.Add(member with { GroupForm = form, GroupMeaning = meaning });
            return index[member.Word] = members.Count - 1;
        }
        var questions = new List<MorphemePracticeQuestion>();
        foreach (var item in mistakes.OrderByDescending(m => m.Weight + random.NextDouble() * 3).Take(Math.Max(1, questionCount)))
        {
            var id = item.ContextItemId ?? "";
            if (!id.StartsWith(MistakeBookStore.GroupItemPrefix, StringComparison.Ordinal)) continue;
            var parts = id[MistakeBookStore.GroupItemPrefix.Length..].Split('|', 2);
            if (parts.Length != 2) continue;
            // The whole family: a sample could leave out the missed word itself.
            var family = store.FindMorphemePracticeMembers(parts[0], parts[1], item.Word, lookupMeaning, null, int.MaxValue, random);
            var answer = family.FirstOrDefault(m => m.Word.Equals(item.Word, StringComparison.OrdinalIgnoreCase));
            if (answer == null) continue;
            var others = PickOptions(answer, family, parts[1], random);
            if (others.Length == 0) continue;
            var answerAt = Add(answer, parts[0], parts[1]);
            // With a single other word a choice gives the answer away, so ask for the spelling.
            var choices = others.Length == 1 ? [] : others.Select(m => Add(m, parts[0], parts[1])).Append(answerAt).OrderBy(_ => random.Next()).ToArray();
            questions.Add(new(answerAt, choices));
        }
        if (questions.Count == 0) return null;
        return new MorphemePracticeGroup("练这组错题", "", members, questions.Select(q => q.Answer).Distinct().Count(),
            questions.OrderBy(_ => random.Next()).ToArray(), "练这组错题 · 随机抽测");
    }

    /// <summary>
    /// Builds a round over a pool of <paramref name="memberCount"/> words. Each answer is
    /// drawn independently, so the previous answer is as likely as any other word and
    /// cannot be ruled out. Options are drawn again for every question. With only two
    /// words, a choice would give the answer away once the other word was seen, so those
    /// questions ask for the spelling instead.
    /// </summary>
    public static IReadOnlyList<MorphemePracticeQuestion> BuildRound(int memberCount, int questionCount, Random? random = null, Func<int, int, bool>? clash = null)
    {
        clash ??= (_, _) => false;
        if (memberCount < 2) return [];
        random ??= Random.Shared;
        var count = Math.Clamp(questionCount, 1, 30);
        var questions = new List<MorphemePracticeQuestion>(count);
        IReadOnlyList<int> previousChoices = [];
        for (var q = 0; q < count; q++)
        {
            var answer = random.Next(memberCount);
            if (memberCount == 2)
            {
                questions.Add(new(answer, []));
                continue;
            }
            // Synonyms of the answer, or of another option, are never shown together.
            var usable = Enumerable.Range(0, memberCount).Count(i => i != answer && !clash(i, answer));
            if (usable <= 1)
            {
                questions.Add(new(answer, []));
                continue;
            }
            int[] choices;
            var attempts = 0;
            do
            {
                var others = new List<int>(MaxChoices - 1);
                foreach (var i in Enumerable.Range(0, memberCount).OrderBy(_ => random.Next()))
                {
                    if (others.Count >= MaxChoices - 1) break;
                    if (i == answer || clash(i, answer) || others.Any(o => clash(o, i))) continue;
                    others.Add(i);
                }
                choices = others.Append(answer).OrderBy(_ => random.Next()).ToArray();
            }
            // Avoid showing the exact same options twice in a row when the pool allows it.
            while (usable >= MaxChoices && ++attempts < 8 && choices.ToHashSet().SetEquals(previousChoices));
            previousChoices = choices;
            questions.Add(new(answer, choices));
        }
        return questions;
    }

    public static string BuildPromptMeaning(string rawMeaning, string fallbackExplanation, string word)
    {
        var candidate = CleanForPrompt(rawMeaning, word);
        if (candidate.Length >= 2) return candidate;
        var fromExp = CleanForPrompt(fallbackExplanation, word);
        if (fromExp.Length >= 2) return fromExp;
        return rawMeaning.Trim();
    }

    private static string CleanForPrompt(string? text, string word)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        var sanitized = QuizMeaningSanitizer.Sanitize(text, word);
        if (string.IsNullOrWhiteSpace(sanitized)) return "";
        var lines = sanitized.Replace("\r\n", "\n").Replace('\r', '\n')
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var chosen = lines.FirstOrDefault() ?? "";
        // Remove POS prefixes like "v. " and any remaining English leakage.
        chosen = PosTagPattern().Replace(chosen, "").Trim();
        chosen = LatinWordPattern().Replace(chosen, match =>
            match.Value.Equals(word, StringComparison.OrdinalIgnoreCase) ? "" : match.Value).Trim();
        chosen = Regex.Replace(chosen, @"[（(]\s*[)）]", "").Trim('；', ';', '，', ',', '、', ' ');
        // Keep up to 2 concise clauses so the question reads naturally like "运出；出口"
        var clauses = chosen.Split(['；', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var concise = string.Join("；", clauses.Take(2));
        if (concise.Length > 34) concise = concise[..34].TrimEnd('，', '、', ' ') + "…";
        return concise;
    }
}
