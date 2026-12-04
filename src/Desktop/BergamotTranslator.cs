using System.Collections.Concurrent;
using System.IO;
using System.Text.Json;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using MemoLex.Services;

namespace MemoLex.Desktop;

/// <summary>
/// The basic offline engine on Windows: Bergamot (Firefox's translator, compiled to WebAssembly)
/// running in a hidden WebView2 that can only read the local engine and model folders.
/// It starts on first use and shuts down after a few idle minutes.
/// </summary>
internal sealed class BergamotTranslator : IOfflineTranslator, IDisposable
{
    private const string EngineHost = "memolex-engine.example";
    private const string BundledHost = "memolex-models.example";
    private const string DownloadHost = "memolex-downloads.example";
    private static readonly TimeSpan IdleTimeout = TimeSpan.FromMinutes(4);

    private readonly Dispatcher _dispatcher;
    private readonly OfflineModelStore _models;
    private readonly ConcurrentDictionary<long, TaskCompletionSource<string[]>> _pending = new();
    private readonly DispatcherTimer _idle;
    private HwndSource? _window;
    private CoreWebView2Controller? _controller;
    private CoreWebView2? _web;
    private TaskCompletionSource<bool>? _ready;
    private long _serial;
    private int _busy;
    private bool _disposed;

    internal BergamotTranslator(Dispatcher dispatcher, OfflineModelStore models)
    {
        _dispatcher = dispatcher;
        _models = models;
        _idle = new DispatcherTimer(IdleTimeout, DispatcherPriority.Background, (_, _) => { if (_busy == 0) Shutdown(); }, dispatcher);
        _idle.Stop();
    }

    internal OfflineModelStore Models => _models;

    public async Task<string[]> TranslateAsync(IReadOnlyList<string> lines, string pair, bool allowDownload,
        IProgress<string>? status, CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var model = OfflineModels.For(pair);
        var folder = _models.Locate(model);
        if (folder == null)
        {
            if (!allowDownload) throw new OfflineModelMissingException(model.Title + "离线模型尚未下载。");
            folder = await _models.EnsureAsync(model, status, token).ConfigureAwait(false);
        }
        if (!DesktopTranslation.EngineFilesPresent)
            throw new OfflineModelMissingException("基础离线引擎文件不完整，请重新安装墨墨搜词，或在设置中配置在线翻译 API。");

        Interlocked.Increment(ref _busy);
        try
        {
            var starting = await _dispatcher.InvokeAsync(() =>
            {
                _idle.Stop();
                var fresh = _ready == null;
                StartIfNeeded();
                return (Task: _ready!.Task, Fresh: fresh);
            });
            if (starting.Fresh) status?.Report("正在启动基础离线引擎…");
            await starting.Task.WaitAsync(TimeSpan.FromSeconds(40), token).ConfigureAwait(false);

            var id = Interlocked.Increment(ref _serial);
            var completion = new TaskCompletionSource<string[]>(TaskCreationOptions.RunContinuationsAsynchronously);
            _pending[id] = completion;
            using var registration = token.Register(() => { if (_pending.TryRemove(id, out var item)) item.TrySetCanceled(token); });
            var message = JsonSerializer.Serialize(new
            {
                id, pair, texts = lines,
                model = new { id = model.Id, @base = ModelBase(model, folder), files = model.Files.ToDictionary(file => file.Role, file => file.FileName) }
            });
            await _dispatcher.InvokeAsync(() =>
            {
                if (_web == null) throw new OfflineModelMissingException("基础离线引擎已停止，请重试。");
                _web.PostWebMessageAsJson(message);
            });
            try
            {
                return await completion.Task.WaitAsync(TimeSpan.FromSeconds(30 + lines.Count), token).ConfigureAwait(false);
            }
            catch (TimeoutException)
            {
                _pending.TryRemove(id, out _);
                await _dispatcher.InvokeAsync(Shutdown);
                throw new TranslationException("基础离线引擎未能及时完成翻译，请重试。");
            }
        }
        catch (TimeoutException) { await _dispatcher.InvokeAsync(Shutdown); throw new TranslationException("基础离线引擎启动超时，请重试。"); }
        finally
        {
            if (Interlocked.Decrement(ref _busy) == 0)
                _ = _dispatcher.InvokeAsync(() => { if (!_disposed) { _idle.Stop(); _idle.Start(); } });
        }
    }

    private string ModelBase(OfflineModel model, string folder)
    {
        var full = Path.GetFullPath(folder);
        return full.StartsWith(Path.GetFullPath(DesktopTranslation.BundledModelDirectory), StringComparison.OrdinalIgnoreCase)
            ? $"https://{BundledHost}/{model.Id}/" : $"https://{DownloadHost}/{model.Id}/";
    }

    private void StartIfNeeded()
    {
        if (_ready != null) return;
        var ready = _ready = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _ = StartAsync(ready);
    }

