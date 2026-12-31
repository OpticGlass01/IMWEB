# Skill 4 파티클 이펙트 제작 지침

영상 읽기 → 값 유추 → Unity 적용 → 대조의 순서로 픽시 궁극기 이펙트를 만드는 방법입니다. 레아스 "데드 프레임"(`dead_flame` 13층 + `dead_flame_hit` 8층)을 이 순서로 만들었고, 아래 수치와 함정은 그때 실제로 나온 것입니다.

- 대상 영상과 텍스처 폴더: `fx_tools/SKILL4_REFERENCE.tsv`. 반드시 **그 픽시 본인의 영상과 폴더**만 씁니다.
- 셸은 Unity 5.3.3p3입니다. `unity-cli`의 에디터 조작은 Unity 6 이상 전용이라 쓸 수 없습니다.
- 원본 게임의 파티클 관례는 `fx_tools/FX_RECIPE_RE.md`, 원본 값은 `fx_tools/ps_catalog.json`에 있습니다.

## 1. 영상 읽기 (`/ffmpeg-skill`)

1. 영상을 내려받습니다: `uvx --python 3.12 yt-dlp <url>`
2. `ffmpeg-skill look IN --strip`으로 변화 시각을 보고, `look IN --from A --to B`로 구간을 좁힙니다.
3. **스킬 시작 시각을 0초로 정합니다.** 데드 프레임은 영상 7.50초입니다. 이후 모든 시각은 이 기준입니다.
4. 층마다 처음 보이는 시각, 마지막 시각, 색, 모양, 화면에서 움직이는지를 적습니다. 피해 숫자가 뜨는 시각도 적습니다(데드 프레임 4.25~4.3초).
5. 초상화, 체력 바, 피해 숫자는 UI이니 이펙트 층으로 세지 않습니다.
6. 렌더와 대조할 때도 같은 스킬을 씁니다: `ffmpeg-skill look v.mp4 --at <영상 초> --compare <렌더.png> --compare-at 0 -o pair.png --width 1600`(왼쪽 영상, 오른쪽 렌더). `compare_frames.py`는 문서에 넣을 모음 그림용입니다.

## 2. 텍스처 고르기

픽시 폴더에서 `np* up* icon_* battle_face* eff* npix* wpix* *success* *failed* TG_Ramp*`를 뺀 나머지가 이펙트 텍스처입니다. 영상의 모양과 눈으로 맞춥니다.

- 파일 이름의 `-CAB-<해시>-<id>`는 떼고 가져옵니다.
- **시트인지 먼저 봅니다.** `aw_explosion_04`는 4×4 시트라 Texture Sheet Animation이 필요하고, `HURRYCANE`이나 `max_fire_00`은 한 장이라 꺼야 합니다. 분할 수는 시트마다 다릅니다: `Anim_Triangle1` 4×1, `hit_3x2` 3×2(빈 칸 1개), `Sprite_spark01`과 `LightningDark_Blue` 4×4. `ps_catalog.json`에 있는 텍스처는 `sheet.tiles` 값을 봅니다.
- 재질은 텍스처마다 하나, 셰이더 `Particles/Additive`, Tint (128,128,128,128)입니다. 밝은 곳 위에 어둡게 보이는 층(에밀리의 번개)만 `Particles/Alpha Blended`를 씁니다.
- 이펙트가 다른 픽시와 같은 텍스처를 쓰더라도 연출은 그 픽시 영상을 따릅니다.

## 3. 값 유추

| 영상에서 본 것 | Unity 값 |
|---|---|
| 처음 보이는 시각 | Start Delay |
| 새 입자가 나오는 시간 | Duration. 완전히 사라지는 시각 = Delay + Duration + Lifetime |
| 동시에 보이는 개수 | 약 Rate × Lifetime |
| 한 번에 터짐 | Rate 0 + Burst |
| 진행 방향으로 길게 늘어난 판 | Stretched Billboard, Speed Scale 0. 길이 = Size × Length Scale. 텍스처의 가로가 길이 방향이므로 `line03_blue_05`처럼 줄기가 세로인 그림은 한 장을 먼저 렌더해 방향을 확인 |
| 화면을 가로지르는 속도 | 이동 거리 = Speed × Lifetime |
| 제자리에서 나타났다 사라짐 | Speed 0 |
| 여러 줄기의 간격 | 텍스처의 **밝은 폭**으로 계산. `aw_fireline_01`은 Size의 41%만 밝아서 Size 4.5에 간격 3.5는 틈이 생겼고 2.5가 맞았음 |
| 화면 전체를 덮음 | Size 50~70, Max Particle Size 100 |
| 서서히 켜짐 / 갑자기 켜짐 | Color over Lifetime 0% 알파 0 / 255 |
| 크기, 색이 제각각 | Random Between Two Constants / Two Colors |

