# PeripheralBattery 1.0.2 — taskbar visibility fix

Fixed the battery indicator disappearing underneath the Windows taskbar when the
user clicks or activates the taskbar.

Explorer can raise its taskbar above another topmost window without changing that
window's coordinates. The overlay now restores its stacking position on foreground
and taskbar reorder notifications, and its existing two-second timer also repairs
stacking when the position has not changed. The repair does not activate the overlay,
move keyboard focus, or cover its open context menu.

Fullscreen and auto-hide behavior is retained. No additional polling timer or helper
process was added. Shell event hooks are released when the app exits.

Validation: the issue was confirmed by inspecting native window order before the fix.
After the fix, repeated 50 ms observations while Shell_TrayWnd was the foreground
window confirmed the indicator stayed visible above the taskbar. Existing Python and
C# integration checks passed, and the indicator was inspected after taskbar activation.

Extract the entire Windows x64 ZIP and run PeripheralBattery.exe. Close an older
version before updating its folder. User settings and device support are retained.
