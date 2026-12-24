// ============================================================================
// MOE > Purple Laser + Knockback FX (all steps) — 라비(1184) 보라 레이저·넉백 이펙트 (2026-10-06)
// ============================================================================
// 사용자 지정 원본 텍스처(source_trove 픽시 번들 → fx_battle/Texture2D):
//   laser_low_hp_boom_action (라비)  보라 레이저 원통(64x64 가로 막대) — 스킬 아이콘 laser_hp_boom_attack /
//                                    pixie_laby_ultimate 의 보라 볼트
//   aw_explosion_05                  보라(분홍) 원형 폭발 4x4 = 원본 784_bullet_attack_hit 의 주 텍스처
//   shockwave02_02 (라비 등)         흰 방사 줄기
//   dust_star04                      주황 별 섬광
//   FireBall_01 (아미·카나)          주황 화염 4x4 (반복 화염 — 크기 성장으로 폭발을 만든다)
// 프리팹(fx_battle/Custom, 번들 effects):
//   purple_laser       CEBattleWeaponMissile 투사체. 발사점마다 BOLT_COUNT발 × 발사점 2(Point001/002) = 10발을
//                      BOLT_PROCEED 초 동안(간격 = m_FireProceedTime / m_FireCount, CEWeaponFire.IFLLNIOAOLM),
//                      미사일과 같은 꺾임 곡선(CEWeaponFire.NIFPLLDGONH)으로 날린다.
//                      몸체 = Local 공간 Stretched Billboard 1장(미사일 불꽃 레시피): 진행 방향으로 눕고 카메라를 향함.
//   purple_laser_hit   784_bullet_attack_hit 원본 그대로(보라 aw_explosion_05) + 공격자 쪽 당김. 볼트 1발마다 1개.
//   purple_laser_heavy 넉백용 굵은 볼트(발사점마다 1발). 넉백 어빌리티는 마지막 탄에서만 넉백이 걸리고 그 전 탄은
//                      피격 이펙트·대미지가 없다(Unit.OANINHBDDHA의 FOONNHCDBMI 분기) → 10발 연사 대신 1발.
//   knockback_hit      충격파(shockwave02_02 방사 + shockwave07 지면 링 + smokyRing_01 먼지 링) + 화염(FireBall_01)
//                      + 별(dust_star04) + 섬광(simpleFlashAdd_01_)
// 스폰 규약(코드 확인):
//   미사일형: 매 탄 도착 → OnDamageEventMissile → OnVictim → 피격 PIHIDFODEDP → effect_hit (넉백형은 생략)
//   넉백: 마지막 탄 → ABPJGJCFIFA → CEBattleSkillKnockBack.Attack → 밀린 유닛이 충돌 칸에 닿으면
//         StartOnKnockbackFinish가 공격자 effect_hit를 CreateEffect_Forward(피격 center, 공격자→피격, 3s)로 생성.
//         밀 칸이 없으면(KNGPPLJCHAG()==0) 즉시 대미지만 들어가고 이펙트는 없다(원본 동작).
// 배치: Unity.exe -batchmode -quit -buildTarget android -projectPath <프로젝트> -executeMethod PurpleLaserFx.All
// 프리뷰 PNG: <프로젝트>/_preview_purple/
// ============================================================================
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// GUI가 프로젝트를 잡고 있을 때: Temp/arc_laser_autorun 파일이 있으면 다음 스크립트 리로드 후 ArcLaser 1회 실행
[InitializeOnLoad]
static class ArcLaserAutoRun
{
	static ArcLaserAutoRun()
	{
		if (!File.Exists("Temp/arc_laser_autorun")) return;
		File.Delete("Temp/arc_laser_autorun");
		EditorApplication.delayCall += PurpleLaserFx.ArcLaser;
	}
}

public class PurpleLaserFx
{
	const string PREVIEW_DIR = "_preview_purple";
	const string SUIT_1184 = "Assets/1184suit/GameObject/1184_model 1.prefab";

