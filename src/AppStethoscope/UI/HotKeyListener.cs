using System.ComponentModel;
using System.Windows.Interop;
using AppStethoscope.Native;

namespace AppStethoscope.UI;

internal sealed class HotKeyListener : IDisposable
{
    private const int HotKeyId = 0x5154;
    private const int WmHotKey = 0x0312;
    private readonly HwndSource _source;
    private bool _disposed;

    public HotKeyListener()
    {
        _source = new HwndSource(new HwndSourceParameters("AppStethoscopeHotKeySink"));
        _source.AddHook(WndProc);

        if (!NativeMethods.RegisterHotKey(
            _source.Handle,
            HotKeyId,
            NativeMethods.ModControl | NativeMethods.ModShift,
            NativeMethods.VkSpace))
        {
            throw new Win32Exception("Ctrl+Shift+Space is already registered by another app.");
        }
    }

    public event EventHandler? Pressed;

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        NativeMethods.UnregisterHotKey(_source.Handle, HotKeyId);
        _source.Dispose();
        _disposed = true;
    }

    private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == WmHotKey && wParam.ToInt32() == HotKeyId)
        {
            handled = true;
            Pressed?.Invoke(this, EventArgs.Empty);
        }

        return nint.Zero;
    }
}
