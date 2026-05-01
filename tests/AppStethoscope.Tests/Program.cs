using AppStethoscope.Core;

var tests = new (string Name, Func<bool> Test)[]
{
    ("High CPU developer tooling summary", HighCpuDeveloperToolingSummary),
    ("High CPU without developer tooling summary", HighCpuNoDeveloperToolingSummary),
    ("Disk heavy summary", DiskHeavySummary),
    ("Network active summary", NetworkActiveSummary),
    ("Sleep blocker summary", SleepBlockerSummary),
    ("Child processes calm summary", ChildProcessesCalmSummary),
    ("Calm app summary", CalmAppSummary),
    ("Byte formatting", ByteFormatting),
    ("Byte formatting zero bytes", ByteFormattingZeroBytes),
    ("Byte formatting KB", ByteFormattingKilobytes),
    ("Byte formatting KB decimal", ByteFormattingKilobytesDecimal),
    ("Byte formatting GB", ByteFormattingGigabytes),
    ("Byte formatting GB decimal", ByteFormattingGigabytesDecimal),
    ("Byte formatting TB", ByteFormattingTerabytes),
    ("Byte formatting TB decimal", ByteFormattingTerabytesDecimal),
    ("Medium confidence with warnings", MediumConfidenceWithWarnings),
    ("Error report factory", ErrorReportFactory),
    ("Markdown contains table header", MarkdownContainsTableHeader),
    ("Markdown escapes pipe characters", MarkdownEscapesPipeCharacters),
};

var failed = 0;
foreach (var (name, test) in tests)
{
    try
    {
        if (test())
        {
            Console.WriteLine($"PASS {name}");
        }
        else
        {
            Console.Error.WriteLine($"FAIL {name}");
            failed++;
        }
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"FAIL {name}: {ex}");
        failed++;
    }
}

return failed == 0 ? 0 : 1;

static bool HighCpuDeveloperToolingSummary()
{
    var report = ExplanationEngine.CreateReport(new DiagnosticInput(
        new TargetIdentity("Visual Studio Code", 100, "Code", @"C:\Users\me\AppData\Local\Programs\Microsoft VS Code\Code.exe"),
        [
            new ProcessNode(100, 1, "Code.exe", null),
            new ProcessNode(101, 100, "node.exe", null)
        ],
        new ProcessActivity(TimeSpan.FromSeconds(2), 55, 900_000_000, 48, 1200, 1200, 1000),
        [],
        [],
        []));

    return report.Summary.Contains("developer tooling", StringComparison.OrdinalIgnoreCase)
        && report.Confidence == DiagnosisConfidence.High
        && report.Evidence.Count >= 5;
}

static bool CalmAppSummary()
{
    var report = ExplanationEngine.CreateReport(new DiagnosticInput(
        new TargetIdentity("Notepad", 200, "notepad", @"C:\Windows\notepad.exe"),
        [new ProcessNode(200, 1, "notepad.exe", null)],
        new ProcessActivity(TimeSpan.FromSeconds(2), 0.1, 30_000_000, 4, 90, 0, 0),
        [],
        [],
        []));

    return report.Summary.Contains("looks calm", StringComparison.OrdinalIgnoreCase);
}

static bool ByteFormatting() => ExplanationEngine.FormatBytes(1_048_576) == "1.0 MB";

static bool HighCpuNoDeveloperToolingSummary()
{
    var report = ExplanationEngine.CreateReport(new DiagnosticInput(
        new TargetIdentity("Paint", 300, "mspaint", @"C:\Windows\system32\mspaint.exe"),
        [new ProcessNode(300, 1, "mspaint.exe", null)],
        new ProcessActivity(TimeSpan.FromSeconds(2), 60, 200_000_000, 12, 300, 0, 0),
        [],
        [],
        []));

    return report.Summary.Contains("CPU-bound", StringComparison.OrdinalIgnoreCase);
}

static bool DiskHeavySummary()
{
    const ulong fiveMb = 5 * 1024 * 1024;
    var report = ExplanationEngine.CreateReport(new DiagnosticInput(
        new TargetIdentity("OneDrive", 400, "OneDrive", @"C:\Users\me\AppData\Local\Microsoft\OneDrive\OneDrive.exe"),
        [new ProcessNode(400, 1, "OneDrive.exe", null)],
        new ProcessActivity(TimeSpan.FromSeconds(2), 5, 150_000_000, 20, 400, fiveMb + 1, 0),
        [],
        [],
        []));

    return report.Summary.Contains("disk", StringComparison.OrdinalIgnoreCase);
}

