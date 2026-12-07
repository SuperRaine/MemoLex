using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using MemoLex.Core;

namespace MemoLex.Desktop;

internal static class RootAffixGuideDialog
{
    internal static Window Build(
        Window owner,
        MnemonicStore mnemonics,
        Func<string, string?> lookupMeaning,
        Action<string> lookupWord,
        Action<string, string> openPractice,
        string? focusEntryId = null,
        RootAffixEntry? partEntry = null,
        string? partPracticeMeaning = null,
        MistakeBookStore? mistakeBook = null,
        RootAffixQuizProgressStore? quizProgress = null,
        bool openMistakeQuiz = false,
        int mistakeQuizCount = 8)
    {
        var dialog = InputDialog.Shell(owner, RootAffixGuideText.Title, out _);
        dialog.Width = Math.Min(900, SystemParameters.WorkArea.Width - 40);
        dialog.Height = Math.Min(720, SystemParameters.WorkArea.Height - 44);
        dialog.MinWidth = 680;
        dialog.MinHeight = 520;
        dialog.SizeToContent = SizeToContent.Manual;
        dialog.ResizeMode = ResizeMode.CanResizeWithGrip;
        System.Windows.Shell.WindowChrome.GetWindowChrome(dialog).ResizeBorderThickness = new Thickness(6);

        var pillStyle = Application.Current.TryFindResource("PillButton") as Style;
        var accentStyle = Application.Current.TryFindResource("AccentButton") as Style;

        var root = new Grid { Margin = new Thickness(20, 14, 20, 16) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        InputDialog.SetBody(dialog, root);

        // Header banner
        var headerStack = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        var titleRow = new DockPanel();
        var countBadge = new Border
        {
            CornerRadius = new CornerRadius(10),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(9, 3, 9, 3),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = RootAffixGuideText.Badge,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeManager.Res("AccentDeepBrush", "#0A7FB3", "#67D2FF")
            }
        };
        countBadge.SetResourceReference(Border.BackgroundProperty, "PillBgBrush");
        countBadge.SetResourceReference(Border.BorderBrushProperty, "PillBorderBrush");
        DockPanel.SetDock(countBadge, Dock.Right);
        titleRow.Children.Add(countBadge);

        var titleText = new TextBlock
        {
            Text = RootAffixGuideText.Title,
            FontSize = 20,
            FontWeight = FontWeights.Bold,
            VerticalAlignment = VerticalAlignment.Center
        };
        titleText.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
        titleRow.Children.Add(titleText);
        headerStack.Children.Add(titleRow);

        var subtitle = InputDialog.Text(RootAffixGuideText.Subtitle);
        subtitle.FontSize = 12;
        subtitle.Margin = new Thickness(0, 3, 0, 0);
        headerStack.Children.Add(subtitle);
        Grid.SetRow(headerStack, 0);
        root.Children.Add(headerStack);

        // Top navigation bar (4 tabs)
        var navRow = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        var tabButtons = new List<Button>();
        var tabBarInner = new StackPanel { Orientation = Orientation.Horizontal };
        var tabBar = new Border
        {
            CornerRadius = new CornerRadius(10),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(3),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = tabBarInner
        };
        tabBar.SetResourceReference(Border.BackgroundProperty, "CardSoftBrush");
        tabBar.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
        DockPanel.SetDock(tabBar, Dock.Left);
        navRow.Children.Add(tabBar);
        Grid.SetRow(navRow, 1);
        root.Children.Add(navRow);

        // Content host
        var contentHost = new Grid();
        Grid.SetRow(contentHost, 2);
        root.Children.Add(contentHost);

        var activeTab = 0;
        // A block without a handbook entry opens as its own card at the top of the list.
        var currentFocusId = partEntry?.Id ?? focusEntryId;

        // Shared panels
        var introPanel = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Padding = new Thickness(0, 0, 4, 0) };
        var catalogPanel = new Grid();
        catalogPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        catalogPanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var quizPanel = new Grid();
        quizPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        quizPanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        contentHost.Children.Add(introPanel);
        contentHost.Children.Add(catalogPanel);
        contentHost.Children.Add(quizPanel);

