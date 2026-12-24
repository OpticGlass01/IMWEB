// ============================================================================
// MOE > Ref Fix FX (all steps) — 원본 게임 화면 8장 비교(2026-11-11) 수정안 전부 (2026-11-12)
// ============================================================================
// 근거: mecha_build/fx_tools/ref_shots/compare_result.json (ref_4..ref_11, 원본 화면 실측)
//   1 레이저 정리  빔 _TintColor 0.75→0.5, 총구 glow 0.45→0.25(BuildLaserPrefab), 명중 rays(shockwave02_01) 제거
//   2 파랑 H207→H225(로열 블루): 빔 텍스처·명중 BLUE·코어·링·속도선 틴트(BattleFxSet, color_laser_tex.py)
//   1' 빨강 레이저(ref_8): ColorLaserFx red — 전부 원본 텍스처
//   3 큰 명중·폭발 3종 — 일반 명중은 그대로 두고 별도 프리팹(미배정, 치명타·궁극기용 후보):
//     big_spike_hit_orange  ref_7  주황 형제 원본으로 직접 구성: 코어 aw_explosion_04 시트 + 십자 max_particle_03 +
//                                  스파이크 max_bullet_fire_00(한쪽 화살촉 다발) Stretch 원뿔 ±37° + 불티 max_particle_00
//                                  (784 구조 ×K는 실패: Shape 스케일로 코어가 흩어지고 z1은 초승달이라 부채가 안 생김)
//     big_x_burst_orange    ref_11 max_particle_03(주황 십자 섬광)을 화면 45°로 돌린 X(빌보드라 화면 대각선 고정)
//                                  + aw_explosion_04 원반 + smoke01 연기, 흰 코어 없음(Start Color로 눌러 둠)
//     big_fire_explosion    ref_4/6 death_suit/fireExplosion 원본 크기(×1, 섬광 15u 그대로) = 424 명중의 무축소판
//   4 대시: 이펙트는 원본(dash_ally_*)이 전투 매니저 필드로 이미 연결 → 데이터 행만(offline_tables/_pending)
// 순서: color_laser_tex.py(텍스처) → 이 배치. ColorLaserFx는 바뀐 파랑 템플릿을 복제하므로 파랑 다음에 돈다.
// 배치: Unity.exe -batchmode -quit -buildTarget android -projectPath <프로젝트> -executeMethod RefFixFx.All
// 프리뷰 PNG: <프로젝트>/_preview_reffix/ (+ _preview_colorlaser/)
// ============================================================================
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class RefFixFx
{
	const string PREVIEW_DIR = "_preview_reffix";
	static readonly string[] BIG = { "big_spike_hit_orange", "big_x_burst_orange", "big_fire_explosion" };

	[MenuItem("MOE/Ref Fix FX (all steps)")]
	public static void All()
	{
		if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
		BuildLaserPrefab.Build();
		BattleFxSet.BuildLaserParts();
		ColorLaserFx.Build();
		BuildBig();
		ColorLaserFx.Preview();
		Preview();
		LaserTipRebuild.BuildBundles();
		Debug.Log("[RefFix] ALL DONE");
	}

	public static void BuildBig()
	{
		BigSpike();
		BigX();
		BigFire();
		AssetDatabase.SaveAssets();
	}

	// ---------------------------------------------------------------- ref_7
	static void BigSpike()
	{
		const string name = "big_spike_hit_orange";
		Material exp = BattleFxSet.VariantMat("aw_explosion_04", "aw_explosion_05");
		Material star = BattleFxSet.VariantMat("max_particle_03", "max_particle_02");
		Material fan = BattleFxSet.VariantMat("max_bullet_fire_00", "max_bullet_fire_04");
		// 784 구조 ×K는 실패(11-12): 원본 784는 scaling=Shape라 구 반경 0.6이 ×K로 1.4u가 돼 코어가 흩어지고,
		// z1은 스파이크가 아니라 느린 초승달 5개(speed 0.57)라 부채가 안 생긴다 → 같은 원본 텍스처로 층을 직접 구성.
		GameObject root = new GameObject("fx");

		// 코어: 주황 4×4 폭발 시트(784 Particle_01의 원본 형제) 2장, 중심 고정 → 과노출 흰-노랑 코어 ~2.4×1.5칸
		ParticleSystem core = BattleFxSet.NewPS(root.transform, "core", exp);
		BattleFxSet.Burst(core, 0f, 2); core.startLifetime = 0.5f;
		SerializedObject so = new SerializedObject(core);
		BattleFxSet.SetRandomConst(so, "InitialModule.startSize", 1.6f, 2.3f);
		BattleFxSet.SetRandomConst(so, "InitialModule.startRotation", 0f, 6.2831853f);
		so.ApplyModifiedProperties();
		ParticleSystem.TextureSheetAnimationModule ts = core.textureSheetAnimation;
		ts.enabled = true; ts.numTilesX = 4; ts.numTilesY = 4; ts.cycleCount = 1;

		// 십자 섬광: 784 Particle_02 관례(수명 0.05, 회전 무작위)의 주황 형제
		ParticleSystem flash = BattleFxSet.NewPS(root.transform, "flash", star);
		BattleFxSet.Burst(flash, 0f, 2); flash.startLifetime = 0.08f; flash.startSize = 3f;
		so = new SerializedObject(flash);
		BattleFxSet.SetRandomConst(so, "InitialModule.startRotation", 0f, 6.2831853f);
		so.ApplyModifiedProperties();

		// 스파이크 부채: max_bullet_fire_00(노랑 심·빨강 테두리 화살촉 다발) Stretch, +Z(공격자→피격) 원뿔 ±37° = ref_7의 75° 부채
		ParticleSystem spikes = BattleFxSet.NewPS(root.transform, "spikes", fan);
		BattleFxSet.Burst(spikes, 0f, 7); spikes.startLifetime = 0.3f; spikes.startSpeed = 0.4f; spikes.startSize = 0.9f;
		ParticleSystem.ShapeModule fs = spikes.shape; fs.enabled = true; fs.shapeType = ParticleSystemShapeType.Cone; fs.angle = 37f; fs.radius = 0.05f;
		ParticleSystemRenderer fr = spikes.GetComponent<ParticleSystemRenderer>();
		// 텍스처 화살촉이 속도 반대로 그려짐 → 원본 관례(death_suit smoke02 lengthScale -4)대로 음수로 뒤집는다
		fr.renderMode = ParticleSystemRenderMode.Stretch; fr.lengthScale = -5f; fr.velocityScale = 0f;
		BattleFxSet.SizeCurve(spikes, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1f));
		BattleFxSet.Fade(spikes, Color.white, 1f);

		foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
		{
			if (ps.maxParticles > 256) ps.maxParticles = 256;
			SerializedObject s = new SerializedObject(ps);
			s.FindProperty("scalingMode").intValue = 1;
			s.ApplyModifiedProperties();
		}
		GameObject top = BattleFxSet.Pull(root, name);

		// 불티: 스파이크 쪽(+Z = 공격자→피격)으로 흩어지는 작은 불꽃 조각들. Local 스케일(부모 ×K 무시), 절대 크기.
		ParticleSystem em = BattleFxSet.NewPS(root.transform, "embers", BattleFxSet.VariantMat("max_particle_00", null));
		BattleFxSet.Burst(em, 0.03f, 6); em.maxParticles = 8;
		em.gravityModifier = 0.4f;
		so = new SerializedObject(em);
		so.FindProperty("scalingMode").intValue = 1;
		BattleFxSet.SetRandomConst(so, "InitialModule.startLifetime", 0.35f, 0.6f);
		BattleFxSet.SetRandomConst(so, "InitialModule.startSpeed", 1.5f, 3.5f);
		BattleFxSet.SetRandomConst(so, "InitialModule.startSize", 0.8f, 1.3f);
		BattleFxSet.SetRandomConst(so, "InitialModule.startRotation", 0f, 6.2831853f);
		so.ApplyModifiedProperties();
		ParticleSystem.ShapeModule sh = em.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 35f; sh.radius = 0.2f;
		BattleFxSet.Fade(em, Color.white, 1f);
		BattleFxSet.Save(top, name);
	}

	// ---------------------------------------------------------------- ref_11
	static void BigX()
	{
		const string name = "big_x_burst_orange";
		GameObject root = new GameObject("fx");
		// 흰 코어 0%: 십자 텍스처의 흰 심 × (1,0.72,0.5) = 주황(H~27, 원본 화면 팔 중앙값 H27)
		Color arm = new Color(1f, 0.72f, 0.5f, 1f);

		ParticleSystem x = BattleFxSet.NewPS(root.transform, "x", BattleFxSet.VariantMat("max_particle_03", "max_particle_02"));
		// 십자 텍스처는 팔이 가늘어 쿼드의 ~40%만 밝다 → ref_11 X 폭 ~2.1u(팔 끝 대 끝 ~2.9u)에 5.5
		BattleFxSet.Burst(x, 0f, 1); x.startLifetime = 0.5f; x.startSize = 5.5f;
		x.startRotation = 45f * Mathf.Deg2Rad;      // 빌보드 회전 = 화면 평면 → 정확히 화면 대각선
		BattleFxSet.SizeCurve(x, AnimationCurve.EaseInOut(0f, 0.55f, 1f, 1.05f));
		BattleFxSet.Fade(x, arm, 1f);

		// 같은 X를 약간 짧고 오래 — 팔 안쪽 불 줄무늬(가산 누적)와 잔광
		ParticleSystem x2 = BattleFxSet.NewPS(root.transform, "x_inner", BattleFxSet.VariantMat("max_particle_03", "max_particle_02"));
		BattleFxSet.Burst(x2, 0.04f, 1); x2.startLifetime = 0.65f; x2.startSize = 4.0f;
		x2.startRotation = 45f * Mathf.Deg2Rad;
		BattleFxSet.SizeCurve(x2, AnimationCurve.Linear(0f, 0.8f, 1f, 1f));
		BattleFxSet.Fade(x2, new Color(1f, 0.6f, 0.38f, 1f), 0.8f);

		// 중심 원반: 주황 폭발 시트(784 Particle_01의 원본 형제, 4×4)
		ParticleSystem disc = BattleFxSet.NewPS(root.transform, "disc", BattleFxSet.VariantMat("aw_explosion_04", "aw_explosion_05"));
		BattleFxSet.Burst(disc, 0f, 1); disc.startLifetime = 0.55f; disc.startSize = 1.4f;
		ParticleSystem.TextureSheetAnimationModule ts = disc.textureSheetAnimation;
		ts.enabled = true; ts.numTilesX = 4; ts.numTilesY = 4; ts.cycleCount = 1;
		// 중심이 하얗게 누적되지 않게(ref_11 흰 코어 0%) 진한 주황·α0.8
		BattleFxSet.Fade(disc, new Color(1f, 0.55f, 0.32f, 1f), 0.8f);

		// 회색 연기 한 덩이 (Alpha Blend, 원본 smoke01)
		ParticleSystem smoke = BattleFxSet.NewPS(root.transform, "smoke", BattleFxSet.Mat("smoke01"));
		BattleFxSet.Burst(smoke, 0.08f, 3); smoke.maxParticles = 4;
		SerializedObject so = new SerializedObject(smoke);
		BattleFxSet.SetRandomConst(so, "InitialModule.startLifetime", 0.6f, 0.9f);
		BattleFxSet.SetRandomConst(so, "InitialModule.startSpeed", 0.2f, 0.5f);
		BattleFxSet.SetRandomConst(so, "InitialModule.startSize", 0.5f, 0.8f);
		BattleFxSet.SetRandomConst(so, "InitialModule.startRotation", 0f, 6.2831853f);
		so.ApplyModifiedProperties();
		ParticleSystem.ShapeModule sh = smoke.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f;
		BattleFxSet.SizeCurve(smoke, AnimationCurve.Linear(0f, 1f, 1f, 1.6f));
		BattleFxSet.Fade(smoke, new Color(0.7f, 0.7f, 0.7f, 0.5f), 0.5f);

		foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
		{
			SerializedObject s = new SerializedObject(ps);
			s.FindProperty("scalingMode").intValue = 0;   // Hierarchy (명중 = 매니저 자식, 스케일 1)
			s.ApplyModifiedProperties();
		}
		GameObject top = new GameObject(name);
		root.transform.SetParent(top.transform, false);
		root.transform.localPosition = new Vector3(0f, 0f, -BattleFxSet.HIT_PULL);
		BattleFxSet.Save(top, name);
	}

	// ---------------------------------------------------------------- ref_4 / ref_6
	static void BigFire()
	{
		const string name = "big_fire_explosion";
		GameObject src = Object.Instantiate(BattleFxSet.Load(BattleFxSet.SRC + "death_suit.prefab"));
		Transform fe = src.transform.Find("fireExplosion");
		fe.parent = null;
		Object.DestroyImmediate(src);
		GameObject root = fe.gameObject;
		root.transform.position = Vector3.zero;
		root.transform.rotation = Quaternion.identity;
		foreach (Animator a in root.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
		foreach (Light l in root.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
		foreach (Collider c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
		BattleFxSet.ScaleHierarchy(root, 1f);   // 원본 크기 그대로 (424 명중은 이것의 0.42배 + 섬광 0.3배)
		BattleFxSet.Save(BattleFxSet.Pull(root, name), name);
	}

	// 큰 이펙트 튜닝 반복용(번들 없이)
	public static void BigIter()
	{
		BuildBig();
		Preview();
		Debug.Log("[RefFix] BIG ITER DONE");
	}

	// ================================================================ preview
	public static void Preview()
	{
		foreach (string n in BIG)
			foreach (float t in new float[] { 0.05f, 0.1f, 0.15f, 0.3f })
				Hit(n, t);
	}

	// 원본 화면 비교용: 표적 대역(1.4u) + 3/4 시점, 큰 이펙트가 들어가게 조금 멀리
	static void Hit(string n, float t)
	{
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		BattleFxSet.Stage(true);
		GameObject e = Object.Instantiate(BattleFxSet.Load(BattleFxSet.OUT + n + ".prefab"));
		e.transform.position = new Vector3(0f, 0.84f, 0f);
		e.transform.forward = Vector3.right;   // 공격자 왼쪽 → 스파이크는 화면 오른쪽(ref_7과 같은 배치)
		BattleFxSet.Sim(e, t);
		BattleFxSet.Shot(n + "_t" + t.ToString("F2"), new Vector3(4.5f, 6.4f, -4.5f), new Vector3(0f, 0.7f, 0f), 34f, PREVIEW_DIR);
	}
}
