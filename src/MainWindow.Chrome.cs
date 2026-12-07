using System.Net;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using MemoLex.Services;

namespace MemoLex;

public partial class MainWindow
{
    private bool? _compactLayout;
    private bool? _shortLayout;
    private void UpdateResponsiveLayout(Size size)
    {
        var shortWindow = _shortLayout switch
        {
            true => size.Height < 640,
            false => size.Height < 610,
            null => size.Height < 620
        };
        var compact = _compactLayout switch
        {
            true => size.Width < 945,
            false => size.Width < 915,
            null => size.Width < 930
        };
        var shortChanged = _shortLayout != shortWindow;
        var compactChanged = _compactLayout != compact;

        if (shortChanged || compactChanged)
        {
            var sideX = compact ? 15 : 18;
            var sideY = shortWindow ? 7 : 12;
            SidebarLayout.Margin = new Thickness(sideX, sideY, sideX, sideY);
        }

        if (shortChanged)
        {
            _shortLayout = shortWindow;
            SearchHeadingRow.Margin = new Thickness(1, 0, 1, shortWindow ? 4 : 9);
            SearchBox.Height = SearchButton.Height = shortWindow ? 34 : 42;
            SidebarPrimaryToolsGrid.Margin = new Thickness(0, shortWindow ? 5 : 8, 0, 0);
            SidebarPrimaryToolsGrid.Resources["SidebarToolPadding"] = shortWindow ? new Thickness(3, 3.5, 3, 3.5) : new Thickness(3, 6, 3, 6);
            SidebarSecondaryToolsGrid.Margin = new Thickness(0, shortWindow ? 4 : 5, 0, shortWindow ? 2 : 4);
            SidebarSecondaryRowGap.Height = new GridLength(shortWindow ? 4 : 5);
            SidebarSecondaryToolsGrid.Resources["SidebarSecondaryToolPadding"] = shortWindow ? new Thickness(3, 3.5, 3, 3.5) : new Thickness(3, 5.5, 3, 5.5);

            SidebarListsGrid.Margin = new Thickness(0, shortWindow ? 2 : 4, 0, 0);
            SidebarListsGrid.Resources["SidebarItemPadding"] = shortWindow ? new Thickness(9, 3, 9, 3) : new Thickness(10, 6, 10, 6);
            SuggestionPaneRow.MinHeight = HistoryPaneRow.MinHeight = shortWindow ? 50 : 60;
            SidebarSplitterRow.Height = new GridLength(shortWindow ? 12 : 16);
            SuggestionHeaderRow.Height = HistoryHeaderRow.Height = new GridLength(shortWindow ? 20 : 24);
            HistoryButton.Padding = shortWindow ? new Thickness(6, 1, 6, 1) : new Thickness(6, 2, 6, 2);
            HistoryEmptyText.Margin = shortWindow ? new Thickness(10, 6, 10, 6) : new Thickness(10, 10, 10, 10);

            CloudNotepadCard.Margin = new Thickness(0, shortWindow ? 5 : 12, 0, 0);
            CloudNotepadCard.Padding = shortWindow ? new Thickness(10, 7, 10, 7) : new Thickness(13, 12, 13, 12);
            CloudHeaderGrid.Margin = new Thickness(0, 0, 0, shortWindow ? 4 : 9);
            NotepadCombo.Height = shortWindow ? 29 : 34;
            CloudDetailText.Margin = new Thickness(1, shortWindow ? 4 : 7, 0, 0);
            CloudDetailText.TextWrapping = shortWindow ? TextWrapping.NoWrap : TextWrapping.Wrap;
            CloudDetailText.TextTrimming = shortWindow ? TextTrimming.CharacterEllipsis : TextTrimming.None;
            CloudActionsPanel.Margin = new Thickness(0, shortWindow ? 5 : 9, 0, 0);
            EditNotepadButton.Padding = CreateNotepadButton.Padding = shortWindow ? new Thickness(9, 3, 9, 3) : new Thickness(10, 5, 10, 5);
        }

        if (compactChanged)
        {
            _compactLayout = compact;
            SidebarColumn.Width = new GridLength(compact ? 224 : 268);
            BrandColumn.Width = GridLength.Auto;
            BrandTitlePanel.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
            BrandLogo.Margin = new Thickness(0, 0, compact ? 0 : 9, 0);
            BrandGroup.Margin = new Thickness(0, 0, compact ? 6 : 12, 0);
            BrandLogo.Width = BrandLogo.Height = compact ? 28 : 34;
            NavSeparator.Margin = new Thickness(0, 0, compact ? 6 : 12, 0);
            BackButton.Width = ForwardButton.Width = compact ? 28 : 32;
            StubbornLabelText.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
            MinimizeWindowButton.Width = MaximizeButton.Width = CloseWindowButton.Width = compact ? 32 : 40;
            var iconWidth = compact ? 28 : 34;
            var iconMargin = new Thickness(0, 0, compact ? 1 : 2, 0);
            ThemeToggleButton.Width = SettingsButton.Width = PinButton.Width = iconWidth;
            ThemeToggleButton.Margin = iconMargin;
            SettingsButton.Margin = new Thickness(0, 0, compact ? 1 : 3, 0);
            PinButton.Margin = new Thickness(0, 0, compact ? 3 : 6, 0);
            WindowControlsSeparator.Margin = new Thickness(0, 0, compact ? 3 : 6, 0);
            AccountButton.Margin = new Thickness(0, 0, compact ? 4 : 5, 0);
            AccountButton.Padding = compact ? new Thickness(9, 5, 9, 5) : new Thickness(11, 6, 11, 6);
            AccountButton.MaxWidth = 152;
            CloudStatusText.MaxWidth = 104;
            ExamCountdownBadge.Margin = new Thickness(0, 0, compact ? 5 : 10, 0);
            ExamCountdownBadge.Padding = compact ? new Thickness(8, 3.5, 8, 3.5) : new Thickness(10, 4, 10, 4);
            ExamCountdownText.MaxWidth = compact ? 92 : 200;
            HeaderCenterGrid.Margin = compact ? new Thickness(6, 0, 6, 0) : new Thickness(10, 0, 10, 0);
            UpdateExamCountdown();
            MainContentGrid.Margin = compact ? new Thickness(12, 11, 12, 10) : new Thickness(18, 14, 18, 12);
            WordCard.Padding = compact ? new Thickness(16, 14, 16, 14) : new Thickness(24, 18, 24, 18);
            WordText.FontSize = compact ? 29 : 34;
            WordActions.Orientation = compact ? System.Windows.Controls.Orientation.Vertical : System.Windows.Controls.Orientation.Horizontal;
            AddTodayButton.Margin = compact ? new Thickness(0, 5, 0, 0) : new Thickness(7, 0, 0, 0);
            AddTodayButton.Padding = compact ? new Thickness(10, 5, 10, 5) : new Thickness(12, 7, 12, 7);
        }
    }
    private void MinimizeButton_Click(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);
    private void MaximizeButton_Click(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this);
        else SystemCommands.MaximizeWindow(this);
    }
    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
    private void UpdateWindowChrome()
    {
        var maximized = WindowState == WindowState.Maximized;
        MaximizeGlyph.Text = maximized ? "\uE923" : "\uE922";
        MaximizeButton.ToolTip = maximized ? "还原" : "最大化";
        RootFrame.CornerRadius = new CornerRadius(maximized ? 0 : 8);
    }
    private void UpdatePinAppearance()
    {
        PinButton.Background = Topmost ? Themed("#E2F5FF") : Brushes.Transparent;
        PinButton.Foreground = Topmost ? Themed("#087FAF") : Themed("#6F8498");
        PinButton.ToolTip = Topmost ? "取消置顶" : "窗口置顶";
    }
    private void SetAccountStatus(string status)
    {
        var hasToken=_tokens.HasToken;
        if(!hasToken&&_tokens.HasExpiredSession)status=InactiveAccountStatus;
        if(status=="已连接")status=_accountRejected?"登录失效":_accountAuthenticated?"已连接":"连接中";
        var accountName=_tokens.ActiveAccount?.Name;
        CloudStatusText.Text = hasToken&&!string.IsNullOrWhiteSpace(accountName)?accountName:status=="未连接"?"未登录":status;
        CloudStatusText.Foreground = Themed(status == "已连接" ? "#0A7FB3" : status is "登录已失效" or "登录失效" or "连接受限" ? "#B45309" : "#648198");
        AccountStatusDot.Fill = Themed(status == "已连接" ? "#17B877" : status is "登录已失效" or "登录失效" or "连接受限" ? "#F59E0B" : "#94A3B8");
        AccountButton.ToolTip = $"墨墨账号：{accountName??"未选择账号"} · {status}\n点击登录或切换账号";
        System.Windows.Automation.AutomationProperties.SetName(AccountButton,$"墨墨账号：{accountName??"未登录"}，{status}");
    }

    // Native pixel bounds keep a maximized custom window inside the current
    // monitor's work area, including monitors with negative desktop coordinates.
    private bool SetMaximizedBounds(IntPtr handle, IntPtr pointer)
    {
        if (pointer == IntPtr.Zero) return false;
        var monitor = MonitorFromWindow(handle, 2);
        if (monitor == IntPtr.Zero) return false;
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfo(monitor, ref info)) return false;
        var limits = Marshal.PtrToStructure<MinMaxInfo>(pointer);
        var dpi=GetDpiForWindow(handle)/96d;
        if(dpi<=0)dpi=1;
        limits.MinTrackSize=new NativePoint {X=(int)Math.Ceiling(MinWidth*dpi),Y=(int)Math.Ceiling(MinHeight*dpi)};
        limits.MaxPosition = new NativePoint { X = info.Work.Left - info.Monitor.Left, Y = info.Work.Top - info.Monitor.Top };
        limits.MaxSize = new NativePoint { X = info.Work.Right - info.Work.Left, Y = info.Work.Bottom - info.Work.Top };
        Marshal.StructureToPtr(limits, pointer, false);
        return true;
    }
    [StructLayout(LayoutKind.Sequential)] private struct NativePoint { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] private struct NativeRect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct MinMaxInfo { public NativePoint Reserved, MaxSize, MaxPosition, MinTrackSize, MaxTrackSize; }
    [StructLayout(LayoutKind.Sequential)] private struct MonitorInfo { public int Size; public NativeRect Monitor, Work; public uint Flags; }
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr handle, uint flags);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr handle);
    [DllImport("user32.dll", CharSet = CharSet.Auto)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
}
