# VelocityVector

Space Engineers 2 prototype plugin: flight-path velocity markers on a screen overlay.

## What it does

- Shows HUD velocity-vector markers while seated in a cockpit, and while on foot with jetpack on.
  Hidden while walking with jetpack off.
- **Direction of travel** (+velocity): white circle with a stem up and left/right arms.
- **Opposite direction** (−velocity): gray crossed circle.

## Before you run it

This is a prototype plugin, not part of the game. A plugin is code that runs inside Space
Engineers 2 with the same access to your PC as any program you start, and it is not signed or
checked by anyone. Only run it if you trust the person who gave you this zip, and back up any
save you care about first.

## Known limits

- Built against Space Engineers 2 4.0.0.3169 (Steam). Needs that build or newer; a game update can
  break it until the plugin is rebuilt.

---

## For players (zip / release)

### Try it

1. Prefer a **copy** of your world: in-game Save As (or copy the save folder under
   `%APPDATA%\SpaceEngineers2\`), so the original stays untouched.
2. Unzip the package anywhere.
3. Double-click `launch.cmd`. It finds Space Engineers 2 through Steam and starts it with the
   plugin. If it can't find Steam, run once in PowerShell:
   `.\find-game.ps1 -SteamDir "C:\path\to\folder\containing\steam.exe"`
4. Load the **copy** world and fly — in a cockpit, or on foot with jetpack enabled. Markers appear
   when speed is high enough.

Prefer starting from Steam? Add this to the game's Launch Options (full path to the DLL next to
`launch.cmd` in the unzipped folder):

`-plugins:"C:\full\path\to\VelocityVector.dll"`

### Turn it off

- Close the game, then stop using `launch.cmd`, or clear the Steam Launch Options `-plugins:...`
  line and start Space Engineers 2 from Steam as usual.

### Logs

- Plugin: `%APPDATA%\SpaceEngineers2\VelocityVector\`
- Game: `%APPDATA%\SpaceEngineers2\Temp\Logs\` (search for "Plugin NOT loaded" if nothing happens)

---

## For developers (repository checkout)

Use these steps only if you have the project source, not the player zip.

### Run from source

1. From this project folder: `.\run-game.ps1` (builds, copies to `bin\Deploy`, launches SE2 with
   `-plugins:`). Use `-NoLaunch` to build/deploy only, or `-NoBuild` to relaunch the last deploy.
2. Or set Steam Launch Options to the deploy copy:
   `-plugins:"C:\full\path\to\this\repo\bin\Deploy\VelocityVector.dll"`

### Package a shareable zip

`.\package.ps1` (optional `-Version 0.2.0`) writes `dist\VelocityVector_v….zip` for players.

---

## Third-party

Uses [Harmony](https://github.com/pardeike/Harmony) (`0Harmony.dll`), MIT licence - see
`0Harmony-LICENSE.txt` (in the zip, or under `tools\` in this repository).
