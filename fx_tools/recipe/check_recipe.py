"""저장된 프리팹 검사: 모든 층의 값이 레시피와 같은지, 게이트 상한과 재질이 맞는지, 재질/텍스처/메시 참조가 모두 폴더 안에 있는지. (UnityPy, numpy 필요)
uv run --no-project --python 3.12 --with "UnityPy==1.25.4" --with numpy python check_recipe.py <Assets/ult_이름 폴더> <레시피.tsv>"""
import glob, math, os, re, sys
import numpy as np
import UnityPy
from preview_recipe import euler, expand, f3, keys, two
from stage_textures import recipe

SHAPE = {'Sphere': 0, 'Hemisphere': 2, 'HemisphereShell': 3, 'Cone': 4, 'Box': 5}  # Unity 5.3의 enum 값
RENDER = {'Billboard': 0, 'Stretch': 1, 'HorizontalBillboard': 2, 'VerticalBillboard': 3, 'Mesh': 4}
SHADER = {'add': 200, 'alpha': 203}  # 내장 Particles/Additive, Particles/Alpha Blended
flat = lambda ks: [x for k in ks for x in k]
nums = lambda s: [float(x) for x in s.split(',')]
rgba = lambda c: [c['rgba'] >> b & 255 for b in (0, 8, 16, 24)]
guid = lambda g: ''.join(x[::-1] for x in re.findall('..', g.hex())) if isinstance(g, bytes) else str(g).replace('-', '')


def span(c):  # MinMaxCurve -> [하한, 상한]
    return [c['scalar'] * c[k]['m_Curve'][0]['value'] for k in ('minCurve', 'maxCurve')] if c['minMaxState'] == 3 else [c['scalar']] * 2


def want(c):
    """레시피 한 줄(fly는 이미 두 층으로 나뉨) -> 저장돼 있어야 할 값"""
    kind, _, arg = c['render'].partition(':'); sh, _, sa = c['shape'].partition(':')
    col = [nums(x) for x in two(c['color'])]; on = c['alpha'] != '-' or c['color_life'] != '-'
    cl = [[float(a), *nums(b)] for a, b in (k.split(':') for k in c['color_life'].split(' '))] if c['color_life'] != '-' else [[0, 255, 255, 255], [100, 255, 255, 255]]
    return dict(pos=f3(c['pos']), rot=euler(*f3(c['rot'])).ravel(), delay=[float(c['delay'])], dur=[float(c['dur'])], loop=[0], gravity=[0 if c['gravity'] == '-' else float(c['gravity'])], local=[c['space'] != 'World'],
                **{k: [float(x) for x in two(c[k])] for k in ('life', 'speed', 'size', 'spin0')}, color=(col[0] if col[0] != col[1] else col[1]) + col[1],
                rate=[1, float(c['rate'])], burst=flat(keys(c['burst'])) if c['burst'] != '-' else [], shape=[SHAPE[sh], *nums(sa)] if sh != '-' else [],
                sheet=[*map(int, c['sheet'].split(':')[0].split('x')), *([2] if c['sheet'].endswith('random') else [1] if c['sheet'].endswith('play') else [0, (int(c['sheet'].split(':')[1]) - .5) / np.prod([int(x) for x in c['sheet'].split(':')[0].split('x')])])] if c['sheet'] != '-' else [],
                alpha=flat([t, a * 255] for t, a in (keys(c['alpha']) if c['alpha'] != '-' else [[0, 1], [100, 1]])) if on else [], color_life=flat(cl) if on else [],
                grow=flat(keys(c['grow'])) if c['grow'] != '-' else [], render=[RENDER[kind]] + ([float(arg), 0, 0] if kind == 'Stretch' else []), order=[c['order']],
                mesh='spear_' + arg.replace(',', '_') + '.asset' if kind == 'Mesh' else '', blend=[SHADER[c['blend']]], texture=c['texture'].replace('@90', '_r90') + '.png')


def got(tr, p, r, mesh, mat):
    i, s, u, g, z, e = p['InitialModule'], p['ShapeModule'], p['UVModule'], p['ColorModule'], p['SizeModule'], p['EmissionModule']
    q = [tr['m_LocalRotation'][k] for k in 'xyzw']; X, Y, Z, W = q; sc, gr = i['startColor'], g['gradient']['maxGradient']; hi = rgba(sc['maxColor'])
    d = p['startDelay']; grad = lambda t, n, f: flat([gr[f'{t}{k}'] / 655.35, *f(rgba(gr[f'key{k}']))] for k in range(gr[n]))
    return dict(pos=[tr['m_LocalPosition'][k] for k in 'xyz'], delay=[d if isinstance(d, (int, float)) else d['scalar']], dur=[p['lengthInSec']], loop=[p['looping']], gravity=[i['gravityModifier']], local=[p['moveWithTransform']],
                rot=[1 - 2 * (Y * Y + Z * Z), 2 * (X * Y - Z * W), 2 * (X * Z + Y * W), 2 * (X * Y + Z * W), 1 - 2 * (X * X + Z * Z), 2 * (Y * Z - X * W), 2 * (X * Z - Y * W), 2 * (Y * Z + X * W), 1 - 2 * (X * X + Y * Y)],
                life=span(i['startLifetime']), speed=span(i['startSpeed']), size=span(i['startSize']), spin0=[math.degrees(x) for x in span(i['startRotation'])], color=(rgba(sc['minColor']) if sc['minMaxState'] == 2 else hi) + hi,
                rate=[e['enabled'], e['rate']['scalar']], burst=flat([e[f'time{k}'], e[f'cnt{k}']] for k in range(e['m_BurstCount'])),
                shape=[s['type'], *([s['boxX'], s['boxY'], s['boxZ']] if s['type'] == 5 else [s['radius'], s['angle']] if s['type'] == 4 else [s['radius']])] if s['enabled'] else [],
                sheet=[u['tilesX'], u['tilesY'], u['frameOverTime']['minMaxState'], *([u['frameOverTime']['scalar']] if u['frameOverTime']['minMaxState'] == 0 else [])] if u['enabled'] else [], alpha=grad('atime', 'm_NumAlphaKeys', lambda c: c[3:]) if g['enabled'] else [], color_life=grad('ctime', 'm_NumColorKeys', lambda c: c[:3]) if g['enabled'] else [],
                grow=flat([k['time'] * 100, k['value'] * z['curve']['scalar']] for k in z['curve']['maxCurve']['m_Curve']) if z['enabled'] else [], order=[r['m_SortingOrder']],
                render=[r['m_RenderMode']] + ([r['m_LengthScale'], r['m_VelocityScale'], r['m_CameraVelocityScale']] if r['m_RenderMode'] == 1 else []), mesh=mesh if r['m_RenderMode'] == 4 else '', blend=mat[:1], texture=mat[1])


