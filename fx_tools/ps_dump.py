# Dump the ParticleSystem recipe of a Unity 5.x YAML prefab (text serialization).
# usage: python ps_dump.py <prefab> [<prefab>...]
# Per GameObject: hierarchy path, local TRS, component classes, and the key ParticleSystem /
# ParticleSystemRenderer fields (materials are shown by file name; .mat files are binary in E:).
import sys, re, os, glob
import yaml

GUIDS = {}


def guid_path(guid, root):
    if not GUIDS:
        for meta in glob.glob(os.path.join(root, "**", "*.meta"), recursive=True):
            try:
                with open(meta, encoding="utf-8", errors="ignore") as f:
                    for line in f:
                        if line.startswith("guid:"):
                            GUIDS[line.split()[1]] = meta[:-5]
                            break
            except OSError:
                pass
    return GUIDS.get(guid)


def load_docs(path):
    s = open(path, encoding="utf-8", errors="ignore").read()
    out = {}
    for m in re.finditer(r"--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=\n--- !u!|\Z)", s, re.S):
        try:
            body = yaml.safe_load(m.group(3))
        except yaml.YAMLError:
            continue
        cls = int(m.group(1))
        out[m.group(2)] = (cls, list(body.values())[0] if isinstance(body, dict) else body)
    return out


def mmc(c):
    """MinMaxCurve -> short string"""
    if c is None:
        return "-"
    if not isinstance(c, dict):
        return str(c)
    s = float(c.get("scalar", 0))
    st = int(c.get("minMaxState", 0))

    def keys(k):
        return [(round(float(x["time"]), 3), round(float(x["value"]), 3)) for x in (c.get(k) or {}).get("m_Curve", [])]
    if st == 0:
        return "%g" % s
    if st == 3:
        lo = keys("minCurve"); hi = keys("maxCurve")
        return "rand(%g..%g)" % (s * (lo[0][1] if lo else 0), s * (hi[0][1] if hi else 1))
    if st == 1:
        return "curve x%g %s" % (s, keys("maxCurve"))
    return "rcurves x%g min%s max%s" % (s, keys("minCurve"), keys("maxCurve"))


def rgba(v):
    v = int(v)
    return (v & 255, (v >> 8) & 255, (v >> 16) & 255, (v >> 24) & 255)


def grad(g):
    if not g:
        return "-"
    nc = int(g.get("m_NumColorKeys", 0)); na = int(g.get("m_NumAlphaKeys", 0))
    cols = [(round(int(g["ctime%d" % i]) / 65535, 2), rgba(g["key%d" % i]["rgba"])[:3]) for i in range(nc)]
    alps = [(round(int(g["atime%d" % i]) / 65535, 2), rgba(g["key%d" % i]["rgba"])[3]) for i in range(na)]
    return "c%s a%s" % (cols, alps)


def mmg(c):
    if not c:
        return "-"
    st = int(c.get("minMaxState", 0))
    if st == 0:
        return "const%s" % (rgba_from_color(c.get("maxColor")),)
    if st == 2:
        return "rand(%s..%s)" % (rgba_from_color(c.get("minColor")), rgba_from_color(c.get("maxColor")))
    if st == 1:
        return "grad " + grad(c.get("maxGradient"))
    return "rgrad min[%s] max[%s]" % (grad(c.get("minGradient")), grad(c.get("maxGradient")))


def rgba_from_color(col):
    if not col:
        return None
    if "rgba" in col:
        return rgba(col["rgba"])
    return tuple(int(round(float(col[k]) * 255)) for k in "rgba")


