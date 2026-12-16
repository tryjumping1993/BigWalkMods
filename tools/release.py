"""Pack only declared inputs. Verify a ZIP independently of the staging directory."""
import hashlib, json, subprocess, sys, zipfile
from pathlib import Path
from pipeline import ROOT, WW, PACKS, DATA, definitions, TUTORIAL, sha

install=ROOT/'tools/install'
manifest='manifest.json'
support='Install.cmd Uninstall.cmd Send-Logs.cmd Install.ps1 Uninstall.ps1 Send-Logs.ps1 Install-Common.ps1 Transaction.ps1 README.txt THIRD-PARTY-NOTICES.txt CHANGELOG.txt'.split()
dependencies={'BigPuzzleSDK':'0.1.7','BepInEx':'6.0.0-be.788','Unity':'6000.3.17f1'}

def runtime():
    return json.loads((install/'runtime.json').read_text())

def copies():
    for name in runtime():
        yield ROOT/'profile'/name,name
    for n in sorted(set(definitions())-{TUTORIAL}):
        yield PACKS/(n+'.puzzlepack'),'BepInEx/plugins/BigChristmasWalk/'+n+'.puzzlepack'
    yield PACKS/'WinterWalkScripts.dll','BepInEx/plugins/BigChristmasWalk/WinterWalkScripts.dll'
    for name in ['WinterWalk.dll','WinterWalk.graphics']+['WinterIsle.'+suffix for suffix in DATA]:
        yield WW/name,'BepInEx/plugins/WinterWalk/'+name

def expected():
    payload={name for _,name in copies()} | {'winhttp.dll','.doorstop_version','doorstop_config.ini',
            'BepInEx/config/BepInEx.cfg','BepInEx/plugins/WinterWalk/version.txt'}
    return {'payload/'+n for n in payload} | set(support) | {'version.txt'} | {
        f.relative_to(install).as_posix() for f in (install/'licenses').glob('*.txt')}

def stage(directory,version):
    import shutil
    pinned=runtime()
    for src,name in copies():
        if name in pinned and sha(src)!=pinned[name]: raise ValueError('Runtime changed: '+name)
        dest=directory/'payload'/name
        dest.parent.mkdir(parents=True,exist_ok=True)
        shutil.copyfile(src,dest)
    for n in support: shutil.copyfile(install/n,directory/n)
    shutil.copytree(install/'licenses',directory/'licenses')
    for p in ('version.txt','payload/BepInEx/plugins/WinterWalk/version.txt'):
        (directory/p).write_text(version+'\n',encoding='ascii')
    hashes={n:sha(directory/n) for n in sorted(expected())}
    meta=dict(schema=1,version=version,commit=subprocess.check_output(['git','rev-parse','HEAD'],cwd=ROOT,text=True).strip(),
              dirty=bool(subprocess.check_output(['git','status','--porcelain'],cwd=ROOT)),
              dependencies=dependencies,files=hashes)
    (directory/manifest).write_text(json.dumps(meta,indent=2),encoding='ascii')

def verify(file):
    with zipfile.ZipFile(file) as z:
        files=[i.filename.replace('\\','/') for i in z.infolist() if not i.is_dir()]
        if len(set(p.lower() for p in files))!=len(files): raise ValueError('Duplicate entries')
        prefix=file.stem+'/'
        names={i.filename.replace('\\','/'):i for i in z.infolist() if not i.is_dir()}
        if set(files)!={prefix+k for k in expected()|{manifest}}: raise ValueError('Missing or undeclared release file')
        meta=json.loads(z.read(names[prefix+manifest]))
        if meta['schema']!=1 or meta['dependencies']!=dependencies or set(meta['files'])!=expected():
            raise ValueError('Unknown manifest schema, dependencies or file list')
        if 'BigChristmasWalk-'+meta['version']!=file.stem: raise ValueError('ZIP version mismatch')
        for path,digest in meta['files'].items():
            with z.open(names[prefix+path]) as f:
                if hashlib.file_digest(f,'sha256').hexdigest()!=digest: raise ValueError('Bad hash '+path)
            if path.endswith('/version.txt') or path=='version.txt':
                if z.read(names[prefix+path]).decode().strip()!=meta['version']: raise ValueError('Version mismatch')
        for name,digest in runtime().items():
            if meta['files']['payload/'+name]!=digest: raise ValueError('Unpinned runtime '+name)
        print('Verified',file,len(files),'files, commit',meta['commit'],'dirty',meta['dirty'],'SHA256',sha(file))

if __name__=='__main__':
    if sys.argv[1]=='stage': stage(Path(sys.argv[2]),sys.argv[3])
    else: verify(Path(sys.argv[2]))
