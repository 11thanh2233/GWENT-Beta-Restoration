**Windows x64 beta for GWENT Beta 0.9.24.3.432.** [Read the installation guide](https://github.com/11thanh2233/GWENT-Beta-Restoration/blob/v4.7.0-beta/README.md) before running Setup.exe.

- Import your own original beta ZIP or select Gwent.exe. Setup verifies 917 files and prepares a separate local Solo profile with five starter decks.
- Includes the upstream launcher, local server, embedded Python, MelonLoader and restoration mod. Choose a display name after installation.
- Existing players can select their modded Gwent.exe for an in-place mod update. Back up saves first.

**Limitations** — The public download excludes the game client. Play requires an already configured local connection. A clean PC cannot sign in with this installer alone. Full gameplay on a new machine remains unverified.

Setup is unsigned. Compare the result of `Get-FileHash .\Setup.exe` with SHA256SUMS.txt. The separate upstream launcher requests elevation, uses services and changes DNS. Its first-run setup can add a shared test certificate. Do not grant system trust to a certificate whose private key is public. Use an isolated environment.

[Third-party notices](https://github.com/11thanh2233/GWENT-Beta-Restoration/blob/v4.7.0-beta/Installer/NOTICE.md)
