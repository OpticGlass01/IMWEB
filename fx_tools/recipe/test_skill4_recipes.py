"""Skill 4 레시피, 텍스처, .meta 정적 검사. Unity 없이 돈다. (pytest, Pillow, numpy 필요)
python -m pytest fx_tools/recipe/test_skill4_recipes.py -q [-k eres]
원본 텍스처 대조는 환경 변수 MOE_PIXIE_DIR(= .../source_trove/일러스트/픽시/오리지널)이 있을 때만 한다."""
import glob, os, re
from collections import Counter
import numpy as np
import pytest
from PIL import Image
import preview_recipe as pv
from stage_textures import has_alpha, recipe, source

HERE = os.path.dirname(os.path.abspath(__file__))
SHELL = os.path.join(HERE, '..', '..', 'unity53_shell', 'Assets')
PIXIE = {'emily': '에밀리', 'eres': '에레스', 'puris': '퓨리스', 'jini': '지니', 'rabi': '라비', 'ariel': '에리얼',
         'airin': '아이린', 'neiz': '네이즈', 'debi': '데비', 'anna': '안나', 'april': '에이프릴',
         'aki': '아키', 'qubi': '큐비', 'maydi': '메이디', 'yulia': '율리아', 'mayo': '마요',
         'rita': '리타', 'rasis': '라시스', 'kana': '카나', 'rodi': '로디', 'karu': '카루',
         'florence': '플로렌스', 'rahel': '라헬', 'ophelia': '오필리아', 'madeleine': '마들렌', 'crua': '크루아', 'miku': '../콜라보/미쿠',
         'bri': '브리', 'noel': '노엘', 'lucy': '루시', 'rocinante': '로시난테', 'laila': '라일라', 'ami': '아미'}
TSV = {os.path.basename(f).split('_')[0]: f for f in glob.glob(HERE + '/*.tsv')}
BASE = 'prefab layer texture blend sheet render pos rot delay dur life speed size spin0 color rate burst shape alpha grow fly'.split()
SHAPE = {'Sphere': 1, 'Hemisphere': 1, 'HemisphereShell': 1, 'Cone': 2, 'Box': 3}
RENDER = {'Billboard': 0, 'HorizontalBillboard': 0, 'VerticalBillboard': 0, 'Stretch': 1, 'Mesh': 3}
read = lambda f: open(f, encoding='utf-8').read()
folder = lambda key: os.path.join(SHELL, 'ult_' + key)
rng = lambda s: [float(x) for x in pv.two(s)]


