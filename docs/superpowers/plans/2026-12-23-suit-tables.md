# 원본 슈트 수치 테이블 Implementation Plan (이 PC)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [x]`) syntax for tracking.

**Goal:** 양쪽 모두 US Lv30 수치로 전투가 돌아가도록 오프라인 테이블 6종을 만든다.

**Architecture:** 기존 생성기 `apply_to_tables.py`를 확장한다. 생성기는 백업본을 읽어 지정한 폴더에 테이블 6종을 쓴다. 테스트는 임시 폴더의 결과를 검사하고, 통과한 결과만 프로젝트로 복사한다.

**Tech Stack:** Python 3.12 (uv 설치본), `unittest`, XML, adb

**Spec:** [설계 문서](../specs/2026-12-23-commander-suit-table-design.md) §5, §9

## Global Constraints

- 줄임말: `SUITS` = 데이터셋 폴더 `namuwiki/suits`(생성기 위치), `OT` = 프로젝트의 `offline_tables`, `PY` = uv Python 3.12. 시스템 Python 3.11과 3.14는 손상되어 쓰지 않는다.
- 스탯은 Lv1 값 = `round(US Lv30 값 / 3.9)`, 비율 값은 소수(8.4% → 0.084).
- XML의 루트 요소 안과 앞에 주석을 넣지 않는다. id를 중복시키지 않는다. 둘 다 테이블 전체 로드를 막는다.
- 엔진이 받는 코드 문자열만 쓴다. **침묵의 버프 코드는 `SIELENCE`(엔진의 오타)**이고 `SILENCE`는 무시된다.
- 프로젝트 저장소에는 커밋하지 않는다. 대신 덮어쓰기 전에 `OT/_pending/`에 백업한다.
- 기기 push는 사용자 확인을 받고 한다.

## Review Focus

1. 생성기를 두 번 실행해도 결과가 같아야 한다(성장률이나 레벨이 두 번 적용되지 않음). → Task 1
2. 백업 이후 손으로 고친 행이 있으면 조용히 지우지 말고 멈춰야 한다. → Task 1
3. 테이블이 가리키는 스킬·버프 id가 없으면 전투 중 예외가 난다. 모든 참조가 존재해야 한다. → Task 4
4. 엔진이 모르는 코드 문자열은 오류 없이 "효과 없음"이 된다. 테스트로 막는다. → Task 2
5. 기기의 `player_save.xml`이 옛 레벨을 덮어써 Lv30이 안 보일 수 있다. → Task 5

---

### Task 1: 성장률과 슈트 스탯

**Files:**
- Modify: `SUITS/apply_to_tables.py`
- Create: `SUITS/test_tables.py`
- Create: `OT/_pending/before_us30_20261223/` (현재 테이블 6종 사본)

**Interfaces:**
- Produces: `build(src: Path, out: Path) -> None`. `src`의 테이블 6종을 읽어 `out`에 쓴다.
- Produces: `MEDIAN: dict[str, dict[str, float]]`. 병종 → 설계 문서 §5.2의 중앙값 행(키는 XML 속성명).
- Produces: `check_unchanged(live: Path, src: Path) -> list[str]`. 생성기가 만들지 않은 차이를 `파일:id` 목록으로 돌려준다.
- 명령: `PY apply_to_tables.py <src> <out>`

- [x] **Step 1: 백업.** `shared_tbl`, `suit_tbl`, `ability_tbl`, `buff_battle_tbl`, `enemy_tbl`, `player_state`의 `.xml` 6개를 백업 폴더로 복사하고 `cmp`로 확인한다. `suit_tbl`과 `ability_tbl`의 `src`는 기존 `before_namu_20261223`을 계속 쓰고, 나머지 4개는 새 백업을 쓴다. 두 묶음을 `before_us30_20261223/src/`에 모은다.

- [x] **Step 2: 실패하는 테스트 작성**

