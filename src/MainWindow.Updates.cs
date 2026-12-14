using System.Windows;
using System.Windows.Threading;
using MemoLex.Desktop;
using MemoLex.Services;

namespace MemoLex;
public partial class MainWindow
{
    private bool _updateChecksStarted;
    private bool _mandatoryGateShown;
    private bool _sunsetShownOnce;
    private Window? _updateNotice;
    private UpdateRelease? _pendingUpdateNotice;
    internal bool IsMandatoryUpdateLocked => _updates?.IsMandatoryUpdateRequired == true;
    internal Action<Window> PresentUpdateNotice {get;set;}=dialog=>dialog.ShowDialog();
    private void ShowStartupSunsetNotice()
    {
        if(_sunsetShownOnce||_exitRequested||_editingSettings||IsMandatoryUpdateLocked||!IsVisible||WindowState==WindowState.Minimized)return;
        _sunsetShownOnce=true;
        OpenSunsetMigrationDialog();
    }
    private void SunsetMigrateButton_Click(object sender,RoutedEventArgs e)=>OpenSunsetMigrationDialog();
    private void SunsetWebsiteButton_Click(object sender,RoutedEventArgs e)
    {
        try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(LingLexMigrationClient.HomepageUrl){UseShellExecute=true});}
        catch{StatusText.Text="无法打开浏览器，请手动访问 https://linglex.bbroot.com 。";}
    }
    private void OpenSunsetMigrationDialog()
    {
        if(_exitRequested||_editingSettings)return;
        var dialog=SunsetMigrationDialog.Build(this,_preferences);
        _editingSettings=true;ReleaseGlobalShortcut();if(_hover!=null)_hover.Enabled=false;
        try{dialog.ShowDialog();}
        finally
        {
            _editingSettings=false;
            if(!_exitRequested&&IsVisible&&!IsMandatoryUpdateLocked)
            {
                RefreshGlobalShortcut();RefreshDoubleCopy();RefreshHoverLookup();
            }
        }
    }
    private void StartUpdateChecks()
    {
        if(_updateChecksStarted||(!_desktopIntegration&&_updates==null))return;
        _updateChecksStarted=true;_updates??=new(_preferences,ExitApplication);
        _updates.Changed+=()=>{if(_updates.CanInstall&&!IsMandatoryUpdateLocked)StatusText.Text=_updates.Status.TrimEnd('。')+" · 设置 → 软件更新";};
        _updates.NewVersionAvailable+=release=>{if(IsMandatoryUpdateLocked)return;_pendingUpdateNotice=release;QueuePendingUpdateNotice();};
        _updates.MandatoryUpdateRequired+=_=>QueueMandatoryUpdateGate();
        if(_updates.IsMandatoryUpdateRequired)EngageMandatoryUpdateGate();
        _=_updates.Start();
    }
    private void QueueMandatoryUpdateGate()
    {
        if(!Dispatcher.HasShutdownStarted)
            _=Dispatcher.BeginInvoke(new Action(EngageMandatoryUpdateGate),DispatcherPriority.Send);
    }
    private void EngageMandatoryUpdateGate()
    {
        if(_updates==null||!_updates.IsMandatoryUpdateRequired||_exitRequested)return;
        _pendingUpdateNotice=null;
        StopOnboardingOnExit();
        _quickLookupBar?.Hide();
        if(_updateNotice!=null){try{_updateNotice.Close();}catch{}_updateNotice=null;}
        foreach(var owned in OwnedWindows.Cast<Window>().ToArray())
        {
            try{owned.Close();}catch{}
        }

        // Disable all interactive main UI and background lookup integrations while locked.
        BodyGrid.IsEnabled=false;
        TitleNavPanel.IsEnabled=false;
        HeaderCenterGrid.IsEnabled=false;
        AccountButton.IsEnabled=false;
        SettingsButton.IsEnabled=false;
        PinButton.IsEnabled=false;
        ReleaseGlobalShortcut();
        RefreshDoubleCopy();
        RefreshHoverLookup();

        if(!_mandatoryGateShown||MandatoryUpdateHost.Children.Count==0)
        {
            MandatoryUpdateHost.Children.Clear();
            MandatoryUpdateHost.Children.Add(UpdateNotificationDialog.BuildMandatoryGate(this,_updates,ExitApplication));
            MandatoryUpdateHost.Visibility=Visibility.Visible;
            _mandatoryGateShown=true;
        }
        if(_desktopIntegration&&(!IsVisible||WindowState==WindowState.Minimized))RestoreWindow();
    }
    private void RebuildMandatoryUpdateGate()
    {
        if(!IsMandatoryUpdateLocked||_updates==null||!_mandatoryGateShown)return;
        MandatoryUpdateHost.Children.Clear();
        MandatoryUpdateHost.Children.Add(UpdateNotificationDialog.BuildMandatoryGate(this,_updates,ExitApplication));
    }
    private void QueuePendingUpdateNotice()
    {
        if(IsMandatoryUpdateLocked){QueueMandatoryUpdateGate();return;}
        if(_pendingUpdateNotice!=null&&!Dispatcher.HasShutdownStarted)
            _=Dispatcher.BeginInvoke(new Action(ShowPendingUpdateNotice),DispatcherPriority.Background);
    }
    private void ShowPendingUpdateNotice()
    {
        if(IsMandatoryUpdateLocked||_pendingUpdateNotice==null||_updates==null||_updateNotice!=null||_exitRequested||_editingSettings
            ||IsOnboardingOpen||!IsVisible||WindowState==WindowState.Minimized)return;
        var release=_pendingUpdateNotice;_pendingUpdateNotice=null;
        _updateNotice=UpdateNotificationDialog.Build(this,_updates,release);
        _editingSettings=true;ReleaseGlobalShortcut();if(_hover!=null)_hover.Enabled=false;
        try{PresentUpdateNotice(_updateNotice);}
        finally
        {
            _updateNotice=null;_editingSettings=false;
            if(!_exitRequested&&IsVisible)
            {
                if(IsMandatoryUpdateLocked)EngageMandatoryUpdateGate();
                else
                {
                    RefreshGlobalShortcut();RefreshDoubleCopy();RefreshHoverLookup();
                    if(_desktopIntegration&&_ready&&!_preferences.OnboardingCompleted)StartOnboarding();
                    QueuePendingUpdateNotice();
                }
            }
        }
    }
}