	// 레이저 연사: 발사점당 5발 × 2 = 10발, 1184 빔 지속(0.63s)과 같은 0.6s 동안
	const int BOLT_COUNT = 5;
	const float BOLT_PROCEED = 0.6f;
	const float BOLT_RND_X = 0.45f;      // 꺾임 방향 좌우 난수(미사일과 같은 식, 1.0 ≈ ±45°)
	const float BOLT_RND_Y = 0.35f;      // 상하 난수
	const float BOLT_STRENGTH = 1.2f;    // 꺾임 거리(엔진이 거리/2로 제한)
	const float BOLT_SPEED = 14f;        // iTween speed = 월드 u/s (3칸 ≈ 0.22s)
	const float BOLT_WIDTH = 0.5f;       // 텍스처 막대는 높이의 ~31% → 심 두께 ≈ 0.16u(+보라 번짐)
	const float BOLT_LENGTH = 1.2f;      // 원본 화면: 볼트 길이 ≈ 기체 키

	const float HEAVY_WIDTH = 0.75f;
	const float HEAVY_LENGTH = 1.6f;
	const float HEAVY_SPEED = 12f;

	// 11-14 arc_laser: 같은 볼트(laser_low_hp_boom_action)를 엔진 꺾임 곡선이 잘 보이게 — 상하 난수·꺾임 거리 크게,
	// 좌우는 작게. 몸체 크기 = 사용자 세팅 Start Size 1. 곡선 방향(위/아래)은 발사점 forward 기준 ±rndY 랜덤.
	const int ARC_COUNT = 3;
	const float ARC_PROCEED = 0.45f;
	const float ARC_RND_X = 0.15f;
	const float ARC_RND_Y = 0.6f;       // ≈ ±31°. 1.0(±45°)은 아래로 꺾인 탄이 바닥에 닿음(발사점 높이 ~1u)
	const float ARC_STRENGTH = 1.5f;    // 꺾임 거리(엔진 상한 = 거리/2)
	const float ARC_SPEED = 12f;
	const float ARC_WIDTH = 1f;
	const float ARC_LENGTH = 1.6f;

	// 넉백 폭발: 루트 = 피격 center(몸통 속). 지면 링은 center 아래로.
	const float KB_RING_Y = -0.62f;    // center 높이(×1.4) 실측 0.66~0.84 → 링은 지면 위 0.04~0.22
	const float KB_PULL = 0.3f;
	const float KB_LIFT = 0.2f;     // 화염 빌보드(반경 ~1.1)가 바닥에 잘리지 않게 살짝 위로

	[MenuItem("MOE/Purple Laser + Knockback FX (all steps)")]
	public static void All()
	{
		if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
		Build();
		Preview();
		LaserTipRebuild.BuildBundles();
		Debug.Log("[Purple] ALL DONE");
	}

	// arc_laser만 빌드·프리뷰·번들 (기존 purple 3종은 건드리지 않음)
	[MenuItem("MOE/Arc Laser (build + preview + bundles)")]
	public static void ArcLaser()
	{
		if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
		Material bolt = BattleFxSet.VariantMat("laser_low_hp_boom_action", null);
		BuildDefaultBolt("arc_laser", bolt, ARC_COUNT, ARC_PROCEED, ARC_RND_X, ARC_RND_Y, ARC_SPEED, ARC_STRENGTH);
		AssetDatabase.SaveAssets();
		foreach (int seed in new int[] { 11, 23 })
			foreach (float t in new float[] { 0.08f, 0.16f, 0.26f, 0.4f, 0.55f })
				VolleyFrame("arc_laser", t, 4f, seed);
		LaserTipRebuild.BuildBundles();
		Debug.Log("[Purple] ARC LASER DONE");
	}

	public static void BuildAndPreview()
	{
		Build();
		Preview();
		Debug.Log("[Purple] BUILD+PREVIEW DONE");
	}