```python
def test_growth():
    s = shared(OUT)
    for k in ("MAX_HP", "ATTACK", "DEFENSE", "HIT", "EVADE"):
        assert float(s[k + "_GROWTH_RATE"]) == 0.1
    assert float(s["MAX_MP_GROWTH_RATE"]) == 0
    assert s["MAX_STATUS_HIT"] == s["MAX_STATUS_EVADE"] == "99999"

LV30 = {  # id: (병종, 생명, 공격, 방어, 명중, 회피)
  "2006": ("ASSAULT", 306816, 59194, 29620, 42888, 37537),
  "2005": ("BOMBARD", 203942, 72122, 26247, 34191, 53215),
  "2007": ("ASSAULT", 291349, 61300, 28848, 43020, 40946),
  "907281": ("SUPPORT", 222307, 55430, 19531, 49475, 59814),
  "2004": ("SNIPE", 180480, 79181, 17394, 54646, 31968)}
def test_lv30_matches_dataset():
    for i, (cls, *want) in LV30.items():
        r = suits(OUT)[i]
        assert r["class_type"] == cls and r["rank"] == "US"
        got = [int(int(r[k]) * 3.9 + 1e-6) for k in ("max_hp", "attack", "defense", "hit", "evade")]
        assert got == want

def test_unmapped_use_class_median():
    for i, cls in {"2001": "ASSAULT", "2002": "ASSAULT", "2003": "ASSAULT",
                   "2008": "SNIPE", "2009": "SNIPE", "2010": "ASSAULT"}.items():
        r = suits(OUT)[i]
        assert r["class_type"] == cls and int(r["max_hp"]) == MEDIAN[cls]["max_hp"]

def test_rerun_is_identical():      # build를 두 번 실행한 결과가 바이트 단위로 같다
def test_manual_edit_is_reported(): # suit_tbl의 2009 행 icon을 바꾼 사본 → check_unchanged가 ["suit_tbl:2009"]
```

마지막 두 테스트는 주석에 적은 조건 하나만 검사한다.

- [x] **Step 3: 실행해 실패 확인.** `PY -m unittest test_tables -v` (`SUITS`에서). 기대: `build` 없음으로 실패.
- [x] **Step 4: `build`, `MEDIAN`, `check_unchanged` 구현.** 5기는 데이터셋 US Lv30 행을 읽어 환산하고, 나머지 6기는 `MEDIAN`을 쓴다. 저항 4종은 5기만 데이터셋 값, 나머지는 0.10. `main`은 `check_unchanged` 결과가 비어 있지 않으면 목록을 출력하고 종료 코드 1로 멈춘다.
- [x] **Step 5: 다시 실행해 통과 확인.**

### Task 2: 버프와 플레이어 스킬

**Files:** Modify: `SUITS/apply_to_tables.py`, `SUITS/test_tables.py`

**Interfaces:**
- Produces: 버프 id 501~507, 스킬 id 12040~12042, 4240~4242, 12240~12242, 7840~7842, 11840~11842.
- Produces: `VERIFIED_SUPPORT = False`. `True`면 회복·아군 버프 스킬(7841, 7842, 80041)을 슈트와 적에 연결한다.

버프 행의 속성은 `id buff_code target value_1 value_2 buff_link value_type keeptime icon_path buff_effect buff_text_id tool_tip_id extra_icon_path`다. `buff_effect`는 모두 `784_bullet_attack_hit`(실제로 있는 이펙트), `value_type`은 `FLOAT`, `buff_text_id`·`tool_tip_id`·`buff_link`는 0.

| id | buff_code | target | value_1 | keeptime | 용도 |
|---|---|---|---|---|---|
| 501 | DAMAGE_REDUCE | SELF | 0.5 | 2 | 마가타 스킬1 |
| 502 | DEFENSE_RATE_UP | SELF | 0.5 | 2 | 메카 슬레이어 스킬1 |
| 503 | CRITICAL_CHANCE_UP | ALLY_ALL | 0.28 | 2 | 엠마 스킬2 |
| 504 | STUN | TARGET | 0 | 1 | 적 강습 |
| 505 | SIELENCE | TARGET | 0 | 2 | 적 저격 |
| 506 | ACID | TARGET | 0.08 | 3 | 적 포격 (0.08은 시뮬레이터 값, 원본 수치 없음) |
| 507 | DAMAGE_REDUCE | ALLY_ALL | 0.3 | 2 | 적 지원 |

