using System.Diagnostics;
using System.IO;
using AppStethoscope.Core;

namespace AppStethoscope.Diagnostics;

internal sealed class SleepBlockerDetector
{
    public IReadOnlyList<SleepBlocker> GetSleepBlockers(string processName, ICollection<string> warnings)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "powercfg.exe",
                Arguments = "/requests",
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            });

            if (process is null)
            {
                warnings.Add("powercfg.exe did not start, so sleep blockers are unavailable.");
                return [];
            }

            var output = process.StandardOutput.ReadToEnd();
            var error = process.StandardError.ReadToEnd();
            process.WaitForExit(1500);

            if (process.ExitCode != 0)
            {
                warnings.Add($"powercfg.exe returned {process.ExitCode}: {error.Trim()}");
                return [];
            }

            return Parse(output, processName);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            warnings.Add($"Sleep-blocker collection failed: {ex.Message}");
            return [];
        }
    }

    private static IReadOnlyList<SleepBlocker> Parse(string output, string processName)
    {
        var blockers = new List<SleepBlocker>();
        var category = "Unknown";
        var normalizedProcessName = Path.GetFileNameWithoutExtension(processName);

        foreach (var line in output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (line.EndsWith(":", StringComparison.Ordinal))
            {
                category = line.TrimEnd(':');
                continue;
            }

            if (line.Equals("None.", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var matchesTarget = line.Contains(normalizedProcessName, StringComparison.OrdinalIgnoreCase);
            blockers.Add(new SleepBlocker(category, line, matchesTarget));
        }

        return blockers;
    }
}
