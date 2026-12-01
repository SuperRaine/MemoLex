using System.Text.RegularExpressions;

namespace MemoLex.Core;

public sealed record MorphemeSegment(string Form, string Meaning, bool IsTargetRoot, string Role = "词根");

public sealed record MorphemePracticeMember(
    string Word,
    string Meaning,
    string PromptMeaning,
    string Explanation,
    IReadOnlyList<MorphemeSegment> Segments,
    bool IsUserWord);

/// <summary>
/// One question: the member at <see cref="Answer"/> is asked for. <see cref="Choices"/>
/// lists the member indexes shown as options; it is empty for a spelling question.
/// </summary>
public sealed record MorphemePracticeQuestion(int Answer, IReadOnlyList<int> Choices)
{
    public bool IsSpelling => Choices.Count == 0;
}

public sealed record MorphemePracticeGroup(
    string RootForm,
    string RootMeaning,
    IReadOnlyList<MorphemePracticeMember> Members,
    int FamilyCount,
    IReadOnlyList<MorphemePracticeQuestion> Questions)
{
    public string FormKind => RootForm.EndsWith('-') ? "前缀" : RootForm.StartsWith('-') ? "后缀" : "词根";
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
        Random? random = null)
    {
        random ??= Random.Shared;
        var members = store.FindMorphemePracticeMembers(
            rootForm,
            rootMeaning,
            currentWord,
            lookupMeaning,
            priorityWords,
            random: random);
        if (members.Count < 2) return null;
        return new MorphemePracticeGroup(rootForm.Trim(), rootMeaning.Trim(), members,
            store.CountMorphemeFamily(rootForm, rootMeaning),
            BuildRound(members.Count, questionCount, random));
    }

    public const int MaxChoices = 4;

    /// <summary>
    /// Builds a round over a pool of <paramref name="memberCount"/> words. Each answer is
    /// drawn independently, so the previous answer is as likely as any other word and
    /// cannot be ruled out. Options are drawn again for every question. With only two
    /// words, a choice would give the answer away once the other word was seen, so those
    /// questions ask for the spelling instead.
    /// </summary>
    public static IReadOnlyList<MorphemePracticeQuestion> BuildRound(int memberCount, int questionCount, Random? random = null)
    {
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
            var size = Math.Min(MaxChoices, memberCount);
            int[] choices;
            var attempts = 0;
            do
            {
                choices = Enumerable.Range(0, memberCount).Where(i => i != answer)
                    .OrderBy(_ => random.Next()).Take(size - 1).Append(answer)
                    .OrderBy(_ => random.Next()).ToArray();
            }
            // Avoid showing the exact same options twice in a row when the pool allows it.
            while (memberCount > size && ++attempts < 8 && choices.ToHashSet().SetEquals(previousChoices));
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
