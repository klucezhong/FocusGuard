using System.Windows.Threading;
using FocusGuard.Models;

namespace FocusGuard.Services;

public enum FocusState
{
    Idle,
    Focusing,
    Blocked
}

public sealed record TempAllowEntry(string RuleId, string RuleName, TimeSpan Remaining);

public sealed record BlockContext(
    BlockRule Rule,
    ForegroundWindowInfo Window,
    int TotalCountdownSeconds,
    int RemainingCountdownSeconds,
    int TempAllowMinutes,
    TimeSpan FocusRemaining);

public sealed class FocusEngine : IDisposable
{
    private readonly AppConfig _config;
    private readonly DispatcherTimer _timer;

    private FocusState _state = FocusState.Idle;
    private DateTimeOffset _focusEndsAt;
    private string? _pendingRuleId;
    private DateTimeOffset _pendingSince;
    private readonly Dictionary<string, DateTimeOffset> _tempAllowUntil = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _expiredWhileActive = new(StringComparer.OrdinalIgnoreCase);

    private BlockRule? _blockedRule;
    private ForegroundWindowInfo? _blockedWindow;
    private DateTimeOffset _blockEndsAt;
    private int _blockTotalSeconds;

    public FocusState State => _state;
    public TimeSpan FocusRemaining => _state == FocusState.Idle
        ? TimeSpan.FromMinutes(_config.FocusMinutes)
        : MaxZero(_focusEndsAt - DateTimeOffset.Now);

    public bool HasActiveTempAllow => _tempAllowUntil.Count > 0;
    public BlockContext? CurrentBlock => BuildBlockContext();

    public event Action? StateChanged;
    public event Action<BlockContext>? BlockTriggered;
    public event Action<BlockContext>? BlockUpdated;
    public event Action? BlockCleared;
    public event Action? FocusCompleted;

    public FocusEngine(AppConfig config)
    {
        _config = config;
        _timer = new DispatcherTimer(DispatcherPriority.Normal)
        {
            Interval = TimeSpan.FromMilliseconds(300)
        };
        _timer.Tick += OnTick;
    }

    public void StartFocus(int minutes)
    {
        minutes = Math.Clamp(minutes, 1, 480);
        _config.FocusMinutes = minutes;
        _config.Save();

        _tempAllowUntil.Clear();
        _expiredWhileActive.Clear();
        _pendingRuleId = null;
        _blockedRule = null;
        _blockedWindow = null;

        _focusEndsAt = DateTimeOffset.Now.AddMinutes(minutes);
        _state = FocusState.Focusing;
        _timer.Start();
        StateChanged?.Invoke();
    }

    public void StopFocus()
    {
        var wasBlocked = _state == FocusState.Blocked;
        _timer.Stop();
        _state = FocusState.Idle;
        _tempAllowUntil.Clear();
        _expiredWhileActive.Clear();
        _pendingRuleId = null;
        _blockedRule = null;
        _blockedWindow = null;

        if (wasBlocked)
            BlockCleared?.Invoke();
        StateChanged?.Invoke();
    }

    public List<TempAllowEntry> GetActiveTempAllows()
    {
        var now = DateTimeOffset.Now;
        var list = new List<TempAllowEntry>();
        foreach (var (ruleId, until) in _tempAllowUntil)
        {
            var rem = until - now;
            if (rem <= TimeSpan.Zero) continue;
            var name = _config.Rules.FirstOrDefault(r => r.Id == ruleId)?.Name ?? ruleId;
            list.Add(new TempAllowEntry(ruleId, name, rem));
        }
        return list.OrderBy(x => x.Remaining).ToList();
    }

    public void CancelTempAllow(string ruleId)
    {
        if (_tempAllowUntil.Remove(ruleId))
        {
            _expiredWhileActive.Add(ruleId);
            StateChanged?.Invoke();
        }
    }

    public void ReturnToFocus()
    {
        if (_state != FocusState.Blocked) return;

        var hwnd = _blockedWindow?.Handle ?? IntPtr.Zero;
        _blockedRule = null;
        _blockedWindow = null;
        _pendingRuleId = null;
        _state = FocusState.Focusing;

        BlockCleared?.Invoke();
        Win32Interop.MinimizeWindow(hwnd);
        StateChanged?.Invoke();
    }

