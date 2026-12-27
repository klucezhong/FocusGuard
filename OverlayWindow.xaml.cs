using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using FocusGuard.Services;

namespace FocusGuard;

public partial class OverlayWindow : Window
{
    private const int SWP_SHOWWINDOW = 0x0040;
    private static readonly IntPtr HWND_TOPMOST = new(-1);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    private readonly Rectangle _targetBounds;
    private readonly bool _isPrimaryCard;
    private readonly Action _onReturn;
    private readonly Action _onAllow;
    private bool _allowClose;

    private const double ProgressBarMaxWidth = 388.0;

    public OverlayWindow(Rectangle targetBounds, bool isPrimaryCard, Action onReturn, Action onAllow)
    {
        InitializeComponent();
        _targetBounds = targetBounds;
        _isPrimaryCard = isPrimaryCard;
        _onReturn = onReturn;
        _onAllow = onAllow;

        if (!_isPrimaryCard)
        {
            CardPanel.Visibility = Visibility.Collapsed;
            SecondaryHint.Visibility = Visibility.Visible;
        }

        SourceInitialized += OnSourceInitialized;
        PreviewKeyDown += OnPreviewKeyDown;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        SetWindowPos(
            hwnd,
            HWND_TOPMOST,
            _targetBounds.Left,
            _targetBounds.Top,
            _targetBounds.Width,
            _targetBounds.Height,
            SWP_SHOWWINDOW);
    }

    private void OnPreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        // Prevent Esc / Alt+F4 shortcut bypassing the forced countdown
        if (e.Key == Key.Escape || (e.Key == Key.System && e.SystemKey == Key.F4))
        {
            e.Handled = true;
        }
    }

    public void UpdateContext(BlockContext ctx)
    {
        if (!_isPrimaryCard) return;

        RuleLabel.Text = $"已拦截：{ctx.Rule.Name}";
        var titleText = string.IsNullOrWhiteSpace(ctx.Window.Title)
            ? ctx.Window.ProcessName
            : $"{ctx.Window.Title}";
        WindowTitleLabel.Text = titleText;
        FocusLeftLabel.Text = $"本次专注还剩 {FormatTime(ctx.FocusRemaining)}";

        var rem = Math.Max(0, ctx.RemainingCountdownSeconds);
        CountdownNumber.Text = rem > 0 ? rem.ToString() : "✓";

        double ratio = ctx.TotalCountdownSeconds > 0
            ? Math.Clamp((double)rem / ctx.TotalCountdownSeconds, 0.0, 1.0)
            : 0.0;
        ProgressFill.Width = ProgressBarMaxWidth * ratio;

        if (rem > 0)
        {
            CountdownNumber.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(248, 250, 252));
            CountdownHint.Text = "冷静几秒后再决定是否继续";
            ProgressFill.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 158, 11));
            AllowButton.IsEnabled = false;
            AllowButton.Content = $"临时放行 {ctx.TempAllowMinutes} 分钟（{rem}s）";
        }
        else
        {
            CountdownNumber.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(16, 185, 129));
            CountdownHint.Text = $"倒计时结束，放行 {ctx.TempAllowMinutes} 分钟后若仍停留会再次拦截";
            ProgressFill.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(16, 185, 129));
            AllowButton.IsEnabled = true;
            AllowButton.Content = $"临时放行 {ctx.TempAllowMinutes} 分钟";
        }

        // Keep topmost over distracting window
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
        {
            SetWindowPos(
                hwnd,
                HWND_TOPMOST,
                _targetBounds.Left,
                _targetBounds.Top,
                _targetBounds.Width,
                _targetBounds.Height,
                SWP_SHOWWINDOW);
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
            return;
        }
        base.OnClosing(e);
    }

    private void OnReturnClick(object sender, RoutedEventArgs e) => _onReturn();
    private void OnAllowClick(object sender, RoutedEventArgs e) => _onAllow();

    private static string FormatTime(TimeSpan ts)
    {
        if (ts.TotalHours >= 1)
            return $"{(int)ts.TotalHours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}";
        return $"{ts.Minutes:D2}:{ts.Seconds:D2}";
    }
}
