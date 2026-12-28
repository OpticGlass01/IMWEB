// ============================================================================
// MOE > Battle FX Set (all steps) — 424 미사일 / 1184 레이저 부속 이펙트 (2026-09-30)
// ============================================================================
// 원본(1.1.7 두루미 익스포트 = fx_battle/Avatar/GameObject 원본 프리팹) 레시피 재사용:
//   424_missile_attack_hit      = death_suit/fireExplosion(기체 사망 폭발)을 K배로 축소  → 7010 effect_hit
//   424_missile_attack_hit_alt  = 784_bullet_attack_hit(원본 원거리 명중)을 주황 재색     → 대체안(미배정)
//   424_missile_attack_action   = 발사점 섬광: simpleFlash + max_particle_02 별 + back fire 역화 + smoke01 연기
//                                                                                        → 7010 effect_action
//   1184_beam_attack_hit        = 784 명중 구조 + 같은 모양의 원본 파랑 텍스처(aw_explosion_03, max_particle_01)
//                                 + glow 코어/후광(빔 동안 유지)  → 7009 effect_hit
//                                 (11-12: shockwave02_01 방사 줄기 제거, 파랑 H207→H225 — 원본 화면 비교 ref_8/10)
//   1184_beam_attack_action     = ring(glowring02) + lines(Flare_Line_white 속도선). 총구 glow는 laser_beam 자식.
// 레이저 타이밍(CEWeaponFire.DKEIJBGAGBO / CEManagerBattleControl, 2026-10-01 확인):
//   t=0      빔 생성 + OnShootEnd 즉시 → 피격 유닛 CMMDJBOBIDC → 레이저 hit 이펙트 생성(유닛당 1개, 유지형)
//   t=0      같은 프레임에 action 이펙트(발사점마다)
//   t≈0.63   빔 Proceed 끝 → OnDamageEventLaser → 피격 ABPJGJCFIFA가 hit 이펙트 즉시 Destroy,
//            다음 프레임 빔 Destroy (UnActive 0.001). action은 1.2s 뒤 Destroy.
//   → 빔과 함께 보여야 하는 glow: 총구 = 빔 자식, 명중 = hit 안의 지속 방출(게임이 빔 끝에 지움).
// 재색: 텍스처 자체가 분홍/빨강으로 구워져 있어(aw_explosion_05, max_particle_02, max_bullet_fire_04)
//   틴트만으로는 주황/청색이 안 나옴 → ① 같은 모양의 다른 색 원본이 있으면 그것(픽시 궁극기 번들 텍스처,
//   source_trove: aw_explosion_03 파랑/_04 주황, max_particle_01 파랑/_00·_03 주황, max_bullet_fire_00~02 주황·빨강)
//   ② 없으면 max(r,g,b) 회색 파생본(Texture2D/derived) × Start Color (max_bullet_fire 파랑은 원본 없음).
// 스폰 규약(Unit.cs / CEManagerBattleEffect):
//   effect_hit    = CreateEffect_Forward(center, 공격자→피격 방향), 매니저(스케일1) 자식, 10초 후 Destroy
//   effect_action = 비-ASSAULT·비-레이저: CreateEffect_Parent(발사점, 로컬 0) → 발사점 스케일 상속
//                   레이저: CreateEffect_Forward(발사점 위치, 수평 4방향 스냅)
//   → 발사점 자식이 되는 424 action은 scalingMode=Local(부모 스케일 무시), 매니저 자식인 hit는 Hierarchy.
// 배치: Unity.exe -batchmode -quit -buildTarget android -projectPath <프로젝트> -executeMethod BattleFxSet.All
// 프리뷰 PNG: <프로젝트>/_preview_fxset/
// ============================================================================
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class BattleFxSet
{
	internal const string SRC = "Assets/fx_battle/Avatar/GameObject/";
	internal const string OUT = "Assets/fx_battle/Custom/";
	internal const string TEX = "Assets/fx_battle/Texture2D/";
	const string DERIVED = "Assets/fx_battle/Texture2D/derived/";
	internal const string MAT = "Assets/fx_battle/Material/";
	internal const string MATD = "Assets/fx_battle/Material/derived/";
	const string LASER_ACTION = "Assets/1184suit/GameObject/1184_beam_attack_action.prefab";
	const string BUNDLE = "effects";
	const string PREVIEW_DIR = "_preview_fxset";

	// 미사일 폭발 = 기체 사망 폭발 × K (death_suit은 1.4u 기체 전체를 삼키는 크기)
	const float MISSILE_HIT_K = 0.42f;
	// 사망 폭발의 중심 섬광(simpleFlash 15u)은 K배해도 화면을 덮으므로 추가 축소
	const float MISSILE_FLASH_EXTRA = 0.3f;
	// 784 명중 재색본 크기
	const float ALT_HIT_K = 1.0f;   // 원본 784 명중 크기 그대로
	const float LASER_HIT_K = 0.6f;
	// hit는 피격 유닛 center(몸통 속)에 생기므로 그대로 두면 불덩이가 기체 메시에 가려진다.
	// 루트 +Z = 공격자→피격 방향(CreateEffect_Forward) → 본체를 -Z(공격자 쪽 표면)로 당긴다.
	internal const float HIT_PULL = 0.4f;

	static readonly Color ORANGE = new Color(1f, 0.62f, 0.28f, 1f);
	// 2026-11-12: H207 cyan -> H225 royal blue (S/V kept). Original blue FX measure H223-231 (ref_5/9/10).
	static readonly Color BLUE = new Color(0.45f, 0.5875f, 1f, 1f);
	// Core tint: glow_blue_001 is an original cyan sprite (H203); x this = ~H222 on screen.
	static readonly Color BLUE_CORE = new Color(0.68f, 0.72f, 1f, 1f);

	[MenuItem("MOE/Battle FX Set (all steps)")]
	public static void All()
	{
		if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
		Build();
		Preview();
		LaserTipRebuild.BuildBundles();
		Debug.Log("[FxSet] ALL DONE");
	}

	// 레이저 glow 동기화: 총구 glow를 laser_beam 자식으로(BuildLaserPrefab), action의 옛 flare 제거
	// (LaserTipRebuild.BuildAction), hit 코어 지속형(Build) → 프리뷰 → 번들
	[MenuItem("MOE/Laser Glow Sync (all steps)")]
	public static void LaserGlowSync()
	{
		if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
		BuildLaserPrefab.Build();
		LaserTipRebuild.BuildAction();
		Build();
		Preview();
		LaserTipRebuild.BuildBundles();
		Debug.Log("[FxSet] LASER GLOW SYNC DONE");
	}

	// 번들 빌드 없이 빌드 + 프리뷰만 (튜닝 반복용)
	public static void BuildAndPreview()
	{
		Build();
		Preview();
		Debug.Log("[FxSet] BUILD+PREVIEW DONE");
	}

	// 레이저 부속만(명중·액션) 다시 빌드 — 424 쪽은 건드리지 않음 (RefFixFx)
	internal static void BuildLaserParts()
	{
		Dir(OUT); Dir(DERIVED); Dir(MATD);
		BuildLaserHit(GrayMat("max_bullet_fire_04"));
		BuildLaserAction();
		AssetDatabase.SaveAssets();
	}

	public static void Build()
	{
		Dir(OUT); Dir(DERIVED); Dir(MATD);
		Material crescentGray = GrayMat("max_bullet_fire_04");

		BuildMissileHit();
		// Superseded 424_missile_attack_hit_alt is intentionally no longer emitted.
		BuildLaserHit(crescentGray);
		BuildMissileAction(GrayMat("max_particle_02"));
		BuildLaserAction();
		AssetDatabase.SaveAssets();
	}

	// ---------------------------------------------------------------- 424 명중 (b)
	static void BuildMissileHit()
	{
		GameObject src = Object.Instantiate(Load(SRC + "death_suit.prefab"));
		Transform fe = src.transform.Find("fireExplosion");
		fe.parent = null;
		Object.DestroyImmediate(src);
		GameObject root = fe.gameObject;
		root.name = "424_missile_attack_hit";
		root.transform.position = Vector3.zero;
		root.transform.rotation = Quaternion.identity;

		// 중심 섬광(루트 PS) 추가 축소
		ParticleSystem flash = root.GetComponent<ParticleSystem>();
		if (flash != null) flash.startSize *= MISSILE_FLASH_EXTRA;

		ScaleHierarchy(root, MISSILE_HIT_K);
		Save(Pull(root, "424_missile_attack_hit"), "424_missile_attack_hit");
	}

	// ---------------------------------------------------------------- 784 명중 재색 (a)
	static void BuildRecolorHit(string name, float k, Color col, Material exp, Material star, Material crescent)
	{
		GameObject root = Rehome(Load(SRC + "784_bullet_attack_hit.prefab"), name);
		foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
		{
			ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
			string t = r.sharedMaterial != null && r.sharedMaterial.mainTexture != null ? r.sharedMaterial.mainTexture.name : "";
			if (t.StartsWith("aw_explosion_05")) r.sharedMaterial = exp;
			else if (t.StartsWith("max_particle_02")) r.sharedMaterial = star;
			else if (t.StartsWith("max_bullet_fire_04")) r.sharedMaterial = crescent;
			ps.startColor = col;
		}
		ScaleHierarchy(root, k);
		Save(Pull(root, name), name);
	}

	// ---------------------------------------------------------------- 1184 레이저 명중 (2026-10-01 v2)
	// 784_bullet_attack_hit 구조 그대로, 텍스처만 같은 모양의 원본 파랑 변형으로 교체(Start Color 흰색 = 원색):
	//   Particle_01 aw_explosion_05(분홍 4x4 폭발) → aw_explosion_03(파랑)
	//   Particle_02 max_particle_02(분홍 십자 섬광) → max_particle_01(파랑)
	//   z1          max_bullet_fire_04(초승달)     → 파랑 원본 없음 → 회색 파생 × BLUE
	// + rays  shockwave02_01(흰 방사 줄기, 원본 픽시 궁극기 텍스처) = 인게임 레이저 명중의 방사형 섬광
	// + core  glow_blue_001 / halo glow_ball3_blue
	// 레이저 hit는 빔 시작 프레임에 생기고 빔 끝 프레임에 게임이 지우므로(파일 머리말 타이밍), 빔 동안 보여야 하는
	// 십자 섬광·방사 줄기·코어·후광은 지속 방출. duration ≤1.0s 비루프 = 빔(≈0.63s+프레임)보다 길고,
	// 혹시 안 지워져도 스스로 멈춤.
	static void BuildLaserHit(Material crescentGray)
	{
		const string name = "1184_beam_attack_hit";
		Material exp = VariantMat("aw_explosion_03", "aw_explosion_05");
		Material star = VariantMat("max_particle_01", "max_particle_02");
		GameObject root = Rehome(Load(SRC + "784_bullet_attack_hit.prefab"), name);
		foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
		{
			ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
			string t = r.sharedMaterial != null && r.sharedMaterial.mainTexture != null ? r.sharedMaterial.mainTexture.name : "";
			if (t.StartsWith("aw_explosion_05")) { r.sharedMaterial = exp; ps.startColor = Color.white; }
			else if (t.StartsWith("max_bullet_fire_04")) { r.sharedMaterial = crescentGray; ps.startColor = BLUE; }
			else if (t.StartsWith("max_particle_02"))
			{
				r.sharedMaterial = star;
				ps.startColor = Color.white;
				// 원본은 0.1s 동안만 깜빡임(rate 20 × 수명 0.05) → 빔 내내 깜빡이도록 방출 구간만 연장
				SerializedObject so = new SerializedObject(ps);
				so.FindProperty("lengthInSec").floatValue = 0.9f;
				so.ApplyModifiedProperties();
			}
		}
		ScaleHierarchy(root, LASER_HIT_K);
		GameObject top = Pull(root, name);
		Transform at = root.transform;   // 부속도 당겨진 위치에 (Local 스케일 모드라 부모 k배 무시)

		// 2026-11-12: the shockwave02_01 "rays" fan is gone. The original laser hits (ref_8, ref_10) show only a few
		// thin cross spikes (= Particle_02 max_particle), never the soft radial fan this layer drew.
		ParticleSystem core = NewPS(at, "core", Mat("glow_blue_001"));
		core.startLifetime = 0.12f; core.startSize = 0.55f; core.maxParticles = 16;
		core.startColor = BLUE_CORE;
		Sustain(core, 40f);
		SerializedObject cso = new SerializedObject(core);
		SetRandomConst(cso, "InitialModule.startRotation", 0f, 6.2831853f);
		cso.ApplyModifiedProperties();

		ParticleSystem halo = NewPS(at, "halo", Mat("glow_ball3_blue"));
		halo.startLifetime = 0.15f; halo.startSize = 1.2f; halo.maxParticles = 16;
		Sustain(halo, 20f);
		halo.startColor = new Color(1f, 1f, 1f, 0.45f);

		foreach (ParticleSystem ps in new ParticleSystem[] { core, halo })
		{
			SerializedObject so = new SerializedObject(ps);
			so.FindProperty("scalingMode").intValue = 1;
			so.ApplyModifiedProperties();
		}
		Save(top, name);
	}

	// 버스트 1(첫 프레임부터 보이게) + rate 지속 방출 (duration은 NewPS의 1.0s 비루프)
	internal static void Sustain(ParticleSystem ps, float rate)
	{
		ParticleSystem.EmissionModule em = ps.emission;
		em.rate = new ParticleSystem.MinMaxCurve(rate);
		em.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 1) });
	}

	// ---------------------------------------------------------------- 424 발사 섬광
	// CreateEffect_Parent(발사점) 로컬 원점. 발사점 +Z = 발사 방향(거의 수직, Fix424FirePoints).
	static void BuildMissileAction(Material starGray)
	{
		GameObject root = new GameObject("424_missile_attack_action");

		ParticleSystem flash = NewPS(root.transform, "flash", Mat("simpleFlashAdd_01_"));
		Burst(flash, 0f, 1); flash.startLifetime = 0.12f; flash.startSize = 0.8f;
		SizeCurve(flash, AnimationCurve.Linear(0f, 1f, 1f, 0.4f));
		Fade(flash, new Color(1f, 0.85f, 0.55f, 1f), 1f);

		ParticleSystem star = NewPS(root.transform, "star", starGray);
		Burst(star, 0f, 1); star.startLifetime = 0.08f; star.startSize = 1.1f;
		Fade(star, new Color(1f, 0.8f, 0.5f, 1f), 1f);

		// 역화: back fire02 스트레치(미사일 불꽃과 같은 재질), 발사 방향 반대로 뻗음
		Material flame = AssetDatabase.LoadAssetAtPath<Material>("Assets/missile/Materials/missile_flame.mat");
		if (flame == null) throw new System.Exception("[FxSet] missing missile_flame.mat");
		ParticleSystem blast = NewPS(root.transform, "backblast", flame);
		Burst(blast, 0f, 1); blast.startLifetime = 0.15f; blast.startSize = 0.32f; blast.startSpeed = 0.01f;
		ParticleSystemRenderer br = blast.GetComponent<ParticleSystemRenderer>();
		br.renderMode = ParticleSystemRenderMode.Stretch; br.lengthScale = 2.4f; br.velocityScale = 0f;
		ParticleSystem.TextureSheetAnimationModule bt = blast.textureSheetAnimation;
		bt.enabled = true; bt.numTilesX = 4; bt.numTilesY = 1; bt.cycleCount = 1;
		Fade(blast, Color.white, 1f);

		// 연기: smoke01(Alpha Blended) 월드 공간 — 발사점이 움직여도 제자리에 남아 흩어짐
		ParticleSystem smoke = NewPS(root.transform, "smoke", Mat("smoke01"));
		smoke.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);   // +Z = 발사 반대(역화 방향)
		smoke.simulationSpace = ParticleSystemSimulationSpace.World;
		Burst(smoke, 0.02f, 8); smoke.maxParticles = 12;
		SerializedObject so = new SerializedObject(smoke);
		SetRandomConst(so, "InitialModule.startLifetime", 0.45f, 0.8f);
		SetRandomConst(so, "InitialModule.startSpeed", 0.5f, 1.4f);
		SetRandomConst(so, "InitialModule.startSize", 0.3f, 0.5f);
		SetRandomConst(so, "InitialModule.startRotation", 0f, 6.2831853f);
		so.ApplyModifiedProperties();
		ParticleSystem.ShapeModule ss = smoke.shape; ss.enabled = true; ss.shapeType = ParticleSystemShapeType.Cone; ss.angle = 40f; ss.radius = 0.05f;
		SizeCurve(smoke, AnimationCurve.Linear(0f, 1f, 1f, 2.2f));
		Fade(smoke, new Color(0.85f, 0.85f, 0.85f, 0.75f), 0.75f);

		foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
		{
			SerializedObject s = new SerializedObject(ps);
			s.FindProperty("scalingMode").intValue = 1;   // Local: 발사점(부모) 스케일 무시
			s.ApplyModifiedProperties();
		}
		Save(root, "424_missile_attack_action");
	}

	// ---------------------------------------------------------------- 1184 레이저 액션 부속
	// 기존 flare는 그대로. 빔 몸통과 겹치는 연속 줄기는 두께 불일치의 원인이었으므로(09-25),
	// 속도선은 발사 순간 1회 버스트 + 총구 근처(≤2u)에서 소멸.
	static void BuildLaserAction()
	{
		GameObject asset = Load(LASER_ACTION);
		GameObject inst = PrefabUtility.InstantiatePrefab(asset) as GameObject;
		foreach (string n in new string[] { "ring", "lines" })
		{
			Transform old = inst.transform.Find(n);
			if (old != null) Object.DestroyImmediate(old.gameObject);
		}

		ParticleSystem ring = NewPS(inst.transform, "ring", Mat("glowring02"));
		Burst(ring, 0f, 1); ring.startLifetime = 0.22f; ring.startSize = 0.9f;
		SizeCurve(ring, AnimationCurve.EaseInOut(0f, 0.25f, 1f, 1f));
		Fade(ring, new Color(0.6f, 0.7f, 1f, 1f), 1f);   // 2026-11-12: H203 -> H225

		ParticleSystem lines = NewPS(inst.transform, "lines", LineMat());
		lines.transform.localPosition = new Vector3(0f, 0f, 0.7f);   // 스트레치는 뒤로 뻗으므로 줄기 길이만큼 앞에서 시작
		Burst(lines, 0.02f, 8); lines.maxParticles = 16;
		SerializedObject so = new SerializedObject(lines);
		SetRandomConst(so, "InitialModule.startLifetime", 0.1f, 0.18f);
		SetRandomConst(so, "InitialModule.startSpeed", 5f, 8f);
		SetRandomConst(so, "InitialModule.startSize", 0.04f, 0.06f);
		so.ApplyModifiedProperties();
		ParticleSystem.ShapeModule sh = lines.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 25f; sh.radius = 0.08f;
		ParticleSystem.TextureSheetAnimationModule ts = lines.textureSheetAnimation;
		ts.enabled = true; ts.numTilesX = 1; ts.numTilesY = 4; ts.cycleCount = 1;
		ParticleSystemRenderer lr = lines.GetComponent<ParticleSystemRenderer>();
		lr.renderMode = ParticleSystemRenderMode.Stretch; lr.lengthScale = 11f; lr.velocityScale = 0f;
		Fade(lines, new Color(0.7f, 0.775f, 1f, 1f), 1f);   // 2026-11-12: H200 -> H225

		PrefabUtility.ReplacePrefab(inst, asset, ReplacePrefabOptions.ConnectToPrefab);
		Object.DestroyImmediate(inst);
		Debug.Log("[FxSet] 1184_beam_attack_action: flare + ring + lines");
	}

	// ================================================================ helpers
	internal static GameObject Load(string p)
	{
		GameObject g = AssetDatabase.LoadAssetAtPath<GameObject>(p);
		if (g == null) throw new System.Exception("[FxSet] missing " + p);
		return g;
	}

	internal static void Dir(string d)
	{
		if (!Directory.Exists(d)) { Directory.CreateDirectory(d); AssetDatabase.Refresh(); }
	}

	internal static Material Mat(string name)
	{
		Material m = AssetDatabase.LoadAssetAtPath<Material>(MAT + name + ".mat");
		if (m == null) throw new System.Exception("[FxSet] missing material " + name);
		return m;
	}

	static readonly Color STANDARD_TINT = new Color(0.5f, 0.5f, 0.5f, 0.5f);
	static readonly Color DARK_UNDERLAY_TINT = new Color(0f, 0f, 0f, 0.5f);

	static bool IsOriginal4x4ExplosionTex(string texName)
	{
		if (string.IsNullOrEmpty(texName)) return false;
		return texName.StartsWith("aw_explosion_03")
			|| texName.StartsWith("aw_explosion_04")
			|| texName.StartsWith("aw_explosion_05");
	}

	static bool IsAlphaBlendedFx(string texName, Material srcMat)
	{
		if (srcMat != null && srcMat.name == "sword_02alpha") return true;
		if (srcMat != null && srcMat.name.EndsWith("_add")) return false;
		if (string.IsNullOrEmpty(texName)) return false;
		return texName.StartsWith("smoke")
			|| texName.StartsWith("smokyRing")
			|| texName.StartsWith("shockwave_a")
			|| texName.StartsWith("point_")
			|| texName.StartsWith("Real_Smoke");
	}

	internal static bool IsDarkUnderlay(Material m)
	{
		if (m == null) return false;
		if (m.name == "sword_02alpha") return true;
		if (m.HasProperty("_TintColor"))
		{
			Color c = m.GetColor("_TintColor");
			if (c.r <= 0.01f && c.g <= 0.01f && c.b <= 0.01f && Mathf.Abs(c.a - 0.5f) < 0.05f) return true;
		}
		return false;
	}

	internal static string StandardShaderFor(string texName, Material srcMat)
	{
		if (IsOriginal4x4ExplosionTex(texName)) return "Particles/Additive (Soft)";
		if (IsAlphaBlendedFx(texName, srcMat)) return "Particles/Alpha Blended";
		return "Particles/Additive";
	}

	internal static Material LoadOrCreateParticleMat(string mp, Texture tex, string shaderName, Color tint)
	{
		Shader sh = Shader.Find(shaderName);
		if (sh == null) throw new System.Exception("[FxSet] missing shader " + shaderName);
		string dir = Path.GetDirectoryName(mp);
		if (!string.IsNullOrEmpty(dir)) Dir(dir);

		Material m = AssetDatabase.LoadAssetAtPath<Material>(mp);
		if (m == null)
		{
			m = new Material(sh);
			AssetDatabase.CreateAsset(m, mp);
		}
		m.shader = sh;
		if (tex != null) m.mainTexture = tex;
		if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", tint);
		EditorUtility.SetDirty(m);
		return m;
	}

	internal static void ConfigureFxTextureImporter(string texPath, bool forceAlpha)
	{
		TextureImporter ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
		if (ti == null) return;
		ti.textureType = TextureImporterType.Advanced;
		ti.mipmapEnabled = false;
		bool hasAlpha = forceAlpha || ti.DoesSourceTextureHaveAlpha();
		ti.alphaIsTransparency = hasAlpha;
		int maxSize = Mathf.Clamp(ti.maxTextureSize > 0 ? Mathf.Min(ti.maxTextureSize, 256) : 256, 32, 256);
		ti.maxTextureSize = maxSize;
		TextureImporterFormat fmt = hasAlpha ? TextureImporterFormat.ETC2_RGBA8 : TextureImporterFormat.ETC_RGB4;
		ti.textureFormat = fmt;
		ti.SetPlatformTextureSettings("Android", maxSize, fmt);
		ti.SaveAndReimport();
	}

	// Flare_Line_white: standardized Particles/Additive with _TintColor 0.5
	static Material LineMat()
	{
		string mp = MATD + "Flare_Line_white_.mat";
		Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(TEX + "Flare_Line_white.png");
		if (t == null) throw new System.Exception("[FxSet] Flare_Line_white.png not copied into " + TEX);
		return LoadOrCreateParticleMat(mp, t, "Particles/Additive", STANDARD_TINT);
	}

	// Load-or-create variant material using standardized builtin particle shaders.
	internal static Material VariantMat(string texName, string cloneFrom)
	{
		string mp = MATD + texName + ".mat";
		Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TEX + texName + ".png");
		if (tex == null) throw new System.Exception("[FxSet] missing texture " + TEX + texName + ".png");
		Material src = null;
		if (cloneFrom != null)
			foreach (string g in AssetDatabase.FindAssets("t:Material", new string[] { "Assets/fx_battle/Material" }))
			{
				string gp = AssetDatabase.GUIDToAssetPath(g);
				if (gp.Contains("/color_laser/") || gp.Contains("/derived/")) continue;
				Material c = AssetDatabase.LoadAssetAtPath<Material>(gp);
				if (c != null && c.mainTexture != null && c.mainTexture.name == cloneFrom) { src = c; break; }
			}
		string shName = StandardShaderFor(texName, src);
		Color tint = IsDarkUnderlay(src) ? DARK_UNDERLAY_TINT : STANDARD_TINT;
		Material m = LoadOrCreateParticleMat(mp, tex, shName, tint);
		Debug.Log("[FxSet] variant " + texName + " -> " + shName);
		return m;
	}

	// Grayscale derived texture + Android ETC texture importer + standardized material
	internal static Material GrayMat(string texName)
	{
		string mp = MATD + texName + "_gray.mat";
		string srcTex = TEX + texName + ".png";
		string dstTex = DERIVED + texName + "_gray.png";
		Texture2D t = new Texture2D(2, 2);
		t.LoadImage(File.ReadAllBytes(srcTex));
		Color32[] px = t.GetPixels32();
		bool hasAlpha = false;
		for (int i = 0; i < px.Length; i++)
		{
			if (px[i].a < 255) hasAlpha = true;
			byte v = (byte)Mathf.Max(px[i].r, Mathf.Max(px[i].g, px[i].b));
			px[i] = new Color32(v, v, v, px[i].a);
		}
		t.SetPixels32(px);
		File.WriteAllBytes(dstTex, t.EncodeToPNG());
		AssetDatabase.ImportAsset(dstTex);
		TextureImporter si = (TextureImporter)AssetImporter.GetAtPath(srcTex);
		TextureImporter di = (TextureImporter)AssetImporter.GetAtPath(dstTex);
		if (si != null && di != null)
		{
			di.wrapMode = si.wrapMode;
			di.filterMode = si.filterMode;
		}
		ConfigureFxTextureImporter(dstTex, hasAlpha);

		Material src = null;
		foreach (string g in AssetDatabase.FindAssets("t:Material", new string[] { "Assets/fx_battle/Material" }))
		{
			Material c = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
			if (c != null && c.mainTexture != null && c.mainTexture.name.StartsWith(texName)) { src = c; break; }
		}
		string shName = StandardShaderFor(texName, src);
		Color tint = IsDarkUnderlay(src) ? DARK_UNDERLAY_TINT : STANDARD_TINT;
		Material m = LoadOrCreateParticleMat(mp, AssetDatabase.LoadAssetAtPath<Texture2D>(dstTex), shName, tint);
		Debug.Log("[FxSet] gray " + texName + " -> " + shName + (hasAlpha ? " ETC2_RGBA8" : " ETC_RGB4"));
		return m;
	}

	internal static ParticleSystem NewPS(Transform parent, string name, Material m)
	{
		GameObject g = new GameObject(name);
		g.transform.parent = parent;
		g.transform.localPosition = Vector3.zero;
		g.transform.localRotation = Quaternion.identity;
		g.transform.localScale = Vector3.one;
		ParticleSystem ps = g.AddComponent<ParticleSystem>();
		ps.loop = false;
		ps.playOnAwake = true;
		ps.startSpeed = 0f;
		ps.startColor = Color.white;
		ps.maxParticles = 8;
		ps.simulationSpace = ParticleSystemSimulationSpace.Local;
		SerializedObject so = new SerializedObject(ps);
		so.FindProperty("lengthInSec").floatValue = 1f;
		so.ApplyModifiedProperties();
		ParticleSystem.EmissionModule em = ps.emission;
		em.enabled = true;
		em.rate = new ParticleSystem.MinMaxCurve(0f);
		ParticleSystem.ShapeModule sh = ps.shape;
		sh.enabled = false;
		ParticleSystemRenderer r = g.GetComponent<ParticleSystemRenderer>();
		r.sharedMaterial = m;
		r.renderMode = ParticleSystemRenderMode.Billboard;
		r.maxParticleSize = 1f;
		return ps;
	}

	internal static void Burst(ParticleSystem ps, float t, short n)
	{
		ParticleSystem.EmissionModule em = ps.emission;
		em.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(t, n) });
	}

	internal static void SizeCurve(ParticleSystem ps, AnimationCurve c)
	{
		ParticleSystem.SizeOverLifetimeModule s = ps.sizeOverLifetime;
		s.enabled = true;
		s.size = new ParticleSystem.MinMaxCurve(1f, c);
	}

	// Start Color = col, 수명 동안 알파 a → 0
	internal static void Fade(ParticleSystem ps, Color col, float a)
	{
		ps.startColor = col;
		ParticleSystem.ColorOverLifetimeModule c = ps.colorOverLifetime;
		c.enabled = true;
		Gradient g = new Gradient();
		g.SetKeys(new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
		          new GradientAlphaKey[] { new GradientAlphaKey(a, 0f), new GradientAlphaKey(a, 0.35f), new GradientAlphaKey(0f, 1f) });
		c.color = new ParticleSystem.MinMaxGradient(g);
	}

	// 모든 PS를 Hierarchy 스케일로 전환하고 루트를 k배. 중력은 변환 스케일을 안 받으므로 직접 k배.
	internal static void ScaleHierarchy(GameObject root, float k)
	{
		foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
		{
			SerializedObject so = new SerializedObject(ps);
			so.FindProperty("scalingMode").intValue = 0;
			SerializedProperty g = so.FindProperty("InitialModule.gravityModifier");
			if (g != null) g.floatValue *= k;
			so.ApplyModifiedProperties();
		}
		root.transform.localScale = Vector3.one * k;
	}

	internal static void SetRandomConst(SerializedObject so, string path, float min, float max)
	{
		so.FindProperty(path + ".minMaxState").intValue = 3;
		so.FindProperty(path + ".scalar").floatValue = max;
		so.FindProperty(path + ".minCurve").animationCurveValue = AnimationCurve.Linear(0f, min / max, 1f, min / max);
		so.FindProperty(path + ".maxCurve").animationCurveValue = AnimationCurve.Linear(0f, 1f, 1f, 1f);
	}

	// fx를 name 루트의 자식으로 넣고 -Z(공격자 쪽)로 HIT_PULL 당김
	internal static GameObject Pull(GameObject fx, string name)
	{
		GameObject top = new GameObject(name);
		fx.name = "fx";
		fx.transform.SetParent(top.transform, false);
		fx.transform.localPosition = new Vector3(0f, 0f, -HIT_PULL);
		return top;
	}

	// 원본 루트에는 게임 스크립트(CEEffectDeadTime·사운드 등)가 붙어 있는데 이 셸에 없어 Missing.
	// 컴포넌트 배열을 직접 지우면 고아 객체가 남아 씬 정리 때 에디터가 죽는다(5.3) →
	// 새 빈 루트로 자식만 옮기고 원본 루트는 통째로 파괴.
	internal static GameObject Rehome(GameObject prefab, string name)
	{
		GameObject src = Object.Instantiate(prefab);
		GameObject root = new GameObject(name);
		while (src.transform.childCount > 0) src.transform.GetChild(0).SetParent(root.transform, false);
		Object.DestroyImmediate(src);
		foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
		{
			if (ps.maxParticles > 256) ps.maxParticles = 256;
		}
		return root;
	}

	internal static void Save(GameObject root, string name)
	{
		foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
		{
			if (ps.maxParticles > 256) ps.maxParticles = 256;
		}
		string p = OUT + name + ".prefab";
		PrefabUtility.CreatePrefab(p, root);
		Object.DestroyImmediate(root);
		AssetImporter ai = AssetImporter.GetAtPath(p);
		ai.assetBundleName = BUNDLE;
		ai.SaveAndReimport();
		GameObject chk = Load(p);
		string log = "[FxSet] SAVED " + p + " scale=" + chk.transform.localScale.x;
		foreach (ParticleSystem ps in chk.GetComponentsInChildren<ParticleSystem>(true))
		{
			ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
			log += "\n   " + ps.name + " mat=" + (r.sharedMaterial == null ? "NULL" : r.sharedMaterial.name + "/" + r.sharedMaterial.shader.name)
				+ " life=" + ps.startLifetime + " size=" + ps.startSize + " col=" + ps.startColor;
		}
		foreach (Component c in chk.GetComponentsInChildren<Component>(true))
			if (c == null) log += "\n   !! missing script remains";
		Debug.Log(log);
	}

	// ================================================================ preview
	public static void Preview()
	{
		float[] hitT = { 0.03f, 0.1f, 0.2f, 0.35f, 0.6f };
		foreach (string n in new string[] { "424_missile_attack_hit", "1184_beam_attack_hit" })
			foreach (float t in hitT) HitFrame(Load(OUT + n + ".prefab"), n, t, Vector3.forward);
		// 공격자가 카메라 반대편(+Z)에 있을 때 = 가장 가려지는 경우
		foreach (float t in hitT) HitFrame(Load(OUT + "424_missile_attack_hit.prefab"), "424_missile_attack_hit_far", t, Vector3.back);
		foreach (float t in hitT) HitFrame(Load(SRC + "784_bullet_attack_hit.prefab"), "784_bullet_attack_hit(orig)", t, Vector3.forward);
		foreach (float t in new float[] { 0.02f, 0.06f, 0.12f, 0.25f, 0.5f }) MissileActionFrame(t);
		foreach (float t in new float[] { 0.02f, 0.1f, 0.35f, 0.6f, 0.7f }) LaserTimelineFrame(t);
		GlowScaleCheck();
	}

	static void HitFrame(GameObject prefab, string tag, float t, Vector3 fwd)
	{
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		Stage(true);
		GameObject e = Object.Instantiate(prefab);
		e.transform.position = new Vector3(0f, 0.84f, 0f);
		e.transform.forward = fwd;   // 공격자→피격 방향
		Sim(e, t);
		Shot(tag + "_t" + t.ToString("F2"), new Vector3(3.2f, 4.6f, -3.2f), new Vector3(0f, 0.7f, 0f), 30f);
	}

	static void MissileActionFrame(float t)
	{
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		Stage(false);
		GameObject suit = Pose("Assets/424suit/GameObject/prefab_model_fixed.prefab", "suit_attack_action", 0.2f);
		GameObject fx = Load(OUT + "424_missile_attack_action.prefab");
		foreach (string n in new string[] { "fire_point_001", "fire_point_002" })
		{
			Transform fp = FindDeep(suit.transform, n);
			GameObject e = Object.Instantiate(fx);
			e.transform.parent = fp;                     // CreateEffect_Parent(IsLocal)
			e.transform.localPosition = Vector3.zero;
			e.transform.localEulerAngles = Vector3.zero;
			Sim(e, t);
		}
		Shot("424_missile_attack_action_t" + t.ToString("F2"), new Vector3(3.2f, 4.6f, -3.2f), new Vector3(0f, 0.9f, 0f), 30f);
	}

	// 빔 루트 스케일은 Start에서 z=0, 도달 동안 0→10으로 변한다 → 자식 muzzle_glow(World/Local 스케일)가
	// 그 스케일과 무관하게 같은 위치·크기로 나오는지 확인
	static void GlowScaleCheck()
	{
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		string log = "[FxSet] muzzle_glow vs beam scale:";
		foreach (float z in new float[] { 0f, 2.5f, 10f })
		{
			GameObject b = Object.Instantiate(Load("Assets/laser/laser_beam.prefab"));
			b.transform.position = new Vector3(1f, 1f, 1f);
			b.transform.localScale = new Vector3(1f, 1f, z);
			ParticleSystem ps = b.GetComponentInChildren<ParticleSystem>();
			ps.Simulate(0.05f, false, true);
			ParticleSystem.Particle[] buf = new ParticleSystem.Particle[ps.maxParticles];
			int n = ps.GetParticles(buf);
			log += "  z=" + z + ": n=" + n + (n > 0 ? " pos=" + buf[0].position + " size=" + buf[0].GetCurrentSize(ps) : "");
			Object.DestroyImmediate(b);
		}
		Debug.Log(log);
	}

	// 런타임 타이밍 재현: 빔 = 도달 0.08s 동안 길이 0→10, 0.63s에 빔·hit 동시 파괴(자식 glow 포함).
	// 표적 대역은 정면 3칸.
	const float LASER_END = 0.08f + 0.10f + 0.45f;
	static void LaserTimelineFrame(float t)
	{
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		Stage(false);
		GameObject u = GameObject.CreatePrimitive(PrimitiveType.Capsule);
		u.transform.position = new Vector3(0f, 0.7f, 3f);
		u.transform.localScale = new Vector3(0.6f, 0.7f, 0.6f);
		Material um = new Material(Shader.Find("Unlit/Color"));
		um.color = new Color(0.35f, 0.38f, 0.45f);
		u.GetComponent<Renderer>().sharedMaterial = um;

		GameObject suit = Pose("Assets/1184suit/GameObject/1184_model 1.prefab", null, 0.3f);
		GameObject laser = Load("Assets/laser/laser_beam.prefab");
		GameObject fx = Load(LASER_ACTION);
		bool alive = t < LASER_END;
		foreach (string n in new string[] { "Point001", "Point002" })
		{
			Transform tip = FindDeep(suit.transform, n);
			if (alive)
			{
				GameObject b = Object.Instantiate(laser);
				b.transform.position = tip.position;
				b.transform.rotation = Quaternion.LookRotation(Vector3.forward);
				b.transform.localScale = new Vector3(1f, 1f, Mathf.Min(t / 0.08f, 1f) * 10f);
				Sim(b, t);
			}
			GameObject e = Object.Instantiate(fx);         // CreateEffect_Forward(스냅 +Z)
			e.transform.position = tip.position;
			e.transform.forward = Vector3.forward;
			Sim(e, t);
		}
		if (alive)
		{
			GameObject h = Object.Instantiate(Load(OUT + "1184_beam_attack_hit.prefab"));
			h.transform.position = new Vector3(0f, 0.84f, 3f);
			h.transform.forward = Vector3.forward;
			Sim(h, t);
		}
		Shot("1184_laser_timeline_t" + t.ToString("F2"), new Vector3(4.2f, 5.2f, -2.2f), new Vector3(0f, 0.7f, 1.6f), 38f);
	}

	internal static GameObject Pose(string path, string state, float t)
	{
		GameObject suit = (GameObject)Object.Instantiate(Load(path));
		suit.transform.position = Vector3.zero;
		suit.transform.rotation = Quaternion.identity;
		suit.transform.localScale = Vector3.one * 1.4f;
		if (state != null)
		{
			Animator an = suit.GetComponent<Animator>();
			an.Rebind(); an.Play(state, 0, t); an.Update(0f); an.Update(0.05f);
		}
		else
		{
			AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/1184suit/AnimationClip/suit_attack_action.anim");
			if (clip != null) clip.SampleAnimation(suit, t);
		}
		return suit;
	}

	internal static void Sim(GameObject e, float t)
	{
		foreach (ParticleSystem ps in e.GetComponentsInChildren<ParticleSystem>(true))
			ps.Simulate(t, false, true);
	}

	internal static void Stage(bool dummy)
	{
		GameObject lightGo = new GameObject("light");
		Light lt = lightGo.AddComponent<Light>();
		lt.type = LightType.Directional;
		lt.intensity = 1.0f;
		lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
		Material floor = new Material(Shader.Find("Unlit/Color"));
		floor.color = new Color(0.16f, 0.18f, 0.2f);
		Quad(floor, new Vector3(0f, 0f, 1f), new Vector3(8f, 8f, 1f));
		Material grid = new Material(Shader.Find("Unlit/Color"));
		grid.color = new Color(0.3f, 0.33f, 0.36f);
		for (int i = -4; i <= 4; i++)
		{
			Quad(grid, new Vector3(i - 0.5f, 0.001f, 1f), new Vector3(0.02f, 8f, 1f));
			Quad(grid, new Vector3(0f, 0.001f, i + 0.5f), new Vector3(8f, 0.02f, 1f));
		}
		if (dummy)
		{
			GameObject u = GameObject.CreatePrimitive(PrimitiveType.Capsule);   // 1.4u 높이 표적 대역
			u.transform.position = new Vector3(0f, 0.7f, 0f);
			u.transform.localScale = new Vector3(0.6f, 0.7f, 0.6f);
			Material um = new Material(Shader.Find("Unlit/Color"));
			um.color = new Color(0.35f, 0.38f, 0.45f);
			u.GetComponent<Renderer>().sharedMaterial = um;
		}
	}

	internal static void Quad(Material m, Vector3 p, Vector3 s)
	{
		GameObject b = GameObject.CreatePrimitive(PrimitiveType.Quad);
		b.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
		b.transform.position = p;
		b.transform.localScale = s;
		b.GetComponent<Renderer>().sharedMaterial = m;
	}

	internal static void Shot(string name, Vector3 from, Vector3 at, float fov, string dir = PREVIEW_DIR)
	{
		GameObject cg = new GameObject("cam");
		Camera cam = cg.AddComponent<Camera>();
		cam.clearFlags = CameraClearFlags.SolidColor;
		cam.backgroundColor = new Color(0.1f, 0.11f, 0.13f);
		cam.fieldOfView = fov;
		cam.nearClipPlane = 0.05f;
		cam.farClipPlane = 100f;
		cg.transform.position = from;
		cg.transform.LookAt(at);
		RenderTexture rt = new RenderTexture(480, 360, 24, RenderTextureFormat.ARGB32);
		cam.targetTexture = rt;
		cam.Render();
		RenderTexture.active = rt;
		Texture2D tex = new Texture2D(480, 360, TextureFormat.RGB24, false);
		tex.ReadPixels(new Rect(0, 0, 480, 360), 0, 0);
		tex.Apply();
		RenderTexture.active = null;
		cam.targetTexture = null;
		if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
		File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
		Object.DestroyImmediate(rt);
		Object.DestroyImmediate(cg);
	}

	internal static Transform FindDeep(Transform t, string n)
	{
		if (t.name == n) return t;
		for (int i = 0; i < t.childCount; i++)
		{
			Transform r = FindDeep(t.GetChild(i), n);
			if (r != null) return r;
		}
		return null;
	}
}
