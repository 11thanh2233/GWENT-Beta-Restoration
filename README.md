# GWENT Beta Restoration

**Play GWENT Beta 0.9.24.3.432 against local AI on Windows x64.** This unofficial fan project includes a simulated ladder of 10,000 opponents, Arena drafting and 218 encounters across Winter Hunt, War Stories and Trials.

[Download Setup.exe](https://github.com/11thanh2233/GWENT-Beta-Restoration/releases/download/v4.7.0-beta/Setup.exe) | [Checksum](https://github.com/11thanh2233/GWENT-Beta-Restoration/releases/download/v4.7.0-beta/SHA256SUMS.txt) | [Release notes](https://github.com/11thanh2233/GWENT-Beta-Restoration/releases/tag/v4.7.0-beta)

## Can I play on my device?

- **Windows 10 or 11 x64 PC** — use a writable local drive with at least 4 GB free, .NET Framework 4.8 and the [Microsoft Visual C++ x64 runtime](https://aka.ms/vs/17/release/vc_redist.x64.exe).
- **Windows x64 handheld** — use desktop mode, File Explorer and the touch keyboard. Controller-only installation is untested.
- **SteamOS, Linux, macOS, Windows ARM, phones and consoles** — no supported installer here. Windows compatibility layers have not been tested.

## Check before downloading

The public installer includes the mod, launcher, local server, MelonLoader and embedded Python. **You need your own original beta ZIP or complete game folder** for build 0.9.24.3.432. The current retail client is incompatible.

**Playing requires an existing compatible local connection configuration.** If you have never set up local play, you can import files and create a profile, but sign-in will not work on a fresh PC with Setup alone.

The installer is unsigned. It does not add Windows trust, change DNS or install a service during file import. The separate [upstream launcher](https://github.com/Somnia41205/Unofficial-Gwent-Beta-0.9.24.3.432-Private-Server) runs as administrator, changes DNS and uses Windows services. Its first-run setup can add a shared test certificate to Windows trust. **Do not trust a certificate with a publicly available private key.** Cancel if prompted to install it. Use an isolated test environment. Never send anyone your keys or launcher settings.

## New installation

1. Close the game, launcher and any other local game server. Download **Setup.exe** from the link above. GitHub's source ZIP is for developers.
2. Run Setup as a normal user. Select **Browse**, choose the original ZIP or **Gwent.exe** inside the original folder, then **Continue**.
3. Choose a short parent path such as `D:\Games`. Setup creates **GWENT Beta** inside it. Verification of 917 files may take several minutes.
4. Enter a display name and select **Save name**. Start with a letter or digit. Use up to 16 letters, digits, spaces, periods, underscores or hyphens. The internal login remains **Solo**.
5. If prompted, select the **Nginx\conf** folder from your existing compatible, isolated local server environment. Cancel if you do not have one. The installer only checks for the two expected filenames. It cannot establish trust.
6. Review the launch prompt. If you proceed, press **Play** in the launcher. Keep it open during play and close it after exiting the game.

Next time, open **GWENT Beta\GWENT Beta.exe** and choose **Save and play**. This also lets you rename the player.

## Update a working installation

Back up **UserData** and **LocalServer\deploy\data** first. Close the game and launcher, then browse to your existing modded **Gwent.exe**. Confirm the update and save your name. This updates mod files and compatible Solo helpers in place. Keep using your existing **Play Solo.cmd** or launcher. Importing a vanilla ZIP creates a separate profile.

## Troubleshooting

- **Wrong build or changed file** — use the unmodified 0.9.24.3.432 client. Retain the original folder structure.
- **Folder already exists** — choose another parent folder or update the existing modded executable.
- **Local server startup failed** — close other server instances. Check for port conflicts on 443, 7777 and 8443 through 8447. Keep your firewall enabled.
- **Launcher interrupted** — back up both settings folders. With the launcher closed, restore any original JSON files in `LocalServer\deploy\launcher-restore` to `%USERPROFILE%\AppData\LocalLow\CDProjektRED\Gwent\Gwent Beta Launcher`. Move the recovery directory aside after checking the files.
- **Removing the mod** — keep a save backup. For an in-place update, remove **Mods\PracticeRivals.dll** and restore overwritten files from **UserData\RestorationBackup**. A fresh import lives in its own folder. Removing that folder does not reverse upstream launcher system changes.

## Modes

- **Singleplayer** includes Practice, Winter Hunt, War Stories and Trials. Win either opening battle to continue.
- **Multiplayer** uses AI for Casual, Ranked, Friend Match and Arena. The leaderboard and conversations are simulated. Daily progress resets at midnight UTC.
- **Rewards** includes monthly Elite tiers for first place and the top 10, 100, 500 and 1,000. Complete at least one Ranked match that month.

## Developer build

Use Windows x64, Python 3.11+, Pillow, .NET Framework 4.8 and a compatible development installation with the Solo server changes, launcher and generated Rivals data. The checkout alone is insufficient. Place these files in **dist/deps**. Installer/package.py checks their hashes.

- [Python 3.13.12 embedded x64](https://www.python.org/ftp/python/3.13.12/python-3.13.12-embed-amd64.zip) saved as **python.zip**
- [MelonLoader.x64.zip](https://github.com/LavaGang/MelonLoader/releases/download/v0.5.7/MelonLoader.x64.zip)
- **websockets-15.0.1-py3-none-any.whl** from the command below

```powershell
python -m pip install Pillow
python -m pip download --no-deps --only-binary=:all: --platform any --python-version 313 websockets==15.0.1 -d dist/deps
python -B Rivals/test_history.py
python -B Rivals/test_shop.py
.\Installer\Build.ps1 -InstallRoot 'D:\BetaOffline'
```

The output is **dist/Setup.exe**. Keep game files, databases, private keys and personal settings out of Git. See [component notices](Installer/NOTICE.md). This project is unaffiliated with CD PROJEKT RED.