static bool NetworkActiveSummary()
{
    var connections = new NetworkConnection[]
    {
        new(500, "93.184.216.34", 443, "ESTABLISHED"),
        new(500, "13.107.42.14", 443, "ESTABLISHED"),
        new(500, "20.42.65.90", 443, "ESTABLISHED"),
        new(500, "52.114.132.73", 443, "ESTABLISHED"),
    };

    var report = ExplanationEngine.CreateReport(new DiagnosticInput(
        new TargetIdentity("Teams", 500, "ms-teams", @"C:\Program Files\WindowsApps\ms-teams.exe"),
        [new ProcessNode(500, 1, "ms-teams.exe", null)],
        new ProcessActivity(TimeSpan.FromSeconds(2), 2, 400_000_000, 80, 2000, 0, 0),
        connections,
        [],
        []));

    return report.Summary.Contains("network", StringComparison.OrdinalIgnoreCase);
}

static bool SleepBlockerSummary()
{
    var blockers = new SleepBlocker[]
    {
        new("EXECUTION", "Teams.exe [500]", true),
    };

    var report = ExplanationEngine.CreateReport(new DiagnosticInput(
        new TargetIdentity("Teams", 500, "Teams", @"C:\Program Files\WindowsApps\Teams.exe"),
        [new ProcessNode(500, 1, "Teams.exe", null)],
        new ProcessActivity(TimeSpan.FromSeconds(2), 1, 200_000_000, 30, 500, 0, 0),
        [],
        blockers,
        []));

    return report.Summary.Contains("awake", StringComparison.OrdinalIgnoreCase)
        || report.Summary.Contains("sleep", StringComparison.OrdinalIgnoreCase);
}

static bool ChildProcessesCalmSummary()
{
    var report = ExplanationEngine.CreateReport(new DiagnosticInput(
        new TargetIdentity("Slack", 600, "slack", @"C:\Users\me\AppData\Local\slack\slack.exe"),
        [
            new ProcessNode(600, 1, "slack.exe", null),
            new ProcessNode(601, 600, "slack.exe", null),
        ],
        new ProcessActivity(TimeSpan.FromSeconds(2), 0.5, 250_000_000, 20, 600, 0, 0),
        [],
        [],
        []));

    return report.Summary.Contains("child", StringComparison.OrdinalIgnoreCase);
}

static bool ByteFormattingZeroBytes() => ExplanationEngine.FormatBytes(0) == "0.0 B";

static bool ByteFormattingKilobytes() => ExplanationEngine.FormatBytes(2048) == "2.0 KB";

static bool ByteFormattingKilobytesDecimal() => ExplanationEngine.FormatBytes(2560) == "2.5 KB";

static bool ByteFormattingGigabytes() => ExplanationEngine.FormatBytes(2L * 1024 * 1024 * 1024) == "2.0 GB";

static bool ByteFormattingGigabytesDecimal() => ExplanationEngine.FormatBytes(2L * 1024 * 1024 * 1024 + 512 * 1024 * 1024) == "2.5 GB";

static bool ByteFormattingTerabytes() => ExplanationEngine.FormatBytes(3L * 1024 * 1024 * 1024 * 1024) == "3.0 TB";

static bool ByteFormattingTerabytesDecimal() => ExplanationEngine.FormatBytes(3L * 1024 * 1024 * 1024 * 1024 + 512L * 1024 * 1024 * 1024) == "3.5 TB";

static bool MediumConfidenceWithWarnings()
{
    var report = ExplanationEngine.CreateReport(new DiagnosticInput(
        new TargetIdentity("Notepad", 700, "notepad", @"C:\Windows\notepad.exe"),
        [new ProcessNode(700, 1, "notepad.exe", null)],
        new ProcessActivity(TimeSpan.FromSeconds(2), 0.1, 30_000_000, 4, 90, 0, 0),
        [],
        [],
        ["Could not read disk I/O counters"]));

    return report.Confidence == DiagnosisConfidence.Medium
        && report.Evidence.Any(static e => e.Signal == "Warning");
}

static bool ErrorReportFactory()
{
    var report = DiagnosisReport.Error("Something went wrong", "Access was denied.");

    return report.Confidence == DiagnosisConfidence.Low
        && report.Summary == "Something went wrong"
        && report.Evidence.Count == 1
        && report.Evidence[0].Signal == "Error";
}

static bool MarkdownContainsTableHeader()
{
    var report = ExplanationEngine.CreateReport(new DiagnosticInput(
        new TargetIdentity("Notepad", 800, "notepad", @"C:\Windows\notepad.exe"),
        [new ProcessNode(800, 1, "notepad.exe", null)],
        new ProcessActivity(TimeSpan.FromSeconds(2), 0.1, 30_000_000, 4, 90, 0, 0),
        [],
        [],
        []));

    var md = report.ToMarkdown();
    return md.Contains("| Signal | Value | Detail |", StringComparison.Ordinal)
        && md.Contains("# App Stethoscope report", StringComparison.Ordinal);
}

static bool MarkdownEscapesPipeCharacters()
{
    var report = DiagnosisReport.Error("Summary", "Detail with | pipe");

    var md = report.ToMarkdown();
    return md.Contains(@"Detail with \| pipe", StringComparison.Ordinal)
        && !md.Contains("| Detail with | pipe |", StringComparison.Ordinal);
}
