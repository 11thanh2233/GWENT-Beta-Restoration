"""Make a private self-contained game import from a verified local installation."""
from pathlib import Path
import hashlib, shutil, struct, sys, zipfile

setup, game, target = map(Path, sys.argv[1:])
target.parent.mkdir(parents=True, exist_ok=True)
tmp = target.with_suffix('.partial')
manifest = Path(__file__).with_name('client.sha256')
with tmp.open('xb') as output:
    with setup.open('rb') as source:
        shutil.copyfileobj(source, output)
    size = output.tell()
    with zipfile.ZipFile(output, 'w') as archive:
        for line in manifest.read_text(encoding='utf-8-sig').splitlines():
            name = line[66:]
            h = hashlib.sha256()
            with (game/name).open('rb') as src, archive.open(name, 'w') as dst:
                while block := src.read(1024*1024):
                    h.update(block)
                    dst.write(block)
            if h.hexdigest() != line[:64]:
                raise ValueError(name)
    output.write(struct.pack('<Q', size))
tmp.rename(target)
