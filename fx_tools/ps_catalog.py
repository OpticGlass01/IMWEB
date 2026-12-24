# Catalog every ParticleSystem that survives in the original 1.1.7 data (assets/bin/Data, Unity 5.3 files).
# Per PS: prefab root + hierarchy path, local TRS, the full typetree (= Inspector values), the renderer
# (mode, lengths, max size, sorting) and its materials -> shader / _MainTex / _TintColor.
# usage: python ps_catalog.py            -> ps_catalog.json (full) + ps_catalog_summary.tsv (one line per PS)
import os, re, sys, glob, json
import UnityPy

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
DATA = os.path.join(ROOT, "assets", "bin", "Data")
HERE = os.path.dirname(os.path.abspath(__file__))
RENDER = {0: "Billboard", 1: "Stretch", 2: "HBillboard", 3: "VBillboard", 4: "Mesh"}
SHAPE = {0: "Sphere", 1: "SphereShell", 2: "Hemisphere", 3: "HemiShell", 4: "Cone", 5: "Box", 6: "Mesh",
         7: "ConeShell", 8: "ConeVolume", 9: "ConeVolShell", 10: "Circle", 11: "CircleEdge", 12: "Edge"}


def mmc(c):
    """MinMaxCurve -> compact text (state 0 const, 1 curve, 2 rnd curves, 3 rnd consts)."""
    st, s = c["minMaxState"], c["scalar"]
    k = lambda cv: [round(x["value"] * s, 3) for x in cv["m_Curve"]]
    if st == 0:
        return round(s, 3)
    if st == 3:
        return [k(c["minCurve"])[0], k(c["maxCurve"])[0]]
    if st == 1:
        return {"curve": k(c["maxCurve"])}
    return {"rnd": [k(c["minCurve"]), k(c["maxCurve"])]}


def col(c):
    if "rgba" in c:  # 5.3 gradient keys are packed ColorRGBA32
        n = c["rgba"]
        return [n & 255, n >> 8 & 255, n >> 16 & 255, n >> 24 & 255]
    return [round(c[x] * 255) for x in "rgba"]


def grad(g):
    nc, na = g.get("m_NumColorKeys", 0), g.get("m_NumAlphaKeys", 0)
    ck = [(round(g["ctime%d" % i] / 655.35), col(g["key%d" % i])[:3]) for i in range(nc)]
    ak = [(round(g["atime%d" % i] / 655.35), col(g["key%d" % i])[3]) for i in range(na)]
    return {"c": ck, "a": ak}


def mmg(c):
    st = c["minMaxState"]
    if st == 0:
        return col(c["maxColor"])
    if st == 2:
        return {"rnd": [col(c["minColor"]), col(c["maxColor"])]}
    if st == 1:
        return {"grad": grad(c["maxGradient"])}
    return {"rndgrad": [grad(c["minGradient"]), grad(c["maxGradient"])]}


def summarize(t):
    """The fields an artist reads in the Inspector, as one dict."""
    im = t["InitialModule"]
    out = {
        "duration": round(t["lengthInSec"], 3), "loop": bool(t["looping"]), "prewarm": bool(t["prewarm"]),
        "delay": round(t["startDelay"], 3) if isinstance(t["startDelay"], float) else mmc(t["startDelay"]),
        "space": "Local" if t.get("moveWithTransform", 1) else "World", "scaling": t.get("scalingMode"),
        "playOnAwake": bool(t.get("playOnAwake", 1)),
        "life": mmc(im["startLifetime"]), "speed": mmc(im["startSpeed"]), "size": mmc(im["startSize"]),
        "rot": mmc(im["startRotation"]), "color": mmg(im["startColor"]), "gravity": round(im["gravityModifier"], 3),
        "max": im["maxNumParticles"],
    }
    em = t["EmissionModule"]
    if em["enabled"]:
        n = em.get("m_BurstCount", 0)
        out["rate"] = mmc(em["rate"])
        out["rateType"] = "time" if em.get("m_Type", 0) == 0 else "distance"
        out["bursts"] = [(round(em["time%d" % i], 3), em["cnt%d" % i]) for i in range(n)]
    sh = t["ShapeModule"]
    if sh["enabled"]:
        out["shape"] = {"type": SHAPE.get(sh["type"], sh["type"]), "radius": round(sh["radius"], 3),
                        "angle": round(sh["angle"], 2), "box": [round(sh[k], 3) for k in ("boxX", "boxY", "boxZ")],
                        "randomDir": bool(sh.get("randomDirection", 0))}
    if t["ColorModule"]["enabled"]:
        out["colorOverLife"] = mmg(t["ColorModule"]["gradient"])
    if t["SizeModule"]["enabled"]:
        out["sizeOverLife"] = mmc(t["SizeModule"]["curve"])
    if t["RotationModule"]["enabled"]:
        out["rotOverLife"] = mmc(t["RotationModule"]["curve"])
    if t["VelocityModule"]["enabled"]:
        v = t["VelocityModule"]
        out["velocity"] = [mmc(v[a]) for a in "xyz"] + ["World" if v.get("inWorldSpace") else "Local"]
    if t["ClampVelocityModule"]["enabled"]:
        cv = t["ClampVelocityModule"]
        out["clamp"] = {"mag": mmc(cv["magnitude"]), "dampen": round(cv["dampen"], 3)}
    if t["ForceModule"]["enabled"]:
        out["force"] = [mmc(t["ForceModule"][a]) for a in "xyz"]
    uv = t["UVModule"]
    if uv["enabled"]:
        out["sheet"] = {"tiles": [uv["tilesX"], uv["tilesY"]], "frame": mmc(uv["frameOverTime"]),
                        "cycles": uv["cycles"], "row": uv.get("animationType", 0)}
    if t["SubModule"]["enabled"]:
        out["sub"] = True
    return out


