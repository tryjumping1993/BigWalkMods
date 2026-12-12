"""Local companion transport shared by recordings and tests."""
import time, urllib.request
from urllib.parse import quote

def request(q,t=60):
    with urllib.request.urlopen("http://127.0.0.1:17361/"+q, timeout=t) as r:
        result=r.read().decode()
    if result.startswith(("ERROR","ERR ")): raise RuntimeError(q+": "+result)
    return result

def g(q,t=60):
    try: return request(q,t)
    except Exception as e: return "ERR "+str(e)

def setv(path,value):
    return g("set?path="+path+"&value="+quote(str(value)))

def getv(path):
    return g("get?path="+path).strip()

def standing():
    for _ in range(4):
        if "isSittingLocal=False" in request("player"): return
        request("press?action=jump&ms=200")
        time.sleep(1.5)
    raise RuntimeError("Could not verify standing player")
