# Commander 보강과 재학습 Implementation Plan (구현 PC)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Commander가 상태이상, 플레이어 광역, 집중 공격을 점수에 반영하고, 랭크와 무관한 입력으로 신경망을 다시 학습한다.

**Architecture:** 같은 규칙을 Python 탐색(`search/beam.py`)과 C#(`Commander.cs`)에 함께 넣고 `test_cs_parity.py`로 일치를 확인한다. 기능마다 가중치 키로 끌 수 있고, 키가 없으면 V2.1과 똑같이 동작한다. 기능은 하나씩 900판 비교를 통과해야 켠다.

**Tech Stack:** C# 3 / Mono 2.0 (`-nostdlib`), Python 3.12, NumPy, Numba, PyTorch, pytest

**Spec:** [설계 문서](../specs/2026-12-23-commander-suit-table-design.md) §6, §7, §9

## Global Constraints

- 경로는 모두 저장소의 `game/commander/` 기준이다. 테스트는 `train/`에서 실행한다.
- K=10, K_ai=6, w_dmg=0.75, W(지원 4 / 저격 3 / 포격 2 / 강습 1), beam 4, `budget_ms` 150은 바꾸지 않는다.
- 새 키와 **키가 없을 때의 값**: `status_model` 0, `opp_aoe` 0, `w_focus` 0. `REQUIRED`에는 넣지 않는다. 배포용 `rl_weights.xml`에는 비교를 통과한 기능만 1, 1, 0.2 등으로 적는다.
- `w_focus`는 0~0.3으로 자른다.
- C#은 문법 3까지만 쓴다. 엔진 상태는 읽기만 한다.
- 빈 배열, 상대 0명, HP 0에서 예외나 NaN이 나오면 안 된다. Commander 예외는 전투를 멈출 수 있다.
- LDPlayer, adb, APK, dnSpy 작업은 하지 않는다(사용자 PC 담당).
- 재학습 전까지 배포본은 `net_enabled=0`.

## Review Focus

1. 이미 상태이상에 걸린 유닛, 면역 유닛, `Shield_Debuff`가 있는 유닛: 새 확률은 0이거나 합이 1을 넘지 않는다. → Task 3
2. 1턴 기절이 상대 턴까지 유지되는가. 규칙과 다르면 기절 가치가 통째로 틀린다. → Task 3
3. 광역 스킬이 맵 가장자리나 빈칸을 포함할 때: 범위 밖을 읽지 않는다. → Task 4
4. 처치 불가능한 표적(기대 피해 0): `h`가 무한대가 되지 않고 가산점은 0이다. → Task 5
5. 한쪽이 전멸한 상태의 입력 계산: 분모 0 없이 유한한 값이다. → Task 7

---

### Task 1: V2.1을 기준선으로 커밋

**Files:** Modify: `src/Commander.cs`, `src/CommanderNet.cs`, `train/` 전체 (구현 PC에 있는 미커밋 V2.1)

- [ ] **Step 1:** `git status`로 V2.1 변경이 작업 폴더에 있는지 확인한다. 없으면 사용자 PC의 `commander_v2.1_deploy.zip`에서 `runtime_src/`를 받고, 학습 코드는 없으므로 멈추고 사용자에게 묻는다.
- [ ] **Step 2:** `pytest tests -q` → 47개 통과. `python -m sim.parity` → 29/29. `bash build.sh` → 오류 0. `schema_spec.json`의 해시 `0x2B09DAF7`.
- [ ] **Step 3:** `git commit -m "commander: v2.1 baseline"`, 태그 `commander-v2.1`.

### Task 2: 시뮬레이터를 원본 수치로

**Files:**
- Modify: `train/sim/tables.py` (`_BUFF_TYPE_MAP`, `_sample_ability`, `_sample_unit`, `sample_scenario`)
- Test: `train/tests/test_dataset_distribution.py`

**Interfaces:**
- Produces: `CLASS_BASE: dict[int, dict[str, float]]`. 병종 → 설계 문서 §5.2 중앙값의 Lv30 값(= 표 값 × 3.9).
- Produces: `sample_scenario`의 `BattleState`는 §7.2 분포를 따른다. 기존 인자는 그대로다.

- [ ] **Step 1: 실패하는 테스트**

