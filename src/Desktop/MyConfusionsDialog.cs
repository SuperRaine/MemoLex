using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using MemoLex.Core;
using MemoLex.Services;

namespace MemoLex.Desktop;

/// <summary>
/// Standalone 「我的形近词」 feature window: manage personal look-alike groups (2–20 words, manual add,
/// quick-pick look-alikes &amp; derivatives, edit, search, filter, inspect diff highlights, jump to 形近区分),
/// browse curated common look-alike groups, and launch interactive look-alike quizzes.
/// </summary>
internal static class MyConfusionsDialog
{
    private enum TabKind { Mine, Common }
    private static readonly (string Key, string Label)[] LevelFilters =
    [
        ("critical", "极易错"),
        ("veryhigh", "高频易错"),
        ("high", "重点易错"),
        ("medium", "待巩固"),
        ("low", "快掌握"),
        ("untested", "未抽测"),
        ("mastered", "已掌握")
    ];

    internal static Window Build(
        Window owner,
        UserConfusionStore store,
        LocalDictionary dictionary,
        RelatedWords? relatedWords,
        Func<string, EnglishAccent, Task> speakWord,
        Action<string> lookupWord,
        Action<string, string> compare,
        Func<Window, IReadOnlyList<UserConfusionPair>, int, Task> startMineQuiz,
        Func<Window, IReadOnlyList<ConfusionGroup>, int, string?, Task> startCommonQuiz,
        Func<Window, ConfusionGroup, Task> startGroupQuiz,
        Func<int> getQuizLimit,
        Action<int> setQuizLimit,
        Func<bool>? getSortNewest = null,
        Action<bool>? setSortNewest = null)
    {
        var sortNewestFirst = getSortNewest?.Invoke() ?? false;
        var dialog = InputDialog.Shell(owner, UserConfusionText.ListTitle, out _);
        dialog.Width = 800;
        dialog.Height = Math.Min(700, Math.Max(540, SystemParameters.WorkArea.Height - 60));
        dialog.MinWidth = 650;
        dialog.MinHeight = 500;
        dialog.SizeToContent = SizeToContent.Manual;
        dialog.ResizeMode = ResizeMode.CanResize;

        var pillStyle = Application.Current?.TryFindResource("PillButton") as Style;
        var accentStyle = Application.Current?.TryFindResource("AccentButton") as Style;

        var root = new Grid { Margin = new Thickness(22, 16, 22, 18) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 0: header
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 1: collapsible add/edit group panel
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 2: tabs + search + filters + quiz limit
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 3: scrollable list
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 4: footer status

        // 0. Header
        var headerDock = new DockPanel { Margin = new Thickness(0, 0, 0, 11) };
        var headerActions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

        var addToggleBtn = new Button
        {
            Content = UserConfusionText.AddPairButton,
            Padding = new Thickness(12, 6, 12, 6),
            FontSize = 12,
            Margin = new Thickness(0, 0, 8, 0),
            ToolTip = "手动创建形近词组，支持快捷选择形近词与派生词入组"
        };
        if (pillStyle != null) addToggleBtn.Style = pillStyle;

        var startQuizBtn = new Button
        {
            Content = UserConfusionText.QuizButton,
            Padding = new Thickness(14, 6, 14, 6),
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            ToolTip = "发起形近词辨析抽测（支持看义选词、看词选义、拼写区分与混合抽测）"
        };
        if (accentStyle != null) startQuizBtn.Style = accentStyle;

        headerActions.Children.Add(addToggleBtn);
        headerActions.Children.Add(startQuizBtn);
        DockPanel.SetDock(headerActions, Dock.Right);
        headerDock.Children.Add(headerActions);

        var titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var titleBlock = new TextBlock { Text = UserConfusionText.ListTitle, FontSize = 21, FontWeight = FontWeights.Bold };
        titleBlock.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
        var summaryText = new TextBlock { FontSize = 12, Margin = new Thickness(0, 3, 0, 0) };
        summaryText.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
        titleStack.Children.Add(titleBlock);
        titleStack.Children.Add(summaryText);
        headerDock.Children.Add(titleStack);
        root.Children.Add(headerDock);

        // 1. Collapsible inline Group Composer / Editor panel (2-20 words + quick-pick look-alikes & derivatives)
        var addPanel = new Border
        {
            CornerRadius = new CornerRadius(11),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(14, 11, 14, 11),
            Margin = new Thickness(0, 0, 0, 11),
            Visibility = Visibility.Collapsed
        };
        addPanel.SetResourceReference(Border.BackgroundProperty, "CardSoftBrush");
        addPanel.SetResourceReference(Border.BorderBrushProperty, "PillBorderBrush");

        var addStack = new StackPanel();
        var addHead = new TextBlock
        {
            Text = "创建形近词组（支持 2–20 个易混词；可从下方快捷选择形近词与派生词入组）",
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 8)
        };
        addHead.SetResourceReference(TextBlock.ForegroundProperty, "AccentDeepBrush");
        addStack.Children.Add(addHead);

        var inputGrid = new Grid();
        inputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        inputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var wordInputBox = new TextBox
        {
            Height = 32,
            FontSize = 13.5,
            VerticalContentAlignment = VerticalAlignment.Center,
            Padding = new Thickness(10, 2, 10, 2)
        };
        var wordInputHint = new TextBlock
        {
            Text = "输入英文单词（支持空格或逗号分隔多个），回车加入本组…",
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 0, 0),
            IsHitTestVisible = false
        };
        wordInputHint.SetResourceReference(TextBlock.ForegroundProperty, "SubtleBrush");
        var wordInputHost = new Grid();
        wordInputHost.Children.Add(wordInputBox);
        wordInputHost.Children.Add(wordInputHint);

        var addBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        var appendWordBtn = new Button { Content = "＋ 入组", FontSize = 12, Padding = new Thickness(10, 5.5, 10, 5.5), Margin = new Thickness(0, 0, 6, 0), ToolTip = "把输入框里的单词加入下方词组" };
        if (pillStyle != null) appendWordBtn.Style = pillStyle;
        var confirmAddBtn = new Button { Content = "确认加入", FontSize = 12, Padding = new Thickness(12, 5.5, 12, 5.5), Margin = new Thickness(0, 0, 6, 0) };
        if (accentStyle != null) confirmAddBtn.Style = accentStyle;
        var cancelAddBtn = new Button { Content = "收起", FontSize = 11.5, Padding = new Thickness(10, 5.5, 10, 5.5) };
        if (pillStyle != null) cancelAddBtn.Style = pillStyle;
        addBtns.Children.Add(appendWordBtn);
        addBtns.Children.Add(confirmAddBtn);
        addBtns.Children.Add(cancelAddBtn);

        Grid.SetColumn(wordInputHost, 0);
        Grid.SetColumn(addBtns, 1);
        inputGrid.Children.Add(wordInputHost);
        inputGrid.Children.Add(addBtns);
        addStack.Children.Add(inputGrid);

