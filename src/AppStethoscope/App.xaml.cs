using System.Windows;
using AppStethoscope.Diagnostics;
using AppStethoscope.UI;

namespace AppStethoscope;

public partial class App : System.Windows.Application
{
    private DiagnosticsCoordinator? _diagnostics;
    private HotKeyListener? _hotKeyListener;
    private MainWindow? _mainWindow;
    private TrayIconService? _trayIcon;
    private AboutWindow? _aboutWindow;
    private bool _captureInProgress;
    private bool _isExiting;

    private void OnStartup(object sender, StartupEventArgs e)
    {
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        _mainWindow = new MainWindow();
        _diagnostics = new DiagnosticsCoordinator();
        _trayIcon = new TrayIconService();
        _trayIcon.AboutRequested += OnAboutRequested;
        _trayIcon.HideOverlayRequested += OnHideOverlayRequested;
        _trayIcon.ExitRequested += OnExitRequested;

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

    internal bool IsExiting => _isExiting;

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
        _trayIcon?.Dispose();
    }

    private void OnAboutRequested(object? sender, EventArgs e)
    {
        _aboutWindow ??= new AboutWindow { Owner = _mainWindow };
        if (!_aboutWindow.IsVisible)
        {
            _aboutWindow.Show();
        }

        _aboutWindow.Activate();
    }

    private void OnHideOverlayRequested(object? sender, EventArgs e)
    {
        _mainWindow?.Hide();
    }

    private void OnExitRequested(object? sender, EventArgs e)
    {
        _isExiting = true;
        _aboutWindow?.Close();
        _mainWindow?.Close();
        Shutdown();
    }
}

