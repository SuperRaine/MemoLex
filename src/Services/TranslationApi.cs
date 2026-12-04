using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MemoLex.Services;

/// <summary>The user's own online translation API. Nothing here is bundled with the app.</summary>
public sealed class TranslationApiConfig
{
    public string Provider { get; set; } = "";
    public string Key { get; set; } = "";
    public string Secret { get; set; } = "";
    public string Region { get; set; } = "";
    public string Endpoint { get; set; } = "";
    public string Model { get; set; } = "";

    [JsonIgnore]
    public bool IsUsable => TranslationProviderCatalog.Find(Provider) is { } provider
        && provider.Fields.Where(field => !field.Optional).All(field => Value(field.Id).Trim().Length > 0);

    public string Value(string field) => field switch
    {
        "key" => Key, "secret" => Secret, "region" => Region, "endpoint" => Endpoint, "model" => Model, _ => ""
    };

    public TranslationApiConfig With(string field, string value)
    {
        var copy = Clone();
        value = value.Trim();
        switch (field)
        {
            case "key": copy.Key = value; break;
            case "secret": copy.Secret = value; break;
            case "region": copy.Region = value; break;
            case "endpoint": copy.Endpoint = value; break;
            case "model": copy.Model = value; break;
        }
        return copy;
    }

    public TranslationApiConfig Clone() => new()
        { Provider = Provider, Key = Key, Secret = Secret, Region = Region, Endpoint = Endpoint, Model = Model };

    /// <summary>A fingerprint that changes when any credential changes, without keeping the secret itself.</summary>
    internal string Fingerprint => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
        string.Join('\u0001', Provider, Key, Secret, Region, Endpoint, Model))));

    public static TranslationApiConfig? Parse(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Object) return null;
        string Read(string name) => value.TryGetProperty(name, out var field) && field.ValueKind == JsonValueKind.String
            ? (field.GetString() ?? "").Trim() : "";
        var config = new TranslationApiConfig
        {
            Provider = Read("provider"), Key = Read("key"), Secret = Read("secret"),
            Region = Read("region"), Endpoint = Read("endpoint"), Model = Read("model")
        };
        return config.Provider.Length == 0 ? null : config;
    }
}

public sealed record TranslationProviderField(string Id, string Label, string Placeholder, bool Secret, bool Optional = false, string Default = "");

public sealed record TranslationProviderInfo(string Id, string Name, string Quota, string SignupUrl, string SignupLabel,
    IReadOnlyList<string> Steps, IReadOnlyList<TranslationProviderField> Fields, string Note = "");

public static class TranslationProviderCatalog
{
    public const string OfflineName = "基础离线引擎";
    public const string BetterQualityHint = "配置在线翻译 API 可获得更佳的长难句质量。";

