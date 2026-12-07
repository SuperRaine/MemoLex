using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;

namespace MemoLex.Services;

/// <summary>
/// The basic offline engine: Bergamot (Firefox's translation models) on Windows and older macOS,
/// the system translator on macOS 15 and later. It receives single lines without blank ones.
/// </summary>
public interface IOfflineTranslator
{
    Task<string[]> TranslateAsync(IReadOnlyList<string> lines, string pair, bool allowDownload,
        IProgress<string>? status, CancellationToken token);
}

public sealed class OfflineModelMissingException(string message) : Exception(message);

public sealed record OfflineModelFile(string Role, string FileName, long Size, string Sha256);

public sealed record OfflineModel(string Id, string Pair, string Title, IReadOnlyList<OfflineModelFile> Files)
{
    public long TotalSize => Files.Sum(file => file.Size);
    public string? File(string role) => Files.FirstOrDefault(file => file.Role == role)?.FileName;
}

/// <summary>Firefox translation models (MPL-2.0), mirrored on the project's GitHub release for download.</summary>
public static class OfflineModels
{
    public const string ReleaseTag = "translation-models-v1";
    public const string ReleaseBase = "https://github.com/SuperRaine/MemoLex/releases/download/" + ReleaseTag + "/";
    public const string CnbReleaseBase = "https://cnb.cool/SuperRaine/MemoLex/-/releases/download/" + ReleaseTag + "/";
    public const string SiteReleaseBase = "https://memolex.de5.net/dl/releases/" + ReleaseTag + "/";

    public static OfflineModel EnglishToChinese { get; } = new("enzh", "en|zh-CN", "英译中",
    [
        new("model", "model.bin", 43849787, "4e5accc141373565ddc8fa1565bceaa8d0c3482a82cab8131c719ebcc6c2157c"),
        new("lex", "lex.bin", 6506248, "4a5e5827788060f1d718a8132b69440929387514a045796e9b77f935db68c055"),
        new("srcvocab", "srcvocab.spm", 806952, "bd9b65504acc6d9726dd281f7defc2adb7c2c22d0688fe2f84697de25197c8c5"),
        new("trgvocab", "trgvocab.spm", 772004, "aded6993c36e440284d11cec3f6b8aef9c0e43188a772d80be342a713adf223d")
    ]);

    public static OfflineModel ChineseToEnglish { get; } = new("zhen", "zh-CN|en", "中译英",
    [
        new("model", "model.bin", 59504955, "3535442962ec8f4a553cc19b206befcac689ee9cddaea44fa91e21527fc30ac2"),
        new("lex", "lex.bin", 9220016, "cdcad3592dc2bc4676c34c4d37203f7649ee989195cf083cbb60f1ea011f976b"),
        new("vocab", "vocab.spm", 1359697, "dff594318ab7d8b7b60b844ab98ebe6b932ae8045fab15235404c787715965b3")
    ]);

    public static IReadOnlyList<OfflineModel> All { get; } = [EnglishToChinese, ChineseToEnglish];
    public static OfflineModel For(string pair) => pair == "zh-CN|en" ? ChineseToEnglish : EnglishToChinese;
    public static string AssetName(OfflineModel model, OfflineModelFile file) => "bergamot-" + model.Id + "-" + file.FileName + ".gz";
}

/// <summary>Finds bundled models and downloads missing ones into the user's profile, checking every byte.</summary>
public sealed class OfflineModelStore
{
    private static readonly string[] SourceOrder = ["cnb", "site", "ghproxy", "ghfast", "github"];
    private readonly string? _bundledRoot;
    private readonly string _downloadRoot;
    private readonly Func<string> _preferredSource;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public OfflineModelStore(string? bundledRoot, string downloadRoot, Func<string>? preferredSource = null)
    {
        _bundledRoot = bundledRoot;
        _downloadRoot = downloadRoot;
        _preferredSource = preferredSource ?? (() => "cnb");
    }

    public string DownloadRoot => _downloadRoot;