| 스킬 | 복제할 행 | ability_code | v1 / v2 / v3 | MP / 재사용 | buff_id |
|---|---|---|---|---|---|
| 12040 | 7008 | ATTACK_ACID_BOOM | 1.10 / 0.40 / 0 | 0 / 0 | 0 |
| 12041 | 7002 | ATTACK | 2.10 / 0 / 0 | 30 / 2 | 501 |
| 12042 | 7003 | ATTACK | 1.75 / 0 / 0 | 40 / 3 | 0 |
| 4240 | 7010 | ATTACK_WEAK | 1.10 / 0.50 / 0.40 | 0 / 0 | 0 |
| 4241 | 7002 | ATTACK_CRITICAL | 1.35 / 0 / 0 | 35 / 3 | 0 |
| 4242 | 7011 | ATTACK_SHOWER_NORMAL | 1.60 / 0 / 0 | 30 / 3 | 0 |
| 12240 | 7008 | ATTACK_STUN_BOOM | 1.10 / 0.40 / 0 | 0 / 0 | 0 |
| 12241 | 7002 | ATTACK | 2.10 / 0 / 0 | 30 / 2 | 502 |
| 12242 | 7003 | ATTACK_STUN_BOOM | 1.80 / 0.55 / 0 | 30 / 3 | 0 |
| 7840 | 7001 | ATTACK_SILENCE_BOOM | 1.10 / 0.50 / 0 | 0 / 0 | 0 |
| 7841 | 7001 | HEALING | 2.00 / 0 / 0 | 25 / 3 | 0 |
| 7842 | 7001 | INJECTION_BUFF | 0 / 0 / 0 | 30 / 3 | 503 |
| 11840 | 7009 | ATTACK_WEAK | 1.10 / 0.50 / 0.40 | 0 / 0 | 0 |
| 11841 | 7012 | ATTACK_STUN_BOOM | 1.60 / 0.55 / 0 | 30 / 3 | 0 |
| 11842 | 7013 | ATTACK_DISPEL | 2.20 / 0 / 0 | 40 / 4 | 0 |

사거리(`range_type`, `distance_start`~`distance_end`, `apply_range_id`):

| 병종 | 일반공격 | 스킬 |
|---|---|---|
| ASSAULT | CROSS, 1~1, 1 | CROSS, 1~2, 1 |
| BOMBARD | ROUND, 2~4, 3 | ROUND, 2~4, 4 |
| SNIPE | CROSS, 1~5, 1 | CROSS, 1~5, 1 |
| SUPPORT | CROSS, 1~3, 1 | 공격 CROSS, 1~3, 1 / 7841·7842는 `target_type="ALLY"`, ROUND, 0~2, 5 |

넣지 않는 효과: 풀링(4242), 대시(12041·12241), 오버히트(11842). 모델 203·204·708·202·316·9001은 기존 스킬 id를 그대로 쓴다.

- [x] **Step 1: 실패하는 테스트 작성**

```python
def test_codes_known_to_engine():
    # CEInstanceFileSuit.cs가 받는 문자열
    ab = {"ATTACK","ATTACK_WEAK","ATTACK_DISPEL","HEALING","INJECTION_BUFF","ATTACK_STUN_BOOM","ATTACK_SILENCE_BOOM",
          "ATTACK_ACID_BOOM","ATTACK_CRITICAL","ATTACK_SHOWER_NORMAL"}
    bf = {"DAMAGE_REDUCE","DEFENSE_RATE_UP","CRITICAL_CHANCE_UP","STUN","SIELENCE","ACID"}
    assert {abilities(OUT)[i]["ability_code"] for i in NEW_ABILITY_IDS} <= ab
    assert {b["buff_code"] for b in buffs(OUT).values()} == bf

def test_buff_effect_never_empty():
    assert all(b["buff_effect"] for b in buffs(OUT).values())

def test_ranges():
    a = abilities(OUT)
    assert (a["4240"]["range_type"], a["4240"]["distance_start"], a["4240"]["distance_end"], a["4240"]["apply_range_id"]) == ("ROUND","2","4","3")
    assert (a["11841"]["distance_start"], a["11841"]["distance_end"]) == ("1","5")
    assert a["12240"]["distance_end"] == "1"

def test_emma_support_is_off_until_verified():
    assert suits(OUT)["907281"]["extra_ability_id_1"] == "0" == suits(OUT)["907281"]["extra_ability_id_2"]
```

