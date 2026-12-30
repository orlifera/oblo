# Oblò: design

**Goal:** a desktop that is a dive: shallows in the morning, deep blue at night.

**Constraints:** macOS 26 or later, Swift only, no network, nothing drawn that nobody can see.

**Approaches considered:** a video loop (large, repeats, one depth), layers of Core Animation (no real light), one Metal shader for the whole picture (chosen).

**Decisions**
- The shader takes time, depth, light and fish. `Sources/Core` turns the hour into depth and light, and is tested for jumps.
- It is compiled when the app starts. Building the app then does not need Xcode's separate Metal toolchain.
- It draws at 0.7 pixels per point, because water is soft: 20 pictures a second on a charger, 12 on the battery.
- It pauses when the desktop is covered, the screen is off or locked, or another user is active.
- The window lies one step above the level that [Vinyl](https://github.com/orlifera/vinyl) uses, so with both running you see Oblò.
- The landing page runs the same shader, translated to WebGL by hand, and the Windows version runs it in `windows/src/App/Water.hlsl`. Change all three. GitHub compares the Windows one with the Mac pictures in `Tests/Screens`.