	public static void Build()
	{
		BattleFxSet.Dir(BattleFxSet.OUT); BattleFxSet.Dir(BattleFxSet.MATD);
		Material bolt = BattleFxSet.VariantMat("laser_low_hp_boom_action", null);
		BuildBolt("purple_laser", bolt, BOLT_COUNT, BOLT_PROCEED, BOLT_RND_X, BOLT_RND_Y, BOLT_SPEED, BOLT_STRENGTH, BOLT_WIDTH, BOLT_LENGTH);
		BuildBolt("purple_laser_heavy", bolt, 1, 0.1f, 0.2f, 0.2f, HEAVY_SPEED, 1f, HEAVY_WIDTH, HEAVY_LENGTH);
		BuildPurpleHit();
		BuildKnockbackHit();
		AssetDatabase.SaveAssets();
		LogCenters();
	}

	// ---------------------------------------------------------------- 볼트 투사체
	static void BuildBolt(string name, Material m, int count, float proceed, float rndX, float rndY, float speed, float strength, float width, float length)
	{
		GameObject root = new GameObject(name);
		CEBattleWeaponMissile w = root.AddComponent<CEBattleWeaponMissile>();
		w.m_FireCount = count;
		w.m_FireProceedTime = proceed;
		w.m_FireAngleRandomX = rndX;
		w.m_FireAngleRandomY = rndY;
		w.m_Speed = speed;
		w.m_FireStrength = strength;

		// 스트레치는 입자 위치에서 뒤로 그려지므로 이미터를 길이 절반 앞에 → 막대 중심 = 루트
		ParticleSystem b = BattleFxSet.NewPS(root.transform, "bolt", m);
		b.transform.localPosition = new Vector3(0f, 0f, length * 0.5f);
		b.startLifetime = 5f;           // 비행 내내 1장(도착하면 엔진이 투사체째 Destroy)
		b.startSpeed = 0.01f;           // 스트레치 방향(로컬 +Z)만 준다
		b.startSize = width;
		b.maxParticles = 1;
		BattleFxSet.Burst(b, 0f, 1);
		ParticleSystemRenderer r = b.GetComponent<ParticleSystemRenderer>();
		r.renderMode = ParticleSystemRenderMode.Stretch;
		r.lengthScale = length / width;
		r.velocityScale = 0f;
		r.sortingOrder = 10;

		string p = BattleFxSet.OUT + name + ".prefab";
		PrefabUtility.CreatePrefab(p, root);
		Object.DestroyImmediate(root);
		AssetImporter ai = AssetImporter.GetAtPath(p);
		ai.assetBundleName = "effects";
		ai.SaveAndReimport();
		CEBattleWeaponMissile v = BattleFxSet.Load(p).GetComponent<CEBattleWeaponMissile>();
		Debug.Log("[Purple] SAVED " + p + " weapon=" + (v != null) + " count=" + v.m_FireCount + " proceed=" + v.m_FireProceedTime
			+ " rnd=" + v.m_FireAngleRandomX + "/" + v.m_FireAngleRandomY + " speed=" + v.m_Speed + " strength=" + v.m_FireStrength
			+ " bolt " + width + "x" + length + " mat=" + m.name + "/" + m.shader.name);
	}

