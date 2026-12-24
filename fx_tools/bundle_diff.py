# Compare two builds of an AssetBundle: container entries, and per prefab the hierarchy with
# component types, MonoBehaviour script class, materials -> shader/texture.
# usage: python bundle_diff.py <old_bundle> <new_bundle> [--show name1,name2]
import sys
import UnityPy


def describe(path):
    env = UnityPy.load(path)
    out = {}
    for p, obj in env.container.items():
        if obj.type.name != "GameObject":
            out[p] = obj.type.name
            continue
        go = obj.read()
        out[p] = tree(go)
    return out


def comp_desc(c):
    t = c.type.name
    if t == "MonoBehaviour":
        mb = c.read()
        try:
            sc = mb.m_Script.read()
            return "MB:" + sc.m_ClassName
        except Exception:
            return "MB:<missing>"
    if t in ("ParticleSystemRenderer", "MeshRenderer"):
        r = c.read()
        mats = []
        for m in r.m_Materials:
            try:
                mm = m.read()
                sh = "?"
                if mm.m_Shader:
                    so = mm.m_Shader.read()
                    pf = getattr(so, "m_ParsedForm", None)
                    sh = pf.m_Name if pf is not None else getattr(so, "m_Name", "?")
                tex = "-"
                for k, v in mm.m_SavedProperties.m_TexEnvs:
                    if k == "_MainTex" and v.m_Texture:
                        try:
                            tex = v.m_Texture.read().m_Name
                        except Exception:
                            tex = "?"
                mats.append("%s[%s|%s]" % (mm.m_Name, sh, tex))
            except Exception as e:
                mats.append("<err %s>" % e)
        extra = ""
        if t == "ParticleSystemRenderer":
            extra = " mode=%s" % getattr(r, "m_RenderMode", "?")
        return t + extra + " " + ",".join(mats)
    return t


def tree(go, depth=0):
    lines = []
    tr = None
    comps = []
    for c in go.m_Component:
        cc = c.component if hasattr(c, "component") else c[1]
        if cc.type.name == "Transform":
            tr = cc.read()
        else:
            comps.append(comp_desc(cc))
    lines.append("  " * depth + "%s layer=%s %s" % (go.m_Name, go.m_Layer, comps))
    if tr:
        for ch in tr.m_Children:
            lines += tree(ch.read().m_GameObject.read(), depth + 1)
    return lines


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    a, b = describe(sys.argv[1]), describe(sys.argv[2])
    show = set(sys.argv[sys.argv.index("--show") + 1].split(",")) if "--show" in sys.argv else set()
    print("old %d entries, new %d entries" % (len(a), len(b)))
    for k in sorted(set(a) | set(b)):
        if k not in a:
            print("+ ADDED", k)
        elif k not in b:
            print("- REMOVED", k)
        elif a[k] != b[k]:
            print("~ CHANGED", k)
        name = k.rsplit("/", 1)[-1].rsplit(".", 1)[0]
        if (k not in a or name in show) and isinstance(b.get(k), list):
            for line in b[k]:
                print("      " + line)
