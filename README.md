# PeripheralBattery

A compact, transparent Windows taskbar indicator for wireless mouse and headset batteries.
Two vector icons with percentages underneath, no main window, no browser engine, no account,
and no telemetry. The indicator is 76 × 42 pixels at 100% display scaling.

## Download and run / Скачать и запустить

Download **PeripheralBattery-1.0.4-windows-x64.zip** from this repository's Releases,
extract the **entire archive** to a permanent folder, then run `PeripheralBattery.exe`.
Do not run it from inside the ZIP or copy only the EXE. Python and HeadsetControl are included;
friends do not need to install Python, vendor software, or an extra runtime.

Windows 10/11 x64 with the system .NET Framework 4.x is required. The taskbar overlay has
been checked on Windows 11 25H2. Other taskbar layouts and Windows 10 are not hardware-tested.
The release is unsigned: verify the SHA256 checksum and source before choosing to run it.

Normal launch hands the GUI to an on-demand Windows Task Scheduler task for the current
interactive user, then the initial launcher exits. This keeps the GUI outside a terminal
or Codex process tree. The task uses normal user privileges, stores no password, has no
schedule or logon trigger and imposes no runtime limit. Closing Codex is not an exit command
for the indicator. The existing optional HKCU autorun setting remains the only logon trigger.
The per-user task name is `PeripheralBattery.<hashed-user-id>`. After disabling autorun and
exiting the indicator, this on-demand task may be removed from Windows Task Scheduler when
uninstalling. Removing it does not remove app files. The `--independent` argument is reserved
for the task's action; `--preview` is a direct development-only launch.

Left-click the taskbar indicator to open a compact black-and-gray headset flyout.
It shows a stylized vector headphone illustration, the real selected headset's charge,
a battery bar and a small mouse card. It fades/slides in and the illustration gently
floats while the panel is visible. Click outside, press Escape, click the close button
or click the indicator again to dismiss it. Its settings button opens the context menu.
The drawing is generic headphone artwork, not an exact model-specific product image.
Unknown/stale charge remains unknown, rather than showing a demonstration value.

Right-click opens the context menu, which uses a dark rounded panel with live device cards, vector icons,
grouped settings and switches. Device selection and taskbar positioning use matching
submenus. The context menu has no animation or extra processes. The headset flyout's
animation timer and cached bitmap/fonts are stopped and disposed on close; it adds no
hidden animation loop. When Windows menu animations are disabled, the flyout disables
its motion effects and only refreshes its displayed data once per second. Battery
hardware polling stays unchanged. Development --preview mode also exposes the flyout
in window inventories for visual QA; normal use gives it no taskbar button.

**По-русски:** распакуйте весь ZIP в постоянную папку и запустите `PeripheralBattery.exe`.
Правая кнопка на иконке открывает меню. В пунктах «Мышь» и «Наушники» можно выбрать
устройство или оставить автоматический выбор. Наведение показывает все обнаруженные
устройства. Автозапуск включается и отключается через меню; у друзей по умолчанию он выключен.
Выход завершает индикатор и его дочерние процессы. Если вы включили автозапуск, сначала
отключите его через меню, прежде чем переносить или удалять папку.

## Compatibility

There is no universal battery command for USB receivers. This release combines:

- 75 allowlisted HaloBattery provider modules: Logitech HID++ (Unifying, Bolt, LIGHTSPEED),
  Razer, Pulsar/VXE/ATK, Lamzu, WLmouse, Mchose, Ajazz, Asus, Corsair, HyperX, SteelSeries,
  Sony, Jabra and others. The provider code and its MIT notice are included.
- HeadsetControl 4.3.0, invoked with **only** `-b -o json`, for additional USB headset models.
- Native Windows Bluetooth battery and connection state, grouped by physical device and
  classified by Bluetooth device class/appearance, without a fixed list of brand names.
- Standard HID Battery Strength / State of Charge feature reports when a device exposes them.
- Native passive battery reports for the Xenta/Attack Shark `1D57` mouse family.
- A dedicated, audio-gated reader for the Logitech G435 `046D:0ACB` receiver.

**A supported brand is not a promise that every model, firmware or receiver revision works.**
Only the connected `1D57:FA60` mouse has been confirmed to deliver live battery data here.
Its `0x10` model frame reports 10-percent steps, which are scaled and displayed with `≈`;
the `0x55` X11 frame reports direct percentages. The native reader owns these passive
receivers exclusively, so they are not also probed by another provider.
The G435 `046D:0ACB` battery read was also verified on hardware: 3723 mV was returned and
mapped to approximately 39%. Audio enumeration and silence detection were checked live.
Other hardware requires community verification.
See [SUPPORT.md](SUPPORT.md) for provider coverage and the exact upstream versions.

`—` means no fresh, usable reading; it never means 0%. `≈` marks a coarse or estimated value.
Sleeping, offline, invalid and charging-only placeholder readings are not displayed as a
fresh exact percentage. When multiple devices are connected, choose the desired one in the menu.

## Low resource use

The C# / Win32 overlay stays running. Its UI and G435 quiet checks run on a two-second timer;
full discovery runs once a minute. The broad compatibility reader is a short-lived hidden
process, launched once a minute, with a 30-second deadline and no overlapping copies.
HeadsetControl also runs briefly and invisibly, with a 10-second deadline. The app's main
process therefore has no persistent Python or HeadsetControl process beside it.

G435 is special: reading the old `0ACB` receiver temporarily stops its own audio. The native
reader checks playback and microphone activity twice, waits for at least four seconds of
stable silence, and then tries every two seconds while silent. A failed USB read backs off
for one minute. Sound can begin after the check, so this is best-effort protection, not an
audio lock. The frequent G435 reader can be disabled in the menu. Other devices refresh once
a minute to keep USB traffic and process startup costs low.

The overlay hides for fullscreen applications and an auto-hidden taskbar. It follows DPI,
and its horizontal position can be adjusted from the menu. It does not reserve taskbar space:
many pinned buttons can overlap the indicator. This release targets a horizontal main taskbar.

Settings and local diagnostics live in `%LOCALAPPDATA%\PeripheralBattery`. The portable ZIP
contains no personal settings, device serial numbers, logs, credentials, or automatic startup
changes. Device identity keys in the UI state are hashed. Diagnostics are opened only locally;
the app does not upload them and contains no updater or network client of its own.

## Build and test

```powershell
powershell -NoProfile -File scripts\build.ps1
powershell -NoProfile -File scripts\test.ps1
powershell -NoProfile -File scripts\package.ps1
```

The C# compiler is the system .NET Framework compiler. Tests additionally need Python 3.13+
on the build machine. `package.ps1` downloads dependencies from the pinned URLs in
`dependencies.lock.json`, checks every SHA256, includes their licenses and the exact
HeadsetControl source archive, and creates the portable ZIP and checksums under `releases/`.
No dependency download happens when a friend launches the finished app.

## Reporting a device

Open a GitHub issue with the model, USB/Bluetooth connection type, Windows version, and what
you see. Include the diagnostic text from the menu if needed. Do not include serial numbers,
Bluetooth addresses, account data or logs from other apps. A new USB protocol needs reliable
documentation or captures from the manufacturer's app; arbitrary commands are not guessed.

## License and attribution

Project source: GPL-3.0-or-later. See [LICENSE](LICENSE) and [THIRD_PARTY.md](THIRD_PARTY.md).
This project reuses HaloBattery's battery providers and distributes HeadsetControl; it is
not an official release of either project and is not affiliated with device manufacturers.
