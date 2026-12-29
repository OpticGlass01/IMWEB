"""Unity 없이 레시피를 그려 보는 근사 렌더러. SkillFxBuilder의 Shots와 같은 카메라, 같은 파일 이름. (Pillow, numpy 필요)
python preview_recipe.py <레시피.tsv> <Assets/ult_이름> <출력 폴더> 0.8,1.0,1.5 [--yaw 90] [--dist 1.2] [--place "이름=x,y,z;이름_hit=x,y,z"] [--size 960] [--only 층,층]
--dist는 카메라 거리 배율(영상 카메라가 더 먼 스킬), --place는 공격자와 표적이 떨어진 스킬에서 프리팹을 놓을 자리. 빌더의 -dist, -place와 같다.
출력은 compare_frames.py에 그대로 넣는다. 무작위 값은 Unity와 다르므로 입자 하나하나의 위치는 비교하지 않는다.
최종 확인은 Unity 5.3 렌더로 한다. 이 그림은 시각, 크기, 색, 층 구성을 맞추는 용도다."""
import argparse, math, os
import numpy as np
from PIL import Image
from stage_textures import recipe

f3 = lambda s: np.array([float(x) for x in s.split(',')])
two = lambda s: s.split('..') if '..' in s else [s, s]
keys = lambda s: [[float(x) for x in k.split(':')] for k in s.split(' ')]


FLAT = .5 ** .5  # Unity 5.3의 Horizontal/VerticalBillboard는 Size보다 작게 그려진다. 에밀리 Unity 렌더와 맞춘 값


LAG = .02  # Unity 5.3은 Delay가 끝나고 약 0.02초 뒤에 첫 입자를 낸다. Simulate와 실제 재생(30, 60fps)에서 잰 값


def euler(x, y, z):  # Unity: Z, X, Y 순서, 왼손 좌표계
    x, y, z = np.radians([x, y, z]); c, s = np.cos, np.sin
    rx = np.array([[1, 0, 0], [0, c(x), -s(x)], [0, s(x), c(x)]])
    ry = np.array([[c(y), 0, s(y)], [0, 1, 0], [-s(y), 0, c(y)]])
    rz = np.array([[c(z), -s(z), 0], [s(z), c(z), 0], [0, 0, 1]])
    return ry @ rx @ rz


def expand(rows):
    """빌더의 Build처럼 fly 층을 날아오는 입자와 멈춘 입자로 나눈다."""
    for c in rows:
        c = {'color_life': '-', 'gravity': '-', 'space': '-', **c}
        if c['fly'] != '-':
            d, t = (float(x) for x in c['fly'].split('@'))
            o = f3(c['pos']) - euler(*f3(c['rot']))[:, 2] * d
            yield {**c, 'layer': c['layer'] + '_fly', 'pos': ','.join(map(str, o)), 'speed': str(d / t), 'life': str(t),
                   'alpha': '-', 'grow': '-', 'color_life': '-', 'gravity': '-'}
            c.update(delay=str(float(c['delay']) + t), speed='0')
        yield c


def births(c):
    dur, rate, out = float(c['dur']), float(c['rate']), []
    if rate: out += [LAG + k / rate for k in range(1, int(dur * rate) + 1)]
    if c['burst'] != '-':
        for t, n in keys(c['burst']): out += [t] * int(n)
    d = float(c['delay']); first = (math.floor((d + LAG) * 30 + 1e-3) + 1) / 30  # 0초 Burst는 Delay + LAG가 지난 첫 프레임(30fps)에 나이 0으로 나온다
    return np.array([first if t == 0 else d + t for t in out])


