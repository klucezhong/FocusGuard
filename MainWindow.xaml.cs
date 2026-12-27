using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media;
using FocusGuard.Models;
using FocusGuard.Services;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;

namespace FocusGuard;

public sealed record TempAllowViewItem(string RuleId, string RuleName, string RemainingText);

public partial class MainWindow : Window
{
    private readonly AppConfig _config;
    private readonly FocusEngine _engine;
    private readonly List<OverlayWindow> _overlays = [];
    private MiniCapsuleWindow? _capsule;
    private bool _isCollapsed;

    private NotifyIcon? _trayIcon;
    private ToolStripMenuItem? _trayToggleFocusItem;
    private System.Drawing.Icon? _currentTrayIcon;
    private TrayBadgeState _lastTrayState = (TrayBadgeState)(-1);
    private bool _isExiting;
    private int _sessionTotalSeconds = 45 * 60;
    private bool _isLoadingSettings;
    private bool _isEditingMinutes;

    public MainWindow()
    {
        InitializeComponent();

        _config = AppConfig.Load();
        _engine = new FocusEngine(_config);
        _engine.StateChanged += OnEngineStateChanged;
        _engine.BlockTriggered += OnBlockTriggered;
        _engine.BlockUpdated += OnBlockUpdated;
        _engine.BlockCleared += OnBlockCleared;
        _engine.FocusCompleted += OnFocusCompleted;

        InitTray();
        LoadSettingsToUI();
        RefreshRulesUI();
        UpdateFocusUI();
        ApplyTopmost();
        PositionTopRightDefault();
    }

    private void PositionTopRightDefault()
    {
        var wa = SystemParameters.WorkArea;
        double rightMargin = wa.Width * 0.05;
        double topMargin = wa.Height * 0.05;
        double w = ActualWidth > 0 ? ActualWidth : Width;
        double h = ActualHeight > 0 ? ActualHeight : Height;
        Left = Math.Max(wa.Left, wa.Right - w - rightMargin);
        Top = Math.Clamp(wa.Top + topMargin, wa.Top, Math.Max(wa.Top, wa.Bottom - h));
    }

    private void ApplyTopmost()
    {
        Topmost = _config.AlwaysOnTop;
        if (_capsule is not null)
            _capsule.Topmost = _config.AlwaysOnTop;
    }

    private MiniCapsuleWindow EnsureCapsule()
    {
        if (_capsule is null)
        {
            _capsule = new MiniCapsuleWindow(
                onExpand: () => Dispatcher.Invoke(ExpandFromCapsule),
                onStopFocus: () => Dispatcher.Invoke(() =>
                {
                    ExpandFromCapsule();
                    ConfirmStopFocus();
                }),
                onCancelTempAllow: () => Dispatcher.Invoke(() =>
                {
                    foreach (var item in _engine.GetActiveTempAllows().ToList())
                        _engine.CancelTempAllow(item.RuleId);
                }),
                onExit: () => Dispatcher.Invoke(ExitApplication));
            _capsule.Topmost = _config.AlwaysOnTop;
        }
        return _capsule;
    }

