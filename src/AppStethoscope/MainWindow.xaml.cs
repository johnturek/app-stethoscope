using System.Windows;
using System.Windows.Input;
using AppStethoscope.Core;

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

        Activate();
        Keyboard.Focus(this);
    }

    private void OnCopyClicked(object sender, RoutedEventArgs e)
    {
        if (_currentReport is not null)
        {
            Clipboard.SetText(_currentReport.ToMarkdown());
            FooterText.Text = "Copied diagnostics to clipboard.";
        }
    }

    private void OnCloseClicked(object sender, RoutedEventArgs e) => Hide();

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Hide();
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }
}