def emit(shape, rng, n):
    """로컬 시작 위치와 방향. 방출 방향은 +Z."""
    pos, d = np.zeros((n, 3)), np.tile([0., 0, 1], (n, 1))
    if shape == '-': return pos, d
    kind, arg = shape.split(':'); a = [float(x) for x in arg.split(',')]
    if kind == 'Box': return (rng.random((n, 3)) - .5) * a, d
    if kind.startswith('Cone'):
        th, r = rng.random(n) * 2 * np.pi, np.sqrt(rng.random(n)); tilt = np.radians(a[1]) * r
        u = np.stack([np.cos(th), np.sin(th), 0 * th], 1)
        return u * (r * a[0])[:, None], u * np.sin(tilt)[:, None] + d * np.cos(tilt)[:, None]
    v = rng.normal(size=(n, 3)); v /= np.linalg.norm(v, axis=1)[:, None]
    if kind.startswith('Hemisphere'): v[:, 2] = abs(v[:, 2])
    r = a[0] * (np.ones(n) if kind.endswith('Shell') else np.cbrt(rng.random(n)))
    return v * r[:, None], v


class View:
    def __init__(self, w, yaw=0, dist=1):
        self.w, self.h, self.fill = w, w * 9 // 16, 0
        ry = euler(0, yaw, 0); self.c = ry @ [7, 9, 7] * dist; self.r = ry @ euler(40, 225, 0)
        t = math.tan(math.radians(20)); self.k = self.h / 2 / t
        x = (np.arange(self.w) + .5 - self.w / 2) / self.k; y = (self.h / 2 - np.arange(self.h) - .5) / self.k
        self.x, self.y = np.meshgrid(x, y)
        self.img = np.zeros((self.h, self.w, 3), np.float32); self.z = np.full((self.h, self.w), 1e9)
        ax = np.array([.35, .9, .35]); d = np.stack([self.x, self.y, 0 * self.x + 1], -1) @ self.r.T / ax  # 표적 자리의 캡슐
        o = (self.c - [0, .9, 0]) / ax; a, b, q = (d * d).sum(-1), d @ o, o @ o - 1; disc = b * b - a * q; hit = disc > 0
        self.z[hit] = ((-b - np.sqrt(np.maximum(disc, 0))) / a)[hit]; self.img[hit] = [.45, .2, .18]

    def draw(self, p0, u, v, uv, tex, col, blend, tri=False):
        """평면 p0 + s*u + t*v 를 광선과 교차시켜 그린다. uv: (s,t) -> 텍스처 좌표(0..1, 아래가 0)."""
        m = np.stack([u, v, p0 - self.c], 1); m = self.r.T @ m
        q = [m[:, 2], m[:, 2] + m[:, 0], m[:, 2] + m[:, 1]] + ([] if tri else [m[:, 2] + m[:, 0] + m[:, 1]])
        if all(p[2] < .3 for p in q) or abs(np.linalg.det(m)) < 1e-9: return
        ys, xs = slice(None), slice(None)
        if all(p[2] > .3 for p in q):
            px = [p[0] / p[2] * self.k + self.w / 2 for p in q]; py = [self.h / 2 - p[1] / p[2] * self.k for p in q]
            x0, x1, y0, y1 = max(0, int(min(px))), min(self.w, int(max(px)) + 2), max(0, int(min(py))), min(self.h, int(max(py)) + 2)
            if x0 >= x1 or y0 >= y1: return
            ys, xs = slice(y0, y1), slice(x0, x1)
        n = np.linalg.inv(m); X, Y = self.x[ys, xs], self.y[ys, xs]
        a, b, c = (n[i, 0] * X + n[i, 1] * Y + n[i, 2] for i in range(3))
        with np.errstate(divide='ignore', invalid='ignore'): s, t, z = a / c, b / c, 1 / c
        ok = (c > 0) & (z > .3) & (s >= 0) & (t >= 0) & ((s + t <= 1) if tri else (s <= 1) & (t <= 1)) & (z < self.z[ys, xs])
        if not ok.any(): return
        self.fill += ok.sum()
        tu, tv = uv(s[ok], t[ok]); H, W = tex.shape[:2]
        fx, fy = tu * W - .5, (1 - tv) * H - .5; ix, iy = np.floor(fx).astype(int), np.floor(fy).astype(int); fx, fy = (fx - ix)[:, None], (fy - iy)[:, None]
        g = lambda dx, dy: tex[np.clip(iy + dy, 0, H - 1), np.clip(ix + dx, 0, W - 1)]  # 빌더의 Clamp와 같음
        px = ((g(0, 0) * (1 - fx) + g(1, 0) * fx) * (1 - fy) + (g(0, 1) * (1 - fx) + g(1, 1) * fx) * fy) * col
        dst = self.img[ys, xs]; al = np.clip(px[:, 3:], 0, 1); rgb = np.clip(px[:, :3], 0, 1)
        dst[ok] = np.clip(rgb * al + dst[ok] * (1 - al if blend == 'alpha' else 1), 0, 1)