- 자식의 Position은 부모 기준입니다: 자식 값 = 원하는 위치 − 부모 위치.
- 모두 Additive이면 그리는 순서는 결과에 거의 영향이 없습니다.
- 추정값과 렌더로 확인한 값을 구분해 적습니다.

## 4. Unity 구성

- **두 프리팹으로 나눕니다.** 화면 전체에 한 번 나오는 층 = `<이름>`, 표적 위치에 나오는 층 = `<이름>_hit`. 지금 게임 코드는 `effect_hit`을 **선택한 표적 위치에 한 번만** 만듭니다. 영상처럼 맞은 적마다 터지게 하려면 코드 수정이 따로 필요합니다.
- 부모도 Particle System으로 만들어야 Simulate로 자식까지 재생됩니다.
- 비슷한 층을 복제해 값만 바꾸면 빠르지만, 아래 함정의 대부분이 복제에서 나왔습니다.

### 저장 전 점검 (데드 프레임에서 실제로 틀렸던 것)

- [ ] 복제한 층의 **Texture Sheet Animation**이 필요 없으면 껐는가 (켜 두면 1/16 조각이 네모로 보임)
- [ ] 복제한 층의 Color / Rotation / Size over Lifetime이 그 층에 맞는가
- [ ] 셰이더가 `Particles/Additive`인가. 일부러 어둡게 겹치는 층만 예외로 `Particles/Alpha Blended` (`Alpha Blended Premultiply`이면 둥근 테두리가 생김)
- [ ] 알파 그라디언트의 **0% 지점**이 맞는가
- [ ] 부모 Looping이 꺼져 있고 부모 X가 0인가
- [ ] `_hit`이 본체의 자식으로 들어가 있지 않은가
- [ ] Max Particle Size가 100인가 (기본 0.5면 크기가 잘림)
- [ ] 줄기 간격에 틈이 없는가. Renderer Pivot이 아니라 Transform Position X로 벌렸는가
- [ ] Apply 뒤 **File > Save Project**를 눌렀는가. `이름 1.prefab` 같은 사본에 저장되지 않았는가

## 5. 대조

1. 저장된 프리팹 파일을 읽어 표와 비교합니다. 화면 캡처만으로는 접힌 모듈을 볼 수 없습니다.
2. Unity 5.3 배치 렌더로 영상과 같은 시각을 나란히 놓습니다. **시각마다 새로 만들어 Simulate**해야 합니다(한 번 렌더한 뒤에는 갱신되지 않음). 사용자가 Unity를 열어 둔 프로젝트에서는 배치를 돌리지 않고 사본에서 합니다. `fx_tools/leahs_skill4/GuideCheck.cs.txt`를 사본의 `Assets/Editor/GuideCheck.cs`로 복사하고, 프리팹과 재질을 `Assets/_chk/`에 넣고, 코드의 프리팹 이름과 프레임 번호(초 × 30)를 바꾼 뒤 `Unity.exe -batchmode -quit -projectPath <사본> -executeMethod GuideCheck.Render -gout <출력 폴더>`로 실행합니다.
3. 카메라 (7, 9, 7), 회전 (40, 225, 0), FOV 40, 검은 배경을 씁니다. 게임 전투 카메라와 똑같지는 않습니다.

## 6. 게임 연결 (겉모습과 별개)

- `ability_tbl`의 `effect_projectile`(시전, `CEBattleWeaponBuff.m_ApplyTime` = 피해 시점)과 `effect_hit`이 프리팹 이름을 가리킵니다.
- 슬롯 3을 고친 데스크톱 DLL에서는 두 프리팹이 **시전 순간 함께** 생성됩니다. `_hit`의 Start Delay(스킬 시작 기준)를 빼지 말고 그대로 둡니다. 수정하지 않은 DLL(안드로이드 포함)에서는 스킬 4의 `effect_hit`이 나오지 않습니다.
- **ability 7011을 고치지 않습니다.** 에밀리, 퓨리스, 지니, 라비, 에벨스, 107번이 그룹 901을 통해 함께 씁니다. 레아스(그룹 902 → 7015)처럼 새 `ability_tbl` 행과 새 `pixie_skill_group_tbl` 행을 만들고 그 픽시의 `pixie_skill_group_id_ability`만 바꿉니다.
- 번들 빌드와 기기 push는 사용자 승인 뒤에 합니다.

