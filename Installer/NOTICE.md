# GWENT Beta Restoration credits

GWENT Beta was created by [CD PROJEKT RED](https://www.playgwent.com/). This is an independent fan project. No endorsement is implied.

## Launcher and gameplay

- [Somnia41205 and contributors](https://github.com/Somnia41205/Unofficial-Gwent-Beta-0.9.24.3.432-Private-Server) — Windows and Linux launchers, GwentBetaRestorationMod and private server. MIT license in LocalServer/LICENSE. Restoration adds Solo profiles, shop integration, local startup, loopback configuration and shutdown handling.
- [Comet](https://github.com/kevin-wijnen/comet) by kevin-wijnen and contributors — GalaxyCommunication dummy service included by the upstream launchers. Apache 2.0.
- [MelonLoader 0.5.7](https://github.com/LavaGang/MelonLoader/tree/v0.5.7) by Lava Gang — loads the restoration mods. Apache 2.0. See the game folder's NOTICE.txt and MelonLoader/Documentation.
- MelonLoader includes [Harmony](https://github.com/pardeike/Harmony) by Andreas Pardeike, [MonoMod](https://github.com/MonoMod/MonoMod), [Cecil](https://github.com/jbevain/cecil) by Jb Evain and [Mono](https://www.mono-project.com/). The distribution also includes AssetRipper.VersionUtilities, AssetsTools.NET, bHapticsLib, IndexRange, Tomlet, ValueTupleBridge and WebSocketDotNet.

## Windows local server

- [CPython 3.13.12](https://www.python.org/downloads/release/python-31312/) by the Python Software Foundation and contributors, [websockets 15.0.1](https://github.com/python-websockets/websockets/tree/15.0.1) by Aymeric Augustin and contributors, and [SQLite](https://sqlite.org/) for local saves. See Runtime/LICENSE.txt and the websockets distribution licenses.
- [nginx](https://nginx.org/) and its bundled OpenSSL, PCRE and zlib libraries. See LocalServer/Nginx/docs for their license texts.

## Platform and build tools

- Microsoft .NET Framework, Windows Forms, Visual C++ runtime and PowerShell on Windows. [Wine](https://www.winehq.org/) by WineHQ contributors runs the Windows game on Linux. Linux installation also uses Python.
- [PyInstaller](https://pyinstaller.org/) packages the upstream launchers, which use Tcl/Tk through Python's tkinter. [Pillow](https://python-pillow.org/) generates the installation artwork and mod assets at build time.
- [Internet Archive](https://archive.org/details/gwent-0.9.24.3.432) hosts the optional community game archive. [GitHub](https://github.com/11thanh2233/GWENT-Beta-Restoration) hosts source code and releases.

See Apache-2.0.txt for the Apache license. The upstream launcher contains shared test material. Never grant system trust to a certificate with a publicly available private key.
