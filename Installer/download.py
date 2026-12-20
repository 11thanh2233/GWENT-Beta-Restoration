"""Resumable download of the original 0.9.24.3.432 archive."""
from pathlib import Path
import hashlib
import sys
from urllib.request import Request, urlopen

URL = "https://archive.org/download/gwent-0.9.24.3.432/Gwent%200.9.24.3.432.zip"
SIZE = 2428834206
SHA256 = "145cb314466fae0c8db0347875d2468f20d8281c3cee0fcdbe32758aee1235ff"


def fetch(folder, cancel=None):
    path = folder / "GWENT-0.9.24.3.432.zip"
    part = path.with_suffix(".zip.part")
    if path.is_symlink() or part.is_symlink():
        raise ValueError("Choose a different download folder")
    if not path.exists():
        offset = part.stat().st_size if part.exists() else 0
        if offset > SIZE:
            raise ValueError("Unexpected partial file size. Move the .part file aside.")
        if offset < SIZE:
            req = Request(URL, headers={"Range": f"bytes={offset}-"} if offset else {})
            with urlopen(req, timeout=60) as response:
                if not response.url.startswith("https://"):
                    raise ValueError("Expected an HTTPS download")
                if response.status == 206:
                    if response.headers.get("Content-Range") != f"bytes {offset}-{SIZE-1}/{SIZE}":
                        raise ValueError("Unexpected download range")
                elif response.status == 200:
                    offset = 0
                else:
                    raise ValueError("Download unavailable")
                with part.open("ab" if offset else "wb") as output:
                    last = -1
                    while block := response.read(1024*1024):
                        if cancel and cancel.exists():
                            raise InterruptedError("Select the same folder to resume.")
                        offset += len(block)
                        if offset > SIZE:
                            raise ValueError("Unexpected archive size")
                        output.write(block)
                        percent = offset * 100 // SIZE
                        if percent != last:
                            print(f"Downloading GWENT Beta from archive.org  {percent}%", flush=True)
                            last = percent
        if part.stat().st_size != SIZE:
            raise ValueError("Incomplete download. Run setup again to resume.")
    candidate = path if path.exists() else part
    print("Checking archive SHA-256...", flush=True)
    digest = hashlib.sha256()
    with candidate.open("rb") as f:
        while block := f.read(4*1024*1024):
            if cancel and cancel.exists():
                raise InterruptedError("Select the same folder to resume.")
            digest.update(block)
    if digest.hexdigest() != SHA256:
        raise ValueError(f"Checksum failed. Move {candidate.name} aside and retry.")
    if candidate == part:
        if path.exists():
            raise FileExistsError(path)
        part.rename(path)
    return path


if __name__ == "__main__":
    fetch(Path.cwd().parent, Path("cancel"))
