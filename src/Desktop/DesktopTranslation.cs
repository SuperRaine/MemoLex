using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MemoLex.Core;
using MemoLex.Services;

namespace MemoLex.Desktop;

/// <summary>Where the offline engine and its models live on Windows.</summary>
internal static class DesktopTranslation
{
    internal static string TranslationDirectory => Path.Combine(ApplicationPaths.RuntimeDirectory, "data", "translation");
    internal static string EngineDirectory => Path.Combine(TranslationDirectory, "engine");
    internal static string BundledModelDirectory => Path.Combine(TranslationDirectory, "models");
    internal static string DownloadedModelDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MemoLex", "translation-models");
    internal static string EngineProfileDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MemoLex", "OfflineEngine");

    internal static bool EngineFilesPresent => new[] { "host.html", "host.js", "translator-worker.js",
        "bergamot-translator-worker.js", "bergamot-translator-worker.wasm" }.All(name => File.Exists(Path.Combine(EngineDirectory, name)));

    internal static OfflineModelStore CreateModelStore(Func<string>? preferredSource = null) =>
        new(BundledModelDirectory, DownloadedModelDirectory, preferredSource);
}

/// <summary>The user's own translation API, encrypted with DPAPI for the current Windows user.</summary>
internal sealed class TranslationApiStore
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("MemoLex.TranslationApi.v1");
    private readonly string _path;
    private readonly object _gate = new();
    private TranslationApiConfig? _current;
    private bool _loaded;

    internal TranslationApiStore() : this(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MemoLex", "translation-api.dpapi")) { }
    internal TranslationApiStore(string path) => _path = path;

    internal event Action? Changed;

    internal TranslationApiConfig? Current
    {
        get
        {
            lock (_gate)
            {
                if (!_loaded) { _current = Read(); _loaded = true; }
                return _current?.Clone();
            }
        }
    }

    private TranslationApiConfig? Read()
    {
        try
        {
            if (!File.Exists(_path)) return null;
            var plain = TokenStore.Transform(File.ReadAllBytes(_path), false, Entropy);
            try
            {
                using var document = JsonDocument.Parse(plain);
                return TranslationApiConfig.Parse(document.RootElement);
            }
            finally { CryptographicOperations.ZeroMemory(plain); }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or CryptographicException or JsonException) { return null; }
    }

    internal void Save(TranslationApiConfig? config)
    {
        lock (_gate)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            if (config == null || config.Provider.Length == 0)
            {
                if (File.Exists(_path)) File.Delete(_path);
                _current = null;
            }
            else
            {
                var plain = JsonSerializer.SerializeToUtf8Bytes(new
                {
                    provider = config.Provider, key = config.Key, secret = config.Secret,
                    region = config.Region, endpoint = config.Endpoint, model = config.Model
                });
                try
                {
                    var temporary = _path + ".tmp";
                    File.WriteAllBytes(temporary, TokenStore.Transform(plain, true, Entropy));
                    File.Move(temporary, _path, true);
                }
                finally { CryptographicOperations.ZeroMemory(plain); }
                _current = config.Clone();
            }
            _loaded = true;
        }
        Changed?.Invoke();
    }
}