    /// <summary>The folder holding a complete copy of the model, or null when it still has to be downloaded.</summary>
    public string? Locate(OfflineModel model)
    {
        if (_bundledRoot != null)
        {
            var bundled = Path.Combine(_bundledRoot, model.Id);
            if (model.Files.All(file => SizeMatches(Path.Combine(bundled, file.FileName), file.Size))) return bundled;
        }
        var downloaded = Path.Combine(_downloadRoot, model.Id);
        var marker = Path.Combine(downloaded, ".verified");
        try
        {
            if (File.Exists(marker) && File.ReadAllText(marker).Trim() == Fingerprint(model)
                && model.Files.All(file => SizeMatches(Path.Combine(downloaded, file.FileName), file.Size))) return downloaded;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        return null;
    }

    public bool IsBundled(OfflineModel model) => Locate(model) is { } folder && _bundledRoot != null
        && Path.GetFullPath(folder).StartsWith(Path.GetFullPath(_bundledRoot), StringComparison.OrdinalIgnoreCase);

    public void Remove(OfflineModel model)
    {
        var folder = Path.Combine(_downloadRoot, model.Id);
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
    }

    private static bool SizeMatches(string path, long size)
    {
        try { return new FileInfo(path) is { Exists: true } info && info.Length == size; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return false; }
    }

    private static string Fingerprint(OfflineModel model) => string.Join(',', model.Files.Select(file => file.Sha256));

    public async Task<string> EnsureAsync(OfflineModel model, IProgress<string>? status, CancellationToken token)
    {
        if (Locate(model) is { } ready) return ready;
        await _gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            if (Locate(model) is { } again) return again;
            var target = Path.Combine(_downloadRoot, model.Id);
            var staging = target + ".partial";
            Directory.CreateDirectory(staging);
            using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = true }) { Timeout = Timeout.InfiniteTimeSpan };
            var version = typeof(OfflineModelStore).Assembly.GetName().Version?.ToString(3);
            http.DefaultRequestHeaders.UserAgent.ParseAdd("MemoLex/" + version);
            long done = 0;
            var total = model.TotalSize;
            foreach (var file in model.Files)
            {
                var destination = Path.Combine(staging, file.FileName);
                if (SizeMatches(destination, file.Size) && await HashAsync(destination, token).ConfigureAwait(false) == file.Sha256)
                { done += file.Size; continue; }
                await DownloadFileAsync(http, model, file, destination, written =>
                {
                    var percent = (int)Math.Min(99, (done + written) * 100 / Math.Max(1, total));
                    status?.Report($"正在下载{model.Title}离线模型（约 {total / 1048576 * 3 / 4} MB，仅首次）… {percent}%");
                }, token).ConfigureAwait(false);
                done += file.Size;
            }
            await File.WriteAllTextAsync(Path.Combine(staging, ".verified"), Fingerprint(model), token).ConfigureAwait(false);
            if (Directory.Exists(target)) Directory.Delete(target, true);
            Directory.Move(staging, target);
            status?.Report(model.Title + "离线模型已就绪。");
            return target;
        }
        finally { _gate.Release(); }
    }

    internal IReadOnlyList<string> Sources(OfflineModel model, OfflineModelFile file)
    {
        var asset = OfflineModels.AssetName(model, file);
        if (Environment.GetEnvironmentVariable("MEMOLEX_TRANSLATION_MODEL_BASE") is { Length: > 0 } custom
            && Uri.TryCreate(custom.TrimEnd('/') + "/" + asset, UriKind.Absolute, out var test)
            && (test.Scheme == Uri.UriSchemeHttps || test.IsLoopback))
            return [test.AbsoluteUri];
        var preferred = _preferredSource() switch
        {
            "cnb" => "cnb",
            "site" => "site",
            "ghproxy" or "gh-proxy" => "ghproxy",
            "ghfast" => "ghfast",
            "github" or "official" => "github",
            _ => "cnb"
        };
        return new[] { preferred }.Concat(SourceOrder.Where(id => id != preferred))
            .Select(id => UrlForSource(id, asset)).ToArray();
    }

    private static string UrlForSource(string id, string asset) => id switch
    {
        "cnb" => OfflineModels.CnbReleaseBase + asset,
        "site" => OfflineModels.SiteReleaseBase + asset,
        "ghproxy" => "https://gh-proxy.com/" + OfflineModels.ReleaseBase + asset,
        "ghfast" => "https://ghfast.top/" + OfflineModels.ReleaseBase + asset,
        _ => OfflineModels.ReleaseBase + asset
    };

    private async Task DownloadFileAsync(HttpClient http, OfflineModel model, OfflineModelFile file, string destination,
        Action<long> progress, CancellationToken token)
    {
        Exception? last = null;
        foreach (var url in Sources(model, file))
        {
            token.ThrowIfCancellationRequested();
            var temporary = destination + ".download";
            try
            {
                using var connect = CancellationTokenSource.CreateLinkedTokenSource(token);
                connect.CancelAfter(TimeSpan.FromSeconds(12));
                using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, connect.Token).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode) throw new HttpRequestException("HTTP " + (int)response.StatusCode);
                await using var network = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
                await using var unpacked = new GZipStream(network, CompressionMode.Decompress);
                using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                long written = 0;
                await using (var output = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16, true))
                {
                    var buffer = new byte[1 << 16];
                    while (true)
                    {
                        using var idle = CancellationTokenSource.CreateLinkedTokenSource(token);
                        idle.CancelAfter(TimeSpan.FromSeconds(25));
                        var count = await unpacked.ReadAsync(buffer, idle.Token).ConfigureAwait(false);
                        if (count == 0) break;
                        written += count;
                        if (written > file.Size) throw new InvalidDataException("模型文件大小不符。");
                        hash.AppendData(buffer, 0, count);
                        await output.WriteAsync(buffer.AsMemory(0, count), token).ConfigureAwait(false);
                        progress(written);
                    }
                }
                if (written != file.Size || Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant() != file.Sha256)
                    throw new InvalidDataException("模型文件校验失败。");
                File.Move(temporary, destination, true);
                return;
            }
            catch (Exception error) when (!token.IsCancellationRequested
                && error is HttpRequestException or IOException or InvalidDataException or OperationCanceledException)
            {
                last = error;
                try { File.Delete(temporary); } catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { }
            }
        }
        throw new OfflineModelMissingException($"{model.Title}离线模型下载失败，请检查网络后重试，或在设置中配置在线翻译 API。"
            + (last is InvalidDataException ? "（下载的文件不完整）" : ""));
    }

    private static async Task<string> HashAsync(string path, CancellationToken token)
    {
        await using var input = File.OpenRead(path);
        return Convert.ToHexString(await SHA256.HashDataAsync(input, token).ConfigureAwait(false)).ToLowerInvariant();
    }
}

