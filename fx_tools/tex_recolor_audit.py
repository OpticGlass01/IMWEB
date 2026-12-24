# Audit recolor_out/ against the textures that already exist (assets/Texture2D + source_trove pixie bundles):
#   rule 1 "existing": the pack already has this texture in this colour (same family, same shape, hue within
#          SIBLING_DEG of the theme; the source itself counts) -> the generated file is a duplicate, use the original
#   rule 2 "gradient": the generated file's colour ramp (saturation along brightness) is farther from every existing
#          colour variant of the same texture than the pack's own variants ever are from each other (TAU, measured);
#          a grey sprite with no coloured original only ever had the in-game gradient grey x Start Color, which the
#          3-stop map departs from by its tint gap (>= TINT_EQ, else it was never generated) -> also off-gradient
# usage: python tex_recolor_audit.py          -> report + recolor_out/audit.json
#        python tex_recolor_audit.py apply    -> move flagged files to ../_quarantine_<date>_recolor_audit/ (no delete)
import os, sys, re, glob, json, hashlib, shutil
import numpy as np
from tex_recolor_fit import load, rgb2hsv
from tex_recolor import family, mean_hue, hue_spread, is_mask, tint_gap, thumb, GREY_SAT, THEMES, SIBLING_DEG, TINT_EQ, \
    HERE, OUT, T2D
from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
POOL = [T2D + "*.png", os.path.join(ROOT, "source_trove", "**", "*.png")]
QUAR = os.path.join(HERE, "..", "_quarantine_20261103_recolor_audit")
# same sprite: brightness x alpha AND brightness alone correlate this well. 0.95 because the pack's own gradient-mapped
# variant aw_explosion_05 -> _03 (the user's example) is 0.963; brightness alone keeps an alpha-encoded glow
# (glow_ball_blue: V 0.60) from standing in for an additive one (glow_ball1_grey) - they need different shaders
SHAPE_CORR = 0.95
BINS = np.linspace(0, 1, 11)

stem = lambda p: re.sub(r"-CAB-.*|\.png$| #\d+$", "", os.path.basename(p))
fam = lambda n: family(n) or n.lower()          # digit-led names ('15', '1031_0') have no family stem: exact name only


def ramp(A, a):
    """saturation per brightness bin + bin mass (alpha x V): the colour gradient from dark rim to core"""
    h, s, v = rgb2hsv(A); w = a * v
    S, M = [], []
    for lo, hi in zip(BINS[:-1], BINS[1:]):
        k = (v >= lo) & (v < hi + (hi == 1)) & (w > 0.01)
        M.append(w[k].sum()); S.append((w[k] * s[k]).sum() / max(w[k].sum(), 1e-9))
    M = np.array(M)
    return np.array(S), M / max(M.sum(), 1e-9)


def rdist(r1, r2):
    (s1, m1), (s2, m2) = r1, r2
    return float(np.sqrt(((m1 + m2) / 2 * (s1 - s2) ** 2).sum()))


def hue_deg(A, a):
    H, sat = mean_hue(A, A.max(1) * a)
    return (H * 360, sat) if sat >= GREY_SAT else (None, sat)


def shape(A, a):
    """composited brightness, brightness alone, alpha alone; a flat channel (opaque alpha, flat-RGB sprite) -> None"""
    z = lambda x: (x - x.mean()) / x.std() if x.std() > 0.02 else None
    return z(A.max(1) * a), z(A.max(1)), z(a)


def same_sprite(s1, s2):
    c = [float((x * y).mean()) for x, y in zip(s1, s2) if x is not None and y is not None]
    return bool(c) and min(c) >= SHAPE_CORR


def originals(fams):
    """family -> [(stem, path)] deduped by md5, original files only"""
    seen, out = set(), {}
    for g in POOL:
        for p in glob.glob(g, recursive=True):
            if fam(stem(p)) not in fams: continue
            md = hashlib.md5(open(p, "rb").read()).hexdigest()
            if md not in seen:
                seen.add(md); out.setdefault(fam(stem(p)), []).append((stem(p), p))
    return out


def variants(t, size, pool):
    """existing colour variants of texture t: same family + same shape at t's size -> [(stem, path, hue, ramp)]"""
    A0, a0 = load(T2D + t + ".png"); z0 = shape(A0, a0)
    out = []
    for n, p in pool.get(fam(t), []):
        try:
            A, a = load(p, tuple(size))
        except Exception:
            continue
        if len(A) != len(A0) or not same_sprite(shape(A, a), z0): continue
        H, _ = hue_deg(A, a)
        out.append((n, p, H, ramp(A, a)))
    return out


def tau(pool, man):
    """largest ramp distance between a pack colour variant and its nearest sibling: the pack's own tolerance"""
    worst = (0.0, "")
    for x in man:
        V = [v for v in variants(x["tex"], x["size"], pool) if v[2] is not None]
        for i, v in enumerate(V):
            others = [rdist(v[3], w[3]) for j, w in enumerate(V) if j != i and abs((v[2] - w[2] + 180) % 360 - 180) > SIBLING_DEG]
            if others and min(others) > worst[0]:
                worst = (min(others), f"{v[0]} ({x['tex']} group)")
    return worst


