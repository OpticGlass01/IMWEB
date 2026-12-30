# 전투 이펙트·메시 동작 기준 자료

「마스터 오브 이터니티」 1.1.7의 기본 공격과 기체 스킬을 다시 만들 때 보는 자료입니다.

## 여는 순서

1. [BATTLE_FX_GUIDE.md](../fx_tools/BATTLE_FX_GUIDE.md): 기준서. 구조, 무기·움직임·상태별 기본형과 색 자식, 시간, 만드는 순서.
2. [battle_fx/skills.tsv](../fx_tools/battle_fx/skills.tsv): 기술 77종. 무기, 움직임, 상태, 실제 시간, 장면 그림, 영상 링크.
3. `battle_fx/figs/`: 기술과 적 공격의 장면 그림. 0초가 발사이고 시간은 1배속 초입니다. `battle_fx/family_*.jpg`는 형제 기술을 같은 순간으로 나란히 놓은 그림입니다.
4. [battle_fx/layers.tsv](../fx_tools/battle_fx/layers.tsv): 이펙트를 층으로 나눈 표. 모양, 색, 블렌드, 텍스처.
5. `textures/`: 표에 나온 원본 텍스처. `textures/SOURCES.tsv`에 출처가 있습니다.

| 나머지 파일 | 내용 |
|---|---|
| `battle_fx/attacks.tsv`, `enemies.tsv` | 클립마다 잰 값 (아군, 적·보스) |
| `battle_fx/unseen_skills.tsv` | 영상에서 못 찾은 기술 58종과 가장 가까운 형제 (추정) |
| `battle_fx/movement.tsv`, `weapon_fields.tsv` | 코드에서 읽은 움직임과 무기 값 |
| `battle_fx/motion_clips.tsv` | 원본 동작 클립 99개 |
| `battle_fx/textures.tsv`, `texture_siblings.jpg` | 색만 다른 텍스처 가족 |
| `atlas/` | 텍스처 전체를 이름과 함께 모은 그림 3장 |
| `evidence/` | 코드·데이터 근거와 검증에서 고친 점: `weapon.md` 무기와 이펙트 생성, `skill.md` 움직임과 상태, `data.md` 파티클 데이터와 색 자식, `motion.md` 메시 동작 |
| `MANIFEST.json`, `SHA256SUMS.txt` | 파일 목록과 합계. 압축을 푼 폴더에서 `sha256sum -c SHA256SUMS.txt` |

## 들어 있지 않은 것

- 장면 그림(`battle_fx/`의 jpg). 저장소가 5MB 넘는 파일을 받지 않아 뺐습니다. 저장소의 [fx_tools/battle_fx/](../fx_tools/battle_fx/) 폴더를 압축 푼 곳의 `battle_fx/`에 덮으면 기준서의 그림이 모두 보입니다.
- Unity 프리팹과 재질. 이 자료는 만드는 기준이고, Unity에서 열어 확인한 것은 없습니다.
- 픽시 궁극기(스킬 4).
- 게임 영상 파일. 표에 유튜브 링크와 시각만 있습니다.

시간 열은 모두 1배속 초입니다. 다만 '메모', '모양', '고친 점'처럼 글로 적은 칸의 시각은 그 클립의 영상 시간입니다.

TSV는 UTF-8, 탭으로 나뉜 표입니다. 엑셀에서는 데이터 → 텍스트/CSV 가져오기로 엽니다.
