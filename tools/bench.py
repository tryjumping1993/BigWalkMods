"""Collect local benchmark data and compare matching scenarios via bwm.ps1."""
from pathlib import Path
from record.client import request
import json, os, platform, re, subprocess, sys, time

root=Path(__file__).resolve().parents[1]
logs=root/'logs'
sessions=Path(os.environ['USERPROFILE'])/'AppData/LocalLow/House House/Big Walk/WinterWalk-logs'

def trace(text):
    frames=[(float(t),int(ms),float(own)) for t,ms,own in re.findall(
        r"\[start\] \+([\d.]+) s: a (\d+) ms frame; Winter Walk's part ([\d.]+)",text)]
    release=re.search(r'start fade released (?:at the limit of )?([\d.]+) s',text)
    start=float(release[1]) if release else None
    return {'hardware':re.findall(r'^(?:GPU |screen |CPU affinity ).*',text,re.M)[:3],
            'release_s':start,'timeout':'start fade released at the limit' in text,
            'frames_over_50':sum(ms>50 for t,ms,_ in frames if t<=20),
            'worst_driver_ms':max((own for t,ms,own in frames if t<=20),default=None),
            'after_release_over_100':[(t,ms,own) for t,ms,own in frames if start and start<t<=start+60 and ms>100],
            'packs_ms':dict((n,int(t)) for n,t in re.findall(r"\[Puzzle\] Built '([^']+)' from .*? in (\d+) ms",text)),
            'memory_gb':[float(v) for v in re.findall(r'memory ([\d.]+) GB private',text)],
            'stages':[line.split('Winter Walk: ')[-1] for line in text.splitlines() if '[pack]' in line or 'dressed the island with' in line],
            'focus':re.findall(r'\[entry\] (.*)',text)}

def viewpoints(text):
    return {n:dict(fps=float(f),low=float(l),worst=float(w)) for n,f,l,w in re.findall(
        r'([wo]\d+)\s+fps\s+([\d.]+)\s+1% low\s+([\d.]+)\s+worst\s+([\d.]+)',text)}

def check(data,baseline=None):
    issues=[]
    if 'views' in data:
        views=data['views']
        for i in range(1,13):
            n='w'+str(i)
            if n not in views or views[n]['fps']<100: issues.append(n+' missing or below 100 fps')
            if baseline and n in views and n in baseline.get('views',{}) and views[n]['fps']<baseline['views'][n]['fps']*.95:
                issues.append(n+' regression >5% (repeat to confirm)')
    if 'positions' in data and len(set(p.split(' velocity')[0] for p in data['positions']))<2:
        issues.append('First-minute movement not observed')
    if 'entry' in data:
        e=data['entry']
        if e['timeout'] or not e['release_s']: issues.append('Missing or timed-out startup')
        if e['after_release_over_100']: issues.append('Review >100 ms frames after release for attribution')
        if baseline and 'entry' in baseline:
            b=baseline['entry']
            if e['frames_over_50']>b['frames_over_50']*.5: issues.append('Startup hitch target missed')
            if (e['release_s'] or 1000)>=(b['release_s'] or 0): issues.append('No startup improvement')
    return issues

def runps(script,*args):
    return subprocess.check_output(['powershell','-NoProfile','-File',str(root/'tools'/script),*args],
                                   text=True,errors='replace',cwd=root)

def latest():
    return max(sessions.glob('session-*.log'),key=lambda f:f.stat().st_mtime)

