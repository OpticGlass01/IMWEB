# 원본 파티클 이펙트 역공학 (2026-10-31)

원본 1.1.7 데이터(`assets/bin/Data`)에 살아 있는 ParticleSystem을 전부 읽어 레시피를 복원하고, 다른 버전 4개와 비교한 결과입니다. 이 레시피 기준으로 우리 effects 번들도 검증했습니다.

## 도구 · 산출물 (이 폴더)

| 파일 | 내용 |
|---|---|
| `ps_catalog.py` | UnityPy로 PS를 전부 덤프합니다. 계층 경로, TRS, Inspector 요약, 렌더러, 머티리얼(셰이더·텍스처·크기·포맷·tint), 원본 typetree 전체가 들어갑니다. `python ps_catalog.py` → `ps_catalog.json`, `python ps_catalog.py apk <apk> <tag> <unpack_dir>` → `ps_catalog_<tag>.json` |
| `ps_report.py` | 다섯 가지를 출력합니다: 원본 색 변형 쌍 비교, 텍스처별 사용 PS, 같은 모양·다른 색 형제 텍스처, 버전 비교, 우리 번들 분류(identical / color-variant / rescaled / authored). → `ps_report.json`, `ps_report.txt` |
| `ps_catalog_custom.json` | E: `AssetBundlesAndroid/effects` 번들(디바이스 md5 24455326과 같은 출력물)을 덤프한 것입니다. |

## 1. 생성 방식 (코드 확인)

1. ability_tbl의 `effect_action/projectile/hit` 문자열이 `CEInstanceResource.CreateEffect(name)`(CEInstanceResource.cs:2632)으로 들어갑니다.
2. Local 분기는 `OfflineEffectCache` 메모 → `OfflineBundle/effects`의 `LoadAsset(name)` 순으로 찾습니다. 이때 모든 PS에 `playOnAwake=true`를 강제합니다(:2682).
3. `CEManagerBattleEffect.CreateEffect_Pos/_Parent/_Forward`가 Instantiate하고, time이 −1이면 10초 뒤 Destroy합니다(CEManagerBattleEffect.cs:92).

**방출 시점·주기는 코드가 정하지 않습니다. 프리팹의 PS 값이 전부입니다.** 그래서 색 변형 이펙트에는 DLL 수정이 필요 없고, 프리팹과 테이블만 있으면 됩니다.

스폰 위치는 슬롯마다 다릅니다.
- action: 발사점 자식(Parent)
- hit: 피격 center, 공격자→피격 방향(Forward)
- projectile: 무기 컴포넌트(CEBattleWeapon*)가 붙은 프리팹

## 2. 생성 주기 패턴 (원본 전투 PS 54개 통계)

- **방출:** 버스트만 39개, rate만 13개, 둘 다 2개.
- **겹 쌓기:** 레이어 순서는 여러 버스트가 아니라 Start Delay(0.05~0.4s)로 맞춥니다.
- **loop:** 17개가 loop입니다. 총구·부스터처럼 rate 30~50으로 계속 뿜다가 게임이 지웁니다. 나머지 37개는 1회성입니다.
- **시간:** duration 0.1~1.5s, lifetime 0.05~1.5s입니다. 784 hit는 duration 0.1에 rate 50/20으로 0.1초 동안만 뿌립니다.
- **렌더 모드:** Billboard 19, Stretch 18, Mesh 15, HBillboard 2.
- **Simulation Space:** Local 47 / World 7.
- **scalingMode:** Shape(2) 47 / Local(1) 7.
- **머티리얼:** `Particle Add` + tint 0.5(=×1)가 기본입니다.
  - 연기: `Particle Alpha Blend`
  - 시트 폭발: `AddSmooth`
  - 총구 glow: `Mobile-Particle-Add`(tint 1.0)
- **텍스처:** 16~256px입니다. 가산형은 ETC_RGB4(34), 알파가 필요하면 ETC2_RGBA8(47)을 씁니다.

## 3. 요청한 4개 계열의 원본 레시피 (핵심 Inspector 값)

