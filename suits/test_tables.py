# 실행: MOE_SRC=<원본 테이블 6종 폴더> python -m unittest test_tables -v
import os, pathlib, re, shutil, tempfile, unittest
import xml.etree.ElementTree as ET
import apply_to_tables as G

SRC = pathlib.Path(os.environ.get("MOE_SRC") or pathlib.Path(__file__).parent/"tables"/"src")
TMP = pathlib.Path(tempfile.mkdtemp()); OUT = TMP/"out"

def setUpModule(): G.build(SRC, OUT)
def tearDownModule(): shutil.rmtree(TMP)

def table(out, name, key="id"): return {e.get(key): e.attrib for e in ET.parse(out/f"{name}.xml").getroot().iter("data")}
def shared(o): return {k: v["value"] for k, v in table(o, "shared_tbl").items()}
def suits(o): return table(o, "suit_tbl")
def abilities(o): return table(o, "ability_tbl")
def buffs(o): return table(o, "buff_battle_tbl")
def enemies(o): return table(o, "enemy_tbl")
def player_suits(o): return [e.attrib for e in ET.parse(o/"player_state.xml").getroot().iter("suit") if e.get("uid")]

LV30 = {  # id: (병종, 생명, 공격, 방어, 명중, 회피)
  "2006": ("ASSAULT", 306816, 59194, 29620, 42888, 37537),
  "2005": ("BOMBARD", 203942, 72122, 26247, 34191, 53215),
  "2007": ("ASSAULT", 291349, 61300, 28848, 43020, 40946),
  "907281": ("SUPPORT", 222307, 55430, 19531, 49475, 59814),
  "2004": ("SNIPE", 180480, 79181, 17394, 54646, 31968)}
ENEMY = {"80152": ("ASSAULT","ELITE","785","277323","58057"), "80153": ("ASSAULT","COMMON","786","175151","45436"),
  "80154": ("BOMBARD","ELITE","424","191841","64771"), "80155": ("BOMBARD","COMMON","424","121163","50690"),
  "80156": ("SNIPE","ELITE","1184","162964","72847"), "80157": ("SNIPE","COMMON","1184","102925","57011"),
  "80158": ("SUPPORT","ELITE","784","215979","50332"), "80159": ("SUPPORT","COMMON","784","136408","39391"),
  "80252": ("ASSAULT","ELITE","785","277323","59951"), "80253": ("ASSAULT","COMMON","786","233535","56795"),  # 미션 1001용
  "80254": ("BOMBARD","ELITE","424","191841","66883"), "80255": ("BOMBARD","COMMON","424","161550","63363"),
  "80256": ("SNIPE","ELITE","1184","162964","75223"), "80257": ("SNIPE","COMMON","1184","137233","71264"),
  "80258": ("SUPPORT","ELITE","784","215979","51974"), "80259": ("SUPPORT","COMMON","784","181877","49238")}  # 엔진은 적을 1레벨로 읽는다 → Lv30 값
SLOTS = ("basic_ability_id", "extra_ability_id_1", "extra_ability_id_2", "extra_ability_id_3")

