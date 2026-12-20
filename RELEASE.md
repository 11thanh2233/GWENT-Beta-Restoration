**Choose your installer under Assets.** [Installation guide](https://github.com/11thanh2233/GWENT-Beta-Restoration/blob/v4.8.0-beta/README.md)

- **Windows x64** — Run Setup.exe and choose Download game or Browse. The local server, launcher, embedded Python and mods are bundled.
- **Linux x86-64, experimental** — Run `python3 Setup-Linux.pyz` with Python 3.10+. Choose download or local import and enter your display name. Includes the upstream Linux launcher and mods. Supply Wine and a compatible server separately.
- **macOS** — No build in this release.

The optional download uses a [community archive](https://archive.org/details/gwent-0.9.24.3.432) of build 0.9.24.3.432. Only download if authorized. Allow 7 GiB free, or 4 GiB with your own files. Retry with the same parent folder to resume. Setup checks the downloaded ZIP and verifies 917 client files.

The installers are unsigned. Compare hashes with SHA256SUMS.txt. File installation does not configure Windows trust or DNS. The [upstream launcher](https://github.com/Somnia41205/Unofficial-Gwent-Beta-0.9.24.3.432-Private-Server/releases/tag/v1.0.2a) can request elevated privileges and change network settings. Do not trust shared test certificates. Use an isolated environment.

Local imports passed on Windows and Ubuntu under WSL. Sign-in requires a compatible connection setup. Clean-machine sign-in and Wine gameplay remain unverified.
