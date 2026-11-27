# PeripheralBattery 1.0.3 — independent Windows launch

Normal startup now hands the indicator to an on-demand Windows Task Scheduler task
for the current interactive user, then the initial launcher exits. The indicator is
therefore launched outside the Codex or terminal process tree.

- Runs with the current user's normal privileges, with no saved password.
- No task schedule or logon trigger: the task runs only when the app is launched.
- Existing optional HKCU autorun continues to control startup at Windows sign-in.
- No execution time limit and no stop-on-battery condition.
- Repeated launches keep one running instance.
- No extra persistent launcher, service, console window or supervisor process.

The on-demand task is named PeripheralBattery.<hashed-user-id>. Moving the portable
folder and launching it again updates the task's executable path. When uninstalling,
disable autorun, exit the indicator, and remove its on-demand task in Windows Task
Scheduler if desired. See README.md for details.

Validation: the launch process exited with code 0 while the GUI continued under the
Windows service host (svchost), with --independent as its argument. Repeated startup
retained the same single GUI process. The task runs at Limited privileges with an
unlimited runtime, and the native overlay remained visible above the taskbar.
Existing Python and C# integration checks also passed.

Extract all files in the Windows x64 ZIP and run PeripheralBattery.exe. Close the old
version before replacing its files. Compatibility and battery polling are unchanged.