class Task1(unittest.TestCase):
    def test_growth(self):
        s = shared(OUT)
        for k in ("MAX_HP", "ATTACK", "DEFENSE", "HIT", "EVADE"): self.assertEqual(float(s[k+"_GROWTH_RATE"]), 0.1)
        self.assertEqual(float(s["MAX_MP_GROWTH_RATE"]), 0)
        self.assertEqual((s["MAX_STATUS_HIT"], s["MAX_STATUS_EVADE"]), ("99999", "99999"))
    def test_lv30_matches_dataset(self):
        for i, (cls, *want) in LV30.items():
            r = suits(OUT)[i]
            self.assertEqual((r["class_type"], r["rank"]), (cls, "US"))
            self.assertEqual([int(int(r[k])*3.9 + 1e-6) for k in ("max_hp","attack","defense","hit","evade")], want)
    def test_ratios(self):  # 비율 스탯은 모두 소수
        for r in [*suits(OUT).values(), *enemies(OUT).values()]:
            for k in ("critical_chance","counter","resist_stun","resist_freezing","resist_silence","resist_acid"):
                self.assertTrue(0 < float(r[k]) < 1, (r["id"], k))
            self.assertTrue(1 < float(r["critical_power"]) < 2)
        m = suits(OUT)["2006"]
        self.assertEqual((m["resist_stun"], m["critical_power"], m["move_range"]), ("0.103", "1.59", "5"))
    def test_unmapped_use_class_median(self):
        for i, cls in {"2001":"ASSAULT","2002":"ASSAULT","2003":"ASSAULT","2008":"SNIPE","2009":"SNIPE","2010":"ASSAULT"}.items():
            r = suits(OUT)[i]
            self.assertEqual((r["class_type"], int(r["max_hp"]), r["resist_stun"]), (cls, G.MEDIAN[cls]["max_hp"], "0.1"))
    def test_unmapped_basic_attack_follows_class_rule(self):  # MP 0, 재사용 0, 110 %, 확정 치명타 없음
        s, a = suits(OUT), abilities(OUT); rule = {"ASSAULT": ("1","1"), "SNIPE": ("1","5")}
        for i in ("2001","2002","2003","2008","2009","2010"):
            r = a[s[i]["basic_ability_id"]]
            self.assertEqual(s[i]["basic_ability_id"], s[i]["model_id"] + "0")
            self.assertEqual([r[k] for k in ("ability_code","value_1","require_mp","cooltime","buff_id","range_type","apply_range_id")], ["ATTACK","1.1","0","0","0","CROSS","1"])
            self.assertEqual((r["distance_start"], r["distance_end"]), rule[s[i]["class_type"]])
    def test_unmapped_skills_are_class_medians(self):  # US 등급 저격 공격 스킬의 중앙값: 160(30/3), 220(40/4)
        s, a = suits(OUT), abilities(OUT)
        for i in ("2008","2009"):
            m = s[i]["model_id"]
            self.assertEqual([s[i][k] for k in SLOTS], [m+"0", m+"1", m+"2", "7004"])
            for n, want in ((1, ["ATTACK","1.6","30","3","0","CROSS","1","5","1"]), (2, ["ATTACK","2.2","40","4","0","CROSS","1","5","1"])):
                self.assertEqual([a[f"{m}{n}"][k] for k in ("ability_code","value_1","require_mp","cooltime","buff_id","range_type","distance_start","distance_end","apply_range_id")], want)
    def test_rerun_is_identical(self):
        G.build(SRC, TMP/"again")
        for f in G.TABLES: self.assertEqual((OUT/f).read_bytes(), (TMP/"again"/f).read_bytes(), f)
    def test_manual_edit_is_reported(self):
        live = TMP/"live"; shutil.copytree(OUT, live)
        self.assertEqual(G.check_unchanged(live, SRC), [])
        p = live/"suit_tbl.xml"; t = p.read_bytes()
        for old, new in ((b'model_id="316"', b'model_id="317"'), (b'max_hp="43985"', b'max_hp="50000"')):  # 생성기가 쓰는 값도 잡는다
            row = re.search(rb'<data id="2009"[^>]*/>', t)[0]
            p.write_bytes(t.replace(row, row.replace(old, new)))
            self.assertEqual(G.check_unchanged(live, SRC), ["suit_tbl:2009"])
        p.write_bytes(t)
        q = live/"player_state.xml"; u = q.read_bytes()
        q.write_bytes(u.replace(b'ap="999"', b'ap="998"'))
        self.assertEqual(G.check_unchanged(live, SRC), ["player_state:stat"])