def sample(scenario,label):
    out=dict(commit=subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip(),
             dirty=bool(subprocess.check_output(['git','status','--porcelain'])),
             scenario=scenario,cpu=platform.processor(),timestamp=time.time(),label=label)
    if scenario=='startup':
        start=time.monotonic()
        print(runps('bwm.ps1','play'))
        out['host_command_s']=time.monotonic()-start
        for _ in range(65):
            if 'start fade released' in latest().read_text(errors='replace'): break
            time.sleep(.5)
        else: raise RuntimeError('No startup release')
        request('testwalk')
        request('render?awake=1')
        out['positions']=[]
        for _ in range(6):
            for direction in (1,-1):
                request('press?action=moveY&value=%s&ms=4500'%direction)
                time.sleep(.5)  # press waits for the requested interval
                out['positions'].append(request('player').splitlines()[0])
    if scenario in ('views','visits','soak'): request('testwalk')
    if scenario in ('startup','entry','soak'):
        if scenario=='soak':
            out['samples']=[request('perf?s=10') for _ in range(120)]
        f=latest()
        out.update(entry=trace(f.read_text(errors='replace')),session=f.name)
    elif scenario=='views':
        output=runps('perf/measure.ps1','-Island','winter','-Label',label)
        print(output)
        out.update(views=viewpoints(output),quality=4,summary=output.splitlines()[-2:])
    elif scenario in ('menu','vanilla'):
        out['launch']=runps('perf/startup.ps1','-Mode','install' if scenario=='menu' else 'vanilla','-Label',label)
        if 'menu never came' in out['launch']: raise RuntimeError(out['launch'])
    elif scenario=='visits':
        out['visits']={}
        for n in ('TheTree','SummitShot','CrystalCavern','CastIronPizza'):
            request('teleport?puzzle='+n)
            out['visits'][n]=request('perf?s=6')
    else: raise ValueError('Use startup, entry, views, visits, soak, menu or vanilla')
    if scenario not in ('menu','vanilla'):
        out['hardware']=re.findall(r'^(?:GPU |screen |CPU affinity ).*',latest().read_text(errors='replace'),re.M)[:3]
        out['graphics']=request('perf?s=2')
        out['cap']=request('get?path=UnityEngine.Application.targetFrameRate')
    return out

def path(label):
    if not re.fullmatch('[A-Za-z0-9_.-]+',label): raise ValueError('Invalid label')
    return logs/('bench-'+label+'.json')

def main(cmd,scenario,label,base=''):
    file=path(label)
    if cmd=='bench':
        data=sample(scenario or 'entry',label)
        file.write_text(json.dumps(data,indent=2))
    else:
        data=json.loads(file.read_text())
    baseline=json.loads(path(base).read_text()) if base else None
    if baseline and data['scenario']!=baseline['scenario']: raise ValueError('Mismatched scenarios')
    if cmd=='compare' and not baseline: raise ValueError('Provide -Baseline')
    issues=check(data,baseline)
    lines=[str(file), 'Findings: '+str(issues)]
    if baseline and 'views' in data:
        for n,m in data['views'].items():
            if n in baseline['views']:
                b=baseline['views'][n]
                lines.append('%s %.1f -> %.1f fps (%+.1f%%)'%(n,b['fps'],m['fps'],100*(m['fps']/b['fps']-1)))
    if baseline and 'entry' in data:
        for n in ('frames_over_50','release_s','worst_driver_ms'):
            lines.append(f"{n}: {baseline['entry'][n]} -> {data['entry'][n]}")

    for item in (baseline,data):
        if not item: continue
        lines.append(item['label']+' '+item['commit'][:9])
        if 'entry' in item:
            lines.append(str({k:v for k,v in item['entry'].items() if k not in ('packs_ms','stages','memory_gb','after_release_over_100')}))
            lines.append('Large frames after release: '+str(len(item['entry']['after_release_over_100'])))
        if 'views' in item: lines.append(str(item['views']))
    if 'entry' in data:
        mem=data['entry']['memory_gb']
        if mem: lines.append('Private GB, start, end and peak: %s %s %s'%(mem[0],mem[-1],max(mem)))
        lines.append('Most expensive packs: '+str(sorted(data['entry']['packs_ms'].items(),key=lambda row:-row[1])[:5]))
    if 'launch' in data: lines.append(data['launch'])
    if 'visits' in data: lines.append(str(data['visits']))
    print('\n'.join(lines))
    file.with_suffix('.txt').write_text('\n'.join(lines))
    if cmd=='compare' and issues: raise SystemExit(1)

if __name__=='__main__': main(*sys.argv[1:])
