using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace FocusGuard.Services;

public sealed record ForegroundWindowInfo(IntPtr Handle, string Title, string ProcessName, int ProcessId);

public static class Win32Interop
{
    private const int SW_MINIMIZE = 6;
    private const int SW_RESTORE = 9;
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x00000080;

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    private static readonly int CurrentPid = Environment.ProcessId;

    public static ForegroundWindowInfo? GetActiveWindow()
    {
        var hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return null;

        GetWindowThreadProcessId(hwnd, out var pidUInt);
        var pid = (int)pidUInt;
        if (pid <= 0 || pid == CurrentPid) return null;

        var title = ReadWindowTitle(hwnd);
        var className = ReadClassName(hwnd);
        if (className is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd")
            return null;

        var procName = ReadProcessName(pid);
        return new ForegroundWindowInfo(hwnd, title, procName, pid);
    }

    public static void MinimizeWindow(IntPtr hwnd)
    {
        if (hwnd != IntPtr.Zero && IsWindow(hwnd))
        {
            ShowWindow(hwnd, SW_MINIMIZE);
        }
    }

    public static void BringToFront(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return;
        ShowWindow(hwnd, SW_RESTORE);
        SetForegroundWindow(hwnd);
    }

    public static List<ForegroundWindowInfo> GetOpenUserWindows()
    {
        var result = new List<ForegroundWindowInfo>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        EnumWindows((hwnd, _) =>
        {
            if (!IsWindowVisible(hwnd)) return true;

            var exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            if ((exStyle & WS_EX_TOOLWINDOW) != 0) return true;

            var title = ReadWindowTitle(hwnd);
            if (string.IsNullOrWhiteSpace(title)) return true;

            var className = ReadClassName(hwnd);
            if (className is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "Windows.UI.Core.CoreWindow")
                return true;

            GetWindowThreadProcessId(hwnd, out var pidUInt);
            var pid = (int)pidUInt;
            if (pid <= 0 || pid == CurrentPid) return true;

            var procName = ReadProcessName(pid);
            if (string.IsNullOrWhiteSpace(procName)) return true;

            var key = $"{procName}|{title}";
            if (seen.Add(key))
            {
                result.Add(new ForegroundWindowInfo(hwnd, title, procName, pid));
            }
            return true;
        }, IntPtr.Zero);

        return result.OrderBy(w => w.ProcessName).ThenBy(w => w.Title).ToList();
    }

    private static string ReadWindowTitle(IntPtr hwnd)
    {
        var len = GetWindowTextLength(hwnd);
        if (len <= 0) return string.Empty;
        var sb = new StringBuilder(len + 1);
        _ = GetWindowText(hwnd, sb, sb.Capacity);
        return sb.ToString().Trim();
    }

    private static string ReadClassName(IntPtr hwnd)
    {
        var sb = new StringBuilder(128);
        var len = GetClassName(hwnd, sb, sb.Capacity);
        return len > 0 ? sb.ToString() : string.Empty;
    }

    private static string ReadProcessName(int pid)
    {
        try
        {
            using var proc = Process.GetProcessById(pid);
            return proc.ProcessName;
        }
        catch
        {
            return string.Empty;
        }
    }
}
