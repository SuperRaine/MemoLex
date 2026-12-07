using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MemoLex.Services;

namespace MemoLex.Desktop;
internal static class UpdateNotificationDialog
{
    internal static Window Build(Window owner,UpdateManager updates,UpdateRelease release)
    {
        var dialog=InputDialog.Shell(owner,"软件更新",out var panel);
        dialog.Width=540;dialog.MaxHeight=Math.Max(380,SystemParameters.WorkArea.Height-60);
        var heading=InputDialog.Text("发现新版本 "+release.Version);
        heading.FontSize=22;heading.LineHeight=30;heading.FontWeight=FontWeights.Bold;heading.Foreground=global::MemoLex.Desktop.ThemeManager.Themed(Color.FromRgb(11,34,52));heading.Margin=new Thickness(0,0,0,6);
        panel.Children.Add(heading);
        var versionRow=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,12)};
        versionRow.Children.Add(new Border
        {
            Background=global::MemoLex.Desktop.ThemeManager.Themed(Color.FromRgb(233,246,255)),BorderBrush=global::MemoLex.Desktop.ThemeManager.Themed(Color.FromRgb(198,228,247)),
            BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),Padding=new Thickness(9,2,9,2),
            Child=new TextBlock{Text=$"v{updates.CurrentVersion}  →  v{release.Version}",FontSize=12,FontWeight=FontWeights.SemiBold,Foreground=global::MemoLex.Desktop.ThemeManager.Themed(Color.FromRgb(11,132,189))}
        });
        panel.Children.Add(versionRow);
        if(!string.IsNullOrWhiteSpace(release.Notes))
        {
            var notesScroll=new ScrollViewer{Content=InputDialog.Text(release.Notes.Trim()),MaxHeight=180,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            panel.Children.Add(new Border
            {
                Child=notesScroll,Padding=new Thickness(13,10,13,10),Margin=new Thickness(0,0,0,8),
                CornerRadius=new CornerRadius(10),Background=global::MemoLex.Desktop.ThemeManager.Themed(Color.FromRgb(246,251,255)),
                BorderBrush=global::MemoLex.Desktop.ThemeManager.Themed(Color.FromRgb(220,236,247)),BorderThickness=new Thickness(1)
            });
        }
        var state=InputDialog.Text(updates.Status, status: true);state.Margin=new Thickness(0,8,0,14);panel.Children.Add(state);
        var automatic=new CheckBox{Content="以后发现新版时自动下载",Style=(Style)Application.Current.FindResource("SwitchCheckBox"),IsChecked=updates.AutomaticallyDownload,Margin=new Thickness(0,0,0,16)};
        automatic.Checked+=(_,_)=>updates.AutomaticallyDownload=true;automatic.Unchecked+=(_,_)=>updates.AutomaticallyDownload=false;panel.Children.Add(automatic);
        var buttons=new DockPanel();
        var page=new Button{Content="前往下载页面",HorizontalAlignment=HorizontalAlignment.Left,Style=(Style)Application.Current.FindResource("PillButton")};
        page.Click+=(_,_)=>{try{Process.Start(new ProcessStartInfo(release.Page.AbsoluteUri){UseShellExecute=true});}catch{state.Text="无法打开浏览器，请在「设置 → 软件更新」中重试。";}};
        DockPanel.SetDock(page,Dock.Left);buttons.Children.Add(page);
        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        var later=new Button{Content="稍后",Margin=new Thickness(8,0,0,0),IsCancel=true};later.Click+=(_,_)=>dialog.Close();
        var primary=new Button{Margin=new Thickness(8,0,0,0),IsDefault=true,Style=(Style)Application.Current.FindResource("AccentButton")};
        primary.Click+=async(_,_)=>{if(updates.CanInstall)await updates.InstallAsync(dialog);else if(updates.CanDownload)await updates.DownloadAsync();};
        actions.Children.Add(later);actions.Children.Add(primary);buttons.Children.Add(actions);panel.Children.Add(buttons);
        void Render()
        {
            state.Text=updates.Status;automatic.IsChecked=updates.AutomaticallyDownload;primary.Content=updates.CanInstall?"更新并重启":updates.Busy?"正在准备…":"下载更新";
            primary.IsEnabled=updates.CanInstall||updates.CanDownload;
        }
        updates.Changed+=Render;dialog.Closed+=(_,_)=>updates.Changed-=Render;Render();
        dialog.RegisterName("UpdateNoticeVersion",heading);dialog.RegisterName("UpdateNoticeStatus",state);
        dialog.RegisterName("UpdateNoticePrimary",primary);dialog.RegisterName("UpdateNoticeLater",later);
        dialog.RegisterName("UpdateNoticeAutomaticDownload",automatic);
        return dialog;
    }

    internal static FrameworkElement BuildMandatoryGate(Window owner,UpdateManager updates,Action exitApplication)
    {
        var accentStyle=(Style)Application.Current.FindResource("AccentButton");
        var defaultStyle=(Style)Application.Current.FindResource(typeof(Button));
        var pillStyle=(Style)Application.Current.FindResource("PillButton");

        var backdrop=new Grid();
        backdrop.SetResourceReference(Panel.BackgroundProperty,"CanvasBrush");

        var scroll=new ScrollViewer
        {
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled
        };
        var card=new Border
        {
            MaxWidth=580,
            HorizontalAlignment=HorizontalAlignment.Center,
            VerticalAlignment=VerticalAlignment.Center,
            Margin=new Thickness(28,24,28,24),
            Padding=new Thickness(28,24,28,24),
            CornerRadius=new CornerRadius(16),
            BorderThickness=new Thickness(1)
        };
        card.SetResourceReference(Border.BackgroundProperty,"SurfaceBrush");
        card.BorderBrush=ThemeManager.Res("WarnBorderBrush","#F4CF86","#6E4F1D");

        var panel=new StackPanel();

        // Top warning & version transition row
        var badgeRow=new WrapPanel{Margin=new Thickness(0,0,0,12)};
        var warnBadge=new Border
        {
            Background=ThemeManager.Res("WarnBgBrush","#FFF7E6","#332614"),
            BorderBrush=ThemeManager.Res("WarnBorderBrush","#F4CF86","#6E4F1D"),
            BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),
            Padding=new Thickness(10,3,10,3),Margin=new Thickness(0,0,8,4),
            Child=new TextBlock
            {
                Text="大版本强制更新",FontSize=11.5,FontWeight=FontWeights.Bold,
                Foreground=ThemeManager.Res("WarnFgBrush","#9A5207","#F8C76A")
            }
        };
        badgeRow.Children.Add(warnBadge);

        var versionText=new TextBlock
        {
            FontSize=12,FontWeight=FontWeights.SemiBold,
            Foreground=ThemeManager.Themed(Color.FromRgb(11,132,189))
        };
        var versionBadge=new Border
        {
            Background=ThemeManager.Themed(Color.FromRgb(233,246,255)),
            BorderBrush=ThemeManager.Themed(Color.FromRgb(198,228,247)),
            BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),
            Padding=new Thickness(10,3,10,3),Margin=new Thickness(0,0,0,4),
            Child=versionText
        };
        badgeRow.Children.Add(versionBadge);
        panel.Children.Add(badgeRow);

        var heading=new TextBlock
        {
            FontSize=22,FontWeight=FontWeights.Bold,TextWrapping=TextWrapping.Wrap,
            Margin=new Thickness(0,0,0,8)
        };
        heading.SetResourceReference(TextBlock.ForegroundProperty,"InkStrongBrush");
        panel.Children.Add(heading);

        var desc=InputDialog.Text("");
        desc.FontSize=13;desc.LineHeight=21;desc.Margin=new Thickness(0,0,0,14);
        panel.Children.Add(desc);

        // Release notes (collapsible/auto-shown once loaded)
        var notesText=InputDialog.Text("");
        notesText.FontSize=12.5;notesText.LineHeight=20;
        var notesScroll=new ScrollViewer
        {
            Content=notesText,MaxHeight=160,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto
        };
        var notesBox=new Border
        {
            Child=notesScroll,Padding=new Thickness(14,11,14,11),Margin=new Thickness(0,0,0,14),
            CornerRadius=new CornerRadius(11),BorderThickness=new Thickness(1),
            Background=ThemeManager.Themed(Color.FromRgb(246,251,255)),
            BorderBrush=ThemeManager.Themed(Color.FromRgb(220,236,247)),
            Visibility=Visibility.Collapsed
        };
        panel.Children.Add(notesBox);

        // Live status + progress bar
        var state=InputDialog.Text(updates.Status,status:true);
        state.FontSize=13;state.Margin=new Thickness(0,0,0,10);
        panel.Children.Add(state);

        var bar=new ProgressBar
        {
            Minimum=0,Maximum=100,Height=7,Margin=new Thickness(0,0,0,14),
            Foreground=ThemeManager.Themed(Color.FromRgb(14,142,208)),
            Background=ThemeManager.Themed(Color.FromRgb(222,238,249)),
            BorderThickness=new Thickness(0)
        };
        panel.Children.Add(bar);

        // Download source picker right on the mandatory gate
        var sourceRow=new WrapPanel{Margin=new Thickness(0,0,0,16),VerticalAlignment=VerticalAlignment.Center};
        var sourceLabel=new TextBlock
        {
            Text="下载源",FontSize=12.5,FontWeight=FontWeights.SemiBold,
            VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,10,0)
        };
        sourceLabel.SetResourceReference(TextBlock.ForegroundProperty,"MutedBrush");
        sourceRow.Children.Add(sourceLabel);
        var sources=GitHubUpdateClient.DownloadSources;
        var sourceCombo=new ComboBox
        {
            ItemsSource=sources,
            SelectedItem=sources.FirstOrDefault(s=>s.Id==updates.SelectedSource)??sources[0],
            MinWidth=196,Height=34,VerticalAlignment=VerticalAlignment.Center
        };
        sourceCombo.SelectionChanged+=(_,_)=>
        {
            if(sourceCombo.SelectedItem is UpdateDownloadSource picked)updates.SelectedSource=picked.Id;
        };
        sourceRow.Children.Add(sourceCombo);
        panel.Children.Add(sourceRow);

        // Manual download fallback links
        void OpenUrl(string address)
        {
            try{Process.Start(new ProcessStartInfo(address){UseShellExecute=true});}
            catch{state.Text="无法打开浏览器，请手动访问官网下载最新版本。";}
        }
        var footer=new DockPanel{Margin=new Thickness(0,4,0,0)};
        var manualLinks=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        var quarkBtn=new Button{Content="夸克网盘下载",Style=pillStyle,Margin=new Thickness(0,0,8,0)};
        quarkBtn.Click+=(_,_)=>OpenUrl(SettingsDialog.QuarkDownloadUrl);
        var releaseBtn=new Button{Content="GitHub 发布页",Style=pillStyle};
        releaseBtn.Click+=(_,_)=>OpenUrl(updates.Release?.Page.AbsoluteUri??GitHubUpdateClient.Repository+"/releases/latest");
        manualLinks.Children.Add(quarkBtn);manualLinks.Children.Add(releaseBtn);
        DockPanel.SetDock(manualLinks,Dock.Left);
        footer.Children.Add(manualLinks);

        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        var cancelBtn=new Button{Content="取消",Style=defaultStyle,Margin=new Thickness(8,0,0,0),Visibility=Visibility.Collapsed};
        cancelBtn.Click+=(_,_)=>updates.Cancel();
        var exitBtn=new Button{Content="退出软件",Style=defaultStyle,Margin=new Thickness(8,0,0,0)};
        exitBtn.Click+=(_,_)=>exitApplication();
        var primaryBtn=new Button{Style=accentStyle,Margin=new Thickness(8,0,0,0),Padding=new Thickness(18,8,18,8)};
        primaryBtn.Click+=async(_,_) =>
        {
            if(updates.CanInstall)await updates.InstallAsync(owner,confirm:false);
            else if(updates.CanDownload)await updates.DownloadAsync();
            else if(!updates.Busy)await updates.CheckAsync(automatic:false);
        };
        actions.Children.Add(cancelBtn);actions.Children.Add(exitBtn);actions.Children.Add(primaryBtn);
        footer.Children.Add(actions);
        panel.Children.Add(footer);

        card.Child=panel;
        scroll.Content=card;
        backdrop.Children.Add(scroll);

        void Render()
        {
            var target=updates.Release?.Version??updates.MandatoryTargetVersion??updates.CurrentVersion;
            versionText.Text=$"v{updates.CurrentVersion}  →  v{target}";
            heading.Text=$"需要升级到大版本 v{target}";
            desc.Text=$"墨墨搜词已发布大版本 v{target}，当前版本 v{updates.CurrentVersion} 已停止兼容支持，必须更新后才能继续使用。升级过程会自动保留你的云词本、学习记录与各项设置。";
            var notes=updates.Release?.Notes?.Trim()??"";
            notesText.Text=notes;
            notesBox.Visibility=notes.Length>0?Visibility.Visible:Visibility.Collapsed;
            state.Text=updates.Status;
            bar.Value=updates.Progress;
            bar.IsIndeterminate=updates.Busy&&updates.Progress==0;
            bar.Visibility=updates.Busy?Visibility.Visible:Visibility.Collapsed;
            sourceCombo.IsEnabled=!updates.Busy;
            cancelBtn.Visibility=updates.Busy?Visibility.Visible:Visibility.Collapsed;
            primaryBtn.Content=updates.CanInstall?"立即更新并重启":updates.CanDownload?"立即下载更新":updates.Busy?"正在处理…":"重新检查更新";
            primaryBtn.IsEnabled=!updates.Busy;
        }

        backdrop.Loaded+=(_,_)=>{updates.Changed+=Render;Render();};
        backdrop.Unloaded+=(_,_)=>updates.Changed-=Render;
        Render();
        return backdrop;
    }
}