## 7. C# 자동 생성 검토 (2026-12-29)

**결론: 전부 자동은 어렵고, 반자동은 가능합니다.** 층 구성표(레시피)를 영상을 보고 쓰는 단계는 남고, 그 뒤는 C# 하나로 처리할 수 있습니다.

| 단계 | 자동화 | 근거 |
|---|---|---|
| 영상 내려받기, 프레임 추출 | 가능 | C#이 yt-dlp / ffmpeg를 외부 프로그램으로 실행 |
| 큰 장면 전환 시각 | 일부 가능 | 데드 프레임에서 프레임 밝기만으로 2.10, 3.23, 3.80, 4.27초를 찾음. 손으로 잰 값은 2.1, 3.25, 3.75, 4.2초. 백색 화면도 찾음 |
| 겹친 층 분리, 시작 시각 | 불가 | 같은 측정에서 빔이 하나씩 늘어나는 시각(0.45~1.07초)과 거품 시작(1.3초)은 못 찾음. 가산 합성이라 한 픽셀에 여러 층이 섞임 |
| 층과 텍스처 짝짓기 | 후보만 가능 | 폴더에서 후보는 자동으로 추려짐(픽시당 3~31장). 늘어나고 겹치고 물든 상태라 최종 선택은 사람이나 Claude의 눈이 필요 |
| 크기, 속도, 깊이 | 불가 | 영상 한 시점으로는 Size와 거리를 구분할 수 없음 |
| 레시피 → 프리팹, 재질 | 가능 | 데드 프레임 초안을 C# 스크립트(`leahs_skill4/GuideFlame.cs.txt`)로 생성하고 렌더함. 프리팹 저장은 이 스크립트에 없고, 값도 최종본과 다름 |
| 렌더 비교, 저장값 검사 | 가능 | 이번 작업에서 스크립트로 수행 |

- 이펙트 텍스처 178종 중 원본 파티클 값이 `ps_catalog.json`에 남은 것은 30종입니다. 나머지는 시작값으로 쓸 원본이 없습니다. 안나와 지니는 한 장도 없습니다.
- 49종은 픽시 3명 이상이 함께 씁니다. 시트 분할 수 같은 텍스처 고유 정보는 한 번 정하면 재사용됩니다.
- 라헬(`BattleLune_A_*`, 512px 색 + 노멀)처럼 파티클이 아니라 3D 모델로 보이는 텍스처가 있습니다. 이런 층은 메시가 따로 필요합니다. 영상은 아직 확인하지 않았습니다.

**권장 구조:** 픽시마다 `<이름>.recipe.tsv`(한 줄 = 한 층: 부모, 텍스처, 시트, 위치, Delay, Duration, Lifetime, Speed, Size, 색, Rate, Burst, Shape, 렌더 모드, 알파)를 쓰고, 공용 에디터 스크립트 하나가 프리팹 두 개를 만들어 영상과 나란히 렌더합니다. 4절의 점검 항목은 복제 실수에서 나온 것이 많아 이 방식이면 대부분 사라집니다.
**시험 대상:** 에밀리(롱 스피어). `pixie_tbl`에 이미 있고 아직 공용 이펙트를 쓰며, 텍스처 17종 중 6종의 원본 값이 남아 있습니다. 시험 제작을 마쳤습니다(8절).

## 8. 레시피 TSV + 공용 빌더

`fx_tools/recipe/SkillFxBuilder.cs.txt`가 레시피 한 장으로 텍스처 가져오기, 재질, 프리팹, 렌더를 한 번에 처리합니다. 첫 레시피는 `fx_tools/recipe/emily_long_spear.tsv`(에밀리 "롱 스피어", 36줄)입니다. 빌드와 렌더 23장에 약 30초가 걸렸습니다.

