using System.Diagnostics;
using System.Text;
using AppStethoscope.Core;
using AppStethoscope.Native;

namespace AppStethoscope.Diagnostics;

internal sealed class TargetWindowResolver
{
    public TargetIdentity? GetForegroundTarget()
    {
        var hwnd = NativeMethods.GetForegroundWindow();
        if (hwnd == nint.Zero)
        {
            return null;
        }

        NativeMethods.GetWindowThreadProcessId(hwnd, out var processId);
        if (processId <= 0 || processId == Environment.ProcessId)
        {
            return null;
        }

        try
        {
            using var process = Process.GetProcessById(processId);
            return new TargetIdentity(
                GetWindowTitle(hwnd),
                processId,
                process.ProcessName,
                TryGetExecutablePath(process));
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static string GetWindowTitle(nint hwnd)
    {
        var length = NativeMethods.GetWindowTextLength(hwnd);
        if (length <= 0)
        {
            return string.Empty;
        }

        var builder = new StringBuilder(length + 1);
        _ = NativeMethods.GetWindowText(hwnd, builder, builder.Capacity);
        return builder.ToString();
    }

    private static string? TryGetExecutablePath(Process process)
    {
        try
        {
            return process.MainModule?.FileName;
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }
}