def audit():
    man = json.load(open(os.path.join(OUT, "manifest.json"), encoding="utf-8"))
    gen = [x for x in man if x["method"] in ("hue_rotate", "gradient3")]
    pool = originals({fam(x["tex"]) for x in gen})
    TAU, tau_from = tau(pool, gen)
    rows = []
    for x in gen:
        V = variants(x["tex"], x["size"], pool)
        coloured = [v for v in V if v[2] is not None]
        if not coloured:
            gap = tint_gap(*load(T2D + x["tex"] + ".png"), x["knee"])
        for th, deg in THEMES.items():
            f = os.path.join(OUT, th, f"{x['tex']}_{th}.png")
            G, g = load(f); rg = ramp(G, g)
            same = sorted((abs((v[2] - deg + 180) % 360 - 180), v[0], v[1]) for v in coloured)
            same = [s for s in same if s[0] <= SIBLING_DEG]
            near = min(((rdist(rg, v[3]), v[0]) for v in coloured), default=(None, None))
            if same:
                verdict, why = "existing", f"original {same[0][1]} hue {same[0][0]:.0f} deg from theme"
            elif near[0] is not None and near[0] > TAU:
                verdict, why = "gradient", f"ramp {near[0]:.3f} from nearest original {near[1]} > pack max {TAU:.3f}"
            elif near[0] is None:
                verdict, why = "gradient", f"grey, no coloured original: in-game gradient is grey x Start Color, 3-stop map off by {gap:.1f} >= {TINT_EQ}"
            else:
                verdict, why = "keep", f"ramp {near[0]:.3f} from {near[1]} <= {TAU:.3f}"
            rows.append({"file": os.path.relpath(f, OUT).replace("\\", "/"), "tex": x["tex"], "theme": th,
                         "method": x["method"], "verdict": verdict, "why": why,
                         "use_original": same[0][2].replace("\\", "/") if same else None,
                         "variants": [(v[0], None if v[2] is None else round(v[2])) for v in V]})
    # the user's example (2026-11-03): aw_explosion_05 pink has pack originals _04 orange and _03 blue
    ex = {(r["tex"], r["theme"]): r["use_original"] or "" for r in rows}
    assert "aw_explosion_04" in ex[("aw_explosion_05", "orange")] and "aw_explosion_03" in ex[("aw_explosion_05", "blue")]
    json.dump({"tau": TAU, "tau_from": tau_from, "rows": rows}, open(os.path.join(OUT, "audit.json"), "w", encoding="utf-8"),
              ensure_ascii=False, indent=1)
    print(f"TAU (pack's own max variant-to-nearest-sibling ramp distance) = {TAU:.3f} from {tau_from}")
    for k in ("existing", "gradient", "keep"):
        R = [r for r in rows if r["verdict"] == k]
        print(f"\n== {k}: {len(R)}")
        for r in R:
            if k != "keep": print(f"  {r['file']:48s} {r['why']}")
    return rows


def sheet(rows, per=24, n=64):
    """source | orange | blue | purple per texture: kept file, the original that replaces it (ORIG), or removed (X)"""
    by = {}
    for r in rows: by.setdefault(r["tex"], {})[r["theme"]] = r
    texs = list(by); groups = 3; cell = n + 4; gw = cell * (1 + len(THEMES)) + 8
    for k in range(0, len(texs), per * groups):
        part = texs[k:k + per * groups]; nr = (len(part) + groups - 1) // groups
        S = Image.new("RGB", (gw * groups, nr * (cell + 14) + 4), (24, 24, 24)); D = ImageDraw.Draw(S)
        for i, t in enumerate(part):
            x0, y0 = (i % groups) * gw, (i // groups) * (cell + 14) + 2
            D.text((x0 + 2, y0), t[:30], fill=(220, 220, 220))
            S.paste(thumb(T2D + t + ".png", n), (x0 + 2, y0 + 12))
            for j, th in enumerate(THEMES, 1):
                r = by[t][th]; xy = (x0 + j * cell + 2, y0 + 12)
                if r["verdict"] == "keep":
                    S.paste(thumb(os.path.join(OUT, r["file"]), n), xy)
                elif r["verdict"] == "existing":
                    S.paste(thumb(r["use_original"], n), xy); D.text((xy[0] + 2, xy[1] + 2), "ORIG", fill=(255, 255, 0))
                else:
                    D.text((xy[0] + 6, xy[1] + 26), "X grad", fill=(255, 90, 90))
        S.save(os.path.join(OUT, f"sheet_{k // (per * groups) + 1}.png"))


def apply():
    """move flagged files out (never delete), note the replacing original in the manifest, redraw the sheets"""
    A = json.load(open(os.path.join(OUT, "audit.json"), encoding="utf-8"))
    moved = 0
    for r in A["rows"]:
        if r["verdict"] == "keep": continue
        src = os.path.join(OUT, r["file"])
        if os.path.exists(src):
            dst = os.path.join(QUAR, r["verdict"], r["file"])
            os.makedirs(os.path.dirname(dst), exist_ok=True); shutil.move(src, dst); moved += 1
    os.makedirs(os.path.join(QUAR, "old_sheets"), exist_ok=True)
    for s in glob.glob(os.path.join(OUT, "sheet_*.png")):
        shutil.move(s, os.path.join(QUAR, "old_sheets", os.path.basename(s)))
    shutil.copy(os.path.join(OUT, "audit.json"), os.path.join(QUAR, "audit.json"))
    mp = os.path.join(OUT, "manifest.json"); man = json.load(open(mp, encoding="utf-8"))
    for x in man:
        R = [r for r in A["rows"] if r["tex"] == x["tex"] and r["verdict"] != "keep"]
        if R:
            x["removed"] = {r["theme"]: r["verdict"] for r in R}
            x["use_original"] = {r["theme"]: r["use_original"] for r in R if r["use_original"]}
    json.dump(man, open(mp, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    sheet(A["rows"])
    left = sum(len(glob.glob(os.path.join(OUT, th, "*.png"))) for th in THEMES)
    print(f"moved {moved} files to {os.path.normpath(QUAR)}; {left} generated files remain")


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    apply() if sys.argv[1:] == ["apply"] else audit()