| 계열 | 원본 | 레이어 |
|---|---|---|
| 미사일 분사 | `booster_enemy/Top Glow` | glow_ball1_grey, Stretch(len 0.81, vel 0.26), loop, rate 45, life 0.15~0.25, size 1.18, **Start Color (255,84,88)**, vel Y 커브 0→−3.46→−14.25, size 커브 1→0.81→0.07 |
| | `dash_*_booster` | back fire01/02 4×1 시트, Stretch, burst 1(+ConeShell burst 4), duration 0.2, loop |
| 레이저·탄체 | `784_bullet_attack_projectile` | beam 32px, **Mesh**, burst 1, life 1, size 2~2.5, size 커브 0.5→1.0, vel Y/Z ±2 |
| | `784_bullet_attack_action/mid(+left/right)` | **booster Top Glow 레시피 그대로**(속도 커브·크기 커브·TRS 스케일 1/0.489/1.818 동일), Start Color (166,1,114) |
| 명중 | `784_bullet_attack_hit` | Particle_01 aw_explosion_05 4×4 시트, burst 2, life 0.5, size 0.5~2, AddSmooth |
| | | Particle_02 max_particle_02 십자 섬광, delay 0.1, rate 20 × 0.1s, life 0.05, size 2~4.5 |
| | | z1 max_bullet_fire_04 Stretch(len 2), delay 0.15, rate 50 × 0.1s, ConeVolume 29°, World |
| 폭발 | `death_suit/fireExplosion` | simpleFlash 15(깜빡이는 알파 키), innerFire 8, smoke 15(Alpha Blend, 검정→회색), sparks 15(force ±8), explosion smoke02 Stretch 15, arrowSparks 25(speed 30, clamp 3), smokyRing HBillboard 7(burst 0/0.1) |
| | | 텍스처는 전부 회색이고, 색은 Color over Lifetime 그라디언트(흰→주황→빨강)로 냅니다. |

## 4. 원본의 색 변형 방식 (실측 쌍 비교)

| 쌍 | 바뀐 필드 |
|---|---|
| booster_ally ↔ enemy | 같은 텍스처, **Start Color** (84,219,255)↔(255,84,88), size·life 소폭 |
| 784 action ↔ booster | 같은 레시피, Start Color만 (166,1,114) — 세 번째 색 변형 |
| dash_ally ↔ enemy_booster | **텍스처 교체** back fire01↔02, 회색 glow는 Start Color (66,83,255)↔(255,66,66) |
| dash_ally ↔ enemy_sonic_boom | 텍스처 교체 glowring02↔01, glow_ball3_blue↔glow_point3_yellow, **Color over Lifetime** 파랑↔빨강-주황, Start Color 틴트 |
| death_suit ↔ boss | 색 동일, size 15→30, duration 1.5→2.5, 레이어 +2 (스케일 변형) |

**복원 규칙** (원본이 실제로 쓴 방식 그대로입니다)
- **R1:** 회색 텍스처는 Start Color(+Color over Lifetime)로 색을 입힙니다.
- **R2:** 색이 구워진 텍스처는 같은 모양의 형제 텍스처로 바꿉니다.
- **R3:** 형제가 없으면 회색을 파생한(max(r,g,b)) 다음 R1을 적용합니다.
- **R4:** 타이밍·방출·모양·렌더러는 그대로 복사합니다.
- **R5:** 보스판 같은 스케일 변형은 크기와 duration만 바꿉니다.

## 5. 로직 없는 색 형제 텍스처 → 기증 레시피

d는 형상 서명 거리입니다. 0에 가까울수록 같은 모양입니다.

