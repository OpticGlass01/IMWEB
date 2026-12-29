# Which transform did the asset-pack author use to make "same shape, different colour" siblings?
# For every catalog effect texture in assets/Texture2D, find shape siblings (tex_index.json, original pools only)
# and fit candidate recolour models A -> B; the model with ~0 residual is the authoring method.
# usage: python tex_recolor_fit.py            -> tex_recolor_fit.json + table on stdout
import os, re, json, sys, colorsys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
T2D = os.path.expanduser("~/Downloads/M.O.EGarabage/MasterOfEternity_1.1.7_APKPure/assets/Texture2D")
# original data only: our own derived textures live under mecha_build/ and E:
# effect-like textures in assets/Texture2D that no ParticleSystem in the 5 catalogues references (other renderers / UI FX),
# picked in mecha_build/fx_tools/_verify_orphanqa (2026-11-02)
ORPHANS = ['dust_star04', 'halfring02_01', 'ring03_01_6', 'smoke05', 'aw_fog_001', 'max_electric_001', 'light_arc_00', 'aw_mark_00',
           'grad10_04_01', 'attack_target_node', 'yellow_cylinder_01', 'common_obs_006', 'Soft', 'EventGachaEffect1', 'wake_up_light_band',
           'levelup_effect_01', 'levelup_effect_02', 'levelup_effect_04', 'levelup_effect_05', 'SelectUnitIndicator_Ring01',
           'SelectUnitIndicator_Ring02', 'battle_bottom_circle', 'battle_bottom_circle_02', 'showroom_circle01', 'showroom_bg_circle',
           'vr_bottom', 'hangar effect_01', 'hangar effect_02', 'hangar effect_03', 'suits remodel effect_01', 'suits remodel effect_02',
           'suits remodel effect_03', 'mark_lock_base', 'mark_lock_enemy', 'mark_lock_player', 'range_aura', 'range_move',
           'tile_skill_range', 'tile_grid_range 2', 'star_00']
ORIGINAL = ("/assets/Texture2D/", "/source_trove/", "1.8.1_APKPure", "두루미", "Downloads/M.O.E/")


def load(p, size=None):
    im = Image.open(os.path.expanduser(p)).convert("RGBA")   # index paths start with ~/
    if size and im.size != size:
        im = im.resize(size, Image.BILINEAR)
    a = np.asarray(im, dtype=np.float64) / 255.0
    return a[..., :3].reshape(-1, 3), a[..., 3].reshape(-1)


def rgb2hsv(c):
    mx, mn = c.max(1), c.min(1)
    d = mx - mn
    h = np.zeros(len(c))
    m = d > 1e-6
    r, g, b = c[:, 0], c[:, 1], c[:, 2]
    i = m & (mx == r); h[i] = ((g - b)[i] / d[i]) % 6
    i = m & (mx == g) & (mx != r); h[i] = (b - r)[i] / d[i] + 2
    i = m & (mx == b) & (mx != r) & (mx != g); h[i] = (r - g)[i] / d[i] + 4
    s = np.where(mx > 1e-6, d / np.maximum(mx, 1e-6), 0)
    return h / 6.0, s, mx


def hsv2rgb(h, s, v):
    h6 = (h % 1.0) * 6
    i = np.floor(h6).astype(int) % 6
    f = h6 - np.floor(h6)
    p, q, t = v * (1 - s), v * (1 - s * f), v * (1 - s * (1 - f))
    out = np.zeros((len(h), 3))
    for k, (a, b, c) in enumerate([(v, t, p), (q, v, p), (p, v, t), (p, q, v), (t, p, v), (v, p, q)]):
        m = i == k
        out[m] = np.stack([a[m], b[m], c[m]], 1)
    return out


def colorize(A, H, S):
    """Photoshop Colorize: hue H, saturation S, lightness = source HSL lightness"""
    L = (A.max(1) + A.min(1)) / 2
    C = (1 - np.abs(2 * L - 1)) * S
    base = hsv2rgb(np.full(len(A), H), np.ones(len(A)), np.ones(len(A)))   # pure hue, 0..1
    return np.clip(L[:, None] + C[:, None] * (base - 0.5), 0, 1)


def luma(c):
    return c @ np.array([0.299, 0.587, 0.114])


