# 나무위키 US Lv30 수치 → 오프라인 테이블 6종. 항상 <src> 백업본에서 다시 만들므로 재실행 안전.
# 사용: python apply_to_tables.py <src> <out>
#   <src>가 offline_tables/_pending/<백업>/src이면 offline_tables에 손으로 고친 행이 있는지 먼저 검사하고, 있으면 멈춘다.
import json, re, sys, pathlib, tempfile
import xml.etree.ElementTree as ET
J = pathlib.Path(__file__).parent/"json"
TABLES = ("shared_tbl.xml","suit_tbl.xml","ability_tbl.xml","buff_battle_tbl.xml","enemy_tbl.xml","player_state.xml")
VERIFIED_SUPPORT = False  # True면 플레이어의 회복·아군 버프 스킬(7841, 7842)을 연결한다. 기기에서 확인한 뒤 켠다. 적의 80041은 항상 연결한다.
LEVEL, GROWTH, LEVEL_EXP = 30, 0.1, 43500  # LEVEL_EXP: suit_growth_tbl의 Lv30 us_exp
# 엔진: 스탯 = 테이블 값 × (1 + GROWTH × (Lv − 1))
SCALE = 1 + GROWTH*(LEVEL-1)
MUL = {"생명":"max_hp","공격":"attack","방어":"defense","명중":"hit","회피":"evade"}
PCT = {"치명확률":"critical_chance","치명피해":"critical_power","반격":"counter","기절저항":"resist_stun","빙결저항":"resist_freezing","침묵저항":"resist_silence","부식저항":"resist_acid"}
RESIST = {k: 0.1 for k in ("resist_stun","resist_freezing","resist_silence","resist_acid")}
_M = lambda *v: dict(zip(("max_hp","attack","defense","hit","evade","move_range","critical_chance","critical_power","counter"), v))
MEDIAN = {  # US Lv30 병종 중앙값의 Lv1 환산
 "ASSAULT": _M(74851,16181,7433,11332,10325,5,0.090,1.39,0.367),
 "BOMBARD": _M(51779,18052,6730,8441,13261,3,0.121,1.32,0.261),
 "SNIPE":   _M(43985,20303,4385,13942,8726,3,0.059,1.39,0.262),
 "SUPPORT": _M(58294,14028,5131,12736,14338,4,0.089,1.42,0.309),
}
SHARED = {**{k+"_GROWTH_RATE": GROWTH for k in ("MAX_HP","ATTACK","DEFENSE","HIT","EVADE")}, "MAX_MP_GROWTH_RATE": 0, "MAX_STATUS_HIT": 99999, "MAX_STATUS_EVADE": 99999}
SUIT = {  # suit_tbl id: (원본 기체, class_type, 어빌리티)
 2006: ("마가타","ASSAULT",(12040,12041,12042)), 2005: ("타이쉐이","BOMBARD",(4240,4241,4242)),
 2007: ("메카 슬레이어","ASSAULT",(12240,12241,12242)), 907281: ("엠마","SUPPORT",(7840,7841,7842)), 2004: ("쿠사나기","SNIPE",(11840,11841,11842)),
}
UNMAPPED = {  # id: (병종, 어빌리티)
 2001: ("ASSAULT",(2030,)), 2002: ("ASSAULT",(2040,)), 2003: ("ASSAULT",(7080,)), 2010: ("ASSAULT",(90010,)),
 2008: ("SNIPE",(2020,2021,2022)), 2009: ("SNIPE",(3160,3161,3162)),
}
PENDING = {  # m1·m4·m5: 번들이 게이트를 통과한 뒤 손으로 넣는다. id: (모체 행, 병종, 모델, uid, 어빌리티)
 2011: (2003,"ASSAULT",439,11,(7080,)), 2012: (2005,"BOMBARD",1156,12,(80020,11561,11562)), 2013: (907281,"SUPPORT",1026,13,(80040,7841,7842)),
}
SLOTS = ("basic_ability_id","extra_ability_id_1","extra_ability_id_2")
SUPPORT_ABIL = {7841, 7842, 80041}
# 사거리 규칙(합성): 병종 → (일반공격, 스킬). 일반공격 = id 끝자리 0
_R = lambda t, s, e, a, target="ENEMY": dict(target_type=target, range_type=t, distance_start=s, distance_end=e, apply_range_id=a)
RANGE = {"ASSAULT": (_R("CROSS",1,1,1), _R("CROSS",1,2,1)), "BOMBARD": (_R("ROUND",2,4,3), _R("ROUND",2,4,4)),
         "SNIPE": (_R("CROSS",1,5,1),)*2, "SUPPORT": (_R("CROSS",1,3,1),)*2}