| 기증(원본 PS 사용) | 같은 모양 형제 (로직 없음) | 다른 모양 (같은 계열) |
|---|---|---|
| aw_explosion_05 분홍 (784 hit) | _04 주황 d0.019, _03 파랑 d0.069 | _01·_08·_10 주황 (d0.26~0.35) |
| max_particle_02 분홍 | _03 주황 d0, _01 파랑 d0.001 | _00 적주황 d0.116 |
| max_bullet_fire_04 분홍 | 없음 → 회색 파생(_gray 이미 있음) | _00·_02 주황(128), _01 빨강·_05 초록(64) |
| glow_ball1_grey (회색, R1) | glow_ball1_purple, glow_ball_blue/green(32px) | glow_ball3_blue/green/grey |
| back fire01 파랑 / 02 빨강 | 서로 형제 (d0.004) | — |
| glowring01 / 02 | glowring_white d0.028 | glowring04 |
| Dust01_red_01 | Dust01_Blue_01 d0, Dust01_red d0.029 | — |

- 형제 출처는 대부분 `source_trove`의 픽시 궁극기 번들입니다(CAB 접미 파일명).
- `beam_*`·`laser_*` 128px은 이펙트 텍스처가 아니라 **스킬 아이콘**입니다. 다만 상태이상별 색 코드를 보여 주므로 팔레트 참조로 씁니다.
  - critical 주황(h37~41), stun 적주황(h17~24), silence 파랑(h204~210), freezing 하늘(h213~217), acid 초록(h72~82), mana_burn·hp 보라(h278~311)

## 6. 버전 비교 (같은 도구로 APK 5개를 덤프)

| 버전 | PS | 루트 | 1.1.7 대비 |
|---|---|---|---|
| 1.0.12 | 109 | 30 | 무기 이펙트(784/204/306/708 세트)·힐·전투체크 없음 |
| **1.1.7** | 179 | 46 | 기준 — 유일하게 무기 공격 이펙트 세트를 캐시로 포함 |
| 1.3.1 | 154 | 38 | 무기 세트 없음, Showroom_guage만 변경 |
| 1.8.1 | 164 | 40 | + Scene_Laboratory·eff_laboratory |
| 1.14.0 | 167 | 41 | + 실험실·SelectTempleObjectHard |

전투 공용 이펙트(death_suit·booster·dash·mp·level_up)는 다섯 버전 모두 레시피가 같습니다. **다른 버전에 숨은 무기 레시피는 없습니다.** 무기 이펙트는 슈트 번들(CDN)로 내려받았고, 1.1.7 캐시가 유일한 원본입니다.

## 7. 재구성 검증 — 우리 effects 번들(127 PS)과 원본 레시피 비교

| 분류 | PS | 내용 |
|---|---|---|
| identical | 87 | 원본 루트 20개 전부와 purple_laser_hit가 원본과 필드 단위로 같습니다. |
| color-variant | 2 | mp_drop 두 레이어가 셰이더 `Particle Add` → `Mobile-Particle-Add`로 바뀌었습니다. 리빌드 때 생긴 드리프트입니다. 전투에서는 Resources의 BattleEffect 원본을 쓰므로 영향이 없습니다. |
| rescaled | 13 | 424_missile_attack_hit = death_suit ×0.42, 424 hit_alt·1184 hit 기반 = 784 hit 재색 |
| authored | 25 | laser_beam, purple_laser(_heavy) 볼트, knockback_hit, hand_*, 424·1184 action, 1184 hit 추가 레이어, missile_02 |

## 8. 현 데이터 기준 최적화 감사

- **이름 해결:** ability_tbl에 나오는 이펙트 이름 20개 중 17개가 번들에 있습니다. 나머지 `offline_*` 3개는 코드 폴백으로 처리되므로 정상입니다.
- **파티클 예산:** 우리 쪽 최대치는 81개(424 hit, death_suit와 같은 수준)입니다. 원본은 784 hit 9개, death_suit 81개, healing 973개입니다. 우리 이펙트는 모두 원본 범위 안입니다.
- **텍스처:** 256px 이하이고, 한 이펙트당 208K px 이하입니다. 성능상 튀는 값은 없습니다.

## 9. REA 도구 적합성

