using System.Net.Http;
using System.Text.Json;

namespace MemoLex.Services;

public class TranslationException(string message) : Exception(message);

/// <param name="Offline">True when the basic offline engine produced the text.</param>
/// <param name="Notice">Why the configured online API was skipped, when it was.</param>
public sealed record TranslationResult(string Text, string Provider, bool Offline = false, string? Notice = null);
internal sealed record TranslationBatchResult(IReadOnlyList<string> Texts, string Provider, bool Offline = false, string? Notice = null);

/// <summary>
/// Paragraph translation. The user's own online API is tried first when one is configured;
/// the basic offline engine answers otherwise, and whenever the online API fails.
/// No translation key ships with the app.
/// </summary>
public sealed class TranslationClient : IDisposable
{
    private readonly HttpClient _http;
    private readonly object _state = new();
    private readonly Dictionary<CacheKey, TranslationBatchResult> _cache = new();
    private readonly Func<TranslationApiConfig?> _config;
    private readonly IOfflineTranslator? _offline;
    private readonly TimeSpan _retryCooldown;
    private DateTimeOffset _retryAfter;
    private string? _failedCredential, _failedMessage;

    public TranslationClient(Func<TranslationApiConfig?> config, IOfflineTranslator? offline)
        : this(config, offline, new HttpClientHandler { AllowAutoRedirect = false }) { }

    internal TranslationClient(Func<TranslationApiConfig?> config, IOfflineTranslator? offline, HttpMessageHandler handler,
        TimeSpan? retryCooldown = null)
    {
        _http = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        _config = config;
        _offline = offline;
        _retryCooldown = retryCooldown ?? TimeSpan.FromSeconds(25);
        var version = typeof(TranslationClient).Assembly.GetName().Version?.ToString(3);
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("MemoLex/" + version);
    }

    private TranslationApiConfig? Online => _config() is { IsUsable: true } config ? config : null;
    public bool HasOnlineApi => Online != null;
    public bool HasOfflineEngine => _offline != null;
    public string PreferredProvider => Online is { } config ? TranslationProviderCatalog.DisplayName(config.Provider)
        : _offline != null ? TranslationProviderCatalog.OfflineName : "";

    public async Task<TranslationResult> TranslateAsync(string text, string pair = "en|zh-CN",
        CancellationToken cancellationToken = default, IProgress<string>? status = null)
    {
        var result = await TranslateBatchAsync([text], pair, cancellationToken, status).ConfigureAwait(false);
        return new TranslationResult(result.Texts[0], result.Provider, result.Offline, result.Notice);
    }

    internal async Task<TranslationBatchResult> TranslateBatchAsync(IReadOnlyList<string> texts, string pair = "en|zh-CN",
        CancellationToken cancellationToken = default, IProgress<string>? status = null, bool allowModelDownload = true)
    {
        if (texts.Count is 0 or > 50 || texts.Any(string.IsNullOrWhiteSpace) || texts.Sum(text => (long)text.Length) > 5000)
            throw new ArgumentException("请输入 1–5000 个字符的段落。");
        if (pair is not ("en|zh-CN" or "zh-CN|en"))
            throw new ArgumentException("请选择英译中或中译英。");
        cancellationToken.ThrowIfCancellationRequested();

        var content = texts.Count == 1 ? texts[0] : JsonSerializer.Serialize(texts);
        string? notice = null;
        if (Online is { } config)
        {
            var credential = config.Fingerprint;
            var primary = new CacheKey(pair, content, texts.Count, credential);
            if (Cached(primary) is { } previous) return previous;
            if (CanUseOnline(credential, out var pausedMessage))
            {
                try
                {
                    var translated = await TranslateOnlineAsync(config, texts, pair, cancellationToken).ConfigureAwait(false);
                    return Remember(primary, new TranslationBatchResult(translated, TranslationProviderCatalog.DisplayName(config.Provider)));
                }
                catch (OnlineTranslationUnavailable error)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    Pause(credential, error.RetryAfter ?? _retryCooldown, error.Message);
                    notice = error.Message;
                }
            }
            else notice = pausedMessage;
        }