    private async Task StartAsync(TaskCompletionSource<bool> ready)
    {
        try
        {
            if (BrowserRuntime.Resolve() == null)
                throw new OfflineModelMissingException("基础离线引擎需要系统网页组件（WebView2）。请在「墨墨账号」页登录一次以安装网页组件，或在设置中配置在线翻译 API。");
            Directory.CreateDirectory(DesktopTranslation.EngineProfileDirectory);
            Directory.CreateDirectory(DesktopTranslation.DownloadedModelDirectory);
            var environment = await BrowserRuntime.CreateEnvironmentAsync(DesktopTranslation.EngineProfileDirectory);
            const int popup = unchecked((int)0x80000000);
            _window = new HwndSource(new HwndSourceParameters("MemoLexOfflineEngine")
            {
                Width = 1, Height = 1, PositionX = -32000, PositionY = -32000, WindowStyle = popup,
                ExtendedWindowStyle = 0x00000080 | 0x08000000
            });
            _controller = await environment.CreateCoreWebView2ControllerAsync(_window.Handle);
            if (_ready != ready) { CloseBrowser(); return; }
            _controller.IsVisible = false;
            var web = _web = _controller.CoreWebView2;
            var settings = web.Settings;
            settings.AreDevToolsEnabled = false; settings.AreDefaultContextMenusEnabled = false;
            settings.AreDefaultScriptDialogsEnabled = false; settings.IsStatusBarEnabled = false;
            settings.AreBrowserAcceleratorKeysEnabled = false; settings.IsZoomControlEnabled = false;
            settings.IsWebMessageEnabled = true; settings.AreHostObjectsAllowed = false;
            web.SetVirtualHostNameToFolderMapping(EngineHost, DesktopTranslation.EngineDirectory, CoreWebView2HostResourceAccessKind.Allow);
            web.SetVirtualHostNameToFolderMapping(BundledHost, DesktopTranslation.BundledModelDirectory, CoreWebView2HostResourceAccessKind.Allow);
            web.SetVirtualHostNameToFolderMapping(DownloadHost, DesktopTranslation.DownloadedModelDirectory, CoreWebView2HostResourceAccessKind.Allow);
            // The engine never reaches the network: everything outside the three local folders is refused.
            web.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
            web.WebResourceRequested += (_, args) =>
            {
                if (Uri.TryCreate(args.Request.Uri, UriKind.Absolute, out var uri) && uri.Scheme == "https"
                    && uri.Host is EngineHost or BundledHost or DownloadHost) return;
                args.Response = environment.CreateWebResourceResponse(null, 403, "Forbidden", "");
            };
            web.NavigationStarting += (_, args) =>
            {
                if (!args.Uri.StartsWith($"https://{EngineHost}/", StringComparison.Ordinal)) args.Cancel = true;
            };
            web.NewWindowRequested += (_, args) => args.Handled = true;
            web.ProcessFailed += (_, _) => _dispatcher.InvokeAsync(Shutdown);
            web.WebMessageReceived += (_, args) => Receive(args.WebMessageAsJson, ready);
            web.Navigate($"https://{EngineHost}/host.html");
        }
        catch (Exception error)
        {
            ready.TrySetException(error is OfflineModelMissingException ? error
                : new OfflineModelMissingException("基础离线引擎无法启动，请重试，或在设置中配置在线翻译 API。"));
            if (_ready == ready) { _ready = null; CloseBrowser(); }
        }
    }

    private void Receive(string json, TaskCompletionSource<bool> ready)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.TryGetProperty("ready", out var flag))
            {
                if (flag.ValueKind == JsonValueKind.True) ready.TrySetResult(true);
                else
                {
                    ready.TrySetException(new OfflineModelMissingException("基础离线引擎无法在本机运行，请在设置中配置在线翻译 API。"));
                    _dispatcher.InvokeAsync(Shutdown);
                }
                return;
            }
            if (!root.TryGetProperty("id", out var idValue) || !idValue.TryGetInt64(out var id)
                || !_pending.TryRemove(id, out var completion)) return;
            if (root.TryGetProperty("texts", out var texts) && texts.ValueKind == JsonValueKind.Array)
                completion.TrySetResult(texts.EnumerateArray().Select(item => item.GetString() ?? "").ToArray());
            else
            {
                completion.TrySetException(new TranslationException("基础离线引擎翻译失败，请重试。"));
                if (root.TryGetProperty("fatal", out var fatal) && fatal.ValueKind == JsonValueKind.True) _dispatcher.InvokeAsync(Shutdown);
            }
        }
        catch (JsonException) { }
    }

    private void Shutdown()
    {
        _idle.Stop();
        _ready?.TrySetException(new OfflineModelMissingException("基础离线引擎已停止，请重试。"));
        _ready = null;
        foreach (var id in _pending.Keys.ToArray())
            if (_pending.TryRemove(id, out var item)) item.TrySetException(new TranslationException("基础离线引擎已停止，请重试。"));
        CloseBrowser();
    }

    private void CloseBrowser()
    {
        try { _controller?.Close(); } catch (Exception error) when (error is InvalidOperationException or System.Runtime.InteropServices.COMException) { }
        _controller = null; _web = null;
        _window?.Dispose(); _window = null;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_dispatcher.CheckAccess()) Shutdown();
        else _dispatcher.Invoke(Shutdown);
    }
}