	// 11-15 사용자 스크린샷 값: 메인 모듈 = 스크린샷, Emission·Shape·Renderer = 새 PS 기본값(10/s, Cone 25°·r1, Billboard).
	// 이미터 회전은 identity(콘이 투사체 진행 방향 +Z로 뿜음 — 메뉴 생성 PS의 -90° X는 쓰지 않음).
	static void BuildDefaultBolt(string name, Material m, int count, float proceed, float rndX, float rndY, float speed, float strength)
	{
		GameObject root = new GameObject(name);
		CEBattleWeaponMissile w = root.AddComponent<CEBattleWeaponMissile>();
		w.m_FireCount = count;
		w.m_FireProceedTime = proceed;
		w.m_FireAngleRandomX = rndX;
		w.m_FireAngleRandomY = rndY;
		w.m_Speed = speed;
		w.m_FireStrength = strength;

		GameObject g = new GameObject("bolt");
		g.transform.parent = root.transform;
		g.transform.localPosition = Vector3.zero;
		g.transform.localRotation = Quaternion.identity;
		ParticleSystem b = g.AddComponent<ParticleSystem>();
		SerializedObject so = new SerializedObject(b);
		so.FindProperty("lengthInSec").floatValue = 2f;     // Duration 2
		so.FindProperty("scalingMode").intValue = 1;        // Scaling Mode Local
		so.FindProperty("prewarm").boolValue = false;       // 5.3 스크립트 API에 prewarm 없음
		so.ApplyModifiedProperties();
		b.loop = true;
		b.startDelay = 0f;
		b.startLifetime = 5f;
		b.startSpeed = 10f;
		b.startSize = 1f;
		b.startRotation = 90f * Mathf.Deg2Rad;              // 인스펙터 90° (스크립트는 라디안)
		b.startColor = Color.white;
		b.gravityModifier = 0f;
		b.simulationSpace = ParticleSystemSimulationSpace.Local;
		b.playOnAwake = true;
		b.maxParticles = 8;
		ParticleSystem.EmissionModule em = b.emission;
		em.enabled = true;
		em.rate = new ParticleSystem.MinMaxCurve(10f);
		ParticleSystem.ShapeModule sh = b.shape;
		sh.enabled = true;
		sh.shapeType = ParticleSystemShapeType.Cone;
		sh.angle = 25f;
		sh.radius = 1f;
		ParticleSystemRenderer r = g.GetComponent<ParticleSystemRenderer>();
		r.sharedMaterial = m;
		r.renderMode = ParticleSystemRenderMode.Billboard;

		string p = BattleFxSet.OUT + name + ".prefab";
		PrefabUtility.CreatePrefab(p, root);
		Object.DestroyImmediate(root);
		AssetImporter ai = AssetImporter.GetAtPath(p);
		ai.assetBundleName = "effects";
		ai.SaveAndReimport();
		GameObject saved = BattleFxSet.Load(p);
		CEBattleWeaponMissile v = saved.GetComponent<CEBattleWeaponMissile>();
		ParticleSystem s = saved.GetComponentInChildren<ParticleSystem>();
		SerializedObject ss = new SerializedObject(s);
		Debug.Log("[Purple] SAVED " + p + " count=" + v.m_FireCount + " proceed=" + v.m_FireProceedTime + " rnd=" + v.m_FireAngleRandomX + "/" + v.m_FireAngleRandomY
			+ " speed=" + v.m_Speed + " strength=" + v.m_FireStrength
			+ " | PS dur=" + ss.FindProperty("lengthInSec").floatValue + " loop=" + s.loop + " life=" + s.startLifetime + " spd=" + s.startSpeed
			+ " size=" + s.startSize + " rotDeg=" + (s.startRotation * Mathf.Rad2Deg) + " grav=" + s.gravityModifier + " space=" + s.simulationSpace
			+ " scaling=" + ss.FindProperty("scalingMode").intValue + " max=" + s.maxParticles + " rate=" + s.emission.rate.constantMax
			+ " shape=" + s.shape.shapeType + "/" + s.shape.angle + "/" + s.shape.radius + " mode=" + saved.GetComponentInChildren<ParticleSystemRenderer>().renderMode
			+ " mat=" + m.name);
	}

	// ---------------------------------------------------------------- 보라 폭발 (볼트 명중)
	static void BuildPurpleHit()
	{
		const string name = "purple_laser_hit";
		GameObject root = BattleFxSet.Rehome(BattleFxSet.Load(BattleFxSet.SRC + "784_bullet_attack_hit.prefab"), name);
		BattleFxSet.Save(BattleFxSet.Pull(root, name), name);
	}

