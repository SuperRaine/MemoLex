using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using MemoLex.Core;
using MemoLex.Desktop;
using MemoLex.Services;

namespace MemoLex;

public partial class MainWindow
{
    private sealed record PendingWordContext(string Word, string? MatchedForm, string Sentence, string Translation, string Source);

    private readonly ContextSentenceStore _contextSentences = new();
    private readonly SpellingMistakeStore _spellingMistakes = new();
    private readonly MistakeBookStore _mistakeBook = new();
    // 「我的形近词」: loading it pushes the pairs into WordConfusionBank before the first lookup.
    private readonly UserConfusionStore _myConfusions = new(System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MemoLex", "confusion-pairs.json"));
    private readonly List<(Button Button, string Word, string Sentence)> _exampleSaveButtons = [];
    private PendingWordContext? _pendingContext;

    private void RefreshExampleSaveButtons()
    {
        var accountKey = MnemonicAccountKey;
        foreach (var (button, word, sentence) in _exampleSaveButtons)
        {
            var saved = _contextSentences.Contains(word, sentence, accountKey);
            button.Content = saved ? "✓ 已收藏" : "收藏例句";
        }
    }
    private bool _recallModeActive;
    private DispatcherTimer? _recallTimer;
    private DateTime _recallStartedAt;

    private void EnterRecallMode(string word)
    {
        StopRecallMode();
        _recallModeActive = true;
        var count = _preferences.SearchHistory
            .FirstOrDefault(h => h.Word.Equals(word, StringComparison.OrdinalIgnoreCase))?.LookupCount ?? 1;
        RecallPromptTitle.Text = count >= 2
            ? $"第 {count} 次查「{word}」，先回想 2 秒"
            : $"先回想 2 秒「{word}」的意思";
        RecallPromptSubtitle.Text = "先在脑海里想一想它的释义或用法，随时按空格 / 回车查看答案。";
        RecallCountdownText.Text = "回想 2 秒";
        RecallProgressFill.Width = 0;

        RecallMaskCard.Visibility = Visibility.Visible;
        DefinitionRevealBody.Visibility = Visibility.Collapsed;
        NotesDivider.Visibility = Visibility.Collapsed;
        NotesSection.Visibility = Visibility.Collapsed;
        SavedContextDivider.Visibility = Visibility.Collapsed;
        SavedContextSection.Visibility = Visibility.Collapsed;
        ExamplesDivider.Visibility = Visibility.Collapsed;
        ExamplesSection.Visibility = Visibility.Collapsed;
        RepeatedWordBanner.Visibility = Visibility.Collapsed;

        _recallStartedAt = DateTime.UtcNow;
        _recallTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        _recallTimer.Tick += (_, _) =>
        {
            if (!_recallModeActive) { _recallTimer?.Stop(); return; }
            var elapsed = (DateTime.UtcNow - _recallStartedAt).TotalMilliseconds;
            var ratio = Math.Clamp(elapsed / 2000.0, 0, 1);
            if (RecallProgressTrack.ActualWidth > 0)
                RecallProgressFill.Width = RecallProgressTrack.ActualWidth * ratio;
            if (ratio >= 1.0)
            {
                RecallCountdownText.Text = "可以查看了";
                _recallTimer?.Stop();
            }
            else
            {
                var remainSec = Math.Max(1, (int)Math.Ceiling((2000.0 - elapsed) / 1000.0));
                RecallCountdownText.Text = $"回想 {remainSec} 秒";
            }
        };
        _recallTimer.Start();
        UiMotion.Reveal(RecallMaskCard, distance: 4);
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
        {
            if (_recallModeActive) RecallRevealButton.Focus();
        }));
    }

    private void StopRecallMode()
    {
        if (_recallTimer != null)
        {
            _recallTimer.Stop();
            _recallTimer = null;
        }
        var wasActive = _recallModeActive;
        _recallModeActive = false;
        if (RecallMaskCard != null) RecallMaskCard.Visibility = Visibility.Collapsed;
        if (DefinitionRevealBody != null) DefinitionRevealBody.Visibility = Visibility.Visible;
        if (NotesDivider != null) NotesDivider.Visibility = Visibility.Visible;
        if (NotesSection != null) NotesSection.Visibility = Visibility.Visible;
        if (ExamplesDivider != null) ExamplesDivider.Visibility = Visibility.Visible;
        if (ExamplesSection != null) ExamplesSection.Visibility = Visibility.Visible;
        if (wasActive && ValidWord(_word))
        {
            UpdateSavedContextVisibility(_word);
            UpdateRepeatedWordBanner();
        }
    }

    private void RevealFromRecallMode()
    {
        if (!_recallModeActive) return;
        StopRecallMode();
        UiMotion.Reveal(DefinitionRevealBody, distance: 4);
        StatusText.Text = "已揭晓释义。";
    }

    private void RecallRevealButton_Click(object sender, RoutedEventArgs e) => RevealFromRecallMode();
    private void RepeatedRecallButton_Click(object sender, RoutedEventArgs e)
    {
        if (ValidWord(_word)) EnterRecallMode(_word);
    }

    private void SyncRecallModeToggle()
    {
        if (RecallModeToggle == null) return;
        RecallModeToggle.IsChecked = _preferences.RecallModeEnabled;
        RecallModeToggle.ToolTip = _preferences.RecallModeEnabled
            ? "先回想模式（已开启）：再次查询已查过的单词时会先遮住释义 2 秒，点击可关闭"
            : "先回想模式（已关闭）：开启后，再次查询已查过的单词时会先遮住释义 2 秒，帮你主动回忆";
    }

    private void RecallModeToggle_Click(object sender, RoutedEventArgs e)
    {
        var enabled = RecallModeToggle.IsChecked == true;
        _preferences.RecallModeEnabled = enabled;
        _preferences.Save();
        SyncRecallModeToggle();
        if (!enabled && _recallModeActive)
            StopRecallMode();
        StatusText.Text = enabled
            ? "已开启「先回想」模式，再次查询已查过的单词将先遮住释义 2 秒。"
            : "已关闭「先回想」模式。";
    }

    private void UpdateContextCaptureBanner(string word)
    {
        if (ContextCaptureBanner == null) return;
        if (_pendingContext is { } ctx && ctx.Word.Equals(word, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(ctx.Sentence))
        {
            ContextCaptureSourceText.Text = $"来自「{ctx.Source}」";
            ContextCaptureSentenceText.Text = ctx.Sentence;
            var alreadySaved = _contextSentences.Contains(ctx.Word, ctx.Sentence, MnemonicAccountKey);
            SavePendingContextButton.Content = alreadySaved ? "✓ 已收藏" : "＋ 收藏例句";
            SavePendingContextButton.IsEnabled = !alreadySaved;
            ContextCaptureBanner.Visibility = Visibility.Visible;
        }
        else
        {
            ContextCaptureBanner.Visibility = Visibility.Collapsed;
        }
    }

    private void SavePendingContextButton_Click(object sender, RoutedEventArgs e)
    {
        if (_pendingContext is not { } ctx) return;
        if (_contextSentences.Contains(ctx.Word, ctx.Sentence, MnemonicAccountKey))
        {
            SavePendingContextButton.Content = "✓ 已收藏";
            SavePendingContextButton.IsEnabled = false;
            return;
        }
        _contextSentences.Save(ctx.Word, ctx.Sentence, ctx.Translation, ctx.Source, ctx.MatchedForm, MnemonicAccountKey);
        SavePendingContextButton.Content = "✓ 已收藏";
        SavePendingContextButton.IsEnabled = false;
        RenderSavedContexts(_word);
        RefreshExampleSaveButtons();
        UpdateContextReviewButtons();
        StatusText.Text = $"已收藏「{ctx.Word}」的例句";
    }

    private void UpdateSavedContextVisibility(string word)
    {
        var valid = !_recallModeActive && ValidWord(word);
        var hasItems = valid && _contextSentences.List(word, MnemonicAccountKey).Count > 0;
        if (SavedContextDivider != null) SavedContextDivider.Visibility = hasItems ? Visibility.Visible : Visibility.Collapsed;
        if (SavedContextSection != null) SavedContextSection.Visibility = hasItems ? Visibility.Visible : Visibility.Collapsed;
        if (EmptyAddContextButton != null) EmptyAddContextButton.Visibility = valid && !hasItems ? Visibility.Visible : Visibility.Collapsed;
        if (AddContextSentenceButton != null) AddContextSentenceButton.IsEnabled = valid;
    }

    private void RenderSavedContexts(string word)
    {
        if (SavedContextPanel == null) return;
        SavedContextPanel.Children.Clear();
        if (!ValidWord(word))
        {
            UpdateSavedContextVisibility("");
            return;
        }
        var accountKey = MnemonicAccountKey;
        var items = _contextSentences.List(word, accountKey);
        if (items.Count == 0)
        {
            UpdateSavedContextVisibility(word);
            return;
        }

        var cloudCount = items.Count(item => item.IsCloud);
        SavedContextHintText.Text = cloudCount > 0
            ? $"本词 {items.Count} 条（云端 {cloudCount}）"
            : $"本词 {items.Count} 条";
        var pillStyle = TryFindResource("PillButton") as Style;
        foreach (var item in items)
        {
            var captured = item;
            var card = new StackPanel();
            var head = new DockPanel { Margin = new Thickness(0, 0, 0, 7) };

            var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(actions, Dock.Right);

            var speakBtn = new Button
            {
                Content = "朗读",
                FontSize = 11,
                Padding = new Thickness(9, 3, 9, 3),
                Margin = new Thickness(6, 0, 0, 0),
                ToolTip = "朗读例句"
            };
            if (pillStyle != null) speakBtn.Style = pillStyle;
            speakBtn.Click += async (_, _) => await SpeakExampleAsync(speakBtn, captured.Sentence);

            var editBtn = new Button
            {
                Content = "编辑",
                FontSize = 11,
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(6, 0, 0, 0),
                Background = System.Windows.Media.Brushes.Transparent,
                BorderThickness = new Thickness(0),
                ToolTip = "编辑例句内容、译文或同步到墨墨云端"
            };
            editBtn.SetResourceReference(Control.ForegroundProperty, "AccentDeepBrush");
            editBtn.Click += (_, _) => OpenContextSentenceEditor(captured);

            var removeBtn = new Button
            {
                Content = "删除",
                FontSize = 11,
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(2, 0, 0, 0),
                Background = System.Windows.Media.Brushes.Transparent,
                BorderThickness = new Thickness(0),
                ToolTip = captured.IsCloud ? "删除这条云端例句（同步移除云端与本机）" : "删除这条本地例句"
            };
            removeBtn.SetResourceReference(Control.ForegroundProperty, "MutedBrush");
            removeBtn.Click += async (_, _) =>
            {
                removeBtn.IsEnabled = false;
                try { await DeleteContextSentenceAsync(captured, rethrowOnError: false); }
                finally { removeBtn.IsEnabled = true; }
            };

            actions.Children.Add(speakBtn);
            actions.Children.Add(editBtn);
            actions.Children.Add(removeBtn);
            head.Children.Add(actions);

            var badges = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            var originLabel = captured.IsCloud ? "云端例句" : captured.HasUnsyncedCloudEdit ? "待同步" : "本地例句";
            var originBadge = new Border
            {
                CornerRadius = new CornerRadius(9),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(7, 2, 7, 2),
                Margin = new Thickness(0, 1, 6, 1),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = originLabel, FontSize = 10.5, FontWeight = FontWeights.SemiBold }
            };
            if (captured.IsCloud)
            {
                originBadge.SetResourceReference(Border.BackgroundProperty, "SelectedBgBrush");
                originBadge.SetResourceReference(Border.BorderBrushProperty, "PillBorderBrush");
                ((TextBlock)originBadge.Child).SetResourceReference(TextBlock.ForegroundProperty, "AccentDeepBrush");
            }
            else if (captured.HasUnsyncedCloudEdit)
            {
                originBadge.SetResourceReference(Border.BackgroundProperty, "WarnBgBrush");
                originBadge.SetResourceReference(Border.BorderBrushProperty, "WarnBorderBrush");
                ((TextBlock)originBadge.Child).SetResourceReference(TextBlock.ForegroundProperty, "WarnFgBrush");
            }
            else
            {
                originBadge.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
                originBadge.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
                ((TextBlock)originBadge.Child).SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
            }
            badges.Children.Add(originBadge);

            var meta = captured.ReviewCount > 0
                ? $"{captured.Source} · 已自测 {captured.ReviewCount} 次"
                : captured.Source;
            var badge = new Border
            {
                CornerRadius = new CornerRadius(9),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(0, 1, 5, 1),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = meta,
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold
                }
            };
            badge.SetResourceReference(Border.BackgroundProperty, "PillBgBrush");
            badge.SetResourceReference(Border.BorderBrushProperty, "PillBorderBrush");
            ((TextBlock)badge.Child).SetResourceReference(TextBlock.ForegroundProperty, "AccentDeepBrush");
            badges.Children.Add(badge);

            if (captured.Tags is { Count: > 0 })
            {
                foreach (var tag in captured.Tags.Take(4))
                {
                    var tagBadge = new Border
                    {
                        CornerRadius = new CornerRadius(8),
                        BorderThickness = new Thickness(1),
                        Padding = new Thickness(6, 1.5, 6, 1.5),
                        Margin = new Thickness(0, 1, 4, 1),
                        VerticalAlignment = VerticalAlignment.Center,
                        Child = new TextBlock { Text = tag, FontSize = 10.5 }
                    };
                    tagBadge.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
                    tagBadge.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
                    ((TextBlock)tagBadge.Child).SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                    badges.Children.Add(tagBadge);
                }
            }

            head.Children.Add(badges);
            card.Children.Add(head);

            var matchSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ExampleText.NormalizeLookup(word) };
            if (!string.IsNullOrWhiteSpace(captured.MatchedForm))
                matchSet.Add(ExampleText.NormalizeLookup(captured.MatchedForm));
            card.Children.Add(BuildSentenceText(captured.Sentence, matchSet, word, 15));

            if (!string.IsNullOrWhiteSpace(captured.Translation))
            {
                var zh = new TextBlock
                {
                    Text = captured.Translation,
                    FontSize = 13,
                    LineHeight = 22,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 7, 0, 0)
                };
                zh.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                card.Children.Add(zh);
            }

            var border = new Border
            {
                Child = card,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(11),
                Padding = new Thickness(15, 12, 15, 13),
                Margin = new Thickness(0, 0, 0, 9)
            };
            border.SetResourceReference(Border.BackgroundProperty, "CardSoftBrush");
            border.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
            SavedContextPanel.Children.Add(border);
        }
        UpdateSavedContextVisibility(word);
    }

    private void MySentencesButton_Click(object sender, RoutedEventArgs e) => OpenMySentencesDialog();
    private void MyConfusionsButton_Click(object sender, RoutedEventArgs e) => OpenMyConfusions();
    private void MistakeBookButton_Click(object sender, RoutedEventArgs e) => OpenMistakeBookDialog();

    private void OpenMistakeBookDialog()
    {
        if (!_ready) return;
        _mistakeBook.MarkViewed();
        UpdateContextReviewButtons();
        var activePad = NotepadCombo.SelectedItem as CloudNotepad;
        Func<IReadOnlyList<string>, Task<string>>? cloudAdd = _allowCloud && _tokens.HasToken && activePad != null
            ? async words =>
            {
                var full = await ReadNotepadAsync(activePad.Id);
                var existing = new HashSet<string>(NotepadContent.Words(full.Content), StringComparer.OrdinalIgnoreCase);
                var fresh = words.Where(w => !existing.Contains(w)).ToArray();
                if (fresh.Length == 0)
                    return $"所选 {words.Count} 个错题均已在「{full.Title}」中。";
                var updatedContent = NotepadContent.AddWords(full.Content, fresh);
                var saved = await _api.UpdateNotepadAsync(full, full.Title, full.Brief, updatedContent, _accountCts.Token);
                ApplyNotepadSnapshot(saved);
                return $"✓ 已将 {fresh.Length} 个错题加入「{saved.Title}」" + (words.Count > fresh.Length ? $"（跳过 {words.Count - fresh.Length} 个已存在）" : "");
            }
            : null;

        var dialog = MistakeBookDialog.Build(
            this,
            loadItems: category => _mistakeBook.List(category),
            lookupEntry: w => _dictionary.Lookup(w),
            lookupWord: w => _ = LoadWordAsync(w),
            speakWord: (w, accent) => PlaySpeechAsync(w, accent),
            removeWord: (w, category) =>
            {
                var ok = _mistakeBook.Remove(w, category);
                UpdateContextReviewButtons();
                return ok;
            },
            startSpellingQuiz: (ownerWindow, words) =>
            {
                var sampled = _mistakeBook.PickWeightedRandom(words, category: MistakeBookStore.CategorySpelling);
                if (sampled.Count == 0) return;
                var practice = StubbornFlashcards.Build(
                    ownerWindow,
                    sampled,
                    _dictionary,
                    _onlineDictionary,
                    word => _mnemonics.Get(word, MnemonicAccountKey).FirstOrDefault()?.Text,
                    persistProgress: false,
                    title: "拼写错题 · 默写抽测",
                    speak: (w, accent) => PlaySpeechAsync(w, accent),
                    getMnemonics: w => _mnemonics.Get(w, MnemonicAccountKey),
                    mnemonicStore: _mnemonics,
                    preferences: _preferences,
                    spellingMistakes: _spellingMistakes,
                    contextSentences: _contextSentences,
                    accountKey: MnemonicAccountKey,
                    mistakeBook: _mistakeBook,
                    startInSpellingMode: true);
                practice.ShowDialog();
                UpdateContextReviewButtons();
            },
            startSentenceQuiz: async (ownerWindow, selectedItems) =>
            {
                var filterWords = selectedItems.Select(i => i.Word).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
                var picked = _mistakeBook.PickWeightedRandomItems(MistakeBookStore.CategorySentence, filterWords);
                if (picked.Count == 0) return "当前没有今日待抽测的例句错题（同一天内做过的不重复抽）。";
                var deck = MistakeBookStore.BuildSentenceDeck(picked, _contextSentences.List(null, MnemonicAccountKey));
                if (deck.Count == 0) return "这些例句错题缺少对应例句，请先在「我的例句」中补充例句。";
                await OpenContextSentenceReviewAsync(deck, ownerWindow, persistProgress: false, title: "例句错题 · 四选一抽测");
                UpdateContextReviewButtons();
                return null;
            },
            addToCloudNotepad: cloudAdd,
            activeNotepadTitle: activePad?.Title,
            openMorphemeQuiz: limit => Dispatcher.BeginInvoke(() => OpenRootAffixMistakeQuiz(limit)),
            openGuideEntry: id => Dispatcher.BeginInvoke(() => OpenRootAffixGuide(id)),
            practiceGroup: (form, meaning) => OpenMorphemePractice(form, meaning, ""),
            practiceGuideEntry: OpenGuideEntryMistakePractice,
            getQuizLimit: category => category switch
            {
                MistakeBookStore.CategorySentence => _preferences.MistakeLimitSentence,
                MistakeBookStore.CategoryMorpheme => _preferences.MistakeLimitMorpheme,
                MistakeBookStore.CategoryGroup => _preferences.MistakeLimitGroup,
                _ => _preferences.MistakeLimitSpelling
            },
            setQuizLimit: (category, limit) =>
            {
                switch (category)
                {
                    case MistakeBookStore.CategorySentence: _preferences.MistakeLimitSentence = limit; break;
                    case MistakeBookStore.CategoryMorpheme: _preferences.MistakeLimitMorpheme = limit; break;
                    case MistakeBookStore.CategoryGroup: _preferences.MistakeLimitGroup = limit; break;
                    default: _preferences.MistakeLimitSpelling = limit; break;
                }
                _preferences.Save();
            },
            startRootQuiz: (ownerWindow, items) =>
            {
                var round = MorphemeGroupPractice.BuildGuideMistakeRound(_mnemonics, items, w => _dictionary.Lookup(w)?.DisplayMeaning, items.Count);
                if (round == null)
                {
                    StatusText.Text = "这些词根词缀的词族成员不足，暂时无法出题。";
                    return;
                }
                Desktop.MorphemeGroupPracticeDialog.Build(ownerWindow, round,
                    speak: (w, accent) => PlaySpeechAsync(w, accent),
                    lookupWord: w => _ = LoadWordAsync(w),
                    mistakeBook: _mistakeBook).ShowDialog();
                UpdateContextReviewButtons();
            },
            startGroupQuiz: (ownerWindow, items) =>
            {
                var round = MorphemeGroupPractice.BuildMistakeRound(_mnemonics, items, w => _dictionary.Lookup(w)?.DisplayMeaning, items.Count);
                if (round == null)
                {
                    StatusText.Text = "这些错题的词族成员不足，暂时无法出题。";
                    return;
                }
                Desktop.MorphemeGroupPracticeDialog.Build(ownerWindow, round,
                    speak: (w, accent) => PlaySpeechAsync(w, accent),
                    lookupWord: w => _ = LoadWordAsync(w),
                    mistakeBook: _mistakeBook).ShowDialog();
                UpdateContextReviewButtons();
            });
        dialog.ShowDialog();
        _mistakeBook.MarkViewed();
        UpdateContextReviewButtons();
    }

    private void OpenMySentencesDialog()
    {
        if (!_ready) return;
        var dialog = MySentencesDialog.Build(
            this,
            loadItems: () => _contextSentences.List(null, MnemonicAccountKey),
            lookupWord: w => _ = LoadWordAsync(w),
            speakSentence: (btn, text) => SpeakExampleAsync(btn, text),
            openEditor: (ownerWindow, item) => OpenContextSentenceEditor(
                item,
                explicitWord: item?.Word ?? (ValidWord(_word) ? _word : ""),
                dialogOwner: ownerWindow,
                allowEditWord: item == null),
            deleteItem: (ownerWindow, item) => DeleteContextSentenceAsync(item, rethrowOnError: false, dialogOwner: ownerWindow),
            startReview: (ownerWindow, deck, persistProgress) => OpenContextSentenceReviewAsync(deck, ownerWindow, persistProgress),
            loadSavedProgress: () =>
            {
                var validIds = _contextSentences.List(null, MnemonicAccountKey)
                    .Select(x => x.Id)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                return ContextQuizProgressStore.Load(_tokens.ProfileDirectory, MnemonicAccountKey, validIds);
            });
        dialog.ShowDialog();
        RefreshContextSentenceViews(_word);
    }

    private void AddContextSentenceButton_Click(object sender, RoutedEventArgs e) => OpenContextSentenceEditor(null);

    private void OpenContextSentenceEditor(
        ContextSentenceItem? original,
        string? explicitWord = null,
        Window? dialogOwner = null,
        bool allowEditWord = false)
    {
        var initialWord = (original?.Word ?? explicitWord ?? _word ?? "").Trim();
        if (!_ready || (!allowEditWord && !ValidWord(initialWord))) return;
        var account = _accountVersion;
        var accountKey = MnemonicAccountKey;
        var canSync = _allowCloud && _tokens.HasToken;
        var currentItem = original;
        var owner = dialogOwner ?? this;

        var dialog = ContextSentenceEditor.Build(
            owner,
            initialWord,
            currentItem,
            canSync,
            async (draft, sync) =>
            {
                var targetWord = ExampleText.NormalizeLookup(draft.Word).Trim();
                if (!ValidWord(targetWord))
                    throw new ArgumentException("请输入有效的英文单词或短语（最多 100 个字符）。");
                var existingCloudId = currentItem != null && currentItem.AccountKey == accountKey ? currentItem.CloudId : null;
                var localSaved = _contextSentences.SaveEdit(
                    currentItem?.Id,
                    targetWord,
                    draft.Sentence,
                    draft.Translation,
                    draft.Source,
                    draft.Tags,
                    cloudId: existingCloudId,
                    origin: "local",
                    accountKey: existingCloudId != null ? accountKey : null,
                    matchedForm: currentItem?.MatchedForm);
                currentItem = localSaved;
                RefreshContextSentenceViews(targetWord);

                if (!sync)
                {
                    StatusText.Text = existingCloudId != null
                        ? "例句已保存到本地（尚未同步到云端）。"
                        : "例句已保存到本地。";
                    return;
                }

                if (account != _accountVersion || accountKey == null)
                    throw new MaiMemoException("账号状态已变更，本地已保存，请重新打开例句后同步。");

                try
                {
                    var voc = _vocabulary?.Spelling.Equals(targetWord, StringComparison.OrdinalIgnoreCase) == true
                        ? _vocabulary
                        : await _api.ResolveWordAsync(targetWord, _accountCts.Token);
                    if (voc == null) throw new MaiMemoException("墨墨暂未收录这个单词。");
                    var synced = await _api.SavePhraseAsync(
                        voc.Id,
                        existingCloudId,
                        localSaved.Sentence,
                        localSaved.Translation,
                        localSaved.Tags,
                        localSaved.Source,
                        _accountCts.Token);
                    currentItem = _contextSentences.SaveEdit(
                        localSaved.Id,
                        targetWord,
                        synced.Text,
                        synced.Interpretation,
                        synced.Origin,
                        synced.Tags,
                        cloudId: synced.Id,
                        origin: "cloud",
                        accountKey: accountKey,
                        matchedForm: localSaved.MatchedForm);
                    _cloudCache.Remove((_accountCredentialKey ?? "offline") + ":" + targetWord.ToLowerInvariant());
                    RefreshContextSentenceViews(targetWord);
                    StatusText.Text = "例句已同步到墨墨云端。";
                }
                catch (Exception error)
                {
                    SetAccountError(error);
                    throw new MaiMemoException("已保存到本地，未能同步到墨墨：" + UserError(error));
                }
            },
            delete: currentItem == null ? null : () => DeleteContextSentenceAsync(currentItem, rethrowOnError: true, dialogOwner: owner),
            allowEditWord: allowEditWord);

        dialog.ShowDialog();
    }

    private async Task<bool> DeleteContextSentenceAsync(ContextSentenceItem item, bool rethrowOnError = false, Window? dialogOwner = null)
    {
        var accountKey = MnemonicAccountKey;
        var hasCloudCopy = !string.IsNullOrWhiteSpace(item.CloudId) && item.AccountKey == accountKey;
        if (hasCloudCopy)
        {
            if (!InputDialog.Confirm(
                    dialogOwner ?? this,
                    "删除云端例句",
                    "这条例句已同步到墨墨云端。确认后将同时从本机和墨墨云端删除，手机端也会同步移除。",
                    "确认删除"))
                return false;

            if (!_allowCloud || !_tokens.HasToken)
            {
                const string message = "当前未登录墨墨账号，无法删除云端例句。";
                StatusText.Text = message;
                if (rethrowOnError) throw new MaiMemoException(message);
                return false;
            }
            try
            {
                var voc = _vocabulary?.Spelling.Equals(item.Word, StringComparison.OrdinalIgnoreCase) == true
                    ? _vocabulary
                    : await _api.ResolveWordAsync(item.Word, _accountCts.Token);
                await _api.DeletePhraseAsync(item.CloudId!, voc?.Id, _accountCts.Token);
                _cloudCache.Remove((_accountCredentialKey ?? "offline") + ":" + item.Word.ToLowerInvariant());
            }
            catch (Exception error)
            {
                SetAccountError(error);
                var message = "删除云端例句失败：" + UserError(error);
                StatusText.Text = message;
                if (rethrowOnError) throw new MaiMemoException(message);
                return false;
            }
        }

        _contextSentences.Remove(item.Id);
        RefreshContextSentenceViews(_word);
        StatusText.Text = hasCloudCopy ? "已从本机和墨墨云端删除例句。" : "已删除例句。";
        return true;
    }

    private void RefreshContextSentenceViews(string word)
    {
        if (ValidWord(word) && word.Equals(_word, StringComparison.OrdinalIgnoreCase))
        {
            RenderSavedContexts(_word);
            RefreshExampleSaveButtons();
            UpdateContextCaptureBanner(_word);
        }
        UpdateContextReviewButtons();
    }

    private void UpdateContextReviewButtons()
    {
        var count = _contextSentences.CountForAccount(MnemonicAccountKey);
        if (MySentencesButton != null)
            MySentencesButton.ToolTip = count > 0
                ? $"我的例句（共 {count} 条 · 浏览、编辑与例句自测）"
                : "我的例句（浏览、编辑与例句自测）";
        var confusionCount = _myConfusions.Count;
        if (MyConfusionsButton != null)
            MyConfusionsButton.ToolTip = confusionCount > 0
                ? $"{UserConfusionText.ListTitle}（共 {confusionCount} 对 · 管理与形近词抽测）"
                : $"{UserConfusionText.ListTitle}（管理与形近词抽测）";
        var spellMistakes = _mistakeBook.List(MistakeBookStore.CategorySpelling).Count;
        var sentMistakes = _mistakeBook.List(MistakeBookStore.CategorySentence).Count;
        if (MistakeBookButton != null)
            MistakeBookButton.ToolTip = (spellMistakes + sentMistakes) > 0
                ? $"错题本（拼写错题 {spellMistakes} · 例句错题 {sentMistakes}）"
                : "错题本（拼写错题 / 例句错题分类巩固）";
        if (MistakeBookDot != null)
            MistakeBookDot.Visibility = _mistakeBook.HasUnread ? Visibility.Visible : Visibility.Collapsed;
    }

    private async Task OpenContextSentenceReviewAsync(
        IReadOnlyList<ContextSentenceItem> deck,
        Window? dialogOwner = null,
        bool persistProgress = false,
        string? title = null)
    {
        if (deck.Count == 0)
        {
            StatusText.Text = "当前没有可用于自测的例句。";
            return;
        }

        var profile = _tokens.ProfileDirectory;
        var accountKey = MnemonicAccountKey;
        var orderedItems = deck.ToArray();
        var validIds = orderedItems.Select(item => item.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var savedProgress = persistProgress ? ContextQuizProgressStore.Load(profile, accountKey, validIds) : null;

        IReadOnlyList<ContextQuizQuestion> questions;
        if (savedProgress is { Questions.Length: > 0 } && savedProgress.CurrentIndex < savedProgress.Questions.Length)
        {
            questions = savedProgress.Questions;
        }
        else
        {
            questions = await ContextSentenceQuiz.BuildQuestionsAsync(
                orderedItems,
                _dictionary,
                _related,
                _mnemonics,
                accountKey);
        }
        if (questions.Count == 0) return;

        var byId = orderedItems.ToDictionary(item => item.Id, StringComparer.OrdinalIgnoreCase);
        var dialog = ContextSentenceQuizDialog.Build(
            dialogOwner ?? this,
            questions,
            rebuildForRetry: async retryQuestions =>
            {
                var retryItems = retryQuestions
                    .Select(q => byId.GetValueOrDefault(q.ItemId))
                    .Where(item => item != null)
                    .Cast<ContextSentenceItem>()
                    .ToArray();
                return await ContextSentenceQuiz.BuildQuestionsAsync(
                    retryItems.Length > 0 ? retryItems : orderedItems,
                    _dictionary,
                    _related,
                    _mnemonics,
                    accountKey);
            },
            onReviewed: id => _contextSentences.RecordReview(id),
            speakSentence: (btn, text) => SpeakExampleAsync(btn, text),
            lookupWord: w =>
            {
                if (dialogOwner != null && dialogOwner != this) dialogOwner.Close();
                _ = LoadWordAsync(w);
            },
            mistakeBook: _mistakeBook,
            myConfusions: _myConfusions,
            savedProgress: savedProgress,
            persistProgress: persistProgress,
            onProgressChanged: snap => ContextQuizProgressStore.Save(profile, accountKey, snap),
            onClearProgress: () => ContextQuizProgressStore.Remove(profile, accountKey),
            rebuildFreshAll: async () =>
            {
                var latestAll = _contextSentences.List(null, accountKey);
                return await ContextSentenceQuiz.BuildQuestionsAsync(
                    latestAll.Count > 0 ? latestAll : orderedItems,
                    _dictionary,
                    _related,
                    _mnemonics,
                    accountKey);
            },
            title: title);
        dialog.ShowDialog();
        UpdateContextReviewButtons();
        if (ValidWord(_word)) RenderSavedContexts(_word);
    }

    private CacheMaintenanceHost BuildCacheMaintenance()
    {
        var profile = _tokens.ProfileDirectory;
        var updatesDir = Path.Combine(profile, "updates");
        var browserDir = Path.Combine(profile, "dictionary-browser");

        IReadOnlyList<CacheCategoryItem> Load()
        {
            var historyCount = _preferences.SearchHistory.Count;
            var contextCount = _contextSentences.CountForAccount(MnemonicAccountKey);
            var contextBytes = _contextSentences.FileSizeBytes;
            var spellingCount = _spellingMistakes.ActiveCount;
            var spellingBytes = _spellingMistakes.FileSizeBytes;
            var mistakeCount = _mistakeBook.Count;
            var mistakeBytes = _mistakeBook.FileSizeBytes;
            var (flashcardCount, flashcardBytes) = FlashcardProgressStore.MeasureAll(profile);
            var (stubbornCount, stubbornBytes) = StubbornWordCache.MeasureAll(profile);
            var memoryCount = _cloudCache.Count + _examples.CachedCount + _onlineDictionary.CachedCount + _translation.CachedCount + _pronunciation.CachedCount;
            var tempDiskBytes = CacheMaintenanceHost.MeasureDirectoryBytes(updatesDir) + CacheMaintenanceHost.MeasureDirectoryBytes(browserDir);
            var networkTotalBytes = _pronunciation.CachedBytes + tempDiskBytes;
            // The handbook quiz round in progress counts as one more 自测进度.
            if (RootAffixQuizProgress.Exists)
            {
                flashcardCount++;
                flashcardBytes += RootAffixQuizProgress.FileSizeBytes;
            }
            if (spellingCount == 0) spellingBytes = 0;

            var items = new Dictionary<string, CacheCategoryItem>
            {
                ["history"] = CacheCategoryItem.Of("history", historyCount, 0),
                ["contexts"] = CacheCategoryItem.Of("contexts", contextCount, contextCount > 0 ? contextBytes : 0),
                ["mistakes"] = CacheCategoryItem.Of("mistakes", mistakeCount, mistakeCount > 0 ? mistakeBytes : 0),
                ["myConfusions"] = CacheCategoryItem.Of("myConfusions", _myConfusions.Count,
                    _myConfusions.Count > 0 ? _myConfusions.FileSizeBytes : 0),
                ["spelling"] = CacheCategoryItem.Of("spelling", spellingCount, spellingBytes),
                ["flashcards"] = CacheCategoryItem.Of("flashcards", flashcardCount, flashcardCount > 0 ? flashcardBytes : 0),
                ["stubborn"] = CacheCategoryItem.Of("stubborn", stubbornCount, stubbornCount > 0 ? stubbornBytes : 0),
                ["network"] = CacheCategoryItem.Of("network", memoryCount, networkTotalBytes)
            };
            return LocalDataText.Categories.Select(c => items[c.Id]).ToArray();
        }

        string ClearOne(string id)
        {
            switch (id)
            {
                case "history":
                    _preferences.ClearHistory();
                    _preferences.Save();
                    UpdateHistory();
                    _ = UpdateSuggestionsAsync(SearchBox.Text);
                    UpdateRepeatedWordBanner();
                    break;
                case "contexts":
                    _contextSentences.Clear();
                    RefreshAfterContextChange();
                    break;
                case "mistakes":
                    _mistakeBook.Clear();
                    UpdateContextReviewButtons();
                    break;
                case "myConfusions":
                    _myConfusions.Clear();
                    UpdateContextReviewButtons();
                    break;
                case "spelling":
                    _spellingMistakes.Clear();
                    break;
                case "flashcards":
                    FlashcardProgressStore.RemoveAll(profile);
                    RootAffixQuizProgress.Clear();
                    break;
                case "stubborn":
                    StubbornWordCache.RemoveAll(profile);
                    ResetStubbornWords();
                    break;
                case "network":
                    _cloudCache.Clear();
                    _examples.ClearCache();
                    _onlineDictionary.ClearCache();
                    _translation.ClearCache();
                    _pronunciation.ClearCache();
                    CacheMaintenanceHost.ClearDirectoryBestEffort(updatesDir);
                    CacheMaintenanceHost.ClearDirectoryBestEffort(browserDir);
                    break;
                default:
                    return "";
            }
            return LocalDataText.For(id).Cleared;
        }

        string ClearAll()
        {
            var items = Load().Where(c => c.HasData).ToArray();
            if (items.Length == 0) return LocalDataText.NothingToClear;
            foreach (var item in items) ClearOne(item.Id);
            return LocalDataText.ClearedAll(items.Length);
        }

        return new CacheMaintenanceHost(Load, ClearOne, ClearAll)
        {
            BackupParts = () =>
            [
                new LocalDataPart("mistake-book.json", _mistakeBook.FilePath, _mistakeBook.Reload),
                new LocalDataPart("confusion-pairs.json", _myConfusions.FilePath, _myConfusions.Reload),
                new LocalDataPart("spelling-mistakes.json", _spellingMistakes.FilePath, _spellingMistakes.Reload),
                // The quiz store reads its file each time; nothing is kept in memory.
                new LocalDataPart("root-affix-quiz.json", RootAffixQuizProgress.FilePath, () => { }),
                new LocalDataPart("context-sentences.json", _contextSentences.FilePath, _contextSentences.Reload)
            ],
            AfterImport = RefreshAfterContextChange
        };
    }

    /// <summary>The main window's sentence and mistake-book views after the saved sentences changed.</summary>
    private void RefreshAfterContextChange()
    {
        UpdateContextReviewButtons();
        if (!ValidWord(_word)) return;
        RenderSavedContexts(_word);
        RefreshExampleSaveButtons();
        UpdateContextCaptureBanner(_word);
    }

    /// <summary>「我的形近词」: standalone manager for personal pairs, common look-alike groups, and look-alike quizzes.</summary>
    private void OpenMyConfusions()
    {
        if (!_ready) return;
        var dialog = MyConfusionsDialog.Build(
            this,
            _myConfusions,
            _dictionary,
            _related,
            speakWord: (w, accent) => PlaySpeechAsync(w, accent),
            lookupWord: w => _ = LoadWordAsync(w),
            compare: (a, b) => _ = OpenWordContrastAsync(a, "similar", b),
            startMineQuiz: async (ownerWindow, pairs, limit) =>
            {
                var mode = ConfusionQuizMode.Normalize(_preferences.ConfusionQuizMode);
                var groupKeys = new HashSet<string>(pairs.Select(p => p.GroupKey), StringComparer.OrdinalIgnoreCase);
                IReadOnlyList<UserConfusionPair> FreshPairs() =>
                    _myConfusions.All.Where(p => groupKeys.Contains(p.GroupKey)).ToArray();

                var round = await ConfusionQuiz.BuildMineAsync(
                    FreshPairs(), _dictionary, _related, _mnemonics, MnemonicAccountKey, mode, limit);
                if (round == null)
                {
                    StatusText.Text = pairs.Count > 0 && pairs.All(p => p.IsTestedToday())
                        ? "当前形近词今天已全部抽测过，同一天内不重复抽取。"
                        : "当前词组缺少可用释义，暂时无法出题。";
                    return;
                }
                OpenConfusionQuizDialog(
                    ownerWindow,
                    round,
                    rebuild: nextMode => ConfusionQuiz.BuildMineAsync(
                        FreshPairs(), _dictionary, _related, _mnemonics, MnemonicAccountKey, nextMode, limit));
            },
            startCommonQuiz: async (ownerWindow, groups, limit, customTitle) =>
            {
                var mode = ConfusionQuizMode.Normalize(_preferences.ConfusionQuizMode);
                var round = await ConfusionQuiz.BuildCommonAsync(
                    groups, _dictionary, _related, _mnemonics, MnemonicAccountKey, _myConfusions, mode, limit, customTitle);
                if (round == null)
                {
                    StatusText.Text = "暂时无法生成形近词抽测题目。";
                    return;
                }
                OpenConfusionQuizDialog(
                    ownerWindow,
                    round,
                    rebuild: nextMode => ConfusionQuiz.BuildCommonAsync(
                        groups, _dictionary, _related, _mnemonics, MnemonicAccountKey, _myConfusions, nextMode, limit, customTitle));
            },
            startGroupQuiz: async (ownerWindow, group) =>
            {
                var mode = ConfusionQuizMode.Normalize(_preferences.ConfusionQuizMode);
                var round = await ConfusionQuiz.BuildGroupAsync(
                    group, _dictionary, _related, _mnemonics, MnemonicAccountKey, _myConfusions, mode);
                if (round == null)
                {
                    StatusText.Text = "该形近组暂时无法生成抽测题目。";
                    return;
                }
                OpenConfusionQuizDialog(
                    ownerWindow,
                    round,
                    rebuild: nextMode => ConfusionQuiz.BuildGroupAsync(
                        group, _dictionary, _related, _mnemonics, MnemonicAccountKey, _myConfusions, nextMode));
            },
            getQuizLimit: () => _preferences.ConfusionQuizLimit,
            setQuizLimit: limit =>
            {
                _preferences.ConfusionQuizLimit = limit;
                _preferences.Save();
            },
            getSortNewest: () => _preferences.MyConfusionsSortNewest,
            setSortNewest: newest =>
            {
                _preferences.MyConfusionsSortNewest = newest;
                _preferences.Save();
            });
        dialog.ShowDialog();
        UpdateContextReviewButtons();
    }

    private void OpenConfusionQuizDialog(
        Window ownerWindow,
        ConfusionQuizRound initialRound,
        Func<string, Task<ConfusionQuizRound?>> rebuild)
    {
        var quiz = ConfusionQuizDialog.Build(
            ownerWindow,
            initialRound,
            rebuildRound: rebuild,
            rebuildRetry: (missed, nextMode) => ConfusionQuiz.BuildRetryAsync(
                missed, _dictionary, _related, _mnemonics, MnemonicAccountKey, _myConfusions, nextMode),
            speak: (w, accent) => PlaySpeechAsync(w, accent),
            lookupWord: w =>
            {
                if (ownerWindow != this) ownerWindow.Close();
                _ = LoadWordAsync(w);
            },
            openContrast: (a, b) =>
            {
                if (ownerWindow != this) ownerWindow.Close();
                _ = OpenWordContrastAsync(a, "similar", b);
            },
            myConfusions: _myConfusions,
            onModeChanged: nextMode =>
            {
                _preferences.ConfusionQuizMode = ConfusionQuizMode.Normalize(nextMode);
                _preferences.Save();
            });
        quiz.ShowDialog();
        UpdateContextReviewButtons();
    }
}
