# 마요 "레드 스핀" 제작 과정 (2026-12-31)

영상에서 값을 읽어 레시피 표([mayo_red_spin.tsv](mayo_red_spin.tsv))를 쓰고, Unity 없이 그리는 미리보기로 영상과 맞춘 기록입니다. 규칙과 열 설명은 [SKILL4_EFFECT_GUIDE.md](../SKILL4_EFFECT_GUIDE.md)에 있습니다.

![영상과 미리보기 비교](mayo_compare.jpg)

왼쪽이 영상이고, 오른쪽은 Unity 렌더가 아니라 `preview_recipe.py` 렌더입니다. **Unity 5.3 빌드와 렌더, 게임 확인은 하지 않았습니다.** 시각은 스킬 시작(영상 7.250초)이 0초입니다. 갈색 타원은 원점에 서 있는 기준 인형이고 이펙트가 아닙니다.

## 1. 영상 읽기

```
ffmpeg-skill look v.mp4 --strip -o strip.png
ffmpeg-skill look v.mp4 --from 6 --to 12 --tiles 6x6 --width 1920 -o a.png
ffmpeg-skill look v.mp4 --from 7.9 --to 8.5 --tiles 4x5 --width 1920 -o b.png
ffmpeg-skill look v.mp4 --from 10.95 --to 11.6 --tiles 4x5 --width 1920 -o c.png
ffmpeg-skill look v.mp4 --from 11.55 --to 12.6 --tiles 4x5 --width 1920 -o d.png
ffmpeg-skill look v.mp4 --from 17.5 --to 23.5 --tiles 6x6 --width 1920 -o second.png
ffmpeg-skill prove "ffmpeg -v error -ss 7.25 -t 5.4 -i v.mp4 -vf fps=30,scale=960:-1 f1/%03d.png"
ffmpeg -v error -ss 7.246 -t 5.4 -i v.mp4 -vf "fps=30,scale=960:-1" f1/%03d.png
ffmpeg-skill look v.mp4 --at 9.417 --compare shots/2.167.png --compare-at 0 -o pair_2.167.png --width 1600 --overwrite
```

스킬은 두 번 나옵니다. 첫 번째를 기준으로 삼았습니다. 두 번째(영상 약 21.0초부터)는 빨리 감기라 짧지만 나오는 것과 순서가 같습니다. 호, 붓 자국, 번개의 위치는 두 번이 서로 달라서 무작위로 보았습니다.

| 시각(초) | 영상에서 본 것 |
|---|---|
| 0.73 | 바닥에 회청색 소용돌이. 붉은 불똥이 날리기 시작함 |
| 0.83~0.97 | 검붉은 구름 배경이 화면을 채움 |
| 0.93~1.13 | 분홍 고리가 쌓여 흰 원통이 됨 |
| 1.1 | 원통 위로 붉은 기둥. 위로 갈수록 넓어짐 |
| 0.95~3.8 | 살구색 붓 자국이 오른쪽(0.95~1.15), 왼쪽(1.07~1.25, 1.85~2.1, 2.65~3.1), 위쪽에 나타남 |
| 1.15~3.8 | 원통 둘레를 도는 가는 분홍, 붉은 호 |
| 1.3~3.6 | 노란 줄기가 왼쪽(1.3, 1.78, 2.03)과 오른쪽(1.55, 2.3, 2.8, 3.3)에 짧게 나타남. 보라색 번개 |
| 3.73~3.87 | 살구색으로 흐려진 뒤 화면이 하얘짐 |
| 3.93 | 흰빛이 둥근 지붕 모양으로 줄어듦. 바깥은 살구색 |
| 4.0~4.2 | 다시 하얗게 되었다가 연한 붉은색으로 걷힘 |
| 4.2~4.6 | 화면 위쪽을 가로지르는 큰 붉은 고리, 안쪽의 작은 붉은 고리, 분홍 소용돌이, 높은 살구색 호 |
| 4.3~4.45 | 표적마다 주황 고리, 이어서 노란 가시 |
| 4.47~4.6 | 주황 테두리의 크림색 원반 |
| 4.63~4.87 | 노란 고리만 남아 사라짐. **피해 숫자는 약 4.65초에 처음 희미하게 보임** |
| 4.63~5.35 | "방어 감소" 표시. 별이 약 0.1초마다 반짝이고 4.8초부터 검붉은 연기 |
| 약 5.2 | 어두운 화면이 끝남 |

만들지 않은 것: 화면을 검게 하는 연출, 글자, UI, 5.4초 뒤의 분홍 방패 아이콘(상태 아이콘으로 보임), 초록 고리, 4.6~5.1초의 큰 노란 폭발. 이 폭발은 쓰러진 적에게만 나와서 사망 연출로 보았습니다. 별과 검붉은 연기가 이 스킬의 것인지 방어 감소의 공통 표시인지는 확인하지 못했고, 일단 넣었습니다.

## 2. 텍스처 짝짓기

