using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using MemoLex.Services;

namespace MemoLex.Desktop;

internal sealed class OfficialLoginWindow
{
    private readonly Window _window;
    private readonly WebView2 _browser=new();
    private readonly TextBlock _status=InputDialog.Text("正在打开墨墨官方登录页…", status: true);
    private readonly TextBlock _address=InputDialog.Text("https://accounts.maimemo.com");
    private readonly Button _installBrowser=new(){Content="安装网页组件",Visibility=Visibility.Collapsed,Margin=new Thickness(10,0,0,0)};
    private readonly TokenStore _store;
    private readonly SavedAccount? _target;
    private readonly CancellationTokenSource _cancel=new();
    private readonly string _profileDirectory;
    private readonly Func<OfficialAuthorization,CancellationToken,Task>? _validate;
    private readonly Func<BrowserRuntimeChoice?> _resolveRuntime;
    private readonly Guid? _automaticPasswordId;
    private bool _passwordSubmitted;
    private bool _consentSubmitted;
    private bool _manualRequested;
    private int _backgroundRetries;
    private readonly Grid _grid = new();
    private HwndSource? _backgroundHost;
    private TaskCompletionSource<bool>? _automaticCompletion;
    private DispatcherTimer? _watchdog;
    private bool _revealed;
    private bool Background => _automaticCompletion != null && !_revealed && !_closed;
    private string? _submittedPassword;
    private string _submittedIdentity="";
    private static readonly Lazy<string> PasswordForm=new(()=>
    {
        using var stream=typeof(OfficialLoginWindow).Assembly.GetManifestResourceStream("MemoLex.official-password-form.js")!;
        using var reader=new StreamReader(stream);
        return reader.ReadToEnd();
    });
    private bool _completing,_closed;
    private OfficialAuthorization? _pendingAuthorization;
    private readonly Button _retry=new(){Content="重新打开",Margin=new Thickness(10,0,0,0)};
    private string _identity="";
    internal SavedAccount? Result {get;private set;}
    internal Window Window=>_window;
    internal OfficialLoginWindow(Window owner,TokenStore store,SavedAccount? target=null,string? profileDirectory=null,Func<OfficialAuthorization,CancellationToken,Task>? validate=null,Func<BrowserRuntimeChoice?>? runtimeResolver=null,bool automatic=false)
    {
        _store=store;_target=target;_validate=validate;_identity=target?.Identity??"";_resolveRuntime=runtimeResolver??BrowserRuntime.Resolve;
        _automaticPasswordId=automatic?target?.PasswordId:null;
        _profileDirectory=profileDirectory??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MemoLex","official-login");
        _window=InputDialog.Shell(owner,"登录墨墨官方账号",out _);
        _window.Width=Math.Min(760,SystemParameters.WorkArea.Width-50);_window.Height=Math.Min(840,SystemParameters.WorkArea.Height-45);
        _window.MinWidth=500;_window.MinHeight=550;_window.SizeToContent=SizeToContent.Manual;_window.ResizeMode=ResizeMode.CanResize;
        var grid=_grid;grid.RowDefinitions.Add(new(){Height=GridLength.Auto});grid.RowDefinitions.Add(new());grid.RowDefinitions.Add(new(){Height=GridLength.Auto});
        _address.Margin=new Thickness(18,10,18,10);grid.Children.Add(_address);Grid.SetRow(_browser,1);grid.Children.Add(_browser);
        var footer=new DockPanel {Margin=new Thickness(18,10,18,14)};
        var cancel=new Button {Content="取消",IsCancel=true,Margin=new Thickness(10,0,0,0),Height=36,VerticalAlignment=VerticalAlignment.Center};DockPanel.SetDock(cancel,Dock.Right);footer.Children.Add(cancel);
        foreach(var button in new[]{_retry,_installBrowser}){button.Height=36;button.VerticalAlignment=VerticalAlignment.Center;}
        _retry.Click+=async(_,_)=>{if(_pendingAuthorization is {} auth&&auth.ExpiresAt>DateTimeOffset.UtcNow)await CompleteAsync(auth);else Navigate();};DockPanel.SetDock(_retry,Dock.Right);footer.Children.Add(_retry);
        _installBrowser.Click+=async(_,_)=>await InstallBrowserAsync();DockPanel.SetDock(_installBrowser,Dock.Right);footer.Children.Add(_installBrowser);
        _status.TextWrapping=TextWrapping.Wrap;_status.VerticalAlignment=VerticalAlignment.Center;footer.Children.Add(_status);Grid.SetRow(footer,2);grid.Children.Add(footer);
        InputDialog.SetBody(_window,grid);
        _window.RegisterName("OfficialLoginBrowser",_browser);_window.RegisterName("LoginInstallBrowser",_installBrowser);_window.RegisterName("OfficialLoginStatus",_status);
        _window.Loaded+=async(_,_)=>{if(_automaticCompletion==null)await InitializeAsync();};
        _window.Closed+=(_,_)=>{_closed=true;_cancel.Cancel();_watchdog?.Stop();_submittedPassword=null;
            if(_backgroundHost!=null)_backgroundHost.RootVisual=null;_browser.Dispose();
            _backgroundHost?.Dispose();_backgroundHost=null;_automaticCompletion?.TrySetResult(Result!=null);};
    }
    internal void Cancel() { if(!_closed)_window.Close(); }
    internal bool? ShowDialog()=>_window.ShowDialog();
    internal Task<bool> RunAutomaticAsync()
    {
        if(_automaticPasswordId==null)throw new InvalidOperationException("自动登录需要已记住的账号。");
        _automaticCompletion=new(TaskCreationOptions.RunContinuationsAsynchronously);
        var deadline=DateTime.UtcNow.AddSeconds(60);
        _watchdog=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
        _watchdog.Tick+=(_,_)=>{
            if(_store.ExpiredAccount?.PasswordId!=_automaticPasswordId)_window.Close();
            else if(Background && DateTime.UtcNow>=deadline)RequestInteraction("自动登录等待超时，请检查官方页面。");
        };
        _watchdog.Start();
        try
        {
            // WebView2 needs a native parent. Keep this off-screen, non-activating, and without WS_VISIBLE.
            _grid.Children.Remove(_browser);
            _backgroundHost=new HwndSource(new HwndSourceParameters("MemoLex login"){
                WindowStyle=unchecked((int)0x80000000),
                ExtendedWindowStyle=0x00000080 | 0x08000000,
                PositionX=-32000,PositionY=-32000,
                Width=720,Height=720
            });
            _backgroundHost.RootVisual=_browser;
            _=InitializeAsync();
        }
        catch{RequestInteraction("后台登录组件未能启动，请重新打开。");}
        return _automaticCompletion.Task;
    }

