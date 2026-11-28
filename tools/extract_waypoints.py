import sys, os, json, math, glob
import UnityPy

data_dir, out_dir = sys.argv[1], sys.argv[2]

def qrot(q, v):
    x, y, z, w = q
    vx, vy, vz = v
    # v' = q * v * q^-1
    tx = 2 * (y * vz - z * vy)
    ty = 2 * (z * vx - x * vz)
    tz = 2 * (x * vy - y * vx)
    return (vx + w * tx + (y * tz - z * ty),
            vy + w * ty + (z * tx - x * tz),
            vz + w * tz + (x * ty - y * tx))

def qmul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return (aw*bx + ax*bw + ay*bz - az*by,
            aw*by - ax*bz + ay*bw + az*bx,
            aw*bz + ax*by - ay*bx + az*bw,
            aw*bw - ax*bx - ay*by - az*bz)

def world(tr_obj, cache):
    pid = tr_obj.path_id
    if pid in cache: return cache[pid]
    t = tr_obj.read()
    lp = (t.m_LocalPosition.x, t.m_LocalPosition.y, t.m_LocalPosition.z)
    lr = (t.m_LocalRotation.x, t.m_LocalRotation.y, t.m_LocalRotation.z, t.m_LocalRotation.w)
    ls = (t.m_LocalScale.x, t.m_LocalScale.y, t.m_LocalScale.z)
    if t.m_Father and t.m_Father.path_id:
        pp, pr, ps = world(t.m_Father.deref(), cache)
        sp = (lp[0]*ps[0], lp[1]*ps[1], lp[2]*ps[2])
        r = qrot(pr, sp)
        res = ((pp[0]+r[0], pp[1]+r[1], pp[2]+r[2]), qmul(pr, lr), (ps[0]*ls[0], ps[1]*ls[1], ps[2]*ls[2]))
    else:
        res = (lp, lr, ls)
    cache[pid] = res
    return res

files = sorted(glob.glob(os.path.join(data_dir, "level*")), key=lambda p: int(''.join(c for c in os.path.basename(p) if c.isdigit()) or 0))
for f in files:
    if f.endswith(".resS"): continue
    name = os.path.basename(f)
    try:
        env = UnityPy.load(f)
    except Exception as e:
        print(name, "load error", e); continue
    parent = None
    names = set()
    for obj in env.objects:
        if obj.type.name != "GameObject": continue
        try: go = obj.read()
        except Exception: continue
        if go.m_Name == "Waypoints Parent":
            parent = go
            break
    if parent is None:
        continue
    tr = None
    for comp in parent.m_Component:
        c = comp.component if hasattr(comp, "component") else comp[1] if isinstance(comp, tuple) else comp
        o = c.deref()
        if o.type.name == "Transform":
            tr = o; break
    t = tr.read()
    cache = {}
    pts = []
    for child in t.m_Children:
        co = child.deref()
        ct = co.read()
        go = ct.m_GameObject.deref().read()
        p, _, s = world(co, cache)
        pts.append({"name": go.m_Name, "x": p[0], "y": p[1], "z": p[2], "s": s[0]})
    with open(os.path.join(out_dir, name + ".json"), "w") as fh:
        json.dump(pts, fh)
    d = sum(math.dist((a["x"],a["z"]),(b["x"],b["z"])) for a,b in zip(pts, pts[1:]))
    print(name, len(pts), "waypoints", f"{d:.0f} m", pts[0]["name"], pts[1]["name"] if len(pts) > 1 else "")
