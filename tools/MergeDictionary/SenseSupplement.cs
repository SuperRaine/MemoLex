using System.Text.RegularExpressions;

namespace MemoLex.Build;

internal sealed record SenseSupplement(string Label, string Gloss, bool MissingPartOnly)
{
    private const string Labels = @"(?:n|vi|vt|v|adj|a|s|adv|ad|prep|pron|conj|interj|int|aux|art|det|num|contr)\.";
    private static readonly Regex LabelPattern = new("^" + Labels, RegexOptions.IgnoreCase);
    private static readonly Regex LineBoundary = new(@"\r\n|[\r\n]|[;；]\s*(?=" + Labels + ")", RegexOptions.IgnoreCase);

    public static Dictionary<string, SenseSupplement[]> Read(string path)
    {
        var entries = new Dictionary<string, List<SenseSupplement>>(StringComparer.Ordinal);
        foreach (var line in File.ReadLines(path))
        {
            if (line.Length == 0 || line.StartsWith('#')) continue;
            var fields = line.Split('\t');
            if (fields.Length != 4 || fields[0].Length == 0 || fields[1] is not ("pos" or "add")
                || !LabelPattern.IsMatch(fields[2]) || LabelPattern.Match(fields[2]).Length != fields[2].Length || fields[3].Length == 0)
                throw new InvalidDataException($"Invalid sense supplement: {line}");
            if (!entries.TryGetValue(fields[0], out var group)) entries.Add(fields[0], group = []);
            group.Add(new(fields[2], fields[3], fields[1] == "pos"));
        }
        if (entries.Count == 0) throw new InvalidDataException("Empty sense supplement.");
        return entries.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray(), StringComparer.Ordinal);
    }

    private static string NormalizeLabel(string label) => label.ToLowerInvariant() switch
    {
        "a." or "s." => "adj.",
        "ad." => "adv.",
        "int." => "interj.",
        var other => other
    };

    public static string Apply(string original, IReadOnlyList<SenseSupplement> supplements)
    {
        var lines = LineBoundary.Split(original.Replace(@"\r\n", "\n").Replace(@"\n", "\n"))
            .Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
        var originalLabels = lines.Select(line => NormalizeLabel(LabelPattern.Match(line).Value)).ToHashSet();
        var changed = false;
        foreach (var sense in supplements)
        {
            var label = NormalizeLabel(sense.Label);
            if (sense.MissingPartOnly && (originalLabels.Contains(label)
                || (label is "vt." or "vi." && originalLabels.Contains("v."))
                || (label == "v." && (originalLabels.Contains("vt.") || originalLabels.Contains("vi."))))) continue;
            var matches = lines.Where(line => NormalizeLabel(LabelPattern.Match(line).Value) == label).ToList();
            var existingSenses = new HashSet<string>(StringComparer.Ordinal);
            foreach (var line in matches)
                foreach (var clause in LabelPattern.Replace(line, "", 1).Split(['；', ';'], StringSplitOptions.TrimEntries))
                {
                    existingSenses.Add(clause);
                    existingSenses.UnionWith(clause.Split([',', '，'], StringSplitOptions.TrimEntries));
                }
            var additions = sense.Gloss.Split('；', StringSplitOptions.TrimEntries).Where(existingSenses.Add).ToArray();
            if (additions.Length == 0) continue;
            var gloss = string.Join("；", additions);
            if (matches.Count == 0) lines.Add($"{sense.Label} {gloss}");
            else lines[lines.IndexOf(matches[^1])] = matches[^1].TrimEnd('；', ';') + "；" + gloss;
            changed = true;
        }
        return changed ? string.Join("\n", lines) : original;
    }
}
