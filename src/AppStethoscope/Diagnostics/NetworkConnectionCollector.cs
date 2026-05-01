using System.Diagnostics;
using AppStethoscope.Core;

namespace AppStethoscope.Diagnostics;

internal sealed class NetworkConnectionCollector
{
    public IReadOnlyList<NetworkConnection> GetConnections(IReadOnlySet<int> processIds, ICollection<string> warnings)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "netstat.exe",
                Arguments = "-ano -p tcp",
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            });

            if (process is null)
            {
                warnings.Add("netstat.exe did not start, so network connections are unavailable.");
                return [];
            }

            var output = process.StandardOutput.ReadToEnd();
            var error = process.StandardError.ReadToEnd();
            process.WaitForExit(1500);

            if (process.ExitCode != 0)
            {
                warnings.Add($"netstat.exe returned {process.ExitCode}: {error.Trim()}");
                return [];
            }

            return Parse(output, processIds);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            warnings.Add($"Network collection failed: {ex.Message}");
            return [];
        }
    }

    private static IReadOnlyList<NetworkConnection> Parse(string output, IReadOnlySet<int> processIds)
    {
        var connections = new List<NetworkConnection>();

        foreach (var line in output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!line.StartsWith("TCP", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length < 5 || !int.TryParse(parts[^1], out var processId) || !processIds.Contains(processId))
            {
                continue;
            }

            var remote = parts[2];
            var state = parts.Length >= 5 ? parts[3] : "Unknown";
            var (address, port) = SplitEndpoint(remote);
            connections.Add(new NetworkConnection(processId, address, port, state));
        }

        return connections;
    }

    private static (string Address, int Port) SplitEndpoint(string endpoint)
    {
        var separator = endpoint.LastIndexOf(':');
        if (separator < 0)
        {
            return (endpoint, 0);
        }

        var address = endpoint[..separator].Trim('[', ']');
        return int.TryParse(endpoint[(separator + 1)..], out var port) ? (address, port) : (address, 0);
    }
}
