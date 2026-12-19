<p align="center">
  <img src="./assets/snow.gif" width="848" alt="Snow slides off a moving calendar window as a tiny snowplow clears the edge.">
</p>

<p align="center"><b>Windows 10 &amp; 11 · x64</b>　 ❄　 .NET Framework 4.8　 ❄　 Version 6.3.0</p>

<p align="center">
  <a href="https://github.com/pb13bezrukov/Wiland-Snow/releases/download/v6.3.0/Wiland.exe"><img src="./assets/download.svg" width="350" alt="Download Wiland.exe for Windows x64"></a>
</p>

<p align="center"><a href="https://github.com/pb13bezrukov/Wiland-Snow/releases/tag/v6.3.0">Release notes</a>　·　<a href="https://github.com/pb13bezrukov/Wiland-Snow/releases/download/v6.3.0/SHA256SUMS.txt">SHA-256</a>　·　<a href="https://github.com/pb13bezrukov/Wiland-Snow/archive/refs/tags/v6.3.0.zip">Source code</a>　·　<a href="https://github.com/pb13bezrukov/Wiland-Snow/issues/new">Report a bug</a></p>

## Snow that follows your windows

Snow gathers on window edges and tumbles onto the windows below when you move or close one. Sweep it away with your cursor, or let a tiny snowplow do the work.

### Get started

1. [Download Wiland.exe](https://github.com/pb13bezrukov/Wiland-Snow/releases/download/v6.3.0/Wiland.exe) to a folder where you can save files. No installer is needed.
2. Run it and click the snowflake in the system tray. If the icon is hidden, open the tray overflow or launch Wiland again.
3. Choose **Snow & effects** to adjust the snowfall. Use **Preferences** for startup, power saving, and full-screen behavior.

Updating an older copy? Quit Wiland from the tray first. Replace the executable in the same folder to keep your preferences.

| Control | What it does |
| --- | --- |
| Snowfall, fall speed, flake size | Switch from light snow to a blizzard and adjust how fast the flakes fall. |
| On windows, screen bottom | Control the two places where snow collects independently. |
| Snowman, snowplow | Add a waving snowman and a snowplow to window edges. |
| Sweep with cursor, clear snow | Brush away a small patch or clear all buildup at once. |
| Power saver | Reduce the frame rate to save power. |
| Pause in full screen | Pause the effect during full-screen games and videos. |

Right-click the tray icon for a **15-minute pause** or to resume early. **Esc** hides the menu. **Quit Wiland** stops the app. Startup is off by default.

Wiland uses the primary display. On maximized windows snow forms a thin rim inside the top edge. Some custom window frames may behave differently.

## Files and verification

Settings are stored in `SnowData/settings.json` next to the executable. Older installations may use `../SnowData/settings.json`. To uninstall, turn off **Start with Windows**, quit Wiland, and remove your local copy.

The executable is unsigned. Microsoft Defender reported no threats when this release was tested. If your security software blocks a download, do not launch it.

> [!IMPORTANT]
> The original `Wiland-Snow-Windows-x64.zip` was withdrawn after Microsoft Defender reported `Trojan:Script/Ulthar.A!ml`. The cause has not been confirmed. Do not run that archive or restore it from quarantine.

<details>
<summary><b>Build and test on Windows</b></summary>

Use PowerShell on an interactive Windows x64 desktop with .NET Framework 4.8. No third-party packages are required.

```powershell
.\app\build.ps1
.\app\build.ps1 -Test -Benchmark
```

The first command produces `app/release/Wiland.exe`. The second runs the window, settings, and animation checks and measures frame pacing. Test windows appear briefly. Logs and menu snapshots are written to `app/SnowTest`.

[Snow rendering](app/Snow.cs) · [Physics](app/Physics.cs) · [Frame pacing](app/Pacing.cs) · [Controls](app/Panel.cs) · [Startup](app/Startup.cs) · [Tests](app/Tests.cs) · [Changelog](CHANGELOG.md)

</details>
