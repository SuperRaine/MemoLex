using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using MemoLex.Core;
using MemoLex.Services;

namespace MemoLex.Desktop;

/// <summary>
/// Interactive look-alike quiz dialog: supports 看义选词, 看词选义, 拼写区分 and 混合抽测,
/// reveals pairwise highlighted letter differences and memory hooks after each answer,
/// records results back to 「我的形近词」, and supports one-click retry of missed items.
/// </summary>
internal static class ConfusionQuizDialog
{
    internal static Window Build(
        Window owner,
        ConfusionQuizRound initialRound,
        Func<string, Task<ConfusionQuizRound?>> rebuildRound,
        Func<IReadOnlyList<ConfusionQuizQuestion>, string, Task<ConfusionQuizRound?>> rebuildRetry,
        Func<string, EnglishAccent, Task>? speak,
        Action<string>? lookupWord,
        Action<string, string>? openContrast,
        UserConfusionStore? myConfusions,
        Action<string>? onModeChanged = null)
    {
        var dialog = InputDialog.Shell(owner, initialRound.Title, out _);
        dialog.Width = 780;
        dialog.Height = Math.Min(690, Math.Max(540, SystemParameters.WorkArea.Height - 54));
        dialog.MinWidth = 620;
        dialog.MinHeight = 500;
        dialog.SizeToContent = SizeToContent.Manual;
        dialog.ResizeMode = ResizeMode.CanResize;
        System.Windows.Shell.WindowChrome.GetWindowChrome(dialog).ResizeBorderThickness = new Thickness(6);

        var pillStyle = Application.Current?.TryFindResource("PillButton") as Style;
        var accentStyle = Application.Current?.TryFindResource("AccentButton") as Style;

        var root = new Grid { Margin = new Thickness(22, 16, 22, 18) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 0: header
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 1: mode bar
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 2: question prompt card
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 3: options + diff / summary
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 4: footer
        InputDialog.SetBody(dialog, root);

        // 0. Header
        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        var headerRight = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(headerRight, Dock.Right);

        var scoreBadgeText = new TextBlock { FontSize = 11.5, FontWeight = FontWeights.SemiBold };
        scoreBadgeText.SetResourceReference(TextBlock.ForegroundProperty, "AccentDeepBrush");
        var scoreBadge = new Border
        {
            CornerRadius = new CornerRadius(11),
            Padding = new Thickness(10, 4, 10, 4),
            Margin = new Thickness(0, 0, 8, 0),
            BorderThickness = new Thickness(1),
            VerticalAlignment = VerticalAlignment.Center,
            Child = scoreBadgeText
        };
        scoreBadge.SetResourceReference(Border.BackgroundProperty, "PillBgBrush");
        scoreBadge.SetResourceReference(Border.BorderBrushProperty, "PillBorderBrush");

        var restartBtn = new Button { Content = "重新出题", FontSize = 11.5, Padding = new Thickness(11, 5, 11, 5) };
        if (pillStyle != null) restartBtn.Style = pillStyle;
        headerRight.Children.Add(scoreBadge);
        headerRight.Children.Add(restartBtn);
        header.Children.Add(headerRight);

        var titleStack = new StackPanel();
        var titleText = new TextBlock { Text = initialRound.Title, FontSize = 19.5, FontWeight = FontWeights.Bold };
        titleText.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
        var subtitleText = InputDialog.Text("");
        subtitleText.FontSize = 11.5;
        subtitleText.Margin = new Thickness(0, 2, 0, 0);
        titleStack.Children.Add(titleText);
        titleStack.Children.Add(subtitleText);
        header.Children.Add(titleStack);
        Grid.SetRow(header, 0);
        root.Children.Add(header);

        // 1. Mode Switcher Bar
        var modeBarBorder = new Border
        {
            CornerRadius = new CornerRadius(9),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(3),
            Margin = new Thickness(0, 0, 0, 11),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        modeBarBorder.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
        modeBarBorder.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
        var modeBar = new StackPanel { Orientation = Orientation.Horizontal };
        var modeOrder = new[]
        {
            ConfusionQuizMode.MeaningToWord,
            ConfusionQuizMode.WordToMeaning,
            ConfusionQuizMode.Spelling,
            ConfusionQuizMode.Mixed
        };
        var modeButtons = new Dictionary<string, Button>();
        foreach (var m in modeOrder)
        {
            var btn = new Button
            {
                Content = ConfusionQuizMode.Label(m),
                FontSize = 11.5,
                Padding = new Thickness(11, 4, 11, 4),
                Margin = new Thickness(0, 0, 3, 0),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand
            };
            modeButtons[m] = btn;
            modeBar.Children.Add(btn);
        }
        modeBarBorder.Child = modeBar;
        Grid.SetRow(modeBarBorder, 1);
        root.Children.Add(modeBarBorder);

        // 2. Question prompt card
        var promptCard = new Border
        {
            CornerRadius = new CornerRadius(12),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(18, 13, 18, 13),
            Margin = new Thickness(0, 0, 0, 11)
        };
        promptCard.SetResourceReference(Border.BackgroundProperty, "CardSoftBrush");
        promptCard.SetResourceReference(Border.BorderBrushProperty, "PillBorderBrush");

        var promptStack = new StackPanel();
        var promptTop = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
        var promptBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(promptBtns, Dock.Right);

        var speakBtn = new Button { Content = "朗读", FontSize = 11, Padding = new Thickness(9, 3, 9, 3), Margin = new Thickness(0, 0, 6, 0), ToolTip = "朗读当前单词" };
        if (pillStyle != null) speakBtn.Style = pillStyle;
        var hintBtn = new Button { Content = "提示", FontSize = 11, Padding = new Thickness(9, 3, 9, 3), ToolTip = "查看音标/拼写线索并朗读发音（快捷键 H）" };
        if (pillStyle != null) hintBtn.Style = pillStyle;
        promptBtns.Children.Add(speakBtn);
        promptBtns.Children.Add(hintBtn);
        promptTop.Children.Add(promptBtns);

        var stepLabel = new TextBlock { FontSize = 11.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
        stepLabel.SetResourceReference(TextBlock.ForegroundProperty, "AccentDeepBrush");
        promptTop.Children.Add(stepLabel);
        promptStack.Children.Add(promptTop);

        var questionText = new TextBlock
        {
            FontSize = 18.5,
            FontWeight = FontWeights.Bold,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 27
        };
        questionText.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
        promptStack.Children.Add(questionText);

        var hintText = new TextBlock
        {
            FontSize = 12,
            Margin = new Thickness(0, 6, 0, 0),
            TextWrapping = TextWrapping.Wrap,
            Visibility = Visibility.Collapsed
        };
        hintText.SetResourceReference(TextBlock.ForegroundProperty, "AccentDeepBrush");
        promptStack.Children.Add(hintText);

        var feedbackPanel = new StackPanel { Margin = new Thickness(0, 7, 0, 0), Visibility = Visibility.Collapsed };
        var feedbackText = new TextBlock { FontSize = 12.5, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
        var feedbackAddWrap = new WrapPanel { Margin = new Thickness(0, 6, 0, 0), Visibility = Visibility.Collapsed };
        feedbackPanel.Children.Add(feedbackText);
        feedbackPanel.Children.Add(feedbackAddWrap);
        promptStack.Children.Add(feedbackPanel);

        promptCard.Child = promptStack;
        Grid.SetRow(promptCard, 2);
        root.Children.Add(promptCard);

        // 3. Body scroll: options / spelling + diff reveal panel / summary panel
        var bodyStack = new StackPanel { Margin = new Thickness(0, 0, 4, 0) };
        var optionsGrid = new UniformGrid { Columns = 2, VerticalAlignment = VerticalAlignment.Top };
        var spellingPanel = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(2, 4, 2, 4) };
        var spellingCompletedWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 7), Visibility = Visibility.Collapsed };
        var spellingHintText = new TextBlock { FontSize = 13.5, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        spellingHintText.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
        var spellingRow = new DockPanel();
        var spellingSkipBtn = new Button { Content = "下一个词 →", Padding = new Thickness(12, 7, 12, 7), Margin = new Thickness(6, 0, 0, 0), FontSize = 12, Visibility = Visibility.Collapsed };
        if (pillStyle != null) spellingSkipBtn.Style = pillStyle;
        DockPanel.SetDock(spellingSkipBtn, Dock.Right);
        var spellingCheckBtn = new Button { Content = "检查", Padding = new Thickness(18, 7, 18, 7), Margin = new Thickness(8, 0, 0, 0), FontSize = 12.5 };
        if (accentStyle != null) spellingCheckBtn.Style = accentStyle;
        DockPanel.SetDock(spellingCheckBtn, Dock.Right);
        var spellingBox = new TextBox { FontSize = 18, Padding = new Thickness(10, 6, 10, 6), VerticalContentAlignment = VerticalAlignment.Center };
        spellingRow.Children.Add(spellingSkipBtn);
        spellingRow.Children.Add(spellingCheckBtn);
        spellingRow.Children.Add(spellingBox);
        spellingPanel.Children.Add(spellingCompletedWrap);
        spellingPanel.Children.Add(spellingHintText);
        spellingPanel.Children.Add(spellingRow);

        var diffRevealHost = new StackPanel { Margin = new Thickness(0, 10, 0, 4), Visibility = Visibility.Collapsed };
        var summaryHost = new StackPanel { Visibility = Visibility.Collapsed };

        bodyStack.Children.Add(optionsGrid);
        bodyStack.Children.Add(spellingPanel);
        bodyStack.Children.Add(diffRevealHost);
        bodyStack.Children.Add(summaryHost);

        var bodyScroll = new ScrollViewer
        {
            Content = bodyStack,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        Grid.SetRow(bodyScroll, 3);
        root.Children.Add(bodyScroll);

        // 4. Footer
        var footer = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
        var footerActions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(footerActions, Dock.Right);

        var retryMissedBtn = new Button { Content = "重练本轮错题", Padding = new Thickness(14, 7, 14, 7), FontSize = 12.5, Margin = new Thickness(0, 0, 8, 0), Visibility = Visibility.Collapsed };
        if (accentStyle != null) retryMissedBtn.Style = accentStyle;

        var nextBtn = new Button { Content = "下一题 →", Padding = new Thickness(18, 7, 18, 7), FontSize = 12.5, Visibility = Visibility.Collapsed };
        if (accentStyle != null) nextBtn.Style = accentStyle;

        footerActions.Children.Add(retryMissedBtn);
        footerActions.Children.Add(nextBtn);
        footer.Children.Add(footerActions);

        var footerHint = InputDialog.Text("");
        footerHint.FontSize = 11;
        footerHint.VerticalAlignment = VerticalAlignment.Center;
        footer.Children.Add(footerHint);
        Grid.SetRow(footer, 4);
        root.Children.Add(footer);

        // Quiz state
        var round = initialRound;
        var currentMode = ConfusionQuizMode.Normalize(initialRound.Mode);
        var currentIndex = 0;
        var firstTryCorrect = 0;
        var answered = false;
        var missedCurrent = false;
        var recordedResult = false;
        var spellingAttempts = 0;
        var spellingStepIndex = 0;
        var spellingStepMissed = false;
        var spellingStepRevealed = false;
        var completedSpellingSteps = new List<(ConfusionSpellingStep Step, bool Missed)>();
        var missedSpellingWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var masteredSpellingWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var wrongPickedWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var missedQuestions = new List<ConfusionQuizQuestion>();
        var finished = false;
        var busyRebuilding = false;
        string? lastWrongPartner = null;

        ConfusionQuizQuestion? CurrentQuestion() =>
            finished || currentIndex >= round.Questions.Length ? null : round.Questions[currentIndex];

        static ConfusionSpellingStep[] GetSpellingSteps(ConfusionQuizQuestion q) =>
            q.SpellingSteps is { Length: > 0 } steps
                ? steps
                : [new ConfusionSpellingStep(q.AnswerWord, q.AnswerPhonetic, q.AnswerMeaning, q.PromptMeaning, q.SpellingHint)];

        ConfusionSpellingStep CurrentSpellingStep(ConfusionQuizQuestion q)
        {
            var steps = GetSpellingSteps(q);
            return steps[Math.Clamp(spellingStepIndex, 0, steps.Length - 1)];
        }

        void ResetQuestionProgress()
        {
            answered = false;
            missedCurrent = false;
            recordedResult = false;
            spellingAttempts = 0;
            spellingStepIndex = 0;
            spellingStepMissed = false;
            spellingStepRevealed = false;
            completedSpellingSteps.Clear();
            missedSpellingWords.Clear();
            masteredSpellingWords.Clear();
            wrongPickedWords.Clear();
            lastWrongPartner = null;
            spellingBox.Text = "";
            hintText.Visibility = Visibility.Collapsed;
            feedbackPanel.Visibility = Visibility.Collapsed;
        }

        void StyleModeBar()
        {
            foreach (var (m, btn) in modeButtons)
            {
                var active = m == currentMode;
                btn.SetResourceReference(Control.BackgroundProperty, active ? "SelectedBgBrush" : "SurfaceBrush");
                btn.SetResourceReference(Control.BorderBrushProperty, active ? "AccentBrush" : "SurfaceBrush");
                btn.SetResourceReference(Control.ForegroundProperty, active ? "AccentDeepBrush" : "MutedBrush");
                btn.FontWeight = active ? FontWeights.Bold : FontWeights.Normal;
                btn.IsEnabled = !busyRebuilding;
            }
        }

        void LoadRound(ConfusionQuizRound nextRound)
        {
            round = nextRound;
            currentMode = ConfusionQuizMode.Normalize(nextRound.Mode);
            dialog.Title = nextRound.Title;
            titleText.Text = nextRound.Title;
            currentIndex = 0;
            firstTryCorrect = 0;
            missedQuestions.Clear();
            finished = false;
            ResetQuestionProgress();
            Render();
            bodyScroll.ScrollToTop();
        }

        Button BuildAddPairToggle(string first, string second, bool quizStyle)
        {
            var added = myConfusions != null && myConfusions.Contains(first, second);
            var btn = new Button
            {
                FontSize = 11,
                Padding = new Thickness(9, 3, 9, 3),
                Margin = new Thickness(0, 0, 6, 0)
            };
            if (pillStyle != null) btn.Style = pillStyle;
            void Refresh()
            {
                if (quizStyle)
                {
                    btn.Content = added
                        ? UserConfusionText.QuizAdded(first, second)
                        : UserConfusionText.QuizAdd(first, second);
                }
                else
                {
                    btn.Content = added ? UserConfusionText.Added : UserConfusionText.Add;
                }
                btn.ToolTip = added ? UserConfusionText.AddedTooltip : UserConfusionText.AddTooltip;
            }
            btn.Click += (_, _) =>
            {
                if (myConfusions == null) return;
                added = myConfusions.Toggle(first, second);
                Refresh();
            };
            Refresh();
            return btn;
        }

        Border BuildDiffCard(ConfusionQuizQuestion q)
        {
            var isDark = ThemeManager.IsDark;
            var stack = new StackPanel();

            var top = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            var rightBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(rightBtns, Dock.Right);

            if (myConfusions != null && q.SourcePartners.Length > 0 && !myConfusions.Contains(q.AnswerWord, q.SourcePartners[0]))
                rightBtns.Children.Add(BuildAddPairToggle(q.AnswerWord, q.SourcePartners[0], quizStyle: false));

            if (openContrast != null && q.SourcePartners.Length > 0)
            {
                var cmpBtn = new Button { Content = UserConfusionText.Compare, FontSize = 11, Padding = new Thickness(9, 3, 9, 3), Margin = new Thickness(0, 0, 6, 0) };
                if (pillStyle != null) cmpBtn.Style = pillStyle;
                cmpBtn.Click += (_, _) => { dialog.Close(); openContrast(q.AnswerWord, q.SourcePartners[0]); };
                rightBtns.Children.Add(cmpBtn);
            }
            if (lookupWord != null)
            {
                var lookBtn = new Button { Content = "查词", FontSize = 11, Padding = new Thickness(9, 3, 9, 3) };
                if (pillStyle != null) lookBtn.Style = pillStyle;
                lookBtn.Click += (_, _) => { dialog.Close(); lookupWord(q.AnswerWord); };
                rightBtns.Children.Add(lookBtn);
            }
            top.Children.Add(rightBtns);

            var title = new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(q.GroupAnchor) ? "形近字母对比" : $"形近对比 · {q.GroupAnchor}",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center
            };
            title.SetResourceReference(TextBlock.ForegroundProperty, "AccentDeepBrush");
            top.Children.Add(title);
            stack.Children.Add(top);

            for (var i = 0; i < q.Diffs.Length; i++)
            {
                var diff = q.Diffs[i];
                var pairStack = new StackPanel { Margin = new Thickness(0, i == 0 ? 0 : 8, 0, 0) };

                // Highlighted letter difference banner
                var diffGrid = new Grid();
                diffGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                diffGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                diffGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var leftHl = WordContrastDialog.BuildHighlightedWordElement(diff.AnswerSpans, isTarget: true, isDark, fontSize: 16.5);
                var vs = new TextBlock { Text = "↔", FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(12, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
                vs.SetResourceReference(TextBlock.ForegroundProperty, "SubtleBrush");
                var rightHl = WordContrastDialog.BuildHighlightedWordElement(diff.PartnerSpans, isTarget: false, isDark, fontSize: 16.5);
                Grid.SetColumn(leftHl, 0);
                Grid.SetColumn(vs, 1);
                Grid.SetColumn(rightHl, 2);
                diffGrid.Children.Add(leftHl);
                diffGrid.Children.Add(vs);
                diffGrid.Children.Add(rightHl);

                var banner = new Border
                {
                    Child = diffGrid,
                    CornerRadius = new CornerRadius(8),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(11, 7, 11, 7),
                    Margin = new Thickness(0, 0, 0, 7),
                    Background = ThemeManager.Hex(isDark ? "#132634" : "#F8FCFF"),
                    BorderBrush = ThemeManager.Hex(isDark ? "#254960" : "#CDE6F7")
                };
                pairStack.Children.Add(banner);

                // Two-column meaning + hook comparison
                var cols = new Grid();
                cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
                cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                Border SideBox(string word, string meaning, string hook, bool isAnswer)
                {
                    var s = new StackPanel();
                    var wTb = new TextBlock { Text = word, FontSize = 12.5, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 3) };
                    wTb.SetResourceReference(TextBlock.ForegroundProperty, isAnswer ? "AccentDeepBrush" : "InkStrongBrush");
                    s.Children.Add(wTb);
                    if (!string.IsNullOrWhiteSpace(meaning))
                    {
                        var mTb = new TextBlock { Text = meaning, FontSize = 11.5, LineHeight = 18, TextWrapping = TextWrapping.Wrap };
                        mTb.SetResourceReference(TextBlock.ForegroundProperty, "InkBrush");
                        s.Children.Add(mTb);
                    }
                    if (!string.IsNullOrWhiteSpace(hook))
                    {
                        var hTb = new TextBlock { Text = "巧记：" + hook, FontSize = 11, LineHeight = 17, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
                        hTb.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                        s.Children.Add(hTb);
                    }
                    var box = new Border { Child = s, CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Padding = new Thickness(9, 7, 9, 7) };
                    box.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
                    box.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
                    return box;
                }

                var leftBox = SideBox(q.AnswerWord, q.AnswerMeaning, q.AnswerHook, isAnswer: true);
                var rightBox = SideBox(diff.PartnerWord, diff.PartnerMeaning, diff.PartnerHook, isAnswer: false);
                Grid.SetColumn(leftBox, 0);
                Grid.SetColumn(rightBox, 2);
                cols.Children.Add(leftBox);
                cols.Children.Add(rightBox);
                pairStack.Children.Add(cols);

                stack.Children.Add(pairStack);
            }

            var outer = new Border
            {
                Child = stack,
                CornerRadius = new CornerRadius(11),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(14, 11, 14, 11)
            };
            outer.SetResourceReference(Border.BackgroundProperty, "CardSoftBrush");
            outer.SetResourceReference(Border.BorderBrushProperty, "PillBorderBrush");
            return outer;
        }

        UIElement BuildOptionCard(ConfusionQuizQuestion q, ConfusionQuizOption opt, int idx)
        {
            var isAnswer = opt.Word.Equals(q.AnswerWord, StringComparison.OrdinalIgnoreCase);
            var isWrong = wrongPickedWords.Contains(opt.Word);
            var isWordToMeaning = q.Kind == ConfusionQuizMode.WordToMeaning;

            var stack = new StackPanel();
            var top = new DockPanel { Margin = new Thickness(0, 0, 0, 5) };
            var numTag = new Border
            {
                Width = 20,
                Height = 20,
                CornerRadius = new CornerRadius(10),
                Margin = new Thickness(0, 0, 7, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = (idx + 1).ToString(),
                    FontSize = 10.5,
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Foreground = ThemeManager.Res("MutedBrush", "#607C93", "#9AB3C7")
                }
            };
            numTag.SetResourceReference(Border.BackgroundProperty, "CardSoftBrush");
            DockPanel.SetDock(numTag, Dock.Left);
            top.Children.Add(numTag);

            var mainTb = new TextBlock
            {
                Text = isWordToMeaning ? opt.PromptMeaning : opt.Word,
                FontSize = isWordToMeaning ? 14 : 18,
                FontWeight = isWordToMeaning ? FontWeights.SemiBold : FontWeights.Bold,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center
            };
            mainTb.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
            top.Children.Add(mainTb);
            stack.Children.Add(top);

            if (answered || isWrong)
            {
                var detailText = isWordToMeaning
                    ? $"{opt.Word}{(opt.Phonetic.Length > 0 ? " " + opt.Phonetic : "")} · {opt.Meaning}"
                    : $"{(opt.Phonetic.Length > 0 ? opt.Phonetic + "  " : "")}{opt.Meaning}";
                var subTb = new TextBlock
                {
                    Text = detailText,
                    FontSize = 12,
                    LineHeight = 18,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(27, 2, 0, 0)
                };
                subTb.SetResourceReference(TextBlock.ForegroundProperty, isAnswer && answered ? "InkStrongBrush" : "MutedBrush");
                stack.Children.Add(subTb);
            }
            else
            {
                var hint = new TextBlock
                {
                    Text = isWordToMeaning ? "点击选择此释义" : "点击选择此词",
                    FontSize = 11,
                    Margin = new Thickness(27, 2, 0, 0)
                };
                hint.SetResourceReference(TextBlock.ForegroundProperty, "SubtleBrush");
                stack.Children.Add(hint);
            }

            var btn = new Button
            {
                Content = stack,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                VerticalContentAlignment = VerticalAlignment.Top,
                Padding = new Thickness(11, 8, 11, 8),
                Margin = new Thickness(4),
                MinHeight = 72
            };
            if (answered && isAnswer)
            {
                btn.Background = ThemeManager.Hex(ThemeManager.IsDark ? "#123528" : "#E6FAF1");
                btn.BorderBrush = ThemeManager.Hex(ThemeManager.IsDark ? "#1E6F50" : "#5AD1A4");
                btn.BorderThickness = new Thickness(1.6);
            }
            else if (isWrong)
            {
                btn.Background = ThemeManager.Hex(ThemeManager.IsDark ? "#3A1A22" : "#FFF1F3");
                btn.BorderBrush = ThemeManager.Hex(ThemeManager.IsDark ? "#8A3346" : "#F5A3B2");
                btn.BorderThickness = new Thickness(1.3);
            }
            else
            {
                btn.SetResourceReference(Control.BackgroundProperty, "SurfaceBrush");
                btn.SetResourceReference(Control.BorderBrushProperty, "BorderBrush");
            }
            btn.Click += (_, _) =>
            {
                if (finished || answered) return;
                SelectChoice(opt);
            };
            return btn;
        }

        UIElement BuildSummaryItemCard(ConfusionQuizQuestion q, bool wasMissed)
        {
            var isDark = ThemeManager.IsDark;
            var stack = new StackPanel();
            var head = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(actions, Dock.Right);

            if (myConfusions != null && q.SourcePartners.Length > 0)
                actions.Children.Add(BuildAddPairToggle(q.AnswerWord, q.SourcePartners[0], quizStyle: false));
            if (openContrast != null && q.SourcePartners.Length > 0)
            {
                var cmp = new Button { Content = UserConfusionText.Compare, FontSize = 11, Padding = new Thickness(8, 2.5, 8, 2.5), Margin = new Thickness(0, 0, 6, 0) };
                if (pillStyle != null) cmp.Style = pillStyle;
                cmp.Click += (_, _) => { dialog.Close(); openContrast(q.AnswerWord, q.SourcePartners[0]); };
                actions.Children.Add(cmp);
            }
            if (lookupWord != null)
            {
                var look = new Button { Content = "查词", FontSize = 11, Padding = new Thickness(8, 2.5, 8, 2.5) };
                if (pillStyle != null) look.Style = pillStyle;
                look.Click += (_, _) => { dialog.Close(); lookupWord(q.AnswerWord); };
                actions.Children.Add(look);
            }
            head.Children.Add(actions);

            var left = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            var tag = new Border
            {
                CornerRadius = new CornerRadius(6),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(6, 1.5, 6, 1.5),
                Margin = new Thickness(0, 0, 8, 0),
                Background = ThemeManager.Hex(wasMissed ? (isDark ? "#401922" : "#FFEBEF") : (isDark ? "#0D2B24" : "#ECFDF5")),
                BorderBrush = ThemeManager.Hex(wasMissed ? (isDark ? "#9E3548" : "#F7A8B6") : (isDark ? "#1B5E4E" : "#6EE7B7")),
                Child = new TextBlock
                {
                    Text = wasMissed ? "本轮答错" : "一次答对",
                    FontSize = 10.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = ThemeManager.Hex(wasMissed ? (isDark ? "#FDA4AF" : "#B91C3B") : (isDark ? "#34D399" : "#047857"))
                }
            };
            left.Children.Add(tag);

            if (q.Diffs.Length > 0)
            {
                left.Children.Add(WordContrastDialog.BuildHighlightedWordElement(q.Diffs[0].AnswerSpans, isTarget: true, isDark, fontSize: 15.5));
                var arrow = new TextBlock { Text = " ↔ ", FontSize = 13.5, VerticalAlignment = VerticalAlignment.Center };
                arrow.SetResourceReference(TextBlock.ForegroundProperty, "SubtleBrush");
                left.Children.Add(arrow);
                left.Children.Add(WordContrastDialog.BuildHighlightedWordElement(q.Diffs[0].PartnerSpans, isTarget: false, isDark, fontSize: 15.5));
            }
            else
            {
                var wTb = new TextBlock { Text = q.AnswerWord, FontSize = 15.5, FontWeight = FontWeights.Bold };
                wTb.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
                left.Children.Add(wTb);
            }
            head.Children.Add(left);
            stack.Children.Add(head);

            var line1 = new TextBlock
            {
                Text = $"{q.AnswerWord}：{q.AnswerMeaning}" + (q.Diffs.Length > 0 ? $"    |    {q.Diffs[0].PartnerWord}：{q.Diffs[0].PartnerMeaning}" : ""),
                FontSize = 12,
                LineHeight = 19,
                TextWrapping = TextWrapping.Wrap
            };
            line1.SetResourceReference(TextBlock.ForegroundProperty, "InkBrush");
            stack.Children.Add(line1);

            if (!string.IsNullOrWhiteSpace(q.AnswerHook))
            {
                var hookTb = new TextBlock { Text = "巧记：" + q.AnswerHook, FontSize = 11.5, LineHeight = 18, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) };
                hookTb.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                stack.Children.Add(hookTb);
            }

            var border = new Border
            {
                Child = stack,
                CornerRadius = new CornerRadius(10),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(13, 10, 13, 10),
                Margin = new Thickness(0, 0, 0, 8)
            };
            border.SetResourceReference(Border.BackgroundProperty, "CardSoftBrush");
            border.SetResourceReference(Border.BorderBrushProperty, wasMissed ? "WarnBorderBrush" : "BorderBrush");
            return border;
        }

        void Render()
        {
            StyleModeBar();
            optionsGrid.Children.Clear();
            diffRevealHost.Children.Clear();
            summaryHost.Children.Clear();

            var scopeLabel = round.Scope == ConfusionQuizScope.Mine ? UserConfusionText.ListTitle
                : round.Scope == ConfusionQuizScope.Group ? "单组形近词"
                : UserConfusionText.CommonTab;
            subtitleText.Text = $"范围：{scopeLabel} · 共 {round.Questions.Length} 题 · 作答后展示红蓝差异字母对比与巧记";

            if (finished)
            {
                stepLabel.Text = "本轮抽测完成";
                scoreBadgeText.Text = $"一次答对 {firstTryCorrect} / {round.Questions.Length}";
                questionText.Text = firstTryCorrect == round.Questions.Length
                    ? $"全部一次答对！本轮 {round.Questions.Length} 组形近词区分得很稳。"
                    : $"本轮完成：一次答对 {firstTryCorrect} / {round.Questions.Length}，共 {missedQuestions.Count} 题需要重点巩固。";
                speakBtn.Visibility = Visibility.Collapsed;
                hintBtn.Visibility = Visibility.Collapsed;
                hintText.Visibility = Visibility.Collapsed;
                feedbackPanel.Visibility = Visibility.Collapsed;

                optionsGrid.Visibility = Visibility.Collapsed;
                spellingPanel.Visibility = Visibility.Collapsed;
                diffRevealHost.Visibility = Visibility.Collapsed;
                summaryHost.Visibility = Visibility.Visible;

                var missedIds = missedQuestions.Select(m => m.Id).ToHashSet(StringComparer.Ordinal);
                foreach (var item in round.Questions.OrderByDescending(q => missedIds.Contains(q.Id) ? 1 : 0))
                    summaryHost.Children.Add(BuildSummaryItemCard(item, missedIds.Contains(item.Id)));

                if (missedQuestions.Count > 0)
                {
                    retryMissedBtn.Content = $"重练本轮错题 ({missedQuestions.Count})";
                    retryMissedBtn.Visibility = Visibility.Visible;
                    if (pillStyle != null) nextBtn.Style = pillStyle;
                }
                else
                {
                    retryMissedBtn.Visibility = Visibility.Collapsed;
                    if (accentStyle != null) nextBtn.Style = accentStyle;
                }
                nextBtn.Content = "再练一轮";
                nextBtn.Visibility = Visibility.Visible;
                footerHint.Text = "按回车或点「再练一轮」重新出题；答错的词对已置顶，可一键加入我的形近词。";
                return;
            }

            var q = round.Questions[currentIndex];
            summaryHost.Visibility = Visibility.Collapsed;
            retryMissedBtn.Visibility = Visibility.Collapsed;
            if (accentStyle != null) nextBtn.Style = accentStyle;
            scoreBadgeText.Text = $"一次答对 {firstTryCorrect} / {currentIndex + (answered ? 1 : 0)}";

            var kindLabel = ConfusionQuizMode.Label(q.Kind);
            var isSpelling = q.Kind == ConfusionQuizMode.Spelling;
            var isWordToMeaning = q.Kind == ConfusionQuizMode.WordToMeaning;
            var spellingSteps = isSpelling ? GetSpellingSteps(q) : Array.Empty<ConfusionSpellingStep>();
            var activeStep = isSpelling ? CurrentSpellingStep(q) : null;

            stepLabel.Text = isSpelling && spellingSteps.Length > 1 && !answered
                ? $"第 {currentIndex + 1} / {round.Questions.Length} 题 · {kindLabel}（本组第 {spellingStepIndex + 1} / {spellingSteps.Length} 词）"
                : $"第 {currentIndex + 1} / {round.Questions.Length} 题 · {kindLabel}";

            questionText.Text = isSpelling
                ? (answered && spellingSteps.Length > 1
                    ? $"本组 {spellingSteps.Length} 个形近词拼写完成"
                    : $"拼出表示「{activeStep!.PromptMeaning}」的单词")
                : isWordToMeaning
                    ? $"「{q.AnswerWord}」的意思是？"
                    : $"哪个词表示「{q.PromptMeaning}」？";

            speakBtn.Visibility = speak != null && (answered || isWordToMeaning) ? Visibility.Visible : Visibility.Collapsed;
            hintBtn.Visibility = answered ? Visibility.Collapsed : Visibility.Visible;

            nextBtn.Content = currentIndex + 1 < round.Questions.Length ? "下一题 →" : "查看总结";
            nextBtn.Visibility = answered ? Visibility.Visible : Visibility.Collapsed;

            if (isSpelling)
            {
                optionsGrid.Visibility = Visibility.Collapsed;
                spellingPanel.Visibility = Visibility.Visible;

                spellingCompletedWrap.Children.Clear();
                if (completedSpellingSteps.Count > 0)
                {
                    var isDark = ThemeManager.IsDark;
                    var prefixTb = new TextBlock
                    {
                        Text = "已拼出：",
                        FontSize = 11.5,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, 2, 4, 2)
                    };
                    prefixTb.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                    spellingCompletedWrap.Children.Add(prefixTb);
                    foreach (var (doneStep, doneMissed) in completedSpellingSteps)
                    {
                        var chip = new Border
                        {
                            CornerRadius = new CornerRadius(7),
                            BorderThickness = new Thickness(1),
                            Padding = new Thickness(7, 2, 7, 2),
                            Margin = new Thickness(0, 2, 6, 2),
                            Background = ThemeManager.Hex(doneMissed
                                ? (isDark ? "#3B2814" : "#FFF6E5")
                                : (isDark ? "#0D2B24" : "#ECFDF5")),
                            BorderBrush = ThemeManager.Hex(doneMissed
                                ? (isDark ? "#87571C" : "#F2CC82")
                                : (isDark ? "#1B5E4E" : "#6EE7B7")),
                            ToolTip = $"{doneStep.Word}：{doneStep.Meaning}",
                            Child = new TextBlock
                            {
                                Text = $"✓ {doneStep.Word}",
                                FontSize = 11.5,
                                FontWeight = FontWeights.SemiBold,
                                Foreground = ThemeManager.Hex(doneMissed
                                    ? (isDark ? "#FBBF5C" : "#A65406")
                                    : (isDark ? "#34D399" : "#047857"))
                            }
                        };
                        spellingCompletedWrap.Children.Add(chip);
                    }
                    spellingCompletedWrap.Visibility = Visibility.Visible;
                }
                else
                {
                    spellingCompletedWrap.Visibility = Visibility.Collapsed;
                }

                spellingHintText.Text = answered
                    ? (spellingSteps.Length > 1
                        ? $"本组共 {spellingSteps.Length} 词，下方可查看差异字母对比"
                        : $"{q.AnswerWord}{(q.AnswerPhonetic.Length > 0 ? "  " + q.AnswerPhonetic : "")} — {q.AnswerMeaning}")
                    : activeStep!.SpellingHint;
                spellingBox.IsEnabled = !answered;
                spellingCheckBtn.IsEnabled = !answered;
                spellingSkipBtn.Visibility = !answered && spellingStepRevealed && spellingStepIndex + 1 < spellingSteps.Length
                    ? Visibility.Visible
                    : Visibility.Collapsed;
                if (!answered) spellingBox.Focus();
                footerHint.Text = answered
                    ? "按回车进入下一题"
                    : (spellingSteps.Length > 1
                        ? "拼写当前单词后按回车检查，拼对后自动切换本组下一个词（按权重排序）"
                        : "输入拼写后按回车检查，拼错两次将揭晓答案");
            }
            else
            {
                spellingPanel.Visibility = Visibility.Collapsed;
                optionsGrid.Visibility = Visibility.Visible;
                optionsGrid.Columns = 2;
                for (var i = 0; i < q.Options.Length; i++)
                    optionsGrid.Children.Add(BuildOptionCard(q, q.Options[i], i));
                footerHint.Text = answered
                    ? "按空格或回车进入下一题"
                    : $"快捷键：数字键 1–{q.Options.Length} 选择 · H 查看提示";
            }

            if (answered && q.Diffs.Length > 0)
            {
                diffRevealHost.Children.Add(BuildDiffCard(q));
                diffRevealHost.Visibility = Visibility.Visible;
                bodyScroll.ScrollToEnd();
            }
            else
            {
                diffRevealHost.Visibility = Visibility.Collapsed;
            }

            // Offer one-click "add to 我的形近词" whenever the user missed a pair that isn't saved yet.
            feedbackAddWrap.Children.Clear();
            var partnerForSave = lastWrongPartner ?? (q.SourcePartners.Length > 0 ? q.SourcePartners[0] : null);
            if (missedCurrent && myConfusions != null && partnerForSave != null
                && !q.AnswerWord.Equals(partnerForSave, StringComparison.OrdinalIgnoreCase)
                && !myConfusions.Contains(q.AnswerWord, partnerForSave))
            {
                feedbackAddWrap.Children.Add(BuildAddPairToggle(q.AnswerWord, partnerForSave, quizStyle: true));
                feedbackAddWrap.Visibility = Visibility.Visible;
            }
            else
            {
                feedbackAddWrap.Visibility = Visibility.Collapsed;
            }
        }

        void RecordOutcome(ConfusionQuizQuestion q, bool firstTryRight, string? wrongChoice = null)
        {
            if (recordedResult) return;
            recordedResult = true;
            myConfusions?.RecordWordResult(
                q.AnswerWord,
                q.SourcePartners,
                firstTryRight,
                wrongChoice,
                q.GroupKey,
                missedSpellingWords.Count > 0 ? missedSpellingWords : null,
                masteredSpellingWords.Count > 0 ? masteredSpellingWords : null);
        }

        void MarkCorrect(ConfusionQuizQuestion q)
        {
            answered = true;
            if (!missedCurrent)
            {
                firstTryCorrect++;
                RecordOutcome(q, firstTryRight: true);
            }
            else
            {
                RecordOutcome(q, firstTryRight: false, wrongChoice: lastWrongPartner);
            }
            feedbackText.Text = $"✓ 正确！{q.AnswerWord}{(q.AnswerPhonetic.Length > 0 ? " " + q.AnswerPhonetic : "")}：{q.AnswerMeaning}";
            feedbackText.Foreground = ThemeManager.Hex(ThemeManager.IsDark ? "#34D399" : "#0E7C55");
            feedbackPanel.Visibility = Visibility.Visible;
            if (speak != null) _ = speak(q.AnswerWord, EnglishAccent.American);
            Render();
            nextBtn.Focus();
        }

        void ShowMiss(string message, ConfusionQuizQuestion q, string? wrongPartner = null)
        {
            if (!string.IsNullOrWhiteSpace(wrongPartner)) lastWrongPartner = wrongPartner;
            if (!missedCurrent)
            {
                missedCurrent = true;
                missedQuestions.Add(q);
                RecordOutcome(q, firstTryRight: false, wrongChoice: wrongPartner);
            }
            feedbackText.Text = message;
            feedbackText.Foreground = ThemeManager.Hex(ThemeManager.IsDark ? "#FB7185" : "#C4253F");
            feedbackPanel.Visibility = Visibility.Visible;
        }

        void SelectChoice(ConfusionQuizOption picked)
        {
            if (CurrentQuestion() is not { } q || answered) return;
            if (picked.Word.Equals(q.AnswerWord, StringComparison.OrdinalIgnoreCase))
            {
                MarkCorrect(q);
                return;
            }
            wrongPickedWords.Add(picked.Word);
            var msg = q.Kind == ConfusionQuizMode.WordToMeaning
                ? $"✗ 「{picked.PromptMeaning}」是 {picked.Word} 的意思，不是 {q.AnswerWord}，再试试！"
                : $"✗ {picked.Word} 表示「{picked.PromptMeaning}」，再仔细分辨一下！";
            ShowMiss(msg, q, picked.Word);
            Render();
        }

        void FinishSpellingStep(ConfusionQuizQuestion q, ConfusionSpellingStep step, bool missedThisStep, bool skippedAfterReveal = false)
        {
            var steps = GetSpellingSteps(q);
            completedSpellingSteps.Add((step, missedThisStep));
            if (missedThisStep)
                missedSpellingWords.Add(step.Word);
            else
                masteredSpellingWords.Add(step.Word);

            if (spellingStepIndex + 1 < steps.Length)
            {
                spellingStepIndex++;
                spellingAttempts = 0;
                spellingStepMissed = false;
                spellingStepRevealed = false;
                spellingBox.Text = "";
                hintText.Visibility = Visibility.Collapsed;
                feedbackText.Text = skippedAfterReveal
                    ? $"已记录 {step.Word}（{step.Meaning}）— 继续拼写本组第 {spellingStepIndex + 1} / {steps.Length} 词"
                    : $"✓ 正确！{step.Word}{(step.Phonetic.Length > 0 ? " " + step.Phonetic : "")}：{step.Meaning} — 请继续拼写本组第 {spellingStepIndex + 1} / {steps.Length} 词";
                feedbackText.Foreground = ThemeManager.Hex(skippedAfterReveal
                    ? (ThemeManager.IsDark ? "#FBBF5C" : "#B45309")
                    : (ThemeManager.IsDark ? "#34D399" : "#0E7C55"));
                feedbackPanel.Visibility = Visibility.Visible;
                Render();
                spellingBox.Focus();
                return;
            }

            // Final word in this group completed!
            answered = true;
            if (!missedCurrent)
            {
                firstTryCorrect++;
                RecordOutcome(q, firstTryRight: true);
                feedbackText.Text = steps.Length > 1
                    ? $"✓ 全部正确！本组 {steps.Length} 个形近词一次全部拼对。"
                    : $"✓ 正确！{step.Word}{(step.Phonetic.Length > 0 ? " " + step.Phonetic : "")}：{step.Meaning}";
                feedbackText.Foreground = ThemeManager.Hex(ThemeManager.IsDark ? "#34D399" : "#0E7C55");
            }
            else
            {
                RecordOutcome(q, firstTryRight: false, wrongChoice: lastWrongPartner);
                feedbackText.Text = skippedAfterReveal
                    ? $"✗ 正确拼写是 {step.Word}：{step.Meaning}（本组 {steps.Length} 词已完成）"
                    : $"✓ {step.Word} 拼写正确！本组 {steps.Length} 词已全部完成，易错词已记录待巩固。";
                feedbackText.Foreground = ThemeManager.Hex(skippedAfterReveal
                    ? (ThemeManager.IsDark ? "#FB7185" : "#C4253F")
                    : (ThemeManager.IsDark ? "#34D399" : "#0E7C55"));
            }
            feedbackPanel.Visibility = Visibility.Visible;
            Render();
            nextBtn.Focus();
        }

        void CheckSpelling()
        {
            if (CurrentQuestion() is not { } q || answered) return;
            var typed = spellingBox.Text.Trim();
            if (typed.Length == 0) return;

            var steps = GetSpellingSteps(q);
            var step = CurrentSpellingStep(q);
            if (typed.Equals(step.Word, StringComparison.OrdinalIgnoreCase))
            {
                if (speak != null) _ = speak(step.Word, EnglishAccent.American);
                FinishSpellingStep(q, step, missedThisStep: spellingStepMissed);
                return;
            }

            spellingAttempts++;
            spellingStepMissed = true;
            missedSpellingWords.Add(step.Word);
            if (!missedCurrent)
            {
                missedCurrent = true;
                missedQuestions.Add(q);
            }

            var matchedStep = steps.FirstOrDefault(s =>
                !s.Word.Equals(step.Word, StringComparison.OrdinalIgnoreCase)
                && s.Word.Equals(typed, StringComparison.OrdinalIgnoreCase));
            var matchedDiff = q.Diffs.FirstOrDefault(d => d.PartnerWord.Equals(typed, StringComparison.OrdinalIgnoreCase));
            var partnerHit = matchedStep?.Word
                ?? matchedDiff?.PartnerWord
                ?? q.SourcePartners.FirstOrDefault(p => p.Equals(typed, StringComparison.OrdinalIgnoreCase));
            var partnerMeaning = matchedStep?.Meaning ?? matchedDiff?.PartnerMeaning ?? "";
            if (!string.IsNullOrWhiteSpace(partnerHit))
            {
                lastWrongPartner = partnerHit;
                missedSpellingWords.Add(partnerHit);
            }

            if (spellingAttempts >= 2)
            {
                if (speak != null) _ = speak(step.Word, EnglishAccent.American);
                if (spellingStepIndex + 1 >= steps.Length)
                {
                    FinishSpellingStep(q, step, missedThisStep: true, skippedAfterReveal: true);
                    return;
                }
                spellingStepRevealed = true;
                feedbackText.Text = partnerHit != null && partnerMeaning.Length > 0
                    ? $"✗ 「{typed}」是易混词（{partnerMeaning}）；正确拼写是 {step.Word}（{step.Meaning}），请拼写正确以进入下一个词"
                    : $"✗ 正确拼写是 {step.Word}（{step.Meaning}），请拼写正确以进入下一个词";
                feedbackText.Foreground = ThemeManager.Hex(ThemeManager.IsDark ? "#FB7185" : "#C4253F");
                feedbackPanel.Visibility = Visibility.Visible;
                Render();
                spellingBox.SelectAll();
                spellingBox.Focus();
                return;
            }

            feedbackText.Text = partnerHit != null && partnerMeaning.Length > 0
                ? $"✗ 你拼成了易混词 {partnerHit}（{partnerMeaning}），再试一次！"
                : $"✗ 「{typed}」拼得不对，再试一次（可点「提示」看字母线索）。";
            feedbackText.Foreground = ThemeManager.Hex(ThemeManager.IsDark ? "#FB7185" : "#C4253F");
            feedbackPanel.Visibility = Visibility.Visible;
            Render();
            spellingBox.SelectAll();
            spellingBox.Focus();
        }

        void ShowHint()
        {
            if (CurrentQuestion() is not { } q || answered) return;
            if (q.Kind == ConfusionQuizMode.Spelling)
            {
                var step = CurrentSpellingStep(q);
                hintText.Text = $"拼写线索：{ConfusionQuiz.FormatSpellingMask(step.Word)}（{step.SpellingHint}）";
                hintText.Visibility = Visibility.Visible;
                if (speak != null) _ = speak(step.Word, EnglishAccent.American);
                return;
            }
            if (q.Kind == ConfusionQuizMode.WordToMeaning)
            {
                hintText.Text = q.AnswerPhonetic.Length > 0
                    ? $"读音提示：{q.AnswerWord} {q.AnswerPhonetic}"
                    : $"已朗读 {q.AnswerWord}，注意结合发音与拼写特征分辨";
            }
            else
            {
                hintText.Text = q.AnswerPhonetic.Length > 0
                    ? $"音标提示：{q.AnswerPhonetic}（{q.AnswerWord.Length} 个字母，已朗读发音）"
                    : $"提示：{q.AnswerWord.Length} 个字母（已朗读发音）";
            }
            hintText.Visibility = Visibility.Visible;
            if (speak != null) _ = speak(q.AnswerWord, EnglishAccent.American);
        }

        async Task RebuildWithModeAsync(string nextMode)
        {
            if (busyRebuilding) return;
            busyRebuilding = true;
            StyleModeBar();
            restartBtn.IsEnabled = false;
            try
            {
                onModeChanged?.Invoke(nextMode);
                var nextRound = await rebuildRound(nextMode);
                if (nextRound is { Questions.Length: > 0 })
                {
                    LoadRound(nextRound);
                }
                else if (round.Scope == ConfusionQuizScope.Mine)
                {
                    feedbackText.Text = $"当前「{UserConfusionText.ListTitle}」今天已全部抽测过，同一天内不再重复抽取，明天会自动恢复。";
                    feedbackText.Foreground = ThemeManager.Hex(ThemeManager.IsDark ? "#FBBF5C" : "#B45309");
                    feedbackPanel.Visibility = Visibility.Visible;
                    footerHint.Text = "今天已全部抽测完成；如有本轮错题，可点「重练本轮错题」立即巩固。";
                }
            }
            finally
            {
                busyRebuilding = false;
                restartBtn.IsEnabled = true;
                StyleModeBar();
            }
        }

        async Task RetryMissedAsync()
        {
            if (busyRebuilding || missedQuestions.Count == 0) return;
            busyRebuilding = true;
            retryMissedBtn.IsEnabled = false;
            try
            {
                var retryRound = await rebuildRetry(missedQuestions.ToArray(), currentMode);
                if (retryRound is { Questions.Length: > 0 })
                    LoadRound(retryRound);
            }
            finally
            {
                busyRebuilding = false;
                retryMissedBtn.IsEnabled = true;
            }
        }

        void Advance()
        {
            if (finished)
            {
                _ = RebuildWithModeAsync(currentMode);
                return;
            }
            if (!answered) return;
            currentIndex++;
            ResetQuestionProgress();
            if (currentIndex >= round.Questions.Length) finished = true;
            Render();
            bodyScroll.ScrollToTop();
        }

        foreach (var (m, btn) in modeButtons)
        {
            var captured = m;
            btn.Click += async (_, _) =>
            {
                if (captured == currentMode && !finished) return;
                await RebuildWithModeAsync(captured);
            };
        }

        restartBtn.Click += async (_, _) => await RebuildWithModeAsync(currentMode);
        retryMissedBtn.Click += async (_, _) => await RetryMissedAsync();
        nextBtn.Click += (_, _) => Advance();
        hintBtn.Click += (_, _) => ShowHint();
        speakBtn.Click += async (_, _) =>
        {
            if (CurrentQuestion() is { } q && speak != null)
            {
                var wordToSpeak = q.Kind == ConfusionQuizMode.Spelling && !answered
                    ? CurrentSpellingStep(q).Word
                    : q.AnswerWord;
                await speak(wordToSpeak, EnglishAccent.American);
            }
        };
        spellingSkipBtn.Click += (_, _) =>
        {
            if (CurrentQuestion() is { } q && !answered && spellingStepRevealed)
                FinishSpellingStep(q, CurrentSpellingStep(q), missedThisStep: true, skippedAfterReveal: true);
        };
        spellingCheckBtn.Click += (_, _) => CheckSpelling();
        spellingBox.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter || answered) return;
            e.Handled = true;
            CheckSpelling();
        };

        dialog.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                dialog.Close();
                return;
            }
            if (e.Key is Key.Space or Key.Enter && (answered || finished))
            {
                e.Handled = true;
                if (!e.IsRepeat) Advance();
                return;
            }
            if (finished || answered || Keyboard.Modifiers != ModifierKeys.None) return;
            var q = round.Questions[currentIndex];
            if (q.Kind == ConfusionQuizMode.Spelling) return;
            if (e.Key == Key.H)
            {
                e.Handled = true;
                if (!e.IsRepeat) ShowHint();
                return;
            }
            var idx = e.Key switch
            {
                Key.D1 or Key.NumPad1 => 0,
                Key.D2 or Key.NumPad2 => 1,
                Key.D3 or Key.NumPad3 => 2,
                Key.D4 or Key.NumPad4 => 3,
                Key.D5 or Key.NumPad5 => 4,
                Key.D6 or Key.NumPad6 => 5,
                Key.D7 or Key.NumPad7 => 6,
                _ => -1
            };
            if (idx >= 0 && idx < q.Options.Length)
            {
                e.Handled = true;
                if (!e.IsRepeat) SelectChoice(q.Options[idx]);
            }
        };

        void OnThemeChanged(bool _) => dialog.Dispatcher.BeginInvoke(() => Render());
        ThemeManager.ThemeChanged += OnThemeChanged;
        dialog.Closed += (_, _) =>
        {
            ThemeManager.ThemeChanged -= OnThemeChanged;
            if (!recordedResult && missedCurrent && CurrentQuestion() is { } pendingQ)
                RecordOutcome(pendingQ, firstTryRight: false, wrongChoice: lastWrongPartner);
        };

        Render();
        return dialog;
    }
}
