# Handoff: Skill 4 이펙트 제작 (2026-12-29)

다음 세션의 초점: 같은 방법으로 다른 픽시의 Skill 4 이펙트를 만들기.

## 먼저 읽을 것
- 제작 순서, 값 유추, 점검 목록, 자동화 검토: `fx_tools/SKILL4_EFFECT_GUIDE.md`
- 레퍼런스 규칙: `CLAUDE.md`의 "Skill 4 Particle Effect Reference"
- 영상과 폴더 대응표: `fx_tools/SKILL4_REFERENCE.tsv`
- 원본 파티클 관례: `fx_tools/FX_RECIPE_RE.md`

## 끝난 것
- 레아스 "데드 프레임"을 영상 기준으로 다시 만들었습니다. `dead_flame`(빔 7, 속도선, 깜빡임, 거품, 심지, 화염, 백색)과 `dead_flame_hit`(작은 거품, 고리, 섬광 4, 불덩이 2).
- 저장된 프리팹을 읽어 값을 대조했고, Unity 5.3 배치 렌더로 영상과 비교했습니다. 저장소 위치는 `unity53_shell/Assets/ult_leas/`입니다. 원래 작업 프로젝트에서는 명중 프리팹의 파일 이름이 `dead_flame_hit 1.prefab`이고, 저장소에는 `dead_flame_hit.prefab`으로 넣었습니다. 내용은 같습니다.

## 영상과 아직 다른 점
- 2.8초쯤 영상은 흰 줄기가 서로 구분되는데 프리팹은 한 덩어리로 보입니다.
- 불덩이가 영상보다 작아 보입니다. 카메라가 달라 정확히 비교하지는 못했습니다.
- 빔을 가로지르는 약한 직각 경계선이 보입니다.
- 영상은 맞은 적마다 폭발이 나오지만, 지금 게임 코드는 명중 이펙트를 표적 위치에 한 번만 만듭니다.

## 남은 것
1. **게임 연결 전입니다.** 두 프리팹은 겉모습만 있고 `CEBattleWeaponBuff`가 없습니다. 게임은 아직 예전 `dead_flame_charge` / `dead_flame_attack`을 쓰고 피해 시점은 3.80초입니다(영상 4.25초). 교체 여부는 사용자에게 물어 둔 상태이고 답을 받지 않았습니다.
2. 에리얼의 `smash_*`는 레퍼런스 영상 없이 만든 연출입니다. 영상이 있으니 대조가 필요합니다. 다시 만들지는 사용자가 정합니다.
3. 에밀리, 퓨리스, 지니, 라비는 아직 공용 `hand_*`를 씁니다.
4. 레시피 TSV + 공용 C# 빌더는 검토만 했고 만들지 않았습니다(지침 7절).

## 지킬 것
- 기기 push와 번들 배정은 사용자 승인 뒤에 합니다.
- 이누에, 캐시, 에벨스는 레퍼런스가 없으니 먼저 묻습니다.
- 사용자가 Unity를 열어 둔 프로젝트에서는 배치 실행을 하지 않습니다.

## Suggested skills
- `ffmpeg-skill`: 영상을 볼 때 항상 (프로젝트 규칙)
- `mattpocock-skills:prototype`: 레시피 TSV + 공용 빌더를 픽시 하나로 시험할 때
- `superpowers:verification-before-completion`: 프리팹 저장값과 렌더를 확인하고 완료를 말하기 전
- `superpowers:systematic-debugging`: 게임에서 이펙트가 안 보이거나 시점이 어긋날 때