```python
@pytest.mark.parametrize("code,bt", [("SIELENCE", eBuffType.Silence), ("DEFENSE_RATE_UP", eBuffType.Defence_Up),
    ("ATTACK_RATE_UP", eBuffType.Attack), ("ATTACK_RATE_DOWN", eBuffType.Attack_Down), ("DEFENSE_RATE_DOWN", eBuffType.Defence_Down),
    ("EVADE_RATE_UP", eBuffType.Evade_Up), ("HIT_RATE_UP", eBuffType.Hit_Up), ("DOT_HEALING", eBuffType.Dot_Heal),
    ("STEALTH_HEAL_BOOM", eBuffType.Stealth_heal)])
def test_engine_buff_codes(code, bt): assert parse_buff_type(code) == int(bt)

@pytest.mark.parametrize("code,at", [("HEALING", eSkillActionType.DirectHeal), ("INJECTION_BUFF", eSkillActionType.Buff),
    ("ATTACK_STUN_BOOM", eSkillActionType.Stun_Boom), ("ATTACK_SILENCE_BOOM", eSkillActionType.Silence_Boom),
    ("ATTACK_ACID_BOOM", eSkillActionType.Acid_Boom)])
def test_engine_ability_codes(code, at): assert parse_skill_action_type(code) == int(at)

def test_distribution():   # 시드 0~299의 시나리오 300개
    # 플레이어 강습 최대 HP 중앙값이 291918의 ±5%, 이동은 강습 5·지원 4·포격/저격 3만 나온다
    # 치명 0.05~0.13, 치명피해 1.30~1.60, 반격 0.25~0.38, 저항 0.05~0.16
    # 스킬 MP 20~40, 재사용 2~4, 최대 MP 100
    # 기본 명중률이 1.0 미만인 공격-방어 쌍이 20% 이상
```

`test_distribution`은 주석의 각 줄을 `assert` 하나씩으로 쓴다.

- [ ] **Step 2: 실패 확인.** `pytest tests/test_dataset_distribution.py -q`
- [ ] **Step 3: 구현.** §7.2 표 그대로. 스킬 구성은 대표 5기 + 적 스킬(테이블 계획 Task 2, 3의 표)과 같은 종류를 병종별로 뽑는다. 적 HP/공격 배율은 유지하고 방어 배율만 0.85 → 1.0. 판의 20%는 한쪽의 HP·공격·방어·명중·회피에 0.8~1.25의 같은 배율을 곱한다.
- [ ] **Step 4: 새 테스트와 기존 전체 테스트 통과 확인.** 예전 수치에 맞춘 테스트가 실패하면 시뮬레이터를 되돌리지 말고 그 테스트의 입력만 고정값으로 바꾼다.
- [ ] **Step 5: 커밋** `sim: dataset distribution and engine codes`

### Task 3: 상태이상 (`status_model`)

**Files:**
- Modify: `train/sim/types.py` (`TurnWeights`), `train/search/beam.py`, `src/Commander.cs`
- Test: `train/tests/test_status_model.py`, `train/tests/test_cs_parity.py`

**Interfaces:**
- Produces: `TurnWeights.status_model: float = 0.0`, `opp_aoe: float = 0.0`, `w_focus: float = 0.0`
- Produces: `PlanState.opp_status: np.ndarray`, 모양 `(상대 수, 6)`. 열 = 기절 확률, 침묵 확률, 빙결 확률, 부식 예상 피해, 공격 감소율, 방어 감소율. `clone`과 `Sig`에 포함한다. C#은 `St.plStatus` (`double[,]`), 같은 순서.
- Produces: `status_prob(hit: float, unit: UnitState, buff_type: int) -> float` / C# `StatusProb(double hit, Agent def, eBuffType bt)`

규칙:

```
status_prob = hit × (1 − 저항),  면역이거나 Shield_Debuff가 있으면 0
기절·침묵·빙결 합치기: p = 1 − (1 − p_기존)(1 − p_새)
부식·공격감소·방어감소: 기존 값과 (확률 × 효과량) 중 큰 값
계획 시작 시점에 이미 걸린 상태는 V2.1처럼 실제 스탯에 들어 있으므로 0에서 시작한다
```

상대 턴 예측에서 상대 j의 피해:

```
E_j = (1 − p기절) × (1 − 공격감소) × [(1 − p침묵) × E_최선스킬 + p침묵 × E_일반공격]
이동: 확률 p빙결로 제자리 공격 범위표, 1 − p빙결로 기존 범위표
```

반격 손실에도 `(1 − p기절)`을 곱한다. 부식 피해는 상대 `opp_hp`에서 뺀다. 조건부 스킬은 `E = (1 − p) × E_기본 + p × E_추가`이고 `p`는 해당 상태의 계획 확률(이미 걸려 있으면 1)이다. `Weak`는 계획 중 HP 비율로 판정한다. 방어 감소는 피해 `E`를 방어를 줄여 다시 계산한 값으로 바꾼다.

