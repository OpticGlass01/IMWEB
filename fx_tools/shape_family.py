# Find texture "families": same shape, different colour.
# 1) index every PNG (<=512px) under the asset pools: size, 32x32 luminance-shape signature (max(r,g,b) x alpha),
#    mean hue/sat, pixel md5
# 2) for each query image: exact matches (pixel md5) + shape matches (signature distance) listing colour
# usage: python shape_family.py build
#        python shape_family.py query <thr> <img...>
import os, sys, json, hashlib, colorsys
from PIL import Image

ROOTS = [
    "~/Downloads/M.O.EGarabage/MasterOfEternity_1.1.7_APKPure/두루미/ExportedProject/Assets",
    "~/Downloads/Master+of+Eternity(MOE)_1.8.1_APKPure",
    "~/Downloads/M.O.EGarabage/MasterOfEternity_1.1.7_APKPure/assets",
    "~/Downloads/M.O.EGarabage/MasterOfEternity_1.1.7_APKPure/source_trove",
    "~/Downloads/M.O.EGarabage/MasterOfEternity_1.1.7_APKPure/mecha_build",
    "~/Downloads/M.O.E",
    "New Unity Project/Assets",
]
HERE = os.path.dirname(os.path.abspath(__file__))
IDX = os.path.join(HERE, "tex_index.json")


def sig(im):
    im = im.convert("RGBA")
    px = im.resize((32, 32), Image.BILINEAR).load()
    s = []
    tr = tg = tb = tw = 0.0
    for y in range(32):
        for x in range(32):
            r, g, b, a = px[x, y]
            v = max(r, g, b) * (a / 255.0)
            s.append(round(v))
            tr += r * v; tg += g * v; tb += b * v; tw += v
    if tw > 0:
        mr, mg, mb = tr / tw / 255, tg / tw / 255, tb / tw / 255
    else:
        mr = mg = mb = 0
    hh, ll, ss = colorsys.rgb_to_hls(mr, mg, mb)
    return s, [round(mr, 3), round(mg, 3), round(mb, 3)], round(hh * 360), round(ss, 2)


def build():
    idx = []
    for root in ROOTS:
        top = os.path.expanduser(root.replace("New Unity Project", os.environ.get("MOE_UNITY_PROJECT", "New Unity Project")))
        for dp, dn, fn in os.walk(top):
            if "Library" in dp.split(os.sep) or "보이스" in dp:
                continue
            for f in fn:
                if not f.lower().endswith(".png"):
                    continue
                p = os.path.join(dp, f)
                try:
                    im = Image.open(p)
                    if max(im.size) > 512:
                        continue
                    im.load()
                    s, col, hue, sat = sig(im)
                    md5 = hashlib.md5(im.convert("RGBA").tobytes()).hexdigest()
                    idx.append({"p": root + p[len(top):].replace("\\", "/"), "size": im.size, "sig": s, "col": col, "hue": hue, "sat": sat, "md5": md5})
                except Exception:
                    pass
    json.dump(idx, open(IDX, "w", encoding="utf-8"), ensure_ascii=False)
    print("indexed", len(idx))


def dist(a, b):
    # compare shapes up to a brightness gain
    ma = max(max(a), 1); mb = max(max(b), 1)
    return sum(abs(x / ma - y / mb) for x, y in zip(a, b)) / len(a)


def query(paths, thr):
    idx = json.load(open(IDX, encoding="utf-8"))
    for q in paths:
        im = Image.open(q); s, col, hue, sat = sig(im)
        md5 = hashlib.md5(im.convert("RGBA").tobytes()).hexdigest()
        print("\n#### QUERY", os.path.basename(q), im.size, "col", col, "hue", hue, "sat", sat)
        hits = []
        for e in idx:
            d = dist(s, e["sig"])
            if e["md5"] == md5 or d < thr:
                hits.append((d, e))
        hits.sort(key=lambda x: x[0])
        seen = set()
        for d, e in hits[:40]:
            tag = "EXACT" if e["md5"] == md5 else "shape"
            dup = " (dup)" if e["md5"] in seen else ""
            seen.add(e["md5"])
            print(f"  {tag} d={d:.3f} {tuple(e['size'])} hue={e['hue']:>3} sat={e['sat']} col={e['col']}{dup}  {e['p'][-120:]}")


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    if sys.argv[1] == "build":
        build()
    else:
        query(sys.argv[3:], float(sys.argv[2]))