    public static IReadOnlyList<TranslationProviderInfo> All { get; } =
    [
        new("tencent", "腾讯云机器翻译", "每月 500 万字符免费",
            "https://console.cloud.tencent.com/tmt", "打开腾讯云控制台",
            [
                "注册腾讯云账号并完成实名认证。",
                "在控制台搜索「机器翻译」，点击开通（免费额度自动生效）。",
                "打开「访问管理 → API 密钥管理」，新建密钥，复制 SecretId 和 SecretKey。",
                "建议新建只授权「机器翻译」的子账号密钥，并确认没有开通后付费，以免超额计费。"
            ],
            [
                new("key", "SecretId", "AKID 开头的一串字符", false),
                new("secret", "SecretKey", "与 SecretId 配对的密钥", true),
                new("region", "地域", "ap-guangzhou", false, true, "ap-guangzhou")
            ]),
        new("azure", "微软翻译（Azure）", "免费层 F0 每月 200 万字符",
            "https://portal.azure.com/#create/Microsoft.CognitiveServicesTextTranslation", "打开 Azure 门户",
            [
                "注册 Azure 账号（需要验证手机和银行卡，免费层不扣费）。",
                "创建「翻译器」资源，定价层选择 F0（免费）。",
                "在资源的「密钥和终结点」页面复制「密钥 1」和「位置/区域」。"
            ],
            [
                new("key", "密钥", "资源的密钥 1", true),
                new("region", "位置/区域", "例如 eastasia；全局资源可留空", false, true)
            ],
            "F0 免费层用完当月额度后只会暂停，不会自动扣费。"),
        new("deepl", "DeepL API", "Free 版每月 50 万字符免费",
            "https://www.deepl.com/pro-api", "打开 DeepL API 页面",
            [
                "在 DeepL API 页面选择「DeepL API Free」并注册（需要验证银行卡，不扣费）。",
                "登录后打开「账户 → API 密钥」，复制密钥（Free 版以 :fx 结尾）。"
            ],
            [new("key", "API 密钥", "以 :fx 结尾的是免费版", true)]),
        new("baidu", "百度翻译开放平台", "标准版每月 5 万字符，个人认证后高级版每月 100 万字符",
            "https://fanyi-api.baidu.com/", "打开百度翻译开放平台",
            [
                "登录百度账号，进入「管理控制台」开通「通用文本翻译」。",
                "完成个人认证后可升级高级版，免费额度更多、速度更快。",
                "在「开发者信息」中复制 APP ID 和密钥。"
            ],
            [
                new("key", "APP ID", "一串数字", false),
                new("secret", "密钥", "开发者信息中的密钥", true)
            ]),
        new("openai", "大模型（OpenAI 兼容）", "智谱 GLM-4-Flash 免费，也可填 DeepSeek、硅基流动等",
            "https://open.bigmodel.cn/", "打开智谱开放平台",
            [
                "注册智谱开放平台，在「API Keys」页面新建并复制密钥。",
                "接口地址和模型保持默认即可使用免费的 GLM-4-Flash。",
                "也可以改成其他 OpenAI 兼容接口，例如 DeepSeek（https://api.deepseek.com，模型 deepseek-chat）。"
            ],
            [
                new("key", "API Key", "平台生成的密钥", true),
                new("endpoint", "接口地址", "https://open.bigmodel.cn/api/paas/v4", false, true, "https://open.bigmodel.cn/api/paas/v4"),
                new("model", "模型", "glm-4-flash", false, true, "glm-4-flash")
            ],
            "大模型译文更自然，但速度较慢，偶尔会多输出说明文字。")
    ];

    public static TranslationProviderInfo? Find(string? id) => All.FirstOrDefault(item => item.Id == id);
    public static string DisplayName(string? id) => Find(id)?.Name ?? "";
}

/// <summary>An online provider failed; the client falls back to the offline engine.</summary>
public sealed class OnlineTranslationUnavailable(string message, TimeSpan? retryAfter = null) : Exception(message)
{
    public TimeSpan? RetryAfter { get; } = retryAfter;
}

internal static class OnlineTranslators
{
    private const int ResponseLimit = 2 * 1024 * 1024;
    private static readonly TimeSpan BadCredentials = TimeSpan.FromMinutes(5);

    internal static Task<string[]> TranslateAsync(HttpClient http, TranslationApiConfig config, IReadOnlyList<string> texts,
        string pair, CancellationToken token) => config.Provider switch
    {
        "deepl" => DeepLAsync(http, config, texts, pair, token),
        "azure" => AzureAsync(http, config, texts, pair, token),
        "tencent" => TencentAsync(http, config, texts, pair, token),
        "baidu" => BaiduAsync(http, config, texts, pair, token),
        "openai" => OpenAiAsync(http, config, texts, pair, token),
        _ => throw new OnlineTranslationUnavailable("尚未配置在线翻译。")
    };

    private static bool EnglishToChinese(string pair) => pair == "en|zh-CN";

