using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using FocusGuard.Services;
using Color = System.Windows.Media.Color;
using ContextMenu = System.Windows.Controls.ContextMenu;
using MenuItem = System.Windows.Controls.MenuItem;
using Point = System.Windows.Point;

namespace FocusGuard;

public partial class MiniCapsuleWindow : Window
{
    private readonly Action _onExpand;
    private readonly Action _onStopFocus;
    private readonly Action _onCancelTempAllow;
    private readonly Action _onExit;

    private Point _mouseDownPos;
    private bool _isMouseDown;
    private bool _isDragging;
    private bool _allowClose;

    public const double ShadowMargin = 10.0;

    public MiniCapsuleWindow(
        Action onExpand,
        Action onStopFocus,
        Action onCancelTempAllow,
        Action onExit)
    {
        InitializeComponent();
        _onExpand = onExpand;
        _onStopFocus = onStopFocus;
        _onCancelTempAllow = onCancelTempAllow;
        _onExit = onExit;

        Loaded += (_, _) => UpdateMenuVisibility(FocusState.Idle, false);
    }

    public void UpdateDisplay(FocusState state, string timeText, bool hasTempAllow, string? tempAllowRemaining)
    {
        if (state == FocusState.Blocked)
        {
            TagText.Text = "拦截";
            TagText.Foreground = new SolidColorBrush(Color.FromRgb(252, 165, 165));
            TagText.Visibility = Visibility.Visible;
            TimeText.Text = timeText;
            TimeText.Foreground = new SolidColorBrush(Color.FromRgb(254, 226, 226));
            RingEllipse.Stroke = new SolidColorBrush(Color.FromRgb(248, 113, 113));
            CenterDot.Fill = new SolidColorBrush(Color.FromRgb(252, 165, 165));
            PillBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(140, 248, 113, 113));
        }
        else if (state != FocusState.Idle && hasTempAllow)
        {
            TagText.Text = "放行";
            TagText.Foreground = new SolidColorBrush(Color.FromRgb(253, 230, 138));
            TagText.Visibility = Visibility.Visible;
            TimeText.Text = string.IsNullOrEmpty(tempAllowRemaining) ? timeText : tempAllowRemaining;
            TimeText.Foreground = new SolidColorBrush(Color.FromRgb(254, 243, 199));
            RingEllipse.Stroke = new SolidColorBrush(Color.FromRgb(251, 191, 36));
            CenterDot.Fill = new SolidColorBrush(Color.FromRgb(253, 230, 138));
            PillBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(135, 251, 191, 36));
        }
        else if (state != FocusState.Idle)
        {
            TagText.Visibility = Visibility.Collapsed;
            TimeText.Text = timeText;
            TimeText.Foreground = new SolidColorBrush(Color.FromRgb(241, 245, 249));
            RingEllipse.Stroke = new SolidColorBrush(Color.FromRgb(52, 211, 153));
            CenterDot.Fill = new SolidColorBrush(Color.FromRgb(110, 231, 183));
            PillBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(115, 52, 211, 153));
        }
        else
        {
            TagText.Visibility = Visibility.Collapsed;
            TimeText.Text = timeText;
            TimeText.Foreground = new SolidColorBrush(Color.FromRgb(226, 232, 240));
            RingEllipse.Stroke = new SolidColorBrush(Color.FromRgb(129, 140, 248));
            CenterDot.Fill = new SolidColorBrush(Color.FromRgb(165, 180, 252));
            PillBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(80, 100, 116, 139));
        }

        UpdateMenuVisibility(state, hasTempAllow);
    }

    private void UpdateMenuVisibility(FocusState state, bool hasTempAllow)
    {
        if (FindResource("CapsuleMenu") is not ContextMenu menu) return;
        foreach (var item in menu.Items)
        {
            if (item is MenuItem mi)
            {
                if (mi.Header as string == "结束专注")
                    mi.Visibility = state != FocusState.Idle ? Visibility.Visible : Visibility.Collapsed;
                else if (mi.Header as string == "立即恢复拦截")
                    mi.Visibility = (state != FocusState.Idle && hasTempAllow) ? Visibility.Visible : Visibility.Collapsed;
            }
        }
    }

    public void ForceClose()
    {
        _allowClose = true;
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            _onExpand();
            return;
        }
        base.OnClosing(e);
    }

    private bool IsInsideExpandButton(DependencyObject? source)
    {
        while (source is not null)
        {
            if (ReferenceEquals(source, ExpandBtn)) return true;
            source = VisualTreeHelper.GetParent(source);
        }
        return false;
    }

    private void OnCapsuleMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (IsInsideExpandButton(e.OriginalSource as DependencyObject))
            return;

        _mouseDownPos = e.GetPosition(this);
        _isMouseDown = true;
        _isDragging = false;
    }

    private void OnCapsuleMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_isMouseDown || _isDragging || e.LeftButton != MouseButtonState.Pressed)
            return;

        var cur = e.GetPosition(this);
        if (Math.Abs(cur.X - _mouseDownPos.X) > 4 || Math.Abs(cur.Y - _mouseDownPos.Y) > 4)
        {
            _isDragging = true;
            _isMouseDown = false;
            try { DragMove(); } catch { }
            _isDragging = false;
        }
    }

    private void OnCapsuleMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (IsInsideExpandButton(e.OriginalSource as DependencyObject))
            return;

        bool wasClick = _isMouseDown && !_isDragging;
        _isMouseDown = false;
        _isDragging = false;
        if (wasClick)
            _onExpand();
    }

    private void OnExpandClick(object sender, RoutedEventArgs e) => _onExpand();
    private void OnMenuExpandClick(object sender, RoutedEventArgs e) => _onExpand();
    private void OnMenuStopFocusClick(object sender, RoutedEventArgs e) => _onStopFocus();
    private void OnMenuCancelTempAllowClick(object sender, RoutedEventArgs e) => _onCancelTempAllow();
    private void OnMenuExitClick(object sender, RoutedEventArgs e) => _onExit();
}