- [ ] **Step 1: 실패하는 테스트**

```python
def test_status_prob():
    assert status_prob(0.8, unit(resist_stun=0.1), STUN) == pytest.approx(0.72)
    assert status_prob(1.0, unit(immune_stun=True), STUN) == 0.0
    assert status_prob(1.0, unit(buffs=[SHIELD_DEBUFF]), STUN) == 0.0

def test_two_stuns_never_exceed_one():       # 0.72를 두 번 → 0.9216
def test_stun_lowers_opp_ev():               # 상대 1명, p기절 0.72 → opp_ev가 원래의 0.28배
def test_silence_falls_back_to_basic():      # p침묵 1 → 일반공격만 가진 상대와 opp_ev가 같다
def test_freeze_blocks_reach():              # 이동해야만 닿는 상대, p빙결 1 → opp_ev 0
def test_stun_then_boom_order():             # A=기절 공격, B=기절 대상 +0.55 → 첫 chunk가 A의 기절 스킬
def test_one_turn_stun_lasts_through_next_phase():  # BattleEnv: 1턴 기절을 건 다음 상대 턴에 그 유닛이 행동 불가
def test_flag_off_is_v21():                  # 시나리오 50개, status_model=0 → 태그 commander-v2.1에서 저장한 첫 chunk 목록과 동일
```

마지막 테스트의 기준 목록은 Task 1 태그에서 새 시뮬레이터(Task 2)만 적용해 만든 `tests/data/v21_chunks.json`이다. Task 4, 5에서도 쓴다.

- [ ] **Step 2: 실패 확인.**
- [ ] **Step 3: Python 구현, 테스트 통과 확인.** `test_one_turn_stun_lasts_through_next_phase`가 실패하면 엔진 코드(`CEManagerBuff.cs`의 지속 턴 감소 시점)를 확인해 시뮬레이터를 엔진에 맞춘다.
- [ ] **Step 4: C# 구현.** 제자리 범위표는 `HitMaps`에 `bool noMove` 인자를 더해 스냅샷에서 한 번 만든다.
- [ ] **Step 5: `test_cs_parity.py`에 상태이상 시나리오 20개를 추가.** 첫 chunk 일치, 점수 차 ≤ 1e-3. 전체 테스트와 `build.sh` 통과 확인.
- [ ] **Step 6: 커밋** `commander: status_model`

### Task 4: 플레이어 광역 (`opp_aoe`)

**Files:** Modify: `train/search/beam.py` (`_opp_ev_numba`, `opp_ev`), `src/Commander.cs` (`OppEV`). Test: `train/tests/test_opp_aoe.py`, `test_cs_parity.py`

**Interfaces:** Consumes: `PlanState.opp_status`. Produces: `opp_ev(st) -> float`의 의미만 바뀐다. 서명은 그대로.

알고리즘(`opp_aoe > 0.5`일 때):

```
hp = my_hp 사본, alive = my_alive 사본
지금과 같은 순서로 (상대 j, 스킬 k, 표적 i)를 고른다. 단, 선택 기준은
  가치(j,k,i) = Σ_v [처치확률_v × (K_ai + w_v) + w_dmg × w_v × 남은피해율_v]
  v = 표적 칸에 놓은 광역 모양에 들어가는 살아 있는 AI 유닛 (표적 포함)
고른 뒤 모든 v의 hp와 alive를 갱신하고 j를 사용 처리한다
```

방향이 있는 모양(id 2)은 네 방향 중 가치가 가장 큰 쪽을 쓴다. 단일 대상 스킬은 V2.1과 같은 값이 나와야 한다.

- [ ] **Step 1: 실패하는 테스트**

```python
def test_single_target_unchanged():   # 단일 대상 스킬만 있는 시나리오 50개: opp_aoe 0과 1의 opp_ev 차 ≤ 1e-6
def test_adjacent_units_cost_more():  # 3×3 포격 1명, AI 2기: 붙어 있을 때 opp_ev > 3칸 떨어졌을 때
def test_planner_spreads_out():       # 위 상황에서 이동만 다른 두 배치 중 떨어진 쪽을 고른다
def test_edge_of_map():               # 표적이 (0,0)과 (w-1,h-1): 예외 없음, 유한한 값
def test_input_state_not_mutated():   # 호출 전후 st.my_hp, st.my_alive가 같다
```