	// ---------------------------------------------------------------- 넉백 충돌 폭발
	static void BuildKnockbackHit()
	{
		const string name = "knockback_hit";
		GameObject top = new GameObject(name);
		GameObject fx = new GameObject("fx");                    // 섬광·화염·방사·별 = 공격자 쪽으로 당김
		fx.transform.SetParent(top.transform, false);
		fx.transform.localPosition = new Vector3(0f, KB_LIFT, -KB_PULL);
		Transform at = fx.transform;

		// 섬광: death_suit fireExplosion 중심 섬광의 축소판
		ParticleSystem flash = BattleFxSet.NewPS(at, "flash", BattleFxSet.Mat("simpleFlashAdd_01_"));
		BattleFxSet.Burst(flash, 0f, 1); flash.startLifetime = 0.18f; flash.startSize = 1.5f;
		BattleFxSet.SizeCurve(flash, AnimationCurve.Linear(0f, 1f, 1f, 0.5f));
		BattleFxSet.Fade(flash, new Color(1f, 0.9f, 0.7f, 1f), 1f);

		// 방사 줄기(충격파): shockwave02_02 2장, 빠르게 퍼지며 사라짐
		ParticleSystem rays = BattleFxSet.NewPS(at, "rays", BattleFxSet.VariantMat("shockwave02_02", null));
		BattleFxSet.Burst(rays, 0f, 2); rays.startLifetime = 0.45f;
		SerializedObject rso = new SerializedObject(rays);
		BattleFxSet.SetRandomConst(rso, "InitialModule.startSize", 5f, 6.5f);
		BattleFxSet.SetRandomConst(rso, "InitialModule.startRotation", 0f, 6.2831853f);
		rso.ApplyModifiedProperties();
		BattleFxSet.SizeCurve(rays, AnimationCurve.EaseInOut(0f, 0.4f, 1f, 1.2f));
		BattleFxSet.Fade(rays, new Color(1f, 0.72f, 0.28f, 1f), 1f);

		// 화염: FireBall_01 여러 장이 커지며 타오르다 사그라짐(death_suit innerFire 방식)
		ParticleSystem fire = BattleFxSet.NewPS(at, "fire", FireMat());
		BattleFxSet.Burst(fire, 0f, 6); fire.maxParticles = 8;
		SerializedObject fso = new SerializedObject(fire);
		BattleFxSet.SetRandomConst(fso, "InitialModule.startLifetime", 0.5f, 0.75f);
		BattleFxSet.SetRandomConst(fso, "InitialModule.startSize", 1.4f, 2.2f);
		BattleFxSet.SetRandomConst(fso, "InitialModule.startRotation", 0f, 6.2831853f);
		BattleFxSet.SetRandomConst(fso, "InitialModule.startSpeed", 0.3f, 0.9f);
		fso.ApplyModifiedProperties();
		ParticleSystem.ShapeModule fsh = fire.shape; fsh.enabled = true; fsh.shapeType = ParticleSystemShapeType.Sphere; fsh.radius = 0.35f;
		ParticleSystem.TextureSheetAnimationModule ft = fire.textureSheetAnimation;
		ft.enabled = true; ft.numTilesX = 4; ft.numTilesY = 4; ft.cycleCount = 2;
		BattleFxSet.SizeCurve(fire, AnimationCurve.EaseInOut(0f, 0.35f, 1f, 1.1f));
		FadeInOut(fire, Color.white, 0.08f, 0.55f);

		// 별 섬광: dust_star04 바깥으로 튀며 감속
		ParticleSystem stars = BattleFxSet.NewPS(at, "stars", StarMat());
		BattleFxSet.Burst(stars, 0.03f, 8); stars.maxParticles = 10;
		SerializedObject sso = new SerializedObject(stars);
		BattleFxSet.SetRandomConst(sso, "InitialModule.startLifetime", 0.25f, 0.45f);
		BattleFxSet.SetRandomConst(sso, "InitialModule.startSize", 0.6f, 1.1f);
		BattleFxSet.SetRandomConst(sso, "InitialModule.startSpeed", 3f, 6f);
		sso.FindProperty("ClampVelocityModule.enabled").boolValue = true;
		sso.FindProperty("ClampVelocityModule.magnitude.scalar").floatValue = 0.6f;
		sso.FindProperty("ClampVelocityModule.dampen").floatValue = 0.18f;
		sso.ApplyModifiedProperties();
		ParticleSystem.ShapeModule ssh = stars.shape; ssh.enabled = true; ssh.shapeType = ParticleSystemShapeType.Sphere; ssh.radius = 0.25f;
		BattleFxSet.Fade(stars, Color.white, 1f);

		// 지면 링(충격파): shockwave07 밝은 고리가 빠르게 퍼지고, smokyRing_01 먼지 고리가 뒤따름 — 피격 발밑 중심
		ParticleSystem ring = BattleFxSet.NewPS(top.transform, "ring", BattleFxSet.Mat("shockwave07"));
		ring.transform.localPosition = new Vector3(0f, KB_RING_Y, 0f);
		BattleFxSet.Burst(ring, 0f, 1); ring.startLifetime = 0.4f; ring.startSize = 4.6f;
		ring.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
		BattleFxSet.SizeCurve(ring, AnimationCurve.EaseInOut(0f, 0.2f, 1f, 1f));
		BattleFxSet.Fade(ring, new Color(1f, 0.86f, 0.55f, 1f), 1f);

		ParticleSystem dust = BattleFxSet.NewPS(top.transform, "dust_ring", BattleFxSet.Mat("smokyRing_01"));
		dust.transform.localPosition = new Vector3(0f, KB_RING_Y + 0.01f, 0f);
		BattleFxSet.Burst(dust, 0.06f, 1); dust.startLifetime = 0.6f; dust.startSize = 5.2f;
		dust.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
		BattleFxSet.SizeCurve(dust, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.165f, 0.621f), new Keyframe(0.416f, 0.902f), new Keyframe(1f, 1f)));
		BattleFxSet.Fade(dust, new Color(1f, 0.8f, 0.6f, 0.55f), 0.55f);

		foreach (ParticleSystem ps in top.GetComponentsInChildren<ParticleSystem>(true))
		{
			if (ps.maxParticles > 256) ps.maxParticles = 256;
			ps.GetComponent<ParticleSystemRenderer>().maxParticleSize = 10f;   // 큰 빌보드가 화면 절반에서 잘리지 않게(원본 관례)
			SerializedObject so = new SerializedObject(ps);
			so.FindProperty("scalingMode").intValue = 1;
			so.ApplyModifiedProperties();
		}
		BattleFxSet.Save(top, name);
	}

	static Material FireMat() { return BattleFxSet.VariantMat("FireBall_01", null); }
	static Material StarMat() { return BattleFxSet.VariantMat("dust_star04", null); }

	// Start Color = col, 알파 0 → 1(inEnd) → 1(outStart) → 0
	static void FadeInOut(ParticleSystem ps, Color col, float inEnd, float outStart)
	{
		ps.startColor = col;
		ParticleSystem.ColorOverLifetimeModule c = ps.colorOverLifetime;
		c.enabled = true;
		Gradient g = new Gradient();
		g.SetKeys(new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.8f, 0.6f), 1f) },
		          new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, inEnd), new GradientAlphaKey(1f, outStart), new GradientAlphaKey(0f, 1f) });
		c.color = new ParticleSystem.MinMaxGradient(g);
	}

	// 슈트별 center 높이(×1.4 배틀 스케일) — 지면 링 KB_RING_Y 검토용
	static void LogCenters()
	{
		string log = "[Purple] center heights (x1.4):";
		foreach (string p in new string[] { SUIT_1184, "Assets/424suit/GameObject/prefab_model_fixed.prefab",
			"Assets/316suit/GameObject/prefab_model_fixed.prefab", "Assets/202suit/GameObject/prefab_model_fixed.prefab",
			"Assets/9001suit/GameObject/prefab_model_fixed.prefab" })
		{
			GameObject a = AssetDatabase.LoadAssetAtPath<GameObject>(p);
			if (a == null) { log += "  " + p + "=missing"; continue; }
			GameObject g = Object.Instantiate(a);
			g.transform.position = Vector3.zero; g.transform.localScale = Vector3.one * 1.4f;
			CESuitResource res = g.GetComponentInChildren<CESuitResource>();
			log += "  " + Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(p))) + "=" +
				(res != null && res.m_CenterPoint != null ? res.m_CenterPoint.position.y.ToString("F2") : "no center");
			Object.DestroyImmediate(g);
		}
		Debug.Log(log);
	}

	// ================================================================ preview
	public static void Preview()
	{
		foreach (float t in new float[] { 0.04f, 0.12f, 0.24f, 0.36f, 0.5f, 0.66f, 0.85f }) VolleyFrame("purple_laser", t, 3f, 11);
		foreach (float t in new float[] { 0.08f, 0.2f, 0.4f }) VolleyFrame("purple_laser", t, 2f, 23);
		foreach (float t in new float[] { 0.04f, 0.1f, 0.2f }) VolleyFrame("purple_laser_heavy", t, 3f, 5);
		foreach (float t in new float[] { 0.03f, 0.1f, 0.2f, 0.35f, 0.6f }) HitFrame("purple_laser_hit", t);
		foreach (float t in new float[] { 0.02f, 0.06f, 0.12f, 0.2f, 0.32f, 0.5f, 0.75f }) HitFrame("knockback_hit", t);
	}

	static void HitFrame(string n, float t)
	{
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		BattleFxSet.Stage(true);
		GameObject e = Object.Instantiate(BattleFxSet.Load(BattleFxSet.OUT + n + ".prefab"));
		e.transform.position = new Vector3(0f, 0.84f, 0f);
		e.transform.forward = Vector3.forward;
		BattleFxSet.Sim(e, t);
		Shot(n + "_t" + t.ToString("F2"), new Vector3(3.2f, 4.6f, -3.2f), new Vector3(0f, 0.7f, 0f), 34f);
	}

	// 1184 attack_action 자세의 Point001/002에서 CEWeaponFire와 같은 경로·시차로 볼트를 날리고,
	// 도착한 볼트마다 purple_laser_hit(도착 후 경과 시간만큼 Simulate)를 표적 center에 놓는다.
	static void VolleyFrame(string weapon, float t, float dist, int seed)
	{
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		BattleFxSet.Stage(false);
		Vector3 center = new Vector3(0f, 0.84f, dist);
		GameObject u = GameObject.CreatePrimitive(PrimitiveType.Capsule);
		u.transform.position = new Vector3(0f, 0.7f, dist);
		u.transform.localScale = new Vector3(0.6f, 0.7f, 0.6f);
		Material um = new Material(Shader.Find("Unlit/Color"));
		um.color = new Color(0.35f, 0.38f, 0.45f);
		u.GetComponent<Renderer>().sharedMaterial = um;

		GameObject suit = BattleFxSet.Pose(SUIT_1184, null, 0.3f);
		GameObject prefab = BattleFxSet.Load(BattleFxSet.OUT + weapon + ".prefab");
		CEBattleWeaponMissile w = prefab.GetComponent<CEBattleWeaponMissile>();
		GameObject hit = weapon == "purple_laser" || weapon == "arc_laser" ? BattleFxSet.Load(BattleFxSet.OUT + "purple_laser_hit.prefab") : null;
		System.Random rng = new System.Random(seed);
		float interval = w.m_FireProceedTime / w.m_FireCount;
		int flying = 0, arrived = 0;
		foreach (string fpName in new string[] { "Point001", "Point002" })
		{
			Transform fp = BattleFxSet.FindDeep(suit.transform, fpName);
			for (int i = 0; i < w.m_FireCount; i++)
			{
				float delay = i * interval;
				Vector3[] path = BoltPath(fp, center, w, rng);
				float dur = PathLength(path) / w.m_Speed;
				if (t < delay) continue;
				if (t >= delay + dur)
				{
					arrived++;
					if (hit != null)
					{
						GameObject h = Object.Instantiate(hit);
						h.transform.position = center;
						h.transform.forward = Vector3.forward;
						BattleFxSet.Sim(h, t - delay - dur);
					}
					continue;
				}
				flying++;
				Vector3[] c = Ctrl(path);
				float k = (t - delay) / dur;
				Vector3 pos = Interp(c, k);
				Vector3 ahead = Interp(c, Mathf.Min(k + 0.01f, 1f)) - pos;
				GameObject b = Object.Instantiate(prefab);
				b.transform.position = pos;
				if (ahead.sqrMagnitude > 1e-8f) b.transform.forward = ahead.normalized; else b.transform.forward = fp.forward;
				BattleFxSet.Sim(b, t - delay);
			}
		}
		Debug.Log("[Purple] " + weapon + " d=" + dist + " t=" + t.ToString("F2") + " flying=" + flying + " arrived=" + arrived);
		Shot(weapon + "_d" + dist + "_t" + t.ToString("F2"), new Vector3(4.2f, 5.2f, -2.2f + (dist - 3f) * 0.5f), new Vector3(0f, 0.7f, dist * 0.55f), 38f);
	}

	// CEWeaponFire.NIFPLLDGONH 경로
	static Vector3[] BoltPath(Transform fp, Vector3 target, CEBattleWeaponMissile w, System.Random rng)
	{
		float d = (float)(rng.NextDouble() * 2 - 1) * w.m_FireAngleRandomX;
		float d2 = (float)(rng.NextDouble() * 2 - 1) * w.m_FireAngleRandomY;
		Vector3 v = (fp.forward + fp.up * d2 + fp.right * d).normalized;
		float num = w.m_FireStrength;
		float mag = (target - fp.position).magnitude;
		if (num > 0f)
		{
			if (mag / num > 50f) num = mag / 50f;
			else if (num > mag / 2f) num = mag / 2f;
		}
		Vector3 kick = fp.position + v * num;
		float m2 = (fp.position - kick).magnitude;
		List<Vector3> list = new List<Vector3>();
		list.Add(fp.position);
		if (m2 <= 0f) list.Add(target);
		else
		{
			list.Add(kick);
			Vector3 n = (target - kick).normalized;
			Vector3 p = kick;
			for (int i = 0; i < 50; i++)
			{
				p += n * m2;
				if ((target - p).magnitude <= m2 * 1.1f) break;
				list.Add(p);
			}
			list.Add(target);
		}
		return list.ToArray();
	}

	// iTween.PathControlPointGenerator / Interp / PathLength
	static Vector3[] Ctrl(Vector3[] path)
	{
		Vector3[] v = new Vector3[path.Length + 2];
		System.Array.Copy(path, 0, v, 1, path.Length);
		v[0] = v[1] + (v[1] - v[2]);
		v[v.Length - 1] = v[v.Length - 2] + (v[v.Length - 2] - v[v.Length - 3]);
		return v;
	}

	static Vector3 Interp(Vector3[] pts, float t)
	{
		int numSections = pts.Length - 3;
		int cur = Mathf.Min(Mathf.FloorToInt(t * numSections), numSections - 1);
		float u = t * numSections - cur;
		Vector3 a = pts[cur], b = pts[cur + 1], c = pts[cur + 2], d = pts[cur + 3];
		return 0.5f * ((-a + 3f * b - 3f * c + d) * (u * u * u) + (2f * a - 5f * b + 4f * c - d) * (u * u) + (-a + c) * u + 2f * b);
	}

	static float PathLength(Vector3[] path)
	{
		Vector3[] c = Ctrl(path);
		float len = 0f;
		Vector3 prev = Interp(c, 0f);
		int smooth = path.Length * 20;
		for (int i = 1; i <= smooth; i++)
		{
			Vector3 cur = Interp(c, (float)i / smooth);
			len += Vector3.Distance(prev, cur);
			prev = cur;
		}
		return len;
	}

	static void Shot(string name, Vector3 from, Vector3 at, float fov)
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
		if (!Directory.Exists(PREVIEW_DIR)) Directory.CreateDirectory(PREVIEW_DIR);
		File.WriteAllBytes(Path.Combine(PREVIEW_DIR, name + ".png"), tex.EncodeToPNG());
		Object.DestroyImmediate(rt);
		Object.DestroyImmediate(cg);
	}
}
