using System.Globalization;

namespace AppStethoscope.Core;

public static class ExplanationEngine
{
    public static DiagnosisReport CreateReport(DiagnosticInput input)
    {
        var evidence = new List<DiagnosisEvidence>
        {
            new("CPU", FormatPercent(input.Activity.CpuPercent), $"Across {input.ProcessTree.Count} process(es) over {input.Activity.SampleDuration.TotalSeconds:N1} seconds."),
            new("Memory", FormatBytes(input.Activity.PrivateMemoryBytes), "Private memory used by the app and its child processes."),
            new("Disk", $"{FormatBytes((long)input.Activity.DiskReadBytesPerSecond)}/s read · {FormatBytes((long)input.Activity.DiskWriteBytesPerSecond)}/s write", "Approximate process I/O sampled through Windows process counters."),
            new("Children", input.ProcessTree.Count <= 1 ? "No child processes" : $"{input.ProcessTree.Count - 1} child process(es)", FormatChildren(input.ProcessTree)),
            new("Network", input.NetworkConnections.Count == 0 ? "No active TCP connections found" : $"{input.NetworkConnections.Count} active TCP connection(s)", FormatNetwork(input.NetworkConnections)),
            new("Sleep", input.SleepBlockers.Any(static blocker => blocker.MatchesTarget) ? "May be blocking sleep" : "No matching sleep blocker found", FormatSleep(input.SleepBlockers))
        };

        foreach (var warning in input.Warnings)
        {
            evidence.Add(new DiagnosisEvidence("Warning", "Partial signal", warning));
        }

        var summary = BuildSummary(input);
        var confidence = input.Warnings.Count == 0 ? DiagnosisConfidence.High : DiagnosisConfidence.Medium;

        return new DiagnosisReport(
            DateTimeOffset.Now,
            input.Target,
            summary,
            confidence,
            evidence,
            BuildRawDetails(input));
    }

    public static string FormatBytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        var value = Math.Max(0, bytes);
        var unit = 0;
        double display = value;

        while (display >= 1024 && unit < units.Length - 1)
        {
            display /= 1024;
            unit++;
        }

        return string.Create(CultureInfo.InvariantCulture, $"{display:N1} {units[unit]}");
    }

    private static string BuildSummary(DiagnosticInput input)
    {
        var activity = input.Activity;
        var hasChildTools = input.ProcessTree.Skip(1).Any(static node => IsDeveloperTool(node.ProcessName));
        var hasSleepBlocker = input.SleepBlockers.Any(static blocker => blocker.MatchesTarget);

        if (activity.CpuPercent >= 35 && hasChildTools)
        {
            return $"{input.Target.ProcessName} is busy running developer tooling. Its child processes are using significant CPU, which often means builds, indexing, tests, package restore, or language services are active.";
        }

        if (activity.CpuPercent >= 35)
        {
            return $"{input.Target.ProcessName} is CPU-bound right now. It is spending a noticeable amount of processor time inside the app or its child processes.";
        }

        if (activity.DiskReadBytesPerSecond + activity.DiskWriteBytesPerSecond >= 5 * 1024 * 1024)
        {
            return $"{input.Target.ProcessName} is disk-heavy right now. It appears to be reading or writing enough data to explain sluggishness.";
        }

        if (input.NetworkConnections.Count >= 4)
        {
            return $"{input.Target.ProcessName} is network-active. It has several live TCP connections, so it may be syncing, downloading, uploading, or waiting on remote services.";
        }

        if (hasSleepBlocker)
        {
            return $"{input.Target.ProcessName} may be keeping the PC awake. Windows reports a sleep request that appears related to this app.";
        }

        if (input.ProcessTree.Count > 1)
        {
            return $"{input.Target.ProcessName} is mostly calm, but it has child processes attached. If the app feels busy, the work may be happening in those helpers.";
        }

        return $"{input.Target.ProcessName} looks calm right now. App Stethoscope did not see major CPU, disk, network, child-process, or sleep-blocking activity during the sample.";
    }

    private static string FormatPercent(double percent) => string.Create(CultureInfo.InvariantCulture, $"{percent:N1}%");

    private static string FormatChildren(IReadOnlyList<ProcessNode> processTree)
    {
        var children = processTree.Skip(1).Take(6).Select(static process => $"{process.ProcessName} ({process.ProcessId})").ToArray();
        return children.Length == 0 ? "Only the foreground process was sampled." : string.Join(", ", children);
    }

    private static string FormatNetwork(IReadOnlyList<NetworkConnection> connections)
    {
        if (connections.Count == 0)
        {
            return "No matching netstat rows were observed for the process tree.";
        }

        return string.Join(", ", connections.Take(5).Select(static connection => $"{connection.RemoteAddress}:{connection.RemotePort} {connection.State}"));
    }

    private static string FormatSleep(IReadOnlyList<SleepBlocker> blockers)
    {
        if (blockers.Count == 0)
        {
            return "powercfg did not report active blockers for this process name.";
        }

        return string.Join("; ", blockers.Take(4).Select(static blocker => $"{blocker.Category}: {blocker.Detail}"));
    }

    private static IReadOnlyList<string> BuildRawDetails(DiagnosticInput input)
    {
        var details = new List<string>
        {
            string.Create(CultureInfo.InvariantCulture, $"Executable: {input.Target.ExecutablePath ?? "unknown"}"),
            string.Create(CultureInfo.InvariantCulture, $"CPU: {input.Activity.CpuPercent:N1}%"),
            string.Create(CultureInfo.InvariantCulture, $"Private memory: {input.Activity.PrivateMemoryBytes} bytes"),
            string.Create(CultureInfo.InvariantCulture, $"Threads: {input.Activity.ThreadCount}"),
            string.Create(CultureInfo.InvariantCulture, $"Handles: {input.Activity.HandleCount}"),
            string.Create(CultureInfo.InvariantCulture, $"Disk read/sec: {input.Activity.DiskReadBytesPerSecond}"),
            string.Create(CultureInfo.InvariantCulture, $"Disk write/sec: {input.Activity.DiskWriteBytesPerSecond}")
        };

        details.AddRange(input.ProcessTree.Select(static process => $"Process: {process.ProcessName} PID={process.ProcessId} PPID={process.ParentProcessId}"));
        details.AddRange(input.NetworkConnections.Select(static connection => $"TCP: PID={connection.ProcessId} {connection.RemoteAddress}:{connection.RemotePort} {connection.State}"));
        details.AddRange(input.SleepBlockers.Select(static blocker => $"Sleep: {blocker.Category} {blocker.Detail}"));
        details.AddRange(input.Warnings.Select(static warning => $"Warning: {warning}"));
        return details;
    }

    private static bool IsDeveloperTool(string processName)
    {
        var normalized = Path.GetFileNameWithoutExtension(processName).ToLowerInvariant();
        return normalized is "node" or "npm" or "pnpm" or "yarn" or "dotnet" or "msbuild" or "git" or "rg" or "python" or "cargo" or "go";
    }
}
