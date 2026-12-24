# Preview strips: one row per prefix, frames sorted by name (…_t0.12.png), labelled.
# usage: python montage.py <dir> <out.png> <prefix> [<prefix>...]   (optional --scale 0.5)
import sys, os, glob
from PIL import Image, ImageDraw

args = sys.argv[1:]
scale = 1.0
if "--scale" in args:
    i = args.index("--scale"); scale = float(args[i + 1]); del args[i:i + 2]
d, out, prefixes = args[0], args[1], args[2:]
rows = []
for p in prefixes:
    fs = sorted(f for f in glob.glob(os.path.join(d, p + "*.png")) if os.path.basename(f)[len(p):].startswith(("_t", "t")))
    if not fs:
        fs = sorted(glob.glob(os.path.join(d, p + "*.png")))
    ims = [Image.open(f).convert("RGB") for f in fs]
    if scale != 1.0:
        ims = [im.resize((int(im.width * scale), int(im.height * scale))) for im in ims]
    rows.append((p, fs, ims))
W = max(sum(im.width for im in ims) for _, _, ims in rows if ims)
H = sum((max(im.height for im in ims) if ims else 0) + 16 for _, _, ims in rows)
out_im = Image.new("RGB", (W, H), (25, 25, 25))
dr = ImageDraw.Draw(out_im)
y = 0
for p, fs, ims in rows:
    x = 0
    for f, im in zip(fs, ims):
        out_im.paste(im, (x, y + 16))
        dr.text((x + 3, y + 2), os.path.basename(f)[:-4], fill=(255, 220, 0))
        x += im.width
    y += (max(im.height for im in ims) if ims else 0) + 16
out_im.save(out)
print(out, out_im.size)