텍스처 14종을 씁니다. 마요 폴더에서 7종, 다른 픽시 폴더에서 7종입니다. 시트는 `Lightning01_Blue`가 4×4이고, `defualt_round`(기둥)는 4×1의 3번 칸, `DashDust01`은 1×2의 2번 칸만 씁니다. 이 둘은 원래 한 장이고, 필요한 부분만 잘라 쓰려고 칸을 나눴습니다.

| 영상의 모양 | 텍스처 |
|---|---|
| 배경 바탕, 붉은 기둥, 살구색 화면 | `defualt_round` |
| 구름, 바닥의 붉은 기운, 검붉은 연기 | `smoke06` |
| 바닥 소용돌이, 끝의 소용돌이, 남는 노란 고리 | `HURRYCANE` |
| 흰 원통 | `halfring01_03`, `smokyRing_01`, `glow_ball2_grey` |
| 도는 호 | `sword_swing03`(굵은 호), `halfring01_03`(가는 호) |
| 붓 자국, 노란 줄기 | `DashDust01` |
| 기둥 안의 바람 | `redspin_wind` |
| 불똥, 피격 가시 | `Default_Particle` |
| 번개 | `Lightning01_Blue` |
| 흰 섬광, 피격 원반의 속 | `glow_ball2_grey` |
| 큰 붉은 고리 | `ring03_01_6` |
| 피격 테두리, 별 | `max_shockwave_01`, `max_particle_03` |

- 같은 텍스처를 색만 바꿔 쓴 층: `sword_swing03`(`arc_*`, `end_arc_*`), `halfring01_03`(`core_ring`, `arc_line*`, `end_ring_*`), `HURRYCANE`(`vortex_in/out`, `end_inner_wind`, `end_vortex`, `hit_swirl`), `DashDust01`(`brush_*`, `streak_*`), `glow_ball2_grey`(`core_*`, `flash_disc`, `end_glow`, `hit_core`), `smoke06`(`bg_cloud`, `vortex_red`, `debuff_puff`), `smokyRing_01`(`core_wide`, `end_inner`).
- 빌린 텍스처입니다. 마요 폴더에서 맞는 모양을 찾지 못했습니다.

| 빌린 텍스처 | 폴더 | 쓴 이유 |
|---|---|---|
| `HURRYCANE` | 라시스 | 바닥에 눕는 나선 소용돌이 |
| `halfring01_03` | 데비 | 가는 결이 있는 고리 |
| `smokyRing_01` | 로디 | 색을 입힐 수 있는 흐릿한 고리 |
| `defualt_round` | 라비 | 가운데가 고른 원. 화면 바탕과 기둥 |
| `ring03_01_6` | 라일라 | 매끈하고 부드러운 큰 고리 |
| `max_shockwave_01` | 라비 | 주황색 가시 테두리 |
| `max_particle_03` | 레아스 | 가는 네 갈래 별 |

- 쓰지 않은 마요 텍스처: `dust_star04`(별이 뭉툭함), `Scratching_Beast01`(호가 가시처럼 뾰족해짐), `glow_ball1_grey`, `Real_Smoke_VFX`(다른 텍스처로 충분함).

## 3. 프리팹과 방향

| 프리팹 | 자리 | 층 |
|---|---|---|
| `red_spin` | 공격자. 배경, 소용돌이, 원통, 기둥, 섬광, 끝의 고리 | 35 |
| `red_spin_hit` | 표적. 피격과 방어 감소 표시 | 6 |

- 공격 방향에 따라 달라지는 모양은 없습니다. 다만 붓 자국과 노란 줄기 6층은 기본 카메라에서 영상과 같은 화면 자리에 보이도록 놓았습니다. 프리팹이나 카메라가 돌면 자리가 달라집니다.
- 비교 그림의 카메라 거리는 기본값(1배)입니다. 바닥 칸 간격은 0.73~3.7초에 영상이 약 7% 멀고, 끝에서는 약 3% 가깝습니다. 한 칸을 1.5로 본 값입니다.
- 비교 그림은 `--place`로 `red_spin_hit`을 영상의 오른쪽 앞 적 자리(1.07, 0, 4.5)에 놓았습니다. TSV와 프리팹에는 이 이동이 없습니다.
- 지금 게임 코드는 `_hit`을 선택한 표적 하나에 한 번만 만듭니다. 영상에서는 적 넷 모두에 피격이 나옵니다.

## 4. 영상과 맞추기

Delay는 Unity에서 잰 첫 입자 지연 0.02초를 감안해 영상 시각보다 약 0.03초 이르게 적었습니다. 중요한 변경만 적습니다.

| 본 문제 | 층 | 바꾼 것 |
|---|---|---|
| 원통이 노랗게 보임 | `core_wide` | 주황 고리 텍스처 → `smokyRing_01`, 분홍 |
| 붉은 기둥이 보이지 않음 | `pillar` | 긴 타원 → `defualt_round` 4×1의 3번 칸, Stretch |
| 붓 자국의 끝이 칼로 자른 듯함 | `brush_*` | `halfring01_03` 조각 → `DashDust01` Stretch |
| 호가 가시처럼 뾰족함 | `arc_*` | `Scratching_Beast01` → `sword_swing03` |
| 피격이 한두 프레임 이름 | `hit_ring`, `hit_core`, `hit_ray` Delay | 4.27, 4.3, 4.33으로 늦춤 |
| 섬광과 구름이 너무 밝음 | `flash_*`, `bg_cloud` | 색을 낮춤 |
| 별이 뭉툭함 | `debuff_star` | `dust_star04` → `max_particle_03` |
| 바닥의 고리가 두껍고 하얌 | `arc_line` Rate / 색 | 9 / 215,90,100~255,180,190 → 6 / 150,60,66~190,125,135 |
| 피격 원반의 속이 어두움 | `hit_core` Burst / 색 | 1 → 2. 4.5초부터 크림색으로 어두워지게 함 |

