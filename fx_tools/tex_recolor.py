# Recolour effect textures the way the asset-pack author made its colour siblings (measured in tex_recolor_fit.py):
#   coloured source -> HSV hue rotation (keeps S, V, alpha: white core stays white)
#   grey source     -> 3-stop gradient map black -> hue -> white (knee = luma where the hue is fully lit)
# usage: python tex_recolor.py validate      -> predict every original sibling pair, residual vs the real sibling
#        python tex_recolor.py generate      -> recolor_out/<theme>/<tex>_<theme>.png + recolor_out/sheet_*.png
#        python tex_recolor.py check         -> generated theme files vs the pack's real sibling of that colour + integrity
import os, sys, json, re
import numpy as np
from PIL import Image, ImageDraw
import hashlib
from tex_recolor_fit import load, rgb2hsv, hsv2rgb, luma, ORPHANS

HERE = os.path.dirname(os.path.abspath(__file__))
T2D = os.path.expanduser("~/Downloads/M.O.EGarabage/MasterOfEternity_1.1.7_APKPure/assets/Texture2D/")
OUT = os.path.join(HERE, "recolor_out")
# theme hue (deg) = the asset pack's own colour siblings: orange = median of max_particle_03 31, aw_explosion_04 31,
# glow_point3_yellow 30, dust_star04 22, raid_particle_02 15; blue = median of 8 pack blues 199~226; purple = glow_ball1_purple
THEMES = {"orange": 30, "blue": 213, "purple": 276}
GREY_SAT = 0.1
MULTI_HUE = 30     # deg circular std of saturated pixels; single-hue FX <= 17, 784_effect_2 (green+orange orbs) 39
TINT_EQ = 11       # gradient3 output within this RMSE of grey x one colour = Start Color gives the same, no texture needed
SKIP = {"hart05": "opaque painting (Unlit-Normal), not an effect sprite"}
SIBLING_DEG = 20   # an original sibling within this hue of the theme -> use it (R2) instead of a generated one
# knee = how much white core survives; an artistic choice, no rule from luma stats (validate: best knees 0.45~0.75)
KNEE = 0.5                               # median of the measured best knees (star 0.45, point 0.5/0.5, Flare_Line 0.55)
KNEE_OVERRIDE = {"glow_ball1_grey": 0.75}   # its own original purple sibling


def mean_hue(A, w):
    h, s, v = rgb2hsv(A)
    m = w * (s > 0.15)
    ang = 2 * np.pi * h
    return np.arctan2((m * np.sin(ang)).sum(), (m * np.cos(ang)).sum()) / (2 * np.pi) % 1, float((w * s).sum() / max(w.sum(), 1e-9))


def hue_rotate(A, w, H):
    h, s, v = rgb2hsv(A)
    h0, _ = mean_hue(A, w)
    return hsv2rgb(h + (H - h0), s, v)


def gradient3(A, H, knee=KNEE):
    L = luma(A)
    v = np.clip(L / knee, 0, 1)
    s = np.clip((1 - L) / (1 - knee), 0, 1)
    return hsv2rgb(np.full(len(L), H), s, v)


def is_mask(A, a):
    """white RGB, shape lives in alpha: no texture recolour can change it -> Start Color only (R1)"""
    return float((a * luma(A)).sum() / max(a.sum(), 1e-9)) > 0.9


def recolor(A, a, H, knee=KNEE):
    """-> (rgb, method); knee only matters for grey sources"""
    w = A.max(1) * a
    _, sat = mean_hue(A, w)
    if is_mask(A, a):
        return None, "mask"
    return (gradient3(A, H, knee), "gradient3") if sat < GREY_SAT else (hue_rotate(A, w, H), "hue_rotate")


def hue_spread(A, a):
    h, s, v = rgb2hsv(A); w = v * a * (s > 0.2)
    if w.sum() < 1e-6: return 0.0
    z = (w * np.exp(2j * np.pi * h)).sum() / w.sum()
    return float(np.degrees(np.sqrt(-2 * np.log(max(abs(z), 1e-9)))))


def tint_gap(A, a, knee):
    """RMSE between the gradient3 output and the best grey x one colour (what Start Color can do)"""
    G = gradient3(A, THEMES["orange"] / 360, knee); g = A.max(1); w = g * a; W = w / max(w.sum(), 1e-9)
    c = (W[:, None] * g[:, None] * G).sum(0) / max((W * g * g).sum(), 1e-9)
    return float(np.sqrt((W[:, None] * (g[:, None] * c - G) ** 2).sum() / 3) * 255)


