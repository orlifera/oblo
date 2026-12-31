<div align="center">

<img src="docs/images/icon.png" width="112" alt="">

# Oblò

[![Tests](https://raw.githubusercontent.com/orlifera/oblo/badges/tests.svg)](https://github.com/orlifera/oblo/actions/workflows/tests.yml) [![Core coverage](https://raw.githubusercontent.com/orlifera/oblo/badges/coverage.svg)](#tests) [![Version](https://raw.githubusercontent.com/orlifera/oblo/badges/version.svg)](https://github.com/orlifera/oblo/releases/latest)

**A live underwater wallpaper that follows the day.**

Native Swift and Metal, for macOS 26 and later on Apple silicon. There is a [version for Windows 11](docs/windows.md) too, in beta.

</div>

| | |
|---|---|
| <img src="docs/images/sea-9.webp" alt="Morning: 4 metres deep, bright surface, rays of sun and a school of fish"><br>Morning, 4 m | <img src="docs/images/sea-14.webp" alt="Afternoon: 13 metres deep, softer light"><br>Afternoon, 13 m |
| <img src="docs/images/sea-18.webp" alt="Evening: 28 metres deep, dark blue"><br>Evening, 28 m | <img src="docs/images/sea-23.webp" alt="Night: 44 metres deep, almost black with small glowing specks"><br>Night, 44 m |

*Oblò* is Italian for *porthole*. It draws the sea behind your icons, on every Space and display. Your own wallpaper stays as it is, underneath.

From the menu bar you can pick one depth instead of following the day, hide the fish, and show the depth in a corner like on a dive computer.

## Light on your Mac

Oblò stops drawing when windows cover the desktop, and when the Mac is locked or asleep. It draws less often on the battery and stands still in Low Power Mode, unless you switch that off.

If [Vinyl](https://github.com/orlifera/vinyl) is running too, you will see Oblò.

## Install

    brew install xcodegen
    ./scripts/install.sh         # build, sign with your own certificate if you have one, install

The app's file is called `Oblo`, without the accent.

For Windows, see [Oblò for Windows](docs/windows.md).

## Privacy

No network, no account. Settings are in `~/Library/Application Support/Oblo`.

## Work on it

    ./scripts/test.sh
    xcodegen && open Oblo.xcodeproj

Set `OBLO_DATA=/some/folder` to run with other settings than your own. In a debug build, `ALWAYS_VISIBLE=1` keeps it drawing behind other windows.

The sea is one shader in `Sources/Services/Water.swift`. The reasons behind it all are in [docs/design.md](docs/design.md).

Push a tag like `v1.0.0` and GitHub builds a release. `scripts/deploy-site.sh` then publishes `site/` with it. A build from `install.sh` contains the name on your certificate, so don't share it.

## Tests

GitHub runs the tests on every push. Core coverage is the share of lines in `Sources/Core`, the app's logic, that they run. Windows and calls to macOS are left out of that number. The run fails if it drops below 100%.

GitHub also draws the main screens with invented data and compares them, pixel by pixel, with the pictures in `Tests/Screens`. After a change you want, let GitHub draw the new ones, take them with `swift -O scripts/screens.swift accept`, look at them and commit them.

## License

[MIT](LICENSE).
