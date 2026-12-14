using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MemoLex.Core;
using MemoLex.Services;

namespace MemoLex.Desktop;

internal static class SunsetMigrationDialog
{
    internal static Window Build(Window owner, Preferences preferences)
    {
        var accentStyle = (Style)Application.Current.FindResource("AccentButton");
        var defaultStyle = (Style)Application.Current.FindResource(typeof(Button));
        var pillStyle = (Style)Application.Current.FindResource("PillButton");

        var dialog = InputDialog.Shell(owner, "停更与迁移公告", out var panel);
        dialog.Width = 580;
        dialog.MaxHeight = Math.Max(460, SystemParameters.WorkArea.Height - 56);

        // Top badges
        var badges = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
        badges.Children.Add(new Border
        {
            Background = ThemeManager.Res("SunsetWarnBgBrush", "#FFF7E6", "#332614"),
            BorderBrush = ThemeManager.Res("SunsetWarnBorderBrush", "#F4CF86", "#6E4F1D"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(10, 3, 10, 3),
            Margin = new Thickness(0, 0, 8, 4),
            Child = new TextBlock
            {
                Text = "停更公告",
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeManager.Res("SunsetWarnFgBrush", "#9A5207", "#F8C76A")
            }
        });
        badges.Children.Add(new Border
        {
            Background = ThemeManager.Themed(Color.FromRgb(233, 246, 255)),
            BorderBrush = ThemeManager.Themed(Color.FromRgb(198, 228, 247)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(10, 3, 10, 3),
            Margin = new Thickness(0, 0, 0, 4),
            Child = new TextBlock
            {
                Text = "墨墨搜词 v3.0.0  →  小灵搜词 LingLex",
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeManager.Themed(Color.FromRgb(11, 132, 189))
            }
        });
        panel.Children.Add(badges);

        var heading = new TextBlock
        {
            Text = "墨墨搜词已停止更新，欢迎迁移至「小灵搜词」",
            FontSize = 20,
            FontWeight = FontWeights.Bold,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 10)
        };
        heading.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
        panel.Children.Add(heading);

        var introBox = new Border
        {
            Padding = new Thickness(14, 12, 14, 12),
            Margin = new Thickness(0, 0, 0, 14),
            CornerRadius = new CornerRadius(11),
            BorderThickness = new Thickness(1),
            Background = ThemeManager.Themed(Color.FromRgb(246, 251, 255)),
            BorderBrush = ThemeManager.Themed(Color.FromRgb(215, 234, 248))
        };
        var introStack = new StackPanel();
        var p1 = InputDialog.Text("• 墨墨搜词（MemoLex）自 v3.0.0 起正式停止功能更新，后续全部新功能与维护已迁移至全新重构的「小灵搜词（LingLex）」。");
        p1.FontSize = 12.5; p1.LineHeight = 20; p1.Margin = new Thickness(0, 0, 0, 6);
        var p2 = InputDialog.Text("• 无需覆盖或卸载墨墨搜词：小灵搜词采用独立目录安装，两版可并存；首次启动小灵搜词时会自动完整继承你在本机的账号、助记、例句、错题本、查词历史与各项设置。");
        p2.FontSize = 12.5; p2.LineHeight = 20; p2.Margin = new Thickness(0, 0, 0, 6);
        var p3 = InputDialog.Text("• 新官网地址：https://linglex.bbroot.com  （备用：https://linglex.kicp.fun）");
        p3.FontSize = 12.5; p3.LineHeight = 20;
        introStack.Children.Add(p1);
        introStack.Children.Add(p2);
        introStack.Children.Add(p3);
        introBox.Child = introStack;
        panel.Children.Add(introBox);

        // Mode & source selectors
        var optionsGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
        optionsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        optionsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        optionsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var modePanel = new StackPanel();
        var modeLabel = new TextBlock { Text = "安装方式", FontSize = 12, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 5) };
        modeLabel.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
        var modeCombo = new ComboBox { Height = 34 };
        modeCombo.Items.Add("安装版 MSI（推荐 · 独立安装）");
        modeCombo.Items.Add("便携版 ZIP（解压至独立目录）");
        modeCombo.SelectedIndex = 0;
        modePanel.Children.Add(modeLabel);
        modePanel.Children.Add(modeCombo);
        Grid.SetColumn(modePanel, 0);
        optionsGrid.Children.Add(modePanel);

        var sourcePanel = new StackPanel();
        var sourceLabel = new TextBlock { Text = "下载源", FontSize = 12, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 5) };
        sourceLabel.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
        var sources = LingLexMigrationClient.Sources;
        var sourceCombo = new ComboBox
        {
            ItemsSource = sources,
            SelectedItem = sources.FirstOrDefault(s => s.Id == preferences.UpdateSource) ?? sources[0],
            Height = 34
        };
        sourcePanel.Children.Add(sourceLabel);
        sourcePanel.Children.Add(sourceCombo);
        Grid.SetColumn(sourcePanel, 2);
        optionsGrid.Children.Add(sourcePanel);
        panel.Children.Add(optionsGrid);

