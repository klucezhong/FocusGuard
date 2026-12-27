using System.Threading;
using System.Windows;

namespace FocusGuard;

public partial class App : System.Windows.Application
{
    private const string MutexName = "FocusGuard_SingleInstance_Mutex_v1";
    private const string ShowEventName = "FocusGuard_ShowWindow_Event_v1";

    private Mutex? _mutex;
    private EventWaitHandle? _showEvent;
    private CancellationTokenSource? _listenCts;
    private MainWindow? _mainWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        _mutex = new Mutex(true, MutexName, out bool isNewInstance);
        if (!isNewInstance)
        {
            try
            {
                using var evt = EventWaitHandle.OpenExisting(ShowEventName);
                evt.Set();
            }
            catch { }
            Shutdown();
            return;
        }

        base.OnStartup(e);

        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        _listenCts = new CancellationTokenSource();
        StartActivationListener(_listenCts.Token);

        _mainWindow = new MainWindow();
        MainWindow = _mainWindow;
        _mainWindow.Show();
    }

    private void StartActivationListener(CancellationToken token)
    {
        Task.Run(() =>
        {
            while (!token.IsCancellationRequested && _showEvent is not null)
            {
                if (_showEvent.WaitOne(500))
                {
                    Dispatcher.Invoke(() => _mainWindow?.RestoreFromTray());
                }
            }
        }, token);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _listenCts?.Cancel();
        _showEvent?.Dispose();
        if (_mutex is not null)
        {
            try { _mutex.ReleaseMutex(); } catch { }
            _mutex.Dispose();
        }
        base.OnExit(e);
    }
}
