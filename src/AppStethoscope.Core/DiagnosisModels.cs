using System.Globalization;
using System.Text;

namespace AppStethoscope.Core;

public enum DiagnosisConfidence
{
    Low,
    Medium,
    High
}

public sealed record TargetIdentity(
    string WindowTitle,
    int ProcessId,
    string ProcessName,
    string? ExecutablePath);

public sealed record ProcessNode(
    int ProcessId,
    int ParentProcessId,
    string ProcessName,
    string? ExecutablePath);

public sealed record ProcessActivity(
    TimeSpan SampleDuration,
    double CpuPercent,
    long PrivateMemoryBytes,
    int ThreadCount,
    int HandleCount,
    ulong DiskReadBytesPerSecond,
    ulong DiskWriteBytesPerSecond);

public sealed record NetworkConnection(
    int ProcessId,
    string RemoteAddress,
    int RemotePort,
    string State);

public sealed record SleepBlocker(string Category, string Detail, bool MatchesTarget);

public sealed record DiagnosisEvidence(string Signal, string Value, string Detail);

public sealed record DiagnosticInput(
    TargetIdentity Target,
    IReadOnlyList<ProcessNode> ProcessTree,
    ProcessActivity Activity,
    IReadOnlyList<NetworkConnection> NetworkConnections,
    IReadOnlyList<SleepBlocker> SleepBlockers,
    IReadOnlyList<string> Warnings);

public sealed record DiagnosisReport(
    DateTimeOffset CreatedAt,
    TargetIdentity Target,
    string Summary,
    DiagnosisConfidence Confidence,
    IReadOnlyList<DiagnosisEvidence> Evidence,
    IReadOnlyList<string> RawDetails)
{
    public static DiagnosisReport Error(string summary, string detail)
    {
        var target = new TargetIdentity("App Stethoscope", 0, "AppStethoscope", null);
        return new DiagnosisReport(
            DateTimeOffset.Now,
            target,
            summary,
            DiagnosisConfidence.Low,
            [new DiagnosisEvidence("Error", "Diagnostics unavailable", detail)],
            [detail]);
    }

    public string ToMarkdown()
    {
        var builder = new StringBuilder();
        builder.AppendLine("# App Stethoscope report");
        builder.AppendLine(CultureInfo.InvariantCulture, $"- Created: {CreatedAt:O}");
        builder.AppendLine(CultureInfo.InvariantCulture, $"- Target: {Target.ProcessName} (PID {Target.ProcessId})");
        builder.AppendLine(CultureInfo.InvariantCulture, $"- Window: {Target.WindowTitle}");
        builder.AppendLine(CultureInfo.InvariantCulture, $"- Confidence: {Confidence}");
        builder.AppendLine();
        builder.AppendLine(Summary);
        builder.AppendLine();
        builder.AppendLine("| Signal | Value | Detail |");
        builder.AppendLine("| --- | --- | --- |");

        foreach (var item in Evidence)
        {
            builder.AppendLine(CultureInfo.InvariantCulture, $"| {Escape(item.Signal)} | {Escape(item.Value)} | {Escape(item.Detail)} |");
        }

        if (RawDetails.Count > 0)
        {
            builder.AppendLine();
            builder.AppendLine("## Raw details");
            foreach (var detail in RawDetails)
            {
                builder.AppendLine(CultureInfo.InvariantCulture, $"- {detail}");
            }
        }

        return builder.ToString();
    }

    private static string Escape(string value) => value.Replace("|", "\\|", StringComparison.Ordinal);
}
