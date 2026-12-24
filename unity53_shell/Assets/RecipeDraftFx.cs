// ============================================================================
// MOE > Recipe Draft FX (a) — 저작 레이어 25개를 원본 레시피 복제로 다시 만든 초안 (2026-10-31)
// ============================================================================
// 근거: repo mecha_build/fx_tools/FX_RECIPE_RE.md — 원본 ally/enemy 쌍 실측으로 얻은 복원 규칙
//   R1 회색 텍스처 = Start Color(+Color over Lifetime)로 색      R2 색 구운 텍스처 = 같은 모양 형제로 교체
//   R3 형제 없음 = max(r,g,b) 회색 파생 + R1                      R4 타이밍·방출·모양·렌더러 = 원본 그대로
//   R5 크기만 배율(death_suit → boss 방식, ScaleHierarchy)
// 초안 매핑(저작 레이어 → 원본 기증):
//   424_missile_attack_action  = 784_bullet_attack_action(총구 glow, booster 레시피) R1 주황
//   1184_beam_attack_action    = dash_ally_sonic_boom(파랑 링+먼지 버스트) R5 ×0.35
//   1184_beam_attack_hit       = 784_bullet_attack_hit R2 파랑 형제 + R3 초승달, 원본 크기, 추가 레이어·방출 연장 제거
//   laser_beam/muzzle_glow     = 784 action/mid R1 파랑 (빔 자식 규약: World + Local 스케일, 위치 0)
//   knockback_hit              = death_suit/fireExplosion ×0.5 + dash_enemy_sonic_boom ×0.6 (둘 다 원본 주황)
//   missile_02/exhaust         = booster_enemy(Top Glow+Top Spark) R1 주황 R5 ×0.2, +Z → 꼬리, 꼬리 뒤 0.2
//   purple_laser(_heavy)/bolt  = 784_bullet_attack_projectile(Mesh 탄체) R3 보라, heavy R5 ×1.4
//   hand_attack                = 손 스프라이트(원본 없음)만 유지 + death_suit_boss/fireExplosion R1 보라, 낙하 0.45s 지연
//   hand_charge                = hp_script_healing_hit −"+"아이콘 R1/R3 보라 (루트 CEBattleWeaponBuff m_ApplyTime 유지)
// 기증 선택 근거 = 원본 카탈로그 수치(mecha_build/fx_tools/ps_catalog.json)만. 이 빌더의 이전 출력물은 참조하지 않음.
// 출력: Assets/fx_battle/Draft/<name>_draft.prefab — 번들 이름 없음 → effects 번들·디바이스에 영향 없음
// 프리뷰: <프로젝트>/_preview_draft/<장면>_{cur,draft}_tX.XX.png (현행 vs 초안)
// 배치: Unity.exe -batchmode -quit -buildTarget android -projectPath <프로젝트> -executeMethod RecipeDraftFx.All
// ============================================================================
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class RecipeDraftFx
{
	const string DRAFT = "Assets/fx_battle/Draft/";
	const string PREVIEW_DIR = "_preview_draft";
	const string SUIT_424 = "Assets/424suit/GameObject/prefab_model_fixed.prefab";
	const string SUIT_1184 = "Assets/1184suit/GameObject/1184_model 1.prefab";
	const string CUR_ACTION_1184 = "Assets/1184suit/GameObject/1184_beam_attack_action.prefab";
	const string CUR_LASER = "Assets/laser/laser_beam.prefab";
	const string CUR_MISSILE = "Assets/missile/missile_02.prefab";
	const string CUR_HAND = "Assets/ult_hand/hand_attack.prefab";
	const string CUR_CHARGE = "Assets/ult_hand/hand_charge.prefab";

	static readonly Color ORANGE = new Color32(255, 153, 0, 255);   // death_suit 그라디언트의 주황 (원본 값)
	static readonly Color BLUE = new Color32(84, 219, 255, 255);    // booster_ally Start Color (원본 값)
	static readonly Color PURPLE = new Color32(170, 90, 255, 255);  // laser_low_hp_boom_action 색상(h279)

	const float HAND_FALL = 0.45f;   // BuildUltimateHandPrefab.FALL_TIME — 손이 닿는 순간

	[MenuItem("MOE/Recipe Draft FX (a)")]
	public static void All()
	{
		if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
		Build();
		Preview();
		Debug.Log("[Draft] ALL DONE");
	}

	public static void Build()
	{
		BattleFxSet.Dir(DRAFT);
		// 424 발사: 784 총구 glow 레시피 그대로, 색만 주황
		GameObject a424 = BattleFxSet.Rehome(Src("784_bullet_attack_action"), "424_missile_attack_action");
		Recolor(a424, ORANGE);
		SaveDraft(a424, "424_missile_attack_action");

		// 1184 액션: 원본 파랑 충격 링+먼지 버스트(비루프 0.5s)를 총구 크기로
		GameObject a1184 = BattleFxSet.Rehome(Src("dash_ally_sonic_boom"), "1184_beam_attack_action");
		BattleFxSet.ScaleHierarchy(a1184, 0.35f);
		SaveDraft(a1184, "1184_beam_attack_action");

		// 1184 명중: 784 명중 3레이어만, 같은 모양 파랑 형제 + 초승달 회색×파랑
		GameObject h1184 = BattleFxSet.Rehome(Src("784_bullet_attack_hit"), "fx");
		Material exp = BattleFxSet.VariantMat("aw_explosion_03", "aw_explosion_05");
		Material star = BattleFxSet.VariantMat("max_particle_01", "max_particle_02");
		foreach (ParticleSystem ps in h1184.GetComponentsInChildren<ParticleSystem>(true))
		{
			ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
			string t = r.sharedMaterial != null && r.sharedMaterial.mainTexture != null ? r.sharedMaterial.mainTexture.name : "";
			if (t.StartsWith("aw_explosion_05")) r.sharedMaterial = exp;
			else if (t.StartsWith("max_particle_02")) r.sharedMaterial = star;
			else if (t.StartsWith("max_bullet_fire_04")) { r.sharedMaterial = BattleFxSet.GrayMat("max_bullet_fire_04"); ps.startColor = BLUE; }
		}
		SaveDraft(BattleFxSet.Pull(h1184, "1184_beam_attack_hit"), "1184_beam_attack_hit");   // R4: 원본 784 hit 크기 그대로

		// 레이저 빔: 총구 glow만 784 glow 레시피(파랑)로. 빔 루트 z스케일이 0→10으로 변하므로 빔 자식 규약 유지
		GameObject beam = Inst(CUR_LASER);
		Remove(beam, "muzzle_glow");
		GameObject glow = Detach("784_bullet_attack_action", "mid", "muzzle_glow");
		Recolor(glow, BLUE);
		foreach (ParticleSystem ps in glow.GetComponentsInChildren<ParticleSystem>(true))
		{
			ps.simulationSpace = ParticleSystemSimulationSpace.World;
			SetInt(ps, "scalingMode", 1);   // Local: 부모(빔) 스케일 무시
		}
		Graft(beam, glow, Vector3.zero);
		SaveDraft(beam, "laser_beam");

		// 넉백 명중: 원본 폭발(불) + 원본 주황 충격파(대시 소닉붐, 루트 +Z = 밀리는 방향)
		GameObject kb = new GameObject("fx");
		GameObject fire = Detach("death_suit", "fireExplosion", "fire");
		Scale(fire, 0.5f);
		Graft(kb, fire, fire.transform.localPosition);
		GameObject boom = BattleFxSet.Rehome(Src("dash_enemy_sonic_boom"), "shockwave");
		BattleFxSet.ScaleHierarchy(boom, 0.6f);
		Graft(kb, boom, Vector3.zero);
		SaveDraft(BattleFxSet.Pull(kb, "knockback_hit"), "knockback_hit");

		// 미사일 분사: 원본 기체 부스터(booster_enemy, Top Glow 흐름 = 루트 +Z) 주황 재색·축소, +Z를 미사일 꼬리(−Z)로
		// (카탈로그: booster = loop rate 45 연속 분사 / dash_booster = 0.2s 버스트 1+ConeShell 4, size 2·len 2 돌진 섬광 → 연속 분사엔 booster)
		GameObject mis = Inst(CUR_MISSILE);
		Vector3 exhaustAt = Remove(mis, "exhaust");
		// Top Glow는 Stretch(len 0.81, vel 0.26)라 꼬리 길이가 이동거리보다 길어 노즐 앞(기체 쪽)까지 덮음 — 원본은 기체 등판이 가림.
		// 미사일엔 가릴 몸체가 없으니 노즐을 꼬리 뒤로 0.2 뺌.
		GameObject ex = BattleFxSet.Rehome(Src("booster_enemy"), "exhaust");
		Recolor(ex, ORANGE);
		BattleFxSet.ScaleHierarchy(ex, 0.2f);
		Graft(mis, ex, exhaustAt + new Vector3(0f, 0f, -0.2f));
		ex.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
		SaveDraft(mis, "missile_02");

		// 보라 볼트: 원본 784 탄체(Mesh) — beam 텍스처는 분홍 선착색이라 회색 파생 × 보라
		foreach (string n in new string[] { "purple_laser", "purple_laser_heavy" })
		{
			GameObject root = Inst(BattleFxSet.OUT + n + ".prefab");
			Remove(root, "bolt");
			GameObject bolt = Detach("784_bullet_attack_projectile", "Particle System", "bolt");
			Recolor(bolt, PURPLE);
			if (n.EndsWith("heavy")) BattleFxSet.ScaleHierarchy(bolt, 1.4f);
			Graft(root, bolt, Vector3.zero);
			SaveDraft(root, n);
		}

		// 손 공격: 손 스프라이트는 원본 대응이 없어 유지, 착지 효과 = 원본 보스 폭발(R5 변형: 충격파 size 7 ≈ 5칸 범위) 보라 재색 + 낙하 시간만큼 지연
		GameObject hand = Inst(CUR_HAND);
		foreach (string n in new string[] { "dust", "sparks", "shockwave" }) Remove(hand, n);
		GameObject impact = Detach("death_suit_boss", "fireExplosion", "impact");
		Recolor(impact, PURPLE);
		foreach (ParticleSystem ps in impact.GetComponentsInChildren<ParticleSystem>(true))
		{
			SerializedObject so = new SerializedObject(ps);
			so.FindProperty("startDelay.scalar").floatValue += HAND_FALL;
			so.ApplyModifiedProperties();
		}
		Graft(hand, impact, impact.transform.localPosition);
		SaveDraft(hand, "hand_attack");

		// 손 충전: 원본 힐 오라(바닥 링+솟는 기둥+공전 별, 1.5s에 last_aura 섬광 ≈ m_ApplyTime 1.6) 보라 재색.
		// 힐 의미인 "+" 아이콘 레이어만 뺌. (카탈로그: mp_apply = duration 1.0~1.5, size 0.15~0.8 반짝이 4개 → 1.6s 충전엔 짧고 작음)
		GameObject charge = Inst(CUR_CHARGE);
		foreach (string n in new string[] { "charge_ring", "charge_ball" }) Remove(charge, n);
		GameObject aura = BattleFxSet.Rehome(Src("hp_script_healing_hit"), "charge");
		Remove(aura, "aura/plus");
		Recolor(aura, PURPLE);
		Graft(charge, aura, Vector3.zero);
		SaveDraft(charge, "hand_charge");

		AssetDatabase.SaveAssets();
	}

	// ================================================================ recipe helpers
	static GameObject Src(string name)
	{
		return BattleFxSet.Load(BattleFxSet.SRC + name + ".prefab");
	}

	// 원본 프리팹의 한 노드(자식 포함)를 원본 루트(Missing 스크립트) 없이 떼어 옴. 원본 루트 기준 TRS 유지.
	static GameObject Detach(string prefab, string node, string name)
	{
		GameObject src = Object.Instantiate(Src(prefab));
		Transform t = src.transform.Find(node);
		if (t == null) throw new System.Exception("[Draft] missing node " + prefab + "/" + node);
		t.SetParent(null, false);
		Object.DestroyImmediate(src);
		t.name = name;
		return t.gameObject;
	}

	static GameObject Inst(string path)
	{
		GameObject g = Object.Instantiate(BattleFxSet.Load(path));
		g.name = Path.GetFileNameWithoutExtension(path);
		return g;
	}

	// 저작 레이어 제거, 그 자리(로컬 위치) 반환
	static Vector3 Remove(GameObject root, string child)
	{
		Transform t = root.transform.Find(child);
		if (t == null) throw new System.Exception("[Draft] missing " + root.name + "/" + child);
		Vector3 p = t.localPosition;
		Object.DestroyImmediate(t.gameObject);
		return p;
	}

	static void Graft(GameObject root, GameObject part, Vector3 localPos)
	{
		part.transform.SetParent(root.transform, false);
		part.transform.localPosition = localPos;
	}

	// R5: 크기·중력·위치를 k배 (ScaleHierarchy는 스케일·중력만)
	static void Scale(GameObject g, float k)
	{
		Vector3 p = g.transform.localPosition;
		BattleFxSet.ScaleHierarchy(g, k);
		g.transform.localPosition = p * k;
	}

	static void SetInt(ParticleSystem ps, string prop, int v)
	{
		SerializedObject so = new SerializedObject(ps);
		so.FindProperty(prop).intValue = v;
		so.ApplyModifiedProperties();
	}

	// R1/R3: 가산·프리멀티 레이어 + 색 구운 텍스처 레이어를 재색(무채색 Alpha Blend 연기는 원본 회색 유지).
	// 텍스처가 색 구움이면 회색 파생 + Start Color 목표색(R3 — 텍스처가 내던 색을 Start Color가 넘겨받음).
	// 그라디언트에 색이 있으면 그 색상(hue)도 목표로 돌림. 회색 텍스처 + 무채색 그라디언트면 Start Color를 목표색으로(R1, booster ally/enemy 방식).
	static void Recolor(GameObject root, Color target)
	{
		float th, ts, tv;
		Color.RGBToHSV(target, out th, out ts, out tv);
		foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
		{
			if (ps.maxParticles > 256) ps.maxParticles = 256;
			ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
			Material m = r.sharedMaterial;
			if (m == null) continue;
			bool baked = m.mainTexture != null && Saturation(m.mainTexture.name) > 0.2f;
			if (!baked && !m.shader.name.Contains("Add") && !m.shader.name.Contains("Premultiply")) continue;
			if (baked) r.sharedMaterial = BattleFxSet.GrayMat(m.mainTexture.name);
			SerializedObject so = new SerializedObject(ps);
			bool hued = so.FindProperty("ColorModule.enabled").boolValue
				&& (ShiftHue(so, "ColorModule.gradient.maxGradient", th) | ShiftHue(so, "ColorModule.gradient.minGradient", th));
			if (baked || !hued)
				foreach (string c in new string[] { "InitialModule.startColor.maxColor", "InitialModule.startColor.minColor" })
				{
					SerializedProperty p = so.FindProperty(c);
					p.colorValue = new Color(target.r, target.g, target.b, p.colorValue.a);
				}
			so.ApplyModifiedProperties();
		}
	}

	static bool ShiftHue(SerializedObject so, string grad, float hue)
	{
		int n = so.FindProperty(grad + ".m_NumColorKeys").intValue;
		bool any = false;
		for (int i = 0; i < n; i++)
		{
			SerializedProperty k = so.FindProperty(grad + ".key" + i);
			Color c = k.colorValue;
			float h, s, v;
			Color.RGBToHSV(c, out h, out s, out v);
			if (s < 0.15f) continue;   // 흰·검정 키는 그대로
			Color o = Color.HSVToRGB(hue, s, v);
			o.a = c.a;
			k.colorValue = o;
			any = true;
		}
		return any;
	}

	// 밝기 가중 평균 채도 (PNG가 없으면 내장 텍스처 = 0)
	static float Saturation(string texName)
	{
		string p = BattleFxSet.TEX + texName + ".png";
		if (!File.Exists(p)) return 0f;
		Texture2D t = new Texture2D(2, 2);
		t.LoadImage(File.ReadAllBytes(p));
		float sw = 0f, w = 0f;
		foreach (Color c in t.GetPixels())
		{
			float h, s, v;
			Color.RGBToHSV(c, out h, out s, out v);
			sw += s * v * c.a; w += v * c.a;
		}
		Object.DestroyImmediate(t);
		return w > 0f ? sw / w : 0f;
	}

	static void SaveDraft(GameObject root, string name)
	{
		string p = DRAFT + name + "_draft.prefab";
		root.name = name + "_draft";
		PrefabUtility.CreatePrefab(p, root);
		Object.DestroyImmediate(root);
		string log = "[Draft] SAVED " + p;
		foreach (ParticleSystem ps in BattleFxSet.Load(p).GetComponentsInChildren<ParticleSystem>(true))
		{
			ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
			log += "\n   " + ps.name + " mat=" + (r.sharedMaterial == null ? "NULL" : r.sharedMaterial.name) + " col=" + ps.startColor;
		}
		Debug.Log(log);
	}

	// ================================================================ preview (현행 vs 초안)
	static string Cur(string name)
	{
		switch (name)
		{
			case "1184_beam_attack_action": return CUR_ACTION_1184;
			case "laser_beam": return CUR_LASER;
			case "missile_02": return CUR_MISSILE;
			case "hand_attack": return CUR_HAND;
			case "hand_charge": return CUR_CHARGE;
			default: return BattleFxSet.OUT + name + ".prefab";
		}
	}

	static GameObject Fx(string name, bool draft)
	{
		return Object.Instantiate(BattleFxSet.Load(draft ? DRAFT + name + "_draft.prefab" : Cur(name)));
	}

	static string Tag(string scene, bool draft, float t)
	{
		return scene + (draft ? "_draft" : "_cur") + "_t" + t.ToString("F2");
	}

	public static void Preview()
	{
		foreach (bool d in new bool[] { false, true })
		{
			foreach (float t in new float[] { 0.05f, 0.15f, 0.3f, 0.6f })
			{
				Hit("knockback_hit", d, t);
				Hit("1184_beam_attack_hit", d, t);
			}
			foreach (float t in new float[] { 0.02f, 0.1f, 0.25f, 0.5f }) Action424(d, t);
			foreach (float t in new float[] { 0.02f, 0.1f, 0.35f, 0.6f }) Laser(d, t);
			foreach (float t in new float[] { 0.1f, 0.3f }) Flying("missile_02", d, t);
			foreach (float t in new float[] { 0.05f, 0.3f }) { Flying("purple_laser", d, t); Flying("purple_laser_heavy", d, t); }
			// 지연 0.45 + 충격 레이어 수명(최대 0.85), 충전 1.6s + healing last_aura(지연 1.5, 수명 1.5)까지 샘플
			foreach (float t in new float[] { 0.3f, 0.9f, 1.2f, 1.5f }) Hand(d, t);
			foreach (float t in new float[] { 0.3f, 0.9f, 1.6f, 2.4f }) Charge(d, t);
		}
		// 기증 원본(색 바꾸기 전) 기준 행
		foreach (float t in new float[] { 0.05f, 0.15f, 0.3f, 0.6f })
			Hit("784_bullet_attack_hit_orig_t" + t.ToString("F2"), () => Object.Instantiate(Src("784_bullet_attack_hit")), t);
		foreach (float t in new float[] { 0.05f, 0.3f })
			Flying("784_bullet_attack_projectile_orig_t" + t.ToString("F2"), () => Object.Instantiate(Src("784_bullet_attack_projectile")), t);
	}

	static void Hit(string name, bool draft, float t)
	{
		Hit(Tag(name, draft, t), () => Fx(name, draft), t);
	}

	static void Hit(string tag, System.Func<GameObject> make, float t)
	{
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		BattleFxSet.Stage(true);
		GameObject e = make();
		e.transform.position = new Vector3(0f, 0.84f, 0f);
		e.transform.forward = Vector3.forward;   // 공격자→피격 (+Z)
		BattleFxSet.Sim(e, t);
		BattleFxSet.Shot(tag, new Vector3(3.2f, 4.6f, -3.2f), new Vector3(0f, 0.7f, 0f), 30f, PREVIEW_DIR);
	}

	static void Action424(bool draft, float t)
	{
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		BattleFxSet.Stage(false);
		GameObject suit = BattleFxSet.Pose(SUIT_424, "suit_attack_action", 0.2f);
		foreach (string n in new string[] { "fire_point_001", "fire_point_002" })
		{
			GameObject e = Fx("424_missile_attack_action", draft);
			e.transform.parent = BattleFxSet.FindDeep(suit.transform, n);   // CreateEffect_Parent(IsLocal)
			e.transform.localPosition = Vector3.zero;
			e.transform.localEulerAngles = Vector3.zero;
			BattleFxSet.Sim(e, t);
		}
		BattleFxSet.Shot(Tag("424_missile_attack_action", draft, t), new Vector3(3.2f, 4.6f, -3.2f), new Vector3(0f, 0.9f, 0f), 30f, PREVIEW_DIR);
	}

	// 1184 레이저 한 세트: 빔(도달 0.08s 동안 길이 0→10) + 발사점별 action + 표적 hit, 0.63s에 빔·hit 소멸
	static void Laser(bool draft, float t)
	{
		const float END = 0.08f + 0.10f + 0.45f;
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		BattleFxSet.Stage(false);
		GameObject suit = BattleFxSet.Pose(SUIT_1184, null, 0.3f);
		foreach (string n in new string[] { "Point001", "Point002" })
		{
			Transform tip = BattleFxSet.FindDeep(suit.transform, n);
			if (t < END)
			{
				GameObject b = Fx("laser_beam", draft);
				b.transform.position = tip.position;
				b.transform.rotation = Quaternion.LookRotation(Vector3.forward);
				b.transform.localScale = new Vector3(1f, 1f, Mathf.Min(t / 0.08f, 1f) * 10f);
				BattleFxSet.Sim(b, t);
			}
			GameObject e = Fx("1184_beam_attack_action", draft);   // CreateEffect_Forward(스냅 +Z)
			e.transform.position = tip.position;
			e.transform.forward = Vector3.forward;
			BattleFxSet.Sim(e, t);
		}
		if (t < END)
		{
			GameObject h = Fx("1184_beam_attack_hit", draft);
			h.transform.position = new Vector3(0f, 0.84f, 3f);
			h.transform.forward = Vector3.forward;
			BattleFxSet.Sim(h, t);
		}
		BattleFxSet.Shot(Tag("1184_laser", draft, t), new Vector3(4.2f, 5.2f, -2.2f), new Vector3(0f, 0.7f, 1.6f), 38f, PREVIEW_DIR);
	}

	// 비행체(미사일·볼트): +X로 날아가는 옆모습
	static void Flying(string name, bool draft, float t)
	{
		Flying(Tag(name, draft, t), () => Fx(name, draft), t);
	}

	static void Flying(string tag, System.Func<GameObject> make, float t)
	{
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		BattleFxSet.Stage(false);
		GameObject e = make();
		e.transform.position = new Vector3(0f, 0.8f, 0f);
		e.transform.rotation = Quaternion.LookRotation(Vector3.right);
		BattleFxSet.Sim(e, t);
		BattleFxSet.Shot(tag, new Vector3(0.6f, 2.6f, -3.0f), new Vector3(0f, 0.8f, 0f), 30f, PREVIEW_DIR);
	}

	static void Hand(bool draft, float t)
	{
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		BattleFxSet.Stage(true);
		GameObject e = Fx("hand_attack", draft);
		e.transform.position = Vector3.zero;
		e.transform.forward = Vector3.forward;
		BattleFxSet.Sim(e, t);
		BattleFxSet.Shot(Tag("hand_attack", draft, t), new Vector3(5f, 7f, -5f), new Vector3(0f, 1.5f, 0f), 40f, PREVIEW_DIR);
	}

	static void Charge(bool draft, float t)
	{
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		BattleFxSet.Stage(true);
		GameObject e = Fx("hand_charge", draft);
		e.transform.position = Vector3.zero;
		BattleFxSet.Sim(e, t);
		BattleFxSet.Shot(Tag("hand_charge", draft, t), new Vector3(3.2f, 4.6f, -3.2f), new Vector3(0f, 0.9f, 0f), 30f, PREVIEW_DIR);
	}
}