    private void CollapseToCapsule()
    {
        if (_isExiting) return;

        var capsule = EnsureCapsule();
        capsule.Topmost = _config.AlwaysOnTop;
        SyncCapsuleUI();

        var wa = SystemParameters.WorkArea;
        double anchorRight = Left + (ActualWidth > 0 ? ActualWidth : Width);
        double anchorTop = Top;

        // Ensure capsule DesiredSize is computed before positioning
        capsule.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
        double capW = capsule.ActualWidth > 0 ? capsule.ActualWidth : capsule.DesiredSize.Width;
        double capH = capsule.ActualHeight > 0 ? capsule.ActualHeight : capsule.DesiredSize.Height;
        if (capW <= 0) capW = 148;
        if (capH <= 0) capH = 62;

        double visibleRightOffset = MiniCapsuleWindow.ShadowMargin;
        double visibleTopOffset = MiniCapsuleWindow.ShadowMargin;

        capsule.Left = Math.Clamp(
            anchorRight - (capW - visibleRightOffset),
            wa.Left - visibleRightOffset,
            Math.Max(wa.Left - visibleRightOffset, wa.Right - capW + visibleRightOffset));
        capsule.Top = Math.Clamp(
            anchorTop - visibleTopOffset,
            wa.Top - visibleTopOffset,
            Math.Max(wa.Top - visibleTopOffset, wa.Bottom - capH + visibleTopOffset));

        _isCollapsed = true;
        Hide();
        capsule.Show();

        // Refine exact top-right alignment once ActualWidth/Height are finalized on first show
        Dispatcher.BeginInvoke(() =>
        {
            if (!_isCollapsed || _capsule is null) return;
            double realW = _capsule.ActualWidth;
            double realH = _capsule.ActualHeight;
            if (realW <= 0 || realH <= 0) return;
            var curWa = SystemParameters.WorkArea;
            _capsule.Left = Math.Clamp(
                anchorRight - (realW - visibleRightOffset),
                curWa.Left - visibleRightOffset,
                Math.Max(curWa.Left - visibleRightOffset, curWa.Right - realW + visibleRightOffset));
            _capsule.Top = Math.Clamp(
                anchorTop - visibleTopOffset,
                curWa.Top - visibleTopOffset,
                Math.Max(curWa.Top - visibleTopOffset, curWa.Bottom - realH + visibleTopOffset));
        }, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    private void ExpandFromCapsule()
    {
        if (_isExiting) return;

        if (_capsule is not null && _capsule.IsVisible)
        {
            var wa = SystemParameters.WorkArea;
            double m = MiniCapsuleWindow.ShadowMargin;
            double capW = _capsule.ActualWidth > 0 ? _capsule.ActualWidth : _capsule.DesiredSize.Width;
            double anchorRight = _capsule.Left + capW - m;
            double anchorTop = _capsule.Top + m;
            double winW = ActualWidth > 0 ? ActualWidth : Width;
            double winH = ActualHeight > 0 ? ActualHeight : Height;

            Left = Math.Clamp(anchorRight - winW, wa.Left, Math.Max(wa.Left, wa.Right - winW));
            Top = Math.Clamp(anchorTop, wa.Top, Math.Max(wa.Top, wa.Bottom - winH));
            _capsule.Hide();
        }

        _isCollapsed = false;
        RestoreMainWindow();
    }

    private void RestoreMainWindow()
    {
        Show();
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();
        if (_config.AlwaysOnTop)
        {
            Topmost = true;
        }
        else
        {
            Topmost = true;
            Topmost = false;
        }
        Focus();
    }

    private void SyncCapsuleUI()
    {
        if (_capsule is null) return;
        var state = _engine.State;
        var rem = _engine.FocusRemaining;
        var tempAllows = state != FocusState.Idle ? _engine.GetActiveTempAllows() : [];
        string? tempText = tempAllows.Count > 0 ? FormatTime(tempAllows[0].Remaining) : null;
        string displayTime = state == FocusState.Idle
            ? FormatTime(TimeSpan.FromMinutes(_config.FocusMinutes))
            : FormatTime(rem);
        _capsule.UpdateDisplay(state, displayTime, tempAllows.Count > 0, tempText);
    }

    private void InitTray()
    {
        var menu = new ContextMenuStrip();
        var showItem = new ToolStripMenuItem("显示主窗口");
        showItem.Click += (_, _) => RestoreFromTray();

        _trayToggleFocusItem = new ToolStripMenuItem($"开始专注 ({_config.FocusMinutes}分钟)");
        _trayToggleFocusItem.Click += (_, _) => Dispatcher.Invoke(ToggleFocusFromMenu);

        var exitItem = new ToolStripMenuItem("退出软件");
        exitItem.Click += (_, _) => Dispatcher.Invoke(ExitApplication);

        menu.Items.Add(showItem);
        menu.Items.Add(_trayToggleFocusItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exitItem);

        _trayIcon = new NotifyIcon
        {
            Text = "专注守卫 - 未开启",
            ContextMenuStrip = menu,
            Visible = true
        };
        _trayIcon.DoubleClick += (_, _) => Dispatcher.Invoke(RestoreFromTray);
        UpdateTrayBadge(TrayBadgeState.Idle);
    }

    private void UpdateTrayBadge(TrayBadgeState state)
    {
        if (_trayIcon is null) return;
        if (_lastTrayState == state) return;
        _lastTrayState = state;

        var oldIcon = _currentTrayIcon;
        _currentTrayIcon = TrayIconFactory.CreateIcon(state);
        _trayIcon.Icon = _currentTrayIcon;
        oldIcon?.Dispose();
    }

    private void ToggleFocusFromMenu()
    {
        if (_engine.State == FocusState.Idle)
        {
            _sessionTotalSeconds = _config.FocusMinutes * 60;
            _engine.StartFocus(_config.FocusMinutes);
            CollapseToCapsule();
        }
        else
        {
            RestoreFromTray();
            ConfirmStopFocus();
        }
    }

    public void RestoreFromTray()
    {
        if (_capsule is not null && _capsule.IsVisible)
        {
            ExpandFromCapsule();
            return;
        }
        _isCollapsed = false;
        RestoreMainWindow();
    }

    private void ExitApplication()
    {
        if (_engine.State != FocusState.Idle)
        {
            RestoreFromTray();
            var res = System.Windows.MessageBox.Show(
                this,
                "当前仍在专注时段中，确定要退出软件吗？",
                "退出确认",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (res != MessageBoxResult.Yes) return;
        }

        _isExiting = true;
        _capsule?.ForceClose();
        _capsule = null;
        CloseOverlays();
        _engine.Dispose();
        if (_trayIcon is not null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _trayIcon = null;
        }
        _currentTrayIcon?.Dispose();
        System.Windows.Application.Current.Shutdown();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_isExiting && _config.MinimizeToTrayOnClose)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        if (!_isExiting)
        {
            _isExiting = true;
            _capsule?.ForceClose();
            _capsule = null;
            CloseOverlays();
            _engine.Dispose();
            if (_trayIcon is not null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            _currentTrayIcon?.Dispose();
            System.Windows.Application.Current.Shutdown();
        }
        base.OnClosing(e);
    }

    // ---------- Settings & Rules ----------

    private void LoadSettingsToUI()
    {
        _isLoadingSettings = true;
        GraceBox.Text = _config.GraceSeconds.ToString();
        CountdownBox.Text = _config.CountdownSeconds.ToString();
        TempAllowBox.Text = _config.TempAllowMinutes.ToString();
        SoundCheck.IsChecked = _config.SoundEnabled;
        AlwaysOnTopCheck.IsChecked = _config.AlwaysOnTop;
        TrayCloseCheck.IsChecked = _config.MinimizeToTrayOnClose;
        UpdateSoundLabel();
        HighlightPresetButton(_config.FocusMinutes);
        FooterHint.Text = _config.MinimizeToTrayOnClose
            ? "配置自动保存在系统用户目录 · 关闭窗口将最小化到系统托盘"
            : "配置自动保存在系统用户目录 · 关闭窗口将直接退出软件";
        _isLoadingSettings = false;
    }

    private void UpdateSoundLabel()
    {
        if (!string.IsNullOrWhiteSpace(_config.CustomSoundPath) && File.Exists(_config.CustomSoundPath))
        {
            SoundLabel.Text = $"自定义：{Path.GetFileName(_config.CustomSoundPath)}";
            ResetSoundBtn.Visibility = Visibility.Visible;
        }
        else
        {
            SoundLabel.Text = "内置清脆提示音";
            ResetSoundBtn.Visibility = Visibility.Collapsed;
        }
    }

    private void SaveSettingsFromUI()
    {
        if (_isLoadingSettings) return;

        if (int.TryParse(GraceBox.Text.Trim(), out var grace))
            _config.GraceSeconds = Math.Clamp(grace, 0, 60);
        if (int.TryParse(CountdownBox.Text.Trim(), out var cd))
            _config.CountdownSeconds = Math.Clamp(cd, 3, 120);
        if (int.TryParse(TempAllowBox.Text.Trim(), out var ta))
            _config.TempAllowMinutes = Math.Clamp(ta, 1, 30);

        _config.SoundEnabled = SoundCheck.IsChecked == true;
        _config.AlwaysOnTop = AlwaysOnTopCheck.IsChecked == true;
        _config.MinimizeToTrayOnClose = TrayCloseCheck.IsChecked == true;

        _config.Save();
        ApplyTopmost();

        GraceBox.Text = _config.GraceSeconds.ToString();
        CountdownBox.Text = _config.CountdownSeconds.ToString();
        TempAllowBox.Text = _config.TempAllowMinutes.ToString();
        FooterHint.Text = _config.MinimizeToTrayOnClose
            ? "配置自动保存在系统用户目录 · 关闭窗口将最小化到系统托盘"
            : "配置自动保存在系统用户目录 · 关闭窗口将直接退出软件";
    }

    private void RefreshRulesUI()
    {
        RulesListControl.ItemsSource = null;
        RulesListControl.ItemsSource = _config.Rules;

        var activeNames = _config.Rules.Where(r => r.Enabled).Select(r => r.Name).ToList();
        ActiveRulesSummary.Text = activeNames.Count > 0
            ? string.Join("、", activeNames)
            : "尚未启用任何规则，请前往「规则与设置」添加";

        if (activeNames.Count > 0)
        {
            RuleCountHint.Text = $"已启用 {activeNames.Count} 条拦截规则";
            RuleCountHint.Foreground = new SolidColorBrush(Color.FromRgb(142, 160, 184));
        }
        else
        {
            RuleCountHint.Text = "尚未启用任何拦截规则";
            RuleCountHint.Foreground = (Brush)FindResource("AmberBrush");
        }
    }

    // ---------- Focus Engine Events ----------

    private void OnEngineStateChanged() => Dispatcher.Invoke(UpdateFocusUI);

    private void OnBlockTriggered(BlockContext ctx)
    {
        Dispatcher.Invoke(() =>
        {
            CloseOverlays();

            var targetScreen = Screen.FromHandle(ctx.Window.Handle);
            foreach (var screen in Screen.AllScreens)
            {
                bool isPrimary = string.Equals(screen.DeviceName, targetScreen.DeviceName, StringComparison.OrdinalIgnoreCase);
                var overlay = new OverlayWindow(
                    screen.Bounds,
                    isPrimary,
                    () => _engine.ReturnToFocus(),
                    () => _engine.AllowTemporarily());
                overlay.UpdateContext(ctx);
                _overlays.Add(overlay);
                overlay.Show();
            }

            UpdateFocusUI();
        });
    }

    private void OnBlockUpdated(BlockContext ctx)
    {
        Dispatcher.Invoke(() =>
        {
            foreach (var overlay in _overlays)
                overlay.UpdateContext(ctx);
        });
    }

    private void OnBlockCleared()
    {
        Dispatcher.Invoke(() =>
        {
            CloseOverlays();
            UpdateFocusUI();
        });
    }

    private void OnFocusCompleted()
    {
        Dispatcher.Invoke(() =>
        {
            CloseOverlays();
            UpdateFocusUI();
            if (_isCollapsed)
                ExpandFromCapsule();
            TimerSubtitle.Text = "本次专注已完成";
            _trayIcon?.ShowBalloonTip(3500, "专注守卫", "本次专注时段已顺利完成。", ToolTipIcon.Info);
        });
    }

    private void CloseOverlays()
    {
        foreach (var overlay in _overlays)
        {
            try { overlay.ForceClose(); } catch { }
        }
        _overlays.Clear();
    }

    private void UpdateFocusUI()
    {
        var state = _engine.State;
        var rem = _engine.FocusRemaining;

        TimerDisplay.Text = FormatTime(rem);

        if (state == FocusState.Idle)
        {
            StatusText.Text = "未开启";
            StatusDot.Fill = new SolidColorBrush(Color.FromRgb(100, 116, 139));
            TimerArc.Stroke = (Brush)FindResource("AccentSoftBrush");
            TimerArc.Opacity = 0.72;
            UpdateTimerArc(1.0);
            TimerDisplay.Cursor = System.Windows.Input.Cursors.Hand;
            if (!_isEditingMinutes && TimerSubtitle.Text != "本次专注已完成")
                TimerSubtitle.Text = "点击时间或下方预设调整";

            MainActionButton.Content = "开始专注";
            MainActionButton.Style = (Style)FindResource("PrimaryButton");
            DurationSelectorPanel.IsEnabled = true;
            DurationSelectorPanel.Opacity = 1.0;
            TempAllowList.ItemsSource = null;

            if (_trayIcon is not null)
                _trayIcon.Text = "专注守卫 - 未开启";
            if (_trayToggleFocusItem is not null)
                _trayToggleFocusItem.Text = $"开始专注 ({_config.FocusMinutes}分钟)";
            UpdateTrayBadge(TrayBadgeState.Idle);
        }
        else
        {
            ExitInlineMinuteEdit(save: false);
            TimerDisplay.Cursor = System.Windows.Input.Cursors.Arrow;

            var tempAllows = _engine.GetActiveTempAllows();
            TempAllowList.ItemsSource = tempAllows
                .Select(x => new TempAllowViewItem(x.RuleId, x.RuleName, FormatTime(x.Remaining)))
                .ToList();

            double progress = _sessionTotalSeconds > 0
                ? Math.Clamp(rem.TotalSeconds / _sessionTotalSeconds, 0.0, 1.0)
                : 0.0;
            UpdateTimerArc(progress);
            TimerArc.Opacity = 0.92;

            DurationSelectorPanel.IsEnabled = false;
            DurationSelectorPanel.Opacity = 0.42;
            MainActionButton.Content = "结束专注";
            MainActionButton.Style = (Style)FindResource("StopButton");

            if (state == FocusState.Blocked)
            {
                StatusText.Text = "拦截中";
                StatusDot.Fill = new SolidColorBrush(Color.FromRgb(248, 113, 113));
                TimerArc.Stroke = (Brush)FindResource("DangerBrush");
                TimerSubtitle.Text = "已触发分心拦截";
                if (_trayIcon is not null)
                    _trayIcon.Text = $"专注守卫 - 拦截中 ({FormatTime(rem)})";
                UpdateTrayBadge(TrayBadgeState.Blocked);
            }
            else if (tempAllows.Count > 0)
            {
                StatusText.Text = "临时放行中";
                StatusDot.Fill = new SolidColorBrush(Color.FromRgb(251, 191, 36));
                TimerArc.Stroke = (Brush)FindResource("AmberBrush");
                TimerSubtitle.Text = "超时后将恢复拦截";
                if (_trayIcon is not null)
                    _trayIcon.Text = $"专注守卫 - 临时放行中 ({FormatTime(rem)})";
                UpdateTrayBadge(TrayBadgeState.TempAllow);
            }
            else
            {
                StatusText.Text = "专注中";
                StatusDot.Fill = new SolidColorBrush(Color.FromRgb(52, 211, 153));
                TimerArc.Stroke = (Brush)FindResource("EmeraldBrush");
                TimerSubtitle.Text = "正在守护你的注意力";
                if (_trayIcon is not null)
                    _trayIcon.Text = $"专注守卫 - 剩余 {FormatTime(rem)}";
                UpdateTrayBadge(TrayBadgeState.Focusing);
            }

            if (_trayToggleFocusItem is not null)
                _trayToggleFocusItem.Text = $"结束专注 (剩 {FormatTime(rem)})";
        }

        SyncCapsuleUI();
    }

    private void UpdateTimerArc(double fraction)
    {
        const double size = 216.0;
        const double radius = 102.0;
        const double cx = size / 2.0;
        const double cy = size / 2.0;

        if (fraction <= 0.001)
        {
            TimerArc.Data = Geometry.Empty;
            return;
        }

        double clamped = Math.Min(fraction, 0.9999);
        double angle = clamped * 360.0;
        double startRad = -Math.PI / 2.0;
        double endRad = startRad + angle * Math.PI / 180.0;

        var startPt = new System.Windows.Point(cx + radius * Math.Cos(startRad), cy + radius * Math.Sin(startRad));
        var endPt = new System.Windows.Point(cx + radius * Math.Cos(endRad), cy + radius * Math.Sin(endRad));
        bool isLargeArc = angle > 180.0;

        var fig = new PathFigure { StartPoint = startPt, IsClosed = false };
        fig.Segments.Add(new ArcSegment(endPt, new System.Windows.Size(radius, radius), 0, isLargeArc, SweepDirection.Clockwise, true));

        var geo = new PathGeometry();
        geo.Figures.Add(fig);
        TimerArc.Data = geo;
    }

    private void HighlightPresetButton(int minutes)
    {
        var presetButtons = new[] { Preset25, Preset45, Preset60, Preset90 };
        bool matchedPreset = false;

        foreach (var btn in presetButtons)
        {
            bool active = int.TryParse(btn.Tag?.ToString(), out var m) && m == minutes;
            if (active) matchedPreset = true;
            SetPillActive(btn, active);
        }

        SetPillActive(PresetCustom, !matchedPreset);
        PresetCustom.Content = !matchedPreset ? $"{minutes} 分钟" : "自定义";
    }

    private void SetPillActive(System.Windows.Controls.Button btn, bool active)
    {
        btn.Background = active
            ? new SolidColorBrush(Color.FromArgb(46, 129, 140, 248))
            : (Brush)FindResource("SurfaceBrush");
        btn.BorderBrush = active
            ? new SolidColorBrush(Color.FromArgb(150, 129, 140, 248))
            : new SolidColorBrush(Color.FromRgb(42, 56, 82));
        btn.Foreground = active
            ? new SolidColorBrush(Color.FromRgb(224, 231, 255))
            : new SolidColorBrush(Color.FromRgb(148, 163, 184));
    }

    // ---------- Inline Custom Duration Editing ----------

    private void EnterInlineMinuteEdit()
    {
        if (_engine.State != FocusState.Idle) return;
        _isEditingMinutes = true;
        TimerDisplay.Visibility = Visibility.Collapsed;
        InlineMinutesPanel.Visibility = Visibility.Visible;
        InlineMinutesBox.Text = _config.FocusMinutes.ToString();
        TimerSubtitle.Text = "输入 1–480，回车确认";
        Dispatcher.BeginInvoke(() =>
        {
            InlineMinutesBox.Focus();
            InlineMinutesBox.SelectAll();
        });
    }

    private void ExitInlineMinuteEdit(bool save)
    {
        if (!_isEditingMinutes) return;
        _isEditingMinutes = false;

        if (save && int.TryParse(InlineMinutesBox.Text.Trim(), out var mins))
        {
            _config.FocusMinutes = Math.Clamp(mins, 1, 480);
            _config.Save();
            HighlightPresetButton(_config.FocusMinutes);
        }

        InlineMinutesPanel.Visibility = Visibility.Collapsed;
        TimerDisplay.Visibility = Visibility.Visible;
        TimerSubtitle.Text = "点击时间或下方预设调整";
        UpdateFocusUI();
    }

    // ---------- UI Handlers ----------

    private void OnTabFocusClick(object sender, RoutedEventArgs e)
    {
        FocusPanel.Visibility = Visibility.Visible;
        RulesPanel.Visibility = Visibility.Collapsed;
        TabFocusBtn.Background = (Brush)FindResource("AccentBrush");
        TabFocusBtn.Foreground = new SolidColorBrush(Color.FromRgb(248, 250, 252));
        TabRulesBtn.Background = Brushes.Transparent;
        TabRulesBtn.Foreground = (Brush)FindResource("TextSecondaryBrush");
    }

    private void OnTabRulesClick(object sender, RoutedEventArgs e)
    {
        ExitInlineMinuteEdit(save: true);
        FocusPanel.Visibility = Visibility.Collapsed;
        RulesPanel.Visibility = Visibility.Visible;
        TabRulesBtn.Background = (Brush)FindResource("AccentBrush");
        TabRulesBtn.Foreground = new SolidColorBrush(Color.FromRgb(248, 250, 252));
        TabFocusBtn.Background = Brushes.Transparent;
        TabFocusBtn.Foreground = (Brush)FindResource("TextSecondaryBrush");
    }

    private void OnTimerDisplayClick(object sender, MouseButtonEventArgs e)
    {
        EnterInlineMinuteEdit();
    }

    private void OnCustomPillClick(object sender, RoutedEventArgs e)
    {
        EnterInlineMinuteEdit();
    }

    private void OnInlineMinutesLostFocus(object sender, RoutedEventArgs e)
    {
        ExitInlineMinuteEdit(save: true);
    }

    private void OnInlineMinutesKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ExitInlineMinuteEdit(save: true);
            Keyboard.ClearFocus();
        }
        else if (e.Key == Key.Escape)
        {
            ExitInlineMinuteEdit(save: false);
            Keyboard.ClearFocus();
        }
    }

    private void OnPresetClick(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button btn && int.TryParse(btn.Tag?.ToString(), out var mins))
        {
            _isEditingMinutes = false;
            InlineMinutesPanel.Visibility = Visibility.Collapsed;
            TimerDisplay.Visibility = Visibility.Visible;
            _config.FocusMinutes = mins;
            _config.Save();
            HighlightPresetButton(mins);
            TimerSubtitle.Text = "点击时间或下方预设调整";
            UpdateFocusUI();
        }
    }