def material(pptr):
    try:
        m = pptr.read()
    except Exception:
        return None
    tex = tint = texinfo = None
    key = lambda k: getattr(k, "name", k)  # 5.3 keys are FastPropertyName
    for k, v in m.m_SavedProperties.m_TexEnvs:
        if key(k) == "_MainTex" and v.m_Texture:
            try:
                t = v.m_Texture.read()
                tex = t.m_Name
                texinfo = [t.m_Width, t.m_Height, getattr(t.m_TextureFormat, "name", t.m_TextureFormat)]
            except Exception:
                tex = "?"
    for k, v in m.m_SavedProperties.m_Colors:
        if key(k) == "_TintColor":
            tint = [round(x, 3) for x in (v.r, v.g, v.b, v.a)]
    sh = "?"
    try:
        so = m.m_Shader.read()
        pf = getattr(so, "m_ParsedForm", None)
        sh = pf.m_Name if pf is not None else so.m_Name
    except Exception:
        pass
    return {"mat": m.m_Name, "shader": sh, "tex": tex, "texinfo": texinfo, "tint": tint}


def unpack_apk(apk, out):
    """Write another version's assets/bin/Data to <out> (.splitN parts joined) so cross-file refs resolve."""
    import zipfile
    z = zipfile.ZipFile(apk)
    parts = {}
    for i in z.infolist():
        if i.filename.startswith("assets/bin/Data/") and not i.is_dir():
            m = re.match(r"(.*)\.split(\d+)$", i.filename)
            base, n = (m.group(1), int(m.group(2))) if m else (i.filename, 0)
            parts.setdefault(base, []).append((n, i))
    os.makedirs(out, exist_ok=True)
    for base, ps in parts.items():
        with open(os.path.join(out, base.rsplit("/", 1)[-1]), "wb") as w:
            for _, i in sorted(ps, key=lambda p: p[0]):
                w.write(z.read(i))


def walk_path(tr):
    names = []
    while tr is not None:
        names.append(tr.m_GameObject.read().m_Name)
        tr = tr.m_Father.read() if tr.m_Father else None
    return list(reversed(names))


def scan_file(f):
    env = UnityPy.load(f)
    if not any(o.type.name == "ParticleSystem" for o in env.objects):
        return []
    rows = []
    for o in env.objects:
        if o.type.name != "ParticleSystem":
            continue
        t = o.read_typetree()
        go = o.read().m_GameObject.read()
        tr = rend = None
        for c in go.m_Component:
            cc = c.component if hasattr(c, "component") else c[1]
            n = cc.type.name
            if n == "Transform":
                tr = cc.read()
            elif n == "ParticleSystemRenderer":
                rend = cc.read()
        path = walk_path(tr) if tr else [go.m_Name]
        row = {"file": os.path.basename(f), "path_id": o.path_id, "root": path[0], "path": "/".join(path),
               "layer": go.m_Layer, "active": bool(go.m_IsActive)}
        if tr:
            p, r, s = tr.m_LocalPosition, tr.m_LocalRotation, tr.m_LocalScale
            row["trs"] = [[round(p.x, 3), round(p.y, 3), round(p.z, 3)],
                          [round(r.x, 3), round(r.y, 3), round(r.z, 3), round(r.w, 3)],
                          [round(s.x, 3), round(s.y, 3), round(s.z, 3)]]
        row["ps"] = summarize(t)
        if rend:
            rt = rend.read_typetree() if hasattr(rend, "read_typetree") else {}
            row["renderer"] = {"mode": RENDER.get(rend.m_RenderMode, rend.m_RenderMode),
                               "enabled": bool(rt.get("m_Enabled", 1)),
                               "lengthScale": round(rend.m_LengthScale, 3), "velocityScale": round(rend.m_VelocityScale, 3),
                               "maxSize": round(rend.m_MaxParticleSize, 3), "sortingOrder": rt.get("m_SortingOrder"),
                               "mats": [material(m) for m in rend.m_Materials]}
        row["raw"] = t
        rows.append(row)
    return rows


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    # usage: python ps_catalog.py apk <other_version.apk> <tag> <unpack_dir>  -> ps_catalog_<tag>.json/.tsv
    tag, data = "", DATA
    if len(sys.argv) > 4 and sys.argv[1] == "apk":
        tag, data = "_" + sys.argv[3], sys.argv[4]
        unpack_apk(sys.argv[2], data)
    files = sorted(f for f in glob.glob(os.path.join(data, "*"))
                   if os.path.isfile(f) and not f.endswith(".meta") and not re.search(r"\.split\d+$", f))
    rows, bad = [], []
    for f in files:
        try:
            rows += scan_file(f)
        except Exception as e:
            bad.append((os.path.basename(f), repr(e)[:120]))
    json.dump(rows, open(os.path.join(HERE, "ps_catalog%s.json" % tag), "w", encoding="utf-8"), ensure_ascii=False, default=str)
    with open(os.path.join(HERE, "ps_catalog%s_summary.tsv" % tag), "w", encoding="utf-8") as w:
        w.write("root\tpath\ttex\tshader\tmode\tps\n")
        for r in rows:
            m = (r.get("renderer") or {}).get("mats") or [None]
            m = m[0] or {}
            w.write("%s\t%s\t%s\t%s\t%s\t%s\n" % (r["root"], r["path"], m.get("tex"), m.get("shader"),
                                                  (r.get("renderer") or {}).get("mode"), json.dumps(r["ps"], ensure_ascii=False)))
    print("files %d, ps %d, roots %d, errors %d" % (len(files), len(rows), len({(r['file'], r['root']) for r in rows}), len(bad)))
    for b in bad[:10]:
        print("  ERR", b)