RANGE_BY_ID = {80012: _R("CROSS_BLOCK",1,3,1), 80013: _R("ROUND",2,3,1)}  # 도약의 시작 거리 2: 1이면 자기가 대상 옆 마지막 빈칸을 막아 전투가 멈출 수 있다
# ULTIMATE = 투사체 종류와 상관없이 아군 스킬을 지원으로 처리(Unit.cs:1178). SUIT이면 아군이 1 피해를 받는다
ALLY_RANGE = {**_R("ROUND",0,2,5,"ALLY"), "ultimate_type": "ULTIMATE"}
# 새 id: (병종, 복제할 행, code, v1, v2, v3, MP, 재사용, buff_id). 이펙트·아이콘은 복제한 행 그대로.
ABIL = {
 12040: ("ASSAULT",7008,"ATTACK_ACID_BOOM",1.10,0.40,0,0,0,0), 12041: ("ASSAULT",7002,"ATTACK",2.10,0,0,30,2,501), 12042: ("ASSAULT",7003,"ATTACK",1.75,0,0,40,3,0),
 4240: ("BOMBARD",7010,"ATTACK_WEAK",1.10,0.50,0.40,0,0,0), 4241: ("BOMBARD",7002,"ATTACK_CRITICAL",1.35,0,0,35,3,0), 4242: ("BOMBARD",7011,"ATTACK_SHOWER_NORMAL",1.60,0,0,30,3,0),
 12240: ("ASSAULT",7008,"ATTACK_STUN_BOOM",1.10,0.40,0,0,0,0), 12241: ("ASSAULT",7002,"ATTACK",2.10,0,0,30,2,502), 12242: ("ASSAULT",7003,"ATTACK_STUN_BOOM",1.80,0.55,0,30,3,0),
 7840: ("SUPPORT",7001,"ATTACK_SILENCE_BOOM",1.10,0.50,0,0,0,0), 7841: ("SUPPORT",7001,"HEALING",2.00,0,0,25,3,0), 7842: ("SUPPORT",7001,"INJECTION_BUFF",0,0,0,30,3,503),
 11840: ("SNIPE",7009,"ATTACK_WEAK",1.10,0.50,0.40,0,0,0), 11841: ("SNIPE",7012,"ATTACK_STUN_BOOM",1.60,0.55,0,30,3,0), 11842: ("SNIPE",7013,"ATTACK_DISPEL",2.20,0,0,40,4,0),
 2030: ("ASSAULT",7007,"ATTACK",1.10,0,0,0,0,0), 2040: ("ASSAULT",7005,"ATTACK",1.10,0,0,0,0,0), 7080: ("ASSAULT",7006,"ATTACK",1.10,0,0,0,0,0), 90010: ("ASSAULT",7006,"ATTACK",1.10,0,0,0,0,0),
 2020: ("SNIPE",7001,"ATTACK",1.10,0,0,0,0,0), 3160: ("SNIPE",7009,"ATTACK",1.10,0,0,0,0,0),  # 7008의 투사체는 근접용이라 2020은 7001을 복제
 # 추가 스킬 = US 등급 공격 스킬의 병종 중앙값(배율, MP, 재사용). 저격 스킬2의 오버히트는 대상을 알 수 없어 뺐다
 2021: ("SNIPE",7012,"ATTACK",1.60,0,0,30,3,0), 2022: ("SNIPE",7013,"ATTACK",2.20,0,0,40,4,0),
 3161: ("SNIPE",7012,"ATTACK",1.60,0,0,30,3,0), 3162: ("SNIPE",7013,"ATTACK",2.20,0,0,40,4,0),
 11561: ("BOMBARD",7002,"ATTACK",1.85,0,0,35,3,0), 11562: ("BOMBARD",7011,"ATTACK_SHOWER_NORMAL",1.85,0,0,30,3,0),  # m4
 80010: ("ASSAULT",7008,"ATTACK",1.10,0,0,0,0,0), 80011: ("ASSAULT",7008,"ATTACK_KNOCKBACK",1.75,5,0,30,3,504),
 # value_2 = 밀어내는 칸 수. 돌진·도약은 엔진 수정(dash_leap_push)이 있어야 밀고, 0이면 밀지 않는다. 그 수정은 대상 버프를 두 번 굴리므로 buff_id는 0
 80012: ("ASSAULT",7008,"ATTACK_DASH",1.75,5,0,25,2,0), 80013: ("ASSAULT",7008,"ATTACK_LEAP",1.75,5,0,30,4,0),
 80020: ("BOMBARD",7010,"ATTACK",1.10,0,0,0,0,0), 80021: ("BOMBARD",7010,"ATTACK",1.65,0,0,30,3,506),
 80030: ("SNIPE",7009,"ATTACK",1.10,0,0,0,0,0), 80031: ("SNIPE",7009,"ATTACK",1.60,0,0,30,3,505),
 80040: ("SUPPORT",7001,"ATTACK",1.10,0,0,0,0,0), 80041: ("SUPPORT",7001,"INJECTION_BUFF",0,0,0,30,3,507),
}
NEW_ABILITY_IDS = tuple(ABIL)
BUFF = {  # id: (code, target, value_1, keeptime). SIELENCE는 엔진의 철자. 506의 0.08은 시뮬레이터 값(원본 수치 없음)
 501: ("DAMAGE_REDUCE","SELF",0.5,2), 502: ("DEFENSE_RATE_UP","SELF",0.5,2), 503: ("CRITICAL_CHANCE_UP","ALLY_ALL",0.28,2),
 504: ("STUN","TARGET",0,1), 505: ("SIELENCE","TARGET",0,2), 506: ("ACID","TARGET",0.08,3), 507: ("DAMAGE_REDUCE","ALLY_ALL",0.3,2),
}
RATE = {"COMMON": (0.60,0.72), "ELITE": (0.95,0.92)}  # 등급 → (생명, 공격) 배율
RATE_1001 = {"COMMON": (0.80,0.90), "ELITE": (0.95,0.95)}  # 미션 1001(적 12기)의 배율 = commander 학습의 _AI_MULT
TWIN = 100  # 미션 1001의 적 id = 아래 id + 100 (80252~80259). 생명·공격만 다르다
ENEMY = {  # id: (병종, 등급, 모델, 일반공격, 스킬1, 스킬2)
 80152: ("ASSAULT","ELITE",785,80010,80011,80013), 80153: ("ASSAULT","COMMON",786,80010,80011,80012),
 80154: ("BOMBARD","ELITE",424,80020,80021,0), 80155: ("BOMBARD","COMMON",424,80020,80021,0),
 80156: ("SNIPE","ELITE",1184,80030,80031,0), 80157: ("SNIPE","COMMON",1184,80030,80031,0),
 80158: ("SUPPORT","ELITE",784,80040,80041,0), 80159: ("SUPPORT","COMMON",784,80040,80041,0),
}