    public void AllowTemporarily()
    {
        if (_state != FocusState.Blocked || _blockedRule is null) return;
        if (DateTimeOffset.Now < _blockEndsAt) return; // Forced countdown not finished yet

        var ruleId = _blockedRule.Id;
        var allowMinutes = Math.Clamp(_config.TempAllowMinutes, 1, 30);
        _tempAllowUntil[ruleId] = DateTimeOffset.Now.AddMinutes(allowMinutes);
        _expiredWhileActive.Remove(ruleId);

        var hwnd = _blockedWindow?.Handle ?? IntPtr.Zero;
        _blockedRule = null;
        _blockedWindow = null;
        _pendingRuleId = null;
        _state = FocusState.Focusing;

        BlockCleared?.Invoke();
        Win32Interop.BringToFront(hwnd);
        StateChanged?.Invoke();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var now = DateTimeOffset.Now;

        if (_state == FocusState.Idle)
        {
            _timer.Stop();
            return;
        }

        // Check focus session completion
        if (now >= _focusEndsAt)
        {
            var wasBlocked = _state == FocusState.Blocked;
            _timer.Stop();
            _state = FocusState.Idle;
            _tempAllowUntil.Clear();
            _expiredWhileActive.Clear();
            _pendingRuleId = null;
            _blockedRule = null;
            _blockedWindow = null;

            if (wasBlocked)
                BlockCleared?.Invoke();

            if (_config.SoundEnabled)
                AlertSound.PlayComplete();

            StateChanged?.Invoke();
            FocusCompleted?.Invoke();
            return;
        }

        // Expire temporary passes
        var expiredIds = _tempAllowUntil
            .Where(kv => now >= kv.Value)
            .Select(kv => kv.Key)
            .ToList();
        foreach (var id in expiredIds)
        {
            _tempAllowUntil.Remove(id);
            _expiredWhileActive.Add(id);
        }

        if (_state == FocusState.Blocked)
        {
            var ctx = BuildBlockContext();
            if (ctx is not null)
                BlockUpdated?.Invoke(ctx);
            StateChanged?.Invoke();
            return;
        }

        // Focusing: check active foreground window against enabled rules
        var active = Win32Interop.GetActiveWindow();
        BlockRule? matched = null;
        if (active is not null)
        {
            foreach (var rule in _config.Rules)
            {
                if (rule.Matches(active.Title, active.ProcessName))
                {
                    matched = rule;
                    break;
                }
            }
        }

        if (matched is null || active is null)
        {
            _pendingRuleId = null;
            StateChanged?.Invoke();
            return;
        }

        // Check temporary allow
        if (_tempAllowUntil.TryGetValue(matched.Id, out var allowUntil) && now < allowUntil)
        {
            _pendingRuleId = null;
            StateChanged?.Invoke();
            return;
        }

        // If a temp pass just expired while still on the distracting app, intercept immediately
        bool skipGrace = _expiredWhileActive.Remove(matched.Id) || _config.GraceSeconds <= 0;
        if (skipGrace)
        {
            TriggerBlock(matched, active, now);
            return;
        }

        if (!string.Equals(_pendingRuleId, matched.Id, StringComparison.OrdinalIgnoreCase))
        {
            _pendingRuleId = matched.Id;
            _pendingSince = now;
            StateChanged?.Invoke();
            return;
        }

        if ((now - _pendingSince).TotalSeconds >= _config.GraceSeconds)
        {
            TriggerBlock(matched, active, now);
            return;
        }

        StateChanged?.Invoke();
    }

    private void TriggerBlock(BlockRule rule, ForegroundWindowInfo window, DateTimeOffset now)
    {
        _blockedRule = rule;
        _blockedWindow = window;
        _pendingRuleId = null;
        _blockTotalSeconds = Math.Clamp(_config.CountdownSeconds, 3, 120);
        _blockEndsAt = now.AddSeconds(_blockTotalSeconds);
        _state = FocusState.Blocked;

        if (_config.SoundEnabled)
            AlertSound.PlayAlert(_config.CustomSoundPath);

        var ctx = BuildBlockContext();
        if (ctx is not null)
            BlockTriggered?.Invoke(ctx);

        StateChanged?.Invoke();
    }

    private BlockContext? BuildBlockContext()
    {
        if (_state != FocusState.Blocked || _blockedRule is null || _blockedWindow is null)
            return null;

        var remSec = (int)Math.Ceiling(Math.Max(0.0, (_blockEndsAt - DateTimeOffset.Now).TotalSeconds));
        return new BlockContext(
            _blockedRule,
            _blockedWindow,
            _blockTotalSeconds,
            remSec,
            Math.Clamp(_config.TempAllowMinutes, 1, 30),
            FocusRemaining);
    }

    private static TimeSpan MaxZero(TimeSpan ts) => ts < TimeSpan.Zero ? TimeSpan.Zero : ts;

    public void Dispose()
    {
        _timer.Stop();
    }
}