- [ ] **Step 2: 실패 확인 → Step 3: Python 구현 → Step 4: C# 구현과 비교 시나리오 20개(점수 차 ≤ 1e-3) → Step 5: 전체 테스트 통과.** `test_flag_off_is_v21`도 다시 통과해야 한다.
- [ ] **Step 6: 커밋** `commander: opp_aoe`

### Task 5: 집중 공격 (`w_focus`)

**Files:** Modify: `train/search/beam.py` (`_snapshot`, `_apply_attack`), `src/Commander.cs` (`Snapshot`, `ApplyAttack`). Test: `train/tests/test_focus.py`, `test_cs_parity.py`

**Interfaces:** Produces: `focus_phi(h: float, w_focus: float, K: float, W: float) -> float` / C# `FocusPhi`. Produces: 스냅샷 배열 `best_team_e[j]` = 표적 j에 대한 AI 유닛 전체의 (유닛, 스킬) 중 최고 기대 피해. 사거리는 따지지 않는다.

```
Φ(h) = w_focus × (K + W) × max(0, 1 − h/4)²,   h = 예상 남은 HP / best_team_e[j]
gain += alive_before × (Φ(h_후) − Φ(h_전))
```

광역 공격은 맞은 표적마다 더한다. `best_team_e[j] <= 0`이면 0이다. 처치 확률 p가 있으면 `h_후`는 예상 HP `opp_hp`(이미 확률이 반영된 값)를 쓴다.

- [ ] **Step 1: 실패하는 테스트**

```python
def test_phi_values():                # w_focus=0.2, K=10, W=0 → 계수 2
    assert focus_phi(3, .2, 10, 0) - focus_phi(4, .2, 10, 0) == pytest.approx(0.125)
    assert focus_phi(.5, .2, 10, 0) - focus_phi(1.5, .2, 10, 0) == pytest.approx(0.75)
    assert focus_phi(9, .2, 10, 0) == 0.0
def test_prefers_wounded_target():    # 같은 병종 2기, HP 100%와 50%, 같은 피해, 둘 다 이번에 못 죽임 → 50% 쪽
def test_zero_damage_target():        # 피해 0인 표적: 가산점 0, 유한한 값
def test_scale_invariant():           # HP·공격·방어·명중·회피 × 3.9 (원래 값은 10의 배수) → 첫 chunk 동일, 점수 차 ≤ 1e-3, 세 기능 모두 켬
```

- [ ] **Step 2: 실패 확인 → Step 3: Python → Step 4: C#과 비교 시나리오 20개 → Step 5: 전체 테스트 통과.**
- [ ] **Step 6: 커밋** `commander: w_focus`

### Task 6: 기능별 900판 비교

**Files:** Create: `train/rl/ab_eval.py`, `handoff/2026-12-23-commander-ab.md`. Modify: `rl_weights.xml`. Test: `train/tests/test_ab_eval.py`

**Interfaces:** Produces: `run_ab(a: TurnWeights, b: TurnWeights, games: int = 900, seed: int = 0, workers: int = 8) -> dict` (키 `wins`, `total`, `rate`, `ci_low`, `ci_high`). `a`가 AI 쪽과 플레이어 쪽을 같은 시드로 한 번씩 맡는다. 무승부는 0.5승. 신뢰구간은 `rl/stage2_eval.py`의 `wilson_ci`.

- [ ] **Step 1: 테스트.** `test_same_weights_is_even`: 같은 가중치로 40판 → `rate == 0.5`. `test_total`: `games=40` → `total == 40`.
- [ ] **Step 2: 구현, 통과 확인.**
- [ ] **Step 3: 순서대로 비교한다.** 신경망은 끈다. 각 단계의 B는 직전까지 통과한 설정이다.

| 단계 | A에서 바꾸는 것 | 켜는 조건 |
|---|---|---|
| 1 | `status_model=1` | `ci_low ≥ 0.5` (900판이면 승률 약 53.3% 이상) |
| 2 | `opp_aoe=1` | 같음 |
| 3 | `w_focus` 0.1, 0.2, 0.3 | 같음. 여럿이면 승률이 가장 높은 값. 고른 값은 새 시드(`seed=100000`)로 900판을 다시 이겨야 한다 |

- [ ] **Step 4: 통과한 값만 `rl_weights.xml`에 적고, 모든 결과(실패 포함)를 handoff 문서에 표로 남긴다.**
- [ ] **Step 5: 계산 시간.** `run_ab` 중 `plan_beam` 시간의 V2.1 대비 배율을 문서에 적는다. 2배를 넘으면 배포 전에 보고한다.
- [ ] **Step 6: 커밋** `commander: a/b results`

