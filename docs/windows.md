# Oblò for Windows

The Windows version, in beta. It needs Windows 11.

**What has been tested:** GitHub's Windows machine (Windows Server 2025, one display at 100%, no graphics card) builds it on every change and looks at it from outside:

- The sea is the same as on the Mac: more than 98.5% of the pixels match the Mac pictures in `Tests/Screens`.
- It shows behind the desktop icons, in its colours, and moves. A click still selects an icon and a double click opens it.
- It is bright at 9 and dark at 23, and the depth shows in the corner.
- It stops drawing behind a maximised window and behind two windows side by side, and goes on afterwards.
- It stands still with energy saver, which is only simulated, and when animation effects are off.
- It survives another wallpaper and a restart of Explorer.
- Your own wallpaper is back after Quit, after switching the sea off, and after ending the app by force.

**What hasn't:** nobody has used it on a real PC. A real graphics card, several displays, scaling above 100%, a locked or sleeping PC, the battery, the versions of Windows 11 before 24H2, and the Arm build are untested. How smooth it is and how much work it takes on a real graphics card have not been measured.

## Install

1. Download [x64 or Arm64](https://github.com/orlifera/oblo/releases), from the newest release named *Oblo for Windows*, and unzip it where you want to keep it.
2. Open `Oblo.exe`. It isn't signed, so Windows may warn: **More info**, then **Run anyway**.
3. The porthole is next to the clock, perhaps behind the **^**. Drag it out to keep it in sight.

To remove it, switch off *Open when I sign in*, quit it, and delete its folder and `%APPDATA%\Oblo`.

## How it differs from the Mac app

| Mac | Windows |
|---|---|
| Metal | Direct3D 11, with the same shader translated by hand |
| 20 pictures a second on a charger, 12 on the battery | The same. Without a graphics card, 1, with fewer pixels: that still takes a quarter to a third of one processor core while the desktop is in sight, and nothing when it is covered |
| Stands still in Low Power Mode, unless you switch that off | The same with energy saver |
| | It also stands still when animation effects are off in Windows |
| Pauses when macOS says that the desktop is covered | It works that out from the windows on each display. Windows that may be see-through don't count |
| The depth is at the bottom left | At the bottom right, because icons fill a Windows desktop from the left |
| With Vinyl running too, you see Oblò | You see the one that started last. This is untested |

If Explorer's desktop can't be found, for example with another shell, Oblò draws nothing.

Settings are in `%APPDATA%\Oblo\state.json`, and problems are written to `log.txt` next to it. No network, no account.

## Build it

Needs the .NET 10 SDK, on Windows, macOS or Linux.

    dotnet test windows/tests/Core.Tests
    scripts/build-windows.sh            # or: scripts/build-windows.sh win-arm64

`windows/src/Core` has the logic, `windows/src/App` the app, and `windows/src/Kit` what it shares with my other apps for Windows. The sea is `windows/src/App/Water.hlsl`. A part of Windows compiles it when the app starts. `windows/tests/live/live.ps1` is the test on a real desktop. A tag like `windows-v0.1.0` makes a pre-release.