- [x] **Step 2: 실행해 실패 확인.**
- [x] **Step 3: 위 표대로 구현.** 일반공격 여부는 id 끝자리 0으로 판단한다.
- [x] **Step 4: 실행해 통과 확인.**

### Task 3: 적

**Files:** Modify: `SUITS/apply_to_tables.py`, `SUITS/test_tables.py`

**Interfaces:** Consumes: `MEDIAN`, 버프 504~507. Produces: 적 id 80152~80159, 스킬 id 80010~80041.

| id | 병종 | 등급 | suit_model_id | max_hp | attack |
|---|---|---|---|---|---|
| 80152 | ASSAULT | ELITE | 785 (유지) | 71108 | 14887 |
| 80153 | ASSAULT | COMMON | 786 (유지) | 44911 | 11650 |
| 80154 | BOMBARD | ELITE | 424 | 49190 | 16608 |
| 80155 | BOMBARD | COMMON | 424 | 31067 | 12997 |
| 80156 | SNIPE | ELITE | 1184 | 41786 | 18679 |
| 80157 | SNIPE | COMMON | 1184 | 26391 | 14618 |
| 80158 | SUPPORT | ELITE | 784 | 55379 | 12906 |
| 80159 | SUPPORT | COMMON | 784 | 34976 | 10100 |

나머지 스탯은 `MEDIAN`, 저항 4종은 0.10, `max_mp` 100, `enemy_lv` 30. 새 행은 80153을 복제한다.

| 스킬 | 복제할 행 | code | v1 | MP / 재사용 | buff_id | 사거리 |
|---|---|---|---|---|---|---|
| 80010 / 80011 | 7008 | ATTACK | 1.10 / 1.75 | 0/0, 30/3 | 0 / 504 | ASSAULT |
| 80020 / 80021 | 7010 | ATTACK | 1.10 / 1.65 | 0/0, 30/3 | 0 / 506 | BOMBARD |
| 80030 / 80031 | 7009 | ATTACK | 1.10 / 1.60 | 0/0, 30/3 | 0 / 505 | SNIPE |
| 80040 | 7001 | ATTACK | 1.10 | 0/0 | 0 | SUPPORT |
| 80041 | 7001 | INJECTION_BUFF | 0 | 30/3 | 507 | SUPPORT 아군 (`VERIFIED_SUPPORT`일 때만 연결) |

- [x] **Step 1: 실패하는 테스트.** `test_enemy_rows`: 위 표의 8행에 대해 `(class_type, enemy_type, suit_model_id, max_hp, attack)`가 정확히 같고 `enemy_lv == "30"`. `test_enemy_status_skills`: 강습·포격·저격 적의 `extra_ability_id_1`이 가리키는 스킬의 `buff_id`가 각각 504, 506, 505.
- [x] **Step 2: 실패 확인 → Step 3: 구현 → Step 4: 통과 확인.**

### Task 4: 플레이어 레벨, 전체 검사, 반영

**Files:** Modify: `SUITS/apply_to_tables.py`, `SUITS/test_tables.py`, `OT/*.xml` 6종, `OT/rl_weights.xml`(없으면 `commander/rl_weights.xml`)

- [x] **Step 1: 실패하는 테스트**

```python
def test_player_suits_level_30():
    assert {s["level"] for s in player_suits(OUT)} == {"30"}

def test_all_references_exist():
    ab, bf = abilities(OUT), buffs(OUT)
    slots = ("basic_ability_id", "extra_ability_id_1", "extra_ability_id_2", "extra_ability_id_3")
    for r in [*suits(OUT).values(), *enemies(OUT).values()]:
        assert all(r.get(k, "0") in ("0", *ab) for k in slots), r["id"]
    assert all(a["buff_id"] in ("0", *bf) for a in ab.values())

def test_no_duplicate_ids_no_comments():
    for f in TABLES:
        text = (OUT / f).read_text("utf-8")
        ids = re.findall(r'<data id="([^"]+)"', text)
        assert len(ids) == len(set(ids)), f
        if f != "player_state.xml":
            assert "<!--" not in text, f
```

