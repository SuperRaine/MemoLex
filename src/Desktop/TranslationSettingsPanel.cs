using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MemoLex.Services;

namespace MemoLex.Desktop;

/// <summary>What the 「翻译」 settings page needs from the main window.</summary>
internal sealed record TranslationSettingsHost(TranslationApiStore Store, TranslationClient Client, OfflineModelStore Models,
    Func<string> PreferredSource);

/// <summary>The 「翻译」 settings page: the basic offline engine, and the user's own optional online API.</summary>
internal static class TranslationSettingsPanel
{
    private sealed record ProviderChoice(string Id, string Label) { public override string ToString() => Label; }

    internal static FrameworkElement Build(Window dialog, TranslationSettingsHost host)
    {
        var panel = new StackPanel();
        Border Card(string title, out StackPanel content)
        {
            content = new StackPanel();
            var heading = new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8) };
            heading.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
            content.Children.Add(heading);
            var border = new Border { Child = content, Padding = new Thickness(15, 13, 15, 13), Margin = new Thickness(0, 0, 0, 12),
                CornerRadius = new CornerRadius(11), BorderThickness = new Thickness(1) };
            border.SetResourceReference(Border.BackgroundProperty, "CardSoftBrush");
            border.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
            panel.Children.Add(border);
            return border;
        }
        TextBlock Line(string text, double top = 0, bool strong = false)
        {
            var line = InputDialog.Text(text);
            line.Margin = new Thickness(0, top, 0, 0);
            if (strong) { line.FontWeight = FontWeights.SemiBold; line.SetResourceReference(TextBlock.ForegroundProperty, "AccentDeepBrush"); }
            return line;
        }
        TextBlock Status(double top)
        {
            // A status line takes no room until it has something to say.
            var line = Line("", top);
            var style = new Style(typeof(TextBlock), line.Style);
            style.Triggers.Add(new Trigger { Property = TextBlock.TextProperty, Value = "",
                Setters = { new Setter(UIElement.VisibilityProperty, Visibility.Collapsed) } });
            line.Style = style;
            return line;
        }
        Button Pill(string text) => new() { Content = text, Style = (Style)Application.Current.FindResource("PillButton"),
            Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(0, 0, 8, 0), MinHeight = 30 };
        void Open(string url) { try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { } }

        // ── The basic offline engine ──
        Card(TranslationProviderCatalog.OfflineName + "（免费 · 开箱即用）", out var offline);
        offline.Children.Add(Line("不联网、不限次数，译文不会离开本机。基于 Firefox 的开源翻译模型（Bergamot）。"));
        var englishRow = Line("", 8);
        var chineseRow = new DockPanel { Margin = new Thickness(0, 6, 0, 0), LastChildFill = false };
        var chineseText = InputDialog.Text("");
        var chineseAction = Pill("下载");
        DockPanel.SetDock(chineseText, Dock.Left); DockPanel.SetDock(chineseAction, Dock.Right);
        chineseText.VerticalAlignment = VerticalAlignment.Center;
        chineseRow.Children.Add(chineseText); chineseRow.Children.Add(chineseAction);
        offline.Children.Add(englishRow); offline.Children.Add(chineseRow);
        offline.Children.Add(Line("💡 " + TranslationProviderCatalog.BetterQualityHint + "在下方填写你自己的免费 API 即可。", 10, true));
        var offlineStatus = Status(6);
        offline.Children.Add(offlineStatus);
        CancellationTokenSource? downloading = null;
        void RenderOffline()
        {
            var englishReady = host.Models.Locate(OfflineModels.EnglishToChinese) != null;
            englishRow.Text = englishReady ? "英译中：✓ 已内置" : "英译中：模型缺失，请重新安装墨墨搜词。";
            var chineseReady = host.Models.Locate(OfflineModels.ChineseToEnglish) != null;
            var size = OfflineModels.ChineseToEnglish.TotalSize / 1048576 * 3 / 4;
            chineseText.Text = chineseReady ? "中译英：✓ 已下载" : $"中译英：首次使用时自动下载（约 {size} MB），也可以现在下载。";
            chineseAction.Content = downloading != null ? "取消" : chineseReady ? "删除" : "下载";
            chineseAction.Visibility = chineseReady && host.Models.IsBundled(OfflineModels.ChineseToEnglish) ? Visibility.Collapsed : Visibility.Visible;
        }
        chineseAction.Click += async (_, _) =>
        {
            if (downloading != null) { downloading.Cancel(); return; }
            if (host.Models.Locate(OfflineModels.ChineseToEnglish) != null)
            {
                try { host.Models.Remove(OfflineModels.ChineseToEnglish); offlineStatus.Text = "已删除中译英离线模型。"; }
                catch (Exception error) when (error is System.IO.IOException or UnauthorizedAccessException) { offlineStatus.Text = "暂时无法删除模型文件，请稍后重试。"; }
                RenderOffline();
                return;
            }
            downloading = new CancellationTokenSource();
            RenderOffline();
            try
            {
                await host.Models.EnsureAsync(OfflineModels.ChineseToEnglish, new Progress<string>(text => offlineStatus.Text = text), downloading.Token);
                offlineStatus.Text = "中译英离线模型已下载。";
            }
            catch (OperationCanceledException) { offlineStatus.Text = "已取消下载。"; }
            catch (OfflineModelMissingException error) { offlineStatus.Text = error.Message; }
            finally { downloading.Dispose(); downloading = null; RenderOffline(); }
        };
        dialog.Closed += (_, _) => downloading?.Cancel();
        RenderOffline();

        // ── The user's own online API ──
        Card("在线翻译 API（可选）", out var online);
        online.Children.Add(Line("使用你自己申请的免费额度。配置后优先使用在线翻译，在线服务不可用时自动改用" + TranslationProviderCatalog.OfflineName + "。"));
        var choices = new List<ProviderChoice> { new("", "不使用（仅用" + TranslationProviderCatalog.OfflineName + "）") };
        choices.AddRange(TranslationProviderCatalog.All.Select(item => new ProviderChoice(item.Id, item.Name + " · " + item.Quota)));
        var saved = host.Store.Current;
        var provider = new ComboBox { ItemsSource = choices, Height = 36, MinWidth = 320, HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 10, 0, 6), SelectedItem = choices.FirstOrDefault(item => item.Id == saved?.Provider) ?? choices[0] };
        online.Children.Add(provider);
        var guide = new StackPanel();
        online.Children.Add(guide);
        var fieldsPanel = new StackPanel();
        online.Children.Add(fieldsPanel);
        var buttons = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        var save = new Button { Content = "保存", Style = (Style)Application.Current.FindResource("AccentButton"), Padding = new Thickness(18, 5, 18, 5),
            Margin = new Thickness(0, 0, 8, 0), MinHeight = 32 };
        var test = Pill("测试连接");
        buttons.Children.Add(save); buttons.Children.Add(test);
        online.Children.Add(buttons);
        var onlineStatus = Status(8);
        online.Children.Add(onlineStatus);
        online.Children.Add(Line("密钥只加密保存在本机，只会发送给你选择的翻译服务。墨墨搜词不内置任何翻译密钥。", 8));

        var inputs = new Dictionary<string, Control>();
        string Read(string id) => inputs.TryGetValue(id, out var control)
            ? control is PasswordBox secret ? secret.Password.Trim() : ((TextBox)control).Text.Trim() : "";
        TranslationApiConfig? Draft()
        {
            if (provider.SelectedItem is not ProviderChoice { Id.Length: > 0 } choice) return null;
            var config = new TranslationApiConfig { Provider = choice.Id };
            foreach (var field in TranslationProviderCatalog.Find(choice.Id)!.Fields) config = config.With(field.Id, Read(field.Id));
            return config;
        }
        void RenderProvider()
        {
            guide.Children.Clear(); fieldsPanel.Children.Clear(); inputs.Clear(); onlineStatus.Text = "";
            var choice = provider.SelectedItem as ProviderChoice;
            var info = TranslationProviderCatalog.Find(choice?.Id);
            test.Visibility = info == null ? Visibility.Collapsed : Visibility.Visible;
            if (info == null) { guide.Children.Add(Line("当前只使用" + TranslationProviderCatalog.OfflineName + "。", 2)); return; }
            guide.Children.Add(Line("免费额度：" + info.Quota, 2, true));
            var steps = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
            for (var index = 0; index < info.Steps.Count; index++) steps.Children.Add(Line($"{index + 1}. {info.Steps[index]}", 2));
            guide.Children.Add(steps);
            if (info.Note.Length > 0) guide.Children.Add(Line(info.Note, 4));
            var signup = Pill(info.SignupLabel + " ↗");
            signup.HorizontalAlignment = HorizontalAlignment.Left; signup.Margin = new Thickness(0, 8, 0, 4);
            signup.ToolTip = info.SignupUrl;
            signup.Click += (_, _) => Open(info.SignupUrl);
            guide.Children.Add(signup);
            var current = saved?.Provider == info.Id ? saved : null;
            foreach (var field in info.Fields)
            {
                var label = Line(field.Label + (field.Optional ? "（可选）" : ""), 8);
                fieldsPanel.Children.Add(label);
                var value = current?.Value(field.Id) is { Length: > 0 } existing ? existing : field.Default;
                Control input = field.Secret
                    ? new PasswordBox { Password = value, Height = 36, Padding = new Thickness(9, 6, 9, 6), Margin = new Thickness(0, 4, 0, 0), MaxLength = 400 }
                    : new TextBox { Text = value, Height = 36, Padding = new Thickness(9, 6, 9, 6), Margin = new Thickness(0, 4, 0, 0), MaxLength = 400 };
                input.ToolTip = field.Placeholder;
                input.Width = 520; input.HorizontalAlignment = HorizontalAlignment.Left;
                inputs[field.Id] = input;
                fieldsPanel.Children.Add(input);
                fieldsPanel.Children.Add(Line(field.Placeholder, 2));
            }
        }
        provider.SelectionChanged += (_, _) => RenderProvider();
        RenderProvider();

        CancellationTokenSource? testing = null;
        test.Click += async (_, _) =>
        {
            if (Draft() is not { } config) return;
            if (!config.IsUsable) { onlineStatus.Text = "请先填写必填项。"; return; }
            testing?.Cancel(); testing = new CancellationTokenSource();
            var token = testing.Token;
            test.IsEnabled = false; onlineStatus.Text = "正在测试…";
            try { onlineStatus.Text = "✓ 连接成功。测试译文：" + await host.Client.TestAsync(config, token); }
            catch (TranslationException error) { if (!token.IsCancellationRequested) onlineStatus.Text = "✗ " + error.Message; }
            catch (OperationCanceledException) { }
            finally { test.IsEnabled = true; }
        };
        save.Click += (_, _) =>
        {
            var config = Draft();
            if (config != null && !config.IsUsable) { onlineStatus.Text = "请先填写必填项。"; return; }
            try
            {
                host.Store.Save(config);
                saved = host.Store.Current;
                onlineStatus.Text = config == null ? "已关闭在线翻译，之后只使用" + TranslationProviderCatalog.OfflineName + "。"
                    : "✓ 已保存。之后的翻译会优先使用" + TranslationProviderCatalog.DisplayName(config.Provider) + "。";
            }
            catch (Exception error) when (error is System.IO.IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException)
            { onlineStatus.Text = "暂时无法保存，请检查本机目录权限。"; }
        };
        dialog.Closed += (_, _) => testing?.Cancel();
        dialog.RegisterName("TranslationProvider", provider);
        return panel;
    }
}
