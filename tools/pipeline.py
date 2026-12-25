"""Build receipts and preflight checks. Run via bwm.ps1."""
from pathlib import Path
import hashlib, json, sys, re, shutil, zipfile, subprocess
from graphlib import TopologicalSorter

ROOT = Path(__file__).resolve().parents[1]
U = ROOT/'unity'
A = U/'Assets'
PLUGINS = ROOT/'profile/BepInEx/plugins'
PACKS = PLUGINS/'BigPuzzleSDK'
WW = PLUGINS/'WinterWalk'
DATA = 'boughs coast dresscheck dressing drifts glow lamps mineline railline scatter snowclimate tickets'.split()
GRAPHICS = ('BwmBounce','BwmBounceRT','BwmExtraFrame','BwmHeat','BwmFireGlow','BwmSunShafts','BwmFrost')      # (Winter Walk's own shaders, in no pack: bwm.ps1 graphics)
GRAPHICS_INCLUDES = ('BwmSunShadowKeywords.hlsl',)      # (screen-passes) what those include of ours: a change there is a change to the bundle too (BwmSunShafts)
RECEIPT = ROOT/'logs/build-receipt.json'
ISLE = 'WinterIsle'
TUTORIAL = 'BwmTutorial'
# The summit's restaurants are a build flag (unity/Assets/Editor/Puzzles/SummitTerrace.cs): the environment variable
# BWM_RESTAURANT is Both (the default: each on a terrace of its own), LaCarreta or CastIronPizza. One that is left out is no puzzle of the build:
# it is not built, checked or shipped. Each has its own painted textures, which are its inputs alone.
RESTAURANTS = {'LaCarreta': dict(art=['carreta_art.py','pizzeria_art.py'], textures='Carreta'),
               'CastIronPizza': dict(art=['pizzeria_art.py','pizzeria_logo.py','art/cast-iron-logo.png'], textures='Pizzeria')}

BOTH = 'Both'
EDITIONS = [BOTH, *RESTAURANTS]
# what a players' zip's version ends in, by what stands on the summit (Package.ps1 adds it, release.py checks it)
SUFFIX = {BOTH: '', 'LaCarreta': '-lc', 'CastIronPizza': '-cip'}

def restaurant():
    import os
    name = (os.environ.get('BWM_RESTAURANT') or BOTH).strip()
    for n in EDITIONS:
        if n.lower() == name.lower(): return n
    raise ValueError('BWM_RESTAURANT must be one of '+', '.join(EDITIONS))

def definitions(which=None):
    out = {}
    which = which or restaurant()
    for f in sorted((A/'Editor/Puzzles').glob('*.cs')):
        for name in re.findall(r'override\s+string\s+Name\s*=>\s*"(\w+)"', f.read_text(encoding='utf-8-sig')):
            if name in out:
                raise ValueError('Duplicate puzzle '+name)
            if name in RESTAURANTS and which != BOTH and name != which: continue
            out[name] = f
    if ISLE not in out or len(out) < 2:
        raise ValueError('Puzzle definitions unavailable')
    return out

def ordered(names):
    return list(TopologicalSorter({n: () if n in (ISLE,TUTORIAL) else (ISLE,) for n in sorted(names)}).static_order())

def sha(f):
    # (read in blocks rather than hashlib.file_digest, which Python 3.10 lacks: the laptop's numpy pins want 3.10)
    h = hashlib.sha256()
    with f.open('rb') as stream:
        for block in iter(lambda: stream.read(1 << 20), b''): h.update(block)
    return h.hexdigest()

# Git rewrites the line endings of text files as branches are switched: the same text is the same input.
TEXT = {'.cs','.shader','.hlsl','.json','.py','.ps1','.meta','.strings','.txt','.csproj','.asmdef','.mat','.asset','.unity'}

def fingerprint(paths):
    h = hashlib.sha256()
    for f in sorted(set(paths)):
        if f.is_file():
            h.update(f.relative_to(ROOT).as_posix().encode())
            h.update(hashlib.sha256(f.read_bytes().replace(b'\r\n',b'\n')).digest() if f.suffix in TEXT else bytes.fromhex(sha(f)))
    return h.hexdigest()

def island_files():
    # (what the island's build writes. Not the dressing check's cache, which the game writes at the first walk after
    # an island build, nor the game's ticket list: with those counted, that first walk made every pack stale again,
    # and both are in the plugin's own stamp)
    return [WW/('WinterIsle.'+x) for x in DATA if x not in ('dresscheck','tickets')] + [U/'Land'/('WinterIsle.'+x) for x in ('land','lodge','mine')]

