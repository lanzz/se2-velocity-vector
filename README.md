# VelocityVector

Space Engineers 2 prototype plugin: flight-path velocity markers on a screen overlay.

## Before you run it

This is a prototype plugin, not part of the game. A plugin is code that runs inside Space
Engineers 2 with the same access to your PC as any program you start, and it is not signed or
checked by anyone. Only run it if you trust the person who gave you this zip, and back up any
save you care about first.

## Try it

1. Prefer a **copy** of your world: in-game Save As (or copy the save folder under
   `%APPDATA%\SpaceEngineers2\`), so the original stay is untouched.
2. From this project folder, run `.\run-game.ps1` (builds, deploys to `bin\Deploy`, launches Steam SE2 with `-plugins:`).
3. Load the **copy** world and fly — in a cockpit, or on foot with jetpack enabled. When speed is high enough, markers appear on screen:
   - **Direction of travel** (+velocity): white circle with a stem up and left/right arms.
   - **Opposite direction** (−velocity): gray crossed circle.

Prefer starting from Steam? Add this to the game's Launch Options instead (path to the deployed DLL):
`-plugins:"...\bin\Deploy\VelocityVector.dll"`

## What it does

- Shows HUD velocity-vector markers while seated in a cockpit, and while on foot with jetpack on. Hidden while walking with jetpack off.

## Turn it off

- Clear the Steam Launch Options `-plugins:...` line, or stop using `run-game.ps1` / `launch.cmd`.

## Known limits

- Built against Space Engineers 2 4.0.0.3169 (Steam). A game update can break it.

## Logs

- Plugin: `%APPDATA%\SpaceEngineers2\VelocityVector\`
- Game: `%APPDATA%\SpaceEngineers2\Temp\Logs\` (search for "Plugin NOT loaded" if nothing happens)

## Third-party

Uses [Harmony](https://github.com/pardeike/Harmony) (`0Harmony.dll`), MIT licence - see
`0Harmony-LICENSE.txt`.

## Build from source

`run-game.ps1` builds, deploys a copy to `bin\Deploy` and launches the game.
`package.ps1` makes the shareable zip in `dist\`.