        // Status + progress bar
        var installedExe = LingLexMigrationClient.FindInstalledLingLexExe();
        var statusText = InputDialog.Text(
            installedExe != null
                ? "检测到本机已安装小灵搜词，可以直接启动，或重新下载最新版。"
                : "点击下方「一键自动下载并安装小灵搜词」，全自动下载、SHA-256 校验并独立安装。",
            status: true);
        statusText.FontSize = 12.5;
        statusText.Margin = new Thickness(0, 0, 0, 8);
        panel.Children.Add(statusText);

        var progressBar = new ProgressBar
        {
            Minimum = 0,
            Maximum = 100,
            Height = 7,
            Margin = new Thickness(0, 0, 0, 12),
            Foreground = ThemeManager.Themed(Color.FromRgb(14, 142, 208)),
            Background = ThemeManager.Themed(Color.FromRgb(222, 238, 249)),
            BorderThickness = new Thickness(0),
            Visibility = Visibility.Collapsed
        };
        panel.Children.Add(progressBar);

        // Manual download links
        void OpenUrl(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch { statusText.Text = "无法打开浏览器，请手动访问 https://linglex.bbroot.com 下载。"; }
        }

        var linksRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 14) };
        var siteBtn = new Button { Content = "小灵搜词官网", Style = pillStyle, Margin = new Thickness(0, 0, 8, 4) };
        siteBtn.Click += (_, _) => OpenUrl(LingLexMigrationClient.HomepageUrl);
        var mirrorBtn = new Button { Content = "备用官网", Style = pillStyle, Margin = new Thickness(0, 0, 8, 4) };
        mirrorBtn.Click += (_, _) => OpenUrl(LingLexMigrationClient.MirrorHomepageUrl);
        var quarkBtn = new Button { Content = "夸克网盘下载", Style = pillStyle, Margin = new Thickness(0, 0, 8, 4) };
        quarkBtn.Click += (_, _) => OpenUrl(LingLexMigrationClient.QuarkDownloadUrl);
        linksRow.Children.Add(siteBtn);
        linksRow.Children.Add(mirrorBtn);
        linksRow.Children.Add(quarkBtn);
        panel.Children.Add(linksRow);

        var suppressCheck = new CheckBox
        {
            Content = "以后启动墨墨搜词时不再自动弹出此公告（仍可从顶部横幅一键安装）",
            IsChecked = preferences.SuppressSunsetNotice,
            Margin = new Thickness(0, 0, 0, 14)
        };
        suppressCheck.Checked += (_, _) => { preferences.SuppressSunsetNotice = true; preferences.Save(); };
        suppressCheck.Unchecked += (_, _) => { preferences.SuppressSunsetNotice = false; preferences.Save(); };
        panel.Children.Add(suppressCheck);

        // Action row
        var footer = new DockPanel();
        var launchExistingBtn = new Button
        {
            Content = "启动已安装的小灵搜词",
            Style = pillStyle,
            Visibility = installedExe != null ? Visibility.Visible : Visibility.Collapsed
        };
        launchExistingBtn.Click += (_, _) =>
        {
            var exe = LingLexMigrationClient.FindInstalledLingLexExe();
            if (exe == null) { statusText.Text = "未找到已安装的小灵搜词，请点击右侧按钮重新下载安装。"; return; }
            try
            {
                Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe) ?? "", UseShellExecute = true });
                statusText.Text = "已启动小灵搜词。";
            }
            catch { statusText.Text = "启动小灵搜词失败，请从桌面或开始菜单打开。"; }
        };
        DockPanel.SetDock(launchExistingBtn, Dock.Left);
        footer.Children.Add(launchExistingBtn);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var cancelBtn = new Button { Content = "取消下载", Style = defaultStyle, Margin = new Thickness(8, 0, 0, 0), Visibility = Visibility.Collapsed };
        var laterBtn = new Button { Content = "暂不迁移，继续使用旧版", Style = defaultStyle, Margin = new Thickness(8, 0, 0, 0), IsCancel = true };
        laterBtn.Click += (_, _) => dialog.Close();
        var installBtn = new Button
        {
            Content = "一键自动下载并安装小灵搜词",
            Style = accentStyle,
            Margin = new Thickness(8, 0, 0, 0),
            Padding = new Thickness(16, 8, 16, 8),
            IsDefault = true
        };
        actions.Children.Add(cancelBtn);
        actions.Children.Add(laterBtn);
        actions.Children.Add(installBtn);
        footer.Children.Add(actions);
        panel.Children.Add(footer);

        CancellationTokenSource? cts = null;
        var client = new LingLexMigrationClient();
        dialog.Closed += (_, _) =>
        {
            try { cts?.Cancel(); } catch { }
            cts?.Dispose();
            client.Dispose();
        };

        cancelBtn.Click += (_, _) =>
        {
            try { cts?.Cancel(); } catch { }
            statusText.Text = "正在取消下载…";
            cancelBtn.IsEnabled = false;
        };

        void SetBusy(bool busy)
        {
            installBtn.IsEnabled = !busy;
            modeCombo.IsEnabled = !busy;
            sourceCombo.IsEnabled = !busy;
            cancelBtn.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
            cancelBtn.IsEnabled = busy;
            progressBar.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        }

        installBtn.Click += async (_, _) =>
        {
            if (cts != null) return;
            cts = new CancellationTokenSource();
            var token = cts.Token;
            var isPortable = modeCombo.SelectedIndex == 1;
            var sourceId = (sourceCombo.SelectedItem as MigrationSource)?.Id ?? "cnb";
            SetBusy(true);
            progressBar.IsIndeterminate = true;
            progressBar.Value = 0;

            var statusProgress = new Progress<string>(msg => statusText.Text = msg);
            var downloadProgress = new Progress<DownloadProgress>(p =>
            {
                if (p.Total > 0)
                {
                    progressBar.IsIndeterminate = false;
                    var pct = Math.Clamp(p.Received * 100.0 / p.Total, 0, 100);
                    progressBar.Value = pct;
                    var mbGot = p.Received / (1024.0 * 1024.0);
                    var mbAll = p.Total / (1024.0 * 1024.0);
                    statusText.Text = $"正在下载小灵搜词 · {p.Source ?? ""}  {mbGot:F1} / {mbAll:F1} MB（{pct:F0}%）";
                }
            });

            try
            {
                statusText.Text = "正在获取小灵搜词最新版本信息…";
                var release = await client.GetLatestAsync(token);
                var asset = isPortable
                    ? (release.Portable ?? release.Installer)
                    : (release.Installer ?? release.Portable);
                if (asset == null)
                    throw new UpdateException("未找到可用的 Windows 安装包，请前往小灵搜词官网下载。");
                var actualPortable = asset.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);

                var downloaded = await client.DownloadAsync(asset, sourceId, downloadProgress, statusProgress, token);
                progressBar.IsIndeterminate = true;
                var launchedPath = await LingLexMigrationClient.InstallSideBySideAndLaunchAsync(downloaded, actualPortable, statusProgress, token);
                launchExistingBtn.Visibility = Visibility.Visible;
                statusText.Text = $"✓ 小灵搜词 v{release.Version} 已安装并启动（路径：{launchedPath}），你的本地数据会自动继承！";
            }
            catch (OperationCanceledException)
            {
                statusText.Text = "已取消下载，已下载的部分会保留，随时可继续。";
            }
            catch (Exception ex) when (ex is UpdateException or IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
            {
                statusText.Text = ex.Message;
            }
            finally
            {
                cts?.Dispose();
                cts = null;
                SetBusy(false);
            }
        };

        return dialog;
    }
}
