# PeripheralBattery 1.0.4 — animated headset flyout

Left-click the taskbar indicator to open a compact black-and-gray audio panel:

- Stylized, shaded vector headphone illustration.
- Selected headset name, live connection state, charge and battery level bar.
- Small mouse status card and a shortcut to settings.
- Soft fade/slide entrance and subtle floating animation while visible.
- Escape, outside click, close button and repeated indicator click dismiss the panel.

Right-click still opens the existing settings menu. The drawing is generic headphone
artwork rather than a model-specific product photo. Unknown device charge is shown
honestly as unknown; no example or invented percentage is substituted.

The illustration is rendered once into a cached bitmap. Animation only runs while the
flyout is open, and the timer, bitmap and fonts are disposed when it closes. Windows'
menu-animation preference disables the motion effects. No browser engine, image download,
new background helper or hardware polling loop was added. Independent Windows startup
and existing taskbar visibility fixes are retained.

Validation: live inspection of the flyout, left-click opening, Escape dismissal and
closing when another app receives focus. Existing Python/C# checks and build also pass.

Extract the entire Windows x64 ZIP and run PeripheralBattery.exe. Close the previous
version before replacing its files. This remains a public preview; device compatibility
is documented in SUPPORT.md.