    private void OnCollapseToCapsuleClick(object sender, RoutedEventArgs e)
    {
        if (_isEditingMinutes)
            ExitInlineMinuteEdit(save: true);
        CollapseToCapsule();
    }

    private void OnMainActionClick(object sender, RoutedEventArgs e)
    {
        if (_engine.State == FocusState.Idle)
        {
            if (_isEditingMinutes)
                ExitInlineMinuteEdit(save: true);

            if (!_config.Rules.Any(r => r.Enabled))
            {
                System.Windows.MessageBox.Show(
                    this,
                    "目前没有启用任何拦截规则，请先到「规则与设置」中添加或开启至少一条规则。",
                    "提示",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }
            _sessionTotalSeconds = _config.FocusMinutes * 60;
            _engine.StartFocus(_config.FocusMinutes);
            CollapseToCapsule();
        }
        else
        {
            ConfirmStopFocus();
        }
    }

    private void ConfirmStopFocus()
    {
        var res = System.Windows.MessageBox.Show(
            this,
            "确定要提前结束本次专注吗？",
            "结束专注",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (res == MessageBoxResult.Yes)
        {
            TimerSubtitle.Text = "点击时间或下方预设调整";
            _engine.StopFocus();
        }
    }

    private void OnCancelTempAllowClick(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button btn && btn.Tag is string ruleId)
            _engine.CancelTempAllow(ruleId);
    }

    private void OnRuleToggleClick(object sender, RoutedEventArgs e)
    {
        _config.Save();
        RefreshRulesUI();
    }

    private void OnAddRuleClick(object sender, RoutedEventArgs e)
    {
        var dlg = new RuleEditDialog { Owner = this };
        if (dlg.ShowDialog() == true)
        {
            _config.Rules.Add(dlg.ResultRule);
            _config.Save();
            RefreshRulesUI();
        }
    }

    private void OnPickWindowRuleClick(object sender, RoutedEventArgs e)
    {
        var picker = new WindowPickerDialog { Owner = this };
        if (picker.ShowDialog() == true && picker.SelectedWindow is { } win)
        {
            var suggested = new BlockRule
            {
                Name = win.ProcessName,
                ProcessNames = win.ProcessName,
                Keywords = string.Empty,
                Enabled = true
            };
            var dlg = new RuleEditDialog(suggested, allowDelete: false) { Owner = this };
            if (dlg.ShowDialog() == true)
            {
                _config.Rules.Add(dlg.ResultRule);
                _config.Save();
                RefreshRulesUI();
            }
        }
    }

    private void OnEditRuleClick(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button btn || btn.Tag is not string id) return;
        var existing = _config.Rules.FirstOrDefault(r => r.Id == id);
        if (existing is null) return;

        var dlg = new RuleEditDialog(existing, allowDelete: true) { Owner = this };
        if (dlg.ShowDialog() == true)
        {
            if (dlg.IsDeleted)
            {
                _config.Rules.Remove(existing);
            }
            else
            {
                existing.Name = dlg.ResultRule.Name;
                existing.Keywords = dlg.ResultRule.Keywords;
                existing.ProcessNames = dlg.ResultRule.ProcessNames;
            }
            _config.Save();
            RefreshRulesUI();
        }
    }

