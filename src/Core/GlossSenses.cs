namespace MemoLex.Core;

/// <summary>
/// Groups the glosses that notes give a building block into senses. port is glossed 搬运, 运,
/// 托、搬运, 携带, 带来, 港口, 港口、关口 and 份额、部分 across notes: glosses join when the
/// first clause of one shares a core character with the other (搬运 ~ 运 ~ 托、搬运), giving
/// 搬运 / 携带 / 港口 / 份额 for port.
/// </summary>
internal static class GlossSenses
{
    // Function words and filler that say nothing about the sense itself.
    private static readonly HashSet<char> Filler = [.. "的地得之或与和及等某一个种这那其些着了把被将可能会也所为以于在中里"];

    // Spellings of the same idea that notes use interchangeably.
    private static readonly Dictionary<char, char> Same = new()
    {
        ['未'] = '不', ['非'] = '不', ['无'] = '不', ['没'] = '不', ['否'] = '不',
        ['逆'] = '反', ['相'] = '反',
        ['两'] = '二', ['双'] = '二',
        ['者'] = '人', ['员'] = '人', ['家'] = '人',
    };

    private static readonly char[] ClauseBreaks = ['、', '；', ';', '，', ',', '/', '／'];

    private static HashSet<char> Core(string text)
    {
        var chars = new HashSet<char>();
        foreach (var ch in text)
            if (ch is >= '一' and <= '鿿' && !Filler.Contains(ch))
                chars.Add(Same.GetValueOrDefault(ch, ch));
        return chars;
    }

    private static string FirstClause(string gloss) =>
        gloss.Split(ClauseBreaks, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault() ?? gloss;

    /// <summary>Maps every gloss to a sense label: the most used gloss of its group.</summary>
    public static Dictionary<string, string> Group(IEnumerable<string> glosses) => Group(glosses, []);

    /// <summary>
    /// Maps every gloss to a sense label. When the handbook lists the block's senses
    /// (con-: 共同、一起；加强、完全), those senses anchor the groups: a gloss joins the sense its
    /// first clause names (共同、加强 → 共同、一起), so a gloss listing two senses cannot fuse them.
    /// Glosses that name no handbook sense group among themselves as before.
    /// </summary>
    public static Dictionary<string, string> Group(IEnumerable<string> glosses, IReadOnlyList<string> anchors)
    {
        anchors = anchors.Where(a => Core(a).Count > 0).Distinct().ToArray();
        var counts = glosses.Where(g => g.Length > 0).GroupBy(g => g).ToDictionary(g => g.Key, g => g.Count());
        var notes = counts.Keys.Where(g => !anchors.Contains(g)).OrderByDescending(g => counts[g]).ThenBy(g => g.Length).ThenBy(g => g, StringComparer.Ordinal);
        // Anchors come first, so they are the roots (and labels) of their groups.
        var items = anchors.Concat(notes).ToArray();
        var k = anchors.Count;
        var first = items.Select(g => Core(FirstClause(g))).ToArray();
        var all = items.Select(Core).ToArray();
        var parent = Enumerable.Range(0, items.Length).ToArray();
        int Find(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
        void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[Math.Max(a, b)] = Math.Min(a, b); }
        int AnchorOf(HashSet<char> chars)
        {
            var best = -1; var bestHits = 0;
            for (var a = 0; a < k; a++)
            {
                var hits = all[a].Count(chars.Contains);
                if (hits > bestHits) { best = a; bestHits = hits; }
            }
            return best;
        }

        var free = new List<int>();
        for (var i = k; i < items.Length; i++)
        {
            var a = AnchorOf(first[i]);
            if (a >= 0) Union(i, a); else free.Add(i);
        }
        foreach (var i in free)
            foreach (var j in free)
                if (i < j && (first[i].Overlaps(all[j]) || first[j].Overlaps(all[i]))) Union(i, j);
        // A gloss group that names no sense in its first clauses may still mention one later
        // (托、搬运): it joins that sense.
        foreach (var i in free)
            if (Find(i) >= k && AnchorOf(all[i]) is var a and >= 0) Union(i, a);
        // Glosses with no core character (……的) carry no sense of their own: they join the
        // most used group.
        var main = k > 0 ? 0 : Array.FindIndex(all, set => set.Count > 0);
        if (main >= 0)
            for (var i = 0; i < items.Length; i++)
                if (all[i].Count == 0) Union(i, main);

        // Roots are ordered by use, so each group's root is its most used gloss.
        return items.Select((g, i) => (g, i)).ToDictionary(x => x.g, x => items[Find(x.i)]);
    }

    /// <summary>Whether two glosses share a core character, i.e. could be read as the same meaning.</summary>
    public static bool Similar(string a, string b) => Core(a).Overlaps(Core(b));

    /// <summary>The sense a gloss outside the notes (a handbook line) belongs to.</summary>
    public static string? Match(string gloss, Dictionary<string, string> groups)
    {
        if (groups.TryGetValue(gloss, out var label)) return label;
        var first = Core(FirstClause(gloss));
        var all = Core(gloss);
        var hit = groups.FirstOrDefault(pair => first.Overlaps(Core(pair.Key))).Value
            ?? groups.FirstOrDefault(pair => Core(FirstClause(pair.Key)).Overlaps(all)).Value;
        return hit;
    }
}
