using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using MemoLex.Core;

namespace MemoLex.Desktop;

/// <summary>
/// 「我的形近词」: every pair the user added, newest first, to look up either word, open 形近区分 for the
/// pair or remove it. Opened from the 形近区分 window and from 「设置 → 数据与缓存」.
/// </summary>
internal static class MyConfusionsDialog
{
    internal static Window Build(
        Window owner,
        UserConfusionStore store,
        Func<string, string?> meaningOf,
        Action<string> lookupWord,
        Action<string, string> compare)
    {
        var dialog = InputDialog.Shell(owner, UserConfusionText.ListTitle, out _);
        dialog.Width = 640;
        dialog.Height = Math.Min(620, Math.Max(460, SystemParameters.WorkArea.Height - 80));
        dialog.MinWidth = 520;
        dialog.MinHeight = 400;
        dialog.SizeToContent = SizeToContent.Manual;
        dialog.ResizeMode = ResizeMode.CanResize;
        var pillStyle = Application.Current?.TryFindResource("PillButton") as Style;

        var root = new Grid { Margin = new Thickness(22, 16, 22, 18) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var header = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
        var titleRow = new WrapPanel();
        var title = new TextBlock { Text = UserConfusionText.ListTitle, FontSize = 20, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 10, 0) };
        title.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");
        var countText = new TextBlock { FontSize = 12.5, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 3) };
        countText.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
        titleRow.Children.Add(title);
        titleRow.Children.Add(countText);
        header.Children.Add(titleRow);
        var intro = new TextBlock { Text = UserConfusionText.ListIntro, FontSize = 12, TextWrapping = TextWrapping.Wrap, LineHeight = 19, Margin = new Thickness(0, 4, 0, 0) };
        intro.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
        header.Children.Add(intro);
        root.Children.Add(header);

        var searchHost = new Grid { Margin = new Thickness(0, 0, 0, 10) };
        var searchBox = new TextBox { Height = 32, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(10, 2, 10, 2) };
        var searchHint = new TextBlock { Text = UserConfusionText.ListSearch + "…", FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0), IsHitTestVisible = false };
        searchHint.SetResourceReference(TextBlock.ForegroundProperty, "SubtleBrush");
        searchHost.Children.Add(searchBox);
        searchHost.Children.Add(searchHint);
        Grid.SetRow(searchHost, 1);
        root.Children.Add(searchHost);

        var listPanel = new StackPanel { Margin = new Thickness(0, 0, 4, 0) };
        var scroll = new ScrollViewer { Content = listPanel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        Grid.SetRow(scroll, 2);
        root.Children.Add(scroll);
        var cards = new IncrementalList<UserConfusionPair>(scroll, listPanel);

        var status = InputDialog.Text("", status: true);
        status.FontSize = 11.5;
        status.Margin = new Thickness(2, 8, 2, 0);
        Grid.SetRow(status, 3);
        root.Children.Add(status);
        InputDialog.SetBody(dialog, root);

        UIElement WordBlock(string word)
        {
            var stack = new StackPanel { Margin = new Thickness(0, 0, 18, 0), MaxWidth = 230 };
            var link = new Hyperlink(new Run(word)) { FontSize = 16, FontWeight = FontWeights.SemiBold, TextDecorations = null, Cursor = Cursors.Hand };
            link.SetResourceReference(TextElement.ForegroundProperty, "AccentDeepBrush");
            link.ToolTip = $"查 {word}";
            link.Click += (_, _) => { dialog.Close(); lookupWord(word); };
            stack.Children.Add(new TextBlock(link));
            var meaning = (meaningOf(word) ?? "").Replace("\r\n", "\n").Replace('\n', '；');
            if (meaning.Length > 48) meaning = meaning[..46].TrimEnd('；', '，', ' ') + "…";
            if (meaning.Length > 0)
            {
                var text = new TextBlock { Text = meaning, FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) };
                text.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                stack.Children.Add(text);
            }
            return stack;
        }

        Button Pill(string label)
        {
            var button = new Button { Content = label, FontSize = 11.5, Padding = new Thickness(10, 3.5, 10, 3.5), Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            if (pillStyle != null) button.Style = pillStyle;
            return button;
        }

        UIElement Card(UserConfusionPair pair)
        {
            var row = new DockPanel();
            var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var compareButton = Pill(UserConfusionText.Compare);
            compareButton.Click += (_, _) => { dialog.Close(); compare(pair.A, pair.B); };
            var removeButton = Pill(UserConfusionText.Remove);
            removeButton.Click += (_, _) =>
            {
                store.Remove(pair.A, pair.B);
                status.Text = UserConfusionText.Removed(pair.A, pair.B);
                Render();
            };
            actions.Children.Add(compareButton);
            actions.Children.Add(removeButton);
            DockPanel.SetDock(actions, Dock.Right);
            row.Children.Add(actions);

            var words = new StackPanel();
            var pairRow = new WrapPanel();
            pairRow.Children.Add(WordBlock(pair.A));
            pairRow.Children.Add(WordBlock(pair.B));
            words.Children.Add(pairRow);
            var added = new TextBlock { Text = UserConfusionText.AddedOn(pair.Added), FontSize = 10.5, Margin = new Thickness(0, 5, 0, 0) };
            added.SetResourceReference(TextBlock.ForegroundProperty, "SubtleBrush");
            words.Children.Add(added);
            row.Children.Add(words);

            var card = new Border { Child = row, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(11), Padding = new Thickness(14, 10, 12, 10), Margin = new Thickness(0, 0, 0, 8) };
            card.SetResourceReference(Border.BackgroundProperty, "CardSoftBrush");
            card.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
            UiMotion.HoverOutline(card);
            return card;
        }

        void Render()
        {
            var all = store.All.OrderByDescending(p => p.Added).ToArray();
            countText.Text = all.Length > 0 ? UserConfusionText.ListCount(all.Length) : "";
            var query = searchBox.Text.Trim();
            var shown = query.Length == 0
                ? all
                : all.Where(p => p.A.Contains(query, StringComparison.OrdinalIgnoreCase) || p.B.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
            searchHost.Visibility = all.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            if (shown.Length == 0)
            {
                cards.Reset();
                var empty = new TextBlock
                {
                    Text = all.Length == 0 ? UserConfusionText.ListEmpty : UserConfusionText.ListNoMatch,
                    FontSize = 12.5, TextWrapping = TextWrapping.Wrap, LineHeight = 20, Margin = new Thickness(4, 18, 4, 0),
                    HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center
                };
                empty.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
                listPanel.Children.Add(empty);
                return;
            }
            cards.Show(shown, Card, query);
        }

        searchBox.TextChanged += (_, _) =>
            searchHint.Visibility = searchBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        SearchDelay.Attach(searchBox, Render);
        Render();
        dialog.Loaded += (_, _) => { if (searchHost.Visibility == Visibility.Visible) searchBox.Focus(); };
        return dialog;
    }
}
