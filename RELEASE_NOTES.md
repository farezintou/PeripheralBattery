# PeripheralBattery 1.0.7 — no extra taskbar button

The combined device panel is now created with the native tool-window style and
without the app-window style. Opening and activating the panel no longer creates
an extra taskbar button or an Alt+Tab entry. The style is applied when the native
window is created, so it also survives handle recreation without a visible flash.

The menu still receives foreground activation on a user click and retains its
close button, outside-click dismissal, device cards and settings. Taskbar embedding,
independent startup and battery polling are unchanged. No new timers or processes
were added.

Validation: live opening and closing on Windows 11, inspection of the activated
menu's native styles (tool window enabled, app window disabled), existing Python/C#
checks and release build.

Extract the entire Windows x64 ZIP and run PeripheralBattery.exe. Close the previous
version before replacing its files. This remains a public preview; device compatibility
and the Explorer-restart limitation are documented in README.md and SUPPORT.md.
