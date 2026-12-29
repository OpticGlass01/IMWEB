"""영상 프레임과 Unity 렌더를 같은 시각끼리 나란히 놓은 그림을 만든다. (Pillow 필요)
프레임: ffmpeg -ss <첫 프레임 초> -t 3.5 -i v.mp4 -vf "fps=30,scale=960:-1" frames/%03d.png
python compare_frames.py <frames 폴더> <렌더 폴더> <첫 프레임 초> <스킬 시작 초> <출력.jpg> 0.8,1.0,1.5 [렌더 이름표, 기본 Unity]"""
import sys
from PIL import Image, ImageDraw

frames, shots, first, start, out, times = sys.argv[1:7]
name = sys.argv[7] if len(sys.argv) > 7 else 'Unity'
T, W, H = [float(t) for t in times.split(',')], 400, 225
sheet = Image.new('RGB', (W * 4 + 8, H * ((len(T) + 1) // 2)))
draw = ImageDraw.Draw(sheet)
for i, t in enumerate(T):
    k = round((t + float(start) - float(first)) * 30) + 1
    for j, (label, path) in enumerate([('video', f'{frames}/{k:03d}.png'), (name, f'{shots}/{t:.3f}.png')]):
        x, y = i % 2 * (W * 2 + 8) + j * W, i // 2 * H
        sheet.paste(Image.open(path).convert('RGB').resize((W, H)), (x, y))
        draw.text((x + 6, y + 6), f'{label} {t:.2f}s', fill=(0, 255, 0))
sheet.save(out, quality=88)