- `compare_application_versions`는 JavaScript Application Graph 증거만 받습니다.
- `verify_reconstruction`은 REA 비교 증거(process / function / artifact)를 인용하는 claim만 받습니다.
- REA에는 Unity SerializedFile 파서가 없습니다. 그래서 같은 검증(버전 비교, 레시피 동등성)을 UnityPy로 수행했습니다.
- APK를 `compare_artifacts`로 비교하면 파일 바이트가 바뀌었는지만 나오고, PS 의미 차이는 나오지 않습니다.
- (11-02 재확인) `compare_application_versions` 스키마의 입력은 `analyze_javascript_application` 결과(JavaScriptApplicationGraph)뿐입니다. 텍스처·PS 비교에는 쓸 수 없습니다.

## 10. 텍스처 색 변형 — 에셋 플립 팩이 실제로 쓴 방법 (2026-11-02)

질문은 "다른 색 스프라이트를 (1) Unity/Blender UV로 만들 것인가, (2) 텍스처를 재색(포토샵/도구)할 것인가"였습니다. 원본 형제 쌍을 실측해 답했습니다. 도구는 `tex_recolor_fit.py`(모델 피팅)와 `tex_recolor.py`(validate / generate / check)입니다.

**팩 원작자가 쓴 방법 (같은 모양·같은 알파 쌍의 잔차, 0..255)**

| 원본 → 형제 | 방법 | 잔차 | 비고 |
|---|---|---|---|
| raid_particle, max_particle_02→03, glowring01↔02, Dust01_red→Blue, back fire01↔02 | **HSV 색상 회전** (포토샵 Hue/Saturation의 Hue) | 2.6~16 (4×4 블록 평균 2~7) | S·V·알파가 그대로입니다. Dust·back fire는 다색 원본인데 목적 색상이 원본 색상을 기울기 0.82~0.86로 따라갑니다. |
| glow_ball3_blue→green, aw_explosion_05→04 | 그라디언트 맵 / 색상화 | 4.7, 7.7 (회전이면 19.8, 33) | 이 쌍들은 회전이 아닙니다. |
| Flare_Line_03→01 | 다시 그림 | 어떤 모델도 14 이상 | |
| star_grey→star_red2, glow_ball1_grey→purple, Flare_Line_white→01, point_04→02 | **3단 그라디언트 맵**(검정→색→흰색, 무릎 0.45~0.75) | star 0.57(정확), glow 8, Flare 13, point 14 | 회색×틴트(=Unity Start Color)는 15~45로 큰 차이로 집니다. |

- **Start Color의 한계:** 게임 자신의 star_grey + Start Color(249,169,151) 렌더는 흰 코어에 파스텔 헤일로가 됩니다. 채도 0.38(실물 0.93), star_red2 대비 RMSE 48입니다. 색 진한 헤일로와 흰 코어를 함께 만드는 것은 텍스처로만 됩니다. 초안 보라 볼트가 흐렸던 원인(R3: 회색 파생 × Start Color)이 이것입니다.
- **UV 방식은 원본 근거가 0입니다** (5개 버전 전수).
  - UV 모듈 PS 21개가 전부 WholeSheet, rowIndex 0이고 SingleRow는 0개입니다.
  - 시트 칸 사이 색상 차는 최대 11.5°라, 색 팔레트 아틀라스가 없습니다. Wind_Line(1×4)과 hart03/dust(3×2)는 칸을 무작위로 고르지만 모양 변형입니다.
  - Mesh 모드 파티클 26개의 UV는 전부 0..1 전체입니다.
  - 색 변형은 언제나 별도 텍스처 파일입니다. UV로 하려면 새 팔레트 아틀라스를 만들고 PS를 SingleRow로 바꿔야 하므로, 결국 (2)에 아틀라스 작업이 더해집니다.

**권장 우선순위**
- **R2:** 팩에 그 색 형제가 있으면 그것을 씁니다. 같은 이름 계열·같은 모양으로 12건입니다.
- **(2) 재색:** 색 텍스처는 색상 회전, 회색은 3단 그라디언트로 `tex_recolor.py`로 생성합니다. 포토샵 수작업도 같은 설정이면 됩니다(Hue/Saturation의 Hue만 이동, 또는 Gradient Map 검정→색→흰색, 가운데 정지점 45~75%).
- **R1 Start Color:** 마스크와 틴트 등가인 것만 해당합니다.

