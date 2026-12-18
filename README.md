# Solo Rivals 4.5.0 beta

**An unofficial offline mod for the Windows GWENT beta 0.9.24.3.432.** Includes a simulated ladder with 10,000 opponents, Arena drafts and 218 reworked encounters in Winter Hunt, War Stories and Trials.

## Requirements

- Your own working beta installation with MelonLoader 0.5.7 and the matching game assemblies.
- Python 3.11 or newer for generating local data.
- The additional Solo menus require a compatible local restoration server, its launcher and a profile named Solo on 127.0.0.1. The launcher path must match the game directory.
- This package excludes the game, launcher, certificates, server distribution and profile data. No official or public server support.

## Player ZIP

1. Close the client and launcher. Back up Mods/PracticeRivals.dll and UserData/Rivals if present.
2. Extract the release ZIP beside your GWENT-0.9.24.3.432 folder. The Mods and UserData directories should merge into the game folder. Keep your existing profile and saves.
3. Open PowerShell in the parent folder and run these commands. They build the local roster and mission data using the installed beta files.

```powershell
python -B Rivals/generate.py
python -B Rivals/inventory_beta.py
python -B Rivals/tales.py
```

4. Start the game through your existing Solo launcher. Open Singleplayer for the campaign. With a standard compatible installation, try Practice first.

To uninstall, remove the mod DLL or restore your previous one. Restore the backup of UserData/Rivals if reverting versions.

## Building from source

Copy Rivals beside your game folder. Generate player data as above and run `python -m pip install Pillow` and `python Rivals/elite_art.py` to generate the five cosmetic sets. Building needs the Windows .NET Framework 4 compiler and the compatible server's LocalServer/deploy/rewards.json. With the game closed, run `powershell.exe -NoProfile -File .\Rivals\Build.ps1` from the parent folder. This installs the compiled mod after the checks pass.

The two Python modules in LocalServer/deploy are reference integrations for a compatible server. The server must already call solo_history for profile stats and earned cosmetics, and solo_shop for shop offers, purchases, reward credit and season data. Copying these modules alone does not set up a server.

## Status

Beta release. The campaigns reuse the client's own art at runtime. Encounters and progression are fan adaptations. All 218 mission definitions and unlock combinations were checked with the beta assemblies. Full playthroughs and clean-machine compatibility remain unverified.

Keep saves, logs, login details and databases out of public issues. This fan project is unaffiliated with CD PROJEKT RED.
