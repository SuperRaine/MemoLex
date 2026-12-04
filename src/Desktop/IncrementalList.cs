using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace MemoLex.Desktop;

/// <summary>
/// Builds a long list of cards a batch at a time: the first batch at once, the next ones as the list
/// scrolls near its end (as the handbook does). Showing the same view again (after a card was removed
/// or changed) keeps as many cards as were already built, so the list does not jump back to the top.
/// </summary>
internal sealed class IncrementalList<T>
{
    private readonly ScrollViewer _scroll;
    private readonly Panel _panel;
    private readonly int _batch;
    private IReadOnlyList<T> _items = [];
    private Func<T, UIElement> _build = _ => new Border();
    private int _shown;
    private string? _view;

    public IncrementalList(ScrollViewer scroll, Panel panel, int batch = 24)
    {
        _scroll = scroll;
        _panel = panel;
        _batch = batch;
        scroll.ScrollChanged += (_, _) => FillViewport();
    }

    /// <summary>Empties the panel, for a placeholder in place of the cards.</summary>
    public void Reset()
    {
        _items = [];
        _shown = 0;
        _view = null;
        _panel.Children.Clear();
    }

    /// <summary>
    /// Shows <paramref name="items"/> in place of the current cards. A different <paramref name="view"/>
    /// (another tab, filter or search) starts again from the top with one batch.
    /// </summary>
    public void Show(IReadOnlyList<T> items, Func<T, UIElement> build, string view)
    {
        var sameView = view == _view;
        var keep = sameView ? _shown : 0;
        _items = items;
        _build = build;
        _view = view;
        _shown = 0;
        _panel.Children.Clear();
        Append(Math.Max(_batch, keep));
        if (!sameView)
        {
            _scroll.ScrollToVerticalOffset(0);
            UiMotion.Stagger(_panel);
        }
        // A first batch shorter than the window never scrolls: top it up once it is laid out.
        _scroll.Dispatcher.BeginInvoke(FillViewport, DispatcherPriority.Loaded);
    }

    private void FillViewport()
    {
        if (_shown >= _items.Count) return;
        if (_scroll.VerticalOffset + _scroll.ViewportHeight >= _scroll.ExtentHeight - 900) Append(_batch);
    }

    private void Append(int count)
    {
        var end = Math.Min(_items.Count, _shown + count);
        for (; _shown < end; _shown++) _panel.Children.Add(_build(_items[_shown]));
    }
}

/// <summary>Runs an action once typing pauses (0.22 s), instead of on every keystroke.</summary>
internal static class SearchDelay
{
    public static void Attach(TextBox box, Action refresh, int milliseconds = 220)
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(milliseconds) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            refresh();
        };
        box.TextChanged += (_, _) =>
        {
            timer.Stop();
            timer.Start();
        };
    }
}
