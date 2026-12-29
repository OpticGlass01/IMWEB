"""저장된 프리팹 검사: 핵심 값이 레시피와 같은지, 재질/텍스처/메시 참조가 모두 폴더 안에 있는지. (UnityPy 필요)
python check_recipe.py <Assets/ult_이름 폴더> <레시피.tsv>"""
import csv, glob, re, sys
import UnityPy

out, tsv = sys.argv[1:]
hi = lambda s: float(s.split('..')[-1])  # 범위는 상한만 비교
bad = n = 0
rows = list(csv.DictReader(open(tsv, encoding='utf-8'), delimiter='\t'))
for prefab in sorted({r['prefab'] for r in rows}):
    objs = [(o, o.read_typetree()) for o in UnityPy.load(f'{out}/{prefab}.prefab').objects if o.type.name in ('GameObject', 'ParticleSystem')]
    name = {o.path_id: t['m_Name'] for o, t in objs if o.type.name == 'GameObject'}
    ps = {name[t['m_GameObject']['m_PathID']]: t for o, t in objs if o.type.name == 'ParticleSystem'}
    for r in (r for r in rows if r['prefab'] == prefab):
        p, fly = ps[r['layer']], r['fly'] != '-'
        i, delay = p['InitialModule'], p['startDelay']
        got = dict(delay=delay if isinstance(delay, (int, float)) else delay['scalar'], dur=p['lengthInSec'], life=i['startLifetime']['scalar'],
                   size=i['startSize']['scalar'], speed=i['startSpeed']['scalar'], loop=p['looping'])
        want = dict(delay=hi(r['delay']) + (float(r['fly'].split('@')[1]) if fly else 0), dur=hi(r['dur']), life=hi(r['life']),
                    size=hi(r['size']), speed=0 if fly else hi(r['speed']), loop=0)
        for k in want:
            n += 1
            if abs(got[k] - want[k]) > 1e-3:
                bad += 1; print('DIFF', prefab, r['layer'], k, 'prefab', got[k], 'recipe', want[k])

have = {re.search(r'guid: (\w+)', open(m, encoding='utf-8').read())[1] for m in glob.glob(out + '/**/*.meta', recursive=True)}
guid = lambda g: ''.join(x[::-1] for x in re.findall('..', g.hex())) if isinstance(g, bytes) else str(g).replace('-', '')
refs = 0
for f in glob.glob(out + '/**/*.prefab', recursive=True) + glob.glob(out + '/**/*.mat', recursive=True):
    for g in {guid(e.guid) for o in UnityPy.load(f).objects for e in o.assets_file.externals}:
        refs += 1
        if g not in have and not g.startswith('0' * 16):  # 0000... = Unity 내장
            bad += 1; print('MISSING', f, g)
print(f'values {n}, refs {refs}, bad {bad}')
sys.exit(bad > 0)
