using System.Windows;
using AppStethoscope.Diagnostics;
using AppStethoscope.UI;

namespace AppStethoscope;

public partial class App : Application
{
    private DiagnosticsCoordinator? _diagnostics;
    private HotKeyListener? _hotKeyListener;
    private MainWindow? _mainWindow;
    private bool _captureInProgress;

    private void OnStartup(object sender, StartupEventArgs e)
    {
        _mainWindow = new MainWindow();
        _diagnostics = new DiagnosticsCoordinator();

        try
        {
            _hotKeyListener = new HotKeyListener();
            _hotKeyListener.Pressed += OnHotKeyPressed;
        }
        catch (Exception ex)
        {
            _mainWindow.ShowError("App Stethoscope could not register Ctrl+Shift+Space.", ex.Message);
        }
    }

    private async void OnHotKeyPressed(object? sender, EventArgs e)
    {
        if (_captureInProgress || _diagnostics is null || _mainWindow is null)
        {
            return;
        }

        _captureInProgress = true;
        try
        {
            var reportTask = _diagnostics.CaptureActiveWindowAsync();
            _mainWindow.ShowWorking();
            var report = await reportTask;
            _mainWindow.ShowReport(report);
        }
        catch (Exception ex)
        {
            _mainWindow.ShowError("App Stethoscope hit a diagnostic problem.", ex.Message);
        }
        finally
        {
            _captureInProgress = false;
        }
    }

    private void OnExit(object sender, ExitEventArgs e)
    {
        _hotKeyListener?.Dispose();
    }
}

