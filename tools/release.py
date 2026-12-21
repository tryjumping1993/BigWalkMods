"""Pack only declared inputs. Verify a ZIP independently of the staging directory."""
import hashlib, json, subprocess, sys, zipfile
from pathlib import Path
from pipeline import ROOT, WW, PACKS, DATA, definitions, TUTORIAL, sha, restaurant, RESTAURANTS, EDITIONS, SUFFIX

install=ROOT/'tools/install'
manifest='manifest.json'
support='Install.cmd Uninstall.cmd Send-Logs.cmd Install.ps1 Uninstall.ps1 Send-Logs.ps1 Install-Common.ps1 Transaction.ps1 README.txt THIRD-PARTY-NOTICES.txt CHANGELOG.txt'.split()
dependencies={'BigPuzzleSDK':'0.1.7','BepInEx':'6.0.0-be.788','Unity':'6000.3.17f1'}

def runtime():
    return json.loads((install/'runtime.json').read_text())

# 'which': the summit's restaurant in this zip (pipeline.restaurant() while staging; what the manifest says while verifying)
def copies(which=None):
    for name in runtime():
        yield ROOT/'profile'/name,name
    for n in sorted(set(definitions(which))-{TUTORIAL}):
        yield PACKS/(n+'.puzzlepack'),'BepInEx/plugins/BigChristmasWalk/'+n+'.puzzlepack'
    yield PACKS/'WinterWalkScripts.dll','BepInEx/plugins/BigChristmasWalk/WinterWalkScripts.dll'
    for name in ['WinterWalk.dll','WinterWalk.graphics']+['WinterIsle.'+suffix for suffix in DATA]:
        yield WW/name,'BepInEx/plugins/WinterWalk/'+name

def expected(which=None):
    payload={name for _,name in copies(which)} | {'winhttp.dll','.doorstop_version','doorstop_config.ini',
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
    # What's new is one file for every edition's zip: a paragraph between a line "[only Both]" (or "[only LaCarreta]",
    # "[only Both CastIronPizza]" ...) and a line "[end]" is kept in the zips of the editions named, and the marks are taken out.
    log=directory/'CHANGELOG.txt'
    crlf=b'\r\n' in log.read_bytes()
    kept,keep=[],True
    for line in log.read_text(encoding='utf-8').splitlines():
        mark=line.strip()
        if mark.startswith('[only ') and mark.endswith(']'):
            named=mark[6:-1].split()
            if not named or any(n not in EDITIONS for n in named): raise ValueError('CHANGELOG.txt: unknown edition in '+mark)
            keep=restaurant() in named
        elif mark=='[end]': keep=True
        elif keep: kept.append(line)
    if not keep: raise ValueError('CHANGELOG.txt: an [only ...] block is not closed')
    log.write_bytes(('\r\n' if crlf else '\n').join(kept+['']).encode('utf-8'))
    shutil.copytree(install/'licenses',directory/'licenses')
    for p in ('version.txt','payload/BepInEx/plugins/WinterWalk/version.txt'):
        (directory/p).write_text(version+'\n',encoding='ascii')
    hashes={n:sha(directory/n) for n in sorted(expected())}
    meta=dict(schema=1,version=version,commit=subprocess.check_output(['git','rev-parse','HEAD'],cwd=ROOT,text=True).strip(),
              dirty=bool(subprocess.check_output(['git','status','--porcelain'],cwd=ROOT)),
              dependencies=dependencies,restaurant=restaurant(),files=hashes)
    (directory/manifest).write_text(json.dumps(meta,indent=2),encoding='ascii')

def verify(file):
    with zipfile.ZipFile(file) as z:
        files=[i.filename.replace('\\','/') for i in z.infolist() if not i.is_dir()]
        if len(set(p.lower() for p in files))!=len(files): raise ValueError('Duplicate entries')
        prefix=file.stem+'/'
        names={i.filename.replace('\\','/'):i for i in z.infolist() if not i.is_dir()}
        meta=json.loads(z.read(names[prefix+manifest]))
        which=meta.get('restaurant','CastIronPizza')      # (zips from before the flag had the pizzeria)
        if which not in EDITIONS: raise ValueError('Unknown restaurant in the manifest')
        if set(files)!={prefix+k for k in expected(which)|{manifest}}: raise ValueError('Missing or undeclared release file')
        if meta['schema']!=1 or meta['dependencies']!=dependencies or set(meta['files'])!=expected(which):
            raise ValueError('Unknown manifest schema, dependencies or file list')
        # the version's ending names the edition (a La Carreta zip from before the endings, 2026.12.18-337c17f, has none)
        ending=next((e for e in ('-cip','-lc') if meta['version'].endswith(e)),'')
        if 'restaurant' in meta and ending!=SUFFIX[which] and not (which=='LaCarreta' and ending==''): raise ValueError('The version does not name its edition')
        if 'BigChristmasWalk-'+meta['version']!=file.stem: raise ValueError('ZIP version mismatch')
        for path,digest in meta['files'].items():
            with z.open(names[prefix+path]) as f:
                h=hashlib.sha256()      # (in blocks, not hashlib.file_digest: Python 3.10 lacks it)
                for block in iter(lambda: f.read(1<<20), b''): h.update(block)
                if h.hexdigest()!=digest: raise ValueError('Bad hash '+path)
            if path.endswith('/version.txt') or path=='version.txt':
                if z.read(names[prefix+path]).decode().strip()!=meta['version']: raise ValueError('Version mismatch')
        for name,digest in runtime().items():
            if meta['files']['payload/'+name]!=digest: raise ValueError('Unpinned runtime '+name)
        print('Verified',file,len(files),'files, commit',meta['commit'],'dirty',meta['dirty'],'restaurant',which,'SHA256',sha(file))

if __name__=='__main__':
    if sys.argv[1]=='stage': stage(Path(sys.argv[2]),sys.argv[3])
    else: verify(Path(sys.argv[2]))
