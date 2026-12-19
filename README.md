# DeskSwitch

A lightweight Windows tray companion that synchronises monitor input switching with Deskflow using DDC/CI. No video or USB interception.

## Prerequisites

- Windows x64 and a DDC/CI-capable monitor.
- [Deskflow](https://github.com/deskflow/deskflow) with file logging and working switching hotkeys.
- [ControlMyMonitor](https://www.nirsoft.net/utils/control_my_monitor.html), downloaded separately.
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) to build.

## Build

Run in PowerShell from the repository directory:

```powershell
powershell -ExecutionPolicy Bypass -File .\Build.ps1
```

Launch `publish\DeskSwitch.exe`. The build is self-contained. Keep the executable in a permanent location before enabling startup.

## Configuration

Stop any previous log watcher. Open Settings from the tray icon.

| Setting | Meaning |
|---|---|
| LogPath | Actual Deskflow log file path |
| MonitorTool | Full path to ControlMyMonitor.exe |
| MonitorId | Monitor identifier accepted by ControlMyMonitor |
| DesktopName / MacBookName | Exact Deskflow screen names |
| DesktopInput / MacBookInput / ConsoleInput | Monitor-specific VCP 60 input values |
| UseBrightnessProfiles | Optional VCP 10 brightness changes |

Defaults are illustrative. Values 15, 17 and 18 correspond to DP, HDMI 1 and HDMI 2 on the original tested monitor; verify yours using ControlMyMonitor. Enable DDC/CI if necessary. Settings are stored in `%LOCALAPPDATA%\DeskSwitch\settings.json`. The example JSON can be copied there while the app is closed.

## Usage and troubleshooting

Switch computers using your configured Deskflow hotkeys. DeskSwitch watches new log entries only; switch once after startup to synchronise. Manual tray display commands do not switch keyboard or mouse focus.

If waiting for a log, verify file logging and its path. If a computer is unknown, check the exact screen name in the log. If switching fails, test ControlMyMonitor manually and verify that Windows can control the monitor while another input is active. Keep physical monitor controls available as a fallback.

## Limitations

Initial Windows/MacBook setup tested successfully by the maintainer; broader hardware compatibility, sleep/wake and disconnect recovery are not yet validated. Polls every 250 ms; handles observed truncation or changed creation time, but rapid same-size log replacement can escape detection. ControlMyMonitor exit status is not proof of physical input change. No automatic retry, audio routing or automatic Mac connection switching. Startup does not start Deskflow. Tray status describes the last requested display, not verified peripheral focus.

## License

MIT. Deskflow and ControlMyMonitor are separate external tools, not bundled here, and retain their own licenses.