    private void OnSettingsChanged(object sender, RoutedEventArgs e) => SaveSettingsFromUI();
    private void OnSettingsToggleClick(object sender, RoutedEventArgs e) => SaveSettingsFromUI();

    private void OnTestSoundClick(object sender, RoutedEventArgs e)
    {
        AlertSound.PlayAlert(_config.CustomSoundPath);
    }

    private void OnPickSoundClick(object sender, RoutedEventArgs e)
    {
        var ofd = new Microsoft.Win32.OpenFileDialog
        {
            Title = "选择提示音 (.wav)",
            Filter = "WAV 音频文件 (*.wav)|*.wav"
        };
        if (ofd.ShowDialog(this) == true)
        {
            _config.CustomSoundPath = ofd.FileName;
            _config.Save();
            UpdateSoundLabel();
        }
    }

    private void OnResetSoundClick(object sender, RoutedEventArgs e)
    {
        _config.CustomSoundPath = string.Empty;
        _config.Save();
        UpdateSoundLabel();
    }

    private void OnOpenConfigDirClick(object sender, RoutedEventArgs e)
    {
        try
        {
            var dir = AppConfig.GetConfigDirectory();
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = dir,
                UseShellExecute = true
            });
        }
        catch { }
    }

    private static string FormatTime(TimeSpan ts)
    {
        if (ts.TotalHours >= 1)
            return $"{(int)ts.TotalHours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}";
        return $"{ts.Minutes:D2}:{ts.Seconds:D2}";
    }
}
