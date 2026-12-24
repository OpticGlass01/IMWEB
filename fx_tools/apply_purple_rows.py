# Row-level edit for the purple laser / knockback kit (2026-10-06).
#   ability_tbl: add 7012 (purple laser volley) and 7013 (knockback, heavy bolt)
#   suit_tbl   : suit 2004 (model 1184, pilot 라비) extra_ability_id_1 7002 -> 7012, extra_ability_id_2 7003 -> 7013
# Works on any copy (local offline_tables or a fresh device pull). Refuses to touch rows that
# are not in the expected state, so a table changed by another session is reported, not clobbered.
# usage: python apply_purple_rows.py <ability_tbl.xml> <suit_tbl.xml>   (edits in place)
import re, sys

ROWS = {
    "7012": '<data id="7012" name_id="0" tool_tip_id="0" extra_tool_tip_id="0" ability_code="ATTACK_CRITICAL" ultimate_type="SUIT" value_1="150" value_2="0" value_3="0" buff_id="0" require_mp="20" require_cp="0" target_type="ENEMY" active_type="ALL" range_type="CROSS" distance_start="2" distance_end="4" apply_range_id="1" cooltime="2" icon_path="laser_hp_boom_attack" effect_start="" effect_ready="" effect_action="" effect_projectile="purple_laser" effect_hit="purple_laser_hit" effect_1="" effect_2="" condition_ai_name="" condition_ai_value="0" target_ai_name="" />',
    # value_2 = knockback distance in tiles (CEBattleUnit.EPDFKDLOHFG -> OKINIJMKDLE)
    "7013": '<data id="7013" name_id="0" tool_tip_id="0" extra_tool_tip_id="0" ability_code="ATTACK_KNOCKBACK" ultimate_type="SUIT" value_1="150" value_2="2" value_3="0" buff_id="0" require_mp="20" require_cp="0" target_type="ENEMY" active_type="ALL" range_type="CROSS" distance_start="2" distance_end="4" apply_range_id="1" cooltime="3" icon_path="pixie_laby_ultimate_b" effect_start="" effect_ready="" effect_action="" effect_projectile="purple_laser_heavy" effect_hit="knockback_hit" effect_1="" effect_2="" condition_ai_name="" condition_ai_value="0" target_ai_name="" />',
}
SUIT = "2004"
SLOTS = {"extra_ability_id_1": ("7002", "7012"), "extra_ability_id_2": ("7003", "7013")}


def load(p):
    b = open(p, "rb").read()
    nl = "\r\n" if b"\r\n" in b else "\n"
    return b.decode("utf-8"), nl


def save(p, s):
    open(p, "wb").write(s.encode("utf-8"))


def ability(p):
    s, nl = load(p)
    changed = False
    for rid, row in ROWS.items():
        m = re.search(r'<data id="%s"[^>]*/>' % rid, s)
        if m:
            if m.group(0) == row:
                print("ability %s already present" % rid)
                continue
            sys.exit("ABORT: ability %s exists with different content:\n  %s" % (rid, m.group(0)))
        i = s.rfind("</ability_tbl>")
        if i < 0:
            sys.exit("ABORT: no </ability_tbl> in " + p)
        s = s[:i] + "  " + row + nl + s[i:]
        changed = True
        print("ability %s added" % rid)
    if changed:
        save(p, s)


def suit(p):
    s, nl = load(p)
    m = re.search(r'<data id="%s"[^>]*/>' % SUIT, s)
    if not m:
        sys.exit("ABORT: suit %s not found in %s" % (SUIT, p))
    row = m.group(0)
    new = row
    for attr, (old, want) in SLOTS.items():
        cur = re.search(r'%s="(\d*)"' % attr, row)
        if cur is None:
            sys.exit("ABORT: suit %s has no %s" % (SUIT, attr))
        if cur.group(1) == want:
            print("suit %s %s already %s" % (SUIT, attr, want))
            continue
        if cur.group(1) != old:
            sys.exit("ABORT: suit %s %s is %s (expected %s) - changed elsewhere" % (SUIT, attr, cur.group(1), old))
        new = new.replace('%s="%s"' % (attr, old), '%s="%s"' % (attr, want))
        print("suit %s %s %s -> %s" % (SUIT, attr, old, want))
    if new != row:
        save(p, s.replace(row, new))


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    ability(sys.argv[1])
    suit(sys.argv[2])
