using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace MemoLex.Services;

internal sealed record MigrationSource(string Id, string Label)
{
    private const string GitHubPrefix = "https://github.com/SuperRaine/LingLex/releases/download/";
    private const string CnbPrefix = "https://cnb.cool/SuperRaine/LingLex/-/releases/download/";
    private const string SitePrefix = "https://linglex.bbroot.com/dl/releases/";

    internal Uri Address(Uri original)
    {
        if (Id == "cnb" && original.AbsoluteUri.StartsWith(GitHubPrefix, StringComparison.Ordinal))
            return new Uri(CnbPrefix + original.AbsoluteUri[GitHubPrefix.Length..]);
        if (Id == "site" && original.AbsoluteUri.StartsWith(GitHubPrefix, StringComparison.Ordinal))
            return new Uri(SitePrefix + original.AbsoluteUri[GitHubPrefix.Length..]);
        return original;
    }

    public override string ToString() => Label;
}

internal sealed class LingLexMigrationClient : IDisposable
{
    internal const string HomepageUrl = "https://linglex.bbroot.com/";
    internal const string MirrorHomepageUrl = "https://linglex.kicp.fun/";
    internal const string QuarkDownloadUrl = "https://linglex.bbroot.com/quark.html";
    internal const string RepositoryUrl = "https://github.com/SuperRaine/LingLex";
    internal const string SiteLatestUrl = "https://linglex.bbroot.com/dl/latest";
    internal const string GitHubLatestUrl = "https://api.github.com/repos/SuperRaine/LingLex/releases/latest";
    private const long MaxPackage = 2L * 1024 * 1024 * 1024;

    internal static IReadOnlyList<MigrationSource> Sources { get; } = Array.AsReadOnly(new[]
    {
        new MigrationSource("cnb", "CNB 国内源（推荐）"),
        new MigrationSource("site", "官网通道"),
        new MigrationSource("auto", "自动选择"),
        new MigrationSource("github", "GitHub 官方")
    });

    internal static string MigrationDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MemoLex", "migration");

    private readonly HttpClient _http;
    private readonly TimeSpan _connectTimeout = TimeSpan.FromSeconds(10);
    private readonly TimeSpan _idleTimeout = TimeSpan.FromSeconds(25);

    public LingLexMigrationClient() : this(new HttpClientHandler { AllowAutoRedirect = false }) { }

    internal LingLexMigrationClient(HttpMessageHandler handler)
    {
        _http = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        var ver = typeof(LingLexMigrationClient).Assembly.GetName().Version?.ToString(3) ?? "3.0.0";
        _http.DefaultRequestHeaders.UserAgent.ParseAdd($"MemoLex/{ver}");
    }

    internal static bool AllowedUri(Uri uri)
    {
        if (uri.Scheme != "https" || !uri.IsDefaultPort || uri.UserInfo.Length > 0) return false;
        if (uri.Host is "api.github.com" or "github.com" || uri.Host.EndsWith(".githubusercontent.com", StringComparison.OrdinalIgnoreCase))
            return true;
        if (uri.Host.Equals("cnb.cool", StringComparison.OrdinalIgnoreCase)
            && uri.AbsolutePath.StartsWith("/SuperRaine/LingLex/-/releases/download/", StringComparison.Ordinal))
            return true;
        if (uri.Host.EndsWith(".cnb.cool", StringComparison.OrdinalIgnoreCase))
            return true;
        if (uri.Host.Equals("linglex.bbroot.com", StringComparison.OrdinalIgnoreCase)
            && (uri.AbsolutePath == "/dl/latest" || uri.AbsolutePath.StartsWith("/dl/releases/", StringComparison.Ordinal)))
            return true;
        return false;
    }

    private static bool CanonicalLingLexAsset(UpdateAsset asset) =>
        asset.Url.Scheme == "https" && asset.Url.Host == "github.com" && asset.Url.IsDefaultPort
        && asset.Url.UserInfo.Length == 0 && asset.Url.Query.Length == 0 && asset.Url.Fragment.Length == 0
        && Regex.IsMatch(asset.Url.AbsolutePath, @"^/SuperRaine/LingLex/releases/download/v?\d+\.\d+\.\d+/[^/]+$", RegexOptions.CultureInvariant)
        && Uri.UnescapeDataString(asset.Url.Segments[^1]) == asset.Name;