def plugin_stamp():
    return {'src':fingerprint([*ROOT.glob('winterwalk/*.cs'),*ROOT.glob('winterwalk/*.csproj'),
                               *ROOT.glob('winterwalk/WinterIsle.*'),ROOT/'winterwalk/WinterWalk.graphics']), 'dll':sha(WW/'WinterWalk.dll')}

def graphics_stamp():
    return {'src':fingerprint([A/'Shaders'/(n+'.shader') for n in GRAPHICS] + [A/'Shaders'/n for n in GRAPHICS_INCLUDES]), 'bundle':sha(ROOT/'winterwalk/WinterWalk.graphics')}      # (screen-passes) the includes too

def read():
    return json.loads(RECEIPT.read_text()) if RECEIPT.exists() else {}

def save(state):
    RECEIPT.parent.mkdir(exist_ok=True)
    tmp = RECEIPT.with_suffix('.tmp')
    tmp.write_text(json.dumps(state,indent=2))
    tmp.replace(RECEIPT)

def snapshot():
    defs = definitions()
    # Any definition referenced from another builder must invalidate its consumers.
    refs = '\n'.join(f.read_text(encoding='utf-8-sig') for f in (A/'Editor').rglob('*.cs'))
    refs = re.sub(r'(?m)^\s*//.*$', '', refs)      # (a comment that names another definition is not a use of it: one on Summit Shot's place made every pack stale)
    local = {f for f in defs.values() if f.stem != 'WinterIslePuzzle' and not re.search(r'\b'+f.stem+r'\s*\.', refs)}
    own_art = {ROOT/'tools'/a for r in RESTAURANTS.values() for a in r['art']}
    own_tex = [A/'Textures'/r['textures'] for r in RESTAURANTS.values()]
    both = {p for p in A.glob('Editor/Puzzles/*.cs') if re.search(r'override\s+string\s+Name\s*=>\s*"('+'|'.join(RESTAURANTS)+')"', p.read_text(encoding='utf-8-sig'))}
    common = [f for d in ('Editor','Shaders','PuzzleScripts','Audio','Textures','Settings','Resources')
              for f in (A/d).rglob('*') if f not in local and f not in both and f.name.split('.')[0] not in GRAPHICS and not any(t in f.parents for t in own_tex)]
    common.extend([*(p for p in U.glob('Land/Strings/*.strings') if p.stem not in RESTAURANTS),      # (the island bakes neither restaurant's)
                   *ROOT.glob('tools/*tex.py'),*(p for p in ROOT.glob('tools/*art.py') if p not in own_art),ROOT/'docs/puzzle-variety/howto.json',
                   *U.glob('Land/WinterIsle.*'), *(p for p in A.glob('Puzzles/*/site.json') if p.parent.name!=TUTORIAL),U/'ProjectSettings/BigWalkPuzzleIds.json',
                   *U.glob('Packages/*.json'), U/'ProjectSettings/ProjectVersion.txt'])
    shared = fingerprint(common)
    # A definition's file may hold other classes that another definition builds with (IceIsle in IceIslandPuzzle.cs): its stem is not
    # named there, so it is an input of those that name such a class.
    text = {f:f.read_text(encoding='utf-8-sig') for f in defs.values()}
    used = lambda f: [g for g in local if g!=f and any(c!=g.stem and re.search(r'\b'+c+r'\s*\.',text[f]) for c in re.findall(r'^public\s+(?:static\s+|sealed\s+|abstract\s+|partial\s+)*class\s+(\w+)',text[g],re.M))]
    which = restaurant()
    state = {}
    for n,f in defs.items():
        p = PACKS/(n+'.puzzlepack')
        mine = [f,*used(f)]
        if n in RESTAURANTS:      # both restaurants are parts of one class (the terrace and the helpers are shared), and each has its own art
            mine += [*both, *(ROOT/'tools'/a for a in RESTAURANTS[n]['art']), *(A/'Textures'/RESTAURANTS[n]['textures']).rglob('*')]
        state[n] = dict(shared=shared, definition=fingerprint(mine), pack=sha(p) if p.exists() else None)
        if re.search(r'\bSummitTerrace\s*\.\s*(BoothSign|IsCarreta|IsBoth|Restaurant|Has|LotOf)\b', text[f]): state[n]['restaurant'] = which      # (it goes by the flag: Island Gear's booths, the restaurants' lots)
    state[ISLE]['generated'] = fingerprint(island_files())
    state[ISLE]['scripts'] = fingerprint([PACKS/'WinterWalkScripts.dll'])
    return state

