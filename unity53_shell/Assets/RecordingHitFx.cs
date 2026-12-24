// ============================================================================
// RecordingHitFx (2026-11-18) — 원본 플레이 녹화(ScreenSketch 20261117-1556/1557)에서 대조한 명중 이펙트 초안.
// 초안: 번들 미포함(assetBundleName 없음)·현행 이펙트 미교체·미push. 승인 후 effects 번들에 넣는다.
//
//   rec_hit_spike_orange  녹화 A: 784_bullet_attack_hit 구조 그대로(R4), 세 텍스처를 같은 모양의 원본 주황 형제로(R2)
//                         Particle_01 aw_explosion_05→aw_explosion_04 (끝 프레임 = 녹화의 초승달)
//                         Particle_02 max_particle_02→max_particle_03 (흰 코어 십자 섬광)
//                         z1          max_bullet_fire_04→max_bullet_fire_02 (주황 가시 부채, 색상 h22 = 녹화 h22)
//   rec_hit_ball_orange   녹화 B: 784 구조, 폭발 시트만 aw_explosion_04(h30 = 녹화 h30), 가는 분홍 광선(_04)은 원본 그대로
//   rec_hit_acid_green    녹화 B 초록 명중: 원본 PS 레시피 없음(율리아 픽시 산성 세트 텍스처만 생존) → 저작.
//                         타이밍은 784 hit 관례(버스트, 0.5s 안팎 수명), 회색 LargeSplat2 × Start Color(R1, 녹화 h126)
//                         + glow_ball3_green 헤일로 + max_acid_01 안개.
//
// 텍스처는 전부 원본(source_trove / 1.1.7, md5 대조), 머티리얼은 Material/rec/에 원본 머티리얼을 새로 복제(같은 세션 산출물 미참조).
// 배치: Unity.exe -batchmode -quit -buildTarget android -projectPath <프로젝트> -executeMethod RecordingHitFx.All
// 프리뷰 PNG: <프로젝트>/_preview_rechit/
// ============================================================================
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class RecordingHitFx
{
	const string OUT = "Assets/fx_battle/Custom/rec_draft/";
	const string MATR = "Assets/fx_battle/Material/rec/";
	const string PREVIEW = "_preview_rechit";
	// 녹화 B 초록 덩굴 명중의 색(색상 126°, 채도 0.82, 명도 0.64를 가산 블렌드 전제로 밝힌 값)
	static readonly Color ACID = new Color(0.30f, 1f, 0.22f, 1f);

	[MenuItem("MOE/Recording Hit FX (draft)")]
	public static void All()
	{
		BattleFxSet.Dir(OUT);
		BattleFxSet.Dir(MATR);
		foreach (string n in new string[] { "max_bullet_fire_02", "LargeSplat2", "glow_ball3_green", "max_acid_01" })
			ImportLike(n, "max_bullet_fire_04");
		Spike();
		Ball();
		Acid();
		AssetDatabase.SaveAssets();
		Preview();
		Debug.Log("[RecHit] done");
	}

	// ---------------------------------------------------------------- 녹화 A
	static void Spike()
	{
		const string name = "rec_hit_spike_orange";
		GameObject root = BattleFxSet.Rehome(BattleFxSet.Load(BattleFxSet.SRC + "784_bullet_attack_hit.prefab"), name);
		Swap(root, "aw_explosion_05", Mat("aw_explosion_04", "aw_explosion_05"));
		Swap(root, "max_particle_02", Mat("max_particle_03", "max_particle_02"));
		Swap(root, "max_bullet_fire_04", Mat("max_bullet_fire_02", "max_bullet_fire_04"));
		Save(BattleFxSet.Pull(root, name), name);
	}

	// ---------------------------------------------------------------- 녹화 B 주황
	static void Ball()
	{
		const string name = "rec_hit_ball_orange";
		GameObject root = BattleFxSet.Rehome(BattleFxSet.Load(BattleFxSet.SRC + "784_bullet_attack_hit.prefab"), name);
		Swap(root, "aw_explosion_05", Mat("aw_explosion_04", "aw_explosion_05"));
		Save(BattleFxSet.Pull(root, name), name);
	}

	// ---------------------------------------------------------------- 녹화 B 초록 (저작)
	static void Acid()
	{
		const string name = "rec_hit_acid_green";
		GameObject fx = new GameObject("fx");

		// 덩굴 스플랫: 0초 버스트 3, 무작위 회전, 0.6→1 커지며 후반 페이드 (녹화에서 약 1s 잔존)
		ParticleSystem splat = BattleFxSet.NewPS(fx.transform, "splat", Mat("LargeSplat2", null));
		splat.startLifetime = 0.9f; splat.startSize = 1.6f; splat.startColor = ACID; splat.maxParticles = 4;
		BattleFxSet.Burst(splat, 0f, 3);
		RandRot(splat);
		BattleFxSet.SizeCurve(splat, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.25f, 1f), new Keyframe(1f, 1.05f)));
		BattleFxSet.Fade(splat, ACID, 1f);

		// 헤일로: 원본 초록 구슬(색 구운 원본 → Start Color 흰색)
		ParticleSystem halo = BattleFxSet.NewPS(fx.transform, "halo", Mat("glow_ball3_green", null));
		halo.startLifetime = 0.6f; halo.startSize = 2.2f; halo.maxParticles = 2;
		halo.startColor = new Color(1f, 1f, 1f, 0.6f);
		BattleFxSet.Burst(halo, 0f, 1);
		BattleFxSet.Fade(halo, Color.white, 0.6f);

		// 산성 안개: 어두운 초록 구름, 약간 늦게(784 관례: 레이어는 Start Delay로 쌓음)
		ParticleSystem mist = BattleFxSet.NewPS(fx.transform, "mist", Mat("max_acid_01", null));
		mist.startLifetime = 0.8f; mist.startSize = 1.8f; mist.startDelay = 0.05f; mist.maxParticles = 4;
		BattleFxSet.Burst(mist, 0f, 2);
		RandRot(mist);
		BattleFxSet.Fade(mist, Color.white, 1f);

		Save(BattleFxSet.Pull(fx, name), name);
	}

	// ================================================================ helpers
	static void Swap(GameObject root, string fromTex, Material m)
	{
		int hit = 0;
		foreach (ParticleSystemRenderer r in root.GetComponentsInChildren<ParticleSystemRenderer>(true))
			if (r.sharedMaterial != null && r.sharedMaterial.mainTexture != null && r.sharedMaterial.mainTexture.name.StartsWith(fromTex))
			{ r.sharedMaterial = m; r.GetComponent<ParticleSystem>().startColor = Color.white; hit++; }
		if (hit == 0) throw new System.Exception("[RecHit] no layer uses " + fromTex);
	}

	static void RandRot(ParticleSystem ps)
	{
		SerializedObject so = new SerializedObject(ps);
		BattleFxSet.SetRandomConst(so, "InitialModule.startRotation", 0f, 6.2831853f);
		so.ApplyModifiedProperties();
	}

	// 원본 머티리얼(cloneFrom 텍스처 사용, derived/color_laser/rec 제외)의 셰이더·틴트를 새로 복제하고 텍스처만 교체.
	// cloneFrom == null → Particles/Additive tint 0.5(원본 기본값 = ×1).
	static Material Mat(string tex, string cloneFrom)
	{
		string mp = MATR + tex + ".mat";
		Material m = AssetDatabase.LoadAssetAtPath<Material>(mp);
		if (m != null) return m;
		Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(BattleFxSet.TEX + tex + ".png");
		if (t == null) throw new System.Exception("[RecHit] missing texture " + tex);
		Material src = null;
		if (cloneFrom != null)
			foreach (string g in AssetDatabase.FindAssets("t:Material", new string[] { "Assets/fx_battle/Material" }))
			{
				string gp = AssetDatabase.GUIDToAssetPath(g);
				if (gp.Contains("/derived/") || gp.Contains("/color_laser/") || gp.Contains("/rec/")) continue;
				Material c = AssetDatabase.LoadAssetAtPath<Material>(gp);
				if (c != null && c.mainTexture != null && c.mainTexture.name == cloneFrom) { src = c; break; }
			}
		if (cloneFrom != null && src == null) throw new System.Exception("[RecHit] no original material for " + cloneFrom);
		if (src != null) m = new Material(src);
		else { m = new Material(Shader.Find("Particles/Additive")); m.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f)); }
		m.mainTexture = t;
		AssetDatabase.CreateAsset(m, mp);
		Debug.Log("[RecHit] mat " + tex + " <- " + (src != null ? src.name + "/" + src.shader.name : "Particles/Additive 0.5"));
		return m;
	}

	static void ImportLike(string tex, string refTex)
	{
		string p = BattleFxSet.TEX + tex + ".png";
		AssetDatabase.ImportAsset(p);
		TextureImporter si = (TextureImporter)AssetImporter.GetAtPath(BattleFxSet.TEX + refTex + ".png");
		TextureImporter di = (TextureImporter)AssetImporter.GetAtPath(p);
		if (di == null) throw new System.Exception("[RecHit] not imported " + p);
		di.textureType = si.textureType;
		di.wrapMode = si.wrapMode;
		di.filterMode = si.filterMode;
		di.mipmapEnabled = si.mipmapEnabled;
		di.alphaIsTransparency = si.alphaIsTransparency;
		di.textureFormat = si.textureFormat;
		di.SaveAndReimport();
	}

	// BattleFxSet.Save와 같되 번들 이름을 붙이지 않는다(초안)
	static void Save(GameObject root, string name)
	{
		string p = OUT + name + ".prefab";
		PrefabUtility.CreatePrefab(p, root);
		Object.DestroyImmediate(root);
		GameObject chk = BattleFxSet.Load(p);
		string log = "[RecHit] SAVED " + p + " bundle='" + AssetImporter.GetAtPath(p).assetBundleName + "'";
		foreach (ParticleSystem ps in chk.GetComponentsInChildren<ParticleSystem>(true))
		{
			ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
			log += "\n   " + ps.name + " tex=" + (r.sharedMaterial == null || r.sharedMaterial.mainTexture == null ? "NULL" : r.sharedMaterial.mainTexture.name)
				+ " shader=" + (r.sharedMaterial == null ? "-" : r.sharedMaterial.shader.name)
				+ " delay=" + ps.startDelay + " life=" + ps.startLifetime + " size=" + ps.startSize + " col=" + ps.startColor;
		}
		Debug.Log(log);
	}

	// ================================================================ preview (원본 784 hit와 같은 카메라·시점)
	public static void Preview()
	{
		float[] ts = { 0.03f, 0.12f, 0.2f, 0.35f, 0.6f, 0.9f };
		foreach (string n in new string[] { "rec_hit_spike_orange", "rec_hit_ball_orange", "rec_hit_acid_green" })
			foreach (float t in ts) Frame(BattleFxSet.Load(OUT + n + ".prefab"), n, t);
		foreach (float t in ts) Frame(BattleFxSet.Load(BattleFxSet.SRC + "784_bullet_attack_hit.prefab"), "784_orig", t);
	}

	static void Frame(GameObject prefab, string tag, float t)
	{
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		BattleFxSet.Stage(true);
		GameObject e = Object.Instantiate(prefab);
		e.transform.position = new Vector3(0f, 0.84f, 0f);
		e.transform.forward = Vector3.forward;
		BattleFxSet.Sim(e, t);
		BattleFxSet.Shot(tag + "_t" + t.ToString("F2"), new Vector3(3.2f, 4.6f, -3.2f), new Vector3(0f, 0.7f, 0f), 30f, PREVIEW);
	}
}