def spear(spec):  # 빌더의 Spear와 같은 꼭짓점: (삼각형 꼭짓점, uv)
    back, front, rad = (float(x) for x in spec.split(','))
    v, uv, t = [], [], []
    for e in range(2):
        for i in range(5):
            a = i * math.pi / 2; v.append([math.cos(a) * rad, math.sin(a) * .5 * rad, -back * .5 if e == 0 else front * .2]); uv.append([.72 if i % 2 else .5, .5])
    for i in range(4): t += [[i, i + 5, i + 1], [i + 1, i + 5, i + 6]]
    for e in range(2):
        for i in range(4): k = len(v); v.append([0, 0, front if e else -back]); uv.append([.5, e]); t.append([i, i + 1, k] if e == 0 else [i + 6, i + 5, k])
    return np.array(v), np.array(uv, float), t


def textures(folder):
    cache = {}
    def get(name):
        if name not in cache:
            im = Image.open(os.path.join(folder, name.replace('@90', '_r90') + '.png')).convert('RGBA')
            if max(im.size) > 256: im = im.resize([max(1, s * 256 // max(im.size)) for s in im.size], Image.Resampling.BOX)  # 임포트 상한
            cache[name] = np.asarray(im, np.float32) / 255
        return cache[name]
    return get


def layer(view, c, tex, now, seed, at=(0, 0, 0)):
    rng = np.random.default_rng(seed); b = births(c); n = len(b)
    rnd = lambda k, i=slice(None): (lambda lo, hi: lo + (hi - lo) * rng.random(n))(*(float(x) for x in two(c[k])))
    life, speed, size, spin = np.maximum(rnd('life'), .05), rnd('speed'), rnd('size'), np.radians(rnd('spin0'))
    lo, hi = (f3(x) / 255 for x in two(c['color'])); col = lo + (hi - lo) * rng.random((n, 1))
    pos, d = emit(c['shape'], rng, n); pick = rng.random(n)
    R = euler(*f3(c['rot'])); base = f3(c['pos']) + at; g = 0 if c['gravity'] == '-' else -9.81 * float(c['gravity'])
    kind, _, arg = c['render'].partition(':'); cr, cu, cf = view.r.T
    sheet = None if c['sheet'] == '-' else c['sheet'].split(':'); nx, ny = map(int, sheet[0].split('x')) if sheet else (1, 1)
    curve = lambda k, x: np.interp(x * 100, *zip(*keys(c[k]))) if c[k] != '-' else 1
    ck = None if c['color_life'] == '-' else [(float(k.split(':')[0]), f3(k.split(':')[1]) / 255) for k in c['color_life'].split(' ')]
    for i in np.nonzero((b <= now + 1e-6) & (now - b < life - 1e-6))[0]:
        age = now - b[i]; x = age / life[i]; vel = R @ d[i] * speed[i]; p = base + R @ pos[i] + vel * age + [0, g * age * age / 2, 0]; vel = vel + [0, g * age, 0]
        s = size[i] * curve('grow', x); k = col[i].copy(); k[3] *= curve('alpha', x)
        if ck: k[:3] *= [np.interp(x * 100, [q[0] for q in ck], [q[1][j] for q in ck]) for j in range(3)]
        fr = int(sheet[1]) - 1 if sheet and sheet[1].isdigit() else min(int((pick[i] if sheet and sheet[1] == 'random' else x) * nx * ny), nx * ny - 1); fx, fy = fr % nx, fr // nx
        uv = lambda a, e: ((np.clip(a, .001, .999) + fx) / nx, (ny - 1 - fy + np.clip(e, .001, .999)) / ny)
        if kind == 'Mesh':
            vs, us, ts = spear(arg); vs = p + (vs * s) @ R.T
            for t in ts:
                A, B, C = us[t]; view.draw(vs[t[0]], vs[t[1]] - vs[t[0]], vs[t[2]] - vs[t[0]], lambda a, e: ((A[0] + a * (B[0] - A[0]) + e * (C[0] - A[0])), (A[1] + a * (B[1] - A[1]) + e * (C[1] - A[1]))), tex, k, c['blend'], True)
            continue
        if kind == 'Stretch':  # 위치가 앞끝이고 뒤로 늘어난다. 텍스처 가로 = 길이 방향이고 앞끝이 텍스처 왼쪽(U = 0)
            q = np.linalg.norm(vel)
            if q < 1e-6: continue
            ax = vel / q; side = np.cross(ax, p - view.c); side /= max(np.linalg.norm(side), 1e-6); L = s * float(arg)
            view.draw(p - ax * L - side * s / 2, ax * L, side * s, lambda a, e: uv(1 - a, e), tex, k, c['blend']); continue
        a, e = {'Billboard': (cr, cu), 'HorizontalBillboard': (np.array([FLAT, 0, 0]), np.array([0, 0, FLAT])), 'VerticalBillboard': (cr * FLAT, np.array([0, FLAT, 0]))}[kind]
        cs, sn = math.cos(spin[i]), math.sin(spin[i]); u, v = (a * cs - e * sn) * s, (a * sn + e * cs) * s
        view.draw(p - u / 2 - v / 2, u, v, uv, tex, k, c['blend'])


def render(rows, folder, now, w=960, yaw=0, dist=1, place={}):
    view = View(w, yaw, dist); tex = textures(folder); now = round(now * 30) / 30  # Shots와 같은 30fps 격자
    for i, c in enumerate(expand(rows)): layer(view, c, tex(c['texture']), now, i * 77 + 5, place.get(c['prefab'], (0, 0, 0)))
    im = Image.fromarray((view.img * 255 + .5).astype(np.uint8)); im.info['overdraw'] = view.fill / (view.w * view.h); return im


if __name__ == '__main__':
    ap = argparse.ArgumentParser(); ap.add_argument('tsv'); ap.add_argument('folder'); ap.add_argument('out'); ap.add_argument('at')
    ap.add_argument('--yaw', type=float, default=0); ap.add_argument('--size', type=int, default=960); ap.add_argument('--only')
    ap.add_argument('--dist', type=float, default=1); ap.add_argument('--place', default='')
    a = ap.parse_args(); rows, _ = recipe(a.tsv); os.makedirs(a.out, exist_ok=True)
    place = {k: f3(v) for k, v in (p.split('=') for p in a.place.split(';') if p)}
    assert set(place) <= {r['prefab'] for r in rows}, f'없는 프리팹: {a.place}'
    if a.only: rows = [r for r in rows if r['layer'] in a.only.split(',')]
    for t in a.at.split(','):
        im = render(rows, a.folder, float(t), a.size, a.yaw, a.dist, place); im.save(f'{a.out}/{float(t):.3f}.png')
        print(f"{float(t):.3f}s 화면을 {im.info['overdraw']:.1f}겹 덮음")  # 모바일 부담 기준. 에밀리는 최대 약 6겹