    private async Task<HttpResponseMessage> GetAsync(Uri uri, CancellationToken token, RangeHeaderValue? range = null)
    {
        for (var hop = 0; hop <= 5; hop++)
        {
            if (!AllowedUri(uri)) throw new UpdateException("小灵搜词下载地址不受支持。");
            using var req = new HttpRequestMessage(HttpMethod.Get, uri);
            req.Headers.Range = range;
            if (uri.Host == "api.github.com") req.Headers.Accept.ParseAdd("application/vnd.github+json");
            using var connect = CancellationTokenSource.CreateLinkedTokenSource(token);
            connect.CancelAfter(_connectTimeout);
            var response = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, connect.Token).ConfigureAwait(false);
            if ((int)response.StatusCode is 301 or 302 or 303 or 307 or 308)
            {
                var location = response.Headers.Location;
                response.Dispose();
                if (location == null) throw new UpdateException("下载跳转地址无效。");
                uri = location.IsAbsoluteUri ? location : new Uri(uri, location);
                continue;
            }
            if (response.IsSuccessStatusCode) return response;
            var status = response.StatusCode;
            response.Dispose();
            throw new UpdateException($"无法连接下载服务（HTTP {(int)status}），正在尝试备用通道。", status);
        }
        throw new UpdateException("下载跳转次数过多。");
    }

    private async Task<string> ReadTextAsync(Uri uri, int limit, CancellationToken token)
    {
        using var response = await GetAsync(uri, token).ConfigureAwait(false);
        if (response.Content.Headers.ContentLength > limit) throw new UpdateException("发布信息体积异常。");
        await using var stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        using var ms = new MemoryStream();
        var buf = new byte[8192];
        while (true)
        {
            var n = await stream.ReadAsync(buf, token).ConfigureAwait(false);
            if (n == 0) break;
            if (ms.Length + n > limit) throw new UpdateException("发布信息体积异常。");
            ms.Write(buf, 0, n);
        }
        return System.Text.Encoding.UTF8.GetString(ms.ToArray());
    }

    public async Task<UpdateRelease> GetLatestAsync(CancellationToken token = default)
    {
        using var overall = CancellationTokenSource.CreateLinkedTokenSource(token);
        overall.CancelAfter(TimeSpan.FromSeconds(22));
        string? json = null;
        Exception? lastError = null;
        foreach (var endpoint in new[] { SiteLatestUrl, GitHubLatestUrl })
        {
            try
            {
                using var attempt = CancellationTokenSource.CreateLinkedTokenSource(overall.Token);
                attempt.CancelAfter(TimeSpan.FromSeconds(10));
                json = await ReadTextAsync(new Uri(endpoint), 2 * 1024 * 1024, attempt.Token).ConfigureAwait(false);
                break;
            }
            catch (Exception ex) when (!token.IsCancellationRequested && ex is UpdateException or HttpRequestException or OperationCanceledException)
            {
                lastError = ex;
            }
        }
        if (json == null)
            throw new UpdateException("暂时无法获取小灵搜词最新版本信息，请检查网络或点击下方按钮前往官网下载。", (lastError as UpdateException)?.StatusCode);

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("tag_name", out var tagProp)
            || !GitHubUpdateClient.TryVersion(tagProp.GetString(), out var version)
            || (root.TryGetProperty("draft", out var draftProp) && draftProp.GetBoolean())
            || (root.TryGetProperty("prerelease", out var preProp) && preProp.GetBoolean()))
        {
            throw new UpdateException("未找到可用的小灵搜词正式版本。");
        }
        var tag = tagProp.GetString()!;
        var page = new Uri($"{RepositoryUrl}/releases/tag/{tag}");
        var assets = root.GetProperty("assets").EnumerateArray().ToArray();

        UpdateAsset? FindAsset(string name)
        {
            var matches = assets.Where(a => a.TryGetProperty("name", out var n) && n.GetString() == name).ToArray();
            if (matches.Length != 1) return null;
            var a = matches[0];
            var expected = $"{RepositoryUrl}/releases/download/{tag}/{name}";
            if (!a.TryGetProperty("browser_download_url", out var urlProp) || urlProp.GetString() != expected) return null;
            if (!a.TryGetProperty("size", out var sizeProp) || !sizeProp.TryGetInt64(out var size) || size is <= 0 or > MaxPackage) return null;
            var digest = a.TryGetProperty("digest", out var d) && d.ValueKind == JsonValueKind.String ? d.GetString() ?? "" : "";
            var sha = digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? digest[7..] : "";
            if (!Regex.IsMatch(sha, "^[0-9a-fA-F]{64}$")) return null;
            return new UpdateAsset(name, new Uri(expected), size, sha);
        }

        var stem = $"LingLex-{version}-Windows-x64";
        var installer = FindAsset(stem + "-Setup.msi");
        var portable = FindAsset(stem + ".zip");
        if (installer == null && portable == null)
            throw new UpdateException("小灵搜词最新版本暂未提供 Windows 安装包，请前往官网下载。");

        var notes = root.TryGetProperty("body", out var body) && body.ValueKind == JsonValueKind.String ? body.GetString() ?? "" : "";
        return new UpdateRelease(version, page, notes.Length > 16000 ? notes[..16000] : notes, installer, portable);
    }

    private async Task<int> ReadStreamAsync(Stream input, Memory<byte> buffer, CancellationToken token)
    {
        using var idle = CancellationTokenSource.CreateLinkedTokenSource(token);
        idle.CancelAfter(_idleTimeout);
        try { return await input.ReadAsync(buffer, idle.Token).ConfigureAwait(false); }
        catch (IOException ex) { throw new HttpRequestException("下载连接中断。", ex); }
    }

    private static void ValidateRange(HttpResponseMessage response, long offset, long size)
    {
        if (response.StatusCode == HttpStatusCode.PartialContent)
        {
            var range = response.Content.Headers.ContentRange;
            if (range is not { HasRange: true, HasLength: true } || range.From != offset || range.Length != size || range.To >= size || range.To < range.From)
                throw new UpdateException("下载源续传范围异常。");
        }
        else if (response.StatusCode != HttpStatusCode.OK)
        {
            throw new UpdateException("下载源暂时不可用。");
        }
    }

    public async Task<string> DownloadAsync(
        UpdateAsset asset,
        string preferredSourceId,
        IProgress<DownloadProgress>? progress = null,
        IProgress<string>? status = null,
        CancellationToken token = default)
    {
        if (!Regex.IsMatch(asset.Sha256, "^[0-9a-fA-F]{64}$")
            || Path.GetFileName(asset.Name) != asset.Name
            || asset.Name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || asset.Size is <= 0 or > MaxPackage
            || !CanonicalLingLexAsset(asset))
        {
            throw new UpdateException("小灵搜词安装包校验信息不完整。");
        }

        Directory.CreateDirectory(MigrationDirectory);
        var target = Path.Combine(MigrationDirectory, asset.Name);
        var partial = target + ".part";
        if (File.Exists(target) && await GitHubUpdateClient.ValidFileAsync(target, asset, token).ConfigureAwait(false))
            return target;
        if (File.Exists(partial) && new FileInfo(partial).Length >= asset.Size)
        {
            if (await GitHubUpdateClient.ValidFileAsync(partial, asset, token).ConfigureAwait(false))
            {
                File.Move(partial, target, true);
                return target;
            }
            File.Delete(partial);
        }

        var concrete = Sources.Where(s => s.Id != "auto").ToArray();
        var ordered = concrete.FirstOrDefault(s => s.Id == preferredSourceId) is { } chosen
            ? new[] { chosen }.Concat(concrete.Where(s => s.Id != chosen.Id)).ToArray()
            : concrete;

        using var overall = CancellationTokenSource.CreateLinkedTokenSource(token);
        overall.CancelAfter(TimeSpan.FromMinutes(30));

        foreach (var candidate in ordered)
        {
            overall.Token.ThrowIfCancellationRequested();
            status?.Report($"正在连接 {candidate.Label}…");
            try
            {
                var offset = File.Exists(partial) ? new FileInfo(partial).Length : 0;
                using var response = await GetAsync(candidate.Address(asset.Url), overall.Token, offset > 0 ? new RangeHeaderValue(offset, null) : null).ConfigureAwait(false);
                ValidateRange(response, offset, asset.Size);
                if (response.StatusCode == HttpStatusCode.OK) offset = 0;
                var expected = asset.Size - offset;
                if (response.Content.Headers.ContentLength is { } len && len != expected)
                    throw new UpdateException("下载源返回的文件大小不符。");

                status?.Report($"正在下载小灵搜词 · {candidate.Label}");
                progress?.Report(new DownloadProgress(offset, asset.Size, candidate.Label));
                await using (var output = new FileStream(partial, offset > 0 ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None, 65536, true))
                await using (var input = await response.Content.ReadAsStreamAsync(overall.Token).ConfigureAwait(false))
                {
                    var buffer = new byte[65536];
                    var total = offset;
                    while (true)
                    {
                        var count = await ReadStreamAsync(input, buffer, overall.Token).ConfigureAwait(false);
                        if (count == 0) break;
                        total += count;
                        if (total > asset.Size) throw new UpdateException("下载文件超出预期大小。");
                        await output.WriteAsync(buffer.AsMemory(0, count), overall.Token).ConfigureAwait(false);
                        progress?.Report(new DownloadProgress(total, asset.Size, candidate.Label));
                    }
                    if (total != asset.Size) throw new HttpRequestException("下载未完成。");
                }

                status?.Report("下载完成，正在校验 SHA-256…");
                if (!await GitHubUpdateClient.ValidFileAsync(partial, asset, overall.Token).ConfigureAwait(false))
                {
                    File.Delete(partial);
                    throw new UpdateException("安装包校验未通过，正在尝试备用源。");
                }
                File.Move(partial, target, true);
                return target;
            }
            catch (Exception ex) when (!overall.IsCancellationRequested && ex is UpdateException or HttpRequestException or OperationCanceledException)
            {
                status?.Report($"{candidate.Label} 暂不可用，正在切换备用源…");
            }
        }
        throw new UpdateException("所有下载源暂时不可用，请稍后重试或点击下方按钮前往小灵搜词官网手动下载。");
    }

    /// <summary>
    /// Installs LingLex side-by-side without overwriting MemoLex, then launches LingLex.
    /// Returns the path of the launched LingLex.exe.
    /// </summary>
    public static async Task<string> InstallSideBySideAndLaunchAsync(
        string packagePath,
        bool isPortableZip,
        IProgress<string>? status = null,
        CancellationToken token = default)
    {
        if (!File.Exists(packagePath))
            throw new UpdateException("找不到已下载的小灵搜词安装包，请重新下载。");

        string lingLexExe;
        if (!isPortableZip)
        {
            var header = new byte[8];
            await using (var fs = File.OpenRead(packagePath))
            {
                if (await fs.ReadAsync(header, token).ConfigureAwait(false) < 8
                    || !header.AsSpan().SequenceEqual(new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 }))
                    throw new UpdateException("MSI 安装包格式无效，请重新下载。");
            }

            status?.Report("正在安装小灵搜词（独立安装，不会覆盖墨墨搜词）…");
            var msiexec = Path.Combine(Environment.SystemDirectory, "msiexec.exe");
            using var proc = Process.Start(new ProcessStartInfo(msiexec)
            {
                Arguments = $"/i \"{packagePath}\" /passive /norestart",
                UseShellExecute = false
            }) ?? throw new UpdateException("无法启动 Windows 安装程序。");

            await proc.WaitForExitAsync(token).ConfigureAwait(false);
            if (proc.ExitCode == 1602)
                throw new UpdateException("安装已取消。随时可以重新点击一键安装。");
            if (proc.ExitCode != 0 && proc.ExitCode != 3010)
                throw new UpdateException($"MSI 安装程序返回错误码 {proc.ExitCode}，可尝试切换为「便携版 ZIP」或前往官网手动安装。");

            lingLexExe = FindInstalledLingLexExe()
                ?? throw new UpdateException("安装已完成，但未定位到小灵搜词主程序，请从开始菜单或桌面快捷方式启动。");
        }
        else
        {
            status?.Report("正在解压小灵搜词便携版至独立目录…");
            var targetDir = ChoosePortableInstallDirectory();
            await Task.Run(() => ExtractLingLexZip(packagePath, targetDir), token).ConfigureAwait(false);
            lingLexExe = Path.Combine(targetDir, "LingLex.exe");
            if (!File.Exists(lingLexExe))
                throw new UpdateException("便携版解压完成，但未找到 LingLex.exe。");
        }

        status?.Report("安装完成，正在启动小灵搜词…");
        Process.Start(new ProcessStartInfo(lingLexExe)
        {
            WorkingDirectory = Path.GetDirectoryName(lingLexExe) ?? "",
            UseShellExecute = true
        });
        return lingLexExe;
    }

    internal static string? FindInstalledLingLexExe()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\SuperRaine\LingLex\Installer");
            var dir = key?.GetValue("InstallDirectory") as string;
            if (!string.IsNullOrWhiteSpace(dir))
            {
                var candidate = Path.Combine(dir, "LingLex.exe");
                if (File.Exists(candidate)) return candidate;
            }
        }
        catch { }

        var fallback = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "LingLex", "LingLex.exe");
        return File.Exists(fallback) ? fallback : null;
    }

    private static string ChoosePortableInstallDirectory()
    {
        var defaultDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "LingLex");
        try
        {
            // Place side-by-side next to MemoLex folder if writable, never inside MemoLex itself.
            var baseDir = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var appRoot = Path.GetFileName(baseDir).Equals("app", StringComparison.OrdinalIgnoreCase)
                ? Directory.GetParent(baseDir)?.FullName
                : baseDir;
            var parent = string.IsNullOrEmpty(appRoot) ? null : Directory.GetParent(appRoot)?.FullName;
            if (!string.IsNullOrEmpty(parent))
            {
                var sibling = Path.Combine(parent, "小灵搜词");
                if (!sibling.Equals(appRoot, StringComparison.OrdinalIgnoreCase))
                {
                    Directory.CreateDirectory(sibling);
                    var probe = Path.Combine(sibling, ".write-probe");
                    File.WriteAllText(probe, "ok");
                    File.Delete(probe);
                    return sibling;
                }
            }
        }
        catch { }
        Directory.CreateDirectory(defaultDir);
        return defaultDir;
    }

    private static void ExtractLingLexZip(string archive, string destination)
    {
        var root = Path.GetFullPath(destination) + Path.DirectorySeparatorChar;
        Directory.CreateDirectory(root);
        using var zip = ZipFile.OpenRead(archive);
        var entries = new List<(ZipArchiveEntry Entry, string Relative)>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long total = 0;

        foreach (var item in zip.Entries)
        {
            var path = item.FullName.Replace('\\', '/');
            if (path == "LingLex/" && item.Name.Length == 0) continue;
            if (!path.StartsWith("LingLex/", StringComparison.Ordinal)
                || path.Contains(':')
                || path.Split('/').Any(p => p is ".." or ".")
                || ((item.ExternalAttributes >> 16) & 0xF000) == 0xA000)
                throw new UpdateException("小灵搜词便携包包含无效路径。");

            var relative = path[8..];
            if (relative.Length == 0 || (relative.Split('/').Any(p => p.Length == 0) && item.Name.Length > 0))
                throw new UpdateException("小灵搜词便携包路径异常。");
            var full = Path.GetFullPath(Path.Combine(root, relative));
            if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                throw new UpdateException("便携包文件超出目标目录。");
            if (item.Name.Length == 0) continue;
            if (!seen.Add(relative)) throw new UpdateException("便携包包含重复文件。");
            total += item.Length;
            if (total > 4L * 1024 * 1024 * 1024 || entries.Count >= 20000)
                throw new UpdateException("便携包解压体积异常。");
            entries.Add((item, relative));
        }

        if (!seen.Contains("LingLex.exe"))
            throw new UpdateException("便携包缺少 LingLex.exe 主程序。");

        foreach (var (entry, relative) in entries)
        {
            var destPath = Path.Combine(root, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(destPath)!);
            entry.ExtractToFile(destPath, overwrite: true);
        }
    }

    public void Dispose() => _http.Dispose();
}
