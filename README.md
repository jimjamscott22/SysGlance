# SysGlance

SysGlance shows live CPU and physical RAM usage in a floating Windows desktop widget and a dynamic notification-area icon. It samples locally once a second, without a network connection or stored metric history.

## Run on Windows

SysGlance targets supported Windows 11 x64 releases. Extract `SysGlance-win-x64.zip` and run `SysGlance.exe` from the extracted folder. The portable build needs no installer, administrator rights, or separate .NET runtime. Windows may show a trust warning for the unsigned candidate.

- Move the widget using its title bar, or use **Alt+Space → Move** when the widget is focused. **Always on Top** is on by default and can be changed from the tray menu.
- Closing the widget hides it; monitoring continues. Double-click the tray icon or choose **Show Widget** to restore it. Look in Windows' notification-area overflow if the icon is not pinned. Choose **Exit** from the tray menu to stop the app.
- The tray bars show CPU on the left and RAM on the right, rounded to the nearest 10%. Hover for the same whole-number percentages shown in the widget.
- To remove the app, exit it and delete the extracted folder. To remove saved preferences, delete `%LOCALAPPDATA%\SysGlance\settings.json` after exiting.

### What the readings mean

**CPU** measures the share of time processors were busy, not frequency-adjusted CPU utility, so it can differ from Task Manager. The first percentage appears after two valid readings. CPU is unavailable on hardware with multiple Windows processor groups, including systems with more than 64 logical processors; RAM continues to update.

**RAM** is physical memory in use: total physical memory minus what Windows says is immediately available. It is not committed memory or page-file usage. An em dash means a reading is unavailable or the CPU baseline is warming up, not zero usage.

## Build from source

On Windows with the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), run from the repository root:

```powershell
dotnet build SysGlance.slnx -c Release
dotnet test SysGlance.slnx -c Release --no-build
dotnet run --project src/SysGlance.App -c Release
```

To create the portable candidate (Windows CI also builds this as a downloadable artifact):

```powershell
$zip = Join-Path $PWD 'artifacts/SysGlance-win-x64.zip'
dotnet publish src/SysGlance.App -c Release -r win-x64 --self-contained true -o artifacts/publish/win-x64 "-p:PortableZipPath=$zip"
```

## Before release

Build and unit tests do not exercise the Windows shell. Verify the extracted ZIP on a clean Windows 11 x64 desktop without .NET 10 Desktop Runtime:

- Run as a standard user. Confirm both readings respond to sustained CPU load and a controlled RAM allocation. Compare CPU readings with Performance Monitor's `% Processor Time` rather than expecting an exact Task Manager match.
- Confirm hide/show, pinning, keyboard movement, saved position, second launch, Explorer restart, sleep/resume, sign-out, and tray cleanup on exit. Test Windows high contrast and 100%, 150%, and 200% scaling, including mixed-DPI monitors and moving or disconnecting a display.
- Record the machine and verify the overhead targets in a Release build: after a one-minute warm-up, measure five minutes each with the widget shown and hidden. Target mean CPU below 1% of one logical core, using process CPU time, and median private working set below 75 MiB. Verify GDI/USER handle counts do not steadily grow during a 30-minute run with changing tray values.
