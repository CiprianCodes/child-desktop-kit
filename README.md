# Child Desktop Kit

Run a game, a macro or any app on a **second desktop of your own Windows account**, shown in a
window. What runs in there has its own mouse, keyboard focus and windows, so it doesn't
interrupt what you're doing on your normal desktop.

It uses a feature built into Windows called a *child session* (the same thing Power Automate's
"picture-in-picture" mode uses). It is **not** a virtual machine.

## What you need
- Windows 10 or 11 **Pro, Enterprise or Education** (Windows Home can't do this)
- Administrator rights, only for the one-time setup

## Setup (once)
1. Download this repo: **Code > Download ZIP**.
2. Right-click the zip > **Properties** > tick **Unblock** > **OK**. Then extract it.
3. Double-click **`1 - Setup (run once).cmd`** and click **Yes** when Windows asks for admin rights.

## Every time
1. Double-click **`2 - Open child desktop.cmd`**. A window opens with a second Windows desktop.
2. If it shows a sign-in or "Unlock the PC" screen, sign in like you normally do.
   (If it first says the password is wrong, click OK and sign in.)
3. Inside that window, start your game, macro or app.
4. Go back to your own work. You can make the window small or put other windows over it.

## Good to know
- **Keep the window open while things run in it.** Closing it disconnects the child desktop,
  and games running in it can crash when that happens. The window asks before it closes.
- The child desktop stays **1920x1080** however big the window is. For another size, open
  `2 - Open child desktop.cmd` in Notepad and add ` -Width 1600 -Height 900` at the end of the last line.
- Setup also turns on a Windows option that lets a minimized Remote Desktop window keep drawing.
  If something still pauses when the window is minimized, don't minimize it: put other windows over it.
- To end the child desktop: inside the window, **Start > your name > Sign out**.

## What the setup changes
- Turns on Windows child sessions (`WTSEnableChildSessions`).
- If the Remote Desktop service (TermService) was disabled, sets it back to Manual (the Windows default).
- Sets `RemoteDesktop_SuppressWhenMinimized = 2` under `HKCU\Software\Microsoft\Terminal Server Client`.

Nothing is downloaded or installed. To check whether it's on:
`powershell -ExecutionPolicy Bypass -File Setup-ChildDesktop.ps1 -CheckOnly`

## How it works
`Open-ChildDesktop.ps1` compiles `ChildDesktop.cs` (a small window) and hosts the Remote Desktop
control that ships with Windows (`mstscax.dll`). It connects to `localhost` with the
`ConnectToChildSession` setting, so it can only open **your own** child desktop on **this** PC.

## A word of caution
Running a macro can still break a game's rules, wherever it runs. Use it at your own risk.

## License
MIT