class Task2(unittest.TestCase):
    def test_codes_known_to_engine(self):  # CEInstanceFileSuit.cs가 받는 문자열
        ab = {"ATTACK","ATTACK_WEAK","ATTACK_DISPEL","HEALING","INJECTION_BUFF","ATTACK_STUN_BOOM","ATTACK_SILENCE_BOOM",
              "ATTACK_ACID_BOOM","ATTACK_CRITICAL","ATTACK_SHOWER_NORMAL","ATTACK_KNOCKBACK","ATTACK_DASH","ATTACK_LEAP"}
        bf = {"DAMAGE_REDUCE","DEFENSE_RATE_UP","CRITICAL_CHANCE_UP","STUN","SIELENCE","ACID"}
        self.assertLessEqual({abilities(OUT)[str(i)]["ability_code"] for i in G.NEW_ABILITY_IDS}, ab)
        self.assertEqual({b["buff_code"] for b in buffs(OUT).values()}, bf)
    def test_buff_effect_never_empty(self):
        self.assertEqual(len(buffs(OUT)), 7)
        self.assertTrue(all(b["buff_effect"] for b in buffs(OUT).values()))
    def test_ranges(self):
        a = abilities(OUT); r = lambda i: tuple(a[i][k] for k in ("target_type","range_type","distance_start","distance_end","apply_range_id"))
        self.assertEqual(r("4240"), ("ENEMY","ROUND","2","4","3")); self.assertEqual(r("4242"), ("ENEMY","ROUND","2","4","4"))
        self.assertEqual(r("11841"), ("ENEMY","CROSS","1","5","1")); self.assertEqual(r("12240"), ("ENEMY","CROSS","1","1","1"))
        self.assertEqual(r("12241"), ("ENEMY","CROSS","1","2","1")); self.assertEqual(r("7840"), ("ENEMY","CROSS","1","3","1"))
        for i in ("7841","7842","80041"): self.assertEqual(r(i), ("ALLY","ROUND","0","2","5"))
        self.assertEqual([r(i) for i in ("80011","80012","80013")], [("ENEMY","CROSS","1","2","1"), ("ENEMY","CROSS_BLOCK","1","3","1"), ("ENEMY","ROUND","2","3","1")])
    def test_values(self):
        a = abilities(OUT); v = lambda i: tuple(a[i][k] for k in ("value_1","value_2","require_mp","cooltime","buff_id"))
        self.assertEqual(v("12041"), ("2.1","0","30","2","501")); self.assertEqual(v("11842"), ("2.2","0","40","4","0"))
        self.assertEqual(v("12240"), ("1.1","0.4","0","0","0")); self.assertEqual(a["4240"]["value_3"], "0.4")
    def test_support_is_off_until_verified(self):
        self.assertFalse(G.VERIFIED_SUPPORT)
        e = suits(OUT)["907281"]; self.assertEqual((e["extra_ability_id_1"], e["extra_ability_id_2"]), ("0","0"))
        for i in ("80158","80159","80258","80259"): self.assertEqual(enemies(OUT)[i]["extra_ability_id_1"], "80041")  # 적의 전체 버프는 항상
        for i in ("7841","7842","80041"): self.assertEqual(abilities(OUT)[i]["ultimate_type"], "ULTIMATE")
        G.build(SRC, TMP/"on", support=True)
        e = suits(TMP/"on")["907281"]; self.assertEqual((e["extra_ability_id_1"], e["extra_ability_id_2"]), ("7841","7842"))
        self.assertEqual(enemies(TMP/"on")["80158"]["extra_ability_id_1"], "80041")
        self.assertEqual(G.check_unchanged(TMP/"on", SRC), [])

class Task3(unittest.TestCase):
    def test_enemy_rows(self):
        e = enemies(OUT); self.assertEqual(set(e), set(ENEMY))
        for i, want in ENEMY.items():
            self.assertEqual(tuple(e[i][k] for k in ("class_type","enemy_type","suit_model_id","max_hp","attack")), want)
            self.assertEqual((e[i]["enemy_lv"], e[i]["max_mp"], e[i]["resist_stun"]), ("30","100","0.1"))
            for k in ("defense","hit","evade"): self.assertEqual(int(e[i][k]), round(G.MEDIAN[want[0]][k]*3.9))
    def test_mission_1001_twins(self):  # 쌍둥이는 생명·공격만 다르고, 어느 쪽도 병종 중앙값(플레이어 기체)보다 약하다
        for sup in (False, True):
            G.build(SRC, TMP/"twins", support=sup); e = enemies(TMP/"twins")
            for i in range(80152, 80160):
                a, b = e[str(i)], e[str(i+100)]
                self.assertLessEqual({k for k in a if a[k] != b[k]}, {"id", "max_hp", "attack"})
                for r in (a, b):
                    for k in ("max_hp", "attack"): self.assertLess(int(r[k]), G.MEDIAN[r["class_type"]][k]*3.9)
    def test_enemy_status_skills(self):
        e, a = enemies(OUT), abilities(OUT)
        for i, b in {"80152":"504","80153":"504","80154":"506","80155":"506","80156":"505","80157":"505"}.items():
            self.assertEqual(a[e[i]["extra_ability_id_1"]]["buff_id"], b)
    def test_enemy_move_skills(self):  # 돌격형만: 1번 기절+밀기, 2번은 정예가 도약, 일반이 돌진. 80012·80013은 80011과 이펙트가 같다
        e, a = enemies(OUT), abilities(OUT)
        for i, r in e.items():
            self.assertEqual(r["extra_ability_id_2"], {"80152":"80013","80252":"80013","80153":"80012","80253":"80012"}.get(i, "0"), i)
            self.assertEqual(r["extra_ability_id_1"] == "80011", r["class_type"] == "ASSAULT", i)
        v = lambda i: tuple(a[i][k] for k in ("ability_code","value_1","value_2","require_mp","cooltime","buff_id"))
        self.assertEqual([v(i) for i in ("80011","80012","80013")],
                         [("ATTACK_KNOCKBACK","1.75","5","30","3","504"), ("ATTACK_DASH","1.75","5","25","2","0"), ("ATTACK_LEAP","1.75","5","30","4","0")])
        for i in ("80012","80013"):
            self.assertEqual({k for k in a[i] if a[i][k] != a["80011"][k]} - {"id","ability_code","require_mp","cooltime","buff_id","range_type","distance_start","distance_end"}, set())

