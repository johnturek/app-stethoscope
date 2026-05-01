using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Brushes = System.Drawing.Brushes;
using Color = System.Drawing.Color;
using Font = System.Drawing.Font;
using FontStyle = System.Drawing.FontStyle;
using Graphics = System.Drawing.Graphics;
using Pen = System.Drawing.Pen;

namespace AppStethoscope.UI;

internal sealed class TrayIconService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly Icon _icon;
    private bool _disposed;

    public TrayIconService()
    {
        _icon = CreateIcon();
        _notifyIcon = new NotifyIcon
        {
            Icon = _icon,
            Text = "App Stethoscope - Ctrl+Shift+Space to diagnose the foreground app",
            Visible = true,
            ContextMenuStrip = CreateMenu()
        };
        _notifyIcon.DoubleClick += (_, _) => AboutRequested?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? AboutRequested;

    public event EventHandler? HideOverlayRequested;

    public event EventHandler? ExitRequested;

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _icon.Dispose();
        _disposed = true;
    }

    private ContextMenuStrip CreateMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("About App Stethoscope", null, (_, _) => AboutRequested?.Invoke(this, EventArgs.Empty));
        menu.Items.Add("Hide overlay", null, (_, _) => HideOverlayRequested?.Invoke(this, EventArgs.Empty));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty));
        return menu;
    }

    private static Icon CreateIcon()
    {
        using var bitmap = new Bitmap(32, 32);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);

        using var background = new LinearGradientBrush(
            new Rectangle(0, 0, 32, 32),
            Color.FromArgb(42, 123, 255),
            Color.FromArgb(89, 212, 255),
            LinearGradientMode.ForwardDiagonal);
        graphics.FillEllipse(background, 2, 2, 28, 28);

        using var ring = new Pen(Color.FromArgb(235, 248, 255, 255), 2);
        graphics.DrawEllipse(ring, 3, 3, 26, 26);

        using var font = new Font("Segoe UI", 9, FontStyle.Bold, GraphicsUnit.Point);
        var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        graphics.DrawString("AS", font, Brushes.White, new RectangleF(0, 0, 32, 31), format);

        var handle = bitmap.GetHicon();
        try
        {
            return (Icon)Icon.FromHandle(handle).Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(nint handle);
}