/// <summary>Splits paragraphs into lines for the offline engine and tidies its Chinese punctuation.</summary>
public static class OfflineTextShaping
{
    internal sealed record Plan(IReadOnlyList<string> Lines, Func<IReadOnlyList<string>, string[]> Rebuild);

    internal static Plan Split(IReadOnlyList<string> texts)
    {
        var lines = new List<string>();
        var layout = new List<List<(string Prefix, int Index, string Suffix, string Raw)>>();
        foreach (var text in texts)
        {
            var parts = new List<(string, int, string, string)>();
            foreach (var raw in text.Replace("\r\n", "\n").Split('\n'))
            {
                var trimmed = raw.Trim();
                if (trimmed.Length == 0) { parts.Add(("", -1, "", raw)); continue; }
                var start = raw.Length - raw.TrimStart().Length;
                parts.Add((raw[..start], lines.Count, raw[(start + trimmed.Length)..], raw));
                lines.Add(trimmed);
            }
            layout.Add(parts);
        }
        return new Plan(lines, translated => layout.Select(parts => string.Join('\n', parts.Select(part =>
            part.Index < 0 ? part.Raw : part.Prefix + translated[part.Index] + part.Suffix))).ToArray());
    }

    private static bool Cjk(char value) => value is >= '㐀' and <= '鿿' or >= '豈' and <= '﫿';
    private static bool FullWidthPunctuation(char value) => "，。、；：？！（）《》“”‘’「」『』…—".Contains(value);
    private static bool Chinese(char value) => Cjk(value) || FullWidthPunctuation(value);

    public static string TidyChinese(string text)
    {
        var builder = new StringBuilder(text.Length);
        for (var index = 0; index < text.Length; index++)
        {
            var current = text[index];
            var previous = builder.Length > 0 ? builder[^1] : '\0';
            var next = index + 1 < text.Length ? text[index + 1] : '\0';
            var nextVisible = text.AsSpan(index + 1).TrimStart(' ') is { Length: > 0 } rest ? rest[0] : '\0';
            var afterChinese = Cjk(previous) || previous is '”' or '’' or '）' or '》';
            switch (current)
            {
                case ',' when afterChinese: builder.Append('，'); continue;
                case ';' when afterChinese: builder.Append('；'); continue;
                case ':' when afterChinese: builder.Append('：'); continue;
                case '?' when afterChinese: builder.Append('？'); continue;
                case '!' when afterChinese: builder.Append('！'); continue;
                case '.' when afterChinese && !char.IsAsciiDigit(next) && (nextVisible == '\0' || Chinese(nextVisible)): builder.Append('。'); continue;
                case '(' when Cjk(nextVisible) || afterChinese: builder.Append('（'); continue;
                case ')' when afterChinese: builder.Append('）'); continue;
                case ' ' when Chinese(previous) && Chinese(nextVisible):
                case ' ' when FullWidthPunctuation(previous):
                case ' ' when FullWidthPunctuation(nextVisible) && previous != '\0':
                    continue;
            }
            builder.Append(current);
        }
        return builder.ToString();
    }
}