class Pending(unittest.TestCase):  # m1·m4·m5: 번들이 게이트를 통과한 뒤 손으로 넣을 줄
    def test_rows(self):
        rows, ab = [ET.fromstring(x).attrib for x in G.pending_rows(OUT)], abilities(OUT)
        got = {r["id"]: r for r in rows if "id" in r}
        self.assertEqual({i: (r["model_id"], r["class_type"], r["basic_ability_id"]) for i, r in got.items()},
                         {"2011": ("439","ASSAULT","7080"), "2012": ("1156","BOMBARD","80020"), "2013": ("1026","SUPPORT","80040")})
        for i, r in got.items():
            self.assertNotIn(i, suits(OUT))
            self.assertEqual({k: float(r[k]) for k in G.MEDIAN[r["class_type"]]}, G.MEDIAN[r["class_type"]])
            self.assertEqual((r["rank"], r["max_mp"], r["resist_stun"], ab[r["basic_ability_id"]]["ability_code"]), ("US","100","0.1","ATTACK"))
            self.assertTrue(all(r.get(k, "0") in ("0", *ab) for k in SLOTS), i)
        self.assertEqual([got["2012"][k] for k in SLOTS], ["80020","11561","11562","7004"])
        self.assertEqual([[ab[i][k] for k in ("value_1","require_mp","cooltime","range_type","apply_range_id")] for i in ("11561","11562")], [["1.85","35","3","ROUND","4"], ["1.85","30","3","ROUND","4"]])
        self.assertEqual([got["2013"][k] for k in SLOTS], ["80040","0","0","7004"])  # 회복·버프는 엠마처럼 꺼 둔다
        on = {r.get("id"): r for r in (ET.fromstring(x).attrib for x in G.pending_rows(OUT, support=True))}
        self.assertEqual([on["2013"][k] for k in SLOTS], ["80040","7841","7842","7004"])
        self.assertEqual([(r["uid"], r["suit_id"], r["level"], r["exp"]) for r in rows if "uid" in r],
                         [("11","2011","30","43500"), ("12","2012","30","43500"), ("13","2013","30","43500")])

class Task4(unittest.TestCase):
    def test_player_suits_level_30(self):
        self.assertEqual((len(player_suits(OUT)), {s["level"] for s in player_suits(OUT)}), (10, {"30"}))
    def test_player_exp_matches_level(self):  # 강화하면 레벨을 exp로 다시 계산한다(GetLevel). exp가 0이면 레벨이 떨어진다
        self.assertEqual({s["exp"] for s in player_suits(OUT)}, {"43500"})
    def test_all_references_exist(self):
        ab, bf = abilities(OUT), buffs(OUT)
        for r in [*suits(OUT).values(), *enemies(OUT).values()]:
            self.assertTrue(all(r.get(k, "0") in ("0", *ab) for k in SLOTS), r["id"])
        self.assertTrue(all(a["buff_id"] in ("0", *bf) for a in ab.values()))
        self.assertTrue(all(s["suit_id"] in suits(OUT) for s in player_suits(OUT)))
    def test_no_duplicate_ids_no_comments(self):
        for f in G.TABLES:
            t = (OUT/f).read_text("utf-8"); ids = re.findall(r'<data id="([^"]+)"', t)
            self.assertEqual(len(ids), len(set(ids)), f)
            if f != "player_state.xml": self.assertNotIn("<!--", t, f)

if __name__ == "__main__": unittest.main()