def same(k, a, b):
    if isinstance(a, str) or isinstance(b, str): return a == b
    if len(a) != len(b): return False
    tol = 1 if k in ('color', 'color_life', 'alpha') else 2e-3  # 색은 8비트로 저장된다
    return bool(np.all(np.abs(np.array(a, float) - np.array(b, float)) <= np.maximum(tol, 1e-5 * np.abs(np.array(b, float)))))


def main(out, tsv):
    bad = n = refs = 0
    have = {re.search(r'guid: (\w+)', open(m, encoding='utf-8').read())[1]: m[:-5] for m in glob.glob(out + '/**/*.meta', recursive=True)}
    ref = lambda o, p: have.get(guid(o.assets_file.externals[p['m_FileID'] - 1].guid), '') if p['m_FileID'] else ''  # 참조가 가리키는 폴더 안 파일

    def material(path):  # [셰이더 번호, 텍스처 파일 이름]
        o = next(iter(UnityPy.load(path).objects)); t = o.read_typetree(); tex = {k['name'] if isinstance(k, dict) else k: v for k, v in t['m_SavedProperties']['m_TexEnvs']}
        return [t['m_Shader']['m_PathID'], os.path.basename(ref(o, tex['_MainTex']['m_Texture']))]

    rows, _ = recipe(tsv)
    for i, r in enumerate(rows, 1): r['order'] = i
    for prefab in sorted({r['prefab'] for r in rows}):
        objs = [(o, o.read_typetree()) for o in UnityPy.load(f'{out}/{prefab}.prefab').objects if o.type.name in ('GameObject', 'Transform', 'ParticleSystem', 'ParticleSystemRenderer')]
        name = {o.path_id: t['m_Name'] for o, t in objs if o.type.name == 'GameObject'}
        part = {(o.type.name, name[t['m_GameObject']['m_PathID']]): (o, t) for o, t in objs if o.type.name != 'GameObject'}
        for (kind, at), (o, t) in part.items():  # gate_effects_bundle.py와 같은 조건: 부모와 꺼진 렌더러도 포함
            n += 1
            if kind == 'ParticleSystem' and t['InitialModule']['maxNumParticles'] > 256:
                bad += 1; print('GATE', prefab, at, 'maxNumParticles', t['InitialModule']['maxNumParticles'])
            if kind == 'ParticleSystemRenderer' and not (t['m_Materials'] and all(ref(o, m) for m in t['m_Materials'])):  # 빈 재질, 또는 Unity 내장 Default-Particle(Premultiply 셰이더)
                bad += 1; print('GATE', prefab, at, '재질이 없거나 폴더 밖/내장 재질')
        layers = {c['layer']: c for c in expand([r for r in rows if r['prefab'] == prefab])}
        for at in sorted(set(layers) ^ (set(name.values()) - {prefab})): bad += 1; print('LAYER', prefab, at, '프리팹에 없음' if at in layers else '레시피에 없음')
        for at in sorted(set(layers) & set(name.values())):
            o, r = part['ParticleSystemRenderer', at]; w = want(layers[at])
            mat = ref(o, r['m_Materials'][0]) if r['m_Materials'] else ''
            g = got(part['Transform', at][1], part['ParticleSystem', at][1], r, os.path.basename(ref(o, r['m_Mesh'])), material(mat) if mat else [0, ''])
            for k in w:
                n += 1
                if not same(k, g[k], w[k]): bad += 1; print('DIFF', prefab, at, k, 'prefab', g[k], 'recipe', w[k])
    for f in glob.glob(out + '/**/*.prefab', recursive=True) + glob.glob(out + '/**/*.mat', recursive=True):
        for g in {guid(e.guid) for o in UnityPy.load(f).objects for e in o.assets_file.externals}:
            refs += 1
            if g not in have and not g.startswith('0' * 16):  # 0000... = Unity 내장
                bad += 1; print('MISSING', f, g)
    print(f'values {n}, refs {refs}, bad {bad}')
    return bad > 0


if __name__ == '__main__': sys.exit(main(*sys.argv[1:]))