## 5. 명령

`fx_tools/recipe` 폴더에서 실행합니다.

```
python stage_textures.py mayo_red_spin.tsv <오리지널 폴더> 마요 <저장소>/unity53_shell/Assets/ult_mayo
python preview_recipe.py mayo_red_spin.tsv <저장소>/unity53_shell/Assets/ult_mayo shots 0.800,1.000,1.133,1.333,1.800,2.167,2.800,3.767,3.833,3.933,4.167,4.267,4.367,4.500,4.700,4.933 --place "red_spin_hit=1.07,0,4.5"
python compare_frames.py f1 shots 7.25 7.25 mayo_compare.jpg 0.800,1.000,1.133,1.333,1.800,2.167,2.800,3.767,3.833,3.933,4.167,4.267,4.367,4.500,4.700,4.933 preview
MOE_PIXIE_DIR=<오리지널 폴더> python -m pytest test_skill4_recipes.py -q -k mayo
```

아래 Unity 5.3 단계는 아직 실행하지 않았습니다. 빌린 텍스처가 있으므로 `Assets/ult_mayo`를 사본 프로젝트에 먼저 넣어야 합니다.

```
Unity.exe -batchmode -quit -projectPath <사본> -executeMethod SkillFxBuilder.Run -recipe mayo_red_spin.tsv -src <오리지널 폴더>/마요 -out Assets/ult_mayo -gout <렌더 폴더> -at 1.133,2.167,3.833,4.367,4.700 -place "red_spin_hit=1.07,0,4.5"
uv run --no-project --python 3.12 --with "UnityPy==1.25.4" --with numpy python check_recipe.py <사본>/Assets/ult_mayo mayo_red_spin.tsv
```

## 6. 확인한 것과 확인하지 못한 것

- 확인함: 레시피 검사 3개 통과(`-k mayo`), 텍스처 14장 배치, 0.7~5.6초를 1/30초마다 그려 영상과 나란히 비교. 그 뒤 `arc_line`과 `hit_core`를 고쳤고, 고친 다음에는 관련 시각과 비교 그림의 16개 시각만 다시 보았습니다.
- 41층, 파티클 시스템 43개. 마지막으로 보이는 빛은 5.53초이고 5.57초부터는 아무것도 없습니다.
- 화면을 덮는 겹 수는 최대 17.5겹(3.8초), 평균 8.8겹입니다. 목표 12겹을 넘습니다. 영상이 화면 전체의 붉은 배경, 소용돌이, 흰 원통, 섬광을 한꺼번에 겹쳐 보여 주기 때문입니다. 최대는 섬광 때뿐이고 원통이 도는 동안은 약 13~15겹입니다. **기기 프레임은 재지 않았으므로 먼저 확인해야 합니다.**
- Unity에서 볼 것: `spin0`의 회전 방향, 고정 칸(4×1의 3번, 1×2의 2번)이 맞게 잘리는지, `DashDust01` Stretch의 앞뒤 방향, 바닥에 눕는 층의 크기, 바닥 아래로 내려가는 층(배경, `core_glow`, 섬광, `hit_*`)이 지형에 잘리는지.
- 행 순서를 바꾸지 마세요. `pillar`와 `flash_veil`은 Alpha Blended라서 순서가 바뀌면 가리는 대상이 달라집니다.

## 7. 남은 차이

- 실제로 도는 움직임이 없습니다. 무작위 각도의 짧은 고리와 호로 도는 느낌만 냈습니다. 영상의 가늘고 날카로운 호가 여기서는 흐릿한 고리에 가깝습니다.
- 붓 자국과 노란 줄기가 곧고 멈춰 있습니다. 영상은 휘어서 쓸고 지나갑니다.
- 3.93초의 섬광이 둥근 원입니다. 영상은 바닥에 놓인 지붕 모양이고 속에 소용돌이 선이 보입니다. 이때 움직이고 흔들리는 카메라도 만들지 않았습니다.
- 끝의 높은 호가 영상은 앞쪽 반만 보이는데 여기서는 온전한 고리입니다.
- 큰 붉은 고리와 호가 4.27~4.5초에 영상만큼 움직이지 않습니다.
- 기둥의 옆선이 곧고, 1.1~1.17초의 둥근 윗부분이 없습니다. 배경의 얼룩은 영상보다 약하고 원통 앞 바닥은 더 붉습니다.
- 피격 원반의 테두리가 영상보다 뾰족하고, 4.33초의 노란 가시가 약합니다. 검붉은 연기도 더 옅습니다.