def models(A, B, w):
    """residual RMSE (0..255) of each candidate A->B, weighted by visible energy"""
    W = w / max(w.sum(), 1e-9)
    err = lambda P: float(np.sqrt((W[:, None] * (P - B) ** 2).sum() / 3) * 255)
    res = {"identity": err(A)}
    # hue rotation (Photoshop Hue slider / HSV shift): keep S,V
    hA, sA, vA = rgb2hsv(A); hB, sB, vB = rgb2hsv(B)
    m = (sA > 0.15) & (sB > 0.15)
    if (W * m).sum() > 0.05:
        ang = 2 * np.pi * (hB - hA)
        dh = np.arctan2((W * m * np.sin(ang)).sum(), (W * m * np.cos(ang)).sum()) / (2 * np.pi)
        res["hue_rotate"] = err(hsv2rgb(hA + dh, sA, vA)); res["_dh_deg"] = round(float(dh * 360) % 360)
    # grey x tint (Unity Start Color on a max(r,g,b) grey): one RGB multiplier
    for name, g in (("grey_max_x_tint", A.max(1)), ("grey_luma_x_tint", luma(A))):
        c = (W[:, None] * g[:, None] * B).sum(0) / max((W * g * g).sum(), 1e-9)
        res[name] = err(g[:, None] * c)
        if name == "grey_max_x_tint": res["_tint"] = [round(float(x) * 255) for x in c]
    # colorize (Photoshop Hue/Saturation "Colorize"): HSL with the source lightness, one hue + saturation from the target
    hlsB_l = (B.max(1) + B.min(1)) / 2
    sB_hsl = np.where(np.abs(1 - np.abs(2 * hlsB_l - 1)) > 1e-6, (B.max(1) - B.min(1)) / np.maximum(1 - np.abs(2 * hlsB_l - 1), 1e-6), 0)
    mB = sB > 0.15
    if (W * mB).sum() > 0.05:
        ang = 2 * np.pi * hB
        H = np.arctan2((W * mB * np.sin(ang)).sum(), (W * mB * np.cos(ang)).sum()) / (2 * np.pi) % 1
        S = float((W * mB * sB_hsl).sum() / (W * mB).sum())
        res["colorize"] = err(colorize(A, H, S)); res["_colorize_hs"] = [round(H * 360), round(S, 2)]
    # gradient map (Photoshop Gradient Map): best 1-D LUT luma -> colour (upper bound of the class)
    L = np.clip((luma(A) * 63).round().astype(int), 0, 63)
    lut = np.zeros((64, 3))
    for k in range(64):
        mk = L == k
        if (W[mk]).sum() > 0: lut[k] = (W[mk, None] * B[mk]).sum(0) / W[mk].sum()
    res["gradient_map"] = err(lut[L])
    # channel permutation (channel swap)
    best = min(((err(A[:, list(p)]), p) for p in [(0, 1, 2), (0, 2, 1), (1, 0, 2), (1, 2, 0), (2, 0, 1), (2, 1, 0)]))
    res["channel_perm"] = best[0]; res["_perm"] = "".join("RGB"[i] for i in best[1])
    # any linear 3x3 + bias (Channel Mixer / CSS hue-rotate matrix): bound for linear edits
    X = np.hstack([A, np.ones((len(A), 1))]) * np.sqrt(W)[:, None]
    M, *_ = np.linalg.lstsq(X, B * np.sqrt(W)[:, None], rcond=None)
    res["linear_3x3"] = err(np.hstack([A, np.ones((len(A), 1))]) @ M)
    return res


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    cat = json.load(open(os.path.join(HERE, "ps_catalog.json"), encoding="utf-8"))
    texs = sorted({m["tex"] for e in cat for m in ((e.get("renderer") or {}).get("mats") or []) if m and m.get("tex")}) + ORPHANS
    idx = [e for e in json.load(open(os.path.join(HERE, "tex_index.json"), encoding="utf-8"))
           if any(k in e["p"] for k in ORIGINAL) and os.path.exists(os.path.expanduser(e["p"]))]   # index is from 10-06; 1.8.1 folder is gone
    byname = {}
    for e in idx:
        if "/assets/Texture2D/" in e["p"]:
            byname.setdefault(re.sub(r" #\d+$", "", os.path.basename(e["p"])[:-4]), e)
    from shape_family import dist
    out = []
    for t in texs:
        q = byname.get(t)
        if not q: continue
        seen = {q["md5"]}
        for e in sorted(idx, key=lambda e: dist(q["sig"], e["sig"])):
            d = dist(q["sig"], e["sig"])
            if d > 0.06: break
            if e["md5"] in seen: continue
            seen.add(e["md5"])
            dh = min(abs(e["hue"] - q["hue"]), 360 - abs(e["hue"] - q["hue"]))
            if dh < 20 and abs(e["sat"] - q["sat"]) < 0.2: continue   # same colour, not a variant
            if abs(e["size"][0] / e["size"][1] - q["size"][0] / q["size"][1]) > 0.01: continue
            if "/res/" in e["p"]: continue   # Android launcher/UI drawables, not effect art
            A, aA = load(q["p"]); B, aB = load(e["p"], tuple(q["size"]))
            w = np.maximum(A.max(1) * aA, B.max(1) * aB)
            # real sibling = same luminance layout at full resolution, not just a similar 32x32 thumbnail
            corr = float(np.corrcoef(A.max(1) * aA, B.max(1) * aB)[0, 1]) if w.max() > 0 else 0
            if not corr >= 0.9: continue
            r = models(A, B, w)
            r.update(src=t, dst=os.path.basename(e["p"]), dst_path=e["p"], d=round(d, 3), corr=round(corr, 3),
                     alpha_same=bool(np.abs(aA - aB).max() < 2 / 255), size=list(q["size"]), dst_size=list(e["size"]),
                     src_hue=q["hue"], dst_hue=e["hue"], src_sat=q["sat"], dst_sat=e["sat"])
            out.append(r)
    json.dump(out, open(os.path.join(HERE, "tex_recolor_fit.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    keys = ["identity", "hue_rotate", "grey_max_x_tint", "grey_luma_x_tint", "gradient_map", "channel_perm", "linear_3x3"]
    print("src -> dst | corr | " + " | ".join(keys) + " | best | dh/tint/perm")
    for r in out:
        vals = {k: r.get(k) for k in keys}
        best = min((v, k) for k, v in vals.items() if v is not None and k not in ("identity", "linear_3x3"))
        print(f"{r['src']} -> {r['dst'][:40]} | {r['corr']} | " + " | ".join("-" if vals[k] is None else f"{vals[k]:.1f}" for k in keys)
              + f" | {best[1]} | {r.get('_dh_deg', '-')}/{r['_tint']}/{r['_perm']}")


if __name__ == "__main__":
    main()
