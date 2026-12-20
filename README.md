# GWENT Beta Restoration

**A Windows mod for GWENT Beta 0.9.24.3.432.** Play offline against a simulated ladder of 10,000 opponents, draft an Arena deck or explore 218 fan-made encounters across Winter Hunt, War Stories and Trials.

[Download Setup.exe](https://github.com/11thanh2233/GWENT-Beta-Restoration/releases/download/v4.6.0-beta/Setup.exe) | [Release notes](https://github.com/11thanh2233/GWENT-Beta-Restoration/releases/tag/v4.6.0-beta)

## Before installing

- Supply your own Windows GWENT Beta client, build **0.9.24.3.432**, with MelonLoader 0.5.7 and GwentBetaRestorationMod installed. See the [upstream restoration project](https://github.com/Somnia41205/Unofficial-Gwent-Beta-0.9.24.3.432-Private-Server) for the base launcher and server.
- Start the base setup successfully first. For the extra menus use a local account named **Solo** on **127.0.0.1**. Ensure the launcher points to the same game folder.
- The installer contains the mod and generated data. Supply the game, launcher and running local server separately. The upstream base alone may lack the Solo-specific reward and profile integrations.
- Setup is unsigned. It does not install certificates, change DNS or install a service. A separately installed launcher may make system changes. Review its documentation before running it.

## Install

1. Close GWENT Beta, the launcher and local server. Back up your profile.
2. Run **Setup.exe**, browse to **Gwent.exe** and choose **Install mod**.
3. Choose a display name of 1 to 16 characters and select **Save name**. The underlying Solo login stays unchanged.
4. If your installation has Play Solo.cmd beside the game folder, you can launch it from Setup. Otherwise start your existing local server and launcher, then press **Play**.

The installer checks the game assembly, installs PracticeRivals.dll and generates no new user account. It includes the roster, campaign catalog, Arena pool and Elite cosmetics. It updates existing Solo Python helpers only on a compatible local installation. Save files, selected opponents and ladder progress are preserved.

To change the name later, edit **UserData/Rivals/display-name.txt** with the game closed. To uninstall, remove **Mods/PracticeRivals.dll** and restore any overwritten files from **UserData/RestorationBackup**. Keep your saves.

## Modes

- **Singleplayer** has Practice, Winter Hunt, War Stories and Trials. Choose a banner and highlight a battle for its objective. Win either opener to unlock the next encounter.
- **Multiplayer** uses local AI for Casual, Ranked, Friend Match and Arena. The leaderboard and conversations are simulated. Daily progress resets at midnight UTC.
- **Rewards** includes monthly Elite tiers for first place and the top 10, 100, 500 and 1,000 finishers. Complete at least one Ranked match that month.

## Build Setup.exe

On Windows, install Python 3.11 or newer, Pillow and .NET Framework 4.8. Supply a working development installation containing GWENT-0.9.24.3.432, its generated UserData/Rivals files and LocalServer/deploy/rewards.json. Run from the repository root in PowerShell.

```powershell
python -m pip install Pillow
python -B Rivals/test_history.py
python -B Rivals/test_shop.py
.\Installer\Build.ps1 -InstallRoot 'D:\BetaOffline'
```

The build compiles against local assemblies, runs checks and creates **dist/Setup.exe** from a temporary staging directory. Only named mod files enter the package. Keep game assets, user databases, launcher configurations, keys and logs out of Git.

This is an unofficial fan project, unaffiliated with CD PROJEKT RED. The campaigns are adaptations. The installer and mod have automated checks, but a full playthrough and clean-machine installation remain unverified.