@pytest.mark.parametrize('key', TSV)
def test_recipe_rows(key):
    rows, _ = recipe(TSV[key])
    assert rows and list(rows[0])[:len(BASE)] == BASE and set(rows[0]) - set(BASE) <= {'color_life', 'gravity', 'space'}
    assert max(Counter((r['prefab'], r['layer']) for r in rows).values()) == 1, 'layer 이름 중복'
    for c in pv.expand(rows):
        at = c['layer']
        assert None not in c and None not in c.values(), f'{at}: 열 개수'
        assert c['blend'] in ('add', 'alpha') and c['space'] in ('-', 'Local', 'World'), at
        assert len(pv.f3(c['pos'])) == len(pv.f3(c['rot'])) == 3, at
        kind, _, arg = c['render'].partition(':')
        assert len(arg.split(',')) * bool(arg) == RENDER[kind], f'{at}: render'
        assert min(rng(c['life'])) >= .05 and min(rng(c['size'])) > 0 and float(c['delay']) >= 0 and float(c['dur']) > 0, at
        assert kind != 'Stretch' or min(rng(c['speed'])) > 0, f'{at}: Stretch는 speed가 있어야 방향이 생김'
        assert kind != 'Stretch' or rng(c['spin0']) == [0, 0], f'{at}: Stretch의 spin0은 미리보기가 그리지 않으므로 0'
        for col in pv.two(c['color']): assert len(col.split(',')) == 4 and all(0 <= float(x) <= 255 for x in col.split(',')), f'{at}: color'
        if c['fly'] != '-': assert not any('..' in c[k] for k in ('size', 'spin0', 'color')), f'{at}: fly는 한 값만'
        if c['shape'] != '-':
            k, a = c['shape'].split(':'); assert len(a.split(',')) == SHAPE[k], f'{at}: shape'
        if c['burst'] != '-':
            b = pv.keys(c['burst']); assert len(b) <= 4 and all(t < float(c['dur']) and n >= 1 for t, n in b), f'{at}: burst'
        for col, lo, hi in (('alpha', 0, 1), ('grow', 0, 99)):
            if c[col] != '-':
                k = pv.keys(c[col]); t = [x[0] for x in k]
                assert t == sorted(set(t)) and t[0] == 0 and t[-1] == 100 and all(lo <= x[1] <= hi for x in k), f'{at}: {col}'
                assert col != 'alpha' or len(k) <= 8, f'{at}: Gradient 키는 8개까지'
        if c['color_life'] != '-':
            k = [x.split(':') for x in c['color_life'].split(' ')]; t = [float(x[0]) for x in k]
            assert t == sorted(set(t)) and t[0] == 0 and t[-1] == 100 and len(k) <= 8 and all(len(x[1].split(',')) == 3 for x in k), f'{at}: color_life'
        born = pv.births(c); assert len(born), f'{at}: 입자가 나오지 않음'
        life = max(rng(c['life'])); alive = max(int(((born <= t) & (born + life > t)).sum()) for t in born)
        assert alive <= 256, f'{at}: 동시에 {alive}개 (게이트 상한 256)'


@pytest.mark.parametrize('key', TSV)
def test_textures(key):
    rows, borrow = recipe(TSV[key]); out = folder(key); used = {r['texture'] for r in rows}
    staged = {os.path.basename(f)[:-4] for f in glob.glob(out + '/*.png')}
    assert {t.replace('@90', '_r90') for t in used} == staged
    for r in rows:
        png = os.path.join(out, r['texture'].replace('@90', '_r90') + '.png'); w, h = Image.open(png).size
        assert r['blend'] == 'add' or has_alpha(png), f"{r['layer']}: alpha 블렌드에 알파 없는 텍스처"
        if r['sheet'] != '-':
            m = re.fullmatch(r'(\d+)x(\d+):(play|random|\d+)', r['sheet']); assert m and (not m[3].isdigit() or 1 <= int(m[3]) <= int(m[1]) * int(m[2])) and w // int(m[1]) > 0 and h // int(m[2]) > 0, r['layer']
    root = os.environ.get('MOE_PIXIE_DIR')
    if not root or key == 'emily': return  # 에밀리는 다른 PC의 폴더에서 만들어 일부 원본이 여기 없다
    for t in used:
        src = source(root, PIXIE[key], t, borrow)
        if not t.endswith('@90'): assert open(src, 'rb').read() == open(f'{out}/{t}.png', 'rb').read(), t
        else: assert Image.open(src).convert('RGBA').transpose(Image.Transpose.ROTATE_270).tobytes() == Image.open(f"{out}/{t.replace('@90', '_r90')}.png").convert('RGBA').tobytes(), t


@pytest.mark.parametrize('key', TSV)
def test_android_metas(key):
    for png in glob.glob(folder(key) + '/*.png'):
        m, a = read(png + '.meta'), has_alpha(png); im = np.asarray(Image.open(png).convert('RGBA'))
        clear = im[im[..., 3] == 0]
        if len(clear) and clear[:, :3].max() >= 200: assert a, png  # 투명한 곳이 흰색이면 알파가 꼭 있어야 한다
        assert re.findall(r'enableMipMap: (\d)', m) == ['0'] and re.findall(r'alphaIsTransparency: (\d)', m) == [str(int(a))], png
        assert set(re.findall(r'textureFormat: (-?\d+)', m)) == {'47' if a else '34'} and set(re.findall(r'maxTextureSize: (\d+)', m)) == {'256'}, png
        assert 'buildTarget: Android' in m, png
        assert 'wrapMode: 1\n' in m or glob.glob(folder(key) + '/*.prefab'), png  # Clamp. 먼저 빌드한 프리팹은 다시 빌드할 때 바뀐다


