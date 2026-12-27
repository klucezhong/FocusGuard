using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace FocusGuard.Services;

public enum TrayBadgeState
{
    Idle,
    Focusing,
    TempAllow,
    Blocked
}

public static class TrayIconFactory
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    public static Icon CreateIcon(TrayBadgeState state)
    {
        const int size = 32;
        using var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            var bg = state switch
            {
                TrayBadgeState.Focusing => Color.FromArgb(255, 79, 70, 229),   // Indigo
                TrayBadgeState.TempAllow => Color.FromArgb(255, 217, 119, 6),  // Amber
                TrayBadgeState.Blocked => Color.FromArgb(255, 220, 38, 38),    // Red
                _ => Color.FromArgb(255, 71, 85, 105)                          // Slate
            };

            using var bgBrush = new SolidBrush(bg);
            g.FillEllipse(bgBrush, 1, 1, size - 2, size - 2);

            // Inner white focus ring
            using var ringPen = new Pen(Color.FromArgb(235, 255, 255, 255), 3.0f);
            g.DrawEllipse(ringPen, 7, 7, size - 14, size - 14);

            // Center dot
            using var dotBrush = new SolidBrush(Color.White);
            g.FillEllipse(dotBrush, 12.5f, 12.5f, 7f, 7f);
        }

        var hIcon = bmp.GetHicon();
        try
        {
            using var tmp = Icon.FromHandle(hIcon);
            return (Icon)tmp.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }
}
