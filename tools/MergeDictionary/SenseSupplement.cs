using System.Text.RegularExpressions;

namespace MemoLex.Build;

internal enum SenseAction { Pos, Add, Set }

internal sealed record SenseSupplement(string Label, string Gloss, SenseAction Action)
{
    private const string SingleLabels = @"(?:adj|adv|prep|pron|conj|interj|int|n|v|vt|vi|aux|art|det|num|part|ptcp|contr|a|ad|s|abbr|pref|suf|comb|vbl|phr|un|na|pl|pp)\.";
    private static readonly Regex SingleLabelPattern = new("^" + SingleLabels + "$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex LabelPattern = new(
        $@"^{SingleLabels}(?:(?:\s*[/&,]\s*|\s+){SingleLabels})*(?![a-z])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex NumberedLabel = new(@"^\d+\s*[.、]\s*(?=" + SingleLabels + ")", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex LineBoundary = new(@"\r\n|[\r\n]|[;；]\s*(?=(?:\d+\s*[.、]\s*)?" + SingleLabels + ")", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex ParentheticalNote = new(@"[（(][^）)]*[）)]|\[[^\]]*\]|【[^】]*】");

    private static readonly char[] SpellingTriggers = ['定', '帐', '做', '渡'];
    private static readonly (Regex Pattern, string Replacement)[] SpellingFixes =
    [
        (new Regex(@"定单(?![位元独])", RegexOptions.Compiled), "订单"),
        (new Regex(@"(?<![约预规协既指特决确固])定购", RegexOptions.Compiled), "订购"),
        (new Regex(@"定货(?![币物载])", RegexOptions.Compiled), "订货"),
        (new Regex(@"帐号", RegexOptions.Compiled), "账号"),
        (new Regex(@"帐户", RegexOptions.Compiled), "账户"),
        (new Regex(@"帐单", RegexOptions.Compiled), "账单"),
        (new Regex(@"结帐", RegexOptions.Compiled), "结账"),
        (new Regex(@"记帐", RegexOptions.Compiled), "记账"),
        (new Regex(@"转帐", RegexOptions.Compiled), "转账"),
        (new Regex(@"对帐", RegexOptions.Compiled), "对账"),
        (new Regex(@"报帐", RegexOptions.Compiled), "报账"),
        (new Regex(@"算帐", RegexOptions.Compiled), "算账"),
        (new Regex(@"做为", RegexOptions.Compiled), "作为"),
        (new Regex(@"渡假", RegexOptions.Compiled), "度假")
    ];

    public static string NormalizeModernSpelling(string text)
    {
        if (text.IndexOfAny(SpellingTriggers) < 0) return text;
        var current = text;
        foreach (var (pattern, replacement) in SpellingFixes)
            current = pattern.Replace(current, replacement);
        return current;
    }

    public static Dictionary<string, SenseSupplement[]> Read(string path)
    {
        var entries = new Dictionary<string, List<SenseSupplement>>(StringComparer.Ordinal);
        foreach (var line in File.ReadLines(path))
        {
            if (line.Length == 0 || line.StartsWith('#')) continue;
            var fields = line.Split('\t');
            if (fields.Length != 4 || fields[0].Length == 0 || fields[1] is not ("pos" or "add" or "set")
                || !SingleLabelPattern.IsMatch(fields[2]) || fields[3].Length == 0)
                throw new InvalidDataException($"Invalid sense supplement: {line}");
            var action = fields[1] switch { "pos" => SenseAction.Pos, "set" => SenseAction.Set, _ => SenseAction.Add };
            if (!entries.TryGetValue(fields[0], out var group)) entries.Add(fields[0], group = []);
            group.Add(new(fields[2], fields[3], action));
        }
        if (entries.Count == 0) throw new InvalidDataException("Empty sense supplement.");
        return entries.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray(), StringComparer.Ordinal);
    }

    private static string NormalizeLabel(string label) => Regex.Replace(label.Trim(), @"\s+", " ").ToLowerInvariant() switch
    {
        "a." or "s." => "adj.",
        "ad." => "adv.",
        "int." => "interj.",
        var other => other
    };

    public static string Apply(string original, IReadOnlyList<SenseSupplement> supplements)
    {
        var normalizedOriginal = NormalizeModernSpelling(original);
        var changed = normalizedOriginal != original;
        var rawLines = LineBoundary.Split(normalizedOriginal.Replace(@"\r\n", "\n").Replace(@"\r", "\n").Replace(@"\n", "\n"))
            .Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
        var lines = new List<string>(rawLines.Count);
        foreach (var raw in rawLines)
        {
            var cleaned = NumberedLabel.Replace(raw, "");
            if (cleaned != raw) changed = true;
            lines.Add(cleaned);
        }

        List<string> ComputeEffectiveLabels()
        {
            var result = new List<string>(lines.Count);
            var current = "";
            foreach (var line in lines)
            {
                if (line.StartsWith('[') || line.StartsWith('【'))
                {
                    current = "";
                    result.Add("");
                    continue;
                }
                var m = LabelPattern.Match(line);
                if (m.Success) current = NormalizeLabel(m.Value);
                result.Add(current);
            }
            return result;
        }

        var originalLabels = ComputeEffectiveLabels().Where(l => l.Length > 0).ToHashSet();
        static bool IsVerb(string l) => l is "v." or "vt." or "vi.";

        foreach (var sense in supplements)
        {
            var label = NormalizeLabel(sense.Label);
            if (sense.Action == SenseAction.Pos && (originalLabels.Contains(label)
                || (label is "vt." or "vi." && originalLabels.Contains("v."))
                || (label == "v." && (originalLabels.Contains("vt.") || originalLabels.Contains("vi."))))) continue;

            var effective = ComputeEffectiveLabels();
            var matchIndexes = new List<int>();
            for (var i = 0; i < lines.Count; i++)
                if (effective[i] == label) matchIndexes.Add(i);

            var normalizedGloss = NormalizeModernSpelling(sense.Gloss);
            if (sense.Action == SenseAction.Set)
            {
                var replacement = $"{sense.Label} {normalizedGloss}";
                if (matchIndexes.Count == 0)
                {
                    lines.Add(replacement);
                    changed = true;
                }
                else
                {
                    var first = matchIndexes[0];
                    if (matchIndexes.Count != 1 || lines[first] != replacement)
                    {
                        lines[first] = replacement;
                        for (var k = matchIndexes.Count - 1; k >= 1; k--) lines.RemoveAt(matchIndexes[k]);
                        changed = true;
                    }
                }
                continue;
            }

            // Fall back between v. and vt./vi. when appending senses to an existing verb entry.
            if (matchIndexes.Count == 0 && sense.Action == SenseAction.Add && IsVerb(label))
            {
                var fallback = label == "v." ? "vt." : "v.";
                for (var i = 0; i < lines.Count; i++)
                    if (effective[i] == fallback) matchIndexes.Add(i);
            }

            // Collect existing senses across all matching lines (and across all verb lines for verb additions).
            var existingSenses = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < lines.Count; i++)
            {
                if (effective[i] != label && !(IsVerb(label) && IsVerb(effective[i]))) continue;
                var body = LabelPattern.Replace(lines[i], "", 1);
                foreach (var clause in body.Split(['；', ';'], StringSplitOptions.TrimEntries))
                {
                    if (clause.Length == 0) continue;
                    existingSenses.Add(clause);
                    var bare = ParentheticalNote.Replace(clause, "").Trim();
                    if (bare.Length > 0) existingSenses.Add(bare);
                    foreach (var part in clause.Split([',', '，', '、'], StringSplitOptions.TrimEntries))
                    {
                        if (part.Length == 0) continue;
                        existingSenses.Add(part);
                        var barePart = ParentheticalNote.Replace(part, "").Trim();
                        if (barePart.Length > 0) existingSenses.Add(barePart);
                    }
                }
            }

            var additions = new List<string>();
            foreach (var rawGroup in normalizedGloss.Split('；', StringSplitOptions.TrimEntries))
            {
                if (rawGroup.Length == 0) continue;
                var keptParts = new List<string>();
                foreach (var part in rawGroup.Split('，', StringSplitOptions.TrimEntries))
                {
                    if (part.Length == 0) continue;
                    var bare = ParentheticalNote.Replace(part, "").Trim();
                    if (existingSenses.Contains(part) || (bare.Length > 0 && existingSenses.Contains(bare))) continue;
                    existingSenses.Add(part);
                    if (bare.Length > 0) existingSenses.Add(bare);
                    keptParts.Add(part);
                }
                if (keptParts.Count > 0) additions.Add(string.Join("，", keptParts));
            }
            if (additions.Count == 0) continue;

            var gloss = string.Join("；", additions);
            if (matchIndexes.Count == 0) lines.Add($"{sense.Label} {gloss}");
            else
            {
                var targetIdx = matchIndexes[^1];
                lines[targetIdx] = lines[targetIdx].TrimEnd('；', ';') + "；" + gloss;
            }
            changed = true;
        }

        // When 2+ POS lines are explicitly set for a word, arrange those POS lines in the exact order
        // listed in senses.tsv (most frequent POS first), keeping any non-set lines (e.g. [网络]) in place.
        var orderedSetLabels = new List<string>();
        foreach (var sense in supplements)
        {
            if (sense.Action != SenseAction.Set) continue;
            var label = NormalizeLabel(sense.Label);
            if (!orderedSetLabels.Contains(label)) orderedSetLabels.Add(label);
        }
        if (orderedSetLabels.Count >= 2)
        {
            var effectiveAfter = ComputeEffectiveLabels();
            var labelToIndex = new Dictionary<string, int>(StringComparer.Ordinal);
            for (var i = 0; i < lines.Count; i++)
                if (effectiveAfter[i].Length > 0 && !labelToIndex.ContainsKey(effectiveAfter[i]))
                    labelToIndex[effectiveAfter[i]] = i;

            var presentLabels = orderedSetLabels.Where(labelToIndex.ContainsKey).ToList();
            if (presentLabels.Count >= 2)
            {
                var slots = presentLabels.Select(l => labelToIndex[l]).OrderBy(i => i).ToList();
                var desiredLines = presentLabels.Select(l => lines[labelToIndex[l]]).ToList();
                for (var i = 0; i < slots.Count; i++)
                {
                    if (lines[slots[i]] != desiredLines[i])
                    {
                        lines[slots[i]] = desiredLines[i];
                        changed = true;
                    }
                }
            }
        }

        return changed ? string.Join("\n", lines) : original;
    }
}
