# GWENT Beta Restoration

**Choose your installer for GWENT Beta 0.9.24.3.432.** Play against a simulated ladder of 10,000 opponents, draft an Arena deck or explore 218 fan-made encounters. This project is unofficial.

| Device | Download | Requirements |
| --- | --- | --- |
| Windows 10 or 11 x64 | [Setup.exe](https://github.com/11thanh2233/GWENT-Beta-Restoration/releases/download/v4.9.0-beta/Setup.exe) | .NET Framework 4.8 and [Microsoft Visual C++ x64 runtime](https://aka.ms/vs/17/release/vc_redist.x64.exe) |
| Linux x86-64, experimental | [Setup-Linux.pyz](https://github.com/11thanh2233/GWENT-Beta-Restoration/releases/download/v4.9.0-beta/Setup-Linux.pyz) | Python 3.10+ for installation, Wine and a compatible server for play |
| macOS, ARM, mobile or consoles | No build | The client uses Windows x64 binaries |

[Release notes](https://github.com/11thanh2233/GWENT-Beta-Restoration/releases/tag/v4.9.0-beta) | [SHA-256 checksums](https://github.com/11thanh2233/GWENT-Beta-Restoration/releases/download/v4.9.0-beta/SHA256SUMS.txt)

## Before you start

**File installation and sign-in are separate.** Windows bundles the local server and its Python runtime. It needs an existing compatible local connection configuration to sign in. Linux installs the client, loader, mods and upstream launcher. You must supply a compatible server for Linux. Full gameplay on a clean machine is unverified.

Choose one source during installation.

- **Download** gets the 2.43 GB [community archive on Internet Archive](https://archive.org/details/gwent-0.9.24.3.432). Use it only if you have permission. Allow 7 GiB free. Both installers keep the ZIP in the parent folder, verify its SHA-256 and check all 917 required game files. Availability depends on the archive host.
- **Local import** uses an original ZIP or extracted Gwent.exe with its complete folder. Allow 4 GiB free. The current retail game is incompatible.

The installers are unsigned. Compare the linked checksums with `Get-FileHash .\Setup.exe` on Windows or `sha256sum Setup-Linux.pyz` on Linux. File installation needs no administrator rights.

**Review the [upstream launcher](https://github.com/Somnia41205/Unofficial-Gwent-Beta-0.9.24.3.432-Private-Server/releases/tag/v1.0.2a) before running it.** It can request elevated access, change DNS and network routing, and use Windows services. Its Windows setup can add a shared test certificate. Never grant system trust to a certificate whose private key is public. Cancel any such prompt. Use an isolated environment.

## Windows

![Windows installer showing the castle artwork and welcome screen](Installer/Welcome.png)

1. Close the game, launcher and other local servers. Run **Setup.exe** and select **Next**.
2. Choose **Download game from Internet Archive** or **Use a local ZIP or Gwent.exe**. For a local import, select **Browse** and choose your original files.
3. Select a parent folder such as `D:\Games`. Review the destination and select **Install**. Setup creates **GWENT Beta** there. For interrupted downloads, repeat these steps using the same folder.
4. After verification, enter your display name and select **Save name**. Use 1–16 characters starting with a letter or digit. Spaces, periods, underscores and hyphens are allowed. The internal login stays **Solo**.
5. Choose whether to create a desktop shortcut or launch GWENT Beta, then select **Finish**. Both choices are optional.
6. When launching, select the **Nginx\conf** folder of your existing compatible isolated server if prompted. Cancel if you do not have one. Setup checks filenames and cannot establish trust. Review the launch prompt before continuing. Keep the launcher open during play and close it after exiting the game.

Next time open **GWENT Beta\GWENT Beta.exe** and choose **Save and play**. You can also rename the player here.

## Linux x86-64

Save **Setup-Linux.pyz** in Downloads and run it as your regular user in a terminal.

```bash
cd ~/Downloads
python3 Setup-Linux.pyz
```

- Enter **y** to download or **n** to enter a local ZIP or Gwent.exe path. Enter your display name. Press Ctrl+C to stop a download and rerun to resume.
- The default destination is `~/Games/GWENT Beta`. Use `python3 Setup-Linux.pyz --help` for a different destination, name or source. Existing installations are never overwritten.
- The installer leaves **GwentBetaLauncher-Linux** in that folder without starting it. For a configured environment, select the **GWENT-0.9.24.3.432** subfolder in your launcher. Use your compatible Solo server for the additional menus.
- Install Wine using your distribution's package manager. The [upstream Linux launcher](https://github.com/Somnia41205/Unofficial-Gwent-Beta-0.9.24.3.432-Private-Server/blob/main/linux_launcher.py) targets Wine. SteamOS and Proton gameplay are untested.

## Update a working Windows installation
Back up **UserData** and **LocalServer\deploy\data** first. Close the game and launcher, then browse to your existing modded **Gwent.exe**. Confirm the update and save your name. This updates mod files and compatible Solo helpers in place. Keep using your existing **Play Solo.cmd** or launcher. Importing a vanilla ZIP creates a separate profile.

## Troubleshooting

- **Download failed** — retry with the same parent folder to resume. If verification fails, move the named ZIP or .part file aside before retrying. You can always use local import.

- **Wrong build or changed file** — use the unmodified 0.9.24.3.432 client. Retain the original folder structure.
- **Folder already exists** — choose another parent folder or update the existing modded executable.
- **Local server startup failed** — close other server instances. Check for port conflicts on 443, 7777 and 8443 through 8447. Keep your firewall enabled.
- **Launcher interrupted** — back up both settings folders. With the launcher closed, restore any original JSON files in `LocalServer\deploy\launcher-restore` to `%USERPROFILE%\AppData\LocalLow\CDProjektRED\Gwent\Gwent Beta Launcher`. Move the recovery directory aside after checking the files.
- **Removing the mod** — keep a save backup. For an in-place update, remove **Mods\PracticeRivals.dll** and restore overwritten files from **UserData\RestorationBackup**. A fresh import lives in its own folder. Removing that folder does not reverse upstream launcher system changes.

## Modes

- **Singleplayer** includes Practice, Winter Hunt, War Stories and Trials. Win either opening battle to continue.
- **Multiplayer** uses AI for Casual, Ranked, Friend Match and Arena. The leaderboard and conversations are simulated. Daily progress resets at midnight UTC.
- **Rewards** includes monthly Elite tiers for first place and the top 10, 100, 500 and 1,000. Complete at least one Ranked match that month.

## Credits

- [Somnia41205 and contributors](https://github.com/Somnia41205/Unofficial-Gwent-Beta-0.9.24.3.432-Private-Server) created the base restoration mod, launchers and server.
- [Lava Gang](https://github.com/LavaGang/MelonLoader) created MelonLoader. [Comet](https://github.com/kevin-wijnen/comet) provides the compatibility service used by the launchers.
- [Python](https://www.python.org/), [websockets](https://github.com/python-websockets/websockets), [SQLite](https://sqlite.org/) and [nginx](https://nginx.org/) power the local server. [Wine](https://www.winehq.org/) provides Linux compatibility.
- CD PROJEKT RED created GWENT. The original client includes Unity, Audiokinetic Wwise, GOG Galaxy, BugSplat, Newtonsoft.Json and XInput components. This community project is independent.

See [all credits and component licenses](Installer/NOTICE.md) or select **Credits** in the Windows wizard.

## Developer build

Use Windows x64, Python 3.11+, Pillow, .NET Framework 4.8 and a compatible development installation with the Solo server changes, launcher and generated Rivals data. The checkout alone is insufficient. Place these files in **dist/deps**. Installer/package.py checks their hashes.

- [Python 3.13.12 embedded x64](https://www.python.org/ftp/python/3.13.12/python-3.13.12-embed-amd64.zip) saved as **python.zip**
- [MelonLoader.x64.zip](https://github.com/LavaGang/MelonLoader/releases/download/v0.5.7/MelonLoader.x64.zip)
- [GwentBetaLauncher-LinuxVulkan.tar.gz](https://github.com/Somnia41205/Unofficial-Gwent-Beta-0.9.24.3.432-Private-Server/releases/download/v1.0.2a/GwentBetaLauncher-LinuxVulkan.tar.gz)
- **websockets-15.0.1-py3-none-any.whl** from the command below

```powershell
python -m pip install Pillow
python -m pip download --no-deps --only-binary=:all: --platform any --python-version 313 websockets==15.0.1 -d dist/deps
python -B Installer/test_download.py
python -B Rivals/test_history.py
python -B Rivals/test_shop.py
.\Installer\Build.ps1 -InstallRoot 'D:\BetaOffline'
```

Build outputs are **dist/Setup.exe** and **dist/Setup-Linux.pyz**. Keep game files, databases, private keys and personal settings out of Git. See [component notices](Installer/NOTICE.md). This project is unaffiliated with CD PROJEKT RED.