def changes(old,new):
    reasons = {}
    for n in ordered(new):
        if n == TUTORIAL: continue  # explicitly built only, never part of a release
        diff = [k for k,v in new[n].items() if old.get(n,{}).get(k)!=v]
        if not new[n]['pack']:
            diff.append('missing export')
        if ISLE in reasons and n not in (ISLE,TUTORIAL):
            diff.append('island prerequisite')
        if diff:
            reasons[n] = ', '.join(diff)
    return reasons

def validate():
    ids = json.loads((U/'ProjectSettings/BigWalkPuzzleIds.json').read_text(encoding='utf-8-sig'))['puzzles']
    if len({i['puzzleId'] for i in ids}) != len(ids):
        raise ValueError('Duplicate permanent puzzle ID')
    ids = {i['name']:i for i in ids}
    for n in sorted(definitions()):
        if n == TUTORIAL: continue
        folder = A/'Puzzles'/n
        i = ids[n]
        scene = folder/(n+'.unity')
        if not scene.exists() or i['objectKey'].split('-')[2] not in (folder/(n+'.unity.meta')).read_text():
            raise ValueError('Scene identity changed: '+n)
        site = json.loads((folder/'site.json').read_text())
        if not all(isinstance(site.get(k),(int,float)) for k in ('x','y','z')):
            raise ValueError('Missing coordinates: '+n)
        with zipfile.ZipFile(PACKS/(n+'.puzzlepack')) as z:
            data = json.loads(z.read('puzzle.json'))
            if data['puzzleId'] != i['puzzleId'] or data['rootName'] != n or z.getinfo('puzzle.bundle').file_size == 0:
                raise ValueError('Invalid pack: '+n)
    for f in [*island_files(),WW/'WinterWalk.dll', PACKS/'WinterWalkScripts.dll',
              PLUGINS/'markviews-BigPuzzleSDK/BigPuzzleSDK.dll', ROOT/'vendor/BigPuzzleSDK-0.1.7.unitypackage']:
        if not f.stat().st_size: raise ValueError('Empty file: '+str(f))
    print('Verified scene identities, sites, packs and runtime data.')

def main(cmd,args):
    if cmd=='doctor':
        import importlib.metadata as meta
        for line in (ROOT/'tools/requirements.txt').read_text().splitlines():
            name,v=line.split('==')
            if meta.version(name)!=v: raise ValueError('Install tools/requirements.txt: '+line)
        if not shutil.which('dotnet') or not shutil.which('git'): raise ValueError('Missing dotnet or git')
        print(sys.executable,subprocess.check_output(['dotnet','--version'],text=True).strip())
        for f in [PLUGINS.parent/'interop/Assembly-CSharp.dll',ROOT/'vendor/BigPuzzleSDK-0.1.7.unitypackage',
                  PLUGINS/'markviews-BigPuzzleSDK/BigPuzzleSDK.dll']:
            if not f.is_file(): raise ValueError('Missing '+str(f))
        if '6000.3.17f1' not in (U/'ProjectSettings/ProjectVersion.txt').read_text(): raise ValueError('Unity version mismatch')
        print('Project drive free: %.1f GiB' % (shutil.disk_usage(ROOT).free/2**30))
        return
    if cmd=='validate': return validate()
    if cmd=='names': print('\n'.join(sorted(set(definitions())-{TUTORIAL})));return
    old = read()
    if cmd=='plugin':
        old['plugin']=plugin_stamp()
        return save(old)
    if cmd=='graphics':
        old['graphics']=graphics_stamp()
        return save(old)
    now = snapshot()
    if cmd=='record':
        names = args[0].split(',') if args else [n for n in now if n != TUTORIAL]
        # Never certify unrelated outputs after a partial build.
        for name in names:
            n=next(n for n in now if n.lower()==name.strip().lower())
            if not now[n]['pack']: raise ValueError('No export for '+n)
            old.setdefault('packs',{})[n]=now[n]
        return save(old)
    if cmd not in ('plan','release'): raise ValueError(cmd)
    diff=changes(old.get('packs',{}),now)
    for n,reason in diff.items(): print(n+' '+reason)
    if cmd=='release':
        validate()
        other = [n for n in RESTAURANTS if restaurant() not in (BOTH, n) and (PACKS/(n+'.puzzlepack')).exists()]
        if other: raise ValueError('The other restaurant\'s pack is in the profile too: '+other[0]+'. Run build-changed.')
        if old.get('graphics')!=graphics_stamp():
            raise ValueError('Winter Walk\'s own shaders are newer than WinterWalk.graphics. Run bwm.ps1 graphics.')
        if diff or old.get('plugin')!=plugin_stamp():
            raise ValueError('Stale build. Run build-changed and companion before packaging.')

if __name__=='__main__':
    main(sys.argv[1],sys.argv[2:])