        if (_offline == null)
            throw new TranslationException(notice ?? "请先在设置的「翻译」页面配置在线翻译 API。");
        var fallback = new CacheKey(pair, content, texts.Count, "offline");
        if (Cached(fallback) is { } remembered) return remembered with { Notice = notice };
        var plan = OfflineTextShaping.Split(texts);
        string[] lines;
        try
        {
            lines = plan.Lines.Count == 0 ? []
                : await _offline.TranslateAsync(plan.Lines, pair, allowModelDownload, status, cancellationToken).ConfigureAwait(false);
        }
        catch (OfflineModelMissingException error) { throw new TranslationException(notice == null ? error.Message : notice + error.Message); }
        if (lines.Length != plan.Lines.Count || lines.Any(line => line == null))
            throw new TranslationException("基础离线引擎没有返回完整译文，请重试。");
        if (pair == "en|zh-CN") lines = lines.Select(OfflineTextShaping.TidyChinese).ToArray();
        var rebuilt = plan.Rebuild(lines);
        return Remember(fallback, new TranslationBatchResult(rebuilt, TranslationProviderCatalog.OfflineName, true)) with { Notice = notice };
    }

    /// <summary>Checks a configuration from the settings page, without touching the cache or the pause state.</summary>
    public async Task<string> TestAsync(TranslationApiConfig config, CancellationToken token)
    {
        if (!config.IsUsable) throw new TranslationException("请先填写必填项。");
        try
        {
            var result = await TranslateOnlineAsync(config, ["Reading widely is the best way to learn new words."], "en|zh-CN", token)
                .ConfigureAwait(false);
            return result[0];
        }
        catch (OnlineTranslationUnavailable error) { throw new TranslationException(error.Message); }
    }

    private async Task<string[]> TranslateOnlineAsync(TranslationApiConfig config, IReadOnlyList<string> texts, string pair,
        CancellationToken cancellation)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        timeout.CancelAfter(config.Provider == "openai" ? TimeSpan.FromSeconds(60) : TimeSpan.FromSeconds(15));
        try
        {
            var result = await OnlineTranslators.TranslateAsync(_http, config, texts, pair, timeout.Token).ConfigureAwait(false);
            cancellation.ThrowIfCancellationRequested();
            return result;
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            throw new OnlineTranslationUnavailable(TranslationProviderCatalog.DisplayName(config.Provider) + "未能及时返回。");
        }
    }

    private TranslationBatchResult? Cached(CacheKey key)
    {
        lock (_state) return _cache.GetValueOrDefault(key);
    }

    private TranslationBatchResult Remember(CacheKey key, TranslationBatchResult result)
    {
        lock (_state)
        {
            if (_cache.Count >= 64) _cache.Remove(_cache.Keys.First());
            return _cache[key] = result with { Notice = null };
        }
    }

    private bool CanUseOnline(string credential, out string? message)
    {
        lock (_state)
        {
            var paused = _failedCredential == credential && DateTimeOffset.UtcNow < _retryAfter;
            message = paused ? _failedMessage : null;
            return !paused;
        }
    }

    private void Pause(string credential, TimeSpan interval, string message)
    {
        lock (_state)
        {
            var until = DateTimeOffset.UtcNow + interval;
            _failedMessage = message;
            if (_failedCredential == credential && until <= _retryAfter) return;
            _failedCredential = credential;
            _retryAfter = until;
        }
    }

    /// <summary>Lets a changed configuration be tried again at once.</summary>
    public void ResetOnlinePause()
    {
        lock (_state) { _failedCredential = null; _failedMessage = null; _retryAfter = default; }
    }

    private readonly record struct CacheKey(string Pair, string Text, int TextCount, string Credential);
    public int CachedCount { get { lock (_state) return _cache.Count; } }
    public int ClearCache() { lock (_state) { var count = _cache.Count; _cache.Clear(); return count; } }
    public void Dispose() => _http.Dispose();
}