def put(row, kv):
    for k, v in kv.items():
        v = f"{v:g}" if isinstance(v, float) else str(v)
        row, n = re.subn(rf'(\s{k}=")[^"]*"', lambda m: m[1]+v+'"', row)
        if not n: row = row.replace(" unit_scale=", f' {k}="{v}" unit_scale=')
        assert f' {k}="{v}"' in row, k
    return row
def find(t, i): return re.search(rf'[ \t]*<data id="{i}"[^>]*/>', t)[0]
def edit(t, i, kv): old = find(t, i); return t.replace(old, put(old, kv))
def clone(t, src, i, kv): return put(find(t, src).replace(f'id="{src}"', f'id="{i}"', 1), kv)
def append(t, root, new):
    nl = "\r\n" if "\r\n" in t else "\n"
    t = t.replace(f"<{root} />", f"<{root}>{nl}</{root}>")
    assert t.count(f"</{root}>") == 1, root
    return t.replace(f"</{root}>", nl.join(new) + nl + f"</{root}>")

def dataset(name):
    stat = json.loads((J/"능력치.json").read_text("utf-8"))["능력치"]
    r = next(a for a in stat if a["문서"].split("(")[0] == name and a["랭크"] == "US")
    assert r["레벨"] == LEVEL, name
    return {"max_mp": r["마나"], "move_range": r["이동"], **{v: round(r[k]/SCALE) for k, v in MUL.items()}, **{v: round(r[k]/100, 4) for k, v in PCT.items()}}

def hp_attack(cls, rate): return {k: round(MEDIAN[cls][k]*SCALE*r) for k, r in zip(("max_hp","attack"), rate)}

