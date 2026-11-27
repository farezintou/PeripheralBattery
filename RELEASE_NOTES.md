# PeripheralBattery 1.0.6 — taskbar visibility and menu fixes

The indicator now embeds as a transparent layered child of the Windows taskbar.
It shares the shell's window band instead of relying on a separate topmost popup,
which could be covered when clicking the taskbar or opening Start in Windows 11.
The existing two-second refresh remains; there is no new fast polling loop.

The combined device panel now explicitly receives foreground activation on a user
click. Outside clicks and focus changes dismiss it; clicking the indicator again
closes it without immediately reopening it on mouse-up. Both mouse buttons use the
same handling. A small X in the panel header also closes it. Tooltips stay hidden
while the panel is open. The menu retains its device cards, settings and diagnostics.

Validation on Windows 11: clicking empty taskbar space closes the panel while the
indicator stays visible; repeated indicator clicks open and close the panel; the
indicator remains visible with Start open. Python/C# checks and release build pass.
Device reading, silence gating and independent startup are retained.

Extract the entire Windows x64 ZIP and run PeripheralBattery.exe. Close the previous
version before replacing its files. Windows destroys taskbar child windows when
Explorer is restarted; relaunch the indicator afterwards if needed. This remains
a public preview; device compatibility is documented in SUPPORT.md.