def classify(t, A, a, knee, alpha_blend_only=False):
    """-> (method, note): hue_rotate / gradient3 generate; mask / tint / multihue / skip do not"""
    if t in SKIP: return "skip", SKIP[t]
    if is_mask(A, a): return "mask", "white RGB, shape in alpha: Start Color only"
    if mean_hue(A, A.max(1) * a)[1] < GREY_SAT:
        if alpha_blend_only:   # smoke etc.: the original colours these with Start Color / CoL (death_suit smoke black->grey)
            return "tint", "alpha-blended grey: Start Color / CoL"
        gap = tint_gap(A, a, knee)
        return ("tint", f"gradient = grey x colour (gap {gap:.1f}): Start Color only") if gap < TINT_EQ else ("gradient3", f"gap {gap:.1f}")
    sp = hue_spread(A, a)
    return ("multihue", f"hue spread {sp:.0f} deg: multi-colour art") if sp > MULTI_HUE else ("hue_rotate", f"spread {sp:.0f}")


def family(n):
    """pack naming: 'glow_ball1_grey' / 'glow_ball1_purple' -> 'glow_ball'; colour words and numbers dropped"""
    n = re.match(r"[^\d]*", n).group(0)
    return re.sub(r"grey|gray|red|blue|green|purple|yellow|white|orange|pink", "", n, flags=re.I).strip("_ ").lower()


def siblings():
    """tex -> [(name, hue deg)] original same-shape colour siblings measured by tex_recolor_fit.py.
    Same name family required: round glows of different packs correlate >= 0.97 without being siblings."""
    out = {}
    for r in json.load(open(os.path.join(HERE, "tex_recolor_fit.json"), encoding="utf-8")):
        dn = re.sub(r"-CAB-.*|\.png$| #\d+$", "", r["dst"])
        if r["alpha_same"] and r["corr"] >= 0.97 and r["dst_sat"] >= GREY_SAT and family(dn) == family(r["src"]):
            out.setdefault(r["src"], []).append((dn, r["dst_hue"], r["dst_path"]))
    return out


def check():
    """shipped theme files vs the pack's real sibling of that colour (R2 rows), + alpha/size integrity of every file"""
    man = json.load(open(os.path.join(OUT, "manifest.json"), encoding="utf-8"))
    paths = {(s, n): p for s, v in siblings().items() for n, h, p in v}
    bad = 0
    for x in man:
        if x["method"] not in ("hue_rotate", "gradient3"): continue
        A, a = load(T2D + x["tex"] + ".png")
        for theme in THEMES:
            P, b = load(os.path.join(OUT, theme, f"{x['tex']}_{theme}.png"))
            bad += int(len(P) != len(A) or np.abs(a - b).max() > 1 / 255)
            sib = x["original_sibling"].get(theme)
            if sib:
                B, c = load(paths[(x["tex"], sib)], tuple(x["size"]))
                W = np.maximum(A.max(1) * a, B.max(1) * c); W = W / W.sum()
                err = lambda Q: float(np.sqrt((W[:, None] * (Q - B) ** 2).sum() / 3) * 255)
                print(f"{x['tex']} {theme}: generated vs real {sib} = {err(P):.1f}  (untouched source {err(A):.1f})")
    print("files with size/alpha drift:", bad)
    assert bad == 0


