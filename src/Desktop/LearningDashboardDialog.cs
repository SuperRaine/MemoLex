using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using MemoLex.Core;

namespace MemoLex.Desktop;

/// <summary>
/// Full-featured visual 「学习统计看板」 aggregating all local &amp; synced learning modules:
/// lookup history, 14-day multi-series activity chart, circular accuracy/completion donut rings,
/// mistake-book category &amp; severity breakdown, look-alike mastery overview, saved sentences &amp; quiz,
/// spelling patterns, custom mnemonics, root/affix quiz, and stubborn flashcard mastery.
/// </summary>
internal static class LearningDashboardDialog
{
    internal static Window Build(
        Window owner,
        Preferences preferences,
        LearningStatsSnapshot stats,
        Action<string> lookupWord,
        Action? openMistakeBook = null,
        Action? openMyConfusions = null,
        Action? openSentences = null)
    {
        var dialog = InputDialog.Shell(owner, "学习统计看板", out _);
        dialog.Width = 840;
        dialog.Height = Math.Min(740, Math.Max(560, SystemParameters.WorkArea.Height - 50));
        dialog.MinWidth = 680;
        dialog.MinHeight = 520;
        dialog.SizeToContent = SizeToContent.Manual;
        dialog.ResizeMode = ResizeMode.CanResize;

        var pillStyle = Application.Current?.TryFindResource("PillButton") as Style;
        var host = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        var body = new StackPanel { Margin = new Thickness(22, 16, 22, 22) };
        host.Content = body;
        InputDialog.SetBody(dialog, host);

        void RenderContent()
        {
            body.Children.Clear();
            var isDark = ThemeManager.IsDark;

            // 0. Header + Quick jumps
            var headerDock = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
            var quickBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(quickBtns, Dock.Right);

            void AddJump(string label, Action? action)
            {
                if (action == null) return;
                var b = new Button { Content = label, FontSize = 11.5, Padding = new Thickness(10, 5, 10, 5), Margin = new Thickness(6, 0, 0, 0) };
                if (pillStyle != null) b.Style = pillStyle;
                b.Click += (_, _) => { dialog.Close(); owner.Dispatcher.BeginInvoke(action); };
                quickBtns.Children.Add(b);
            }
            AddJump("错题本", openMistakeBook);
            AddJump("我的形近词", openMyConfusions);
            AddJump("我的例句", openSentences);
            headerDock.Children.Add(quickBtns);

            var titleStack = new StackPanel();
            var title = new TextBlock { Text = "学习统计看板", FontSize = 22, FontWeight = FontWeights.Bold };
            title.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
            var sub = InputDialog.Text("汇总查词、错题本、我的形近词、例句自测、拼写易错、助记与卡片自测等全部学习数据。");
            sub.FontSize = 12;
            sub.Margin = new Thickness(0, 3, 0, 0);
            titleStack.Children.Add(title);
            titleStack.Children.Add(sub);
            headerDock.Children.Add(titleStack);
            body.Children.Add(headerDock);

            // Exam countdown banner (top highlight if enabled)
            if (preferences.ShowExamCountdown && preferences.ExamDate is { } examDate)
            {
                var daysLeft = Math.Max(0, (examDate.Date - DateTime.Today).Days);
                var examCard = new Border
                {
                    CornerRadius = new CornerRadius(10),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(14, 9, 14, 9),
                    Margin = new Thickness(0, 0, 0, 12),
                    Background = ThemeManager.Res("WarnBgBrush", "#FFF7E6", "#332614"),
                    BorderBrush = ThemeManager.Res("WarnBorderBrush", "#F4CF86", "#6E4F1D")
                };
                var examRow = new DockPanel();
                var daysBadge = new TextBlock
                {
                    Text = $"还剩 {daysLeft} 天",
                    FontSize = 13.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = ThemeManager.Res("WarnFgBrush", "#9A5207", "#F8C76A"),
                    VerticalAlignment = VerticalAlignment.Center
                };
                DockPanel.SetDock(daysBadge, Dock.Right);
                examRow.Children.Add(daysBadge);
                examRow.Children.Add(new TextBlock
                {
                    Text = $"目标考试：{preferences.ExamName}（{examDate:yyyy-MM-dd}）",
                    FontSize = 12.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = ThemeManager.Res("WarnFgBrush", "#9A5207", "#F8C76A"),
                    VerticalAlignment = VerticalAlignment.Center
                });
                examCard.Child = examRow;
                body.Children.Add(examCard);
            }

            // 1. 6 KPI Overview Cards (2 rows x 3 cols)
            var kpiGrid = new UniformGrid { Columns = 3, Margin = new Thickness(-4, 0, -4, 12) };
            void AddKpi(string label, string value, string hint, string accentHex, Action? onClick = null)
            {
                var card = new Border
                {
                    CornerRadius = new CornerRadius(11),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(13, 10, 13, 10),
                    Margin = new Thickness(4)
                };
                card.SetResourceReference(Border.BackgroundProperty, "CardSoftBrush");
                card.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
                var stack = new StackPanel();
                var lbl = new TextBlock { Text = label, FontSize = 11, FontWeight = FontWeights.SemiBold };
                lbl.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                var val = new TextBlock { Text = value, FontSize = 22, FontWeight = FontWeights.Bold, Foreground = ThemeManager.Hex(accentHex), Margin = new Thickness(0, 2, 0, 2) };
                var ht = new TextBlock { Text = hint, FontSize = 10.5, TextTrimming = TextTrimming.CharacterEllipsis };
                ht.SetResourceReference(TextBlock.ForegroundProperty, "SubtleBrush");
                stack.Children.Add(lbl);
                stack.Children.Add(val);
                stack.Children.Add(ht);
                card.Child = stack;
                if (onClick != null)
                {
                    card.Cursor = Cursors.Hand;
                    UiMotion.HoverOutline(card);
                    card.MouseLeftButtonUp += (_, _) => { dialog.Close(); owner.Dispatcher.BeginInvoke(onClick); };
                }
                kpiGrid.Children.Add(card);
            }

            AddKpi("连续活跃", $"{stats.ActiveStreakDays} 天", $"今日活跃 {stats.TodayTotalActions} 项 · 查词 {stats.TodayLookups}", "#0EA5E9");
            AddKpi("累计查词", $"{stats.TotalLookups:N0}", $"共 {stats.UniqueWordsLookedUp} 词 · 反复查 {stats.RepeatedWordsCount} 词", "#14B8A6");
            AddKpi("错题本待巩固", $"{stats.Mistakes.TotalPending}", $"今日已复习 {stats.Mistakes.ReviewedToday} · 待复习 {stats.Mistakes.DueToday}", "#F43F5E", openMistakeBook);
            AddKpi("我的形近词", $"{stats.Confusions.TotalGroups} 组", $"共 {stats.Confusions.TotalUniqueWords} 词 · 已掌握 {stats.Confusions.MasteredGroups} 组", "#F59E0B", openMyConfusions);
            AddKpi("收藏例句", $"{stats.Sentences.TotalCount} 条", $"云端 {stats.Sentences.CloudCount} · 本机 {stats.Sentences.LocalCount} · 覆盖 {stats.Sentences.DistinctWords} 词", "#10B981", openSentences);
            AddKpi("助记与拼写易错", $"{stats.Mnemonics.SavedNoteCount} / {stats.SpellingPatterns.ActivePatterns}", $"个人助记 {stats.Mnemonics.SavedNoteCount} 条 · 拼写易错 {stats.SpellingPatterns.ActivePatterns} 词", "#8B5CF6");
            body.Children.Add(kpiGrid);

            Border MakeSectionCard(string heading, string? rightBadge, UIElement content)
            {
                var card = new Border
                {
                    CornerRadius = new CornerRadius(12),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(15, 13, 15, 13),
                    Margin = new Thickness(0, 0, 0, 12)
                };
                card.SetResourceReference(Border.BackgroundProperty, "CardAltBrush");
                card.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
                var stack = new StackPanel();
                var top = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
                if (!string.IsNullOrEmpty(rightBadge))
                {
                    var rb = new TextBlock { Text = rightBadge, FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
                    rb.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                    DockPanel.SetDock(rb, Dock.Right);
                    top.Children.Add(rb);
                }
                var h = new TextBlock { Text = heading, FontSize = 13.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
                h.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
                top.Children.Add(h);
                stack.Children.Add(top);
                stack.Children.Add(content);
                card.Child = stack;
                return card;
            }

            // 2. 14-day multi-series stacked activity bar chart
            var activityStack = new StackPanel();
            var legendWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
            void AddLegendDot(string label, string hex)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 14, 2), VerticalAlignment = VerticalAlignment.Center };
                row.Children.Add(new Border { Width = 9, Height = 9, CornerRadius = new CornerRadius(3), Background = ThemeManager.Hex(hex), Margin = new Thickness(0, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center });
                var tb = new TextBlock { Text = label, FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
                tb.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                row.Children.Add(tb);
                legendWrap.Children.Add(row);
            }
            AddLegendDot("查词", "#0EA5E9");
            AddLegendDot("错题复习", "#F43F5E");
            AddLegendDot("形近抽测", "#F59E0B");
            AddLegendDot("例句学习", "#10B981");
            activityStack.Children.Add(legendWrap);

            var maxDaily = Math.Max(1, stats.DailyActivity14.Max(d => d.Total));
            var barsGrid = new Grid { Height = 122 };
            for (var i = 0; i < stats.DailyActivity14.Length; i++)
                barsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            for (var i = 0; i < stats.DailyActivity14.Length; i++)
            {
                var pt = stats.DailyActivity14[i];
                var colStack = new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Bottom,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    ToolTip = $"{pt.DateKey}（共 {pt.Total} 项）\n查词 {pt.Lookups} · 错题复习 {pt.MistakeReviews} · 形近抽测 {pt.ConfusionTests} · 例句 {pt.SentenceActivity}"
                };
                var numTb = new TextBlock
                {
                    Text = pt.Total > 0 ? pt.Total.ToString() : "",
                    FontSize = 9.5,
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Height = 14,
                    Margin = new Thickness(0, 0, 0, 3)
                };
                numTb.SetResourceReference(TextBlock.ForegroundProperty, pt.IsToday ? "AccentDeepBrush" : "MutedBrush");
                colStack.Children.Add(numTb);

                const double MaxBarHeight = 76.0;
                if (pt.Total == 0)
                {
                    var emptyBar = new Border
                    {
                        Width = 18,
                        Height = 4,
                        CornerRadius = new CornerRadius(2),
                        Background = ThemeManager.Res("BorderBrush", "#D9E8F4", "#2C4052")
                    };
                    colStack.Children.Add(emptyBar);
                }
                else
                {
                    var totalH = Math.Max(10.0, MaxBarHeight * pt.Total / maxDaily);
                    var segs = new (int Count, string Hex)[]
                    {
                        (pt.SentenceActivity, "#10B981"),
                        (pt.ConfusionTests, "#F59E0B"),
                        (pt.MistakeReviews, "#F43F5E"),
                        (pt.Lookups, "#0EA5E9")
                    }.Where(s => s.Count > 0).ToArray();

                    var stackHost = new Border
                    {
                        Width = 18,
                        Height = totalH,
                        CornerRadius = new CornerRadius(4, 4, 2, 2),
                        ClipToBounds = true
                    };
                    var segGrid = new Grid();
                    for (var s = 0; s < segs.Length; s++)
                        segGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(segs[s].Count, GridUnitType.Star) });
                    for (var s = 0; s < segs.Length; s++)
                    {
                        var r = new Rectangle { Fill = ThemeManager.Hex(segs[s].Hex) };
                        Grid.SetRow(r, s);
                        segGrid.Children.Add(r);
                    }
                    stackHost.Child = segGrid;
                    colStack.Children.Add(stackHost);
                }

                var dayLbl = new TextBlock
                {
                    Text = pt.IsToday ? "今天" : (i % 2 == 1 ? pt.Label : ""),
                    FontSize = 9.5,
                    FontWeight = pt.IsToday ? FontWeights.Bold : FontWeights.Normal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 5, 0, 0),
                    Height = 14
                };
                dayLbl.SetResourceReference(TextBlock.ForegroundProperty, pt.IsToday ? "InkStrongBrush" : "MutedBrush");
                colStack.Children.Add(dayLbl);

