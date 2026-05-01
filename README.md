# App Stethoscope

Press a key and hear what your Windows app is doing.

App Stethoscope is a tiny Windows 11 utility that explains the foreground app's CPU, memory, disk, network, child-process, and sleep-blocking behavior in plain English.

## MVP behavior

1. Focus any Windows app.
2. Press `Ctrl+Shift+Space`.
3. App Stethoscope samples the app and its child processes.
4. A small overlay explains what it saw and shows the evidence.
5. Click **Copy** to copy a markdown diagnostic report.

The app lives in the Windows tray. Right-click the tray icon for **About App Stethoscope**, **Hide overlay**, and **Exit**. The overlay is hidden by default and only appears after the keyboard shortcut.

## Design goals

- No third-party runtime libraries or NuGet packages.
- Local-first: no telemetry, accounts, cloud service, or upload path.
- Native Windows APIs and standard Windows tools only.
- Small enough to understand quickly.
- Delightful enough to demo in under a minute.

## Current signals

- Foreground window and owning process.
- Process tree via the Windows Tool Help API.
- CPU and memory via `System.Diagnostics.Process`.
- Disk read/write approximation via `GetProcessIoCounters`.
- TCP connections via standard Windows `netstat.exe`.
- Sleep blockers via standard Windows `powercfg.exe /requests`.
- Tray icon and right-click menu via built-in Windows Forms `NotifyIcon`.

## Requirements

- Windows 11.
- .NET 10 SDK for development.

The app has no third-party package dependencies. A release can be published as a self-contained Windows executable so end users do not need to install the .NET runtime separately.

## Build

```powershell
dotnet build
```

## Download a GitHub build

Open the repository's **Actions** tab, choose the latest **Windows Build** run, and download the `AppStethoscope-win-x64` artifact. The artifact contains a self-contained Windows 11 build.

## Run

```powershell
dotnet run --project .\src\AppStethoscope\AppStethoscope.csproj
```

## Run core tests

```powershell
dotnet run --project .\tests\AppStethoscope.Tests\AppStethoscope.Tests.csproj
```

## Publish a self-contained Windows build

```powershell
dotnet publish .\src\AppStethoscope\AppStethoscope.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

## Privacy

App Stethoscope samples local process metrics only when you press the hotkey. It does not inspect window contents, record the screen, collect keystrokes, send telemetry, or upload diagnostics.

## Tiny Tool Town pitch

**App Stethoscope**: press `Ctrl+Shift+Space` and Windows tells you what the active app is really doing.
