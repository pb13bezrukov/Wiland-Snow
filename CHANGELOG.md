# Release notes

## 6.3.0 · English interface

- Translated the app, tray shortcuts, accessibility labels, and error messages into English.
- Kept the original settings format so existing preferences carry over.
- Updated the GitHub preview to 25 frames per second.

## 6.2.2 · Window edges

Snow now settles on maximized windows, near the top edge of the display, and on standard windows with empty titles. A light dusting appears within seconds even at the slowest setting.

Quit the previous version from the tray before replacing Wiland.exe. Keep it in the same folder to preserve your settings.

Tests covered seven window states, pause and resume, falling snow, settings recovery, and the snowplow. Microsoft Defender reported no threats in the tested executable. The file is unsigned.

SHA-256 · `784e34ea512a99ad45615974fc5ff5250a53b08b4db25f45cad511f54f206b5c`

## 6.2.1 · Portable settings

- A temporary pause no longer persists after an interrupted session.
- New installs save preferences beside the executable. Older installs keep their existing settings folder.
- Builds no longer depend on a developer's local folder structure.
- Test failures return a nonzero exit code.

Source code for review. The original `Wiland-Snow-Windows-x64.zip` was withdrawn after Microsoft Defender reported `Trojan:Script/Ulthar.A!ml`. The cause has not been confirmed. Do not run that archive or restore it from quarantine.

[Source archive](https://github.com/pb13bezrukov/Wiland-Snow/archive/a3d8d0f925902e204504511f4f3a348b65c680de.zip) · SHA-256 `5010a03aac9c67859d894c3fb1a1fa0e08f5ddaef5929c7cbcfc1e190848125e`
