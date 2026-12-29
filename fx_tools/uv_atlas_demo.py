# Option 1 (one atlas, colour picked by UV offset) vs option 2 (one recoloured texture per colour), measured.
#   python uv_atlas_demo.py atlas     -> uv_vs_recolor/<tex>_atlas.png (2x2: orig | orange / blue | purple)
#   (then in Blender: python ../bmcp.py code uv_atlas_blender.py -t 300  -> uv_vs_recolor/render.png + cells.json)
#   python uv_atlas_demo.py compare   -> per-cell difference atlas vs separate texture, big and mip-range quads
import os, sys, json
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
T2D = os.path.expanduser("~/Downloads/M.O.EGarabage/MasterOfEternity_1.1.7_APKPure/assets/Texture2D/")
REC = os.path.join(HERE, "recolor_out")
OUT = os.path.join(HERE, "uv_vs_recolor")
TEX = ["beam", "max_particle_02"]          # 784 projectile (Mesh mode) and 784 hit cross flare
COLORS = ["orig", "orange", "blue", "purple"]


def src(t, c):
    return T2D + t + ".png" if c == "orig" else os.path.join(REC, c, f"{t}_{c}.png")


def atlas():
    os.makedirs(OUT, exist_ok=True)
    for t in TEX:
        ims = [Image.open(src(t, c)).convert("RGBA") for c in COLORS]
        w, h = ims[0].size
        A = Image.new("RGBA", (w * 2, h * 2))
        for i, im in enumerate(ims):
            A.paste(im, ((i % 2) * w, (i // 2) * h))
        A.save(os.path.join(OUT, f"{t}_atlas.png"))
    print("atlases", TEX)


def compare():
    R = np.asarray(Image.open(os.path.join(OUT, "render.png")).convert("RGB"), dtype=float)
    cells = json.load(open(os.path.join(OUT, "cells.json")))
    crop = lambda b: R[b[1]:b[3], b[0]:b[2]]
    rows = []
    for t in TEX:
        for scale in ("big", "small"):
            for c in COLORS:
                a, b = crop(cells[f"{t}|{scale}|sep|{c}"]), crop(cells[f"{t}|{scale}|atlas|{c}"])
                n = min(a.shape[0], b.shape[0]), min(a.shape[1], b.shape[1])
                a, b = a[:n[0], :n[1]], b[:n[0], :n[1]]
                d = np.abs(a - b)
                rows.append((t, scale, c, a.shape[1], round(float(np.sqrt((d ** 2).mean())), 2), int(d.max()),
                             round(float(b.sum() / max(a.sum(), 1)), 3)))
    print("tex | quad | colour | px | RMSE atlas vs separate | max diff | energy atlas/separate")
    for r in rows:
        print(" | ".join(map(str, r)))
    # 4x magnified strip of the small-quad cells: separate row over atlas row, per texture
    strips = []
    for t in TEX:
        for kind in ("sep", "atlas"):
            ims = [Image.fromarray(crop(cells[f"{t}|small|{kind}|{c}"]).astype(np.uint8)) for c in COLORS]
            ims = [im.resize((im.width * 8, im.height * 8), Image.NEAREST) for im in ims]
            row = Image.new("RGB", (sum(i.width + 8 for i in ims), max(i.height for i in ims) + 8), (40, 40, 40))
            x = 4
            for im in ims:
                row.paste(im, (x, 4)); x += im.width + 8
            strips.append(row)
    S = Image.new("RGB", (max(s.width for s in strips), sum(s.height for s in strips)), (40, 40, 40))
    y = 0
    for s in strips:
        S.paste(s, (0, y)); y += s.height
    S.save(os.path.join(OUT, "small_quads_x8.png"))


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    {"atlas": atlas, "compare": compare}[sys.argv[1]]()