### Task 7: 비율 입력과 새 스키마

**Files:** Modify: `train/rl/features.py` (`_fill_static_unit_row`, `extract_plan_batch`), `train/configs/schema_spec.json`, `src/Commander.cs` (`FillBaseFeatures`, `EvalV`), `src/CommanderNet.cs`(기대 해시). Test: `train/tests/test_ratio_features.py`, `test_export_roundtrip.py`, `test_cs_parity.py`

**Interfaces:** Produces: `opponent_means(units: Sequence[UnitState], side: int) -> tuple[float, float, float, float]` = 적 턴 시작 시 살아 있는 상대의 평균 (공격, 최대 HP, 회피, 명중). 계획 중 고정.

| 번호 | 새 이름 | 계산 (0~3으로 자름) |
|---|---|---|
| 9 | `hp_vs_atk` | HP / (상대 공격 × 5) |
| 11 | `atk_vs_hp` | 공격 / 상대 최대HP × 4 |
| 12 | `def_vs_atk` | 방어 / 상대 공격 × 2 |
| 13 | `hit_vs_evade` | 명중 / 상대 회피 |
| 14 | `evade_vs_hit` | 회피 / 상대 명중 |

분모가 0이거나 상대가 없으면 그 입력은 0이다.

- [ ] **Step 1: 실패하는 테스트**

```python
def test_ratio_features_scale_invariant():  # 모든 스탯 × 3.9 → 42개 입력 전체의 최대 차 ≤ 0.001
def test_no_opponents_is_finite():          # 상대 0명 → 다섯 입력이 0, 전체가 유한
def test_us30_ranges():                     # CLASS_BASE 4병종 대 4병종 → 9번 0.51~0.87, 11번 0.98~1.42, 12번 0.51~0.87, 13번 0.72~1.20, 14번 0.75~1.23 (오차 0.01)
def test_old_net_rejected():                # 해시 0x2B09DAF7 파일을 읽으면 스키마 오류
```

- [ ] **Step 2: 실패 확인 → Step 3: 구현.** `canonical_string`에서 이름 5개를 바꾸고 해시는 `fnv1a_32`로 다시 계산해 JSON과 C#에 같은 값을 적는다.
- [ ] **Step 4:** C#과 Python의 입력 차 ≤ 1e-3, 전체 테스트와 `build.sh` 통과. **Step 5: 커밋** `commander: ratio features, new schema`

### Task 8: 재학습과 배포 묶음

**Files:** Create: `commander_v2.2_deploy.zip`(git에 넣지 않음), `handoff/2026-12-23-commander-v2.2.md`

- [ ] **Step 1:** `python -m rl.stage0_supervised --smoke` 통과 후, 기존 `train_default.yaml` 판 수로 stage0 → stage1을 실행한다. Task 6에서 정한 가중치를 설정에 넣는다.
- [ ] **Step 2:** `net_enabled=1` 대 `0`을 `run_ab`로 900판 비교한다. `ci_low > 0.5`일 때만 신경망을 넣고 `net_enabled=1`로 한다. 아니면 신경망 없이 배포한다.
- [ ] **Step 3:** V2.1과 같은 구조로 묶는다: `commander.dll`, `rl_weights.xml`, (통과 시) `commander_net.bytes`, 브리지, dnSpy 스니펫, `SHA256SUMS.txt`, `BUILD_INFO.txt`(커밋과 스키마). **테이블 XML은 넣지 않는다.** 테이블의 기준은 사용자 PC다.
- [ ] **Step 4:** handoff 문서에 비교 결과와 사용자 PC 확인 항목을 적고 커밋한다.

사용자 PC 확인 항목:
1. `Assembly-CSharp.dll`을 복구하고 `CommanderBridge.cs`와 훅 2개를 dnSpy로 적용한 뒤 APK를 다시 만든다.
2. `hard_missions`에 시험할 임무 id를 넣는다. 비어 있으면 Commander가 꺼진다.
3. `[Commander]` 로그에 예외가 없고, 적 턴 계산이 150 ms 안에 끝난다. 넘으면 `chunks_per_unit`을 6 → 4로 줄이고, 그래도 넘으면 `budget_ms`를 250으로 올린다.
4. `parity_log=1`로 1~2판 진행해 `commander_parity.jsonl`을 보내고 `0`으로 되돌린다.
