using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using MemoLex.Desktop;

namespace MemoLex;

internal enum SpotlightPlacement { Right, Left }

internal sealed record OnboardingStep(
    string Title,
    string Body,
    Func<FrameworkElement[]> Targets,
    SpotlightPlacement PreferredPlacement,
    double Padding = 6,
    double CornerRadius = 11,
    Action? Prepare = null);

internal sealed class SpotlightTourController
{
    private readonly Panel _hostPanel;
    private readonly IReadOnlyList<OnboardingStep> _steps;
    private readonly Action _onFinished;

    private readonly Canvas _canvas;
    private readonly Path _backdrop;
    private readonly Border _focusRing;
    private readonly Border _card;
    private readonly TextBlock _stepBadge;
    private readonly StackPanel _dotsPanel;
    private readonly TextBlock _titleText;
    private readonly TextBlock _bodyText;
    private readonly StackPanel _copy;
    private readonly Button _skipButton;
    private readonly Button _prevButton;
    private readonly Button _nextButton;

    private int _index;
    private bool _active;
    private bool _closed;

    private FrameworkElement[] _targets = [];
    private (Rect Target, Size Host, int Step)? _layout;
    private (Rect Element, Rect Viewport)? _lastScrollRequest;
    private IInputElement? _previousFocus;

    internal bool IsActive => _active;

    internal SpotlightTourController(
        Panel hostPanel,
        IReadOnlyList<OnboardingStep> steps,
        Action onFinished)
    {
        _hostPanel = hostPanel;
        _steps = steps;
        _onFinished = onFinished;

        var pillStyle = Application.Current.TryFindResource("PillButton") as Style;
        var accentStyle = Application.Current.TryFindResource("AccentButton") as Style;

        _canvas = new Canvas { ClipToBounds = true, Background = Brushes.Transparent };
        _backdrop = new Path { IsHitTestVisible = false };

        KeyboardNavigation.SetTabNavigation(_canvas, KeyboardNavigationMode.Cycle);

        _focusRing = new Border
        {
            BorderThickness = new Thickness(2.2),
            Background = Brushes.Transparent,
            IsHitTestVisible = false
        };
        _focusRing.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");

        // Card UI
        _stepBadge = new TextBlock
        {
            FontSize = 11,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center
        };
        _stepBadge.SetResourceReference(TextBlock.ForegroundProperty, "AccentDeepBrush");

        var badgePill = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(8, 2.5, 8, 2.5),
            Child = _stepBadge
        };
        badgePill.SetResourceReference(Border.BackgroundProperty, "PillBgBrush");

