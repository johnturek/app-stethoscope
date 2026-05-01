using AppStethoscope.Core;

var tests = new (string Name, Func<bool> Test)[]
{
    ("High CPU developer tooling summary", HighCpuDeveloperToolingSummary),
    ("Calm app summary", CalmAppSummary),
    ("Byte formatting", ByteFormatting)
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