def save(rgb, a, size, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    px = np.concatenate([rgb, a[:, None]], 1).reshape(size[1], size[0], 4)
    Image.fromarray((np.clip(px, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA").save(path)


def validate():
    R = json.load(open(os.path.join(HERE, "tex_recolor_fit.json"), encoding="utf-8"))
    seen, rows, pairs = set(), [], []
    for r in R:
        dn = re.sub(r"-CAB-.*|\.png$| #\d+$", "", r["dst"])
        if (r["src"], dn) in seen or not r["alpha_same"] or r["corr"] < 0.97 or r["size"] != r["dst_size"]:
            continue
        seen.add((r["src"], dn))
        A, a = load(T2D + r["src"] + ".png"); B, b = load(r["dst_path"])
        w = np.maximum(A.max(1) * a, B.max(1) * b); W = w / w.sum()
        if mean_hue(B, B.max(1) * b)[1] < GREY_SAT:
            continue   # colour -> grey is desaturation, not a recolour
        H, _ = mean_hue(B, B.max(1) * b)
        P, how = recolor(A, a, H, KNEE_OVERRIDE.get(r["src"], KNEE))
        pairs.append((T2D + r["src"] + ".png", P, a, Image.open(T2D + r["src"] + ".png").size, r["dst_path"], f"{r['src']} -> {dn}"))
        err = lambda P: float(np.sqrt((W[:, None] * (P - B) ** 2).sum() / 3) * 255)
        e = err(P)
        best_knee = min(((err(gradient3(A, H, k)), k) for k in np.arange(0.3, 0.95, 0.05))) if how == "gradient3" else (e, None)
        rows.append((r["src"], dn, how, round(e, 1), round(best_knee[0], 1), best_knee[1] and round(best_knee[1], 2), round(r["identity"], 1)))
    print("src -> real sibling | method | residual(/255) | best-knee residual | knee | do-nothing residual")
    for x in rows:
        print(f"{x[0]} -> {x[1]} | {x[2]} | {x[3]} | {x[4]} | {x[5]} | {x[6]}")
    # picture: source | generated | real sibling
    n, cell = 64, 68
    S = Image.new("RGB", (cell * 3 + 260, len(pairs) * cell + 4), (24, 24, 24)); D = ImageDraw.Draw(S)
    for i, (src, P, a, size, real, label) in enumerate(pairs):
        tmp = os.path.join(OUT, "_validate_tmp.png"); save(P, a, size, tmp)
        for j, p in enumerate((src, tmp, real)):
            S.paste(thumb(p, n), (j * cell + 2, i * cell + 2))
        D.text((cell * 3 + 6, i * cell + 26), f"{label}  {rows[i][3]}", fill=(220, 220, 220))
    os.remove(tmp)
    S.save(os.path.join(OUT, "validate.png"))
    return rows


def generate():
    cat = json.load(open(os.path.join(HERE, "ps_catalog.json"), encoding="utf-8"))
    shaders = {}
    for e in cat:
        for m in (e.get("renderer") or {}).get("mats") or []:
            if m and m.get("tex"): shaders.setdefault(m["tex"], set()).add(m.get("shader") or "")
    ps_texs = sorted(shaders)
    sibs, seen, manifest = siblings(), {}, []
    for t in ps_texs + ORPHANS:
        A, a = load(T2D + t + ".png")
        size = Image.open(T2D + t + ".png").size
        knee = KNEE_OVERRIDE.get(t, KNEE)
        md5 = hashlib.md5(np.concatenate([A, a[:, None]], 1).tobytes()).hexdigest()
        ab = bool(shaders.get(t)) and all("Alpha Blend" in x for x in shaders[t])
        how, note = ("dup", f"same pixels as {seen[md5]}") if md5 in seen else classify(t, A, a, knee, ab)
        seen.setdefault(md5, t)
        r2 = {}
        for name, hue in THEMES.items():
            near = [n for n, h, _ in sibs.get(t, []) if min(abs(h - hue), 360 - abs(h - hue)) <= SIBLING_DEG]
            if near: r2[name] = near[0]
            if how in ("hue_rotate", "gradient3"):
                P = gradient3(A, hue / 360, knee) if how == "gradient3" else hue_rotate(A, A.max(1) * a, hue / 360)
                save(P, a, size, os.path.join(OUT, name, f"{t}_{name}.png"))
        manifest.append({"tex": t, "from": "ps" if t in ps_texs else "orphan", "size": size, "method": how, "note": note,
                         "knee": knee if how == "gradient3" else None, "original_sibling": r2})
    json.dump(manifest, open(os.path.join(OUT, "manifest.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    sheet(manifest)
    from collections import Counter
    print("textures", len(manifest), dict(Counter(m["method"] for m in manifest)), "themes", len(THEMES),
          "| original siblings (R2):", {m["tex"]: m["original_sibling"] for m in manifest if m["original_sibling"]})


def thumb(path, n=64):
    im = Image.open(os.path.expanduser(path)).convert("RGBA")
    bg = Image.new("RGB", im.size, (0, 0, 0))
    bg.paste(im.convert("RGB"), mask=im.split()[3])   # additive look on black
    im = bg
    im.thumbnail((n, n))
    out = Image.new("RGB", (n, n)); out.paste(im, ((n - im.width) // 2, (n - im.height) // 2))
    return out


def sheet(manifest, per=24, n=64):
    groups = 3; cell = n + 4; gw = cell * (1 + len(THEMES)) + 8
    for k in range(0, len(manifest), per * groups):
        part = manifest[k:k + per * groups]
        rows = (len(part) + groups - 1) // groups
        S = Image.new("RGB", (gw * groups, rows * (cell + 14) + 4), (24, 24, 24)); D = ImageDraw.Draw(S)
        for i, m in enumerate(part):
            x0, y0 = (i % groups) * gw, (i // groups) * (cell + 14) + 2
            tag = {"hue_rotate": "h", "gradient3": "g"}.get(m["method"], m["method"])
            D.text((x0 + 2, y0), f"{m['tex'][:28]} ({tag}){' *' if m['from'] == 'orphan' else ''}", fill=(220, 220, 220))
            S.paste(thumb(T2D + m["tex"] + ".png", n), (x0 + 2, y0 + 12))
            if m["method"] not in ("hue_rotate", "gradient3"):
                D.text((x0 + cell + 6, y0 + 36), m["note"][:44], fill=(160, 160, 160)); continue
            for j, t in enumerate(THEMES, 1):
                S.paste(thumb(os.path.join(OUT, t, f"{m['tex']}_{t}.png"), n), (x0 + j * cell + 2, y0 + 12))
                if t in m["original_sibling"]:
                    D.text((x0 + j * cell + 4, y0 + 14), "R2", fill=(255, 255, 0))
        S.save(os.path.join(OUT, f"sheet_{k // (per * groups) + 1}.png"))


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    {"validate": validate, "generate": generate, "check": check}[sys.argv[1]]()
