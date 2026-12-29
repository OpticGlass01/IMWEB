"""레시피가 쓰는 텍스처를 Assets/ult_<이름>/ 에 넣고 안드로이드 임포트 설정(.meta)을 쓴다. (Pillow 필요)
python stage_textures.py <레시피.tsv> <오리지널 폴더> <픽시 이름> <Assets/ult_이름>   # PNG 복사 + .meta
python stage_textures.py --meta <Assets/ult_이름>                                      # 있는 PNG의 .meta만 고침 (guid 유지)
텍스처는 픽시 자기 폴더에서 가져온다. 다른 폴더 것은 레시피에 '# borrow: <텍스처>=<픽시 폴더>' 줄이 있어야 한다."""
import csv, glob, hashlib, os, re, sys
from PIL import Image

META = """fileFormatVersion: 2
guid: {guid}
timeCreated: {time}
licenseType: Free
TextureImporter:
  fileIDToRecycleName: {{}}
  serializedVersion: 2
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    linearTexture: 0
    correctGamma: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
  isReadable: 0
  grayScaleToAlpha: 0
  generateCubemap: 0
  cubemapConvolution: 0
  cubemapConvolutionSteps: 7
  cubemapConvolutionExponent: 1.5
  seamlessCubemap: 0
  textureFormat: {fmt}
  maxTextureSize: 256
  textureSettings:
    filterMode: -1
    aniso: -1
    mipBias: -1
    wrapMode: -1
  nPOTScale: 1
  lightmap: 0
  rGBM: 0
  compressionQuality: 50
  allowsAlphaSplitting: 0
  spriteMode: 0
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spritePixelsToUnits: 100
  alphaIsTransparency: {alpha}
  textureType: 5
  buildTargetSettings:
  - buildTarget: Android
    maxTextureSize: 256
    textureFormat: {fmt}
    compressionQuality: 50
    allowsAlphaSplitting: 0
  spriteSheet:
    sprites: []
    outline: []
  spritePackingTag: 
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
FOLDER = "fileFormatVersion: 2\nguid: {guid}\nfolderAsset: yes\ntimeCreated: {time}\nlicenseType: Free\nDefaultImporter:\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
TIME = 1798502400  # 고정값이라 다시 돌려도 파일이 바뀌지 않는다


def has_alpha(png):  # Unity의 DoesSourceTextureHaveAlpha와 같은 기준
    im = Image.open(png)
    return im.mode in ('RGBA', 'LA', 'PA') or 'transparency' in im.info


def write_meta(path, text, **kw):
    """이미 있는 .meta의 guid와 timeCreated는 그대로 둔다 (프리팹과 재질이 guid로 참조함)."""
    old = open(path + '.meta', encoding='utf-8').read() if os.path.exists(path + '.meta') else ''
    keep = lambda k, new: (re.search(rf'^{k}: (\w+)', old, re.M) or [0, new])[1]
    rel = re.search(r'Assets/.*', path.replace('\\', '/'))[0]
    kw.update(guid=keep('guid', hashlib.md5(rel.encode()).hexdigest()), time=keep('timeCreated', TIME))
    open(path + '.meta', 'w', encoding='utf-8', newline='\n').write(text.format(**kw))


def png_meta(png):
    a = has_alpha(png)
    write_meta(png, META, fmt=47 if a else 34, alpha=int(a))  # 47 ETC2_RGBA8, 34 ETC_RGB4


def recipe(tsv):
    """(행 목록, {빌린 텍스처: 폴더})"""
    lines = open(tsv, encoding='utf-8').read().splitlines()
    borrow = dict(l[9:].strip().split('=') for l in lines if l.startswith('# borrow:'))  # 한 줄에 하나 (이름에 빈칸이 있을 수 있음)
    return list(csv.DictReader((l for l in lines if l.strip() and l[0] != '#'), delimiter='\t')), borrow


def source(root, name, tex, borrow):
    base = tex.replace('@90', '')
    f = glob.glob(os.path.join(root, borrow.get(base, name), glob.escape(base) + '-CAB-*.png'))
    if len(f) != 1:
        raise SystemExit(f'{tex}: {borrow.get(base, name)} 폴더에 {len(f)}개')
    return f[0]


def stage(tsv, root, name, out):
    rows, borrow = recipe(tsv)
    os.makedirs(out, exist_ok=True)
    write_meta(out.rstrip('/\\'), FOLDER)
    used = {r['texture'] for r in rows}
    if extra := set(borrow) - {t.replace('@90', '') for t in used}:
        raise SystemExit(f'쓰지 않는 borrow: {extra}')
    for tex in sorted(used):
        png = os.path.join(out, tex.replace('@90', '_r90') + '.png')
        src = source(root, name, tex, borrow)
        if tex.endswith('@90'):
            Image.open(src).convert('RGBA').transpose(Image.Transpose.ROTATE_270).save(png)  # 빌더의 Tex()와 같은 방향
        else:
            open(png, 'wb').write(open(src, 'rb').read())
        png_meta(png)
    keep = {t.replace('@90', '_r90') + '.png' for t in used}
    for f in glob.glob(out + '/*.png'):
        if os.path.basename(f) not in keep:  # 레시피에서 빠진 텍스처
            os.remove(f); os.remove(f + '.meta')
    print(f'{out}: {len(used)} textures')


if __name__ == '__main__':
    if sys.argv[1] == '--meta':
        for f in sorted(glob.glob(sys.argv[2] + '/*.png')):
            png_meta(f)
    else:
        stage(*sys.argv[1:])
