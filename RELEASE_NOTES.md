# PeripheralBattery 1.0.0 — first public preview

Transparent, compact battery indicator beside the Windows taskbar notification area.
Two vector icons with percentages below them; no main window or permanent compatibility
helper process. Select the mouse and headset in the context menu when several are connected.

This build combines 75 HaloBattery provider modules, HeadsetControl 4.3.0, native Windows
Bluetooth data, standard HID battery fields, passive Xenta mouse reports and a special
audio-gated Logitech G435 reader. Logitech HID++, Razer, Pulsar/VXE/ATK, Lamzu, WLmouse,
SteelSeries, Corsair, HyperX, Sony, Jabra and other protocol families are covered.
Coverage of a protocol or brand does **not** certify every device revision.

The connected `1D57:FA60` mouse's `0x10` report was verified to use 10-percent steps;
the app scales these values and labels them with `≈`. Two consistent reports are required
before accepting a change. Charging-only and stale values never become invented percentages.
The G435 audio gate and a live USB battery read were verified: the headset returned
3723 mV, displayed as approximately 39%. Other hardware families still need testing
on their actual devices. See SUPPORT.md.

Download the Windows x64 ZIP, extract **all** files, and run `PeripheralBattery.exe`.
No separate Python installation is needed. Autorun is optional and off for new users.
Settings and local diagnostics are stored in `%LOCALAPPDATA%\PeripheralBattery`.

Most devices refresh once a minute. G435 quiet checks run every two seconds and actual
reads start only after four seconds of stable silence. Its USB receiver can temporarily
interrupt audio during a battery read; disable frequent G435 polling in the menu if needed.

SHA256SUMS.txt verifies the ZIP. The archive contains dependency licenses, the unmodified
HeadsetControl binary and its exact corresponding source archive. Source is GPL-3.0-or-later;
the vendored HaloBattery providers retain their MIT license. Release executables are unsigned.

Validation: ten Python normalization/range tests, C# parser/selection/protocol checks,
HeadsetControl's synthetic test-device JSON, a real USB mouse read, portable ZIP launch,
live G435 USB read, and taskbar/menu visual checks on Windows 11 25H2. Other models are not
hardware-certified. Core Audio interface enumeration has a live smoke check as well.