    private static bool IsTransientNetworkError(CoreWebView2WebErrorStatus status) => status is
        CoreWebView2WebErrorStatus.CannotConnect or
        CoreWebView2WebErrorStatus.ConnectionAborted or
        CoreWebView2WebErrorStatus.ConnectionReset or
        CoreWebView2WebErrorStatus.Disconnected or
        CoreWebView2WebErrorStatus.HostNameNotResolved or
        CoreWebView2WebErrorStatus.ServerUnreachable or
        CoreWebView2WebErrorStatus.Timeout;

    private async Task RetryInBackgroundAsync(int attempt)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(2 * attempt), _cancel.Token);
            if (_closed || !Background || _completing) return;
            Navigate(resetRetries: false);
        }
        catch (OperationCanceledException) { }
    }

    private void RequestInteraction(string reason)
    {
        if(!Background)return;
        if(_store.ExpiredAccount?.PasswordId!=_automaticPasswordId){_window.Close();return;}
        _revealed=true;
        _status.Text=reason;
        _window.Dispatcher.InvokeAsync(()=>{
            if(_closed)return;
            if(_store.ExpiredAccount?.PasswordId!=_automaticPasswordId){_window.Close();return;}
            if(_backgroundHost!=null)_backgroundHost.RootVisual=null;
            if(!_grid.Children.Contains(_browser))_grid.Children.Add(_browser);
            _backgroundHost?.Dispose();_backgroundHost=null;
            _window.ShowDialog();
        });
    }
    private void Navigate(bool resetRetries = true)
    {
        _pendingAuthorization=null;_retry.Content="重新打开";
        _submittedPassword=null;_submittedIdentity="";_passwordSubmitted=false;_consentSubmitted=false;_manualRequested=false;
        if (resetRetries) _backgroundRetries = 0;
        if(_browser.CoreWebView2==null){_=InitializeAsync();return;}
        _status.Text=Background?"正在后台自动登录墨墨账号…":"请在墨墨官方页面使用密码或验证码登录，完成后会自动返回软件。";
        _browser.CoreWebView2.Navigate(OfficialLoginProtocol.StartUrl);
    }
    private async Task InitializeAsync()
    {
        try
        {
            if(_browser.CoreWebView2!=null){Navigate();return;}
            if(_resolveRuntime()==null)
            {
                _installBrowser.Visibility=Visibility.Visible;
                _status.Text="首次登录需要安装网页组件。请联网安装，完成后会自动继续。";
                RequestInteraction(_status.Text);
                return;
            }
            _installBrowser.Visibility=Visibility.Collapsed;
            var environment=await BrowserRuntime.CreateEnvironmentAsync(_profileDirectory);
            if(_closed)return;
            var options=environment.CreateCoreWebView2ControllerOptions();
            options.ProfileName="MemoLex-"+Guid.NewGuid().ToString("N");options.IsInPrivateModeEnabled=true;
            await _browser.EnsureCoreWebView2Async(environment,options);
            if(_closed)return;
            var core=_browser.CoreWebView2??throw new InvalidOperationException("登录组件未就绪。");
            core.Settings.AreDevToolsEnabled=false;core.Settings.AreDefaultContextMenusEnabled=false;core.Settings.IsStatusBarEnabled=false;
            core.Settings.IsPasswordAutosaveEnabled=false;core.Settings.IsGeneralAutofillEnabled=false;
            core.PermissionRequested+=(_,e)=>{e.State=CoreWebView2PermissionState.Deny;e.Handled=true;};
            core.DownloadStarting+=(_,e)=>e.Cancel=true;
            core.NewWindowRequested+=(_,e)=>{e.Handled=true;if(OfficialLoginProtocol.AllowedNavigation(e.Uri))core.Navigate(e.Uri);};
            core.NavigationStarting+=(_,e)=>
            {
                if(e.Uri=="about:blank")return;
                if(!OfficialLoginProtocol.AllowedNavigation(e.Uri)){e.Cancel=true;_status.Text="此链接不属于墨墨官方登录页面。";return;}
                if(Uri.TryCreate(e.Uri,UriKind.Absolute,out var uri))_address.Text="墨墨官方登录 · https://"+uri.Host;
            };
            core.WebMessageReceived+=async(_,e)=>
            {
                if(!OfficialLoginProtocol.IsIdentitySource(e.Source))return;
                try
                {
                    using var json=JsonDocument.Parse(e.WebMessageAsJson);var value=json.RootElement;
                    if(_closed)return;
                    if(_automaticPasswordId!=null&&_store.ExpiredAccount?.PasswordId!=_automaticPasswordId){_window.Close();return;}
                    var messageKind=value.TryGetProperty("kind",out var kindProp)?kindProp.GetString():null;
                    if(messageKind=="memolex-manual"){_manualRequested=true;RequestInteraction("请在官方页面完成验证或重新登录。");return;}
                    if(messageKind=="memolex-ready" && Guid.TryParse(value.GetProperty("page").GetString(),out var page))
                    {
                        string? saved=null;
                        if(_target?.PasswordId!=null)
                        {
                            try{saved=_store.ReadPassword(_target);}
                            catch(Exception error)when(error is System.Security.Cryptography.CryptographicException or IOException or UnauthorizedAccessException){}
                        }
                        var account=saved==null?"null":JsonSerializer.Serialize(new {identity=_target!.Identity,password=saved});
                        var auto=saved!=null&&Background&&!_passwordSubmitted&&!_manualRequested;
                        await core.ExecuteScriptAsync($"if(location.href==={JsonSerializer.Serialize(e.Source)})window.memoLexConfigureLogin?.('{page:D}',{account},{(auto?"true":"false")},{JsonSerializer.Serialize(_identity)})");
                        if(!auto)RequestInteraction("请在官方页面确认账号密码或完成验证。");
                        return;
                    }
                    if(messageKind=="memolex-consent-ready" && Guid.TryParse(value.GetProperty("page").GetString(),out var consentPage))
                    {
                        var autoConsent=_automaticPasswordId!=null&&Background&&!_consentSubmitted&&!_manualRequested;
                        if(autoConsent)_consentSubmitted=true;
                        await core.ExecuteScriptAsync($"if(location.href==={JsonSerializer.Serialize(e.Source)})window.memoLexConfirmConsent?.('{consentPage:D}',{(autoConsent?"true":"false")})");
                        if(!autoConsent)RequestInteraction("请在官方页面确认授权。");
                        return;
                    }
                    if(messageKind=="memolex-password")
                    {
                        var submitted=value.GetProperty("identity").GetString()?.Trim()??"";
                        var password=value.GetProperty("password").GetString()??"";
                        _submittedPassword=Background?null:submitted.Length is >0 and <=200&&password.Length<=1024?password:"";
                        _submittedIdentity=submitted;
                        if(submitted.Length is >0 and <=200)_identity=submitted;
                        if(value.TryGetProperty("page",out var pageValue)&&Guid.TryParse(pageValue.GetString(),out var submittedPage)
                            &&Guid.TryParse(value.GetProperty("request").GetString(),out var request))
                        {
                            _passwordSubmitted=true;
                            await core.ExecuteScriptAsync($"window.memoLexContinueLogin?.('{submittedPage:D}','{request:D}')");
                        }
                        return;
                    }
                    if(messageKind=="memolex-identity"&&value.TryGetProperty("identity",out var id)&&id.ValueKind==JsonValueKind.String)
                    {var identity=id.GetString()!.Trim();if(identity.Length is >0 and <=200)_identity=identity;}
                }
                catch(Exception error)when(error is JsonException or InvalidOperationException or KeyNotFoundException or System.Runtime.InteropServices.COMException){}
            };
            await core.AddScriptToExecuteOnDocumentCreatedAsync(PasswordForm.Value);
            await core.AddScriptToExecuteOnDocumentCreatedAsync("""
                (()=>{
                  if(location.origin!=='https://accounts.maimemo.com')return;
                  document.addEventListener('submit',e=>{
                    const input=e.target.querySelector('input[name="identity"]');
                    if(input)window.chrome.webview.postMessage({kind:'memolex-identity',identity:input.value});
                  },true);
                })();
                """);
            core.NavigationCompleted+=async(_,e)=>
            {
                if(_closed)return;
                if(!e.IsSuccess)
                {
                    if(e.WebErrorStatus==CoreWebView2WebErrorStatus.OperationCanceled)return;
                    if(Background&&IsTransientNetworkError(e.WebErrorStatus)&&_backgroundRetries<2)
                    {
                        _backgroundRetries++;
                        _=RetryInBackgroundAsync(_backgroundRetries);
                        return;
                    }
                    _status.Text="暂时无法打开墨墨登录页，请检查网络或点击「重新打开」。";
                    RequestInteraction(_status.Text);
                    return;
                }
                try
                {
                    if(OfficialLoginProtocol.IsIdentitySource(core.Source))
                    {
                        _status.Text=Background?"正在恢复登录，如页面要求验证请按提示完成。":"请在官方页面登录，可在密码登录时勾选记住账密。";
                    }
                    if(OfficialLoginProtocol.IsTokenDocument(core.Source))
                    {
                        _status.Text="正在完成登录，请稍候…";
                        var body=await core.ExecuteScriptAsync("document.documentElement.outerHTML");
                        var text=JsonSerializer.Deserialize<string>(body)??"";
                        if(OfficialLoginProtocol.Parse(core.Source,text,DateTimeOffset.UtcNow) is {} auth)await CompleteAsync(auth);
                        else if(!_completing){_status.Text="暂时无法完成登录，请点击「重新打开」后重试。";RequestInteraction(_status.Text);}
                    }
                }
                catch(Exception){if(!_closed)_status.Text="暂时无法完成登录，请点击「重新打开」后重试。";}
            };
            core.WebResourceResponseReceived+=async(_,e)=>
            {
                if(_closed||!OfficialLoginProtocol.IsTokenDocument(e.Request.Uri)||e.Response.StatusCode!=200)return;
                try
                {
                    var type=e.Response.Headers.Contains("Content-Type")?e.Response.Headers.GetHeader("Content-Type"):"";
                    if(!type.Contains("json",StringComparison.OrdinalIgnoreCase)&&!type.Contains("text/plain",StringComparison.OrdinalIgnoreCase)&&!type.Contains("text/html",StringComparison.OrdinalIgnoreCase))return;
                    using var content=await e.Response.GetContentAsync();
                    if(content==null)return;
                    using var memory=new MemoryStream();var buffer=new byte[4096];
                    while(true){var count=await content.ReadAsync(buffer,_cancel.Token);if(count==0)break;if(memory.Length+count>65536)return;memory.Write(buffer,0,count);}
                    if(OfficialLoginProtocol.Parse(e.Request.Uri,Encoding.UTF8.GetString(memory.ToArray()),DateTimeOffset.UtcNow) is {} auth)await CompleteAsync(auth);
                }
                catch(Exception){if(!_closed)_status.Text="未能获取登录信息，请点击「重新打开」后重试。";}
            };
            Navigate();
        }
        catch(Exception){if(!_closed){_status.Text="登录页面未能启动，请点击「重新打开」后重试。";RequestInteraction(_status.Text);}}
    }
    private async Task InstallBrowserAsync()
    {
        _installBrowser.IsEnabled=false;_status.Text="正在安装网页组件，请稍候；完成后会自动继续登录。";
        try{await BrowserRuntime.InstallAsync(_cancel.Token);if(!_closed)await InitializeAsync();}
        catch(OperationCanceledException){}
        catch(Exception error){if(!_closed)_status.Text=error is InvalidOperationException or IOException?error.Message:"网页组件安装未完成，请检查网络后重试。";}
        finally{if(!_closed)_installBrowser.IsEnabled=true;}
    }
    private async Task CompleteAsync(OfficialAuthorization authorization)
    {
        if(_closed||_completing)return;_completing=true;_pendingAuthorization=authorization;_retry.IsEnabled=false;_status.Text="正在确认登录状态…";
        try
        {
            if(_validate!=null)await _validate(authorization,_cancel.Token);
            else
            {
                using var api=new MaiMemoClient(TokenStore.InMemory(authorization.Token));
                if(await api.ResolveWordAsync("hello",_cancel.Token)==null)throw new MaiMemoException("暂未能确认官方授权。");
            }
            _cancel.Token.ThrowIfCancellationRequested();
            var password=string.Equals(_submittedIdentity,_identity,StringComparison.OrdinalIgnoreCase)?_submittedPassword:null;
            Result=_store.SaveAccountToken(authorization.Token,_identity,null,authorization.ExpiresAt,_target?.Id,password,_automaticPasswordId);
            if(_automaticCompletion!=null)_window.Close();else _window.DialogResult=true;
        }
        catch(OperationCanceledException){if(!_closed)_window.Close();}
        catch(Exception error)
        {
            if(!_closed)
            {
                _completing=false;
                if(error is MaiMemoException {StatusCode:System.Net.HttpStatusCode.Unauthorized})_pendingAuthorization=null;
                _retry.Content=_pendingAuthorization!=null?"重试登录":"重新打开";
                _status.Text=error is ArgumentException or InvalidOperationException or MaiMemoException?error.Message:"暂时无法验证登录，请检查网络后重试，无需重复输入账号密码。";
                RequestInteraction(_status.Text);
            }
        }
        finally{if(!_closed)_retry.IsEnabled=true;}
    }
}
