namespace MemoLex.Core;

/// <summary>One kind of local data on the 「数据与缓存」 page.</summary>
public sealed record LocalDataCategory(
    string Id,
    string Title,
    string Description,
    string Unit,
    string Empty,
    string Confirm,
    string Cleared);

/// <summary>
/// The 「数据与缓存」 wording both apps share: the categories in display order, how a category's size reads,
/// and the export / import texts. The Mac settings get it with cache.stats.
/// </summary>
public static class LocalDataText
{
    public static readonly IReadOnlyList<LocalDataCategory> Categories =
    [
        new("history", "查词历史与次数",
            "本机查词记录及查词次数，清除后「最近查词」和重复次数标记会重置。",
            "条记录", "暂无记录",
            "将清空本机的全部查词历史与次数统计，不影响云词本和账号登录。",
            "已清除查词历史与次数。"),
        new("contexts", "我的例句（本机缓存）",
            "本机保存与缓存的例句及自测次数，不影响墨墨云端例句。",
            "条例句", "暂无例句",
            "仅清空本机保存与缓存的例句，不影响已同步到墨墨云端的例句。",
            "已清除本机保存与缓存的例句。"),
        new("mistakes", "错题本记录",
            "拼写默写、例句四选一、词根词缀小测和「练这组」中答错收录的待巩固错题。",
            "个错题", "暂无错题",
            "将清空错题本中的全部待巩固错题，不影响云词本和账号数据。",
            "已清空错题本记录。"),
        new("myConfusions", "我的形近词",
            "在形近区分或例句自测中加入的形近词对：查词时对方排在形近词最前，例句自测也会把它放进选项里。",
            "对", "暂无词对",
            "将清空「我的形近词」中的全部词对，形近区分里原有的词和记法不受影响。",
            "已清空我的形近词。"),
        new("spelling", "拼写易错记录",
            "拼写默写中记住的易错位置与针对练习记录。",
            "个单词", "暂无记录",
            "将清空已记录的拼写易错点，后续拼写练习会重新记录。",
            "已清除拼写易错记录。"),
        new("flashcards", "自测进度",
            "顽固单词、云词本、例句自测与词根词缀小测的本机进度。",
            "份进度", "暂无进度",
            "将清除卡片自测、例句自测与词根词缀小测的本机进度，下次打开将重新开始。",
            "已清除所有自测进度。"),
        new("stubborn", "顽固单词缓存",
            "保存在本机的顽固单词列表，清除后联网会自动重新同步。",
            "份缓存", "暂无缓存",
            "将清除本机缓存的顽固单词列表，不会退出账号，联网后会自动重新同步。",
            "已清除顽固单词缓存。"),
        new("network", "网络与临时缓存",
            "真题例句、在线释义、翻译、语音缓存及临时文件。",
            "项缓存", "暂无缓存",
            "将清除在线查询、翻译与语音缓存及临时文件，下次使用时重新获取。",
            "已清除网络与临时缓存。")
    ];

    public const string PageDescription = "按类别查看并清理本机缓存与学习记录；不会退出账号，也不会删除本地助记或云端词本。";
    public const string SafetyNote = "安全说明：以上清理仅影响本机缓存与记录，不会退出墨墨账号，也不会删除本地助记和云词本。";
    public const string NothingToClear = "当前没有可清除的缓存。";
    public const string View = "查看";

    public const string BackupTitle = "导出 / 导入学习数据";
    public const string BackupDescription = "把错题本、我的形近词、拼写易错记录、词根词缀小测进度和本机例句打包成一个文件，换电脑或在 Windows 与 Mac 之间都能导入。";
    public const string Export = "导出学习数据…";
    public const string Import = "导入学习数据…";
    public const string FileKind = "墨墨搜词学习数据";
    public const string ExportEmpty = "本机还没有可导出的学习数据。";
    public const string ImportConfirmTitle = "导入学习数据";
    public const string ImportConfirm = "导入会用备份中的数据替换本机对应的记录，备份里没有的项目保持不变；被替换的文件会另存一份（文件名以 .before-import 结尾）。\n\n继续导入吗？";
    public const string ImportNotBackup = "这个文件不是墨墨搜词导出的学习数据。";
    public const string ImportNothing = "备份中没有可导入的学习数据。";

    public static LocalDataCategory For(string id) =>
        Categories.FirstOrDefault(c => c.Id == id) ?? throw new ArgumentException($"Unknown data category {id}.", nameof(id));

    /// <summary>「12 个错题 · 3.2 KB」, 「12 个错题」, 「3.2 KB」 or the category's empty text.</summary>
    public static string Summary(string id, int count, long bytes)
    {
        var category = For(id);
        if (count > 0 && bytes > 0) return $"{count} {category.Unit} · {FormatBytes(bytes)}";
        if (count > 0) return $"{count} {category.Unit}";
        return bytes > 0 ? FormatBytes(bytes) : category.Empty;
    }

    public static string FormatBytes(long bytes)
    {
        if (bytes <= 0) return "0 B";
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:0.#} KB";
        return $"{bytes / (1024.0 * 1024.0):0.##} MB";
    }

    public static string Overview(int active) => active > 0 ? $"当前有 {active} 类数据可清理" : "当前没有可清理的缓存。";
    public static string ClearAllConfirm(IEnumerable<string> titles)
    {
        var list = titles.ToArray();
        return $"将一并清除以下 {list.Length} 类本机缓存与记录：\n{string.Join("、", list)}\n\n不会退出墨墨账号，也不会删除本地助记或云端词本。";
    }
    public static string ClearedAll(int count) => $"已清除全部 {count} 类本机缓存与记录。";

    public static string BackupFileName(DateTime date) => $"墨墨搜词学习数据-{date:yyyyMMdd}.zip";
    public static string Exported(IEnumerable<string> labels, string fileName) => $"已导出{string.Join("、", labels)}：{fileName}";
    public static string Imported(IEnumerable<string> labels) => $"已导入{string.Join("、", labels)}。";
    public static string ImportDamaged(string label) => $"备份中的「{label}」已损坏，没有导入任何数据。";
    public static string Failed(string message) => $"操作失败：{message}";

    public static object ForClient() => new
    {
        categories = Categories.Select(c => new
        {
            id = c.Id, title = c.Title, description = c.Description, unit = c.Unit,
            empty = c.Empty, confirm = c.Confirm, cleared = c.Cleared
        }),
        pageDescription = PageDescription, safetyNote = SafetyNote, nothingToClear = NothingToClear, view = View,
        clearAllConfirm = ClearAllConfirm(["{titles}"]).Replace("1 类", "{count} 类"),
        clearedAll = ClearedAll(0).Replace("0", "{count}"),
        backupTitle = BackupTitle, backupDescription = BackupDescription,
        export = Export, import = Import, fileKind = FileKind, exportEmpty = ExportEmpty,
        importConfirmTitle = ImportConfirmTitle, importConfirm = ImportConfirm,
        importNotBackup = ImportNotBackup, importNothing = ImportNothing
    };
}