- [x] **Step 2: 실패 확인 → Step 3: 구현.** 원본에 이미 있던 주석 때문에 마지막 테스트가 실패하면, 그 파일이 지금 기기에서 정상 로드되는지 확인하고 그 파일만 검사에서 뺀다. 원본 주석은 지우지 않는다.
- [x] **Step 4: 전체 테스트 통과 확인.**
- [x] **Step 5: 반영.** `net_enabled`를 `0`으로 바꾼다. 결과 6종을 `OT`로 복사하고 `cmp`로 확인한다.
- [x] **Step 6: 슈트 최대 레벨 확인.** `shared_tbl.xml`과 `CEInstanceFileShared.cs`에서 US 랭크의 최대 레벨을 찾는다. 30 미만이면 30으로 올리고 `test_growth`에 그 키를 추가한다.

## 실행 결과 (2026-12-23, Task 1~4)

테스트 17개 통과, `offline_tables`에 반영함. 기기에는 아직 push하지 않았다. 계획과 다르게 한 것:

- **플레이어 슈트의 `exp`도 43500으로 올렸다**(`suit_growth_tbl`의 Lv30 `us_exp`). 강화하면 레벨을 `exp`로 다시 계산하므로, 0으로 두면 레벨 30이 한 자릿수로 떨어진다.
- `check_unchanged`는 백업본, 원본, 생성 결과 중 어느 것과도 다른 행을 알린다. 생성기가 쓰는 속성을 손으로 고친 경우도 잡는다.
- `suit_tbl`에는 `icon` 속성이 없어서 그 테스트는 `model_id`와 `max_hp`로 바꿨다.
- US 최대 레벨은 `shared_tbl`이 아니라 `suit_rank_tbl`에 있고 이미 60이다. 고치지 않았다.
- 프로젝트 저장소에는 커밋이 없어 브랜치 대신 백업 폴더로 되돌린다.

### Task 5: 기기 시험 (원래 AI)

**Files:** Create: `docs/superpowers/plans/2026-12-23-suit-tables-device-result.md`

- [ ] **Step 1: 기기 백업.** 기기의 `OfflineTbl/`과 `player_save.xml`을 `OT/_pending/device_before_us30/`으로 pull한다.
- [ ] **Step 2: 사용자에게 push 확인을 받는다.** 바뀌는 파일 이름과 "기기의 저장된 슈트 레벨이 30보다 낮으면 그 값이 우선한다"를 함께 알린다. `player_save.xml`은 허락 없이 지우거나 고치지 않는다.
- [ ] **Step 3: 테이블 6종과 `rl_weights.xml`만 push하고 앱을 다시 시작한다.**
- [ ] **Step 4: 확인하고 결과 파일에 적는다.**

| 확인 | 기대 |
|---|---|
| 격납고 5기 스탯(파츠·픽시 없이) | Task 1의 `LV30` 값 |
| 픽시를 태운 스탯 | 숫자 기록. 5% 넘게 커지면 사용자에게 보고 |
| 치명타 | 매번 뜨지 않음 |
| 강습 → 강습 175% 스킬 | 최대 HP의 약 20% (비치명타) |
| 포격이 벽 너머의 적을 조준 | 가능. 안 되면 `range_type`을 `CROSS_OVER`로 바꿔 재시험 |
| 적 스킬1 | 기절·침묵·부식 표시. 1턴 기절이 플레이어 턴 동안 유지 |
| 1224의 근접 공격 | 이펙트와 피해가 정상 |
| logcat | `NullReferenceException`과 테이블 로드 오류 0건 |

- [ ] **Step 5: 회복·버프 시험.** `VERIFIED_SUPPORT = True`로 만든 테이블을 push한다. 엠마 스킬1이 아군 HP를 **올리고** 스킬2가 피해를 주지 않으면 그대로 두고, 아니면 `False`로 되돌린다.
