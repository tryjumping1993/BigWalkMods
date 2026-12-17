"""Offline fixtures and tests against the development host only."""
import csv, math, re, struct, sys, time
from pathlib import Path
import bench, pipeline
from record.client import request, standing

def offline():
    from snow.savefixture import parse
    state={n:dict(pack='p',definition='d') for n in ('TheTree','WinterIsle','BigAir')}
    assert not pipeline.changes(state,state)
    stale={**state,'WinterIsle':dict(pack='x')}
    assert list(pipeline.changes(stale,state))==['WinterIsle','BigAir','TheTree']
    assert list(pipeline.changes({**state,'BigAir':{}},state))==['BigAir']
    assert pipeline.ordered(pipeline.definitions()).index('WinterIsle') < pipeline.ordered(pipeline.definitions()).index('TheTree')
    fixture=b'BWSN'+struct.pack('<i',1)+b'\x04test'+struct.pack('<didii',4.,2,9.,0,1)+struct.pack('<iiIi',0,2,3,4)+b'test'
    assert parse(fixture)['uid']=='test'
    for cut in [1,12,28,len(fixture)-1]:
        try: parse(fixture[:cut])
        except (AssertionError,IndexError,struct.error): continue
        raise AssertionError('Truncated checkpoint accepted')
    t=bench.trace("[start] +2.00 s: a 120 ms frame; Winter Walk's part 9.3 ms\nstart fade released 7.5 s after")
    assert t['frames_over_50']==1 and t['release_s']==7.5 and t['worst_driver_ms']==9.3
    assert len(bench.check(dict(views={})))==12
    print('Build order, invalidation, save fixtures and report parsing passed')

def get(field):
    return request('get?path=WinterWalk.'+field).partition(' = ')[2].strip()

def setfield(field,v):
    text=str(v).lower() if str(v).lower() in ('true','false') else str(v)
    result=request('set?path=WinterWalk.'+field+'&value='+text)
    if text in ('true','false') and result.strip().split(' = ')[-1].lower()!=text:
        raise RuntimeError('Companion rejected '+field+'='+text)
    if not result.startswith('set '): raise RuntimeError(result)

def wait(field,word):
    for _ in range(900):      # (a much-used test save sends its snow for five minutes and more, at 32 KB a second)
        value=get(field)
        if word in value: print(field,value); return value
        time.sleep(1)
    raise RuntimeError(field+' expected '+word+', got '+value)

def player():
    values=re.findall(r'-?\d+\.\d+',request('player').splitlines()[0])
    if len(values)<3: raise ValueError('No player position')
    return tuple(map(float,values[:3]))

def ride():
    fields=['Prototype','Straight','TestWeave','TestPush','TestWeavePeriod']
    old={f:get('SkiDriver.'+f) for f in fields}
    def change(f,v): setfield('SkiDriver.'+f,v)
    if get('SkiDriver.Gear')!='0': raise RuntimeError('Put down riding gear before testing')
    request('render?awake=1')
    issues=[]
    try:
        for prototype in (False,True):
            for gear in (1,2):
                change('Gear',0)
                change('Prototype',prototype)
                assert get('SkiDriver.Prototype')==str(prototype)
                change('Straight',True)
                change('TestWeave',0)
                change('TestWeavePeriod',3.4)
                change('TestPush',1)
                x,z=-1610,-1460
                ground=request(f'ground?x={x}&z={z}&all=1')
                y=float(re.search(r'ground: (-?[\d.]+)',ground)[1])
                request(f'teleport?x={x}&y={y+1.5}&z={z}&yaw=77')
                time.sleep(3.5)
                standing()
                start=player()
                change('Gear',gear)
                speeds=[]; lands=0; air=0
                name=f'ride-{int(prototype)}-{gear}'
                with (pipeline.ROOT/'logs'/(name+'.csv')).open('w',newline='') as stream:
                    out=csv.writer(stream)
                    out.writerow('seconds x y z displacement speed accel radius slip airtime impact landings lateral skid'.split())
                    t0=time.monotonic()
                    events=[(2,'TestPush',0),(3,'TestWeave',24),(6,'TestJump',True),(9,'TestWeave',0),(10,'TestPush',-1)]
                    while (t:=time.monotonic()-t0)<13:
                        if events and t>=events[0][0]:
                            _,key,value=events.pop(0)
                            change(key,value)
                        p=player()
                        sample=get('SkiDriver.Sample')
                        if sample:
                            numbers=list(map(float,sample.split(',')))
                            assert len(numbers)==9 and all(map(math.isfinite,numbers))
                            speeds.append(numbers[0]); lands=max(lands,numbers[6]); air=max(air,numbers[4])
                            out.writerow([round(t,3),*p,math.dist(p,start),*numbers])
                        time.sleep(.12)
                distance=math.dist(player(),start)
                print(name,'travel',round(distance,1),'peak',max(speeds,default=0),'landings',lands,'air',air,get('SkiDriver.State'),flush=True)
                if distance<25 or max(speeds,default=0)<6 or not lands: issues.append(name)
                change('Gear',0)
                time.sleep(.5)
                assert get('Driven.By')!='ski','Mover was not released'
    finally:
        change('Gear',0)
        change('TestJump',False)
        for f,v in old.items(): change(f,v)
    if issues: raise RuntimeError('Review '+str(issues))

def smoke():
    assert 'released' in get('StartFade.State') and 'limit' not in get('StartFade.State')
    wait('SharedIds.State','host:')
    setfield('SharedIds.TestSelf',12)
    result=wait('SharedIds.Last','0 still differ')
    assert 'moved 12 back' in result
    setfield('SnowTrails.RoundTrip','')
    setfield('SnowTrails.TestPeer',True)
    wait('SnowTrails.RoundTrip','copy is the same as the host')
    setfield('SnowTrails.TestCheckpoint',True)
    request('teleport?puzzle=TheTree'); time.sleep(4)
    standing()
    start=player()
    request('press?action=moveY&value=1&ms=2400')
    time.sleep(.3)
    assert math.dist(start,player())>.5,'Player stuck'
    for action in ('start','stop'):
        print(request('puzzle?name=BigAir&do='+action))
    before=int(get('StartFade.Builds'))
    print(request('reload',180))
    for _ in range(45):
        time.sleep(1)
        if int(get('StartFade.Builds'))>before: break
    else: raise RuntimeError('No SDK rebuild')
    wait('SharedIds.State','host:')
    print('Reload and synchronization smoke test passed')

if __name__=='__main__':
    if sys.argv[1]=='offline': offline()
    else:
        if request('testwalk').strip()!='BWM Test': raise RuntimeError('Requires BWM Test')
        {'game':smoke,'ride':ride}[sys.argv[1]]()
