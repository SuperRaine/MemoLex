using System.Text.RegularExpressions;

namespace MemoLex.Core;

public sealed record MnemonicPart(
    string Form,
    string Meaning,
    string Role = "词根",
    IReadOnlyList<string>? Examples = null,
    string? FocusExplanation = null,
    string? BeginnerTip = null,
    string? GuideEntryId = null,
    string? VariantSummary = null,
    string? RoleHint = null)
{
    public int FamilyCount { get; init; }
    /// <summary>Words built with this form across all of its senses.</summary>
    public int FamilyTotal { get; init; }
    public string FamilyLabel => Role.EndsWith("前缀") ? "同前缀词" :
        Role.EndsWith("后缀") ? "同后缀词" : Role == "词缀" ? "同词缀词" : "同根词";
    public IReadOnlyList<RootAffixSense> GuideSenses => RootAffixGuide.QuickSenses(Form, GuideEntryId);
}

public sealed record MnemonicBreakdown(
    IReadOnlyList<MnemonicPart> Parts,
    string Explanation,
    string? Word);

public sealed record MnemonicAnalysis(
    IReadOnlyList<MnemonicBreakdown> Breakdowns,
    string RemainingText);

public static partial class MnemonicParts
{
    // Match authored constructions such as re-（再次）＋view（看）→回头再看,
    // including stem changes such as abbreviat(e), accompan(y→i), or "able（能够）变为 abil-，".
    [GeneratedRegex(@"^(?<form>-?[a-z]+(?:[- ][a-z]+)*(?:\([a-z]+(?:→[a-z]+)?\))?[a-z]*-?)(?:\s*(?:（(?<meaning>[^。！？\r\n]+)）|\((?<meaning>[^。！？\r\n]+)\))(?:\s*(?:(?:的?词干)?(?:变为|变成|缩为|扩为|改为|改作)\s*[a-z-]+|的词干\s+[a-z-]+|变\s*[a-z]+\s*为\s*[a-z]+|[，,]\s*(?:历史拼写中|接后缀时|去掉|合并)[^＋+→=。！？\r\n]{2,18})\s*[，,]?)?|(?:\s+|\s*[：:]\s*)(?<meaning>[\p{IsCJKUnifiedIdeographs}][^。！？\r\n]*))$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LabeledPart();

    [GeneratedRegex(@"^-?[a-z]+(?:\([a-z]+(?:→[a-z]+)?\))?[a-z]*-?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UnlabeledPart();

    private static readonly HashSet<string> PureNounSuffixes = new(StringComparer.OrdinalIgnoreCase)
    {
        "-ion", "-tion", "-sion", "-ation", "-ition", "-ment", "-ness", "-ity", "-ety",
        "-ance", "-ence", "-ancy", "-ency", "-ism", "-ist", "-ee", "-eer", "-ier", "-ess",
        "-ian", "-ship", "-hood", "-dom", "-age", "-ure", "-ture", "-ature", "-ery",
        "-logy", "-ology", "-ics", "-graph", "-graphy", "-gram", "-scope", "-meter", "-metry",
        "-phobia", "-phile", "-cracy", "-crat", "-archy", "-um", "-ium", "-us", "-sis",
        "-osis", "-itis", "-ain", "-ette", "-let", "-ling", "-ade", "-cy", "-sy",
        "-tude", "-itude", "-ule", "-cule", "-cle", "-mony", "-er", "-or", "-on"
    };

    private static readonly HashSet<string> PureVerbSuffixes = new(StringComparer.OrdinalIgnoreCase)
    {
        "-ize", "-ise", "-ify", "-fy", "-esce"
    };

    private static readonly HashSet<string> PureAdjectiveSuffixes = new(StringComparer.OrdinalIgnoreCase)
    {
        "-able", "-ible", "-ble", "-ful", "-less", "-ous", "-ious", "-eous", "-uous",
        "-ical", "-etic", "-atic", "-like", "-some", "-id", "-ile", "-escent", "-esque", "-most",
        "-proof", "-free", "-worthy", "-fold"
    };

    private static readonly HashSet<string> PureAdverbSuffixes = new(StringComparer.OrdinalIgnoreCase)
    {
        "-ally", "-ily", "-wards", "-wise", "-ways"
    };

    private static readonly HashSet<string> MultiPosSuffixes = new(StringComparer.OrdinalIgnoreCase)
    {
        "-ate", "-al", "-ial", "-ual", "-ic", "-ive", "-ative", "-itive", "-ary", "-ory",
        "-ar", "-ant", "-ent", "-ient", "-en", "-ish", "-y", "-ry", "-ine", "-ite",
        "-ing", "-ed", "-ly", "-ward", "-th", "-ty"
    };

    private static readonly HashSet<string> CausativeVerbPrefixes = new(StringComparer.OrdinalIgnoreCase)
    {
        "en-", "em-", "be-"
    };

    private static readonly HashSet<string> NegationPrefixes = new(StringComparer.OrdinalIgnoreCase)
    {
        "un-", "in-", "im-", "il-", "ir-", "non-", "dis-", "mis-",
        "anti-", "counter-", "contra-", "mal-", "de-"
    };

    private static readonly HashSet<string> GenericTailMeanings = new(StringComparer.Ordinal)
    {
        "词尾", "名词词尾", "名词后缀", "动词词尾", "动词后缀",
        "形容词词尾", "形容词后缀", "副词词尾", "副词后缀",
        "拉丁名词词尾", "法语来源的动词词尾", "动词或形容词词尾", "名词或形容词词尾"
    };

    public static string NormalizeFormKey(string form)
    {
        var trimmed = form.Trim().ToLowerInvariant();
        var cleaned = Regex.Replace(trimmed, @"\([^)]*\)", "");
        return cleaned.Length > 0 ? cleaned : trimmed;
    }

    public static string ExtractPrimaryPos(string? displayMeaning)
    {
        if (string.IsNullOrWhiteSpace(displayMeaning)) return "";
        var lines = displayMeaning.Replace("\r\n", "\n").Replace('\r', '\n')
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var groups = new List<string>();
        foreach (var line in lines)
        {
            var g = NormalizePosGroup(DictionaryEntry.SplitDisplaySense(line).PartOfSpeech);
            if (g.Length > 0 && !groups.Contains(g, StringComparer.Ordinal))
                groups.Add(g);
        }
        if (groups.Count == 0) return "";
        // Prefix "only:" when the word has a single unambiguous POS (e.g. arrival -> "only:n"),
        // allowing multi-POS final suffixes like -al to resolve accurately even if a template gloss says "与……有关的".
        return groups.Count == 1 ? "only:" + groups[0] : groups[0];
    }

    private static (string Pos, bool IsExclusive) ParsePosHint(string? wordPrimaryPos)
    {
        if (string.IsNullOrWhiteSpace(wordPrimaryPos)) return ("", false);
        var trimmed = wordPrimaryPos.Trim();
        if (trimmed.StartsWith("only:", StringComparison.OrdinalIgnoreCase))
            return (NormalizePosGroup(trimmed[5..]), true);
        return (NormalizePosGroup(trimmed), false);
    }

    private static string NormalizePosGroup(string? pos)
    {
        if (string.IsNullOrWhiteSpace(pos)) return "";
        var p = pos.Trim().ToLowerInvariant();
        if (p.StartsWith("adv") || p.StartsWith("ad.")) return "adv";
        if (p.StartsWith("adj") || p.StartsWith("a.")) return "adj";
        if (p == "v" || p.StartsWith("vt") || p.StartsWith("vi") || p.StartsWith("v.")) return "v";
        if (p.StartsWith("n.") || p == "n") return "n";
        if (p.StartsWith("num")) return "num";
        return "";
    }

    public static string ClassifyRole(string form, int index, int totalCount) =>
        ClassifyRole(form, "", index, totalCount, null);

    public static string ClassifyRole(string form, string meaning, int index, int totalCount, string? wordPrimaryPos = null)
    {
        var trimmed = form.Trim();
        var key = NormalizeFormKey(trimmed);
        var (pos, isExclusive) = ParsePosHint(wordPrimaryPos);
        var isFinalSuffix = index == totalCount - 1;

        if (key.StartsWith('-') && !key.EndsWith('-'))
            return ClassifySuffixRole(key, meaning, pos, isExclusive && isFinalSuffix);
        if (key.EndsWith('-') && !key.StartsWith('-'))
            return ClassifyPrefixRole(key, meaning, pos);
        if (key.StartsWith('-') && key.EndsWith('-'))
            return "词缀";
        return "词根";
    }

    private static string ClassifySuffixRole(string key, string meaning, string pos, bool exclusiveFinalPos)
    {
        var m = (meaning ?? "").Trim();

        // 0. If this is the final suffix of a single-POS word and the suffix itself is genuinely multi-POS
        // (e.g. -al in arrival [n.], -ly in friendly [adj.], -ate in candidate [n.]), trust the word's exclusive POS.
        if (exclusiveFinalPos && MultiPosSuffixes.Contains(key))
        {
            if (pos == "n") return "名词后缀";
            if (pos == "v") return "动词后缀";
            if (pos == "adj") return "形容词后缀";
            if (pos == "adv") return "副词后缀";
            if (pos == "num") return "数词后缀";
        }

        // 1. Explicit POS labels authored inside the meaning text.
        if (m.Contains("名词或形容词") || m.Contains("形容词或名词"))
            return pos == "n" ? "名词后缀" : pos == "adj" ? "形容词后缀" : "名/形后缀";
        if (m.Contains("动词或形容词") || m.Contains("形容词或动词"))
            return pos == "v" ? "动词后缀" : pos == "adj" ? "形容词后缀" : "动/形后缀";
        if (m.Contains("名词或动词") || m.Contains("动词或名词"))
            return pos == "n" ? "名词后缀" : pos == "v" ? "动词后缀" : "名/动后缀";
        if (m.Contains("形容词或副词") || m.Contains("副词或形容词"))
            return pos == "adv" ? "副词后缀" : pos == "adj" ? "形容词后缀" : "形/副后缀";
        if (m.Contains("副词")) return "副词后缀";
        if (m.Contains("形容词")) return "形容词后缀";
        if (m.Contains("动词") || m.Contains("动作词尾") || m.Contains("反复动作")) return "动词后缀";
        if (m.Contains("名词") || m.Contains("物体词尾") || m.Contains("物质名称") || m.Contains("元素名")
            || m.Contains("地点词尾") || m.Contains("小称词尾"))
            return "名词后缀";
        if (m.Contains("序数") || m.Contains("十的倍数") || m.Contains("数词"))
            return "数词后缀";

        // 2. Semantic cues from the authored meaning (keeps role consistent with the displayed gloss).
        if (m.Length > 0)
        {
            if (m.Contains("……地") || m.Contains("地，表") || m.Contains("地；表") || m.Contains("在……方面"))
                return "副词后缀";
            if (m.Contains("朝……方向") || m.Contains("朝某方向"))
                return pos == "adj" ? "形容词后缀" : "副词后缀";
            if ((m.StartsWith('使') || m.Contains("使成为") || m.Contains("使变得") || m.Contains("使……") || m.Contains("化为") || m.Contains("变成"))
                && !m.EndsWith('的'))
                return "动词后缀";

            var hasAdjCue = m.EndsWith('的') || m.Contains("……的") || m.Contains("有关的") || m.Contains("相关的")
                || m.Contains("倾向的") || m.Contains("性质的") || m.Contains("特点的") || m.Contains("作用的")
                || m.Contains("能力的") || m.Contains("满……的") || m.Contains("缺少……的") || m.Contains("制成的")
                || m.Contains("比较级") || m.Contains("最高级");
            var hasNounCue = m.Contains("的人") || m.Contains("相关的人") || m.Contains("相关场所") || m.Contains("相关事物")
                || m.Contains("从业者") || m.Contains("信奉者") || m.Contains("行为") || m.Contains("过程")
                || m.Contains("结果") || m.Contains("状态") || m.Contains("性质") || m.Contains("程度")
                || m.Contains("领域") || m.Contains("身份") || m.Contains("关系") || m.Contains("技能")
                || m.Contains("思想") || m.Contains("制度") || m.Contains("学说") || m.Contains("学科")
                || m.Contains("研究") || m.Contains("行业") || m.Contains("集合") || m.Contains("场所")
                || m.Contains("数量") || m.Contains("工具") || m.Contains("装置") || m.Contains("微粒")
                || m.Contains("事物") || m.Contains("用品") || m.Contains("复数") || m.Contains("现象")
                || m.Contains("机构") || m.Contains("职能") || m == "人";

            if (hasAdjCue && hasNounCue)
            {
                if (m.Contains("具有……性质的") || m.Contains("有……性质的") || m.Contains("有……作用或性质的")
                    || m.Contains("有……作用或倾向的") || m.Contains("具有……作用的") || m.Contains("有……特点的")
                    || m.Contains("有……能力的"))
                    return "形容词后缀";
                return pos == "n" ? "名词后缀" : pos == "adj" ? "形容词后缀" : "形/名后缀";
            }
            if (hasAdjCue)
                return key == "-ing" && pos == "n" ? "名词后缀" : "形容词后缀";
            if (hasNounCue)
                return "名词后缀";
            if (m.Contains("正在进行"))
                return pos == "n" ? "名词后缀" : "形容词后缀";
        }

        // 3. Canonical English suffix classification.
        if (PureVerbSuffixes.Contains(key)) return "动词后缀";
        if (PureAdverbSuffixes.Contains(key)) return "副词后缀";
        if (PureNounSuffixes.Contains(key)) return "名词后缀";
        if (PureAdjectiveSuffixes.Contains(key)) return "形容词后缀";

        if (MultiPosSuffixes.Contains(key))
        {
            if (pos == "v") return "动词后缀";
            if (pos == "n") return "名词后缀";
            if (pos == "adj") return "形容词后缀";
            if (pos == "adv") return "副词后缀";
            if (pos == "num") return "数词后缀";
            if (key is "-ly" or "-ward") return "副词后缀";
            if (key is "-ate" or "-en") return "动词后缀";
            if (key is "-y" or "-ry" or "-th" or "-ty") return "名词后缀";
            return "形容词后缀";
        }

        return "后缀";
    }

    private static string ClassifyPrefixRole(string key, string meaning, string pos)
    {
        var m = (meaning ?? "").Trim();
        if (key is "en-" or "em-" && RootAffixGuide.EnSense(m) is "pre-en-in" or "pre-en-within") return "前缀";
        if (m.Contains("动词")) return "动词前缀";
        if (m.Contains("形容词")) return "形容词前缀";
        if (m.Contains("副词")) return "副词前缀";
        if (m.Contains("名词")) return "名词前缀";

        if (CausativeVerbPrefixes.Contains(key)
            && (pos == "v" || m.StartsWith('使') || m.Contains("使成为") || m.Contains("使具有")
                || m.Contains("使进入") || m.Contains("遍及") || m.Contains("置于")))
            return "动词前缀";

        if (key == "a-" && (m.Contains("处于") || m.Contains("状态") || m.StartsWith('在')))
            return pos == "adv" ? "副词前缀" : pos == "adj" ? "形容词前缀" : "形/副前缀";

        if (NegationPrefixes.Contains(key)
            && (m.Contains('不') || m.Contains('非') || m.Contains('无') || m.Contains('未')
                || m.Contains("反向") || m.Contains("相反") || m.Contains("否定") || m.Contains("取消")
                || m.Contains("错误") || m.Contains("去掉") || m.Contains("去除") || m.Contains("对抗")))
            return "否定前缀";

        return "前缀";
    }

    public static string BuildFocusExplanation(string form, string meaning, string role, IReadOnlyList<string>? examples)
    {
        var cleanMeaning = meaning.Trim().TrimEnd('。', '；', ';');
        string baseText;
        if (GenericTailMeanings.Contains(cleanMeaning) && role is not ("前缀" or "后缀" or "词缀" or "词根"))
        {
            var posVerb = role.Replace("后缀", "").Replace("前缀", "");
            baseText = $"{role} {form}（构成{posVerb}）";
        }
        else
        {
            baseText = $"{role} {form} 表示「{cleanMeaning}」";
        }

        if (examples is { Count: > 0 })
            return $"{baseText}，常见于 {string.Join("、", examples)}。";
        return $"{baseText}。";
    }

    public static IReadOnlyList<MnemonicBreakdown> Parse(string word, string? type, string text,
        Func<string, string, string, IReadOnlyList<string>>? findExamples = null,
        string? wordPrimaryPos = null) =>
        Analyze(word, type, text, findExamples, wordPrimaryPos).Breakdowns;

    public static MnemonicAnalysis Analyze(string word, string? type, string text,
        Func<string, string, string, IReadOnlyList<string>>? findExamples = null,
        string? wordPrimaryPos = null)
    {
        var category = MnemonicTypes.Normalize(type);
        if (category is not ("词根词缀" or "派生" or "合成"))
            return new([], text);

        var lines = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var breakdowns = new List<MnemonicBreakdown>();
        var remaining = new List<string>();

        foreach (var line in lines)
        {
            if (breakdowns.Count < 3 && TryParseLine(word, line, breakdowns.Count == 0, category == "合成", findExamples, wordPrimaryPos, out var breakdown, out var extraBefore, out var extraAfter))
            {
                if (!string.IsNullOrWhiteSpace(extraBefore))
                    remaining.Add(extraBefore);
                breakdowns.Add(breakdown);
                if (!string.IsNullOrWhiteSpace(extraAfter))
                    remaining.Add(extraAfter);
                continue;
            }
            remaining.Add(line);
        }

        if (breakdowns.Count == 0)
            return new([], text);

        return new(breakdowns, string.Join("\n", remaining));
    }

    private static bool TryParseLine(
        string word,
        string line,
        bool isPrimary,
        bool isCompound,
        Func<string, string, string, IReadOnlyList<string>>? findExamples,
        string? wordPrimaryPos,
        out MnemonicBreakdown breakdown,
        out string? extraBefore,
        out string? extraAfter)
    {
        breakdown = default!;
        extraBefore = null;
        extraAfter = null;

        var candidate = line;
        var boundary = FindFormulaBoundary(candidate);
        if (boundary < 0) return false;

        // If a leading root-intro sentence precedes the formula on the same line
        // (e.g. "port：搬运、携带。im-（向内）＋port（搬运）→..."), split it into extraBefore.
        var leadingStop = LastTopLevelSentenceStop(candidate, boundary);
        if (leadingStop >= 0)
        {
            extraBefore = candidate[..(leadingStop + 1)].Trim();
            candidate = candidate[(leadingStop + 1)..].Trim();
            boundary = FindFormulaBoundary(candidate);
            if (boundary < 0) return false;
        }

        var left = candidate[..boundary];
        var pieces = left.Split(['+', '＋'], StringSplitOptions.TrimEntries);
        if (pieces.Length > 8) return false;

        var rawParts = new List<(string Form, string Meaning)>(pieces.Length);
        foreach (var piece in pieces)
        {
            var match = LabeledPart().Match(piece);
            if (match.Success && match.Groups["meaning"].Value.Trim() is { Length: > 0 } meaning && HasBalancedParens(meaning))
                rawParts.Add((match.Groups["form"].Value, meaning));
            else if (UnlabeledPart().IsMatch(piece))
                rawParts.Add((piece, ""));
            else
                return false;
        }

        if (rawParts.Count == 1)
        {
            var (form, meaning) = rawParts[0];
            var afterForm = pieces[0][form.Length..].TrimStart();
            // An explicitly labeled root can stand alone when it spells the lookup word.
            if (isCompound || meaning.Length == 0 || afterForm.Length == 0 || afterForm[0] is not ('(' or '（')
                || !MatchesWord(word, ApplyParen(form, keepParen: true))) return false;
        }
        else if (rawParts.Count(part => part.Meaning.Length > 0) < 2) return false;
        if (isCompound)
        {
            var combined = string.Concat(rawParts.Select(part => part.Form.Replace("-", "").Replace(" ", "")));
            if (!MatchesWord(word.Replace("-", "").Replace(" ", ""), combined)) return false;
        }
        var explanation = candidate[(boundary + 1)..].Trim();
        if (explanation.Length == 0) return false;

        // If a trailing related-words list or extra root sentence sits after the explanation's period
        // (e.g. "...→导入。export（出口）；transport（运输）。"), move it to extraAfter.
        var firstStop = FirstTopLevelSentenceStop(explanation);
        if (firstStop >= 0 && firstStop < explanation.Length - 1)
        {
            var tail = explanation[(firstStop + 1)..].Trim();
            if (LooksLikeTrailingNote(tail))
            {
                extraAfter = tail;
                explanation = explanation[..(firstStop + 1)].Trim();
            }
        }

        // Only pass target word's POS to the primary breakdown so nested stem breakdowns
        // (e.g. "educate" inside "education") don't inherit the derived noun's POS.
        var linePos = isPrimary ? wordPrimaryPos : null;

        var parts = new List<MnemonicPart>(rawParts.Count);
        for (var i = 0; i < rawParts.Count; i++)
        {
            var (form, meaning) = rawParts[i];
            var role = ClassifyRole(form, meaning, i, rawParts.Count, linePos);
            var guideEntry = RootAffixGuide.FindByForm(form, meaning, role);
            if (role.EndsWith("后缀") || role.EndsWith("前缀"))
            {
                var separator = meaning.LastIndexOfAny(['；', ';', '，', ',']);
                if (separator > 0 && meaning[(separator + 1)..].Trim() == role)
                    meaning = meaning[..separator].TrimEnd();
                else if (guideEntry?.Role == role && GenericTailMeanings.Contains(meaning))
                    meaning = guideEntry.Meaning;
            }
            var examples = meaning.Length > 0 && findExamples != null
                ? findExamples(form, meaning, word)
                : [];
            var focus = meaning.Length > 0
                ? BuildFocusExplanation(form, meaning, role, examples)
                : null;
            var variantSummary = guideEntry is { Variants.Count: > 1 } && guideEntry.Id is not ("pre-multi" or "root-tele")
                ? string.Join(" / ", guideEntry.Variants)
                : null;
            var roleHint = RootAffixGuide.RoleBeginnerNote(role);
            parts.Add(new(form, meaning, role, examples, focus, guideEntry?.BeginnerTip, guideEntry?.Id, variantSummary, roleHint));
        }

        var resultWord = ResolveResultWord(word, parts, isPrimary);
        breakdown = new(parts, explanation, resultWord);
        return true;
    }

    private static int FindFormulaBoundary(string text)
    {
        var searchFrom = 0;
        while (searchFrom < text.Length)
        {
            var arrow = text.IndexOf('→', searchFrom);
            var equals = text.IndexOfAny(['=', '＝'], searchFrom);
            var boundary = arrow < 0 ? equals : equals < 0 ? arrow : Math.Min(arrow, equals);
            if (boundary < 0) return -1;
            if (!IsInsideParentheses(text, boundary)) return boundary;
            searchFrom = boundary + 1;
        }
        return -1;
    }

    private static int LastTopLevelSentenceStop(string text, int endExclusive)
    {
        var depth = 0;
        var last = -1;
        for (var i = 0; i < endExclusive; i++)
        {
            var ch = text[i];
            if (ch is '(' or '（') depth++;
            else if (ch is ')' or '）' && depth > 0) depth--;
            else if (depth == 0 && ch is '。' or '；') last = i;
        }
        return last;
    }

    private static int FirstTopLevelSentenceStop(string text)
    {
        var depth = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (ch is '(' or '（') depth++;
            else if (ch is ')' or '）' && depth > 0) depth--;
            else if (depth == 0 && ch == '。') return i;
        }
        return -1;
    }

    private static bool HasBalancedParens(string text)
    {
        var depth = 0;
        foreach (var ch in text)
        {
            if (ch is '(' or '（') depth++;
            else if (ch is ')' or '）')
            {
                if (depth == 0) return false;
                depth--;
            }
        }
        return depth == 0;
    }

    private static bool LooksLikeTrailingNote(string tail) =>
        Regex.IsMatch(tail, @"^[a-zA-Z-]{2,}\s*(?:（|\(|[：:])");

    private static bool IsInsideParentheses(string text, int index)
    {
        var depth = 0;
        for (var i = 0; i < index; i++)
        {
            if (text[i] is '(' or '（') depth++;
            else if (text[i] is ')' or '）' && depth > 0) depth--;
        }
        return depth > 0;
    }

    private static string? ResolveResultWord(string entryWord, IReadOnlyList<MnemonicPart> parts, bool isPrimary)
    {
        if (string.IsNullOrWhiteSpace(entryWord)) return null;
        var rawCombined = string.Concat(parts.Select(p => ApplyParen(p.Form, keepParen: true)));
        var droppedCombined = string.Concat(parts.Select(p => ApplyParen(p.Form, keepParen: false)));
        if (MatchesWord(entryWord, rawCombined) || MatchesWord(entryWord, droppedCombined))
            return entryWord;

        // Handle silent-e drop when joining stem + vowel-initial suffix (e.g. abdicate + -ion -> abdication).
        var joined = CombineWithSilentEDrop(parts);
        if (MatchesWord(entryWord, joined))
            return entryWord;

        if (isPrimary && entryWord.Length >= 4 && EditDistance(entryWord.ToLowerInvariant(), droppedCombined.ToLowerInvariant()) <= 2)
            return entryWord;

        if (!isPrimary && droppedCombined.Length >= 3 && droppedCombined.All(char.IsAsciiLetter)
            && entryWord.Contains(droppedCombined, StringComparison.OrdinalIgnoreCase))
            return droppedCombined.ToLowerInvariant();

        return isPrimary ? entryWord : null;
    }

    private static string ApplyParen(string form, bool keepParen)
    {
        var value = form.Trim('-');
        if (value.Contains('→'))
        {
            return Regex.Replace(value, @"\([a-z]+→([a-z]+)\)", "$1", RegexOptions.IgnoreCase);
        }
        return keepParen
            ? value.Replace("(", "").Replace(")", "")
            : Regex.Replace(value, @"\([^)]*\)", "");
    }

    private static string CombineWithSilentEDrop(IReadOnlyList<MnemonicPart> parts)
    {
        var result = "";
        foreach (var part in parts)
        {
            var piece = ApplyParen(part.Form, keepParen: false);
            if (result.EndsWith('e') && piece.Length > 0 && "aeiouy".Contains(char.ToLowerInvariant(piece[0])))
                result = result[..^1];
            result += piece;
        }
        return result;
    }

    private static bool MatchesWord(string expected, string candidate) =>
        candidate.Equals(expected, StringComparison.OrdinalIgnoreCase);

    private static int EditDistance(string left, string right)
    {
        if (Math.Abs(left.Length - right.Length) > 2) return 3;
        var prev = new int[right.Length + 1];
        var curr = new int[right.Length + 1];
        for (var j = 0; j <= right.Length; j++) prev[j] = j;
        for (var i = 1; i <= left.Length; i++)
        {
            curr[0] = i;
            for (var j = 1; j <= right.Length; j++)
            {
                var cost = left[i - 1] == right[j - 1] ? 0 : 1;
                curr[j] = Math.Min(Math.Min(curr[j - 1] + 1, prev[j] + 1), prev[j - 1] + cost);
            }
            (prev, curr) = (curr, prev);
        }
        return prev[right.Length];
    }
}
