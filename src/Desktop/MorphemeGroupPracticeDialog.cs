using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using MemoLex.Core;
using MemoLex.Services;

namespace MemoLex.Desktop;

internal static class MorphemeGroupPracticeDialog
{
    internal static Window Build(
        Window owner,
        MorphemePracticeGroup group,
        Func<string, EnglishAccent, Task>? speak = null,
        Action<string>? lookupWord = null,
        MistakeBookStore? mistakeBook = null)
    {
        var dialog = InputDialog.Shell(owner, group.Title ?? $"{group.FormKind}「{group.RootForm}」同组辨析", out _);
        dialog.Width = 740;
        dialog.Height = Math.Min(650, SystemParameters.WorkArea.Height - 60);
        dialog.MinWidth = 580;
        dialog.MinHeight = 460;
        dialog.SizeToContent = SizeToContent.Manual;
        dialog.ResizeMode = ResizeMode.CanResize;
        System.Windows.Shell.WindowChrome.GetWindowChrome(dialog).ResizeBorderThickness = new Thickness(6);

        var root = new Grid { Margin = new Thickness(22, 16, 22, 18) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        InputDialog.SetBody(dialog, root);

        // Header
        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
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
        headerRight.Children.Add(scoreBadge);
        headerRight.Children.Add(restartBtn);
        header.Children.Add(headerRight);

        var titleStack = new StackPanel();
        var titleText = new TextBlock
        {
            Text = group.Title ?? $"{group.FormKind} {group.RootForm}（{group.RootMeaning}）· 词族辨析",
            FontSize = 19,
            FontWeight = FontWeights.Bold
        };
        titleText.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
        var subtitleText = InputDialog.Text(group.Title != null
            ? group.RootForm == "词根词缀错题"
                ? $"共 {group.Questions.Count} 题，答错过的题目按当时的选项重做，其余题目从词族中出题。"
                : $"共 {group.Questions.Count} 题，每题的选项都来自这个单词所在的词族。"
            : group.Members.Count == 2
            ? "这组只有两个词，看释义拼出单词。"
            : group.FamilyCount > group.Members.Count
                ? $"词族共 {group.FamilyCount} 个词，本轮随机取 {group.Members.Count} 个；每题重新抽取答案和选项。"
                : $"词族共 {group.Members.Count} 个词；每题重新抽取答案和选项。");
        subtitleText.FontSize = 11.5;
        subtitleText.Margin = new Thickness(0, 2, 0, 0);
        titleStack.Children.Add(titleText);
        titleStack.Children.Add(subtitleText);
        header.Children.Add(titleStack);
        Grid.SetRow(header, 0);
        root.Children.Add(header);

        // Question card
        var promptCard = new Border
        {
            CornerRadius = new CornerRadius(12),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(18, 14, 18, 14),
            Margin = new Thickness(0, 0, 0, 12)
        };
        promptCard.SetResourceReference(Border.BackgroundProperty, "CardSoftBrush");
        promptCard.SetResourceReference(Border.BorderBrushProperty, "PillBorderBrush");
        var promptStack = new StackPanel();
        var promptTopRow = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
        var hintToggleBtn = new Button
        {
            Content = "词缀提示",
            FontSize = 11,
            Padding = new Thickness(9, 3, 9, 3),
            ToolTip = "查看本题正确答案的词缀线索"
        };
        if (Application.Current.TryFindResource("PillButton") is Style pillStyle) hintToggleBtn.Style = pillStyle;
        DockPanel.SetDock(hintToggleBtn, Dock.Right);
        promptTopRow.Children.Add(hintToggleBtn);

        var stepLabel = new TextBlock { FontSize = 11.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
        stepLabel.SetResourceReference(TextBlock.ForegroundProperty, "AccentDeepBrush");
        promptTopRow.Children.Add(stepLabel);
        promptStack.Children.Add(promptTopRow);

        var questionText = new TextBlock
        {
            FontSize = 18.5,
            FontWeight = FontWeights.Bold,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 27
        };
        questionText.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
        promptStack.Children.Add(questionText);

        var affixHintText = new TextBlock
        {
            FontSize = 12,
            Margin = new Thickness(0, 6, 0, 0),
            TextWrapping = TextWrapping.Wrap,
            Visibility = Visibility.Collapsed
        };
        affixHintText.SetResourceReference(TextBlock.ForegroundProperty, "AccentDeepBrush");
        promptStack.Children.Add(affixHintText);

        var feedbackText = new TextBlock
        {
            FontSize = 12.5,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 7, 0, 0),
            TextWrapping = TextWrapping.Wrap,
            Visibility = Visibility.Collapsed
        };
        promptStack.Children.Add(feedbackText);

        promptCard.Child = promptStack;
        Grid.SetRow(promptCard, 1);
        root.Children.Add(promptCard);

        // Options for the current question (or the spelling box)
        var cardsGrid = new UniformGrid { Columns = 2, VerticalAlignment = VerticalAlignment.Top };
        var spellingPanel = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(4, 6, 4, 0) };
        var spellingMask = new TextBlock { FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8) };
        spellingMask.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
        var spellingRow = new DockPanel();
        var spellingCheck = new Button { Content = "检查", Padding = new Thickness(16, 7, 16, 7), Margin = new Thickness(8, 0, 0, 0), FontSize = 12.5 };
        if (Application.Current.TryFindResource("AccentButton") is Style checkStyle) spellingCheck.Style = checkStyle;
        DockPanel.SetDock(spellingCheck, Dock.Right);
        var spellingBox = new TextBox { FontSize = 18, Padding = new Thickness(10, 6, 10, 6), VerticalContentAlignment = VerticalAlignment.Center };
        spellingRow.Children.Add(spellingCheck);
        spellingRow.Children.Add(spellingBox);
        spellingPanel.Children.Add(spellingMask);
        spellingPanel.Children.Add(spellingRow);
        var reviewGrid = new UniformGrid { Columns = 2, VerticalAlignment = VerticalAlignment.Top, Visibility = Visibility.Collapsed };
        var optionsStack = new StackPanel();
        optionsStack.Children.Add(cardsGrid);
        optionsStack.Children.Add(spellingPanel);
        optionsStack.Children.Add(reviewGrid);
        var cardsScroll = new ScrollViewer
        {
            Content = optionsStack,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        Grid.SetRow(cardsScroll, 2);
        root.Children.Add(cardsScroll);

        // Footer
        var footer = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
        var nextBtn = new Button
        {
            Content = "下一题 →",
            Padding = new Thickness(18, 8, 18, 8),
            FontSize = 12.5,
            Visibility = Visibility.Collapsed
        };
        if (Application.Current.TryFindResource("AccentButton") is Style accentStyle) nextBtn.Style = accentStyle;
        DockPanel.SetDock(nextBtn, Dock.Right);
        footer.Children.Add(nextBtn);

        var footerHint = InputDialog.Text("");
        footerHint.FontSize = 11;
        footerHint.VerticalAlignment = VerticalAlignment.Center;
        footer.Children.Add(footerHint);
        Grid.SetRow(footer, 3);
        root.Children.Add(footer);

        // Quiz state. Each question draws its own answer and options.
        var questions = new List<MorphemePracticeQuestion>(group.Questions);
        var currentIndex = 0;
        var firstTryCorrect = 0;
        var answeredCorrectly = false;
        var missedCurrent = false;
        var spellingAttempts = 0;
        var recordedMiss = false;
        var wrongPicked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var finished = false;

        MorphemePracticeMember? CurrentMember() =>
            finished || currentIndex >= questions.Count ? null : group.Members[questions[currentIndex].Answer];
        MorphemePracticeQuestion? CurrentQuestion() =>
            finished || currentIndex >= questions.Count ? null : questions[currentIndex];

        void StartQuiz(bool newRound)
        {
            // A mixed mistake review keeps each question's own family options; only the order changes.
            if (newRound) questions = group.Title != null
                ? group.Questions.OrderBy(_ => Random.Shared.Next()).ToList()
                : new List<MorphemePracticeQuestion>(MorphemeGroupPractice.BuildRound(group.Members.Count, group.Questions.Count, null,
                    MorphemeGroupPractice.ClashByIndex(group.Members, group.RootMeaning)));
            currentIndex = 0;
            firstTryCorrect = 0;
            answeredCorrectly = false;
            missedCurrent = false;
            spellingAttempts = 0;
            recordedMiss = false;
            wrongPicked.Clear();
            finished = false;
            feedbackText.Visibility = Visibility.Collapsed;
            Render();
        }

        UIElement BuildSegmentChips(MorphemePracticeMember member, bool showMeanings)
        {
            var wrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
            for (var i = 0; i < member.Segments.Count; i++)
            {
                if (i > 0)
                {
                    wrap.Children.Add(new TextBlock
                    {
                        Text = "+",
                        FontSize = 11,
                        FontWeight = FontWeights.Bold,
                        Foreground = ThemeManager.Hex("#7AA9C7"),
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(3, 0, 3, 2)
                    });
                }
                var seg = member.Segments[i];
                var chipStack = new StackPanel { Orientation = Orientation.Vertical };
                var formRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                var formLbl = new TextBlock
                {
                    Text = seg.Form,
                    FontSize = 13.5,
                    FontWeight = FontWeights.Bold,
                    VerticalAlignment = VerticalAlignment.Center,
                    Foreground = seg.IsTargetRoot
                        ? ThemeManager.Res("MutedBrush", "#5B7A91", "#9AB3C7")
                        : ThemeManager.Hex(ThemeManager.IsDark ? "#67D2FF" : "#0A7FB3")
                };
                formRow.Children.Add(formLbl);
                if (showMeanings && !seg.IsTargetRoot && !string.IsNullOrWhiteSpace(seg.Role))
                {
                    var roleLbl = new TextBlock
                    {
                        Text = seg.Role,
                        FontSize = 9,
                        FontWeight = FontWeights.SemiBold,
                        Margin = new Thickness(4, 0, 0, 0),
                        VerticalAlignment = VerticalAlignment.Center,
                        Foreground = ThemeManager.Res("AccentDeepBrush", "#0A7FB3", "#67D2FF")
                    };
                    formRow.Children.Add(roleLbl);
                }
                chipStack.Children.Add(formRow);
                if (showMeanings && !string.IsNullOrWhiteSpace(seg.Meaning))
                {
                    var segMean = new TextBlock
                    {
                        Text = seg.Meaning,
                        FontSize = 10,
                        Foreground = ThemeManager.Res("MutedBrush", "#607C93", "#9AB3C7")
                    };
                    chipStack.Children.Add(segMean);
                }
                var pill = new Border
                {
                    CornerRadius = new CornerRadius(6),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(6, 2, 6, 2),
                    Margin = new Thickness(0, 0, 0, 2),
                    Child = chipStack
                };
                if (seg.IsTargetRoot)
                {
                    pill.SetResourceReference(Border.BackgroundProperty, "CardAltBrush");
                    pill.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
                }
                else
                {
                    pill.SetResourceReference(Border.BackgroundProperty, "PillBgBrush");
                    pill.SetResourceReference(Border.BorderBrushProperty, "PillBorderBrush");
                }
                wrap.Children.Add(pill);
            }
            return wrap;
        }

        void Render()
        {
            cardsGrid.Children.Clear();
            reviewGrid.Children.Clear();
            affixHintText.Visibility = Visibility.Collapsed;
            affixHintText.Text = "";

            if (finished)
            {
                stepLabel.Text = "本轮练习完成";
                scoreBadgeText.Text = $"一次答对 {firstTryCorrect} / {questions.Count}";
                questionText.Text = firstTryCorrect == questions.Count
                    ? $"全部答对！本轮 {questions.Count} 题都是一次答对。"
                    : $"完成本轮练习（一次答对 {firstTryCorrect} / {questions.Count}），下面是本轮出现过的答案。";
                hintToggleBtn.Visibility = Visibility.Collapsed;
                feedbackText.Visibility = Visibility.Collapsed;
                cardsGrid.Visibility = Visibility.Collapsed;
                spellingPanel.Visibility = Visibility.Collapsed;
                reviewGrid.Visibility = Visibility.Visible;
                nextBtn.Content = "再练一轮";
                nextBtn.Visibility = Visibility.Visible;
                footerHint.Text = "「再练一轮」会重新抽题。点卡片上的「查词」可回主界面查看完整例句与助记。";
                foreach (var answer in questions.Select(q => q.Answer).Distinct())
                    reviewGrid.Children.Add(BuildMemberCard(group.Members[answer], -1, revealAll: true));
                return;
            }

            var question = questions[currentIndex];
            var current = group.Members[question.Answer];
            reviewGrid.Visibility = Visibility.Collapsed;
            scoreBadgeText.Text = $"一次答对 {firstTryCorrect} / {currentIndex + (answeredCorrectly ? 1 : 0)}";
            // A handbook-quiz question has no word to build a clue from.
            hintToggleBtn.Visibility = answeredCorrectly || current.IsText ? Visibility.Collapsed : Visibility.Visible;
            nextBtn.Content = currentIndex + 1 < questions.Count ? "下一题 →" : "查看总结";
            nextBtn.Visibility = answeredCorrectly ? Visibility.Visible : Visibility.Collapsed;
            if (!answeredCorrectly && wrongPicked.Count == 0 && spellingAttempts == 0)
                feedbackText.Visibility = Visibility.Collapsed;

            if (question.IsSpelling)
            {
                stepLabel.Text = $"第 {currentIndex + 1} / {questions.Count} 题 · 拼写单词";
                questionText.Text = $"拼出表示「{current.PromptMeaning}」的单词";
                cardsGrid.Visibility = Visibility.Collapsed;
                spellingPanel.Visibility = Visibility.Visible;
                spellingMask.Text = answeredCorrectly
                    ? current.Word
                    : $"{current.Word.Length} 个字母 · 含「{group.RootForm.Trim('-')}」";
                spellingBox.IsEnabled = !answeredCorrectly;
                spellingCheck.IsEnabled = !answeredCorrectly;
                if (!answeredCorrectly) spellingBox.Focus();
                footerHint.Text = answeredCorrectly
                    ? "按回车进入下一题"
                    : "输入后按回车检查，拼错两次会显示答案";
                return;
            }

            stepLabel.Text = $"第 {currentIndex + 1} / {questions.Count} 题 · " + (current.IsText ? "选择正确的含义" : "选择对应的英文单词");
            questionText.Text = question.Prompt ?? $"哪个词表示「{current.PromptMeaning}」？";
            spellingPanel.Visibility = Visibility.Collapsed;
            cardsGrid.Visibility = Visibility.Visible;
            cardsGrid.Columns = question.Choices.Count <= 4 ? 2 : 3;
            footerHint.Text = answeredCorrectly
                ? "按空格或回车进入下一题，也可点卡片上的「查词」深入查看"
                : group.Title != null
                    ? $"快捷键：数字键 1–{question.Choices.Count} 选择"
                    : $"快捷键：数字键 1–{question.Choices.Count} 选择单词 · 每题的答案和选项都重新抽取";
            for (var i = 0; i < question.Choices.Count; i++)
                cardsGrid.Children.Add(BuildMemberCard(group.Members[question.Choices[i]], i, revealAll: answeredCorrectly));
        }

        UIElement BuildMemberCard(MorphemePracticeMember member, int index, bool revealAll)
        {
            var current = CurrentMember();
            var isAnswer = current != null && member.Word.Equals(current.Word, StringComparison.OrdinalIgnoreCase);
            var isWrong = wrongPicked.Contains(member.Word);

            var stack = new StackPanel();
            var topBar = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            if (index >= 0)
            {
                var numTag = new Border
                {
                    Width = 20, Height = 20, CornerRadius = new CornerRadius(10),
                    Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center,
                    Child = new TextBlock
                    {
                        Text = (index + 1).ToString(),
                        FontSize = 10.5, FontWeight = FontWeights.Bold,
                        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                        Foreground = ThemeManager.Res("MutedBrush", "#607C93", "#9AB3C7")
                    }
                };
                numTag.SetResourceReference(Border.BackgroundProperty, "CardSoftBrush");
                DockPanel.SetDock(numTag, Dock.Left);
                topBar.Children.Add(numTag);
            }

            var rightBadges = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(rightBadges, Dock.Right);
            // Question cards carry no hints: no 查过/收藏 tag, and 查词 only in the round summary.
            if (finished && lookupWord != null && !member.IsText)
            {
                var jumpBtn = new Button
                {
                    Content = "查词",
                    FontSize = 10,
                    Padding = new Thickness(6, 1.5, 6, 1.5),
                    Margin = new Thickness(4, 0, 0, 0),
                    ToolTip = $"在主界面查看「{member.Word}」"
                };
                jumpBtn.Click += (_, e) =>
                {
                    e.Handled = true;
                    dialog.Close();
                    lookupWord(member.Word);
                };
                rightBadges.Children.Add(jumpBtn);
            }
            topBar.Children.Add(rightBadges);

            var wordTb = new TextBlock
            {
                Text = member.Word,
                FontSize = member.IsText ? 14 : 17,
                FontWeight = member.IsText ? FontWeights.SemiBold : FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = member.IsText ? TextWrapping.Wrap : TextWrapping.NoWrap,
                TextTrimming = member.IsText ? TextTrimming.None : TextTrimming.CharacterEllipsis
            };
            wordTb.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
            topBar.Children.Add(wordTb);
            stack.Children.Add(topBar);

            if (!member.IsText) stack.Children.Add(BuildSegmentChips(member, showMeanings: revealAll || isWrong));

            if (member.IsText)
            {
                // A meaning option is its own text: nothing more to reveal.
            }
            else if (revealAll || isWrong)
            {
                var meaningTb = new TextBlock
                {
                    Text = member.Meaning,
                    FontSize = 12,
                    LineHeight = 18,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 4, 0, 0)
                };
                meaningTb.SetResourceReference(TextBlock.ForegroundProperty, isAnswer && revealAll ? "InkStrongBrush" : "MutedBrush");
                stack.Children.Add(meaningTb);
            }
            else
            {
                var maskedTb = new TextBlock
                {
                    Text = "点击选择此词",
                    FontSize = 11,
                    Margin = new Thickness(0, 4, 0, 0)
                };
                maskedTb.SetResourceReference(TextBlock.ForegroundProperty, "SubtleBrush");
                stack.Children.Add(maskedTb);
            }

            var btn = new Button
            {
                Content = stack,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                VerticalContentAlignment = VerticalAlignment.Top,
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(4),
                MinHeight = 108
            };
            if (revealAll && isAnswer)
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
                if (finished || answeredCorrectly) return;
                SelectChoice(member);
            };
            return btn;
        }

        // A word from a 词根词缀 mistake review counts toward that handbook entry; any other
        // 「练这组」 word is kept in the 练这组 book with its own family.
        RootAffixEntry? GuideOf(MorphemePracticeMember member) =>
            member.GuideEntryId is { } id ? RootAffixGuide.FindById(id) : null;

        void RecordMiss(MorphemePracticeMember current, string answer)
        {
            if (recordedMiss || mistakeBook == null) return;
            recordedMiss = true;
            try
            {
                if (GuideOf(current) is { } entry)
                {
                    // Keep the options shown, so the review asks this question the same way.
                    var question = CurrentQuestion();
                    var shown = question?.Choices.Select(i => group.Members[i].Word).ToArray();
                    mistakeBook.RecordWrong(RootAffixGuide.MistakeLabel(entry), MistakeBookStore.CategoryMorpheme, answer,
                        question?.Prompt ?? $"「{entry.Form}」：哪个词表示「{current.PromptMeaning}」？", "正确答案：" + current.Word,
                        MistakeBookStore.GuideItemPrefix + entry.Id,
                        shown is { Length: >= 2 } ? shown : null, current.Word, current.IsText ? "text" : "word");
                    return;
                }
                // A mixed review keeps each word's own family.
                var form = current.GroupForm ?? group.RootForm;
                var sense = current.GroupMeaning ?? group.RootMeaning;
                var kind = form.EndsWith('-') ? "前缀" : form.StartsWith('-') ? "后缀" : "词根";
                mistakeBook.RecordWrong(current.Word, MistakeBookStore.CategoryGroup, answer,
                    $"{kind}「{form}」：哪个词表示「{current.PromptMeaning}」？", current.Explanation,
                    MistakeBookStore.GroupItemPrefix + form + "|" + sense);
            }
            catch (Exception error) when (error is System.IO.IOException or UnauthorizedAccessException or ArgumentException) { }
        }

        void MarkCorrect(MorphemePracticeMember current)
        {
            answeredCorrectly = true;
            if (!missedCurrent)
            {
                firstTryCorrect++;
                if (GuideOf(current) is { } entry) mistakeBook?.RecordRight(RootAffixGuide.MistakeLabel(entry), MistakeBookStore.CategoryMorpheme);
                else mistakeBook?.RecordRight(current.Word, MistakeBookStore.CategoryGroup);
            }
            feedbackText.Text = current.IsText ? $"✓ 正确！{current.Explanation}" : $"✓ 正确！{current.Word}：{current.Explanation}";
            feedbackText.Foreground = ThemeManager.Hex(ThemeManager.IsDark ? "#34D399" : "#0E7C55");
            feedbackText.Visibility = Visibility.Visible;
            if (speak != null && !current.IsText) _ = speak(current.Word, EnglishAccent.American);
            Render();
            nextBtn.Focus();
        }

        void ShowMiss(string text)
        {
            feedbackText.Text = text;
            feedbackText.Foreground = ThemeManager.Hex(ThemeManager.IsDark ? "#FB7185" : "#C4253F");
            feedbackText.Visibility = Visibility.Visible;
        }

        void SelectChoice(MorphemePracticeMember picked)
        {
            if (CurrentMember() is not { } current || answeredCorrectly) return;
            if (picked.Word.Equals(current.Word, StringComparison.OrdinalIgnoreCase))
            {
                MarkCorrect(current);
                return;
            }
            missedCurrent = true;
            RecordMiss(current, picked.Word);
            wrongPicked.Add(picked.Word);
            ShowMiss(picked.IsText ? $"✗ 「{picked.Word}」不对，再看看其他选项。"
                : picked.PromptMeaning.Length > 0 ? $"✗ {picked.Word} 表示「{picked.PromptMeaning}」，再看看其他词缀！"
                : $"✗ {picked.Word} 不对，再看看其他词。");
            Render();
        }

        void CheckSpelling()
        {
            if (CurrentMember() is not { } current || answeredCorrectly) return;
            var typed = spellingBox.Text.Trim();
            if (typed.Length == 0) return;
            if (typed.Equals(current.Word, StringComparison.OrdinalIgnoreCase))
            {
                MarkCorrect(current);
                return;
            }
            missedCurrent = true;
            RecordMiss(current, typed);
            spellingAttempts++;
            if (spellingAttempts >= 2)
            {
                // Reveal after the second miss so the round can continue.
                answeredCorrectly = true;
                ShowMiss($"✗ 正确拼写是 {current.Word}：{current.Explanation}");
                if (speak != null) _ = speak(current.Word, EnglishAccent.American);
                Render();
                nextBtn.Focus();
                return;
            }
            ShowMiss($"✗ 「{typed}」拼得不对，再试一次。");
            spellingBox.SelectAll();
            spellingBox.Focus();
        }

        void Advance()
        {
            if (finished)
            {
                StartQuiz(newRound: true);
                return;
            }
            if (!answeredCorrectly) return;
            currentIndex++;
            answeredCorrectly = false;
            missedCurrent = false;
            spellingAttempts = 0;
            recordedMiss = false;
            wrongPicked.Clear();
            spellingBox.Text = "";
            feedbackText.Visibility = Visibility.Collapsed;
            if (currentIndex >= questions.Count) finished = true;
            Render();
        }

        hintToggleBtn.Click += (_, _) =>
        {
            if (CurrentMember() is not { } current || answeredCorrectly) return;
            var affixes = current.Segments.Where(s => !s.IsTargetRoot).ToArray();
            affixHintText.Text = affixes.Length > 0
                ? "词缀线索：" + string.Join(" ＋ ", affixes.Select(a =>
                {
                    var rolePrefix = string.IsNullOrWhiteSpace(a.Role) ? "" : $"{a.Role}：";
                    return string.IsNullOrWhiteSpace(a.Meaning)
                        ? (string.IsNullOrWhiteSpace(a.Role) ? a.Form : $"{a.Form}（{a.Role}）")
                        : $"{a.Form}（{rolePrefix}{a.Meaning}）";
                }))
                : $"构词线索：{current.Explanation}";
            affixHintText.Visibility = Visibility.Visible;
        };

        restartBtn.Click += (_, _) => StartQuiz(newRound: true);
        nextBtn.Click += (_, _) => Advance();
        spellingCheck.Click += (_, _) => CheckSpelling();
        spellingBox.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter || answeredCorrectly) return;
            e.Handled = true;
            CheckSpelling();
        };

        dialog.PreviewKeyDown += (_, e) =>
        {
            if (e.Key is Key.Space or Key.Enter && (answeredCorrectly || finished))
            {
                e.Handled = true;
                if (!e.IsRepeat) Advance();
                return;
            }
            if (finished || answeredCorrectly || Keyboard.Modifiers != ModifierKeys.None) return;
            var question = questions[currentIndex];
            if (question.IsSpelling) return;
            var idx = e.Key switch
            {
                Key.D1 or Key.NumPad1 => 0,
                Key.D2 or Key.NumPad2 => 1,
                Key.D3 or Key.NumPad3 => 2,
                Key.D4 or Key.NumPad4 => 3,
                _ => -1
            };
            if (idx >= 0 && idx < question.Choices.Count)
            {
                e.Handled = true;
                if (!e.IsRepeat) SelectChoice(group.Members[question.Choices[idx]]);
            }
        };

        StartQuiz(newRound: false);
        return dialog;
    }
}
