using System.Diagnostics;
using System.Runtime.InteropServices;
using AppStethoscope.Core;
using AppStethoscope.Native;

namespace AppStethoscope.Diagnostics;

internal sealed class ProcessTreeProvider
{
    private const uint Th32csSnapprocess = 0x00000002;
    private static readonly nint InvalidHandleValue = new(-1);

    public IReadOnlyList<ProcessNode> GetProcessTree(int rootProcessId, ICollection<string> warnings)
    {
        var allProcesses = SnapshotProcesses(warnings);
        var byParent = allProcesses.GroupBy(static process => process.ParentProcessId).ToDictionary(static group => group.Key, static group => group.ToArray());
        var result = new List<ProcessNode>();
        var seen = new HashSet<int>();
        var queue = new Queue<ProcessNode>();

        if (allProcesses.FirstOrDefault(process => process.ProcessId == rootProcessId) is { } root)
        {
            queue.Enqueue(root);
        }
        else
        {
            queue.Enqueue(CreateFallbackNode(rootProcessId));
            warnings.Add("The root process exited before process-tree sampling completed.");
        }

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (!seen.Add(current.ProcessId))
            {
                continue;
            }

            result.Add(current);

            if (byParent.TryGetValue(current.ProcessId, out var children))
            {
                foreach (var child in children)
                {
                    queue.Enqueue(child);
                }
            }
        }

        return result;
    }

    private static IReadOnlyList<ProcessNode> SnapshotProcesses(ICollection<string> warnings)
    {
        var snapshot = NativeMethods.CreateToolhelp32Snapshot(Th32csSnapprocess, 0);
        if (snapshot == InvalidHandleValue)
        {
            warnings.Add("Windows process snapshot failed; only the foreground process may be sampled.");
            return [];
        }

        try
        {
            var entry = new ProcessEntry32 { dwSize = (uint)Marshal.SizeOf<ProcessEntry32>() };
            var processes = new List<ProcessNode>();

            if (!NativeMethods.Process32First(snapshot, ref entry))
            {
                warnings.Add("Windows returned an empty process snapshot.");
                return processes;
            }

            do
            {
                var processId = unchecked((int)entry.th32ProcessID);
                processes.Add(new ProcessNode(
                    processId,
                    unchecked((int)entry.th32ParentProcessID),
                    entry.szExeFile,
                    TryGetExecutablePath(processId)));
            }
            while (NativeMethods.Process32Next(snapshot, ref entry));

            return processes;
        }
        finally
        {
            NativeMethods.CloseHandle(snapshot);
        }
    }

    private static ProcessNode CreateFallbackNode(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return new ProcessNode(processId, 0, process.ProcessName, TryGetExecutablePath(processId));
        }
        catch (ArgumentException)
        {
            return new ProcessNode(processId, 0, "exited process", null);
        }
    }

    private static string? TryGetExecutablePath(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return process.MainModule?.FileName;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }
}
