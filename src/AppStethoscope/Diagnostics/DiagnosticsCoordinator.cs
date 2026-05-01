using AppStethoscope.Core;

namespace AppStethoscope.Diagnostics;

internal sealed class DiagnosticsCoordinator
{
    private readonly TargetWindowResolver _targetResolver = new();
    private readonly ProcessTreeProvider _processTreeProvider = new();
    private readonly ProcessSampler _processSampler = new();
    private readonly NetworkConnectionCollector _networkCollector = new();
    private readonly SleepBlockerDetector _sleepBlockerDetector = new();

    public async Task<DiagnosisReport> CaptureActiveWindowAsync(CancellationToken cancellationToken = default)
    {
        var warnings = new List<string>();
        var target = _targetResolver.GetForegroundTarget();
        if (target is null)
        {
            return DiagnosisReport.Error("App Stethoscope could not identify the foreground app.", "Windows did not return a foreground window with an owning process.");
        }

        var processTree = _processTreeProvider.GetProcessTree(target.ProcessId, warnings);
        var activity = await _processSampler.SampleAsync(processTree.Select(static process => process.ProcessId), TimeSpan.FromSeconds(2), warnings, cancellationToken);
        var networkConnections = _networkCollector.GetConnections(processTree.Select(static process => process.ProcessId).ToHashSet(), warnings);
        var sleepBlockers = _sleepBlockerDetector.GetSleepBlockers(target.ProcessName, warnings);

        return ExplanationEngine.CreateReport(new DiagnosticInput(
            target,
            processTree,
            activity,
            networkConnections,
            sleepBlockers,
            warnings));
    }
}