def build(src, out, support=None):
    support = VERIFIED_SUPPORT if support is None else support
    link = lambda i: 0 if i in SUPPORT_ABIL - {80041} and not support else i
    t = {f: (pathlib.Path(src)/f).read_bytes().decode("utf-8") for f in TABLES}
    for k, v in SHARED.items(): t["shared_tbl.xml"] = edit(t["shared_tbl.xml"], k, {"value": v})
    s = t["suit_tbl.xml"]
    for i, (name, cls, ab) in SUIT.items():
        s = edit(s, i, {"rank": "US", "class_type": cls, **dataset(name), **dict(zip(SLOTS, map(link, ab)))})
    for i, (cls, ab) in UNMAPPED.items(): s = edit(s, i, {"rank": "US", "class_type": cls, "max_mp": 100, **MEDIAN[cls], **RESIST, **dict(zip(SLOTS, ab))})
    t["suit_tbl.xml"] = s
    a, new = t["ability_tbl.xml"], []
    for i, (cls, row, code, v1, v2, v3, mp, cd, buff) in ABIL.items():
        rng = ALLY_RANGE if i in SUPPORT_ABIL else RANGE_BY_ID.get(i) or RANGE[cls][i % 10 != 0]
        new.append(clone(a, row, i, dict(ability_code=code, value_1=v1, value_2=v2, value_3=v3, require_mp=mp, cooltime=cd, buff_id=buff, **rng)))
    t["ability_tbl.xml"] = append(a, "ability_tbl", new)
    t["buff_battle_tbl.xml"] = append(t["buff_battle_tbl.xml"], "buff_battle_tbl", [
        f'  <data id="{i}" buff_code="{c}" target="{g}" value_1="{v:g}" value_2="0" buff_link="0" value_type="FLOAT" keeptime="{n}" icon_path="" buff_effect="784_bullet_attack_hit" buff_text_id="0" tool_tip_id="0" extra_icon_path="" />'
        for i, (c, g, v, n) in BUFF.items()])
    e, new = t["enemy_tbl.xml"], []
    for i, (cls, grade, model, basic, extra, extra2) in ENEMY.items():
        # 엔진은 적을 enemy_lv와 상관없이 1레벨로 읽는다(Unit.cs:906) → 표에 Lv30 값을 넣는다
        m = {k: round(v*SCALE) if k in MUL.values() else v for k, v in MEDIAN[cls].items()}
        kv = {**m, **RESIST, **hp_attack(cls, RATE[grade]), "max_mp": 100, "enemy_lv": LEVEL,
              "class_type": cls, "enemy_type": grade, "suit_model_id": model, "basic_ability_id": basic, "extra_ability_id_1": link(extra), "extra_ability_id_2": extra2}
        if f'id="{i}"' in e: e = edit(e, i, kv)
        else: new.append(clone(e, 80153, i, kv))
    e = append(e, "enemy_tbl", new)
    t["enemy_tbl.xml"] = append(e, "enemy_tbl", [clone(e, i, i+TWIN, hp_attack(cls, RATE_1001[grade])) for i, (cls, grade, *_) in ENEMY.items()])
    t["player_state.xml"], n = re.subn(r'(<suit uid="\d+"[^>]*? level=")\d+" exp="\d+"', rf'\g<1>{LEVEL}" exp="{LEVEL_EXP}"', t["player_state.xml"])
    assert n, "player suits"
    out = pathlib.Path(out); out.mkdir(parents=True, exist_ok=True)
    for f, x in t.items(): (out/f).write_bytes(x.encode("utf-8"))

def pending_rows(out, support=None):
    """생성된 표의 모체 행을 복사해 m1·m4·m5의 suit_tbl 줄과 player_state 줄을 만든다."""
    support = VERIFIED_SUPPORT if support is None else support
    s = (pathlib.Path(out)/"suit_tbl.xml").read_text("utf-8")
    rows = [clone(s, src, i, {"model_id": model, "rank": "US", "class_type": cls, "max_mp": 100, **MEDIAN[cls], **RESIST, **{k: 0 if a in SUPPORT_ABIL and not support else a for k, a in zip(SLOTS, ab)}}).strip()
            for i, (src, cls, model, _, ab) in PENDING.items()]
    return rows + [f'<suit uid="{uid}" suit_id="{i}" level="{LEVEL}" exp="{LEVEL_EXP}" pixie_uid="0" />' for i, (_, _, _, uid, _) in PENDING.items()]

def _rows(folder, f):
    d = {}
    for x in list(ET.parse(pathlib.Path(folder)/f).getroot().iter())[1:]:
        i = x.get("id") or x.get("uid") or ""
        d[i if x.tag == "data" else x.tag + i] = x.attrib
    return d
def check_unchanged(live, src):
    """live의 행이 src, 백업(src의 부모), 생성 결과 중 어느 것과도 다르면 손으로 고친 행이다."""
    src, bad = pathlib.Path(src), []
    with tempfile.TemporaryDirectory() as tmp:
        tmp = pathlib.Path(tmp); build(src, tmp/"off", False); build(src, tmp/"on", True)
        for f in TABLES:
            known = [_rows(d, f) for d in (src, src.parent, tmp/"off", tmp/"on") if (d/f).exists()]
            now = _rows(live, f)
            bad += [f"{f[:-4]}:{i}" for i in now if all(k.get(i) != now[i] for k in known)]
            bad += [f"{f[:-4]}:{i}" for i in known[0] if i not in now]
    return bad

if __name__ == "__main__":
    src, out = map(pathlib.Path, sys.argv[1:3])
    src = src.resolve()
    if src.parents[1].name == "_pending":
        bad = check_unchanged(src.parents[2], src)
        if bad: sys.exit("손으로 고친 행이 있어 멈춤: " + ", ".join(bad))
    build(src, out); print("wrote", *TABLES)
    print("m1·m4·m5 번들이 게이트를 통과한 뒤 넣을 줄:", *pending_rows(out), sep="\n")