1. 사본 프로젝트의 `Assets/Editor/SkillFxBuilder.cs`로 복사합니다. 빌더는 `-src` 폴더 하나만 봅니다. 레시피에 `# borrow:` 줄이 있으면 `stage_textures.py`로 채운 `Assets/ult_<이름>`을 먼저 사본에 복사합니다. 하지 않으면 빌린 텍스처에서 멈춥니다.
2. 실행: `Unity.exe -batchmode -quit -projectPath <사본> -executeMethod SkillFxBuilder.Run -recipe <tsv> -src <픽시 텍스처 폴더> -out Assets/ult_<이름> -gout <렌더 폴더> -at 0.8,1.0,1.5 [-yaw 90]`
3. 렌더를 영상의 같은 시각과 나란히 놓고 TSV 숫자만 고쳐 다시 돌립니다. `-yaw`로 다른 카메라 방향도 봅니다. 영상 카메라가 기준보다 멀면 `-dist 1.23`처럼 거리 배율을, 공격자와 표적이 떨어진 스킬이면 `-place "이름=0,0,-1.85;이름_hit=0,0,3.8"`로 놓을 자리를 줍니다(미리보기는 `--dist`, `--place`). 나란히 놓기는 `fx_tools/recipe/compare_frames.py`를 씁니다.
4. 끝나면 `uv run --no-project --python 3.12 --with "UnityPy==1.25.4" --with numpy python fx_tools/recipe/check_recipe.py <Assets/ult_이름> <tsv>`로 저장된 프리팹을 검사합니다. 모든 층의 모든 열(텍스처, 셰이더, 위치, 회전, 색, 범위의 하한과 상한, Burst, Shape, 시트, 곡선, 렌더 모드), 층의 개수와 순서, 게이트 조건(입자 상한 256, 자기 재질), 참조를 봅니다.
5. 번들에 넣을 때는 `unity53_shell/Assets/BuildEffectsBundle.cs`의 `RECIPE_DIRS`에 `Assets/ult_<이름>/`이 있어야 합니다. 없으면 번들 정리 코드가 셰이더를 텍스처 이름 규칙으로 바꿉니다(예: `smoke`로 시작하면 Alpha Blended). `test_skill4_recipes.py`가 빠진 폴더를 알려 줍니다. 2026-12-29에 여섯 폴더를 정리 단계에 넣고 안드로이드 시험 번들로 묶어 봤고, 저장값은 그대로였습니다. 실제 번들에 넣으려면 `RETAIN_PREFABS`에도 이름을 더합니다.

빌더는 텍스처를 안드로이드 게이트에 맞게 임포트합니다(알파 있음 `ETC2_RGBA8`, 없음 `ETC_RGB4`, 밉맵 없음, 256px 이하, 가장자리는 `Clamp`). `Repeat`이면 끝까지 밝은 텍스처를 `Stretch`로 쓸 때 반대쪽 끝에 가는 밝은 줄이 생깁니다. 2026-12-29에 바꿨으므로 그 전에 빌드한 에밀리와 Wave 1의 `.meta`는 다시 빌드할 때 `Clamp`가 됩니다. 부모 시스템에도 재질과 상한을 넣습니다. 재질과 셰이더가 없거나 `alpha` 층의 텍스처에 알파가 없으면 바로 멈춥니다.

### Unity가 없는 PC에서

레시피 작성과 영상 대조는 Unity 없이 할 수 있습니다. 프리팹 저장과 최종 확인은 Unity 5.3에서 합니다.

1. `python fx_tools/recipe/stage_textures.py <tsv> <오리지널 폴더> <픽시 이름> unity53_shell/Assets/ult_<이름>`: 레시피가 쓰는 텍스처를 복사하고 안드로이드 `.meta`를 씁니다. 다시 돌려도 GUID는 바뀌지 않습니다. 텍스처가 이미 이 폴더에 있으면 빌더는 `-src`를 보지 않습니다.
2. `python fx_tools/recipe/preview_recipe.py <tsv> <Assets/ult_이름> <출력 폴더> 0.8,1.0,1.5`: 빌더와 같은 카메라와 파일 이름으로 근사 렌더를 만듭니다. 에밀리의 실제 Unity 렌더와 12장을 비교해 크기, 시각, 밝기를 맞췄습니다(화면 상관 0.83~0.99). **미리보기만 맞는 레시피는 완성이 아닙니다.** 처음 만든 미리보기는 `Stretch`의 방향과 첫 입자 시각이 Unity와 달라서, 지니의 십자 띠가 Unity에서만 사라졌습니다(2026-12-29에 고침). 무작위로 놓이는 입자 하나하나의 위치는 다릅니다. 입자의 나이는 Unity 렌더와 최대 0.02초쯤 다를 수 있어, 수명이 짧은 층은 Unity에서 한 프레임씩 확인합니다. `Stretch` 층의 spin0은 그리지 않으므로 0으로 둡니다. 시각마다 화면을 몇 겹 덮는지도 출력합니다(에밀리는 최대 약 6겹. 많을수록 모바일에서 무겁습니다).
3. `python -m pytest fx_tools/recipe/test_skill4_recipes.py -q`: 열 형식, 입자 상한, 텍스처와 `.meta`, 미리보기 정확도를 검사합니다. `MOE_PIXIE_DIR`에 오리지널 폴더를 주면 텍스처가 원본과 같은지도 봅니다.

