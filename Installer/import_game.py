"""Import a vanilla beta ZIP or installation into a new private directory."""
import hashlib
from pathlib import Path
import shutil,sys,zipfile

def install(src,game,manifest_path=None):
    manifest=(manifest_path or Path(__file__).with_name('client.sha256')).read_text(encoding='utf-8-sig')
    wanted={line[66:]:line[:64] for line in manifest.splitlines()}
    if len(wanted)!=917:raise ValueError('Incomplete client manifest')
    if src.name.lower()=='gwent.exe':src=src.parent
    archive=None
    if not src.is_dir():
        archive=zipfile.ZipFile(src)
        keys=[name[:-9] for name in archive.namelist() if name.split('/')[-1]=='Gwent.exe']
        if len(keys)!=1:raise ValueError('Expected one Gwent.exe inside the ZIP')
        prefix=keys[0]
    try:
        for i,(name,digest) in enumerate(wanted.items(),1):
            path=game/name
            if not path.resolve().is_relative_to(game.resolve()):raise ValueError(name)
            if archive:
                member=archive.getinfo(prefix+name)
                if member.file_size>2**31:raise ValueError(name)
                stream=archive.open(member)
            else:stream=(src/name).open('rb')
            with stream:
                path.parent.mkdir(parents=True,exist_ok=True)
                h=hashlib.sha256()
                with path.open('xb') as output:
                    while block:=stream.read(1024*1024):
                        h.update(block)
                        output.write(block)
                if h.hexdigest()!=digest:raise ValueError('Wrong build or changed file - '+name)
            if i%10==0 or i==len(wanted):
                print(f"Verifying game files  {i} / {len(wanted)}    {i*100//len(wanted)}%",flush=True)
    finally:
        if archive:archive.close()

if __name__=='__main__':
    install(Path(sys.argv[1]),Path(sys.argv[2]))
