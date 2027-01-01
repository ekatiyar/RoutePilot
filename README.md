# RoutePilot Enhanced

Get spoken directions in GTA V Enhanced Story Mode. Set a waypoint, enter a car and drive. Guidance adapts to your speed, with advance warnings at 300 m or 100 m and a final call near the turn.

This fork of [RoutePilot by BlaineCountyMods](https://github.com/smd-shafi/RoutePilot) improves turn detection and audio playback and simplifies the menu to one voice and guidance mode.

## Install

1. Install ScriptHookV, ScriptHookVDotNet for Enhanced, LemonUI.SHVDN3, iFruitAddon2 and NAudio with its dependencies.
2. Keep the original RoutePilot recordings in `scripts/nav_audios`. Obtain them from the original mod separately.
3. Build the DLL below. Back up your existing RoutePilot DLL and copy `out/RoutePilot.dll` into `scripts`.
4. Press **K** or call RoutePilot to adjust volume, announcements and timing.

Use a car and an active waypoint. Motorcycles, bicycles, boats, aircraft and trains are unsupported.

## Build and test

Run from WSL with Windows interop, Roslyn and the dependencies installed in the game's scripts folder. Use Linux paths for both variables.

```sh
export GTA_DIR="/mnt/e/Games/Grand Theft Auto V Enhanced"
export CSC="/path/to/Roslyn/csc.exe"
bash build.sh
```

The script compiles the plugin and runs the navigation and volume checks. Set `SCRIPT_SETTINGS_SOURCE` to the path of ScriptHookVDotNet’s `ScriptSettings.cs` to run the optional settings checks.