텍스처는 그 픽시 폴더 것이 먼저입니다. 영상의 한 장면을 자기 폴더로 표현할 수 없을 때만 다른 폴더의 범용 텍스처를 쓰고, TSV에 `# borrow: <텍스처>=<픽시 폴더>`를 한 줄에 하나씩 적습니다. 이 줄이 없으면 `stage_textures.py`가 멈춥니다.

처음부터 끝까지의 실제 기록은 `fx_tools/recipe/PROCESS_emily_long_spear.md`에 있습니다.

| 열 | 쓰는 법 |
|---|---|
| prefab, layer | 프리팹 이름, 층 이름. 위 줄일수록 뒤에 그려짐 |
| texture | 파일 이름에서 `-CAB-...` 앞부분. `@90`을 붙이면 90도 돌린 사본 |
| blend | `add` 또는 `alpha`(밝은 곳 위에 어둡게 보이는 층) |
| sheet | `-`, `4x4:play`(수명 동안 재생), `4x4:random`(입자마다 아무 칸), `2x1:2`(그 번호의 칸에 고정, 1부터) |
| render | `Billboard`, `HorizontalBillboard`(바닥), `VerticalBillboard`, `Stretch:<Length Scale>`(제자리 층도 방향을 잡도록 speed `0.01`), `Mesh:<뒤 길이>,<앞 길이>,<반지름>`(창 모양) |
| pos, rot | 로컬 위치, 회전. 방출과 진행 방향은 +Z라서 위로 쏘려면 rot `-90,0,0` |
| delay, dur, life, speed, size, spin0 | 뜻은 Inspector와 같음. `a..b`는 두 상수 사이 무작위(life, speed, size, spin0). life는 0.05초가 최소 |
| color | `r,g,b,a`. `..`로 두 색 사이 무작위 |
| rate, burst | 초당 개수, `시각:개수`를 빈칸으로 구분(Unity 5.3은 최대 4개). burst 시각은 delay 뒤부터 세며 dur보다 짧아야 함. 한 층에 동시에 최대 256개(게이트 상한) |
| shape | `-`, `Sphere:r`, `Hemisphere:r`, `HemisphereShell:r`(겉면에서만), `Cone:r,각도`, `Box:x,y,z` |
| alpha, grow | 수명 %와 값: `0:1 45:0.8 100:0` |
| color_life (생략 가능) | 수명 %와 색: `0:255,255,255 40:255,140,0 100:80,0,0`. 최대 8개. color에 곱해지므로 이 층의 color는 흰색으로 둠 |
| gravity (생략 가능) | 중력 배수. 양수면 아래로 떨어짐 |
| space (생략 가능) | `World` 또는 `-`(Local) |
| fly | `거리@시간`. 날아와서 멈추는 층(날아오는 입자와 멈춘 입자 둘로 만듦). size, spin0, color는 범위 없이 한 값만 쓰고, alpha, grow, color_life, gravity는 도착한 뒤에만 적용됨 |

에밀리에서 새로 배운 것:
- 영상에 스킬을 두 번 쓴 장면이 있으면 둘 다 봅니다. 두 번째 사용에서 고리가 보라색이라, 색이 매번 조금 바뀐다는 것을 알 수 있었습니다.
- `HorizontalBillboard`와 `VerticalBillboard`는 같은 Size라도 보통 Billboard의 약 0.71배로 그려집니다(에밀리 Unity 렌더에서 잼). 영상에서 잰 크기의 약 1.4배를 Size로 넣습니다.
- `Stretch`는 위치가 앞끝이고 진행 방향의 뒤로 Size × Length Scale만큼 늘어납니다. 바닥에서 솟는 기둥은 Position Y를 그 길이만큼 올립니다. **앞끝에 텍스처의 왼쪽(U = 0)이 옵니다.** 좌우가 다른 텍스처는 방향을 확인합니다.
- 0.1초보다 짧은 섬광은 30fps 렌더에서 한 장 차이로 빠질 수 있습니다.
- Unity 5.3은 Delay가 끝나고 약 0.02초가 지난 뒤의 첫 프레임에 첫 입자를 냅니다(30, 60fps로 실제 재생해서 잼). 영상에서 T초 프레임에 처음 보이는 층은 Delay를 T - 0.03초쯤으로 적습니다.
- 창 모양 그림은 텍스처 폴더에 없습니다. 원본은 별도 메시로 보이며, 빌더가 마름모 메시를 새로 만듭니다.
- 모든 층이 표적에 모이는 스킬은 `_hit` 프리팹 하나에 담습니다. 게임은 시전 프리팹을 공격자 위치에 만들기 때문입니다.
