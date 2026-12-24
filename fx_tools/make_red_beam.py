# Red beam cross-profile texture from the original battle recording (2026-11-17, frames 184-197,
# beam 1 single side, additive contribution = frame - pre-beam background, 1 tile = 91 px perpendicular).
# Encoding for Particles/Additive with _TintColor 0.5 (x1): screen add = tex.rgb * tex.a.
import sys, numpy as np, cv2
T = [0.00,0.06,0.08,0.10,0.12,0.14,0.16,0.18,0.20,0.22,0.24,0.26,0.28,0.30]
RGB = [(238,150,143),(236,147,138),(213,119,114),(172,81,79),(129,48,45),(103,34,31),(84,29,26),
       (68,26,22),(56,22,18),(43,17,15),(32,13,11),(22,8,8),(16,6,7),(0,0,0)]   # 0.30 = box edge: taper to 0 (measured 11,5,7 = noise level)
THICK, ROWS, COLS = 0.60, 32, 128   # beam box is 0.60u across (BuildLaserPrefab.THICKNESS)
def prof(t):
    t = abs(t); c = np.array(RGB, float)
    return np.array([np.interp(t, T, c[:, k], right=0.0) for k in range(3)])
img = np.zeros((ROWS, COLS, 4), np.uint8)
for r in range(ROWS):
    t = (r + 0.5) / ROWS * THICK - THICK / 2
    c = prof(t); a = c.max() / 255.0
    rgb = c / a if a > 0 else np.zeros(3)
    img[r, :, 0:3] = np.clip(np.round(rgb[::-1]), 0, 255)   # BGR
    img[r, :, 3] = int(round(a * 255))
cv2.imwrite(sys.argv[1], img)
for r in range(0, ROWS // 2 + 1, 2):
    t = (r + 0.5) / ROWS * THICK - THICK / 2
    print(f"{t:+.3f}", img[r, 0, 2::-1].tolist(), img[r, 0, 3])
assert img[ROWS // 2, 0, 3] > 230 and img[0, 0, 3] < 10