def dump(path):
    root = path[:path.find("Assets") + 6] if "Assets" in path else os.path.dirname(path)
    D = load_docs(path)
    go = {k: b for k, (c, b) in D.items() if c == 1}
    tr = {k: b for k, (c, b) in D.items() if c == 4}
    t_go = {k: str(b["m_GameObject"]["fileID"]) for k, b in tr.items()}
    t_par = {k: str(b["m_Father"]["fileID"]) for k, b in tr.items()}
    go_t = {v: k for k, v in t_go.items()}
    comps = {}
    for k, (c, b) in D.items():
        if isinstance(b, dict) and "m_GameObject" in b and c not in (1,):
            comps.setdefault(str(b["m_GameObject"]["fileID"]), []).append((c, b))

    def gpath(g):
        t = go_t.get(g); parts = []
        while t and t != "0" and t in t_go:
            parts.append(go[t_go[t]]["m_Name"]); t = t_par.get(t)
        return "/".join(reversed(parts))

    def v3(d):
        return "(%s)" % ",".join("%g" % float(d[a]) for a in "xyz") if d else "-"

    print("#####", os.path.basename(path))
    for g in sorted(go, key=gpath):
        t = go_t.get(g); tb = tr.get(t, {})
        rot = tb.get("m_LocalRotation")
        print("\n== %s  pos%s rotq(%s) scale%s layer=%s active=%s" % (
            gpath(g), v3(tb.get("m_LocalPosition")),
            ",".join("%.3f" % float(rot[a]) for a in "xyzw") if rot else "-", v3(tb.get("m_LocalScale")),
            go[g].get("m_Layer"), go[g].get("m_IsActive")))
        for c, b in comps.get(g, []):
            if c == 198:
                im = b.get("InitialModule", {})
                print("   PS len=%s loop=%s delay=%s speed=%s local=%s scaling=%s playOnAwake=%s" % (
                    b.get("lengthInSec"), b.get("looping"), mmc(b.get("startDelay")), b.get("speed"),
                    b.get("moveWithTransform"), b.get("scalingMode"), b.get("playOnAwake")))
                print("      life=%s speed=%s size=%s rot=%s grav=%s max=%s" % (
                    mmc(im.get("startLifetime")), mmc(im.get("startSpeed")), mmc(im.get("startSize")),
                    mmc(im.get("startRotation")), im.get("gravityModifier"), im.get("maxNumParticles")))
                print("      color=%s" % mmg(im.get("startColor")))
                em = b.get("EmissionModule", {})
                bursts = [(em.get("time%d" % i), em.get("cnt%d" % i)) for i in range(int(em.get("m_BurstCount", 0) or 0))]
                print("      emission en=%s rate=%s type=%s bursts=%s" % (em.get("enabled"), mmc(em.get("rate")), em.get("m_Type"), bursts))
                sh = b.get("ShapeModule", {})
                if sh.get("enabled"):
                    print("      shape type=%s radius=%s angle=%s length=%s box=(%s,%s,%s) randDir=%s placementMode=%s" % (
                        sh.get("type"), sh.get("radius"), sh.get("angle"), sh.get("length"), sh.get("boxX"), sh.get("boxY"), sh.get("boxZ"),
                        sh.get("randomDirection"), sh.get("placementMode")))
                for mod, f in (("SizeModule", lambda m: mmc(m.get("curve"))),
                               ("ColorModule", lambda m: mmg(m.get("gradient"))),
                               ("RotationModule", lambda m: mmc(m.get("curve"))),
                               ("VelocityModule", lambda m: "x=%s y=%s z=%s world=%s" % (mmc(m.get("x")), mmc(m.get("y")), mmc(m.get("z")), m.get("inWorldSpace"))),
                               ("ForceModule", lambda m: "x=%s y=%s z=%s world=%s" % (mmc(m.get("x")), mmc(m.get("y")), mmc(m.get("z")), m.get("inWorldSpace"))),
                               ("ClampVelocityModule", lambda m: "mag=%s damp=%s" % (mmc(m.get("magnitude")), m.get("dampen"))),
                               ("UVModule", lambda m: "tiles=%sx%s anim=%s cycles=%s frame=%s" % (m.get("tilesX"), m.get("tilesY"), m.get("animationType"), m.get("cycles"), mmc(m.get("frameOverTime")))),
                               ("SizeBySpeedModule", lambda m: mmc(m.get("curve"))),
                               ("SubModule", lambda m: str({k: v for k, v in m.items() if k.startswith("subEmitter")})),
                               ("CollisionModule", lambda m: "")):
                    m = b.get(mod)
                    if m and m.get("enabled"):
                        print("      +%s %s" % (mod, f(m)))
            elif c == 199:
                mats = [os.path.basename(guid_path(x.get("guid"), root) or str(x.get("guid"))) if x.get("guid") else str(x.get("fileID")) for x in (b.get("m_Materials") or [])]
                print("   R mode=%s len=%s velScale=%s cam=%s maxSize=%s sortMode=%s fudge=%s align=%s mesh=%s mats=%s" % (
                    b.get("m_RenderMode"), b.get("m_LengthScale"), b.get("m_VelocityScale"), b.get("m_CameraVelocityScale"),
                    b.get("m_MaxParticleSize"), b.get("m_SortMode"), b.get("m_SortingFudge"), b.get("m_RenderAlignment"),
                    (b.get("m_Mesh") or {}).get("fileID"), mats))
            elif c == 114:
                sc = (b.get("m_Script") or {}).get("guid")
                skip = {"m_ObjectHideFlags", "m_PrefabParentObject", "m_PrefabInternal", "m_GameObject", "m_Enabled", "m_EditorHideFlags", "m_Script", "m_Name", "m_EditorClassIdentifier"}
                print("   MB %s %s" % (os.path.basename(guid_path(sc, root) or str(sc)) if sc else "?", {k: v for k, v in b.items() if k not in skip}))
            elif c in (23, 33):
                mats = [os.path.basename(guid_path(x.get("guid"), root) or str(x.get("guid"))) for x in (b.get("m_Materials") or []) if x.get("guid")]
                print("   %s mats=%s mesh=%s" % ({23: "MeshRenderer", 33: "MeshFilter"}[c], mats, b.get("m_Mesh")))


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    for p in sys.argv[1:]:
        dump(p)
