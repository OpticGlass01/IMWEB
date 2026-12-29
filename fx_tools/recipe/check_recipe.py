"""저장된 프리팹 검사: 핵심 값이 레시피와 같은지, 게이트 상한과 재질이 맞는지, 재질/텍스처/메시 참조가 모두 폴더 안에 있는지. (UnityPy 필요)
uv run --no-project --python 3.12 --with UnityPy python check_recipe.py <Assets/ult_이름 폴더> <레시피.tsv>"""
import glob, re, sys
import UnityPy
from stage_textures import recipe

out, tsv = sys.argv[1:]
hi = lambda s: float(s.split('..')[-1])  # 범위는 상한만 비교
guid = lambda g: ''.join(x[::-1] for x in re.findall('..', g.hex())) if isinstance(g, bytes) else str(g).replace('-', '')
bad = n = 0
rows, _ = recipe(tsv)
for prefab in sorted({r['prefab'] for r in rows}):
    objs = [(o, o.read_typetree()) for o in UnityPy.load(f'{out}/{prefab}.prefab').objects if o.type.name in ('GameObject', 'ParticleSystem', 'ParticleSystemRenderer')]
    name = {o.path_id: t['m_Name'] for o, t in objs if o.type.name == 'GameObject'}
    ps = {name[t['m_GameObject']['m_PathID']]: t for o, t in objs if o.type.name == 'ParticleSystem'}
    for o, t in objs:  # gate_effects_bundle.py와 같은 조건: 부모와 꺼진 렌더러도 포함
        if o.type.name == 'GameObject': continue
        at = name[t['m_GameObject']['m_PathID']]; n += 1
        if o.type.name == 'ParticleSystem' and t['InitialModule']['maxNumParticles'] > 256:
            bad += 1; print('GATE', prefab, at, 'maxNumParticles', t['InitialModule']['maxNumParticles'])
        if o.type.name == 'ParticleSystemRenderer':  # 빈 재질, 또는 Unity 내장 Default-Particle(Premultiply 셰이더)
            ext = o.assets_file.externals; own = [m['m_PathID'] and m['m_FileID'] and not guid(ext[m['m_FileID'] - 1].guid).startswith('0' * 16) for m in t['m_Materials']]
            if not own or not all(own): bad += 1; print('GATE', prefab, at, '재질이 없거나 내장 재질')
    for r in (r for r in rows if r['prefab'] == prefab):
        p, fly = ps[r['layer']], r['fly'] != '-'
        i, delay = p['InitialModule'], p['startDelay']
        got = dict(delay=delay if isinstance(delay, (int, float)) else delay['scalar'], dur=p['lengthInSec'], life=i['startLifetime']['scalar'],
                   size=i['startSize']['scalar'], speed=i['startSpeed']['scalar'], loop=p['looping'], gravity=i['gravityModifier'], local=p['moveWithTransform'])
        want = dict(delay=hi(r['delay']) + (float(r['fly'].split('@')[1]) if fly else 0), dur=hi(r['dur']), life=hi(r['life']),
                    size=hi(r['size']), speed=0 if fly else hi(r['speed']), loop=0,
                    gravity=0 if r.get('gravity', '-') == '-' else float(r['gravity']), local=r.get('space', '-') != 'World')
        for k in want:
            n += 1
            if abs(got[k] - want[k]) > 1e-3:
                bad += 1; print('DIFF', prefab, r['layer'], k, 'prefab', got[k], 'recipe', want[k])

have = {re.search(r'guid: (\w+)', open(m, encoding='utf-8').read())[1] for m in glob.glob(out + '/**/*.meta', recursive=True)}
refs = 0
for f in glob.glob(out + '/**/*.prefab', recursive=True) + glob.glob(out + '/**/*.mat', recursive=True):
    for g in {guid(e.guid) for o in UnityPy.load(f).objects for e in o.assets_file.externals}:
        refs += 1
        if g not in have and not g.startswith('0' * 16):  # 0000... = Unity 내장
            bad += 1; print('MISSING', f, g)
print(f'values {n}, refs {refs}, bad {bad}')
sys.exit(bad > 0)