    private static async Task<JsonDocument> SendAsync(HttpClient http, HttpRequestMessage request, string name, CancellationToken token)
    {
        HttpResponseMessage response;
        try { response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false); }
        catch (Exception error) when (error is HttpRequestException or IOException)
        { throw new OnlineTranslationUnavailable(name + "暂时连不上，请检查网络。"); }
        using (response)
        {
            var status = (int)response.StatusCode;
            if (status is 401 or 403 or 456)
                throw new OnlineTranslationUnavailable(status == 456 ? name + "本月免费额度已用完。" : name + "密钥无效或没有权限，请在设置中检查。", BadCredentials);
            if (status == 429)
            {
                var delay = response.Headers.RetryAfter?.Delta;
                throw new OnlineTranslationUnavailable(name + "请求过于频繁，请稍后重试。",
                    TimeSpan.FromSeconds(Math.Clamp(delay?.TotalSeconds ?? 20, 10, 120)));
            }
            try
            {
                await response.Content.LoadIntoBufferAsync(ResponseLimit).WaitAsync(token).ConfigureAwait(false);
                await using var stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
                var document = await JsonDocument.ParseAsync(stream, cancellationToken: token).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode && status >= 500)
                { document.Dispose(); throw new OnlineTranslationUnavailable(name + "暂时不可用，请稍后重试。"); }
                return document;
            }
            catch (Exception error) when (error is HttpRequestException or IOException or JsonException)
            { throw new OnlineTranslationUnavailable(name + "返回的内容无法识别。"); }
        }
    }

    private static string[] Strings(JsonElement array, int expected, string name, Func<JsonElement, JsonElement?> pick)
    {
        if (array.ValueKind != JsonValueKind.Array || array.GetArrayLength() != expected)
            throw new OnlineTranslationUnavailable(name + "返回的译文条数不对。");
        var result = new string[expected];
        var index = 0;
        foreach (var item in array.EnumerateArray())
        {
            var value = pick(item);
            if (value is not { ValueKind: JsonValueKind.String } text || string.IsNullOrWhiteSpace(text.GetString()))
                throw new OnlineTranslationUnavailable(name + "没有返回有效译文。");
            result[index++] = text.GetString()!;
        }
        return result;
    }

    private static JsonElement? Property(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) ? value : null;

    private static async Task<string[]> DeepLAsync(HttpClient http, TranslationApiConfig config, IReadOnlyList<string> texts,
        string pair, CancellationToken token)
    {
        const string name = "DeepL ";
        var endpoint = config.Key.EndsWith(":fx", StringComparison.Ordinal)
            ? "https://api-free.deepl.com/v2/translate" : "https://api.deepl.com/v2/translate";
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("DeepL-Auth-Key", config.Key);
        request.Content = new StringContent(JsonSerializer.Serialize(new
        {
            text = texts,
            source_lang = EnglishToChinese(pair) ? "EN" : "ZH",
            target_lang = EnglishToChinese(pair) ? "ZH-HANS" : "EN-US",
            preserve_formatting = true
        }), Encoding.UTF8, "application/json");
        using var json = await SendAsync(http, request, name, token).ConfigureAwait(false);
        if (Property(json.RootElement, "translations") is not { } list)
            throw new OnlineTranslationUnavailable(name + "没有返回有效译文。");
        return Strings(list, texts.Count, name, item => Property(item, "text"));
    }

    private static async Task<string[]> AzureAsync(HttpClient http, TranslationApiConfig config, IReadOnlyList<string> texts,
        string pair, CancellationToken token)
    {
        const string name = "微软翻译";
        var target = EnglishToChinese(pair) ? "from=en&to=zh-Hans" : "from=zh-Hans&to=en";
        using var request = new HttpRequestMessage(HttpMethod.Post,
            "https://api.cognitive.microsofttranslator.com/translate?api-version=3.0&" + target);
        request.Headers.Add("Ocp-Apim-Subscription-Key", config.Key);
        if (config.Region.Length > 0 && !config.Region.Equals("global", StringComparison.OrdinalIgnoreCase))
            request.Headers.Add("Ocp-Apim-Subscription-Region", config.Region);
        request.Content = new StringContent(JsonSerializer.Serialize(texts.Select(text => new { Text = text })),
            Encoding.UTF8, "application/json");
        using var json = await SendAsync(http, request, name, token).ConfigureAwait(false);
        if (Property(json.RootElement, "error") is { } error)
            throw new OnlineTranslationUnavailable(name + "：" + (Property(error, "message")?.GetString() ?? "请求失败"), BadCredentials);
        return Strings(json.RootElement, texts.Count, name, item =>
            Property(item, "translations") is { ValueKind: JsonValueKind.Array } list && list.GetArrayLength() > 0
                ? Property(list[0], "text") : null);
    }

    internal static string TencentAuthorization(string secretId, string secretKey, string payload, long timestamp,
        string host = "tmt.tencentcloudapi.com", string service = "tmt")
    {
        static string Hex(byte[] bytes) => Convert.ToHexString(bytes).ToLowerInvariant();
        static byte[] Hmac(byte[] key, string text) => HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(text));
        var date = DateTimeOffset.FromUnixTimeSeconds(timestamp).UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var canonical = "POST\n/\n\ncontent-type:application/json; charset=utf-8\nhost:" + host + "\n\ncontent-type;host\n"
            + Hex(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
        var scope = date + "/" + service + "/tc3_request";
        var toSign = "TC3-HMAC-SHA256\n" + timestamp.ToString(CultureInfo.InvariantCulture) + "\n" + scope + "\n"
            + Hex(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
        var signing = Hmac(Hmac(Hmac(Encoding.UTF8.GetBytes("TC3" + secretKey), date), service), "tc3_request");
        return "TC3-HMAC-SHA256 Credential=" + secretId + "/" + scope + ", SignedHeaders=content-type;host, Signature="
            + Hex(Hmac(signing, toSign));
    }

    private static async Task<string[]> TencentAsync(HttpClient http, TranslationApiConfig config, IReadOnlyList<string> texts,
        string pair, CancellationToken token)
    {
        const string name = "腾讯云翻译";
        const string host = "tmt.tencentcloudapi.com";
        var payload = JsonSerializer.Serialize(new
        {
            SourceTextList = texts,
            Source = EnglishToChinese(pair) ? "en" : "zh",
            Target = EnglishToChinese(pair) ? "zh" : "en",
            ProjectId = 0
        });
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://" + host + "/");
        request.Headers.TryAddWithoutValidation("Authorization", TencentAuthorization(config.Key, config.Secret, payload, timestamp, host));
        request.Headers.Add("X-TC-Action", "TextTranslateBatch");
        request.Headers.Add("X-TC-Version", "2018-03-21");
        request.Headers.Add("X-TC-Timestamp", timestamp.ToString(CultureInfo.InvariantCulture));
        request.Headers.Add("X-TC-Region", config.Region.Length > 0 ? config.Region : "ap-guangzhou");
        request.Content = new StringContent(payload, Encoding.UTF8);
        request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse("application/json; charset=utf-8");
        using var json = await SendAsync(http, request, name, token).ConfigureAwait(false);
        var response = Property(json.RootElement, "Response");
        if (response is { } body && Property(body, "Error") is { } error)
        {
            var code = Property(error, "Code")?.GetString() ?? "";
            var message = Property(error, "Message")?.GetString() ?? "请求失败";
            var credentials = code.StartsWith("AuthFailure", StringComparison.Ordinal) || code.Contains("Unauthorized", StringComparison.Ordinal);
            if (code.Contains("LimitExceeded", StringComparison.Ordinal) && !code.Contains("Quota", StringComparison.Ordinal))
                throw new OnlineTranslationUnavailable(name + "请求过于频繁，请稍后重试。", TimeSpan.FromSeconds(10));
            throw new OnlineTranslationUnavailable(credentials ? name + "密钥无效或没有权限，请在设置中检查。"
                : code.Contains("Quota", StringComparison.Ordinal) || code.Contains("Arrears", StringComparison.Ordinal) || code.Contains("Unpaid", StringComparison.Ordinal)
                    ? name + "免费额度已用完或服务未开通。" : name + "：" + message, BadCredentials);
        }
        if (response is not { } result || Property(result, "TargetTextList") is not { } list)
            throw new OnlineTranslationUnavailable(name + "没有返回有效译文。");
        return Strings(list, texts.Count, name, item => item);
    }

    private static async Task<string[]> BaiduAsync(HttpClient http, TranslationApiConfig config, IReadOnlyList<string> texts,
        string pair, CancellationToken token)
    {
        const string name = "百度翻译";
        // Baidu answers line by line, so every request line must map back to exactly one input line.
        var lines = texts.SelectMany((text, index) => text.Split('\n').Select(line => (Index: index, Line: line.TrimEnd('\r')))).ToList();
        var translated = new string[lines.Count];
        var position = 0;
        while (position < lines.Count)
        {
            var batch = new List<int>();
            var bytes = 0;
            while (position < lines.Count && (batch.Count == 0 || bytes + Encoding.UTF8.GetByteCount(lines[position].Line) < 5000))
            {
                bytes += Encoding.UTF8.GetByteCount(lines[position].Line) + 1;
                batch.Add(position++);
            }
            var wanted = batch.Where(line => lines[line].Line.Trim().Length > 0).ToList();
            foreach (var line in batch.Except(wanted)) translated[line] = lines[line].Line;
            if (wanted.Count == 0) continue;
            var query = string.Join('\n', wanted.Select(line => lines[line].Line.Trim()));
            var salt = RandomNumberGenerator.GetInt32(10000, 99999999).ToString(CultureInfo.InvariantCulture);
            var sign = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(config.Key + query + salt + config.Secret))).ToLowerInvariant();
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://fanyi-api.baidu.com/api/trans/vip/translate")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["q"] = query, ["from"] = EnglishToChinese(pair) ? "en" : "zh", ["to"] = EnglishToChinese(pair) ? "zh" : "en",
                    ["appid"] = config.Key, ["salt"] = salt, ["sign"] = sign
                })
            };
            using var json = await SendAsync(http, request, name, token).ConfigureAwait(false);
            if (Property(json.RootElement, "error_code") is { } code)
            {
                var value = code.ToString();
                throw value switch
                {
                    "52001" or "52002" => new OnlineTranslationUnavailable(name + "暂时不可用，请稍后重试。"),
                    "54003" => new OnlineTranslationUnavailable(name + "请求过于频繁，请稍后重试。", TimeSpan.FromSeconds(10)),
                    "54004" => new OnlineTranslationUnavailable(name + "账户余额不足或免费额度已用完。", BadCredentials),
                    "52003" or "54001" => new OnlineTranslationUnavailable(name + "APP ID 或密钥不正确，请在设置中检查。", BadCredentials),
                    _ => new OnlineTranslationUnavailable(name + "请求失败（错误码 " + value + "）。", BadCredentials)
                };
            }
            if (Property(json.RootElement, "trans_result") is not { } list)
                throw new OnlineTranslationUnavailable(name + "没有返回有效译文。");
            var results = Strings(list, wanted.Count, name, item => Property(item, "dst"));
            for (var index = 0; index < wanted.Count; index++) translated[wanted[index]] = results[index];
        }
        return texts.Select((_, index) => string.Join('\n', lines.Select((line, at) => (line, at))
            .Where(item => item.line.Index == index).Select(item => translated[item.at]))).ToArray();
    }

    private static async Task<string[]> OpenAiAsync(HttpClient http, TranslationApiConfig config, IReadOnlyList<string> texts,
        string pair, CancellationToken token)
    {
        const string name = "大模型翻译";
        var endpoint = (config.Endpoint.Length > 0 ? config.Endpoint : "https://open.bigmodel.cn/api/paas/v4").TrimEnd('/');
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var address) || address.Scheme != Uri.UriSchemeHttps)
            throw new OnlineTranslationUnavailable(name + "的接口地址需要以 https:// 开头。", BadCredentials);
        if (!endpoint.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase)) endpoint += "/chat/completions";
        var model = config.Model.Length > 0 ? config.Model : "glm-4-flash";
        var instruction = EnglishToChinese(pair)
            ? "你是专业的英译中翻译。把用户发来的英文翻译成自然、准确的简体中文。只输出译文，不要解释，不要加引号，保留原有的换行。"
            : "You are a professional Chinese-to-English translator. Translate the user's Chinese text into natural, accurate English. Output only the translation, with no explanations or quotes, and keep the original line breaks.";
        using var slots = new SemaphoreSlim(3);
        var tasks = texts.Select(async text =>
        {
            await slots.WaitAsync(token).ConfigureAwait(false);
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config.Key);
                request.Content = new StringContent(JsonSerializer.Serialize(new
                {
                    model,
                    temperature = 0.2,
                    stream = false,
                    messages = new object[] { new { role = "system", content = instruction }, new { role = "user", content = text } }
                }), Encoding.UTF8, "application/json");
                using var json = await SendAsync(http, request, name, token).ConfigureAwait(false);
                if (Property(json.RootElement, "error") is { } error)
                    throw new OnlineTranslationUnavailable(name + "：" + (Property(error, "message")?.GetString() ?? "请求失败"), BadCredentials);
                var content = Property(json.RootElement, "choices") is { ValueKind: JsonValueKind.Array } choices && choices.GetArrayLength() > 0
                    && Property(choices[0], "message") is { } message ? Property(message, "content")?.GetString() : null;
                if (string.IsNullOrWhiteSpace(content)) throw new OnlineTranslationUnavailable(name + "没有返回有效译文。");
                return content.Trim();
            }
            finally { slots.Release(); }
        }).ToList();
        return await Task.WhenAll(tasks).ConfigureAwait(false);
    }
}