**배치 결과** (`recolor_out/`)
- 대상: PS 참조 71 + 미참조 이펙트형 40(`ORPHANS`) = 111종
- 분류:
  - hue_rotate 65, gradient3 20 → × 3테마(orange 30°, blue 213°, purple 276°) = PNG 255장 생성
  - mask 16(흰 RGB, 모양은 알파)과 tint 6(알파블렌드 연기, 출력이 틴트와 같음)은 Start Color로 처리
  - multihue 1(784_effect_2), dup 2, skip 1(hart05 일러스트)
- 테마 색상은 팩 형제 색상의 중앙값입니다. 처음 쓴 booster 시안(193°)은 팩 파랑(199~226°)과 달라 오차가 컸습니다.
- `check` 결과(출하 파일 vs 실제 형제):
  - 파랑: Dust 15.0, back fire 16.7, glowring 10.0, raid 5.7, dust_star 10.8
  - 주황: max_particle 7.0, star 17.7
  - 보라: glow_ball1 9.5
  - 손대지 않은 원본은 34~192입니다. 크기·알파 변화 0건입니다.
- 독립 검증 4건(스크립트는 `_verify_huerot|gradmap|uvatlas|orphanqa/`):
  - 회색→그라디언트: 확인
  - UV 팔레트 부재: 확인
  - 색→색 회전: 부분(9쌍 중 5쌍)
  - QA: 지적사항 반영 후 위 결과

**한계**
- aw_explosion_05→주황은 팩이 색상화를 써서 회전으로는 33입니다. R2 원본 `_04`를 쓰면 됩니다.
- glow_ball3_blue는 ETC1 4×4 블록이 주황·파랑판에서 밝아져 드러납니다.
- 무릎값은 미술 선택입니다(기본 0.5, `KNEE_OVERRIDE`). heal·hart02·sword_01·sf_round_01은 흰 몸체에 색 테두리가 됩니다. 가산 글로우 관례이며, 몸체 전체를 칠하려면 무릎을 올리면 됩니다.
- hangar effect_01/02 ↔ suits remodel effect_01/02(파랑↔금색 44°)는 크기가 달라 자동 R2 판정에서 빠졌지만 실제 형제입니다.
- E: 임포트, 번들, push는 하지 않았습니다.

**UV 방식 실증 (Blender 5.1, `uv_atlas_demo.py` + `uv_atlas_blender.py` → `uv_vs_recolor/`)**
- **실험 구성:** beam(784 탄체, Mesh 모드)과 max_particle_02(784 명중 십자)를 씁니다.
  - 원본·주황·파랑·보라를 2×2 아틀라스 한 장에 넣고, 쿼드 UV 사각형만으로 색을 골랐습니다.
  - 같은 4색을 개별 텍스처로 쓴 쿼드와 Eevee 가산 렌더로 비교했습니다(Standard 뷰 변환, 이방성 2×).
- **결과:** 200px(mip 0)와 12px(밉맵 축소) 모두 칸별 RMSE 0.43~0.61/255, 최대 차 2, 에너지비 1.000±0.002입니다. 보이는 결과는 같습니다.
  - 이펙트 텍스처는 가장자리가 검정이라 칸 사이 번짐이 생기지 않습니다. 쿼드가 몇 픽셀까지 줄어드는 깊은 밉에서만 이웃 칸이 섞입니다.
- **결론:** UV는 이미 칠해진 칸을 고를 뿐 색을 만들지 못합니다. 아틀라스의 색 칸이 곧 (2)의 산출물입니다.
- **Unity 5.3에서의 추가 비용:**
  - 칸 선택에 TSA(2×2, 상수 frame) 또는 머티리얼 `_MainTex_ST`가 필요합니다. 머티리얼 방식은 색마다 머티리얼이 하나씩이라 개별 텍스처와 수가 같습니다.
  - 이미 TSA를 애니메이션에 쓰는 시트(aw_explosion 4×4, back fire 4×1, Wind_Line)는 프레임×색 격자로 커지고 frame 커브를 다시 짜야 합니다.
  - Mesh 모드는 색마다 메시를 하나씩 만들거나 TSA를 써야 합니다.
  - 한 색만 써도 4칸 전부가 메모리에 올라갑니다. beam은 32²→64², max_particle_02는 128²→256²로, 각각 4배입니다.
