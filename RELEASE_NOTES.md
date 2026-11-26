# PeripheralBattery 1.0.1 — modern context menu

The taskbar context menu now uses a compact dark panel with rounded corners,
live battery cards, vector icons and consistent spacing.

- Mouse and headset charge cards at the top.
- Clear device and settings groups, with secondary descriptions.
- Modern switches for autorun and frequent G435 polling.
- Matching device-selection menus with visible battery values and selection marks.
- Taskbar positioning commands grouped into a submenu.
- A distinct, restrained exit action.

The menu is painted only while open. It adds no animation timer, background process,
browser engine or persistent settings window. Existing battery providers, polling
intervals and user settings are retained.

Download the Windows x64 ZIP, extract every file and run PeripheralBattery.exe.
Close the previous version before replacing its folder. The archive includes all
runtime dependencies and license notices; no Python installation is needed.

Compatibility is unchanged from 1.0.0: 75 allowlisted provider modules, HeadsetControl,
Windows Bluetooth, standard HID fields and native Xenta/G435 readers. Model support
still depends on the receiver and firmware; consult SUPPORT.md.

Validation: build, existing Python and C# integration checks, and live visual inspection
of the main menu and device-selection submenu on Windows 11. This remains a public preview.
