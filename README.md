# Hide Party Aggro Numbers

A lightweight FFXIV Dalamud plugin (API 15) that hides the game's aggro priority numbers (`A`, `2`, `3`, ..., `8`) on the party list (`_PartyList`).

## Features
- Hides aggro priority numbers on party member job icons without affecting other plugins' access to enmity data.
- Leaves the enmity gauge bar visible by default, with an optional toggle to hide it too.
- Supports Trust / Duty Support, Chocobo, and Pet rows.
- Cleanly restores visibility when disabled or unloaded.

## Commands
- `/hideaggro` — Opens the configuration window.
- `/hideaggro toggle` — Quickly toggles the plugin on or off.

## Building
Requires the .NET 10 SDK and a local Dalamud installation (API 15):
```bash
dotnet build -c Release
```

## Installing in Dalamud

### Custom Plugin Repository (Recommended)
1. In-game, run `/xlsettings` -> **Experimental** -> **Custom Plugin Repositories**.
2. Add:
   ```
   https://raw.githubusercontent.com/anonthunder59/DalamudPlugins/main/repo.json
   ```
3. Click **+**, then **Save and Close**.
4. Open `/xlplugins` and install **Hide Party Aggro Numbers**.

### Dev Plugin (Manual)
1. Build the project with `dotnet build -c Release` (or download and extract `latest.zip` from Releases).
2. In-game, run `/xlsettings` -> **Experimental** -> **Dev Plugin Locations**.
3. Add the path to the `bin/Release` folder (or the extracted release folder).
4. Open `/xlplugins` -> **Dev Tools** (or **Installed Plugins**) and enable **Hide Party Aggro Numbers**.