                Grid.SetColumn(colStack, i);
                barsGrid.Children.Add(colStack);
            }
            activityStack.Children.Add(barsGrid);
            var sum14 = stats.DailyActivity14.Sum(d => d.Total);
            body.Children.Add(MakeSectionCard("近 14 天综合学习趋势", $"近 14 天累计 {sum14} 项 · 近 7 天查词 {stats.WeekLookups}", activityStack));

            // 3. 3 Circular Donut Ring Gauges (Accuracy & Today Completion)
            UIElement BuildDonutGauge(string gaugeTitle, int? percent, string centerSub, string detailLine, string ringHex)
            {
                const double Size = 86;
                const double Stroke = 9;
                var radius = (Size - Stroke) / 2.0;
                var cx = Size / 2.0;
                var cy = Size / 2.0;

                var canvas = new Canvas { Width = Size, Height = Size };
                var track = new Ellipse
                {
                    Width = Size - Stroke,
                    Height = Size - Stroke,
                    Stroke = ThemeManager.Res("BorderBrush", "#DDE9F4", "#2B3F52"),
                    StrokeThickness = Stroke
                };
                Canvas.SetLeft(track, Stroke / 2.0);
                Canvas.SetTop(track, Stroke / 2.0);
                canvas.Children.Add(track);

                var pct = Math.Clamp(percent ?? 0, 0, 100);
                if (pct >= 100)
                {
                    var full = new Ellipse
                    {
                        Width = Size - Stroke,
                        Height = Size - Stroke,
                        Stroke = ThemeManager.Hex(ringHex),
                        StrokeThickness = Stroke
                    };
                    Canvas.SetLeft(full, Stroke / 2.0);
                    Canvas.SetTop(full, Stroke / 2.0);
                    canvas.Children.Add(full);
                }
                else if (pct > 0)
                {
                    var angle = pct / 100.0 * 360.0;
                    var rad = (angle - 90.0) * Math.PI / 180.0;
                    var start = new Point(cx, cy - radius);
                    var end = new Point(cx + radius * Math.Cos(rad), cy + radius * Math.Sin(rad));
                    var fig = new PathFigure { StartPoint = start, IsClosed = false };
                    fig.Segments.Add(new ArcSegment
                    {
                        Point = end,
                        Size = new Size(radius, radius),
                        IsLargeArc = angle > 180.0,
                        SweepDirection = SweepDirection.Clockwise
                    });
                    var geom = new PathGeometry();
                    geom.Figures.Add(fig);
                    canvas.Children.Add(new Path
                    {
                        Data = geom,
                        Stroke = ThemeManager.Hex(ringHex),
                        StrokeThickness = Stroke,
                        StrokeStartLineCap = PenLineCap.Round,
                        StrokeEndLineCap = PenLineCap.Round
                    });
                }

                var centerOverlay = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
                var pctText = new TextBlock
                {
                    Text = percent.HasValue ? $"{pct}%" : "—",
                    FontSize = 17,
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Foreground = percent.HasValue ? ThemeManager.Hex(ringHex) : ThemeManager.Res("MutedBrush", "#64748B", "#94A3B8")
                };
                var subText = new TextBlock { Text = centerSub, FontSize = 9.5, HorizontalAlignment = HorizontalAlignment.Center };
                subText.SetResourceReference(TextBlock.ForegroundProperty, "SubtleBrush");
                centerOverlay.Children.Add(pctText);
                centerOverlay.Children.Add(subText);

                var ringGrid = new Grid { Width = Size, Height = Size, Margin = new Thickness(0, 0, 12, 0) };
                ringGrid.Children.Add(canvas);
                ringGrid.Children.Add(centerOverlay);

                var infoStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                var tTb = new TextBlock { Text = gaugeTitle, FontSize = 12.5, FontWeight = FontWeights.SemiBold };
                tTb.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
                var dTb = new TextBlock { Text = detailLine, FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
                dTb.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                infoStack.Children.Add(tTb);
                infoStack.Children.Add(dTb);

                var row = new DockPanel();
                DockPanel.SetDock(ringGrid, Dock.Left);
                row.Children.Add(ringGrid);
                row.Children.Add(infoStack);

                var box = new Border
                {
                    Child = row,
                    CornerRadius = new CornerRadius(11),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(12, 10, 12, 10),
                    Margin = new Thickness(4)
                };
                box.SetResourceReference(Border.BackgroundProperty, "CardSoftBrush");
                box.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
                return box;
            }

            var gaugeGrid = new UniformGrid { Columns = 3, Margin = new Thickness(-4, 0, -4, 12) };
            gaugeGrid.Children.Add(BuildDonutGauge(
                "形近词抽测正确率",
                stats.Confusions.AccuracyPercent,
                stats.Confusions.AccuracyPercent.HasValue ? "正确率" : "暂无记录",
                stats.Confusions.TotalRight + stats.Confusions.TotalWrong > 0
                    ? $"累计答对 {stats.Confusions.TotalRight} · 答错 {stats.Confusions.TotalWrong}\n已掌握 {stats.Confusions.MasteredGroups} / {stats.Confusions.TotalGroups} 组"
                    : "在「我的形近词」发起抽测后自动统计",
                "#F59E0B"));
            gaugeGrid.Children.Add(BuildDonutGauge(
                "错题本复习正确率",
                stats.Mistakes.AccuracyPercent,
                stats.Mistakes.AccuracyPercent.HasValue ? "正确率" : "暂无记录",
                stats.Mistakes.TotalRight + stats.Mistakes.TotalWrong > 0
                    ? $"累计答对 {stats.Mistakes.TotalRight} · 答错 {stats.Mistakes.TotalWrong}\n当前待巩固 {stats.Mistakes.TotalPending} 项"
                    : "在「错题本」复习后自动统计",
                "#0EA5E9"));
            gaugeGrid.Children.Add(BuildDonutGauge(
                "今日巩固完成度",
                stats.TodayProgress.TotalQueueToday > 0 ? stats.TodayProgress.CompletionPercent : (stats.TodayTotalActions > 0 ? 100 : null),
                "今日进度",
                stats.TodayProgress.TotalQueueToday > 0
                    ? $"今日已测 {stats.TodayProgress.CompletedToday} / {stats.TodayProgress.TotalQueueToday}\n（错题 {stats.Mistakes.ReviewedToday} + 形近词 {stats.Confusions.TestedToday}）"
                    : "当前暂无待复习错题与形近词",
                "#10B981"));
            body.Children.Add(gaugeGrid);

            // Helper: Segmented horizontal distribution bar + color legend
            UIElement BuildSegmentedDistribution(StatBucketItem[] items, string emptyMessage)
            {
                var stack = new StackPanel();
                var total = items.Sum(x => x.Count);
                if (total == 0)
                {
                    var emp = InputDialog.Text(emptyMessage);
                    emp.FontSize = 11.5;
                    stack.Children.Add(emp);
                    return stack;
                }

                var barHost = new Border
                {
                    Height = 14,
                    CornerRadius = new CornerRadius(7),
                    ClipToBounds = true,
                    Margin = new Thickness(0, 0, 0, 8),
                    Background = ThemeManager.Res("SurfaceBrush", "#EDF4FA", "#1B2B39")
                };
                var barGrid = new Grid();
                var nonZero = items.Where(x => x.Count > 0).ToArray();
                for (var i = 0; i < nonZero.Length; i++)
                    barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(nonZero[i].Count, GridUnitType.Star) });
                for (var i = 0; i < nonZero.Length; i++)
                {
                    var seg = nonZero[i];
                    var pct = (int)Math.Round(100.0 * seg.Count / total);
                    var rect = new Border
                    {
                        Background = ThemeManager.Hex(seg.ColorHex),
                        Margin = new Thickness(i == 0 ? 0 : 1, 0, 0, 0),
                        ToolTip = $"{seg.Label}：{seg.Count}（{pct}%）"
                    };
                    Grid.SetColumn(rect, i);
                    barGrid.Children.Add(rect);
                }
                barHost.Child = barGrid;
                stack.Children.Add(barHost);

                var legend = new WrapPanel();
                foreach (var item in items)
                {
                    var cell = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 11, 2), VerticalAlignment = VerticalAlignment.Center };
                    cell.Children.Add(new Border
                    {
                        Width = 8,
                        Height = 8,
                        CornerRadius = new CornerRadius(4),
                        Background = ThemeManager.Hex(item.ColorHex),
                        Opacity = item.Count > 0 ? 1.0 : 0.35,
                        Margin = new Thickness(0, 0, 4, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    });
                    var txt = new TextBlock { Text = $"{item.Label} {item.Count}", FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
                    txt.SetResourceReference(TextBlock.ForegroundProperty, item.Count > 0 ? "InkBrush" : "SubtleBrush");
                    cell.Children.Add(txt);
                    legend.Children.Add(cell);
                }
                stack.Children.Add(legend);
                return stack;
            }

            // Helper: Horizontal category bars
            UIElement BuildHorizontalBars(StatBucketItem[] items, int total)
            {
                var stack = new StackPanel();
                var maxC = Math.Max(1, items.Max(i => i.Count));
                foreach (var item in items)
                {
                    var row = new Grid { Margin = new Thickness(0, 0, 0, 6) };
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(66) });
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(54) });

                    var lbl = new TextBlock { Text = item.Label, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center };
                    lbl.SetResourceReference(TextBlock.ForegroundProperty, "InkBrush");
                    Grid.SetColumn(lbl, 0);
                    row.Children.Add(lbl);

                    var track = new Border
                    {
                        Height = 9,
                        CornerRadius = new CornerRadius(4.5),
                        Background = ThemeManager.Res("SurfaceBrush", "#E9F1F8", "#1B2A38"),
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(4, 0, 8, 0)
                    };
                    if (item.Count > 0)
                    {
                        var fillGrid = new Grid();
                        fillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(item.Count, GridUnitType.Star) });
                        var rem = Math.Max(0, maxC - item.Count);
                        if (rem > 0) fillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(rem, GridUnitType.Star) });
                        var fill = new Border { Background = ThemeManager.Hex(item.ColorHex), CornerRadius = new CornerRadius(4.5) };
                        Grid.SetColumn(fill, 0);
                        fillGrid.Children.Add(fill);
                        track.Child = fillGrid;
                    }
                    Grid.SetColumn(track, 1);
                    row.Children.Add(track);

                    var pct = total > 0 ? (int)Math.Round(100.0 * item.Count / total) : 0;
                    var valTb = new TextBlock
                    {
                        Text = total > 0 ? $"{item.Count} ({pct}%)" : "0",
                        FontSize = 10.5,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    valTb.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                    Grid.SetColumn(valTb, 2);
                    row.Children.Add(valTb);

                    stack.Children.Add(row);
                }
                return stack;
            }

            // 4. Two-column Deep Analytics: Mistake Book & My Confusions
            var deepGrid = new Grid { Margin = new Thickness(0, 0, 0, 0) };
            deepGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            deepGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            deepGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left: Mistake Book
            var mistakeContent = new StackPanel();
            var mSub1 = new TextBlock { Text = "错题来源分布", FontSize = 11.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6) };
            mSub1.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
            mistakeContent.Children.Add(mSub1);
            mistakeContent.Children.Add(BuildHorizontalBars(stats.Mistakes.Categories, stats.Mistakes.TotalPending));

            var mSub2 = new TextBlock { Text = "掌握难度分布", FontSize = 11.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 6) };
            mSub2.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
            mistakeContent.Children.Add(mSub2);
            mistakeContent.Children.Add(BuildSegmentedDistribution(stats.Mistakes.Tiers, "错题本暂无待巩固记录，继续保持！"));

            if (stats.Mistakes.TopWeakWords.Length > 0)
            {
                var mSub3 = new TextBlock { Text = "优先攻克薄弱词（点击查词）", FontSize = 11.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 9, 0, 5) };
                mSub3.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                mistakeContent.Children.Add(mSub3);
                var weakWrap = new WrapPanel();
                foreach (var w in stats.Mistakes.TopWeakWords)
                {
                    var captured = w.Word;
                    var btn = new Button
                    {
                        Content = $"{w.Word} · {w.LevelLabel}",
                        FontSize = 11,
                        Padding = new Thickness(8, 3, 8, 3),
                        Margin = new Thickness(0, 0, 6, 5),
                        ToolTip = $"来源：{w.CategoryLabel} · 错 {w.WrongCount} / 对 {w.RightCount}（点击查词）"
                    };
                    if (pillStyle != null) btn.Style = pillStyle;
                    btn.Click += (_, _) => { dialog.Close(); lookupWord(captured); };
                    weakWrap.Children.Add(btn);
                }
                mistakeContent.Children.Add(weakWrap);
            }
            var mistakeCard = MakeSectionCard("错题本分布", $"待巩固 {stats.Mistakes.TotalPending} · 今日已复习 {stats.Mistakes.ReviewedToday}", mistakeContent);
            Grid.SetColumn(mistakeCard, 0);
            deepGrid.Children.Add(mistakeCard);

            // Right: My Confusions
            var confContent = new StackPanel();
            var cSub1 = new TextBlock { Text = "7 档掌握状态占比", FontSize = 11.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6) };
            cSub1.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
            confContent.Children.Add(cSub1);
            confContent.Children.Add(BuildSegmentedDistribution(stats.Confusions.Tiers, "尚未收藏形近词，可在查词页或「我的形近词」添加。"));

            var confMetrics = new UniformGrid { Columns = 2, Margin = new Thickness(-3, 10, -3, 0) };
            void AddMiniStat(string k, string v)
            {
                var b = new Border
                {
                    CornerRadius = new CornerRadius(8),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(9, 7, 9, 7),
                    Margin = new Thickness(3)
                };
                b.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
                b.SetResourceReference(Border.BorderBrushProperty, "RuleBrush");
                var s = new StackPanel();
                var kl = new TextBlock { Text = k, FontSize = 10.5 };
                kl.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                var vl = new TextBlock { Text = v, FontSize = 13.5, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 2, 0, 0) };
                vl.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
                s.Children.Add(kl);
                s.Children.Add(vl);
                b.Child = s;
                confMetrics.Children.Add(b);
            }
            AddMiniStat("形近词组 / 多词组", $"{stats.Confusions.TotalGroups} 组（多词 {stats.Confusions.MultiWordGroups}）");
            AddMiniStat("覆盖单词总数", $"{stats.Confusions.TotalUniqueWords} 词");
            AddMiniStat("今日已测 / 待测", $"{stats.Confusions.TestedToday} / {stats.Confusions.DueToday}");
            AddMiniStat("已掌握词组", $"{stats.Confusions.MasteredGroups} 组");
            confContent.Children.Add(confMetrics);

            var confCard = MakeSectionCard("我的形近词掌握全景", $"共 {stats.Confusions.TotalGroups} 组 · {stats.Confusions.TotalUniqueWords} 词", confContent);
            Grid.SetColumn(confCard, 2);
            deepGrid.Children.Add(confCard);
            body.Children.Add(deepGrid);

            // 5. 4-Module Visual Progress Grid (Sentences / Spelling Patterns / Root-Affix & Mnemonics / Stubborn Cards)
            var moduleGrid = new UniformGrid { Columns = 2, Margin = new Thickness(-4, 0, -4, 12) };
            Border BuildModuleCard(string mTitle, string primaryValue, string subInfo, double? ratio, string barHex, UIElement? extra = null)
            {
                var stack = new StackPanel();
                var top = new DockPanel();
                var valTb = new TextBlock { Text = primaryValue, FontSize = 13, FontWeight = FontWeights.Bold, Foreground = ThemeManager.Hex(barHex), VerticalAlignment = VerticalAlignment.Center };
                DockPanel.SetDock(valTb, Dock.Right);
                top.Children.Add(valTb);
                var titleTb = new TextBlock { Text = mTitle, FontSize = 12.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
                titleTb.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
                top.Children.Add(titleTb);
                stack.Children.Add(top);

                var infoTb = new TextBlock { Text = subInfo, FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 6) };
                infoTb.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                stack.Children.Add(infoTb);

                if (ratio.HasValue)
                {
                    var pct = Math.Clamp(ratio.Value, 0.0, 1.0);
                    var track = new Border
                    {
                        Height = 8,
                        CornerRadius = new CornerRadius(4),
                        Background = ThemeManager.Res("SurfaceBrush", "#E9F1F8", "#1B2A38"),
                        Margin = new Thickness(0, 0, 0, extra != null ? 7 : 0)
                    };
                    if (pct > 0)
                    {
                        var fillGrid = new Grid();
                        fillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(pct, GridUnitType.Star) });
                        if (pct < 1.0) fillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0 - pct, GridUnitType.Star) });
                        var fill = new Border { Background = ThemeManager.Hex(barHex), CornerRadius = new CornerRadius(4) };
                        Grid.SetColumn(fill, 0);
                        fillGrid.Children.Add(fill);
                        track.Child = fillGrid;
                    }
                    stack.Children.Add(track);
                }
                if (extra != null) stack.Children.Add(extra);

                var card = new Border
                {
                    Child = stack,
                    CornerRadius = new CornerRadius(11),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(13, 10, 13, 10),
                    Margin = new Thickness(4)
                };
                card.SetResourceReference(Border.BackgroundProperty, "CardAltBrush");
                card.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
                return card;
            }

            // 5.1 Context Sentences & Quiz
            var sentRatio = stats.Sentences.QuizTotal > 0 ? (double)stats.Sentences.QuizCompleted / stats.Sentences.QuizTotal : (stats.Sentences.TotalCount > 0 ? 1.0 : 0.0);
            var sentSub = stats.Sentences.QuizTotal > 0
                ? $"云端 {stats.Sentences.CloudCount} · 本机 {stats.Sentences.LocalCount} · 复习 {stats.Sentences.TotalReviews} 次\n例句自测：已完成 {stats.Sentences.QuizCompleted} / {stats.Sentences.QuizTotal}（对 {stats.Sentences.QuizCorrect} · 错 {stats.Sentences.QuizWrong}）"
                : $"云端 {stats.Sentences.CloudCount} · 本机 {stats.Sentences.LocalCount} · 覆盖 {stats.Sentences.DistinctWords} 词 · 复习 {stats.Sentences.TotalReviews} 次";
            moduleGrid.Children.Add(BuildModuleCard("我的例句与自测", $"{stats.Sentences.TotalCount} 条", sentSub, sentRatio, "#10B981"));

            // 5.2 Spelling Patterns
            UIElement? spellingExtra = null;
            if (stats.SpellingPatterns.Kinds.Length > 0)
            {
                var sw = new WrapPanel();
                foreach (var k in stats.SpellingPatterns.Kinds)
                {
                    var tag = new Border
                    {
                        CornerRadius = new CornerRadius(6),
                        BorderThickness = new Thickness(1),
                        Padding = new Thickness(6, 1.5, 6, 1.5),
                        Margin = new Thickness(0, 0, 5, 4),
                        Background = ThemeManager.Res("SurfaceBrush", "#F8FAFC", "#182430"),
                        BorderBrush = ThemeManager.Hex(k.ColorHex),
                        Child = new TextBlock { Text = $"{k.Label} {k.Count}", FontSize = 10.5, Foreground = ThemeManager.Hex(k.ColorHex), FontWeight = FontWeights.SemiBold }
                    };
                    sw.Children.Add(tag);
                }
                spellingExtra = sw;
            }
            moduleGrid.Children.Add(BuildModuleCard(
                "拼写易错模式",
                $"{stats.SpellingPatterns.ActivePatterns} 词",
                stats.SpellingPatterns.ActivePatterns > 0
                    ? $"累计拼写失误 {stats.SpellingPatterns.TotalSlips} 次，按错因归类如下："
                    : "暂无待巩固的拼写易错模式记录。",
                null,
                "#F43F5E",
                spellingExtra));

            // 5.3 Root/Affix Quiz & Custom Mnemonics
            var rootRatio = stats.Modules.RootQuizTotal > 0 ? (double)stats.Modules.RootQuizCompleted / stats.Modules.RootQuizTotal : 0.0;
            var rootSub = stats.Modules.RootQuizTotal > 0
                ? $"小测进行中：{stats.Modules.RootQuizCompleted} / {stats.Modules.RootQuizTotal}（答对 {stats.Modules.RootQuizCorrect}）· 手册错题 {stats.Modules.RootMistakeCount}\n个人/云端助记：{stats.Mnemonics.SavedNoteCount} 条（覆盖 {stats.Mnemonics.SavedWordCount} 词）"
                : $"词根词缀手册错题 {stats.Modules.RootMistakeCount} 项\n个人/云端助记：{stats.Mnemonics.SavedNoteCount} 条（覆盖 {stats.Mnemonics.SavedWordCount} 词）";
            moduleGrid.Children.Add(BuildModuleCard("词根词缀与助记", $"{stats.Mnemonics.SavedNoteCount} 助记", rootSub, stats.Modules.RootQuizTotal > 0 ? rootRatio : null, "#8B5CF6"));

            // 5.4 Stubborn Flashcards
            var stubRatio = stats.Modules.StubbornTotal > 0 ? (double)stats.Modules.FlashcardMastered / stats.Modules.StubbornTotal : (stats.Modules.FlashcardMastered > 0 ? 1.0 : 0.0);
            var stubSub = stats.Modules.StubbornTotal > 0
                ? $"卡片自测已掌握 {stats.Modules.FlashcardMastered} / {stats.Modules.StubbornTotal} 个顽固词（{(int)Math.Round(100.0 * Math.Clamp(stubRatio, 0, 1))}%）"
                : (stats.Modules.FlashcardMastered > 0
                    ? $"卡片自测已累计掌握 {stats.Modules.FlashcardMastered} 个单词"
                    : "登录墨墨账号并完成卡片自测后将在此展示进度");
            moduleGrid.Children.Add(BuildModuleCard("顽固词卡片自测", $"{stats.Modules.FlashcardMastered} 已掌握", stubSub, stubRatio, "#0EA5E9"));
            body.Children.Add(moduleGrid);

            // 6. Top Repeated Words (clickable)
            var topContent = new StackPanel();
            if (stats.TopRepeatedWords.Length == 0)
            {
                var empty = InputDialog.Text("暂无重复查询 2 次以上的单词，继续查词积累吧！");
                empty.FontSize = 12;
                topContent.Children.Add(empty);
            }
            else
            {
                var wrap = new WrapPanel();
                foreach (var item in stats.TopRepeatedWords)
                {
                    var captured = item.Word;
                    var btn = new Button
                    {
                        Content = $"{item.Word}  ·  {item.LookupCount} 次",
                        FontSize = 12,
                        Padding = new Thickness(11, 5.5, 11, 5.5),
                        Margin = new Thickness(0, 0, 8, 6),
                        ToolTip = $"点击复习「{item.Word}」（最近查询：{item.DisplayTime}）"
                    };
                    if (pillStyle != null) btn.Style = pillStyle;
                    btn.Click += (_, _) => { dialog.Close(); lookupWord(captured); };
                    wrap.Children.Add(btn);
                }
                topContent.Children.Add(wrap);
            }
            body.Children.Add(MakeSectionCard("最常复查的词", $"反复查词（≥3次）共 {stats.RepeatedWordsCount} 个", topContent));
        }

        void OnThemeChanged(bool _) => dialog.Dispatcher.BeginInvoke(RenderContent);
        ThemeManager.ThemeChanged += OnThemeChanged;
        dialog.Closed += (_, _) => ThemeManager.ThemeChanged -= OnThemeChanged;
        dialog.KeyDown += (_, e) => { if (e.Key == Key.Escape) { dialog.Close(); e.Handled = true; } };

        RenderContent();
        return dialog;
    }
}
