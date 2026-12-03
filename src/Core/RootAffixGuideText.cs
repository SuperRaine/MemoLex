namespace MemoLex.Core;

public sealed record RootAffixGuideOption(string Key, string Label);

/// <summary>
/// The handbook's wording, in one place for both apps: the Windows dialog reads it directly and the Mac
/// view gets it with mnemonic.guide. Change handbook text here, never in either UI.
/// </summary>
public static class RootAffixGuideText
{
    public const string Title = "词根词缀入门与速查";
    public const string Subtitle = "零基础 3 分钟看懂前缀、词根、后缀；可按词形、中文含义、例词或任意单词搜索，点击例词立即查词。";
    public static IReadOnlyList<string> Tabs { get; } = ["零基础入门", "前后缀", "词根", "入门小测"];

    public static string Badge =>
        $"收录 {RootAffixGuide.Entries.Count} 组 · 核心 {RootAffixGuide.CoreCount} 组 · 零基础必学 {RootAffixGuide.Entries.Count(e => e.IsStarter)} 组";

    public const string BrowseStarter = "浏览零基础必学词缀 →";
    public const string StartQuiz = "开始 1 分钟入门小测 →";

    public const string SearchHint = "搜索词根/词缀、中文含义或单词（如 port / 看 / 否定 / consume）";
    public const string SearchTooltip = "搜索词根/词缀（如 port、un-、-able）、中文意思（如 看、否定、名词）或单词（输入 consume 会先列出 con- 和 sume）";
    public const string StarterOnly = "只看零基础必学";
    public const string EmptyResult = "未找到匹配的词根或词缀，试试换个关键词（如 port、un-、看、否定、consume）或取消筛选。";

    public static IReadOnlyList<RootAffixGuideOption> AffixFilters { get; } =
    [
        new("ALL", "全部词缀"), new("prefix", "全部前缀"), new("suffix", "全部后缀"),
        new("CORE", "核心高频"), new("EXTENDED", "扩展词缀"),
        new("否定与反向", "否定前缀"), new("方向与时间", "方向/时间"),
        new("名词后缀", "名词后缀"), new("形容词后缀", "形容词后缀"), new("动词后缀", "动词后缀"), new("副词后缀", "副词后缀")
    ];

    public static IReadOnlyList<RootAffixGuideOption> RootFilters { get; } =
    [
        new("ALL", "全部词根"), new("STARTER", "零基础必学"), new("ADVANCED", "进阶高频"), new("EXTENDED", "扩展词根")
    ];

    public const string StarterTag = "零基础必学";
    public const string ExtendedTag = "扩展";
    public const string ExtendedTooltip = "扩展条目：收录内置助记拆分中用到的词根词缀，供查词时对照";
    public const string FamilyTooltip = "展开内置助记中用到这个词根/词缀的全部单词（包括所有义项）";
    public const string PracticeButton = "练这组";
    public const string MeaningLabel = "核心意思：";
    public const string TipLabel = "入门记忆：";

    /// <summary>The line above the cards when the search box holds a word with a breakdown.</summary>
    public static string WordMatch(string word, string formula, int entryCount) => entryCount > 0
        ? $"{word} ＝ {formula}。下面先列出拆分用到的 {entryCount} 组词根词缀："
        : $"{word} ＝ {formula}。手册暂未收录这些部件，可在查词时点开它们查看内置词族。";

    public static IReadOnlyList<RootAffixGuideOption> QuizScopes { get; } =
    [
        new("starter", "零基础必学"), new("prefix", "高频前缀"), new("suffix", "高频后缀"),
        new("root", "核心词根"), new("extended", "扩展词根词缀"), new("all", "综合测验")
    ];

    public const string MistakeScope = "错题重练";
    public const string MistakeScopeTooltip = "只练入门小测里答错过的词根词缀；其他范围每轮也会优先混入答错过的条目";
    public const string NewRound = "换一批题目";
    public const string AnotherRound = "再来一轮 →";
    public const string RightPrefix = "✓ 回答正确！";
    public const string WrongPrefix = "✗ 没关系，记住这条就赚到：";
    public const string ExampleWordsLabel = "点击例词查词：";
    public const string NextQuestion = "下一题 →";
    public const string ShowResult = "查看本轮成绩";

    public const string QuizPerfect = "满分通关！{correct} / {total} 题全部答对";
    public const string QuizDone = "本轮完成：答对 {correct} / {total} 题";
    public const string QuizProgressTemplate = "第 {index} / {total} 题 · 快捷键 1–4 作答，回车下一题";

    public static string QuizResult(int correct, int total) =>
        (correct == total ? QuizPerfect : QuizDone).Replace("{correct}", correct.ToString()).Replace("{total}", total.ToString());

    public static string QuizAdvice(bool perfect) => perfect
        ? "你已经掌握了这批词根词缀！可以切换其他分类继续挑战，或在查词时点击词根词缀串记同根词。"
        : "建议再刷一轮或切回「前后缀 / 词根」翻看例词，几分钟就能形成语感。";

    public static string QuizProgress(int index, int total) =>
        QuizProgressTemplate.Replace("{index}", index.ToString()).Replace("{total}", total.ToString());

    /// <summary>Everything above, for the Mac view. Counted strings are sent as templates with {correct}, {total} and {index}.</summary>
    public static object ForClient() => new
    {
        title = Title, subtitle = Subtitle, tabs = Tabs, badge = Badge,
        browseStarter = BrowseStarter, startQuiz = StartQuiz,
        searchHint = SearchHint, searchTooltip = SearchTooltip, starterOnly = StarterOnly, emptyResult = EmptyResult,
        affixFilters = AffixFilters, rootFilters = RootFilters,
        starterTag = StarterTag, extendedTag = ExtendedTag, extendedTooltip = ExtendedTooltip,
        familyTooltip = FamilyTooltip, practiceButton = PracticeButton, meaningLabel = MeaningLabel, tipLabel = TipLabel,
        quizScopes = QuizScopes, mistakeScope = MistakeScope, mistakeScopeTooltip = MistakeScopeTooltip,
        newRound = NewRound, anotherRound = AnotherRound, rightPrefix = RightPrefix, wrongPrefix = WrongPrefix,
        exampleWordsLabel = ExampleWordsLabel, nextQuestion = NextQuestion, showResult = ShowResult,
        quizPerfect = QuizPerfect, quizDone = QuizDone, quizProgress = QuizProgressTemplate,
        perfectAdvice = QuizAdvice(true), retryAdvice = QuizAdvice(false)
    };
}
