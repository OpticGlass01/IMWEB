# Stage the textures of the colour lasers (same template as the blue 1184 laser) into the E: build shell.
# For every blue texture the template uses, per colour: the pack's own original of that sprite in that colour when
# tex_recolor_audit found one (use_original), else the kept hue-rotated file from recolor_out/. The beam body
# (laser_beam.png, our own texture) is hue-rotated the same way. Writes <project>/color_laser_map.tsv
# (blue texture, colour, asset path) for ColorLaserFx.cs, which builds the prefabs from it.
# 2026-11-12 (original-shot comparison, ref_shots/compare_result.json):
#   * blue beam re-hued to the original royal blue (H225; ours was H200) from laser_beam_src.png (the 11-10 texture)
#   * red laser = the original pink-red laser of ref_8. Every layer is an ORIGINAL texture, none generated:
#     the 784 hit's own aw_explosion_05 / max_particle_02 / max_bullet_fire_04, glow_hot_red (trove) for glows,
#     glowring_white (trove, grey) x the re-hued ring Start Color. Only the beam body (our own texture) is rotated.
#   * also copies the trove originals the big hits use (RefFixFx.cs): max_bullet_fire_00, max_particle_00
# usage: python color_laser_tex.py
import os, sys, json, glob, shutil
import numpy as np
from PIL import Image
from tex_recolor_fit import load
from tex_recolor import hue_rotate, OUT

PROJ = os.environ.get("MOE_UNITY_PROJECT", "New Unity Project") + "/"
TEX = "Assets/fx_battle/Texture2D/"
TROVE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../source_trove/일러스트/픽시/오리지널")
BEAM_SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), "laser_beam_src.png")
COLORS = ["orange", "purple"]
HUE = {"blue": 225, "orange": 30, "purple": 276, "red": 348}
# blue template texture -> recolor_out / audit key (the 784 hit sprites the blue ones replaced, same shape)
LAYERS = {"glow_blue_001": "glow_blue_001", "glowring02": "glowring02", "glow_ball3_blue": "glow_ball3_blue",
          "aw_explosion_03": "aw_explosion_05", "max_particle_01": "max_particle_02"}
# red: blue template texture -> original texture (in Texture2D already, or copied from the trove)
RED = {"glow_blue_001": "glow_hot_red", "glow_ball3_blue": "glow_hot_red", "glowring02": "glowring_white",
       "aw_explosion_03": "aw_explosion_05", "max_particle_01": "max_particle_02",
       "max_bullet_fire_04_gray": "max_bullet_fire_04"}
TROVE_COPY = ["glow_hot_red", "glowring_white", "max_bullet_fire_00", "max_particle_00"]


def trove(name):
    hits = sorted(glob.glob(os.path.join(TROVE, "*", name + "-CAB-*.png")))
    if not hits: sys.exit("not in trove: " + name)
    return hits[0]


def beam(hue, dst):
    A, a = load(BEAM_SRC); w, h = Image.open(BEAM_SRC).size
    P = hue_rotate(A, A.max(1) * a, hue / 360)
    px = np.concatenate([P, a[:, None]], 1).reshape(h, w, 4)
    Image.fromarray((np.clip(px, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA").save(PROJ + dst)


def main():
    rows = {(r["tex"], r["theme"]): r for r in json.load(open(os.path.join(OUT, "audit.json"), encoding="utf-8"))["rows"]}
    for n in TROVE_COPY:
        if not os.path.exists(PROJ + TEX + n + ".png"): shutil.copyfile(trove(n), PROJ + TEX + n + ".png")
    beam(HUE["blue"], "Assets/laser/laser_beam.png")
    out = []
    for c in COLORS:
        for blue, key in LAYERS.items():
            r = rows[(key, c)]
            if r["verdict"] == "existing":
                src = r["use_original"]
                dst = TEX + os.path.basename(src).split("-CAB-")[0].split(".png")[0] + ".png"
            elif r["verdict"] == "keep":
                src, dst = os.path.join(OUT, r["file"]), f"{TEX}color_laser/{key}_{c}.png"
            else:
                sys.exit(f"{key} {c}: audit verdict {r['verdict']} - no texture for this colour")
            os.makedirs(os.path.dirname(PROJ + dst), exist_ok=True)
            shutil.copyfile(src, PROJ + dst)
            out.append((blue, c, dst))
        out.append(("laser_beam", c, f"Assets/laser/laser_beam_{c}.png"))
        beam(HUE[c], out[-1][2])
    for blue, orig in RED.items():
        assert os.path.exists(PROJ + TEX + orig + ".png"), orig
        out.append((blue, "red", TEX + orig + ".png"))
    out.append(("laser_beam", "red", "Assets/laser/laser_beam_red.png"))
    beam(HUE["red"], out[-1][2])
    with open(PROJ + "color_laser_map.tsv", "w", encoding="utf-8") as f:
        for r in out: f.write("\t".join(r) + "\n")
    for r in out: print("\t".join(r))


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    main()
