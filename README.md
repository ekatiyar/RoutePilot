# RoutePilot Enhanced

[**Download latest release**](https://github.com/ekatiyar/RoutePilot/releases) · [Install and check dependencies](INSTALL.md) · [![Release](https://github.com/ekatiyar/RoutePilot/actions/workflows/release.yml/badge.svg?branch=enhanced)](https://github.com/ekatiyar/RoutePilot/actions/workflows/release.yml)

Call **RoutePilot** on the in-game phone or press **K** (the default shortcut) to choose how early you want to hear the next turn. Set a waypoint and drive in GTA V Enhanced Story Mode.

[The original RoutePilot by BlaineCountyMods](https://github.com/smd-shafi/RoutePilot/tree/b81563f) already offered spoken directions, distance warnings and a keyboard menu for volume and voice announcements. This fork adds phone access and a **Turn timing** setting to that menu.

## What changes on the road

- **Turn timing.** Choose **Standard**, **Early** (default) or **Earlier**. The faster you drive, the farther ahead RoutePilot can give the final instruction.
- **Fewer repeated calls.** RoutePilot can give one advance warning per turn near 300 m or 100 m when there’s time for it. If you slow down sharply after an early call, it can remind you near the corner.
- **Consecutive turns.** RoutePilot checks the shape of the GPS route and nearby junctions to distinguish two turns in the same direction. Brief changes in the GPS reading are filtered out.
- **Arrival.** Clearing a waypoint far away stops guidance. You hear the arrival message only if the waypoint disappears within 40 m of the destination.
- **More vehicles.** Compacts, muscle cars and Trevor’s Bodhi join the original sedans, coupes, SUVs, sports cars, sports classics and supercars.

The fork uses the original recordings. It skips straight-ahead calls and uses a recalculation message for sustained return or U-turn instructions.

## Install

1. Install the [required libraries](INSTALL.md).
2. Keep the original RoutePilot MP3 files in `scripts/nav_audios`. The recordings come with the [original mod](https://github.com/smd-shafi/RoutePilot/releases/tag/release).
3. Back up your current RoutePilot DLL and replace it with `scripts/RoutePilot.dll` from the release ZIP.

The menu saves changes in `scripts/RoutePilot.ini`. To change the shortcut, edit `Key` in the `[Navigation]` section. RoutePilot checks for file changes every five seconds. Missing recordings and playback errors are logged in `scripts/RoutePilot.errors.log`.

## Releases

Code pushes to `enhanced` publish a preview after the tests pass. Version tags such as `v1.2.0` publish stable releases. Download the mod ZIP under **Assets**.

## Build and test

Run `dotnet build NavAI.csproj -c Release` with a .NET SDK to restore dependencies and produce `bin/Release/net48/RoutePilot.dll`.

To build and test against your installed game, run from WSL with Windows interop, Roslyn and the dependencies installed in the game's scripts folder. Use Linux paths for both variables.

```sh
export GTA_DIR="/mnt/e/Games/Grand Theft Auto V Enhanced"
export CSC="/path/to/Roslyn/csc.exe"
bash build.sh
```

The script compiles the plugin and runs the navigation and volume checks. Set `SCRIPT_SETTINGS_SOURCE` to the path of ScriptHookVDotNet’s `ScriptSettings.cs` to run the optional settings checks.
