using System.Windows;
using System.ComponentModel;
using System.Windows.Input;
using AppStethoscope.Core;
using WpfApplication = System.Windows.Application;
using WpfClipboard = System.Windows.Clipboard;
using WpfKeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace AppStethoscope;

public partial class MainWindow : Window
{
    private DiagnosisReport? _currentReport;

    public MainWindow()
    {
        InitializeComponent();
        Hide();
    }

    public void ShowWorking()
    {
        _currentReport = null;
        TargetText.Text = "Listening...";
        SubtitleText.Text = "Sampling the foreground app for a few seconds.";
        SummaryText.Text = "App Stethoscope is checking CPU, memory, disk, network, children, and sleep blockers.";
        EvidenceItems.ItemsSource = Array.Empty<DiagnosisEvidence>();
        FooterText.Text = string.Empty;
        ShowOverlay();
    }

    public void ShowReport(DiagnosisReport report)
    {
        _currentReport = report;
        TargetText.Text = $"{report.Target.ProcessName} · PID {report.Target.ProcessId}";
        SubtitleText.Text = string.IsNullOrWhiteSpace(report.Target.WindowTitle)
            ? report.Target.ExecutablePath ?? "No window title"
            : report.Target.WindowTitle;
        SummaryText.Text = report.Summary;
        EvidenceItems.ItemsSource = report.Evidence;
        FooterText.Text = $"{report.Confidence} confidence · {report.CreatedAt.LocalDateTime:T}";
        ShowOverlay();
    }

    public void ShowError(string title, string detail)
    {
        _currentReport = DiagnosisReport.Error(title, detail);
        TargetText.Text = "App Stethoscope";
        SubtitleText.Text = "Something needs attention.";
        SummaryText.Text = title;
        EvidenceItems.ItemsSource = _currentReport.Evidence;
        FooterText.Text = "Error";
        ShowOverlay();
    }

    private void ShowOverlay()
    {
        if (!IsVisible)
        {
            Show();
        }

        UpdateLayout();
        KeepInsideWorkArea();
        Activate();
        Keyboard.Focus(this);
    }

    private void KeepInsideWorkArea()
    {
        var workArea = SystemParameters.WorkArea;
        const double margin = 12;

        MaxHeight = Math.Max(240, workArea.Height - margin * 2);

        var width = ActualWidth > 0 ? ActualWidth : Width;
        var height = ActualHeight > 0 ? ActualHeight : MinHeight;

        if (double.IsNaN(Left) || Left < workArea.Left + margin)
        {
            Left = workArea.Left + margin;
        }

        if (double.IsNaN(Top) || Top < workArea.Top + margin)
        {
            Top = workArea.Top + margin;
        }

        if (Left + width > workArea.Right - margin)
        {
            Left = Math.Max(workArea.Left + margin, workArea.Right - width - margin);
        }

        if (Top + height > workArea.Bottom - margin)
        {
            Top = Math.Max(workArea.Top + margin, workArea.Bottom - height - margin);
        }
    }

    private void OnCopyClicked(object sender, RoutedEventArgs e)
    {
        if (_currentReport is not null)
        {
            WpfClipboard.SetText(_currentReport.ToMarkdown());
            FooterText.Text = "Copied diagnostics to clipboard.";
        }
    }

    private void OnCloseClicked(object sender, RoutedEventArgs e) => Hide();

    private void OnHeaderMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState != MouseButtonState.Pressed)
        {
            return;
        }

        try
        {
            DragMove();
        }
        finally
        {
            KeepInsideWorkArea();
        }
    }

    protected override void OnKeyDown(WpfKeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Hide();
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    protected override void OnStateChanged(EventArgs e)
    {
        if (WindowState == WindowState.Minimized)
        {
            Hide();
            WindowState = WindowState.Normal;
        }

        base.OnStateChanged(e);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (WpfApplication.Current is App { IsExiting: false })
        {
            e.Cancel = true;
            Hide();
            return;
        }

        base.OnClosing(e);
    }
}