def test_meta_files():
    guids = Counter(re.search(r'^guid: (\w{32})$', read(m), re.M)[1] for m in glob.glob(SHELL + '/**/*.meta', recursive=True))
    assert [g for g, n in guids.items() if n > 1] == []
    for key in TSV:
        assert os.path.exists(folder(key) + '.meta')
        files = {f for f in glob.glob(folder(key) + '/**/*', recursive=True)}
        assert [f for f in files if f.endswith('.meta') and f[:-5] not in files] == [], '짝 없는 .meta'
        assert [f for f in files if not f.endswith('.meta') and f + '.meta' not in files] == [], '.meta 없음'


def test_bundle_keeps_recipe_shaders():
    s = read(SHELL + '/BuildEffectsBundle.cs')  # 여기 없으면 번들 정리 코드가 blend 열을 텍스처 이름 규칙으로 덮어쓴다
    assert [k for k in TSV if f'"Assets/ult_{k}/"' not in s] == []


def test_builder_gate_rules():
    s = re.sub(r'//.*', '', read(HERE + '/SkillFxBuilder.cs.txt'))
    assert 'MaxParticles = 256;' in s and 'p.maxParticles = MaxParticles' in s and 'q.maxParticles = 1;' in s
    assert 'r.velocityScale = 0; r.cameraVelocityScale = 0;' in s and 'w.sharedMaterial = Mat(' in s
    assert 'SetPlatformTextureSettings("Android", 256, fmt)' in s
    for late in ('.main.', 'SaveAsPrefabAsset', 'SetKeyLeftTangentMode', 'TextureImporterPlatformSettings'): assert late not in s, late  # 5.3에 없는 API


def test_preview_follows_unity_timing_and_stretch():
    """Unity 5.3에서 잰 두 가지: 첫 입자는 Delay + 0.02초 뒤의 첫 프레임, Stretch의 앞끝은 텍스처 왼쪽."""
    rows, _ = recipe(TSV['jini']); band = [dict(r) for r in rows if r['layer'] == 'band_right']; assert band
    seen = lambda d, k: np.asarray(pv.render([dict(band[0], delay=str(d))], folder('jini'), k / 30, 200).convert('L')).max() > 100
    assert not seen(.5, 15) and seen(.5, 16) and not seen(.49, 15) and seen(.47, 15)
    lit = lambda cell: sum(np.asarray(pv.render([dict(band[0], delay='.47', sheet=f'2x1:{cell}')], folder('jini'), .5, 200).convert('L'), float).ravel() > 200)
    assert lit(2) > 3 * lit(1)  # 첫 칸을 쓰면 화면에 투명한 끝이 온다


def test_preview_matches_unity_render():
    """저장소의 에밀리 Unity 렌더(emily_compare.jpg의 오른쪽 칸)와 비교. 무작위 층이 적은 시각만 쓴다."""
    sheet = Image.open(HERE + '/emily_compare.jpg').convert('L'); rows, _ = recipe(TSV['emily'])
    for i, t in ((1, 1.0), (2, 1.233), (3, 1.5), (4, 1.8), (10, 2.933)):
        x, y = i % 2 * 808 + 400, i // 2 * 225
        a = np.asarray(sheet.crop((x, y + 25, x + 400, y + 225)), float); b = np.asarray(pv.render(rows, folder('emily'), t, 400).convert('L'), float)[25:]
        assert np.corrcoef(a.ravel(), b.ravel())[0, 1] > .93 and abs(a.mean() - b.mean()) < 3, t
