"""Black-box acceptance tests for Phase 1 offline VFX XML tables."""
from __future__ import annotations

import xml.etree.ElementTree as ET
from pathlib import Path

GAME_DIR = Path(__file__).resolve().parents[1]
TABLES_DIR = GAME_DIR / "offline_tables"
ABILITY_TBL = TABLES_DIR / "ability_tbl.xml"
BUFF_BATTLE_TBL = TABLES_DIR / "buff_battle_tbl.xml"

RETAINED_32_PREFABS = frozenset({
    "hp_script_healing_hit",
    "hand_attack",
    "hand_charge",
    "laser_beam",
    "laser_beam_orange",
    "laser_beam_purple",
    "laser_beam_red",
    "missile_02",
    "big_spike_hit_orange",
    "big_x_burst_orange",
    "big_fire_explosion",
    "knockback_hit",
    "purple_laser",
    "purple_laser_heavy",
    "purple_laser_hit",
    "arc_laser",
    "306_melee_attack_action",
    "204_melee_attack_action",
    "708_melee_attack_action",
    "424_missile_attack_action",
    "424_missile_attack_hit",
    "784_bullet_attack_action",
    "784_bullet_attack_projectile",
    "784_bullet_attack_hit",
    "1184_beam_attack_action",
    "1184_beam_attack_action_orange",
    "1184_beam_attack_action_purple",
    "1184_beam_attack_action_red",
    "1184_beam_attack_hit_orange",
    "1184_beam_attack_hit_purple",
    "hit_blue_beam_sparkle",
    "hit_red_laser_sparkle",
})
SYNTHETIC_EFFECTS = frozenset({"offline_melee", "offline_shockwave"})
ALLOWED_EFFECTS = RETAINED_32_PREFABS | SYNTHETIC_EFFECTS

PRUNED_16_PREFABS = frozenset({
    "1184_beam_attack_hit",
    "1184_beam_attack_hit_red",
    "424_missile_attack_hit_alt",
    "death_suit",
    "death_suit_boss",
    "booster_ally",
    "booster_enemy",
    "dash_ally_booster",
    "dash_ally_sonic_boom",
    "dash_enemy_booster",
    "dash_enemy_sonic_boom",
    "mp_apply",
    "mp_drop",
    "level_up",
    "battle_check_off",
    "battle_check_on",
})

EFFECT_COLUMNS = (
    "effect_start",
    "effect_ready",
    "effect_action",
    "effect_projectile",
    "effect_hit",
    "effect_1",
    "effect_2",
)


def _load_rows(path: Path) -> tuple[ET.Element, dict[str, dict[str, str]]]:
    raw = path.read_bytes()
    text = raw.decode("utf-8")
    root = ET.fromstring(text)
    rows = {el.attrib["id"]: dict(el.attrib) for el in root.findall("data")}
    return root, rows


def test_ability_tbl_well_formed_utf8():
    assert ABILITY_TBL.is_file()
    raw = ABILITY_TBL.read_bytes()
    text = raw.decode("utf-8")
    assert 'encoding="utf-8"' in text.splitlines()[0].lower()
    root = ET.fromstring(text)
    assert root.tag == "ability_tbl"
    assert len(root.findall("data")) >= 48
    assert "offline_hand_attack" not in text


def test_melee_rows_7003_12042_12242_use_big_fire_explosion():
    _, rows = _load_rows(ABILITY_TBL)
    for row_id in ("7003", "12042", "12242"):
        row = rows[row_id]
        assert row["effect_action"] == ""
        assert row["effect_projectile"] == "offline_melee"
        assert row["effect_hit"] == "big_fire_explosion"


def test_ally_healing_and_buff_rows_rewired_off_784_bullet():
    _, rows = _load_rows(ABILITY_TBL)
    expected_hits = {
        "7841": ("HEALING", "hp_script_healing_hit"),
        "7842": ("INJECTION_BUFF", "hp_script_healing_hit"),
        "80041": ("INJECTION_BUFF", "hp_script_healing_hit"),
    }
    for row_id, (code, hit_fx) in expected_hits.items():
        row = rows[row_id]
        assert row["ability_code"] == code
        assert row["ultimate_type"] == "ULTIMATE"
        assert row["target_type"] == "ALLY"
        for col in EFFECT_COLUMNS:
            assert not row[col].startswith("784_bullet_attack_"), f"{row_id}.{col}={row[col]!r}"
        assert row["effect_action"] == ""
        assert row["effect_projectile"] == "offline_shockwave"
        assert row["effect_hit"] == hit_fx


def test_dead_flame_hand_prefabs_exclusive_to_shower_ultimates():
    _, rows = _load_rows(ABILITY_TBL)
    hand_users = set()
    for row_id, row in rows.items():
        for col in EFFECT_COLUMNS:
            if row.get(col, "").strip() in ("hand_charge", "hand_attack"):
                hand_users.add(row_id)
    assert hand_users == {"7011", "4242", "11562"}, f"unexpected hand_* users: {sorted(hand_users)}"
    for row_id in ("7011", "4242", "11562"):
        row = rows[row_id]
        assert row["effect_projectile"] == "hand_charge"
        assert row["effect_hit"] == "hand_attack"


def test_all_ability_effects_resolve_to_retained_or_synthetic_set():
    assert len(RETAINED_32_PREFABS) == 32
    assert len(PRUNED_16_PREFABS) == 16
    assert RETAINED_32_PREFABS.isdisjoint(PRUNED_16_PREFABS)

    _, rows = _load_rows(ABILITY_TBL)
    unresolved = []
    for row_id, row in rows.items():
        for col in ("effect_action", "effect_projectile", "effect_hit"):
            val = row.get(col, "").strip()
            if val and val not in ALLOWED_EFFECTS:
                unresolved.append((row_id, col, val))
        # Empty/unused auxiliary effect slots should also never point at pruned/broken names.
        for col in ("effect_start", "effect_ready", "effect_1", "effect_2"):
            val = row.get(col, "").strip()
            if val and val not in ALLOWED_EFFECTS:
                unresolved.append((row_id, col, val))
    assert unresolved == []


def test_buff_battle_tbl_untouched_baseline():
    assert BUFF_BATTLE_TBL.is_file()
    root, rows = _load_rows(BUFF_BATTLE_TBL)
    assert root.tag == "buff_battle_tbl"
    assert set(rows.keys()) == {"501", "502", "503", "504", "505", "506", "507"}
    for row_id, row in rows.items():
        assert row["buff_effect"] == "784_bullet_attack_hit", f"row {row_id} unexpectedly modified"
