using System.IO;
using MemoLex.Core;

namespace MemoLex.Desktop;

internal sealed record CacheCategoryItem(
    string Id,
    string Title,
    string Description,
    string Summary,
    bool HasData,
    string ConfirmMessage)
{
    /// <summary>Opens the data itself (「查看」), for the categories that have a list of their own.</summary>
    public Action? Open { get; init; }

    public static CacheCategoryItem Of(string id, int count, long bytes, Action? open = null)
    {
        var text = LocalDataText.For(id);
        return new CacheCategoryItem(id, text.Title, text.Description, LocalDataText.Summary(id, count, bytes),
            count > 0 || bytes > 0, text.Confirm) { Open = open };
    }
}

internal sealed class CacheMaintenanceHost(
    Func<IReadOnlyList<CacheCategoryItem>> loadCategories,
    Func<string, string> clearCategory,
    Func<string> clearAll)
{
    public IReadOnlyList<CacheCategoryItem> LoadCategories() => loadCategories();
    public string ClearCategory(string id) => clearCategory(id);
    public string ClearAll() => clearAll();

    /// <summary>The learning-data files 导出 / 导入 carries; null hides the two buttons.</summary>
    public Func<IReadOnlyList<LocalDataPart>>? BackupParts { get; init; }
    /// <summary>Refreshes the windows that show the imported data.</summary>
    public Action? AfterImport { get; init; }

    public static string FormatBytes(long bytes) => LocalDataText.FormatBytes(bytes);

    public static long MeasureDirectoryBytes(string path)
    {
        try
        {
            if (!Directory.Exists(path)) return 0;
            long total = 0;
            foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
            {
                try { total += new FileInfo(file).Length; }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
            return total;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return 0; }
    }

    public static int ClearDirectoryBestEffort(string path)
    {
        var removed = 0;
        try
        {
            if (!Directory.Exists(path)) return 0;
            foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
            {
                try { File.Delete(file); removed++; }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
            foreach (var dir in Directory.EnumerateDirectories(path, "*", SearchOption.AllDirectories).OrderByDescending(d => d.Length))
            {
                try { Directory.Delete(dir, recursive: false); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return removed;
    }
}