        var inputPreviewText = new TextBlock { FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, 5, 0, 0), Visibility = Visibility.Collapsed };
        inputPreviewText.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
        addStack.Children.Add(inputPreviewText);

        var draftChipsWrap = new WrapPanel { Margin = new Thickness(0, 7, 0, 0), Visibility = Visibility.Collapsed };
        addStack.Children.Add(draftChipsWrap);

        var quickPickBox = new Border
        {
            CornerRadius = new CornerRadius(9),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(10, 7, 10, 7),
            Margin = new Thickness(0, 8, 0, 0),
            Visibility = Visibility.Collapsed
        };
        quickPickBox.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
        quickPickBox.SetResourceReference(Border.BorderBrushProperty, "RuleBrush");
        var quickPickContainer = new StackPanel();
        var quickPickHeader = new TextBlock
        {
            Text = "快捷选择形近词入组（点击直接加入，含形近词与派生词）",
            FontSize = 11,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 5)
        };
        quickPickHeader.SetResourceReference(TextBlock.ForegroundProperty, "AccentDeepBrush");
        quickPickContainer.Children.Add(quickPickHeader);
        var quickPickBody = new StackPanel();
        quickPickContainer.Children.Add(quickPickBody);
        quickPickBox.Child = quickPickContainer;
        addStack.Children.Add(quickPickBox);

        var addErrorText = new TextBlock { FontSize = 11.5, Margin = new Thickness(0, 6, 0, 0), Visibility = Visibility.Collapsed };
        addStack.Children.Add(addErrorText);

        addPanel.Child = addStack;
        Grid.SetRow(addPanel, 1);
        root.Children.Add(addPanel);

        // 2. Tabs + intro + search + sub-filters + quiz limit
        var toolbarCard = new Border
        {
            CornerRadius = new CornerRadius(11),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(12, 10, 12, 10),
            Margin = new Thickness(0, 0, 0, 12)
        };
        toolbarCard.SetResourceReference(Border.BackgroundProperty, "CardSoftBrush");
        toolbarCard.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");

        var toolbarStack = new StackPanel();
        var tabBarBorder = new Border
        {
            CornerRadius = new CornerRadius(9),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(3),
            Margin = new Thickness(0, 0, 0, 8),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        tabBarBorder.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
        tabBarBorder.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");

        var tabBar = new StackPanel { Orientation = Orientation.Horizontal };
        var mineTabBtn = new Button { FontSize = 12.5, Padding = new Thickness(14, 5, 14, 5), Margin = new Thickness(0, 0, 4, 0), BorderThickness = new Thickness(1), Cursor = Cursors.Hand };
        var commonTabBtn = new Button { FontSize = 12.5, Padding = new Thickness(14, 5, 14, 5), BorderThickness = new Thickness(1), Cursor = Cursors.Hand };
        tabBar.Children.Add(mineTabBtn);
        tabBar.Children.Add(commonTabBtn);
        tabBarBorder.Child = tabBar;
        toolbarStack.Children.Add(tabBarBorder);

        var introText = new TextBlock { FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(1, 0, 0, 8) };
        introText.SetResourceReference(TextBlock.ForegroundProperty, "AccentDeepBrush");
        toolbarStack.Children.Add(introText);

        var searchRow = new DockPanel();
        var rightControls = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        DockPanel.SetDock(rightControls, Dock.Right);

        var sortLabel = new TextBlock { Text = "排序", FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
        sortLabel.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
        var sortBox = new ComboBox { FontSize = 11.5, MinWidth = 96, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0), ToolTip = "「我的形近词」列表的排列顺序（只影响显示，抽测仍按权重优先出题）" };
        sortBox.Items.Add("按易错程度");
        sortBox.Items.Add("最新加入");
        sortBox.SelectedIndex = sortNewestFirst ? 1 : 0;
        rightControls.Children.Add(sortLabel);
        rightControls.Children.Add(sortBox);

        var limitLabel = new TextBlock { Text = "每次抽测", FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
        limitLabel.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
        var limitBox = new ComboBox { FontSize = 11.5, MinWidth = 76, VerticalAlignment = VerticalAlignment.Center, ToolTip = "每次形近词抽测的题目数量上限（每组出 1 题）" };
        int[] limitChoices = [5, 10, 15, 20, 30, 0];
        foreach (var n in limitChoices) limitBox.Items.Add(n == 0 ? "全部" : $"{n} 题");
        rightControls.Children.Add(limitLabel);
        rightControls.Children.Add(limitBox);
        searchRow.Children.Add(rightControls);

        var searchHost = new Grid();
        var searchBox = new TextBox
        {
            Height = 32,
            FontSize = 13,
            VerticalContentAlignment = VerticalAlignment.Center,
            Padding = new Thickness(10, 2, 10, 2),
            ToolTip = UserConfusionText.ListSearch
        };
        var searchHint = new TextBlock
        {
            Text = UserConfusionText.ListSearch + "…",
            FontSize = 12.5,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 0, 0),
            IsHitTestVisible = false
        };
        searchHint.SetResourceReference(TextBlock.ForegroundProperty, "SubtleBrush");
        searchHost.Children.Add(searchBox);
        searchHost.Children.Add(searchHint);
        searchRow.Children.Add(searchHost);
        toolbarStack.Children.Add(searchRow);

        var mineFilterPanel = new WrapPanel { Margin = new Thickness(0, 8, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        var filterTitle = new TextBlock
        {
            Text = "抽测范围（可多选）",
            FontSize = 11,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(1, 2, 7, 2)
        };
        filterTitle.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
        mineFilterPanel.Children.Add(filterTitle);

        var allFilterBtn = new Button
        {
            Content = "全部",
            FontSize = 11.5,
            Padding = new Thickness(9, 3.5, 9, 3.5),
            Margin = new Thickness(0, 2, 5, 2),
            ToolTip = "不限分类，抽测全部已加入的形近词"
        };
        mineFilterPanel.Children.Add(allFilterBtn);

        var levelFilterButtons = new Dictionary<string, Button>(StringComparer.Ordinal);
        foreach (var (key, label) in LevelFilters)
        {
            var btn = new Button
            {
                Content = label,
                FontSize = 11.5,
                Padding = new Thickness(8.5, 3.5, 8.5, 3.5),
                Margin = new Thickness(0, 2, 5, 2),
                ToolTip = $"点击勾选或取消「{label}」（可多选组合抽测）"
            };
            levelFilterButtons[key] = btn;
            mineFilterPanel.Children.Add(btn);
        }
        toolbarStack.Children.Add(mineFilterPanel);

        toolbarCard.Child = toolbarStack;
        Grid.SetRow(toolbarCard, 2);
        root.Children.Add(toolbarCard);

        // 3. Scrollable list (shared scroll host, two incremental lists)
        var listPanel = new StackPanel { Margin = new Thickness(0, 0, 4, 0) };
        var scroll = new ScrollViewer
        {
            Content = listPanel,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        Grid.SetRow(scroll, 3);
        root.Children.Add(scroll);
        var mineCards = new IncrementalList<UserConfusionPair>(scroll, listPanel);
        var commonCards = new IncrementalList<CommonConfusionGroupView>(scroll, listPanel);

        // 4. Footer status
        var status = InputDialog.Text("", status: true);
        status.FontSize = 11.5;
        status.Margin = new Thickness(2, 8, 2, 0);
        Grid.SetRow(status, 4);
        root.Children.Add(status);
        InputDialog.SetBody(dialog, root);

        // State
        var activeTab = TabKind.Mine;
        var selectedLevels = new HashSet<string>(StringComparer.Ordinal);
        var syncingLimit = false;
        var launchingQuiz = false;
        string? editingGroupKey = null;
        var draftWords = new List<string>();
        IReadOnlyList<QuickSimilarCandidate> lastSuggestions = [];
        var similarExpanded = false;
        var derivExpanded = false;
        const int InitialSimilarShown = 12;
        const int InitialDerivShown = 10;
        CancellationTokenSource? suggestCts = null;
        IReadOnlyList<CommonConfusionGroupView>? commonViewsCache = null;
        UserConfusionPair[] currentMineFiltered = [];
        CommonConfusionGroupView[] currentCommonFiltered = [];

        IReadOnlyList<CommonConfusionGroupView> GetCommonViews()
        {
            commonViewsCache ??= ConfusionQuiz.BuildCommonGroupViews(dictionary, store);
            return commonViewsCache;
        }

        string BriefMeaning(string word)
        {
            var raw = (dictionary.Lookup(word)?.DisplayMeaning ?? "").Replace("\r\n", "\n").Replace('\n', '；');
            return raw.Length > 48 ? raw[..46].TrimEnd('；', '，', ' ') + "…" : raw;
        }

        string ShortTagMeaning(string raw)
        {
            var clean = Regex.Replace(raw ?? "", @"\b(?:adj|adv|prep|pron|conj|interj|int|n|v|vt|vi|aux|art|det|num|part|ptcp|abbr)\.\s*", "", RegexOptions.IgnoreCase);
            var first = clean.Split(['；', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault() ?? "";
            return first.Length > 10 ? first[..9].TrimEnd('，', '、', ' ') + "…" : first;
        }

        static string[] SplitInputTokens(string raw) =>
            Regex.Split(raw ?? "", @"[,，;；、/\s]+")
                .Select(s => s.Trim())
                .Where(s => s.Length > 0)
                .ToArray();

        static bool IsValidWordToken(string token) =>
            token.Length is >= 1 and <= 40 && token.Any(char.IsAsciiLetter);

        void ShowComposerError(string msg, bool warning = false)
        {
            addErrorText.Text = msg;
            addErrorText.Foreground = ThemeManager.Hex(warning
                ? (ThemeManager.IsDark ? "#FBBF5C" : "#B45309")
                : (ThemeManager.IsDark ? "#FB7185" : "#C4253F"));
            addErrorText.Visibility = Visibility.Visible;
        }

        void UpdateInputPreview()
        {
            var raw = wordInputBox.Text.Trim();
            wordInputHint.Visibility = wordInputBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            var tokens = SplitInputTokens(raw);
            if (tokens.Length != 1 || tokens[0].Length < 2)
            {
                inputPreviewText.Text = "";
                inputPreviewText.Visibility = Visibility.Collapsed;
                return;
            }
            var w = tokens[0];
            var entry = dictionary.Lookup(w);
            if (entry != null && !string.IsNullOrWhiteSpace(entry.DisplayMeaning))
            {
                inputPreviewText.Text = $"{entry.word}：{BriefMeaning(entry.word)}";
                inputPreviewText.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
            }
            else
            {
                inputPreviewText.Text = "离线词库暂未收录此词，请核对拼写";
                inputPreviewText.Foreground = ThemeManager.Hex(ThemeManager.IsDark ? "#FBBF5C" : "#B45309");
            }
            inputPreviewText.Visibility = Visibility.Visible;
        }

        void RenderDraftChips()
        {
            draftChipsWrap.Children.Clear();
            if (draftWords.Count == 0)
            {
                draftChipsWrap.Visibility = Visibility.Collapsed;
                return;
            }
            draftChipsWrap.Visibility = Visibility.Visible;
            var isDark = ThemeManager.IsDark;
            foreach (var w in draftWords.ToArray())
            {
                var captured = w;
                var meaning = BriefMeaning(captured);
                var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                var wTb = new TextBlock { Text = captured, FontSize = 12, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
                wTb.SetResourceReference(TextBlock.ForegroundProperty, "AccentDeepBrush");
                var removeX = new TextBlock { Text = "×", FontSize = 12.5, FontWeight = FontWeights.Bold, Margin = new Thickness(5, -1, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                removeX.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                row.Children.Add(wTb);
                row.Children.Add(removeX);
                var chipBtn = new Button
                {
                    Content = row,
                    Padding = new Thickness(9, 3, 8, 3),
                    Margin = new Thickness(0, 2, 6, 2),
                    BorderThickness = new Thickness(1),
                    Cursor = Cursors.Hand,
                    ToolTip = meaning.Length > 0 ? $"{captured}：{meaning}（点击移出本组）" : $"{captured}（点击移出本组）"
                };
                chipBtn.SetResourceReference(Control.BackgroundProperty, "SelectedBgBrush");
                chipBtn.SetResourceReference(Control.BorderBrushProperty, "AccentBrush");
                chipBtn.Click += (_, _) =>
                {
                    draftWords.RemoveAll(x => x.Equals(captured, StringComparison.OrdinalIgnoreCase));
                    addErrorText.Visibility = Visibility.Collapsed;
                    RenderDraftChips();
                    _ = RefreshQuickSuggestionsAsync();
                };
                draftChipsWrap.Children.Add(chipBtn);
            }
            var countHint = new TextBlock
            {
                Text = draftWords.Count > ConfusionQuiz.MaxMineChoices
                    ? $"已选 {draftWords.Count} 词（抽测单题至多显示 {ConfusionQuiz.MaxMineChoices} 个高权重词）"
                    : $"已选 {draftWords.Count} 词",
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(2, 2, 0, 2)
            };
            countHint.Foreground = draftWords.Count > ConfusionQuiz.MaxMineChoices
                ? ThemeManager.Hex(isDark ? "#73D1FE" : "#0A76A8")
                : ThemeManager.Res("MutedBrush", "#64748B", "#94A3B8");
            draftChipsWrap.Children.Add(countHint);
        }

        bool CommitInputWords(bool showErrorOnInvalid)
        {
            var tokens = SplitInputTokens(wordInputBox.Text);
            if (tokens.Length == 0) return true;
            foreach (var token in tokens)
            {
                if (!IsValidWordToken(token))
                {
                    if (showErrorOnInvalid)
                        ShowComposerError($"「{token}」不是有效的英文单词（最多 40 个字符）。");
                    return false;
                }
            }
            var hitLimit = false;
            foreach (var token in tokens)
            {
                var canonical = dictionary.Lookup(token)?.word ?? token;
                if (draftWords.Any(x => x.Equals(canonical, StringComparison.OrdinalIgnoreCase))) continue;
                if (draftWords.Count >= UserConfusionStore.MaxGroupSize)
                {
                    hitLimit = true;
                    break;
                }
                draftWords.Add(canonical);
            }
            wordInputBox.Text = "";
            UpdateInputPreview();
            RenderDraftChips();
            if (hitLimit && showErrorOnInvalid)
                ShowComposerError($"每组最多可收藏 {UserConfusionStore.MaxGroupSize} 个形近词。", warning: true);
            else
                addErrorText.Visibility = Visibility.Collapsed;
            return !hitLimit;
        }

        void RenderQuickSuggestions()
        {
            quickPickBody.Children.Clear();
            var similarItems = lastSuggestions.Where(c => c.SourceTag == "形近").ToArray();
            var derivItems = lastSuggestions.Where(c => c.SourceTag == "派生").ToArray();

            if (similarItems.Length == 0 && derivItems.Length == 0)
            {
                var noneTb = new TextBlock { Text = "暂未找到更多可联想的形近词或派生词，可继续手动输入单词加入。", FontSize = 11.5 };
                noneTb.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                quickPickBody.Children.Add(noneTb);
                return;
            }

            var isDark = ThemeManager.IsDark;

            void AddCategoryRow(string label, QuickSimilarCandidate[] items, bool isDerivative, bool expanded, int initialLimit, Action toggleExpand)
            {
                if (items.Length == 0) return;
                var shownItems = expanded || items.Length <= initialLimit ? items : items[..initialLimit];
                var remaining = items.Length - shownItems.Length;

                var rowDock = new DockPanel { Margin = new Thickness(0, quickPickBody.Children.Count == 0 ? 0 : 6, 0, 0) };
                var badge = new Border
                {
                    CornerRadius = new CornerRadius(6),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(6, 2, 6, 2),
                    Margin = new Thickness(0, 2, 8, 2),
                    VerticalAlignment = VerticalAlignment.Top,
                    Background = ThemeManager.Hex(isDerivative
                        ? (isDark ? "#281F44" : "#F3EEFF")
                        : (isDark ? "#123447" : "#E6F6FF")),
                    BorderBrush = ThemeManager.Hex(isDerivative
                        ? (isDark ? "#5E4899" : "#CDBBF7")
                        : (isDark ? "#267099" : "#A8DCFA")),
                    Child = new TextBlock
                    {
                        Text = label,
                        FontSize = 10.5,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = ThemeManager.Hex(isDerivative
                            ? (isDark ? "#C4B5FD" : "#6D28D9")
                            : (isDark ? "#73D1FE" : "#0A76A8"))
                    }
                };
                DockPanel.SetDock(badge, Dock.Left);
                rowDock.Children.Add(badge);

                var wrap = new WrapPanel();
                foreach (var cand in shownItems)
                {
                    var captured = cand;
                    var shortM = ShortTagMeaning(captured.Meaning);
                    var content = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                    var plusW = new TextBlock
                    {
                        Text = $"＋ {captured.Word}",
                        FontSize = 11.5,
                        FontWeight = FontWeights.SemiBold,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    plusW.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
                    content.Children.Add(plusW);
                    if (shortM.Length > 0)
                    {
                        var meanTb = new TextBlock
                        {
                            Text = $" · {shortM}",
                            FontSize = 10.5,
                            VerticalAlignment = VerticalAlignment.Center
                        };
                        meanTb.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                        content.Children.Add(meanTb);
                    }
                    var btn = new Button
                    {
                        Content = content,
                        Padding = new Thickness(8, 3, 8, 3),
                        Margin = new Thickness(0, 2, 5, 2),
                        Cursor = Cursors.Hand,
                        ToolTip = $"{captured.Word}（{label}）：{captured.Meaning}\n点击加入本组"
                    };
                    if (pillStyle != null) btn.Style = pillStyle;
                    btn.Click += (_, _) =>
                    {
                        CommitInputWords(showErrorOnInvalid: false);
                        if (!draftWords.Any(x => x.Equals(captured.Word, StringComparison.OrdinalIgnoreCase)))
                        {
                            if (draftWords.Count >= UserConfusionStore.MaxGroupSize)
                            {
                                ShowComposerError($"每组最多可收藏 {UserConfusionStore.MaxGroupSize} 个形近词。", warning: true);
                                return;
                            }
                            draftWords.Add(captured.Word);
                        }
                        addErrorText.Visibility = Visibility.Collapsed;
                        RenderDraftChips();
                        _ = RefreshQuickSuggestionsAsync();
                        wordInputBox.Focus();
                    };
                    wrap.Children.Add(btn);
                }

                if (items.Length > initialLimit)
                {
                    var moreBtn = new Button
                    {
                        Content = expanded ? "收起部分" : $"展开更多 (+{remaining})",
                        FontSize = 11,
                        FontWeight = FontWeights.SemiBold,
                        Padding = new Thickness(8, 3, 8, 3),
                        Margin = new Thickness(0, 2, 5, 2),
                        Cursor = Cursors.Hand,
                        ToolTip = expanded ? $"收起多余的{label}" : $"展开剩余 {remaining} 个{label}"
                    };
                    moreBtn.SetResourceReference(Control.BackgroundProperty, "SelectedBgBrush");
                    moreBtn.SetResourceReference(Control.BorderBrushProperty, "AccentBrush");
                    moreBtn.SetResourceReference(Control.ForegroundProperty, "AccentDeepBrush");
                    moreBtn.BorderThickness = new Thickness(1);
                    moreBtn.Click += (_, _) =>
                    {
                        toggleExpand();
                        RenderQuickSuggestions();
                    };
                    wrap.Children.Add(moreBtn);
                }

                rowDock.Children.Add(wrap);
                quickPickBody.Children.Add(rowDock);
            }

            AddCategoryRow("形近词", similarItems, isDerivative: false, similarExpanded, InitialSimilarShown, () => similarExpanded = !similarExpanded);
            AddCategoryRow("派生词", derivItems, isDerivative: true, derivExpanded, InitialDerivShown, () => derivExpanded = !derivExpanded);
        }

        async Task RefreshQuickSuggestionsAsync()
        {
            suggestCts?.Cancel();
            suggestCts?.Dispose();
            var cts = new CancellationTokenSource();
            suggestCts = cts;
            var ct = cts.Token;

            var seeds = new List<string>(draftWords);
            foreach (var tok in SplitInputTokens(wordInputBox.Text))
            {
                if (tok.Length >= 2 && IsValidWordToken(tok) && !seeds.Any(s => s.Equals(tok, StringComparison.OrdinalIgnoreCase)))
                    seeds.Add(tok);
            }

            if (seeds.Count == 0)
            {
                lastSuggestions = [];
                quickPickBody.Children.Clear();
                quickPickBox.Visibility = Visibility.Collapsed;
                return;
            }

            quickPickBox.Visibility = Visibility.Visible;
            if (quickPickBody.Children.Count == 0)
            {
                var loadingTb = new TextBlock { Text = "正在联想形近词与派生词…", FontSize = 11.5 };
                loadingTb.SetResourceReference(TextBlock.ForegroundProperty, "SubtleBrush");
                quickPickBody.Children.Add(loadingTb);
            }

            try
            {
                await Task.Delay(170, ct);
                var suggestions = await ConfusionQuiz.SuggestSimilarForGroupAsync(
                    seeds, dictionary, relatedWords, maxSimilar: int.MaxValue, maxDerivatives: 20, cancellationToken: ct);
                if (ct.IsCancellationRequested) return;
                lastSuggestions = suggestions;
                RenderQuickSuggestions();
            }
            catch (OperationCanceledException) { }
        }

        void OpenComposer(UserConfusionPair? existing = null)
        {
            editingGroupKey = existing?.GroupKey;
            draftWords.Clear();
            lastSuggestions = [];
            similarExpanded = false;
            derivExpanded = false;
            if (existing != null) draftWords.AddRange(existing.MemberWords);
            wordInputBox.Text = "";
            addErrorText.Visibility = Visibility.Collapsed;
            addHead.Text = existing == null
                ? "创建形近词组（支持 2–20 个易混词；可从下方快捷选择形近词与派生词入组）"
                : "编辑形近词组（保留当前掌握进度；可继续快捷选择形近词或派生词入组）";
            confirmAddBtn.Content = existing == null ? "确认加入" : "保存修改";
            addPanel.Visibility = Visibility.Visible;
            UpdateInputPreview();
            RenderDraftChips();
            _ = RefreshQuickSuggestionsAsync();
            wordInputBox.Focus();
        }

        void CloseComposer()
        {
            suggestCts?.Cancel();
            editingGroupKey = null;
            draftWords.Clear();
            lastSuggestions = [];
            similarExpanded = false;
            derivExpanded = false;
            wordInputBox.Text = "";
            addErrorText.Visibility = Visibility.Collapsed;
            addPanel.Visibility = Visibility.Collapsed;
            quickPickBody.Children.Clear();
            quickPickBox.Visibility = Visibility.Collapsed;
            UpdateInputPreview();
            RenderDraftChips();
        }

        void StyleTabButton(Button btn, bool selected)
        {
            btn.SetResourceReference(Control.BackgroundProperty, selected ? "SelectedBgBrush" : "SurfaceBrush");
            btn.SetResourceReference(Control.BorderBrushProperty, selected ? "AccentBrush" : "SurfaceBrush");
            btn.SetResourceReference(Control.ForegroundProperty, selected ? "AccentDeepBrush" : "MutedBrush");
            btn.FontWeight = selected ? FontWeights.Bold : FontWeights.Normal;
        }

        Button Pill(string label)
        {
            var button = new Button { Content = label, FontSize = 11.5, Padding = new Thickness(10, 3.5, 10, 3.5), Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            if (pillStyle != null) button.Style = pillStyle;
            return button;
        }

        static (Brush Bg, Brush Border, Brush Fg) LevelColors(string levelKey, bool isDark) => levelKey switch
        {
            "critical" => (ThemeManager.Hex(isDark ? "#4A142D" : "#FDE8F0"), ThemeManager.Hex(isDark ? "#B83268" : "#EC8BAE"), ThemeManager.Hex(isDark ? "#F9A8D4" : "#9D174D")),
            "veryhigh" => (ThemeManager.Hex(isDark ? "#471D12" : "#FFEAE4"), ThemeManager.Hex(isDark ? "#B54728" : "#F59E84"), ThemeManager.Hex(isDark ? "#FDBA9A" : "#B92B0E")),
            "high" => (ThemeManager.Hex(isDark ? "#401922" : "#FFEBEF"), ThemeManager.Hex(isDark ? "#9E3548" : "#F7A8B6"), ThemeManager.Hex(isDark ? "#FDA4AF" : "#B91C3B")),
            "medium" => (ThemeManager.Hex(isDark ? "#3B2814" : "#FFF6E5"), ThemeManager.Hex(isDark ? "#87571C" : "#F2CC82"), ThemeManager.Hex(isDark ? "#FBBF5C" : "#A65406")),
            "low" => (ThemeManager.Hex(isDark ? "#123447" : "#E6F6FF"), ThemeManager.Hex(isDark ? "#267099" : "#A8DCFA"), ThemeManager.Hex(isDark ? "#73D1FE" : "#0A76A8")),
            "mastered" => (ThemeManager.Hex(isDark ? "#0D2B24" : "#ECFDF5"), ThemeManager.Hex(isDark ? "#1B5E4E" : "#6EE7B7"), ThemeManager.Hex(isDark ? "#34D399" : "#047857")),
            _ => (ThemeManager.Res("SurfaceBrush", "#F8FAFC", "#182430"), ThemeManager.Res("BorderBrush", "#CBD5E1", "#334A5E"), ThemeManager.Res("MutedBrush", "#64748B", "#94A3B8"))
        };

        UIElement ClickableHighlightedWord(string word, LetterSpan[] spans, bool isTarget, bool isDark, double fontSize = 16)
        {
            var visual = WordContrastDialog.BuildHighlightedWordElement(spans, isTarget, isDark, fontSize);
            var btn = new Button
            {
                Content = visual,
                Padding = new Thickness(0),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                HorizontalAlignment = HorizontalAlignment.Left,
                ToolTip = $"查 {word}"
            };
            btn.Click += (_, _) => { dialog.Close(); lookupWord(word); };
            return btn;
        }

        UIElement BuildMineCard(UserConfusionPair pair)
        {
            var isDark = ThemeManager.IsDark;
            var cardStack = new StackPanel();

            // Top row: [level badge] [stats] [今日已测] [N 词] [date] ... [编辑] [形近区分] [移除]
            var topDock = new DockPanel { Margin = new Thickness(0, 0, 0, 7) };
            var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(actions, Dock.Right);

            var editButton = new Button
            {
                Content = "编辑",
                FontSize = 11,
                Padding = new Thickness(9, 2.5, 9, 2.5),
                Margin = new Thickness(6, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = "编辑此形近词组，支持快捷选择形近词或派生词入组"
            };
            if (pillStyle != null) editButton.Style = pillStyle;
            editButton.Click += (_, _) => OpenComposer(pair);

            var compareButton = new Button
            {
                Content = UserConfusionText.Compare,
                FontSize = 11,
                Padding = new Thickness(9, 2.5, 9, 2.5),
                Margin = new Thickness(6, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            if (pillStyle != null) compareButton.Style = pillStyle;
            compareButton.Click += (_, _) => { dialog.Close(); compare(pair.A, pair.B); };

            var removeButton = new Button
            {
                Content = UserConfusionText.Remove,
                FontSize = 11,
                Padding = new Thickness(6, 2.5, 4, 2.5),
                Margin = new Thickness(6, 0, 0, 0),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = $"从{UserConfusionText.ListTitle}中移除此词组"
            };
            removeButton.SetResourceReference(Control.ForegroundProperty, "MutedBrush");
            removeButton.Click += (_, _) =>
            {
                store.RemoveGroup(pair.GroupKey);
                if (editingGroupKey == pair.GroupKey) CloseComposer();
                commonViewsCache = null;
                status.Text = UserConfusionText.RemovedGroup(pair.MemberWords);
                Render();
            };
            actions.Children.Add(editButton);
            actions.Children.Add(compareButton);
            actions.Children.Add(removeButton);
            topDock.Children.Add(actions);

            var leftMeta = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            var levelKey = UserConfusionStore.LevelKey(pair);
            var (lBg, lBd, lFg) = LevelColors(levelKey, isDark);
            var levelBadge = new Border
            {
                Background = lBg,
                BorderBrush = lBd,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(0, 1, 7, 1),
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = UserConfusionStore.LevelTooltip(pair),
                Child = new TextBlock
                {
                    Text = UserConfusionStore.LevelLabel(pair),
                    FontSize = 11,
                    FontWeight = levelKey == "untested" ? FontWeights.SemiBold : FontWeights.Bold,
                    Foreground = lFg
                }
            };
            leftMeta.Children.Add(levelBadge);

            var statsText = UserConfusionStore.StatsLabel(pair);
            if (statsText.Length > 0)
            {
                var statBadge = new Border
                {
                    CornerRadius = new CornerRadius(8),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(7, 1.5, 7, 1.5),
                    Margin = new Thickness(0, 1, 7, 1),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new TextBlock { Text = statsText, FontSize = 10.5 }
                };
                statBadge.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
                statBadge.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
                ((TextBlock)statBadge.Child).SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                leftMeta.Children.Add(statBadge);
            }

            if (pair.IsTestedToday())
            {
                var doneBadge = new Border
                {
                    CornerRadius = new CornerRadius(8),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(7, 1.5, 7, 1.5),
                    Margin = new Thickness(0, 1, 7, 1),
                    VerticalAlignment = VerticalAlignment.Center,
                    Background = ThemeManager.Hex(isDark ? "#0D2B24" : "#ECFDF5"),
                    BorderBrush = ThemeManager.Hex(isDark ? "#1B5E4E" : "#6EE7B7"),
                    ToolTip = "今天已抽测过，同一天内不会重复抽取，明天自动恢复",
                    Child = new TextBlock { Text = "今日已测", FontSize = 10.5, Foreground = ThemeManager.Hex(isDark ? "#34D399" : "#047857") }
                };
                leftMeta.Children.Add(doneBadge);
            }

            if (pair.IsMultiWord)
            {
                var countBadge = new Border
                {
                    CornerRadius = new CornerRadius(8),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(7, 1.5, 7, 1.5),
                    Margin = new Thickness(0, 1, 7, 1),
                    VerticalAlignment = VerticalAlignment.Center,
                    Background = ThemeManager.Hex(isDark ? "#123447" : "#E6F6FF"),
                    BorderBrush = ThemeManager.Hex(isDark ? "#267099" : "#A8DCFA"),
                    ToolTip = pair.MemberWords.Length > ConfusionQuiz.MaxMineChoices
                        ? $"共 {pair.MemberWords.Length} 词；抽测时从本组抽题，单题至多 {ConfusionQuiz.MaxMineChoices} 个选项，优先选高权重词"
                        : $"共 {pair.MemberWords.Length} 词；抽测时从本组内抽题并作为选项",
                    Child = new TextBlock { Text = $"{pair.MemberWords.Length} 词", FontSize = 10.5, FontWeight = FontWeights.SemiBold, Foreground = ThemeManager.Hex(isDark ? "#73D1FE" : "#0A76A8") }
                };
                leftMeta.Children.Add(countBadge);
            }

            var added = new TextBlock
            {
                Text = UserConfusionText.AddedOn(pair.Added),
                FontSize = 11,
                Margin = new Thickness(0, 1, 0, 1),
                VerticalAlignment = VerticalAlignment.Center
            };
            added.SetResourceReference(TextBlock.ForegroundProperty, "SubtleBrush");
            leftMeta.Children.Add(added);

            topDock.Children.Add(leftMeta);
            cardStack.Children.Add(topDock);

            if (!pair.IsMultiWord)
            {
                var sharedGroup = WordConfusionBank.FindSharedGroup(pair.A, pair.B);
                var (spansA, spansB, _) = WordContrast.BuildPairwiseSpellingComparison(pair.A, pair.B, sharedGroup);

                var pairGrid = new Grid();
                pairGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                pairGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                pairGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                UIElement WordSide(string word, LetterSpan[] spans, bool isTarget)
                {
                    var stack = new StackPanel();
                    stack.Children.Add(ClickableHighlightedWord(word, spans, isTarget, isDark, fontSize: 16));
                    var meaning = BriefMeaning(word);
                    if (meaning.Length > 0)
                    {
                        var text = new TextBlock { Text = meaning, FontSize = 12, LineHeight = 18.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) };
                        text.SetResourceReference(TextBlock.ForegroundProperty, "InkBrush");
                        stack.Children.Add(text);
                    }
                    return stack;
                }

                var left = WordSide(pair.A, spansA, isTarget: true);
                var arrow = new TextBlock { Text = "↔", FontSize = 14, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(12, 2, 12, 0) };
                arrow.SetResourceReference(TextBlock.ForegroundProperty, "SubtleBrush");
                var right = WordSide(pair.B, spansB, isTarget: false);
                Grid.SetColumn(left, 0);
                Grid.SetColumn(arrow, 1);
                Grid.SetColumn(right, 2);
                pairGrid.Children.Add(left);
                pairGrid.Children.Add(arrow);
                pairGrid.Children.Add(right);
                cardStack.Children.Add(pairGrid);
            }
            else
            {
                var members = ConfusionQuiz.BuildGroupMemberDisplays(pair, dictionary);
                var grid = new UniformGrid { Columns = 2 };
                for (var i = 0; i < members.Length; i++)
                {
                    var m = members[i];
                    var cellStack = new StackPanel();
                    var wordRow = new DockPanel();
                    if (m.Weight >= UserConfusionStore.MediumWeightThreshold)
                    {
                        var mKey = MistakeBookStore.LevelKey(m.Weight);
                        var (mBg, mBd, mFg) = LevelColors(mKey, isDark);
                        var mTag = new Border
                        {
                            Background = mBg,
                            BorderBrush = mBd,
                            BorderThickness = new Thickness(1),
                            CornerRadius = new CornerRadius(6),
                            Padding = new Thickness(5, 1, 5, 1),
                            Margin = new Thickness(6, 0, 0, 0),
                            VerticalAlignment = VerticalAlignment.Center,
                            Child = new TextBlock { Text = MistakeBookStore.LevelLabel(m.Weight), FontSize = 9.5, FontWeight = FontWeights.SemiBold, Foreground = mFg }
                        };
                        DockPanel.SetDock(mTag, Dock.Right);
                        wordRow.Children.Add(mTag);
                    }
                    wordRow.Children.Add(ClickableHighlightedWord(m.Word, m.DiffSpans, isTarget: false, isDark, fontSize: 15));
                    cellStack.Children.Add(wordRow);
                    if (m.Meaning.Length > 0)
                    {
                        var mTb = new TextBlock
                        {
                            Text = m.Meaning,
                            FontSize = 11.5,
                            LineHeight = 17.5,
                            TextWrapping = TextWrapping.Wrap,
                            Margin = new Thickness(0, 2, 0, 0)
                        };
                        mTb.SetResourceReference(TextBlock.ForegroundProperty, "InkBrush");
                        cellStack.Children.Add(mTb);
                    }
                    var cell = new Border
                    {
                        Child = cellStack,
                        CornerRadius = new CornerRadius(8),
                        BorderThickness = new Thickness(1),
                        Padding = new Thickness(9, 6, 9, 6),
                        Margin = new Thickness(i % 2 == 0 ? 0 : 4, i < 2 ? 0 : 5, i % 2 == 0 ? 4 : 0, 0)
                    };
                    cell.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
                    cell.SetResourceReference(Border.BorderBrushProperty, "RuleBrush");
                    grid.Children.Add(cell);
                }
                cardStack.Children.Add(grid);
            }

            var card = new Border { Child = cardStack, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(11), Padding = new Thickness(14, 11, 14, 11), Margin = new Thickness(0, 0, 0, 8) };
            card.SetResourceReference(Border.BackgroundProperty, "CardSoftBrush");
            card.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
            UiMotion.HoverOutline(card);
            return card;
        }

        UIElement BuildCommonGroupCard(CommonConfusionGroupView groupView)
        {
            var isDark = ThemeManager.IsDark;
            var group = WordConfusionBank.AllGroups[groupView.Index];
            var stack = new StackPanel();

            var head = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            var groupWords = groupView.Members.Select(m => m.Word).ToArray();
            if (groupWords.Length >= 2)
            {
                var added = store.ContainsGroup(groupWords);
                var toggleBtn = Pill(added ? UserConfusionText.Added : UserConfusionText.Add);
                toggleBtn.ToolTip = added ? UserConfusionText.AddedTooltip : UserConfusionText.AddTooltip;
                toggleBtn.Click += (_, _) =>
                {
                    added = store.ToggleGroup(groupWords, out var mergedWords, out var wasMerged);
                    commonViewsCache = null;
                    toggleBtn.Content = added ? UserConfusionText.Added : UserConfusionText.Add;
                    toggleBtn.ToolTip = added ? UserConfusionText.AddedTooltip : UserConfusionText.AddTooltip;
                    status.Text = added
                        ? (wasMerged ? UserConfusionText.MergedGroupMessage(mergedWords) : UserConfusionText.AddedGroupMessage(mergedWords))
                        : UserConfusionText.RemovedGroup(mergedWords);
                    UpdateTabAndHeaderCounts();
                };
                actions.Children.Add(toggleBtn);
            }

            var contrastBtn = Pill(UserConfusionText.Compare);
            contrastBtn.Click += (_, _) =>
            {
                dialog.Close();
                compare(group.Members[0].Word, group.Members.Length > 1 ? group.Members[1].Word : group.Members[0].Word);
            };
            actions.Children.Add(contrastBtn);

            DockPanel.SetDock(actions, Dock.Right);
            head.Children.Add(actions);

            var anchorText = new TextBlock
            {
                Text = groupView.SharedAnchor,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center
            };
            anchorText.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
            head.Children.Add(anchorText);
            stack.Children.Add(head);

            for (var i = 0; i < groupView.Members.Length; i++)
            {
                var member = groupView.Members[i];
                var memberRow = new Grid { Margin = new Thickness(0, i == 0 ? 0 : 4, 0, 0) };
                memberRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
                memberRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                memberRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var wordEl = ClickableHighlightedWord(member.Word, member.DiffSpans, isTarget: i == 0, isDark, fontSize: 15);
                Grid.SetColumn(wordEl, 0);
                memberRow.Children.Add(wordEl);

                var infoStack = new StackPanel { Margin = new Thickness(8, 1, 8, 0) };
                if (!string.IsNullOrWhiteSpace(member.Meaning))
                {
                    var mTb = new TextBlock { Text = member.Meaning, FontSize = 12, TextWrapping = TextWrapping.Wrap };
                    mTb.SetResourceReference(TextBlock.ForegroundProperty, "InkBrush");
                    infoStack.Children.Add(mTb);
                }
                if (!string.IsNullOrWhiteSpace(member.Hook))
                {
                    var hTb = new TextBlock { Text = member.Hook, FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) };
                    hTb.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                    infoStack.Children.Add(hTb);
                }
                Grid.SetColumn(infoStack, 1);
                memberRow.Children.Add(infoStack);

                var speakBtn = new Button
                {
                    Content = "朗读",
                    FontSize = 10.5,
                    Padding = new Thickness(7, 2, 7, 2),
                    VerticalAlignment = VerticalAlignment.Top
                };
                if (pillStyle != null) speakBtn.Style = pillStyle;
                var wCaptured = member.Word;
                speakBtn.Click += async (_, _) => await speakWord(wCaptured, EnglishAccent.American);
                Grid.SetColumn(speakBtn, 2);
                memberRow.Children.Add(speakBtn);

                var rowBorder = new Border
                {
                    Child = memberRow,
                    Padding = new Thickness(9, 6, 8, 6),
                    CornerRadius = new CornerRadius(8),
                    BorderThickness = new Thickness(1)
                };
                rowBorder.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
                rowBorder.SetResourceReference(Border.BorderBrushProperty, "RuleBrush");
                stack.Children.Add(rowBorder);
            }

            var card = new Border { Child = stack, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(11), Padding = new Thickness(14, 11, 14, 11), Margin = new Thickness(0, 0, 0, 9) };
            card.SetResourceReference(Border.BackgroundProperty, "CardSoftBrush");
            card.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
            UiMotion.HoverOutline(card);
            return card;
        }

        int SelectedLimit() => getQuizLimit();

        UserConfusionPair[] ComputeSelectedMinePairs(string? searchQuery = null)
        {
            IEnumerable<UserConfusionPair> items = UserConfusionStore.SortByPriority(store.All);
            if (selectedLevels.Count > 0)
                items = items.Where(p => selectedLevels.Contains(UserConfusionStore.LevelKey(p)));
            if (!string.IsNullOrEmpty(searchQuery))
            {
                items = items.Where(p => p.MemberWords.Any(w =>
                    w.Contains(searchQuery, StringComparison.OrdinalIgnoreCase)
                    || BriefMeaning(w).Contains(searchQuery, StringComparison.OrdinalIgnoreCase)));
            }
            return items.ToArray();
        }

        void UpdateMineQuizButton(UserConfusionPair[] targetPairs, int totalMineCount)
        {
            var currentLimit = SelectedLimit();
            var availableToday = targetPairs.Where(p => !p.IsTestedToday()).ToArray();
            var plannedCount = currentLimit > 0 ? Math.Min(currentLimit, availableToday.Length) : availableToday.Length;

            if (totalMineCount == 0)
            {
                startQuizBtn.IsEnabled = false;
                startQuizBtn.Content = UserConfusionText.QuizMineButton;
                startQuizBtn.ToolTip = "抽测仅涉及已加入的形近词，请先添加或在「常用形近词」中整组加入";
            }
            else if (targetPairs.Length == 0)
            {
                startQuizBtn.IsEnabled = false;
                startQuizBtn.Content = $"{UserConfusionText.QuizMineButton} (0)";
                startQuizBtn.ToolTip = "当前所选范围中没有符合条件的形近词组，请勾选其他分类或点击「全部」";
            }
            else if (availableToday.Length == 0)
            {
                startQuizBtn.IsEnabled = false;
                startQuizBtn.Content = "今日已测完";
                startQuizBtn.ToolTip = "当前所选范围的形近词组今天已全部抽测过，同一天内不重复抽取，明天会自动恢复";
            }
            else
            {
                startQuizBtn.IsEnabled = true;
                startQuizBtn.Content = $"{UserConfusionText.QuizMineButton} ({plannedCount})";
                startQuizBtn.ToolTip = "仅抽测已加入「我的形近词」的词组（每组 1 题、单题至多 7 个选项，超 7 词优先抽高权重词，当天做过的不重复抽）";
            }
        }

        void UpdateTabAndHeaderCounts()
        {
            var allMine = store.All;
            var highCount = allMine.Count(p => p.EffectiveWeight >= UserConfusionStore.HighWeightThreshold);
            var mediumCount = allMine.Count(p => p.EffectiveWeight is >= UserConfusionStore.MediumWeightThreshold and < UserConfusionStore.HighWeightThreshold);
            var untestedCount = allMine.Count(p => p.IsUntested);
            var commonTotal = WordConfusionBank.AllGroups.Count;
            mineTabBtn.Content = $"{UserConfusionText.ListTitle} ({allMine.Count})";
            commonTabBtn.Content = $"{UserConfusionText.CommonTab} ({commonTotal})";
            if (allMine.Count == 0)
            {
                summaryText.Text = $"还没有收藏形近词组 · 可直接添加或浏览 {commonTotal} 组{UserConfusionText.CommonTab}";
            }
            else
            {
                var parts = new List<string> { UserConfusionText.ListCount(allMine.Count) };
                if (highCount > 0) parts.Add($"重点易错 {highCount}");
                if (mediumCount > 0) parts.Add($"待巩固 {mediumCount}");
                if (untestedCount > 0) parts.Add($"未抽测 {untestedCount}");
                parts.Add($"{UserConfusionText.CommonTab} {commonTotal} 组");
                summaryText.Text = string.Join(" · ", parts);
            }
            var targetPairs = ComputeSelectedMinePairs(activeTab == TabKind.Mine ? searchBox.Text.Trim() : null);
            UpdateMineQuizButton(targetPairs, allMine.Count);
        }

        void Render()
        {
            UpdateTabAndHeaderCounts();
            StyleTabButton(mineTabBtn, activeTab == TabKind.Mine);
            StyleTabButton(commonTabBtn, activeTab == TabKind.Common);

            syncingLimit = true;
            var currentLimit = SelectedLimit();
            var limitIndex = Array.IndexOf(limitChoices, currentLimit);
            limitBox.SelectedIndex = limitIndex >= 0 ? limitIndex : 1;
            syncingLimit = false;

            var query = searchBox.Text.Trim();
            searchHint.Visibility = query.Length == 0 ? Visibility.Visible : Visibility.Collapsed;

            mineCards.Reset();
            commonCards.Reset();

            if (activeTab == TabKind.Mine)
            {
                introText.Text = UserConfusionText.ListIntro;
                mineFilterPanel.Visibility = Visibility.Visible;
                sortLabel.Visibility = sortBox.Visibility = Visibility.Visible;

                var all = UserConfusionStore.SortByPriority(store.All).ToArray();
                var countsByLevel = LevelFilters.ToDictionary(
                    item => item.Key,
                    item => all.Count(p => UserConfusionStore.LevelKey(p) == item.Key),
                    StringComparer.Ordinal);

                void StyleChip(Button btn, bool selected, int count)
                {
                    btn.SetResourceReference(Control.BackgroundProperty, selected ? "SelectedBgBrush" : "SurfaceBrush");
                    btn.SetResourceReference(Control.BorderBrushProperty, selected ? "AccentBrush" : "BorderBrush");
                    btn.SetResourceReference(Control.ForegroundProperty, selected ? "AccentDeepBrush" : (count == 0 ? "SubtleBrush" : "MutedBrush"));
                    btn.FontWeight = selected ? FontWeights.SemiBold : FontWeights.Normal;
                }

                allFilterBtn.Content = $"全部 ({all.Length})";
                StyleChip(allFilterBtn, selectedLevels.Count == 0, all.Length);
                foreach (var (key, label) in LevelFilters)
                {
                    var cnt = countsByLevel[key];
                    var btn = levelFilterButtons[key];
                    btn.Content = $"{label} ({cnt})";
                    StyleChip(btn, selectedLevels.Contains(key), cnt);
                }

                currentMineFiltered = ComputeSelectedMinePairs(query);
                UpdateMineQuizButton(currentMineFiltered, all.Length);
                if (sortNewestFirst)
                    currentMineFiltered = UserConfusionStore.SortByNewest(currentMineFiltered).ToArray();

                if (currentMineFiltered.Length == 0)
                {
                    var emptyBox = new Border
                    {
                        CornerRadius = new CornerRadius(12),
                        BorderThickness = new Thickness(1),
                        Padding = new Thickness(24, 30, 24, 30),
                        Margin = new Thickness(0, 6, 0, 0)
                    };
                    emptyBox.SetResourceReference(Border.BackgroundProperty, "CardSoftBrush");
                    emptyBox.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
                    var emptyStack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                    var emptyTitle = new TextBlock
                    {
                        Text = all.Length == 0 ? "还没有收藏形近词组" : UserConfusionText.ListNoMatch,
                        FontSize = 15,
                        FontWeight = FontWeights.SemiBold,
                        HorizontalAlignment = HorizontalAlignment.Center
                    };
                    emptyTitle.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
                    var emptyDesc = new TextBlock
                    {
                        Text = all.Length == 0 ? UserConfusionText.ListEmpty : "可以清空筛选词或切换上方分类筛选查看其他词组。",
                        FontSize = 12,
                        LineHeight = 20,
                        TextWrapping = TextWrapping.Wrap,
                        MaxWidth = 500,
                        TextAlignment = TextAlignment.Center,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 7, 0, 0)
                    };
                    emptyDesc.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                    emptyStack.Children.Add(emptyTitle);
                    emptyStack.Children.Add(emptyDesc);

                    if (all.Length == 0)
                    {
                        var quickRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 14, 0, 0) };
                        var quickAdd = new Button { Content = UserConfusionText.AddPairButton, Padding = new Thickness(12, 6, 12, 6), FontSize = 12, Margin = new Thickness(0, 0, 8, 0) };
                        if (accentStyle != null) quickAdd.Style = accentStyle;
                        quickAdd.Click += (_, _) => OpenComposer();
                        var browseCommon = new Button { Content = $"浏览{UserConfusionText.CommonTab}", Padding = new Thickness(12, 6, 12, 6), FontSize = 12 };
                        if (pillStyle != null) browseCommon.Style = pillStyle;
                        browseCommon.Click += (_, _) => { activeTab = TabKind.Common; Render(); };
                        quickRow.Children.Add(quickAdd);
                        quickRow.Children.Add(browseCommon);
                        emptyStack.Children.Add(quickRow);
                    }

                    emptyBox.Child = emptyStack;
                    listPanel.Children.Add(emptyBox);
                    return;
                }

                var filterKey = string.Join(",", selectedLevels.OrderBy(k => k, StringComparer.Ordinal));
                mineCards.Show(currentMineFiltered, BuildMineCard, $"mine|{filterKey}|{query}|{sortNewestFirst}|{ThemeManager.IsDark}");
            }
            else
            {
                introText.Text = UserConfusionText.CommonIntro;
                mineFilterPanel.Visibility = Visibility.Collapsed;
                sortLabel.Visibility = sortBox.Visibility = Visibility.Collapsed;

                var views = GetCommonViews();
                IEnumerable<CommonConfusionGroupView> filtered = views;
                if (query.Length > 0)
                {
                    filtered = filtered.Where(g =>
                        g.SharedAnchor.Contains(query, StringComparison.OrdinalIgnoreCase)
                        || g.Members.Any(m =>
                            m.Word.Contains(query, StringComparison.OrdinalIgnoreCase)
                            || m.Meaning.Contains(query, StringComparison.OrdinalIgnoreCase)
                            || m.Hook.Contains(query, StringComparison.OrdinalIgnoreCase)));
                }
                currentCommonFiltered = filtered.ToArray();
                currentMineFiltered = ComputeSelectedMinePairs(null);
                UpdateMineQuizButton(currentMineFiltered, store.Count);

                if (currentCommonFiltered.Length == 0)
                {
                    var empty = new TextBlock
                    {
                        Text = UserConfusionText.ListNoMatch,
                        FontSize = 12.5,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 32, 0, 0)
                    };
                    empty.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                    listPanel.Children.Add(empty);
                    return;
                }

                commonCards.Show(currentCommonFiltered, BuildCommonGroupCard, $"common|{query}|{ThemeManager.IsDark}");
            }
        }

        void SaveComposerGroup()
        {
            addErrorText.Visibility = Visibility.Collapsed;
            if (!CommitInputWords(showErrorOnInvalid: true)) return;
            var normalized = UserConfusionStore.NormalizeWords(draftWords.Select(w => dictionary.Lookup(w)?.word ?? w));
            if (normalized.Length < 2)
            {
                ShowComposerError("请至少加入 2 个不同的英文单词组成一组（可输入或点击下方快捷推荐入组）。");
                wordInputBox.Focus();
                return;
            }

            if (editingGroupKey != null)
            {
                if (store.UpdateGroup(editingGroupKey, normalized, out var mergedWords, out var wasMerged))
                {
                    commonViewsCache = null;
                    status.Text = wasMerged
                        ? UserConfusionText.MergedGroupMessage(mergedWords)
                        : UserConfusionText.UpdatedGroupMessage(mergedWords);
                    CloseComposer();
                    activeTab = TabKind.Mine;
                    Render();
                }
            }
            else
            {
                if (store.ContainsGroup(normalized))
                {
                    ShowComposerError(UserConfusionText.AlreadyExistsGroupMessage(normalized), warning: true);
                    return;
                }
                if (store.AddGroup(normalized, out var mergedWords, out var wasMerged))
                {
                    commonViewsCache = null;
                    draftWords.Clear();
                    lastSuggestions = [];
                    similarExpanded = false;
                    derivExpanded = false;
                    wordInputBox.Text = "";
                    quickPickBody.Children.Clear();
                    quickPickBox.Visibility = Visibility.Collapsed;
                    UpdateInputPreview();
                    RenderDraftChips();
                    activeTab = TabKind.Mine;
                    selectedLevels.Clear();
                    status.Text = wasMerged
                        ? UserConfusionText.MergedGroupMessage(mergedWords)
                        : UserConfusionText.AddedGroupMessage(mergedWords);
                    Render();
                    wordInputBox.Focus();
                }
            }
        }

        addToggleBtn.Click += (_, _) =>
        {
            if (addPanel.Visibility == Visibility.Visible && editingGroupKey == null)
                CloseComposer();
            else
                OpenComposer();
        };
        cancelAddBtn.Click += (_, _) => CloseComposer();
        appendWordBtn.Click += (_, _) =>
        {
            if (CommitInputWords(showErrorOnInvalid: true))
                _ = RefreshQuickSuggestionsAsync();
            wordInputBox.Focus();
        };
        confirmAddBtn.Click += (_, _) => SaveComposerGroup();
        wordInputBox.TextChanged += (_, _) =>
        {
            UpdateInputPreview();
            _ = RefreshQuickSuggestionsAsync();
        };
        wordInputBox.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                if (wordInputBox.Text.Trim().Length == 0 && draftWords.Count >= 2)
                {
                    SaveComposerGroup();
                }
                else if (CommitInputWords(showErrorOnInvalid: true))
                {
                    _ = RefreshQuickSuggestionsAsync();
                }
            }
        };

        mineTabBtn.Click += (_, _) => { if (activeTab != TabKind.Mine) { activeTab = TabKind.Mine; Render(); } };
        commonTabBtn.Click += (_, _) => { if (activeTab != TabKind.Common) { activeTab = TabKind.Common; Render(); } };

        allFilterBtn.Click += (_, _) =>
        {
            if (selectedLevels.Count > 0)
            {
                selectedLevels.Clear();
                Render();
            }
        };

        foreach (var (key, btn) in levelFilterButtons)
        {
            var captured = key;
            btn.Click += (_, _) =>
            {
                if (!selectedLevels.Add(captured))
                    selectedLevels.Remove(captured);
                Render();
            };
        }

        sortBox.SelectionChanged += (_, _) =>
        {
            if (sortBox.SelectedIndex < 0 || (sortBox.SelectedIndex == 1) == sortNewestFirst) return;
            sortNewestFirst = sortBox.SelectedIndex == 1;
            setSortNewest?.Invoke(sortNewestFirst);
            Render();
        };
        limitBox.SelectionChanged += (_, _) =>
        {
            if (syncingLimit || limitBox.SelectedIndex < 0) return;
            setQuizLimit(limitChoices[limitBox.SelectedIndex]);
            Render();
        };

        startQuizBtn.Click += async (_, _) =>
        {
            if (launchingQuiz) return;
            var targetPairs = ComputeSelectedMinePairs(activeTab == TabKind.Mine ? searchBox.Text.Trim() : null);
            var availableToday = targetPairs.Where(p => !p.IsTestedToday()).ToArray();
            if (availableToday.Length == 0) return;

            launchingQuiz = true;
            var prev = startQuizBtn.Content;
            startQuizBtn.IsEnabled = false;
            startQuizBtn.Content = "正在出题…";
            try
            {
                var limit = SelectedLimit();
                await startMineQuiz(dialog, availableToday, limit);
            }
            finally
            {
                launchingQuiz = false;
                startQuizBtn.Content = prev;
                commonViewsCache = null;
                Render();
            }
        };

        searchBox.TextChanged += (_, _) =>
            searchHint.Visibility = searchBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        SearchDelay.Attach(searchBox, Render);

        void OnThemeChanged(bool _) => dialog.Dispatcher.BeginInvoke(() => { RenderDraftChips(); Render(); });
        ThemeManager.ThemeChanged += OnThemeChanged;
        dialog.Closed += (_, _) =>
        {
            ThemeManager.ThemeChanged -= OnThemeChanged;
            suggestCts?.Cancel();
            suggestCts?.Dispose();
        };

        dialog.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                if (addPanel.Visibility == Visibility.Visible)
                {
                    CloseComposer();
                    e.Handled = true;
                }
                else
                {
                    dialog.Close();
                    e.Handled = true;
                }
            }
        };

        Render();
        return dialog;
    }
}
