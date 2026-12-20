"""Install GWENT Beta and the restoration mod for an existing Wine environment."""
import argparse
from pathlib import Path
import platform
import shutil
import sys
import tempfile
import zipfile

from download import fetch, URL
from import_game import install

GAME = "GWENT-0.9.24.3.432"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    group = parser.add_mutually_exclusive_group()
    group.add_argument("--download", action="store_true", help="Download the original game from archive.org")
    group.add_argument("--source", type=Path, help="Original game ZIP, folder or Gwent.exe")
    parser.add_argument("--destination", type=Path, default=Path.home() / "Games" / "GWENT Beta")
    parser.add_argument("--name")
    args = parser.parse_args()
    if sys.platform != "linux" or platform.machine() != "x86_64":
        parser.error("Requires Linux x86-64")
    print("Installs files only. Playing requires Wine and a compatible server. The upstream launcher can change DNS and network settings.")
    dest = args.destination.expanduser().absolute()
    if dest.exists() or dest.is_symlink():
        parser.error("Choose a new --destination to preserve existing saves.")
    if not args.source and not args.download:
        print("Public archive (2.43 GB):", URL)
        args.download = input("Download it? [y/N] ").lower() in ("y", "yes")
        if not args.download:
            args.source = Path(input("Path to original ZIP or Gwent.exe: ").strip().strip('"'))
    name = (args.name if args.name is not None else input("Display name [Solo]: ") or "Solo").strip()
    if not 1 <= len(name) <= 16 or not name[0].isalnum() or any(
            ord(c) > 65535 or not (c.isalnum() or c in " ._-") for c in name):
        parser.error("Use 1-16 letters, numbers, spaces, periods, underscores or hyphens. Start with a letter or digit.")
    dest.parent.mkdir(parents=True, exist_ok=True)
    if shutil.disk_usage(dest.parent).free < (7 if args.download else 4)*1024**3:
        parser.error("Free 7 GiB for download or 4 GiB for local import.")
    source = fetch(dest.parent) if args.download else args.source.expanduser().resolve()
    with tempfile.TemporaryDirectory(dir=dest.parent) as tmp:
        root = Path(tmp) / "install"
        game = root / GAME
        with zipfile.ZipFile(sys.argv[0]) as archive:
            for entry in archive.infolist():
                if entry.filename.startswith("bundle/"):
                    archive.extract(entry, tmp)
        (Path(tmp) / "bundle").rename(root)
        print("Checking and importing 917 files...", flush=True)
        install(source, game, root / "client.sha256")
        (game / "UserData/Rivals/display-name.txt").write_text(name, encoding="utf-8")
        (root / "GwentBetaLauncher-Linux").chmod(0o755)
        if dest.exists():
            raise FileExistsError(dest)
        root.rename(dest)
    print("Installed in", dest)
    print("Select this game directory in your compatible launcher:", dest / GAME)
    if not shutil.which("wine"):
        print("Wine was not found on PATH. Install Wine using your distribution before playing.")


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError, KeyError, zipfile.BadZipFile, EOFError) as error:
        sys.exit(f"Installation stopped: {error}")
