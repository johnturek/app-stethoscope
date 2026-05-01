using System.Diagnostics;
using AppStethoscope.Core;
using AppStethoscope.Native;

namespace AppStethoscope.Diagnostics;

internal sealed class ProcessSampler
{
    public async Task<ProcessActivity> SampleAsync(IEnumerable<int> processIds, TimeSpan duration, ICollection<string> warnings, CancellationToken cancellationToken)
    {
        var ids = processIds.Distinct().ToArray();
        var first = Capture(ids);
        var started = Stopwatch.StartNew();
        await Task.Delay(duration, cancellationToken);
        started.Stop();
        var second = Capture(ids);

        var cpuDelta = second.TotalProcessorTime - first.TotalProcessorTime;
        var elapsedSeconds = Math.Max(0.001, started.Elapsed.TotalSeconds);
        var cpuPercent = cpuDelta.TotalSeconds / elapsedSeconds / Environment.ProcessorCount * 100;
        var readBytes = Delta(first.ReadBytes, second.ReadBytes);
        var writeBytes = Delta(first.WriteBytes, second.WriteBytes);

        if (first.InaccessibleProcessCount > 0 || second.InaccessibleProcessCount > 0)
        {
            warnings.Add("Some process metrics were inaccessible, usually because the process exited or requires elevated rights.");
        }

        return new ProcessActivity(
            started.Elapsed,
            Math.Clamp(cpuPercent, 0, 100 * Environment.ProcessorCount),
            second.PrivateMemoryBytes,
            second.ThreadCount,
            second.HandleCount,
            (ulong)(readBytes / elapsedSeconds),
            (ulong)(writeBytes / elapsedSeconds));
    }

    private static Sample Capture(IEnumerable<int> processIds)
    {
        var totalProcessorTime = TimeSpan.Zero;
        long privateMemoryBytes = 0;
        var threadCount = 0;
        var handleCount = 0;
        ulong readBytes = 0;
        ulong writeBytes = 0;
        var inaccessible = 0;

        foreach (var processId in processIds)
        {
            try
            {
                using var process = Process.GetProcessById(processId);
                totalProcessorTime += process.TotalProcessorTime;
                privateMemoryBytes += Math.Max(0, process.PrivateMemorySize64);
                threadCount += process.Threads.Count;
                handleCount += process.HandleCount;

                if (NativeMethods.GetProcessIoCounters(process.Handle, out var counters))
                {
                    readBytes += counters.ReadTransferCount;
                    writeBytes += counters.WriteTransferCount;
                }
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                inaccessible++;
            }
        }

        return new Sample(totalProcessorTime, privateMemoryBytes, threadCount, handleCount, readBytes, writeBytes, inaccessible);
    }

    private static ulong Delta(ulong first, ulong second) => second >= first ? second - first : 0;

    private sealed record Sample(
        TimeSpan TotalProcessorTime,
        long PrivateMemoryBytes,
        int ThreadCount,
        int HandleCount,
        ulong ReadBytes,
        ulong WriteBytes,
        int InaccessibleProcessCount);
}
