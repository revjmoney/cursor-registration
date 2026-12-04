<h1 align="center">Cursor Registration</h1>

<p align="center"><b>Your mouse pointer is a vehicle. Vehicles are registered.</b><br>
Program No. 5 from the <a href="https://github.com/revjmoney/office-of-useless-software">Office of Useless Software</a>. Department of Motor Pointers.</p>

<p align="center">
  <a href="https://buymeacoffee.com/revjmoney"><img src="docs/img/buy-me-a-coffee.svg" width="300" alt="Buy me a coffee"></a>
</p>

<p align="center">By Rev. J. Money · <a href="https://jmscnc.com">jmscnc.com</a></p>

## Notice to all pointer operators

Your pointer has been driving around your desktop for years without a registration. The Department of Motor Pointers has installed an odometer. Every **500 miles** the pointer must come in for inspection. The Department does not wait for you to come in. The Department comes to you.

| Service | Detail |
|---|---|
| Odometer | Counts every mile your pointer travels, using the real size of your monitors and a Statute Pointer Mile set by the Department. Hover over the tray icon to see the reading. |
| Inspection | At 500 miles the DMV opens on your screen. Take a number. Wait. Read the line of the eye chart Doris names, with the pointer. Pass the written test on pointer law (4 of 5). Complete **Form 500-P, Pointer Registration Renewal**, signed with the pointer. Doris will reject it. Then she will approve it. Look at the camera. Receive a laminated license. |
| Leaving the line | Allowed. Your registration expires 50 miles later. The DMV will come back once more to remind you. |
| Parking enforcement | A pointer with an expired registration that sits still for two minutes is booted. A yellow wheel clamp and a citation are attached to the pointer and follow it everywhere, a little behind, because the boot is heavy. Another citation every two minutes it stays parked. |
| Payment | **Pay my tickets** in the tray menu (or double-click the icon). Fines are paid in pixels. Then you renew, properly. Then the boot comes off. |
| Severity | Mild (an inspection about once a day), Standard (about every 3 to 4 hours of use) or Hostile (about every hour), in the tray menu. |
| Demonstration | **Demonstration** in the tray menu runs a full visit and a 20 second boot without touching your real registration. Also `CursorRegistration.exe /demo`, or `/boot` for the boot only. |

## Install

64-bit Windows 10 or Windows 11, with .NET Framework 4.5 or later, which they include. Nothing to download. Build it with the compiler Windows already has:

```powershell
powershell -ExecutionPolicy Bypass -File .\Build.ps1
```

Then run `CursorRegistration.exe`. It waits in the tray. The DMV will not interrupt in the first five minutes.

## What it really does to your PC

*This section is not a joke.*

- **Exit:** **Ctrl+Alt+Q** removes everything and quits, and so does **Leave the DMV** in the tray menu. Ctrl+Alt+Q is shared with the other programs from the Office of Useless Software: one press closes all of them. If a different program has taken the shortcut, Cursor Registration refuses to start. Any DMV visit can also be closed with its X (after the first second) or **Leave the line**.
- **The mouse pointer is only read, never changed.** About 30 times a second the program asks Windows where the pointer is (`GetCursorPos`). It never moves, hides, confines, resizes or recolors the pointer, and never changes a Windows setting. The boot is a separate small picture that follows the pointer; clicks go straight through it, and it always sits beside the tip, never on it.
- **No mouse or keyboard hook.** To avoid opening the DMV in the middle of a drag, it asks Windows whether a mouse button is held at that moment (`GetAsyncKeyState`). It does not see or record keys.
- **It reads your monitors' physical size** (from what the monitor reports to Windows) to turn pixels into distance.
- **The DMV window never takes the keyboard.** Whatever you were typing keeps going where it was. Everything at the DMV is done with the pointer.
- **Timing:** nothing interrupts while a full-screen game or video is in front, while you are away from the PC, while a mouse button is held, or in the first five minutes. Boots and citations are also held while a full-screen program is in front.
- **Quiet hours:** honors the [Department of Quiet Hours](https://github.com/revjmoney/office-of-useless-software/blob/main/docs/quiet-protocol.md) (Office No. 7). While it says Motor Pointers is quiet, and for two minutes after, the odometer keeps counting but there are no visits, no notices, no boots and no citations, and a grace period does not run down; a boot you already have is put away and comes back afterwards, still owed. Anything you pick from the tray still happens. Without Quiet Hours nothing changes.
- **Sounds** are made by the program itself (a chime, a stamp, a camera flash, a clunk). **Mute** is in the tray menu.
- **No network, no telemetry, no autostart, no installer, no admin rights.**
- **Saved data:** `%LOCALAPPDATA%\CursorRegistration\settings.txt` holds the severity, mute, the odometer (miles, real metres and active time), the registration state, citations, the license number and the time of the last visit. Nothing else is written. Your signature is kept in memory only.
- **Removal:** quit the program, run `CursorRegistration.exe /forget` to delete that folder, then delete the program.

## Status

**Pre-release.** The automated tests pass with a simulated pair of monitors (one at 125%), a pointer moved by the tests and every window placed off-screen. It has not been validated on a real desktop yet. The size of a Statute Pointer Mile is a first guess and may be adjusted after real use.

```powershell
powershell -ExecutionPolicy Bypass -File .\Test.ps1
```

## Support

Registration is not free. Coffee is.

<p align="center">
  <a href="https://buymeacoffee.com/revjmoney"><img src="docs/img/buy-me-a-coffee.svg" width="300" alt="Buy me a coffee"></a>
</p>

For products that do something, visit **[jmscnc.com](https://jmscnc.com)**.

## License

[GPL-3.0](LICENSE). Copyright © 2026 Rev. J. Money, [jmscnc.com](https://jmscnc.com).
