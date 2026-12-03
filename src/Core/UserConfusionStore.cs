using System.IO;
using System.Text.Json;

namespace MemoLex.Core;

public sealed record UserConfusionPair(string A, string B, DateTimeOffset Added);

/// <summary>
/// 「我的形近词」: look-alike pairs the user added from 形近区分 or from a wrong pick in the sentence quiz.
/// Every change is pushed into <see cref="WordConfusionBank"/>, so both words then list each other first
/// among their 形近词 and the sentence quiz can use them as distractors.
/// </summary>
public sealed class UserConfusionStore
{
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

    /// <summary>Reads the file again (after an import replaced it) and passes the pairs on.</summary>
    public void Reload()
    {
        lock (_gate)
        {
            try
            {
                _pairs = File.Exists(_path)
                    ? JsonSerializer.Deserialize<List<UserConfusionPair>>(File.ReadAllText(_path), Json)?
                        .Where(p => p != null && Valid(p.A) && Valid(p.B) && !Same(p.A, p.B)).ToList() ?? []
                    : [];
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
            {
                _pairs = [];
            }
            Publish();
        }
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

    /// <summary>Removes the pair if it is there. Returns whether it was.</summary>
    public bool Remove(string a, string b)
    {
        lock (_gate)
        {
            if (_pairs.RemoveAll(p => Matches(p, a, b)) == 0) return false;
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
        lock (_gate) return _pairs.Any(p => Matches(p, a, b));
    }

    /// <summary>Adds the pair, or removes it when it is already there. Returns whether it is now added.</summary>
    public bool Toggle(string a, string b)
    {
        a = (a ?? "").Trim();
        b = (b ?? "").Trim();
        if (!Valid(a) || !Valid(b) || Same(a, b)) return false;
        lock (_gate)
        {
            var added = _pairs.RemoveAll(p => Matches(p, a, b)) == 0;
            if (added) _pairs.Add(new UserConfusionPair(a, b, DateTimeOffset.Now));
            Save();
            Publish();
            return added;
        }
    }

    private static bool Valid(string? word) => !string.IsNullOrWhiteSpace(word) && word.Length <= 40;
    private static bool Same(string a, string b) => a.Trim().Equals(b.Trim(), StringComparison.OrdinalIgnoreCase);
    private static bool Matches(UserConfusionPair p, string a, string b) =>
        (Same(p.A, a) && Same(p.B, b)) || (Same(p.A, b) && Same(p.B, a));

    private void Publish() => WordConfusionBank.SetUserPairs(_pairs.Select(p => (p.A, p.B)));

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
    public const string AddTooltip = "加入「我的形近词」：以后查这两个词时，对方会排在形近词最前面，例句自测也会拿它出干扰项";
    public const string AddedTooltip = "已在「我的形近词」中，点击移除";
    public const string Builtin = "内置形近组";
    public const string BuiltinTooltip = "这两个词已在内置的形近词区分记法里；也可以加入「我的形近词」集中复习";

    /// <summary>The button under a wrong pick of a look-alike word in the sentence quiz.</summary>
    public static string QuizAdd(string answer, string chosen) => $"＋ 把 {answer} / {chosen} 加入我的形近词";
    public static string QuizAdded(string answer, string chosen) => $"✓ 已加入我的形近词：{answer} / {chosen}（点击移除）";

    // The 「我的形近词」 list, opened from the 形近区分 window and from 「设置 → 数据与缓存」.
    public const string ListTitle = "我的形近词";
    public const string ListOpenTooltip = "查看、移除自己加入的形近词对";
    public const string ListIntro = "自己加入的形近词对，最新加入的在前。查其中任一个词时，另一个会排在形近词最前面，例句自测也会拿它出干扰项。";
    public const string ListEmpty = "还没有加入形近词。在「形近区分」里，或例句自测选错了形近词时，点「＋ 加入我的形近词」即可收录。";
    public const string ListSearch = "筛选单词";
    public const string ListNoMatch = "没有包含这个拼写的词对。";
    public const string Compare = "形近区分";
    public const string Remove = "移除";
    public static string ListCount(int count) => $"共 {count} 对";
    public static string AddedOn(DateTimeOffset added) => $"{added.LocalDateTime:yyyy-MM-dd} 加入";
    public static string Removed(string a, string b) => $"已从我的形近词移除 {a} / {b}。";

    public static object ForClient() => new
    {
        add = Add, added = Added, addTooltip = AddTooltip, addedTooltip = AddedTooltip,
        builtin = Builtin, builtinTooltip = BuiltinTooltip,
        quizAdd = QuizAdd("{answer}", "{chosen}"), quizAdded = QuizAdded("{answer}", "{chosen}"),
        listTitle = ListTitle, listOpenTooltip = ListOpenTooltip, listIntro = ListIntro,
        listEmpty = ListEmpty, listSearch = ListSearch, listNoMatch = ListNoMatch, compare = Compare, remove = Remove,
        listCount = ListCount(0).Replace("0", "{count}"), removed = Removed("{a}", "{b}")
    };
}
