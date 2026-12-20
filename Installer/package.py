"""Collect runtime dependencies from the build cache, never from a player save."""
from pathlib import Path
import sys, zipfile, shutil, hashlib

source, dest=map(Path,sys.argv[1:])
base=source/'LocalServer'
deps=Path('dist/deps')
def check(path,digest):
    if hashlib.sha256(path.read_bytes()).hexdigest()!=digest:
        raise ValueError('Unexpected dependency version '+str(path))
    return path
def copy(src,path):
    path.parent.mkdir(parents=True,exist_ok=True)
    shutil.copyfile(src,path)

for name,folder,digest in [
 ('python.zip','Runtime','76f238f606250c87c6beac75dccd35ee99070a13490555936abb6cb64ecce3d0'),
 ('websockets-15.0.1-py3-none-any.whl','Runtime','f7a866fbc1e97b5c617ee4116daaa09b722101d4a3c170c787450ba409f9736f'),
 ('MelonLoader.x64.zip','Game','147d79e2d61ffd4d1da2811162478d3e22764bc2c5c93fa2c7f0e47dc792b4d0')]:
    with zipfile.ZipFile(check(deps/name,digest)) as z:
        z.extractall(dest/folder)
(dest/'Runtime/python313._pth').write_text('python313.zip\n.\n../LocalServer/deploy\n')
copy(check(base/'GwentBetaRestorationMod/GwentBetaRestorationMod.dll','7f0c53ce28618dd15f2841413a4ab5b587a0eaf354e628b4888e8b06a98eedb4'),dest/'Game/Mods/GwentBetaRestorationMod.dll')
copy(check(source/'Restoration/GwentBetaLauncher.exe','8bffceff6e4e0de15d7f52b07eeaa0c9f3ccefde75ce9db8c4f5018232609160'),dest/'Restoration/GwentBetaLauncher.exe')
copy(check(base/'Nginx/nginx.exe','3afa73827884861284020b4b995a79eb2e88de63cb679a1ec27ebc26d0509e0e'),dest/'LocalServer/Nginx/nginx.exe')
for f in ('LICENSE','host_nginx.conf','Nginx/docs/LICENSE','Nginx/docs/OpenSSL.LICENSE','Nginx/docs/PCRE.LICENCE','Nginx/docs/zlib.LICENSE','Nginx/conf/mime.types'):
    copy(base/f,dest/'LocalServer'/f)
deploy=dest/'LocalServer/deploy'
for f in ('broker.py','db.py','extract_data_definitions.py','relay.py','run_local_server.py','server_host_main.py','setup_local_server.py','server.py'):
    copy(base/'deploy'/f,deploy/f)
for f in ('solo_history.py','solo_shop.py'):
    copy(Path('LocalServer/deploy')/f,deploy/f)
for f in ('card_definitions/prices','game/0.9.24_sWHdAdzgBlivTN7cfpTu/config.json','game/0.9.24_sWHdAdzgBlivTN7cfpTu/news.json','game/0.9.24_sWHdAdzgBlivTN7cfpTu/news/1/GOG/news.initial.en-us','shop/platforms/GOG/products','index.html','50x.html'):
    copy(base/'deploy/static'/f,deploy/'static'/f)
for name in ('client.sha256','import_game.py','download.py'):
    copy(Path('Installer')/name,deploy/name)
copy(Path('Installer/play.py'),deploy/'play.py')
copy(Path('Rivals/rewards.py'),dest/'Rivals/rewards.py')
# Allow local registration without opening sockets or accessing Windows configuration.
server=deploy/'server.py'
text=server.read_text(encoding='utf-8-sig')
pos=text.index('server = ThreadedHTTPServer(')
text=text[:pos]+"if __name__ == '__main__':\n"+''.join('    '+line+'\n' for line in text[pos:].splitlines())
server.write_text(text,encoding='utf-8')
for file in dest.rglob('*'):
    if file.suffix.lower() in ('.db','.sqlite','.log','.key','.crt','.pem','.pfx'):
        raise ValueError(file)



runner=deploy/'run_local_server.py'
runner.write_text(runner.read_text(encoding='utf-8-sig').replace('env["GWENT_CERT_DIR"] = os.path.abspath', 'env["GWENT_CERT_DIR"] = os.environ.get("GWENT_CERT_DIR") or os.path.abspath'),encoding='utf-8')
host=deploy/'server_host_main.py'
host.write_text(host.read_text(encoding='utf-8-sig').replace('abs(nginx_dir, "conf", "fake.', 'abs(os.environ["GWENT_CERT_DIR"], "fake.'),encoding='utf-8')
for name in ('NOTICE.md','Apache-2.0.txt'):
    copy(Path('Installer')/name,dest/name)

# Linux uses the same verified game import, mod and loader, with its own launcher.
import tarfile
payload=dest.parent/'payload'
if payload.is_dir():
    launcher=check(deps/'GwentBetaLauncher-LinuxVulkan.tar.gz','b3665782a311dba838d1d8fcfda520ad9170a0517decb39a7ab205f8f213c179')
    with zipfile.ZipFile(dest.parent/'Setup-Linux.pyz','w',zipfile.ZIP_DEFLATED) as app:
        for name in ('linux.py','download.py','import_game.py'):
            app.write(Path('Installer')/name,'__main__.py' if name=='linux.py' else name)
        with tarfile.open(launcher) as archive:
            app.writestr('bundle/GwentBetaLauncher-Linux',archive.extractfile('GwentBetaLauncher-Linux').read())
        for name in ('NOTICE.md','Apache-2.0.txt','client.sha256'):
            app.write(Path('Installer')/name,'bundle/'+name)
        app.write(base/'LICENSE','bundle/LocalServer/LICENSE')
        for folder in (dest/'Game',payload):
            for file in folder.rglob('*'):
                rel=file.relative_to(folder)
                if file.is_file() and rel.parts[0]!='LocalServer':
                    app.write(file,'bundle/GWENT-0.9.24.3.432/'+rel.as_posix())
