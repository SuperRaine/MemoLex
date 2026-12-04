using System.IO;

namespace MemoLex.Core;

/// <summary>
/// Removes the self-extracted .NET runtimes that earlier versions left behind.
/// The launcher (Windows) and the Swift shell (macOS) set DOTNET_BUNDLE_EXTRACT_BASE_DIR, and every build
/// unpacks into its own &lt;base&gt;/&lt;app&gt;/&lt;bundle id&gt; folder (about 160 MB on Windows) that .NET never removes.
/// Once this version is running, the sibling folders of its own one are deleted in the background,
/// skipping any folder another running instance still uses.
/// </summary>
internal static class BundleRuntimeCleanup
{
    private const string MarkerName = ".memolex-in-use";
    private const string TombstonePrefix = ".memolex-deleting-";
    /// <summary>Folders younger than this may be an extraction still in progress in another process.</summary>
    private static readonly TimeSpan MinimumAge = TimeSpan.FromMinutes(10);
    // Held open for the life of the process so that newer versions leave this folder alone.
    private static FileStream? _marker;

    private static StringComparison PathComparison =>
        OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    /// <summary>Marks this version's runtime folder as in use and removes the older ones after <paramref name="delay"/>.</summary>
    public static void StartInBackground(TimeSpan delay)
    {
        try
        {
            var current = CurrentExtractionDirectory();
            if (current is null) return;
            HoldMarker(current);
            _ = Task.Run(async () =>
            {
                try { await Task.Delay(delay).ConfigureAwait(false); RemoveStale(current); }
                catch { /* Cleanup is best effort and must never disturb the program. */ }
            });
        }
        catch { }
    }

    /// <summary>This process's own extraction folder, or null when it was not unpacked under DOTNET_BUNDLE_EXTRACT_BASE_DIR.</summary>
    internal static string? CurrentExtractionDirectory()
    {
        var configured = Environment.GetEnvironmentVariable("DOTNET_BUNDLE_EXTRACT_BASE_DIR");
        if (string.IsNullOrWhiteSpace(configured)) return null;
        string root;
        try { root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(configured)); } catch { return null; }
        var candidates = new List<string> { AppContext.BaseDirectory };
        // Builds that extract only native libraries (macOS) run from the executable's folder; the host
        // still lists the extraction folder among the native search directories.
        if (AppContext.GetData("NATIVE_DLL_SEARCH_DIRECTORIES") is string native)
            candidates.AddRange(native.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        foreach (var candidate in candidates) if (Matches(candidate, root) is { } found) return found;
        return null;
    }

    /// <summary>The candidate as a full path when it is exactly &lt;root&gt;/&lt;app&gt;/&lt;id&gt;.</summary>
    internal static string? Matches(string candidate, string root)
    {
        try
        {
            var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(candidate));
            var app = Path.GetDirectoryName(full);
            var parent = app is null ? null : Path.GetDirectoryName(app);
            return parent is not null && string.Equals(parent, root, PathComparison) && Directory.Exists(full) ? full : null;
        }
        catch { return null; }
    }

    /// <summary>Deletes every sibling of <paramref name="current"/> that no running instance uses; returns how many were removed.</summary>
    internal static int RemoveStale(string current, TimeSpan? minimumAge = null)
    {
        var app = Path.GetDirectoryName(current);
        if (app is null || !Directory.Exists(app)) return 0;
        var age = minimumAge ?? MinimumAge;
        var removed = 0;
        string[] folders;
        try { folders = Directory.GetDirectories(app); } catch { return 0; }
        foreach (var folder in folders)
        {
            try
            {
                if (string.Equals(Path.TrimEndingDirectorySeparator(folder), current, PathComparison)) continue;
                var info = new DirectoryInfo(folder);
                if (info.Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
                if (info.Name.StartsWith(TombstonePrefix, StringComparison.Ordinal)) { DeleteTree(folder); continue; }
                var touched = info.LastWriteTimeUtc > info.CreationTimeUtc ? info.LastWriteTimeUtc : info.CreationTimeUtc;
                if (DateTime.UtcNow - touched < age) continue;
                if (MarkerHeld(folder)) continue;
                // On Windows a folder whose files another process has loaded cannot be renamed, so a
                // successful rename proves no running instance (old builds included) is using it.
                var tombstone = Path.Combine(app, TombstonePrefix + Guid.NewGuid().ToString("N"));
                try { Directory.Move(folder, tombstone); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }
                DeleteTree(tombstone);
                removed++;
            }
            catch { }
        }
        return removed;
    }

    private static void HoldMarker(string current)
    {
        if (_marker is not null) return;
        try
        {
            // A shared lock: instances of this same version may all hold it, while a newer version's
            // exclusive probe in MarkerHeld fails for as long as any of them is running.
            _marker = new FileStream(Path.Combine(current, MarkerName), FileMode.OpenOrCreate, FileAccess.ReadWrite,
                FileShare.ReadWrite | FileShare.Delete);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private static bool MarkerHeld(string folder)
    {
        var path = Path.Combine(folder, MarkerName);
        if (!File.Exists(path)) return false;
        try { using var probe = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None); return false; }
        catch (IOException) { return true; }
        catch (UnauthorizedAccessException) { return true; }
    }

    private static void DeleteTree(string folder)
    {
        try { Directory.Delete(folder, recursive: true); return; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        // Read-only or briefly locked files: clear what can be cleared; the rest goes next time.
        try
        {
            foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            {
                try { File.SetAttributes(file, FileAttributes.Normal); File.Delete(file); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
            Directory.Delete(folder, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