        // Catalog filter controls
        var catalogFilterHost = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
        var searchRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        var starterCheck = new CheckBox
        {
            Content = RootAffixGuideText.StarterOnly,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 0, 0),
            FontSize = 12
        };
        DockPanel.SetDock(starterCheck, Dock.Right);
        searchRow.Children.Add(starterCheck);

        var searchBox = new TextBox
        {
            Height = 34,
            Padding = new Thickness(10, 5, 10, 5),
            FontSize = 13,
            ToolTip = RootAffixGuideText.SearchTooltip
        };
        var searchHintLabel = InputDialog.Text(RootAffixGuideText.SearchHint, status: true);
        searchHintLabel.FontSize = 11;
        searchHintLabel.Margin = new Thickness(2, 0, 0, 4);
        searchRow.Children.Add(searchBox);
        catalogFilterHost.Children.Add(searchHintLabel);
        catalogFilterHost.Children.Add(searchRow);

        var subFilterWrap = new WrapPanel();
        catalogFilterHost.Children.Add(subFilterWrap);
        Grid.SetRow(catalogFilterHost, 0);
        catalogPanel.Children.Add(catalogFilterHost);

        var catalogListStack = new StackPanel();
        var catalogScroll = new ScrollViewer
        {
            Content = catalogListStack,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new Thickness(0, 0, 4, 0)
        };
        Grid.SetRow(catalogScroll, 1);
        catalogPanel.Children.Add(catalogScroll);

        // The handbook has 500+ entries: cards are built a batch at a time as the list scrolls,
        // and each entry's family counts are computed once per dialog.
        const int CardBatch = 24;
        var pendingCards = new List<RootAffixEntry>();
        var countCache = new Dictionary<string, (int Family, int Practice)>(StringComparer.OrdinalIgnoreCase);
        void AppendCardBatch()
        {
            var take = Math.Min(CardBatch, pendingCards.Count);
            for (var i = 0; i < take; i++)
                catalogListStack.Children.Add(BuildEntryCard(pendingCards[i], autoExpandFamily: false, highlighted: false));
            pendingCards.RemoveRange(0, take);
        }
        catalogScroll.ScrollChanged += (_, _) =>
        {
            if (pendingCards.Count > 0 && catalogScroll.VerticalOffset + catalogScroll.ViewportHeight >= catalogScroll.ExtentHeight - 900)
                AppendCardBatch();
        };

        var catalogGroupFilter = "ALL";
        var catalogMode = "affix"; // "affix" or "root"

        void JumpWord(string w)
        {
            dialog.Close();
            lookupWord(w);
        }

        void JumpPractice(string form, string meaning)
        {
            dialog.Close();
            openPractice(form, meaning);
        }

        // ==================== TAB 0: 零基础入门 ====================
        void BuildIntroTab()
        {
            var stack = new StackPanel();
            foreach (var lesson in RootAffixGuide.Lessons)
            {
                var cardInner = new StackPanel();
                var topRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 5) };
                var stepBadge = new Border
                {
                    CornerRadius = new CornerRadius(7),
                    Padding = new Thickness(8, 2, 8, 2),
                    Margin = new Thickness(0, 0, 8, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new TextBlock
                    {
                        Text = lesson.StepTag,
                        FontSize = 10.5,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = ThemeManager.Res("AccentDeepBrush", "#0A7FB3", "#67D2FF")
                    }
                };
                stepBadge.SetResourceReference(Border.BackgroundProperty, "PillBgBrush");
                topRow.Children.Add(stepBadge);

                var lessonTitle = new TextBlock
                {
                    Text = lesson.Title,
                    FontSize = 15,
                    FontWeight = FontWeights.Bold,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextWrapping = TextWrapping.Wrap
                };
                lessonTitle.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
                topRow.Children.Add(lessonTitle);
                cardInner.Children.Add(topRow);

                var summaryTb = new TextBlock
                {
                    Text = lesson.Summary,
                    FontSize = 12.5,
                    LineHeight = 20,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 7)
                };
                summaryTb.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                cardInner.Children.Add(summaryTb);

                foreach (var point in lesson.Points)
                {
                    var pRow = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
                    var bullet = new TextBlock
                    {
                        Text = "•",
                        FontSize = 13,
                        FontWeight = FontWeights.Bold,
                        Margin = new Thickness(2, 0, 7, 0),
                        Foreground = ThemeManager.Res("AccentDeepBrush", "#0A7FB3", "#67D2FF")
                    };
                    DockPanel.SetDock(bullet, Dock.Left);
                    pRow.Children.Add(bullet);
                    var pText = new TextBlock
                    {
                        Text = point,
                        FontSize = 12.5,
                        LineHeight = 20,
                        TextWrapping = TextWrapping.Wrap
                    };
                    pText.SetResourceReference(TextBlock.ForegroundProperty, "InkBrush");
                    pRow.Children.Add(pText);
                    cardInner.Children.Add(pRow);
                }

                if (lesson.Demos.Count > 0)
                {
                    var demoWrap = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
                    foreach (var demo in lesson.Demos)
                    {
                        var target = demo.Word;
                        var demoStack = new StackPanel();
                        var line1 = new StackPanel { Orientation = Orientation.Horizontal };
                        var wTb = new TextBlock
                        {
                            Text = demo.Word,
                            FontSize = 13,
                            FontWeight = FontWeights.Bold,
                            Foreground = ThemeManager.Res("AccentDeepBrush", "#0A7FB3", "#67D2FF")
                        };
                        var mTb = new TextBlock
                        {
                            Text = "  " + demo.Meaning,
                            FontSize = 11.5,
                            VerticalAlignment = VerticalAlignment.Center
                        };
                        mTb.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
                        line1.Children.Add(wTb);
                        line1.Children.Add(mTb);
                        var formulaTb = new TextBlock
                        {
                            Text = demo.Formula,
                            FontSize = 11,
                            Margin = new Thickness(0, 2, 0, 0)
                        };
                        formulaTb.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                        demoStack.Children.Add(line1);
                        demoStack.Children.Add(formulaTb);

                        var demoBtn = new Button
                        {
                            Content = demoStack,
                            Padding = new Thickness(10, 6, 10, 6),
                            Margin = new Thickness(0, 0, 8, 6),
                            HorizontalContentAlignment = HorizontalAlignment.Left,
                            ToolTip = $"点击在主界面查看「{demo.Word}」"
                        };
                        demoBtn.Click += (_, _) => JumpWord(target);
                        demoWrap.Children.Add(demoBtn);
                    }
                    cardInner.Children.Add(demoWrap);
                }

                var card = new Border
                {
                    CornerRadius = new CornerRadius(11),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(15, 12, 15, 12),
                    Margin = new Thickness(0, 0, 0, 10),
                    Child = cardInner
                };
                card.SetResourceReference(Border.BackgroundProperty, "CardSoftBrush");
                card.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
                stack.Children.Add(card);
            }

            // Quick launch CTA bar at bottom of intro tab
            var ctaRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 2, 0, 6) };
            var goAffix = new Button { Content = RootAffixGuideText.BrowseStarter, Padding = new Thickness(13, 7, 13, 7), Margin = new Thickness(0, 0, 8, 0), FontSize = 12 };
            if (pillStyle != null) goAffix.Style = pillStyle;
            goAffix.Click += (_, _) =>
            {
                starterCheck.IsChecked = true;
                SwitchTab(1);
            };
            var goQuiz = new Button { Content = RootAffixGuideText.StartQuiz, Padding = new Thickness(15, 7, 15, 7), FontSize = 12 };
            if (accentStyle != null) goQuiz.Style = accentStyle;
            goQuiz.Click += (_, _) => SwitchTab(3);
            ctaRow.Children.Add(goAffix);
            ctaRow.Children.Add(goQuiz);
            stack.Children.Add(ctaRow);

            introPanel.Content = stack;
        }

        // ==================== TAB 1 & 2: 前后缀 / 词根 ====================
        void RebuildSubFilters()
        {
            subFilterWrap.Children.Clear();
            var options = (catalogMode == "affix" ? RootAffixGuideText.AffixFilters : RootAffixGuideText.RootFilters)
                .Select(option => (option.Key, option.Label));

            foreach (var (key, label) in options)
            {
                var captured = key;
                var active = catalogGroupFilter == captured;
                var btn = new Button
                {
                    Content = label,
                    FontSize = 11.5,
                    Padding = new Thickness(10, 4, 10, 4),
                    Margin = new Thickness(0, 0, 6, 4),
                    FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal
                };
                if (active && accentStyle != null) btn.Style = accentStyle;
                else if (pillStyle != null) btn.Style = pillStyle;
                btn.Click += (_, _) =>
                {
                    catalogGroupFilter = captured;
                    RebuildSubFilters();
                    RenderCatalogList();
                };
                subFilterWrap.Children.Add(btn);
            }
        }

        void RenderCatalogList()
        {
            catalogListStack.Children.Clear();
            var query = searchBox.Text.Trim();
            var onlyStarter = starterCheck.IsChecked == true;
            var entries = RootAffixGuide.Search(query, category: null, starterOnly: onlyStarter)
                .Where(entry =>
                {
                    if (catalogMode == "root")
                    {
                        if (entry.Category != "root") return false;
                        if (catalogGroupFilter == "STARTER") return entry.IsStarter;
                        if (catalogGroupFilter == "ADVANCED") return !entry.IsStarter && !RootAffixGuide.IsExtended(entry);
                        if (catalogGroupFilter == "EXTENDED") return RootAffixGuide.IsExtended(entry);
                        return true;
                    }
                    if (entry.Category == "root") return false;
                    if (catalogGroupFilter == "ALL") return true;
                    if (catalogGroupFilter == "CORE") return !RootAffixGuide.IsExtended(entry);
                    if (catalogGroupFilter == "EXTENDED") return RootAffixGuide.IsExtended(entry);
                    if (catalogGroupFilter is "prefix" or "suffix") return entry.Category == catalogGroupFilter;
                    return entry.Group == catalogGroupFilter;
                })
                .ToArray();
            if (partEntry != null && currentFocusId == partEntry.Id && (partEntry.Category == "root") == (catalogMode == "root"))
                entries = entries.Prepend(partEntry).ToArray();

            // A word in the search box lists the blocks of its own breakdown first, from either tab.
            if (mnemonics.HandbookEntriesForWord(query) is { } wordMatch)
            {
                var wordIds = wordMatch.Entries.Select(e => e.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
                entries = wordMatch.Entries.Concat(entries.Where(e => !wordIds.Contains(e.Id))).ToArray();
                var wordMatchLine = InputDialog.Text(RootAffixGuideText.WordMatch(query, wordMatch.Formula, wordMatch.Entries.Count));
                wordMatchLine.FontSize = 12.5;
                wordMatchLine.FontWeight = FontWeights.SemiBold;
                wordMatchLine.Margin = new Thickness(2, 0, 0, 8);
                catalogListStack.Children.Add(wordMatchLine);
            }

            if (entries.Length == 0)
            {
                var empty = InputDialog.Text(RootAffixGuideText.EmptyResult);
                empty.Margin = new Thickness(6, 18, 6, 6);
                catalogListStack.Children.Add(empty);
                return;
            }

            // If a specific entry was focused, bring it to the very top so the user sees it immediately.
            if (!string.IsNullOrEmpty(currentFocusId))
            {
                entries = entries
                    .OrderByDescending(e => e.Id.Equals(currentFocusId, StringComparison.OrdinalIgnoreCase))
                    .ToArray();
            }

            pendingCards.Clear();
            catalogScroll.ScrollToVerticalOffset(0);
            foreach (var entry in entries.Take(CardBatch))
            {
                var isFocused = !string.IsNullOrEmpty(currentFocusId) && entry.Id.Equals(currentFocusId, StringComparison.OrdinalIgnoreCase);
                catalogListStack.Children.Add(BuildEntryCard(entry, autoExpandFamily: isFocused, highlighted: isFocused));
            }
            pendingCards.AddRange(entries.Skip(CardBatch));
        }

        UIElement BuildEntryCard(RootAffixEntry entry, bool autoExpandFamily, bool highlighted)
        {
            var cardStack = new StackPanel();
            // 词族 lists every sense of the form; 练这组 practises this entry's own sense.
            var practiceMeaning = entry == partEntry ? partPracticeMeaning ?? "" : entry.Meaning;
            var countKey = entry.Id + "|" + practiceMeaning;
            if (!countCache.TryGetValue(countKey, out var counts))
                countCache[countKey] = counts = (mnemonics.CountMorphemeFamily(entry.PrimaryKey, ""), MorphemeGroupPractice.PracticeCount(mnemonics, entry, practiceMeaning));
            var (familyCount, practiceCount) = counts;

            var topBar = new DockPanel { Margin = new Thickness(0, 0, 0, 5) };
            var rightActions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(rightActions, Dock.Right);

            var familyDrawer = new StackPanel { Margin = new Thickness(0, 8, 0, 0), Visibility = Visibility.Collapsed };
            var familyWords = new WrapPanel();
            var familyLoaded = false;

            void ToggleFamily()
            {
                if (familyDrawer.Visibility == Visibility.Visible)
                {
                    familyDrawer.Visibility = Visibility.Collapsed;
                    return;
                }
                if (!familyLoaded)
                {
                    familyLoaded = true;
                    // The example cards above are already part of the family: list only the rest.
                    var shown = entry.Examples.Select(ex => ex.Word).ToHashSet(StringComparer.OrdinalIgnoreCase);
                    var members = mnemonics.FindMorphemeFamily(entry.PrimaryKey, "", "", lookupMeaning);
                    var rest = members.Where(m => !shown.Contains(m.Word)).ToArray();
                    familyDrawer.Children.Add(familyWords);
                    foreach (var m in rest)
                    {
                        var targetWord = m.Word;
                        var mStack = new StackPanel();
                        var mw = new TextBlock { Text = m.Word, FontSize = 12.5, FontWeight = FontWeights.Bold };
                        mw.SetResourceReference(TextBlock.ForegroundProperty, "AccentDeepBrush");
                        var mm = new TextBlock { Text = m.Meaning, FontSize = 10.5, MaxWidth = 155, TextTrimming = TextTrimming.CharacterEllipsis };
                        mm.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                        mStack.Children.Add(mw);
                        mStack.Children.Add(mm);
                        var mBtn = new Button
                        {
                            Content = mStack,
                            Padding = new Thickness(8, 5, 8, 5),
                            Margin = new Thickness(0, 0, 6, 5),
                            HorizontalContentAlignment = HorizontalAlignment.Left,
                            ToolTip = $"{m.Word}\n{m.Meaning}"
                        };
                        mBtn.Click += (_, _) => JumpWord(targetWord);
                        familyWords.Children.Add(mBtn);
                    }
                }
                if (familyDrawer.Children.Count > 0)
                    familyDrawer.Visibility = Visibility.Visible;
            }

            if (familyCount > 0)
            {
                var famBtn = new Button
                {
                    Content = $"词族 ({familyCount})",
                    FontSize = 11,
                    Padding = new Thickness(9, 3, 9, 3),
                    Margin = new Thickness(0, 0, 6, 0),
                    ToolTip = RootAffixGuideText.FamilyTooltip
                };
                if (pillStyle != null) famBtn.Style = pillStyle;
                famBtn.Click += (_, _) => ToggleFamily();
                rightActions.Children.Add(famBtn);
            }

            if (practiceCount >= 2)
            {
                var practiceBtn = new Button
                {
                    Content = RootAffixGuideText.PracticeButton,
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Padding = new Thickness(10, 3, 10, 3),
                    ToolTip = $"打开「{entry.Form}」同组辨析练习"
                };
                if (accentStyle != null) practiceBtn.Style = accentStyle;
                practiceBtn.Click += (_, _) => JumpPractice(entry.PrimaryKey, practiceMeaning);
                rightActions.Children.Add(practiceBtn);
            }
            topBar.Children.Add(rightActions);

            var leftHead = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            var formTb = new TextBlock
            {
                Text = entry.Form,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = ThemeManager.Res("AccentDeepBrush", "#0A7FB3", "#67D2FF")
            };
            leftHead.Children.Add(formTb);
            leftHead.Children.Add(MainWindow.BuildMorphemeRoleBadge(entry.Role, 10));

            if (entry.IsStarter)
            {
                var starterTag = new Border
                {
                    CornerRadius = new CornerRadius(5),
                    BorderThickness = new Thickness(0.8),
                    Padding = new Thickness(6, 1, 6, 1),
                    Margin = new Thickness(6, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Background = ThemeManager.Hex(ThemeManager.IsDark ? "#123528" : "#E6FAF1"),
                    BorderBrush = ThemeManager.Hex(ThemeManager.IsDark ? "#1E6F50" : "#86EFAC"),
                    Child = new TextBlock
                    {
                        Text = RootAffixGuideText.StarterTag,
                        FontSize = 9.5,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = ThemeManager.Hex(ThemeManager.IsDark ? "#34D399" : "#0E7C55")
                    }
                };
                leftHead.Children.Add(starterTag);
            }
            else if (RootAffixGuide.IsExtended(entry))
            {
                var extendedTag = new Border
                {
                    CornerRadius = new CornerRadius(5),
                    BorderThickness = new Thickness(0.8),
                    Padding = new Thickness(6, 1, 6, 1),
                    Margin = new Thickness(6, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    ToolTip = RootAffixGuideText.ExtendedTooltip,
                    Child = new TextBlock { Text = RootAffixGuideText.ExtendedTag, FontSize = 9.5, FontWeight = FontWeights.SemiBold }
                };
                extendedTag.SetResourceReference(Border.BackgroundProperty, "PillBgBrush");
                extendedTag.SetResourceReference(Border.BorderBrushProperty, "PillBorderBrush");
                ((TextBlock)extendedTag.Child).SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                leftHead.Children.Add(extendedTag);
            }
            topBar.Children.Add(leftHead);
            cardStack.Children.Add(topBar);

            var meaningTb = new TextBlock
            {
                Text = RootAffixGuideText.MeaningLabel + entry.Meaning,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 4)
            };
            meaningTb.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
            cardStack.Children.Add(meaningTb);

            var tipTb = new TextBlock
            {
                Text = RootAffixGuideText.TipLabel + entry.BeginnerTip,
                FontSize = 12,
                LineHeight = 18.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 7)
            };
            tipTb.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
            cardStack.Children.Add(tipTb);

            // Familiar examples row
            var exWrap = new WrapPanel();
            foreach (var ex in entry.Examples)
            {
                var target = ex.Word;
                var exStack = new StackPanel();
                var row1 = new StackPanel { Orientation = Orientation.Horizontal };
                row1.Children.Add(new TextBlock
                {
                    Text = ex.Word,
                    FontSize = 12.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = ThemeManager.Res("AccentDeepBrush", "#0A7FB3", "#67D2FF")
                });
                var meanInline = new TextBlock
                {
                    Text = "  " + ex.Meaning,
                    FontSize = 11,
                    VerticalAlignment = VerticalAlignment.Center
                };
                meanInline.SetResourceReference(TextBlock.ForegroundProperty, "InkBrush");
                row1.Children.Add(meanInline);
                var formInline = new TextBlock
                {
                    Text = ex.Formula,
                    FontSize = 10.5,
                    Margin = new Thickness(0, 1.5, 0, 0)
                };
                formInline.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                exStack.Children.Add(row1);
                exStack.Children.Add(formInline);

                var exBtn = new Button
                {
                    Content = exStack,
                    Padding = new Thickness(9, 5, 9, 5),
                    Margin = new Thickness(0, 0, 7, 5),
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    ToolTip = $"点击在主界面查看「{ex.Word}」"
                };
                exBtn.Click += (_, _) => JumpWord(target);
                exWrap.Children.Add(exBtn);
            }
            cardStack.Children.Add(exWrap);
            cardStack.Children.Add(familyDrawer);

            if (autoExpandFamily && familyCount > 0)
                ToggleFamily();

            var card = new Border
            {
                CornerRadius = new CornerRadius(11),
                BorderThickness = new Thickness(highlighted ? 1.6 : 1),
                Padding = new Thickness(14, 11, 14, 10),
                Margin = new Thickness(0, 0, 0, 9),
                Child = cardStack
            };
            card.SetResourceReference(Border.BackgroundProperty, highlighted ? "SelectedBgBrush" : "CardSoftBrush");
            card.SetResourceReference(Border.BorderBrushProperty, highlighted ? "AccentBrush" : "BorderBrush");
            return card;
        }

        // ==================== TAB 3: 入门小测 ====================
        var quizScope = "starter";
        IReadOnlyList<RootAffixQuizQuestion> quizQuestions = [];
        var quizIndex = 0;
        var quizCorrect = 0;
        var quizAnswered = false;
        var quizSelectedIdx = -1;
        var quizFinished = false;

        var quizTopBar = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        var quizScopeWrap = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        var quizRestartBtn = new Button { Content = RootAffixGuideText.NewRound, FontSize = 11.5, Padding = new Thickness(10, 4, 10, 4) };
        if (pillStyle != null) quizRestartBtn.Style = pillStyle;
        DockPanel.SetDock(quizRestartBtn, Dock.Right);
        quizTopBar.Children.Add(quizRestartBtn);
        quizTopBar.Children.Add(quizScopeWrap);
        Grid.SetRow(quizTopBar, 0);
        quizPanel.Children.Add(quizTopBar);

        var quizBody = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        Grid.SetRow(quizBody, 1);
        quizPanel.Children.Add(quizBody);

        IReadOnlyList<string> QuizMistakeIds() =>
            mistakeBook == null ? [] : RootAffixGuide.MistakeEntryIds(
                mistakeBook.List(MistakeBookStore.CategoryMorpheme).Where(i => !i.IsReviewedToday()));

        void SaveQuizProgress()
        {
            if (quizProgress == null) return;
            if (quizFinished || quizQuestions.Count == 0) quizProgress.Clear();
            else quizProgress.Save(new RootAffixQuizProgress(quizScope, quizQuestions, quizIndex, quizCorrect, quizAnswered ? quizSelectedIdx : -1));
        }

        void RebuildQuizScopes()
        {
            quizScopeWrap.Children.Clear();
            var missed = QuizMistakeIds().Count;
            var scopes = RootAffixGuideText.QuizScopes.Select(option => (option.Key, option.Label)).ToList();
            if (missed > 0 || quizScope == "mistakes") scopes.Add(("mistakes", $"{RootAffixGuideText.MistakeScope} ({missed})"));
            foreach (var (key, label) in scopes)
            {
                var captured = key;
                var active = quizScope == captured;
                var btn = new Button
                {
                    Content = label,
                    FontSize = 11.5,
                    Padding = new Thickness(10, 4, 10, 4),
                    Margin = new Thickness(0, 0, 6, 4),
                    FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal
                };
                if (captured == "mistakes") btn.ToolTip = RootAffixGuideText.MistakeScopeTooltip;
                if (active && accentStyle != null) btn.Style = accentStyle;
                else if (pillStyle != null) btn.Style = pillStyle;
                btn.Click += (_, _) =>
                {
                    quizScope = captured;
                    StartQuiz();
                };
                quizScopeWrap.Children.Add(btn);
            }
        }

        void StartQuiz()
        {
            quizQuestions = quizScope == "mistakes"
                ? (mistakeBook == null ? [] : RootAffixGuide.BuildMistakeQuiz(mistakeBook.List(MistakeBookStore.CategoryMorpheme), mistakeQuizCount))
                : RootAffixGuide.BuildStarterQuiz(quizScope, 8, onlyEntryIds: QuizMistakeIds());
            if (quizQuestions.Count == 0 && quizScope == "mistakes")
            {
                // Nothing left to review: go back to the starter set.
                quizScope = "starter";
                quizQuestions = RootAffixGuide.BuildStarterQuiz(quizScope, 8, onlyEntryIds: QuizMistakeIds());
            }
            quizIndex = 0;
            quizCorrect = 0;
            quizAnswered = false;
            quizSelectedIdx = -1;
            quizFinished = false;
            SaveQuizProgress();
            RebuildQuizScopes();
            RenderQuiz();
        }

        // Continue an unfinished round from the last visit.
        bool ResumeQuiz()
        {
            if (quizProgress?.Load() is not { } saved) return false;
            quizScope = saved.Scope;
            quizQuestions = saved.Questions;
            quizIndex = saved.Index;
            quizCorrect = saved.Correct;
            quizAnswered = saved.Selected >= 0;
            quizSelectedIdx = saved.Selected;
            quizFinished = false;
            RebuildQuizScopes();
            RenderQuiz();
            return true;
        }

        void AnswerQuiz(int idx)
        {
            if (quizFinished || quizAnswered || quizIndex >= quizQuestions.Count) return;
            quizAnswered = true;
            quizSelectedIdx = idx;
            var question = quizQuestions[quizIndex];
            var entry = RootAffixGuide.FindById(question.EntryId);
            if (idx == question.CorrectIndex)
            {
                quizCorrect++;
                if (entry != null) mistakeBook?.RecordRight(RootAffixGuide.MistakeLabel(entry), MistakeBookStore.CategoryMorpheme);
            }
            else if (entry != null && mistakeBook != null)
            {
                try
                {
                    // Keep the options shown, so the review asks this question the same way.
                    mistakeBook.RecordWrong(RootAffixGuide.MistakeLabel(entry), MistakeBookStore.CategoryMorpheme,
                        question.Options[idx], question.Prompt, "正确答案：" + question.Options[question.CorrectIndex],
                        MistakeBookStore.GuideItemPrefix + entry.Id,
                        question.Options, question.Options[question.CorrectIndex], "text");
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException) { }
            }
            SaveQuizProgress();
            if (idx != question.CorrectIndex) RebuildQuizScopes();
            RenderQuiz();
        }

        void AdvanceQuiz()
        {
            if (quizFinished)
            {
                StartQuiz();
                return;
            }
            if (!quizAnswered) return;
            quizIndex++;
            quizAnswered = false;
            quizSelectedIdx = -1;
            if (quizIndex >= quizQuestions.Count) quizFinished = true;
            SaveQuizProgress();
            if (quizFinished) RebuildQuizScopes();
            RenderQuiz();
        }

        void RenderQuiz()
        {
            var stack = new StackPanel();
            if (quizFinished)
            {
                var doneCard = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
                var title = new TextBlock
                {
                    Text = RootAffixGuideText.QuizResult(quizCorrect, quizQuestions.Count),
                    FontSize = 20,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(0, 0, 0, 8)
                };
                title.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
                var tip = InputDialog.Text(RootAffixGuideText.QuizAdvice(quizCorrect >= quizQuestions.Count - 1));
                tip.FontSize = 13;
                tip.Margin = new Thickness(0, 0, 0, 14);
                var retryBtn = new Button { Content = RootAffixGuideText.AnotherRound, Padding = new Thickness(18, 8, 18, 8), HorizontalAlignment = HorizontalAlignment.Left };
                if (accentStyle != null) retryBtn.Style = accentStyle;
                retryBtn.Click += (_, _) => StartQuiz();
                doneCard.Children.Add(title);
                doneCard.Children.Add(tip);
                doneCard.Children.Add(retryBtn);

                var doneBorder = new Border
                {
                    CornerRadius = new CornerRadius(12),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(20, 18, 20, 18),
                    Child = doneCard
                };
                doneBorder.SetResourceReference(Border.BackgroundProperty, "CardSoftBrush");
                doneBorder.SetResourceReference(Border.BorderBrushProperty, "PillBorderBrush");
                stack.Children.Add(doneBorder);
                quizBody.Content = stack;
                return;
            }

            if (quizQuestions.Count == 0)
            {
                quizBody.Content = InputDialog.Text("暂无题目。");
                return;
            }

            var q = quizQuestions[quizIndex];
            var qCardInner = new StackPanel();
            var metaRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            var scoreTb = new TextBlock
            {
                Text = $"已答对 {quizCorrect} / {quizIndex + (quizAnswered ? 1 : 0)}",
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeManager.Res("AccentDeepBrush", "#0A7FB3", "#67D2FF")
            };
            DockPanel.SetDock(scoreTb, Dock.Right);
            metaRow.Children.Add(scoreTb);
            var stepTb = new TextBlock
            {
                Text = RootAffixGuideText.QuizProgress(quizIndex + 1, quizQuestions.Count),
                FontSize = 11.5
            };
            stepTb.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
            metaRow.Children.Add(stepTb);
            qCardInner.Children.Add(metaRow);

            var badgeRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            var formPill = new Border
            {
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(11, 4, 11, 4),
                Child = new TextBlock
                {
                    Text = q.BadgeForm,
                    FontSize = 18,
                    FontWeight = FontWeights.Bold,
                    Foreground = ThemeManager.Res("AccentDeepBrush", "#0A7FB3", "#67D2FF")
                }
            };
            formPill.SetResourceReference(Border.BackgroundProperty, "PillBgBrush");
            formPill.SetResourceReference(Border.BorderBrushProperty, "PillBorderBrush");
            badgeRow.Children.Add(formPill);
            badgeRow.Children.Add(MainWindow.BuildMorphemeRoleBadge(q.BadgeRole, 10.5));
            qCardInner.Children.Add(badgeRow);

            var promptTb = new TextBlock
            {
                Text = q.Prompt,
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                LineHeight = 24,
                TextWrapping = TextWrapping.Wrap
            };
            promptTb.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
            qCardInner.Children.Add(promptTb);

            var qBorder = new Border
            {
                CornerRadius = new CornerRadius(12),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(18, 15, 18, 15),
                Margin = new Thickness(0, 0, 0, 12),
                Child = qCardInner
            };
            qBorder.SetResourceReference(Border.BackgroundProperty, "CardSoftBrush");
            qBorder.SetResourceReference(Border.BorderBrushProperty, "PillBorderBrush");
            stack.Children.Add(qBorder);

            for (var i = 0; i < q.Options.Count; i++)
            {
                var optIdx = i;
                var optRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                optRow.Children.Add(new TextBlock
                {
                    Text = $"{i + 1}.",
                    FontSize = 13.5,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(0, 0, 10, 0),
                    Foreground = ThemeManager.Res("AccentDeepBrush", "#0A7FB3", "#67D2FF")
                });
                var optText = new TextBlock
                {
                    Text = q.Options[i],
                    FontSize = 14,
                    TextWrapping = TextWrapping.Wrap
                };
                optText.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
                optRow.Children.Add(optText);

                var optBtn = new Button
                {
                    Content = optRow,
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Padding = new Thickness(14, 11, 14, 11),
                    Margin = new Thickness(0, 0, 0, 8),
                    BorderThickness = new Thickness(1.2)
                };
                if (quizAnswered)
                {
                    if (optIdx == q.CorrectIndex)
                    {
                        optBtn.Background = ThemeManager.Hex(ThemeManager.IsDark ? "#123528" : "#E6FAF1");
                        optBtn.BorderBrush = ThemeManager.Hex(ThemeManager.IsDark ? "#1E6F50" : "#5AD1A4");
                    }
                    else if (optIdx == quizSelectedIdx)
                    {
                        optBtn.Background = ThemeManager.Hex(ThemeManager.IsDark ? "#3A1A22" : "#FFF1F3");
                        optBtn.BorderBrush = ThemeManager.Hex(ThemeManager.IsDark ? "#8A3346" : "#F5A3B2");
                    }
                }
                optBtn.Click += (_, _) => AnswerQuiz(optIdx);
                stack.Children.Add(optBtn);
            }

            if (quizAnswered)
            {
                var isRight = quizSelectedIdx == q.CorrectIndex;
                var expStack = new StackPanel();
                expStack.Children.Add(new TextBlock
                {
                    Text = (isRight ? RootAffixGuideText.RightPrefix : RootAffixGuideText.WrongPrefix) + " " + q.Explanation,
                    FontSize = 12.5,
                    LineHeight = 20,
                    FontWeight = FontWeights.SemiBold,
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = ThemeManager.Hex(isRight
                        ? (ThemeManager.IsDark ? "#34D399" : "#0E7C55")
                        : (ThemeManager.IsDark ? "#FB7185" : "#C4253F"))
                });
                if (q.RelatedWords.Count > 0)
                {
                    var relWrap = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
                    var relLbl = InputDialog.Text(RootAffixGuideText.ExampleWordsLabel, status: true);
                    relLbl.VerticalAlignment = VerticalAlignment.Center;
                    relLbl.Margin = new Thickness(0, 0, 6, 4);
                    relWrap.Children.Add(relLbl);
                    foreach (var w in q.RelatedWords.Take(4))
                    {
                        var target = w;
                        var wBtn = new Button { Content = target, FontSize = 11, Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(0, 0, 6, 4) };
                        if (pillStyle != null) wBtn.Style = pillStyle;
                        wBtn.Click += (_, _) => JumpWord(target);
                        relWrap.Children.Add(wBtn);
                    }
                    expStack.Children.Add(relWrap);
                }

                var expBorder = new Border
                {
                    CornerRadius = new CornerRadius(10),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(13, 10, 13, 10),
                    Margin = new Thickness(0, 4, 0, 10),
                    Child = expStack
                };
                expBorder.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
                expBorder.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
                stack.Children.Add(expBorder);

                var nextBtn = new Button
                {
                    Content = quizIndex + 1 < quizQuestions.Count ? RootAffixGuideText.NextQuestion : RootAffixGuideText.ShowResult,
                    Padding = new Thickness(18, 8, 18, 8),
                    HorizontalAlignment = HorizontalAlignment.Right
                };
                if (accentStyle != null) nextBtn.Style = accentStyle;
                nextBtn.Click += (_, _) => AdvanceQuiz();
                stack.Children.Add(nextBtn);
            }

            quizBody.Content = stack;
        }

        quizRestartBtn.Click += (_, _) => StartQuiz();

        // Tab switching
        void SwitchTab(int index)
        {
            activeTab = index;
            for (var i = 0; i < tabButtons.Count; i++)
            {
                var btn = tabButtons[i];
                var active = i == index;
                btn.SetResourceReference(Control.BackgroundProperty, active ? "SurfaceBrush" : "CardSoftBrush");
                btn.Foreground = active
                    ? ThemeManager.Res("AccentDeepBrush", "#0A7FB3", "#67D2FF")
                    : ThemeManager.Res("MutedBrush", "#5B7A91", "#9AB3C7");
                btn.FontWeight = active ? FontWeights.Bold : FontWeights.Medium;
            }
            introPanel.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
            catalogPanel.Visibility = index is 1 or 2 ? Visibility.Visible : Visibility.Collapsed;
            quizPanel.Visibility = index == 3 ? Visibility.Visible : Visibility.Collapsed;

            if (index is 1 or 2)
            {
                var nextMode = index == 1 ? "affix" : "root";
                if (catalogMode != nextMode)
                {
                    catalogMode = nextMode;
                    catalogGroupFilter = "ALL";
                }
                RebuildSubFilters();
                RenderCatalogList();
            }
            else if (index == 3 && quizQuestions.Count == 0)
            {
                if (openMistakeQuiz && QuizMistakeIds().Count > 0)
                {
                    openMistakeQuiz = false;
                    quizScope = "mistakes";
                    StartQuiz();
                }
                else if (!ResumeQuiz()) StartQuiz();
            }
        }

        var tabLabels = RootAffixGuideText.Tabs;
        for (var i = 0; i < tabLabels.Count; i++)
        {
            var idx = i;
            var btn = new Button
            {
                Content = tabLabels[i],
                Padding = new Thickness(14, 6, 14, 6),
                BorderThickness = new Thickness(0),
                FontSize = 12.5
            };
            btn.Click += (_, _) =>
            {
                currentFocusId = null;
                SwitchTab(idx);
            };
            tabButtons.Add(btn);
            tabBarInner.Children.Add(btn);
        }

        // Typing refreshes the list once the user pauses, not on every keystroke.
        var searchDelay = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
        searchDelay.Tick += (_, _) =>
        {
            searchDelay.Stop();
            if (activeTab is 1 or 2) RenderCatalogList();
        };
        searchBox.TextChanged += (_, _) =>
        {
            searchDelay.Stop();
            searchDelay.Start();
        };
        starterCheck.Checked += (_, _) => { if (activeTab is 1 or 2) RenderCatalogList(); };
        starterCheck.Unchecked += (_, _) => { if (activeTab is 1 or 2) RenderCatalogList(); };

        dialog.PreviewKeyDown += (_, e) =>
        {
            if (activeTab != 3) return;
            if (e.Key is Key.Enter or Key.Space && (quizAnswered || quizFinished))
            {
                e.Handled = true;
                if (!e.IsRepeat) AdvanceQuiz();
                return;
            }
            if (!quizAnswered && !quizFinished && Keyboard.Modifiers == ModifierKeys.None)
            {
                var pick = e.Key switch
                {
                    Key.D1 or Key.NumPad1 => 0,
                    Key.D2 or Key.NumPad2 => 1,
                    Key.D3 or Key.NumPad3 => 2,
                    Key.D4 or Key.NumPad4 => 3,
                    _ => -1
                };
                if (pick >= 0 && pick < 4)
                {
                    e.Handled = true;
                    if (!e.IsRepeat) AnswerQuiz(pick);
                }
            }
        };

        BuildIntroTab();
        if (openMistakeQuiz)
        {
            SwitchTab(3);
        }
        else if (partEntry != null)
        {
            SwitchTab(partEntry.Category == "root" ? 2 : 1);
        }
        else if (!string.IsNullOrWhiteSpace(focusEntryId) && RootAffixGuide.FindById(focusEntryId) is { } targetEntry)
        {
            SwitchTab(targetEntry.Category == "root" ? 2 : 1);
        }
        else
        {
            SwitchTab(0);
        }

        return dialog;
    }
}