- **판정:** 화질 이득 0, 작업·메모리 비용만 늘어나므로 (2)를 유지합니다.

**생성물 감사 (2026-11-03, `tex_recolor_audit.py` → `recolor_out/audit.json`)**
- 사용자 지시: 원본에 이미 있는 색은 생성물에서 지우고, 원본 텍스처의 색 그라데이션을 따르지 않는 생성물도 지운다.
  - 예시는 `aw_explosion_05` 분홍(305°), `_04` 주황(32°), `_03` 파랑(199°)이다. 셋 다 `source_trove/일러스트/픽시/오리지널/*`에 있다.
  - 11-02 형제 검색은 트로브를 보지 않아서 `_03`을 놓쳤다.
- 원본 풀은 `assets/Texture2D`와 `source_trove/**`(md5 중복 제거)다.
- **같은 스프라이트 판정:** 같은 이름 계열이어야 하고, 아래 상관이 모두 0.95 이상이어야 한다.
  - 대상은 합성 명도(V×α), 명도 단독, 알파 단독이다. 값이 평평한 채널은 빼고 본다.
  - 0.95는 예시 `_05`↔`_03`의 실측값 0.963에 맞춘 기준이다.
  - 명도 단독 조건이 있어서, 알파로 모양을 만든 `glow_ball_blue`는 가산형 `glow_ball1_grey`의 형제로 잡히지 않는다(V 상관 0.60).
- **규칙 1 "existing" (56):** 같은 스프라이트 원본 중 테마 색과 ±20° 안에 드는 것이 있으면 생성물을 지운다. 원본 자신도 여기에 포함된다.
  - 주황 27, 파랑 27, 보라 2.
  - 대체할 원본 경로는 manifest의 `use_original`에 적었다.
- **규칙 2 "gradient" (48 = 16종×3색):** 색 램프는 명도 구간별 채도로 잰다.
  - 팩 자체의 형제끼리 램프 거리는 최대 TAU = 0.226이다. 예시 `_03`↔`_05`는 0.17, `_04`↔`_05`는 0.158이다.
  - 색상 회전은 원본 램프를 그대로 보존하므로 거리가 0이다.
  - 색 있는 원본이 있는 회색 소스는 0.016~0.081로 모두 통과했다(star_grey, glow_ball1/2_grey, Flare_Line_white).
  - 걸린 것은 색 있는 원본이 하나도 없는 회색 16종이다. 이들이 게임에서 가진 색 그라데이션은 회색×Start Color(일정한 틴트)뿐이고, 3단 맵은 이것과 tint gap 12.3~43.4만큼 다르다.
  - 해당 16종: Default-Particle, Real_Smoke_VFX, Soap_Bubble_001, dust_star01, flare00_00, hart02, heal, hit_3x2, sf_round_01, shockwave07, smoke02, smokyRing_01, sword_01, 그리고 orphan인 smoke05, aw_fog_001, grad10_04_01.
- 결과: 104개를 `mecha_build/_quarantine_20261103_recolor_audit/{existing,gradient}/`로 옮겼다(삭제 아님). 남은 생성물은 151개(주황 42, 파랑 42, 보라 67)다.
  - `sheet_1·2.png`를 다시 그렸다. 노란 ORIG는 대체 원본, 빨간 X grad는 제거된 칸이다. 이전 시트는 `old_sheets/`에 있다.
- 남은 한계:
  - `star_red2`(15°)가 주황 칸의 대체 원본으로 잡혔다. ±20° 기준 때문이며, 눈으로는 빨강에 가깝다.
  - `glow_ball3_blue`의 주황·보라판에 보이는 ETC 블록 무늬는 그라데이션 문제가 아니라서 이 감사로는 걸리지 않는다.
