"""Create a local profile without contacting another player or a remote API."""
from pathlib import Path
import io, json, os, subprocess, sys, time, socket
here=Path(__file__).resolve().parent
root=here.parents[1]
game=root/'GWENT-0.9.24.3.432'
data=here/'data'
os.environ.update(GWENT_DATA_DIR=str(data),GWENT_SERVER_IP='127.0.0.1',GWENT_USE_SQLITE='1',GWENT_SERVER_HOST='127.0.0.1')

def prepare():
    import setup_local_server as setup
    dest=data/'Data_definitions'
    dest.mkdir(parents=True,exist_ok=True)
    setup.run_extractor(str(game),str(dest))
    setup.ensure_static(str(data))
    setup.ensure_rewards()
    setup.write_run_config(str(data),'127.0.0.1')
    import server,db,websockets
    user=db.get_user_by_username('Solo')
    if not user:
        body=json.dumps(dict(username='Solo',full_collection=True)).encode()
        result={}
        req=object.__new__(server.GwentHandler)
        req.path='/register'
        req.headers={'Content-Length':str(len(body))}
        req.rfile=io.BytesIO(body)
        req.send_json=lambda obj,status=200:result.update(obj)
        req.do_POST()
        if 'id' not in result:raise RuntimeError('Could not initialize the Solo account')
        user=db.get_user_by_username('Solo')
        profile=db.load_data(user['id'])
        if not profile['decks'] or not profile['cards']:raise RuntimeError('Missing starter data')
        profile.update(level=100,experience=server.XP_MAX_TOTAL)
        db.save_data(profile,user['id'])
    print('Local profile ready')

def play():
    import db
    db.init_db()
    user=db.get_user_by_username('Solo')
    if not user:raise RuntimeError('Run Setup again to create the local account')
    location=here.parent/'bridge-folder.txt'
    bridge=Path(location.read_text(encoding='utf-8-sig')) if location.exists() else here.parent/'Nginx/conf'
    os.environ['GWENT_CERT_DIR']=str(bridge)
    for f in ('fake.crt','fake.key'):
        if not (bridge/f).is_file():
            raise RuntimeError('This PC needs a compatible local TLS bridge. See the release notes.')
    ports=(443,7777,8443,8444,8445,8446,8447)
    def listening(port):
        with socket.socket() as s:
            s.settimeout(.15)
            return s.connect_ex(('127.0.0.1',port))==0
    if any(map(listening,ports)):raise RuntimeError('Close any other local game server before starting.')
    folder=Path.home()/'AppData/LocalLow/CDProjektRED/Gwent/Gwent Beta Launcher'
    folder.mkdir(parents=True,exist_ok=True)
    settings={'users.json':[dict(username='Solo',id=user['id'])],
              'gwent_launcher.json':dict(username='Solo',user_id=user['id'],server_ip='127.0.0.1',gwent_path=str(game))}
    previous={}
    recovery=here/'launcher-restore'
    if recovery.exists():raise RuntimeError('Restore the previous launcher settings from LocalServer/deploy/launcher-restore before starting again.')
    subprocess.run([sys.executable,'-B',str(root/'Rivals/rewards.py')],check=True)
    proc=subprocess.Popen([sys.executable,'-B',str(here/'run_local_server.py')],cwd=here.parent)
    try:
        for _ in range(90):
            if proc.poll() is not None:raise RuntimeError('Local server stopped. Check the log.')
            if all(map(listening,ports)):break
            time.sleep(.4)
        else:raise RuntimeError('Local server startup timed out.')
        recovery.mkdir()
        for k,v in settings.items():
            path=folder/k
            previous[path]=path.read_bytes() if path.exists() else None
            if previous[path] is not None:(recovery/k).write_bytes(previous[path])
            path.write_text(json.dumps(v),encoding='utf-8')
        subprocess.run(['powershell.exe','-NoProfile','-NonInteractive','-Command',
            "Start-Process -FilePath '.\\GwentBetaLauncher.exe' -Verb RunAs -Wait -ErrorAction Stop"],cwd=root/'Restoration',check=True)
    finally:
        for path,old in previous.items():
            if old is None:path.unlink(missing_ok=True)
            else:path.write_bytes(old)
        if recovery.exists():
            for k in settings:(recovery/k).unlink(missing_ok=True)
            recovery.rmdir()
        (here/'solo.stop').touch()
        proc.wait(timeout=25)

if __name__=='__main__':
    if sys.argv[1:] == ['prepare']:prepare()
    elif sys.argv[1:] == ['play']:play()
    else:raise SystemExit('Expected prepare or play')