        _dotsPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };

        var topRow = new DockPanel();
        DockPanel.SetDock(_dotsPanel, Dock.Right);
        topRow.Children.Add(_dotsPanel);
        topRow.Children.Add(badgePill);

        _titleText = new TextBlock
        {
            FontSize = 15.5,
            FontWeight = FontWeights.Bold,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 11, 0, 5)
        };
        _titleText.SetResourceReference(TextBlock.ForegroundProperty, "InkStrongBrush");

        _bodyText = new TextBlock
        {
            FontSize = 12.5,
            LineHeight = 19.5,
            TextWrapping = TextWrapping.Wrap
        };
        _bodyText.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");

        _skipButton = new Button
        {
            Content = "跳过引导",
            HorizontalAlignment = HorizontalAlignment.Left,
            FontSize = 11.5,
            Padding = new Thickness(4, 4, 4, 4),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            VerticalAlignment = VerticalAlignment.Center,
            Cursor = Cursors.Hand
        };
        _skipButton.SetResourceReference(Control.ForegroundProperty, "MutedBrush");
        _skipButton.Click += (_, _) => Stop();

        _prevButton = new Button
        {
            Content = "上一步",
            FontSize = 12,
            Padding = new Thickness(11, 5, 11, 5),
            Margin = new Thickness(0, 0, 7, 0)
        };
        if (pillStyle != null) _prevButton.Style = pillStyle;
        _prevButton.Click += (_, _) => GoTo(_index - 1);

        _nextButton = new Button
        {
            Content = "下一步",
            FontSize = 12,
            Padding = new Thickness(15, 5, 15, 5)
        };
        if (accentStyle != null) _nextButton.Style = accentStyle;
        _nextButton.Click += (_, _) =>
        {
            if (_index < _steps.Count - 1) GoTo(_index + 1);
            else Stop();
        };

        var rightBtns = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };
        rightBtns.Children.Add(_prevButton);
        rightBtns.Children.Add(_nextButton);

        var footer = new DockPanel { Margin = new Thickness(0, 14, 0, 0) };
        DockPanel.SetDock(rightBtns, Dock.Right);
        footer.Children.Add(rightBtns);
        footer.Children.Add(_skipButton);

        var cardStack = new StackPanel();
        cardStack.Children.Add(topRow);
        _copy = new StackPanel();
        _copy.Children.Add(_titleText);
        _copy.Children.Add(_bodyText);
        cardStack.Children.Add(_copy);
        cardStack.Children.Add(footer);

        _card = new Border
        {
            CornerRadius = new CornerRadius(14),
            BorderThickness = new Thickness(1.2),
            Padding = new Thickness(18, 15, 18, 15),
            Child = cardStack
        };
        _card.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
        _card.SetResourceReference(Border.BorderBrushProperty, "PillBorderBrush");

        _canvas.Children.Add(_backdrop);
        _canvas.Children.Add(_focusRing);
        _canvas.Children.Add(_card);
    }

    internal void Start()
    {
        if (_active || _steps.Count == 0) return;
        _active = true;
        _closed = false;
        _index = 0;

        _hostPanel.Children.Clear();
        _hostPanel.Children.Add(_canvas);
        _hostPanel.Visibility = Visibility.Visible;

        _previousFocus = Keyboard.FocusedElement;
        _hostPanel.LayoutUpdated += HostLayoutUpdated;
        ThemeManager.ThemeChanged += OnThemeChanged;

        ApplyBackdropBrush();
        RenderStep(animate: false);
        _nextButton.Focus();
    }

    internal bool HandleKey(Key key)
    {
        if (!_active) return false;
        if (key == Key.Escape)
        {
            Stop();
            return true;
        }
        if (key == Key.Left)
        {
            if (_index > 0) GoTo(_index - 1);
            return true;
        }
        if (key is Key.Enter or Key.Space && (_prevButton.IsKeyboardFocused || _skipButton.IsKeyboardFocused))
            return false;
        if (key is Key.Right or Key.Enter or Key.Space)
        {
            if (_index < _steps.Count - 1) GoTo(_index + 1);
            else Stop();
            return true;
        }
        return false;
    }

    internal void Stop()
    {
        if (_closed) return;
        _closed = true;
        _active = false;
        _hostPanel.LayoutUpdated -= HostLayoutUpdated;
        ThemeManager.ThemeChanged -= OnThemeChanged;

        _hostPanel.Visibility = Visibility.Collapsed;
        _hostPanel.Children.Clear();

        if (_previousFocus is UIElement { IsVisible: true } element) element.Focus();
        _onFinished();
    }

    private void GoTo(int next)
    {
        if (!_active) return;
        if (next < 0 || next >= _steps.Count) { Stop(); return; }
        _index = next;
        RenderStep(animate: true);
    }

    private void OnThemeChanged(bool _)
    {
        if (!_active) return;
        ApplyBackdropBrush();
    }

    private void ApplyBackdropBrush()
    {
        _backdrop.Fill = new SolidColorBrush(ThemeManager.IsDark
            ? Color.FromArgb(182, 4, 10, 16)
            : Color.FromArgb(145, 11, 23, 36));
    }

    private void HostLayoutUpdated(object? sender, EventArgs e) => RefreshGeometry();

    private void RenderStep(bool animate)
    {
        var step = _steps[_index];
        step.Prepare?.Invoke();
        _targets = step.Targets();
        _layout = null;
        _lastScrollRequest = null;
        _stepBadge.Text = $"快速引导 · {_index + 1} / {_steps.Count}";
        _titleText.Text = step.Title;
        _bodyText.Text = step.Body;

        _dotsPanel.Children.Clear();
        for (var i = 0; i < _steps.Count; i++)
        {
            var idx = i;
            var active = i == _index;
            var dot = new Border
            {
                Width = active ? 18 : 6,
                Height = 6,
                CornerRadius = new CornerRadius(3),
                Margin = new Thickness(i == 0 ? 0 : 4.5, 0, 0, 0),
                Cursor = Cursors.Hand
            };
            dot.SetResourceReference(Border.BackgroundProperty, active ? "AccentBrush" : "BorderBrush");
            dot.MouseLeftButtonUp += (_, _) => GoTo(idx);
            _dotsPanel.Children.Add(dot);
        }

        _prevButton.Visibility = _index == 0 ? Visibility.Collapsed : Visibility.Visible;
        _nextButton.Content = _index == _steps.Count - 1 ? "开始使用" : "下一步";

        RefreshGeometry();
        if (animate && UiMotion.Enabled)
        {
            var fade = new DoubleAnimation(0.6, 1, TimeSpan.FromMilliseconds(100)) { FillBehavior = FillBehavior.Stop };
            _copy.BeginAnimation(UIElement.OpacityProperty, fade);
        }
    }

    private void RefreshGeometry()
    {
        var size = _hostPanel.RenderSize;
        if (!_active || size.Width <= 0 || size.Height <= 0) return;

        var step = _steps[_index];
        var target = ComputeTargetRect(step, size);
        if (_layout == (target, size, _index)) return;
        _layout = (target, size, _index);

        ApplySpotlightRect(target, size.Width, size.Height, step.CornerRadius);
        PositionCard(step, target, size.Width, size.Height);
    }

    private Rect ComputeTargetRect(OnboardingStep step, Size size)
    {
        var union = Rect.Empty;
        foreach (var el in _targets)
        {
            if (el == null || !el.IsVisible || el.ActualWidth <= 0 || el.ActualHeight <= 0) continue;
            try
            {
                var topLeft = el.TranslatePoint(new Point(0, 0), _hostPanel);
                var bounds = new Rect(topLeft, new Size(el.ActualWidth, el.ActualHeight));
                // A button can be laid out in the document before it scrolls into view.
                for (var ancestor = VisualTreeHelper.GetParent(el); ancestor is Visual visual; ancestor = VisualTreeHelper.GetParent(visual))
                {
                    if (ancestor is not ScrollContentPresenter viewport) continue;
                    var visible = new Rect(viewport.TranslatePoint(new Point(), _hostPanel), viewport.RenderSize);
                    var tolerance = Rect.Inflate(visible, 1, 1);
                    if (tolerance.Contains(bounds))
                        _lastScrollRequest = null;
                    else if (bounds.Height <= visible.Height && _lastScrollRequest != (bounds, visible))
                    {
                        _lastScrollRequest = (bounds, visible);
                        el.BringIntoView();
                    }
                    bounds.Intersect(visible);
                }
                if (!bounds.IsEmpty && bounds.Width > 0 && bounds.Height > 0) union.Union(bounds);
            }
            catch (InvalidOperationException)
            {
                // Visual not connected yet
            }
        }

        if (union.IsEmpty) return union;
        union.Inflate(step.Padding, step.Padding);
        union.Intersect(new Rect(new Point(), size));
        return union;
    }

    private void ApplySpotlightRect(Rect spotlight, double hostW, double hostH, double radius)
    {
        var full = new RectangleGeometry(new Rect(0, 0, hostW, hostH));
        _focusRing.Visibility = spotlight.IsEmpty ? Visibility.Hidden : Visibility.Visible;
        if (spotlight.IsEmpty)
        {
            _backdrop.Data = full;
            return;
        }
        var hole = new RectangleGeometry(spotlight, radius, radius);
        _backdrop.Data = new CombinedGeometry(GeometryCombineMode.Exclude, full, hole);

        _focusRing.Width = spotlight.Width;
        _focusRing.Height = spotlight.Height;
        _focusRing.CornerRadius = new CornerRadius(radius);
        Canvas.SetLeft(_focusRing, spotlight.Left);
        Canvas.SetTop(_focusRing, spotlight.Top);
    }

    private void PositionCard(OnboardingStep step, Rect target, double hostW, double hostH)
    {
        const double margin = 14;
        const double gap = 14;
        var cardW = Math.Min(336, Math.Max(1, hostW - margin * 2));
        _card.Width = cardW;
        _card.Measure(new Size(cardW, double.PositiveInfinity));
        var cardH = _card.DesiredSize.Height;

        var x = (hostW - cardW) / 2;
        var y = (hostH - cardH) / 2;
        if (!target.IsEmpty)
        {
            var leftFits = target.Left >= margin + cardW + gap;
            var rightFits = target.Right + gap + cardW + margin <= hostW;
            if (leftFits || rightFits)
            {
                var useLeft = leftFits && (!rightFits || step.PreferredPlacement == SpotlightPlacement.Left);
                x = useLeft ? target.Left - gap - cardW : target.Right + gap;
                y = target.Top;
            }
            else
            {
                x = target.Left + (target.Width - cardW) / 2;
                y = hostH - target.Bottom >= target.Top ? target.Bottom + gap : target.Top - gap - cardH;
            }
        }
        Canvas.SetLeft(_card, Math.Clamp(x, margin, Math.Max(margin, hostW - margin - cardW)));
        Canvas.SetTop(_card, Math.Clamp(y, margin, Math.Max(margin, hostH - margin - cardH)));
    }
}
