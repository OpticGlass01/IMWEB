// ============================================================================
// MOE > Color Lasers (all steps) — 파랑 1184 레이저와 같은 템플릿의 색 변형 (2026-11-10)
// ============================================================================
// 템플릿 = 현재 파랑 레이저 3종. 구조·타이밍·크기·셰이더는 그대로 복제하고 색만 바꾼다.
//   laser_beam               빔 몸통(CEBattleWeaponLaser) + muzzle_glow   → laser_beam_<색>
//   1184_beam_attack_action  ring + lines                                  → fx_battle/Custom/1184_beam_attack_action_<색>
//   1184_beam_attack_hit     784 명중 구조 + rays/core/halo                 → fx_battle/Custom/1184_beam_attack_hit_<색>
// 색을 바꾸는 두 가지:
//   텍스처 — <프로젝트>/color_laser_map.tsv(mecha_build/fx_tools/color_laser_tex.py가 씀)의 파랑 텍스처 → 색 텍스처.
//     팩에 같은 모양·그 색 원본이 있으면 원본(주황: aw_explosion_04, max_particle_03), 없으면 색상 회전본(recolor_out).
//     머티리얼은 파랑 머티리얼을 복제(셰이더·틴트 유지)하고 텍스처만 교체 → Material/color_laser/<파랑 머티리얼>_<색>.mat.
//     임포트 설정도 파랑 텍스처의 것을 복사(안드로이드 포맷 포함).
//   색 값 — 파티클의 모든 색(Start Color, Color over Lifetime 키 등) 중 채도 > SAT_MIN인 것은 색상만 테마로 바꾼다.
//     채도·명도·알파는 유지. 흰색·회색(예: 회색 파생 텍스처의 틴트)은 그대로 공유.
//     테마 색상 = 팩 형제 텍스처 중앙값(mecha_build/fx_tools/tex_recolor.py THEMES: 주황 30°, 보라 276°).
// 배치: Unity.exe -batchmode -quit -buildTarget android -projectPath <프로젝트> -executeMethod ColorLaserFx.All
// 프리뷰 PNG: <프로젝트>/_preview_colorlaser/
// ============================================================================
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class ColorLaserFx
{
	const string MAP = "color_laser_map.tsv";
	const string CL_MAT = "Assets/fx_battle/Material/color_laser/";
	const string PREVIEW_DIR = "_preview_colorlaser";
	const string LASER = "Assets/laser/laser_beam";
	const string ACTION_BLUE = "Assets/1184suit/GameObject/1184_beam_attack_action";
	const string ACTION = BattleFxSet.OUT + "1184_beam_attack_action";
	const string HIT = BattleFxSet.OUT + "1184_beam_attack_hit";
	const float SAT_MIN = 0.05f;
	// 11-12 red = 원본 화면 ref_8의 분홍-빨강 레이저(빔 H348). 텍스처는 전부 원본(784 명중 그대로 + glow_hot_red + glowring_white).
	static readonly string[] COLORS = { "orange", "purple", "red" };
	static readonly float[] HUES = { 30f / 360f, 276f / 360f, 348f / 360f };
	// 11-12 비교 검증: 보라 명중만 흰 코어가 과대(회전본 glow_blue_001_purple이 더 하얗다) → 코어만 축소
	const float PURPLE_CORE = 0.6f;

	[MenuItem("MOE/Color Lasers (all steps)")]
	public static void All()
	{
		if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
		Build();
		RedLaserTune.Apply();   // 11-17 red = 원본 녹화 실측값으로 덮어씀(Build가 되돌리므로 매번 다시 적용)
		Preview();
		LaserTipRebuild.BuildBundles();
		Debug.Log("[ColorLaser] ALL DONE");
	}

	public static void Build()
	{
		BattleFxSet.Dir(CL_MAT);
		Dictionary<string, string> map = new Dictionary<string, string>();   // "<파랑 텍스처>|<색>" → 텍스처 에셋
		foreach (string line in File.ReadAllLines(MAP))
		{
			string[] f = line.Split('\t');
			if (f.Length == 3) map[f[0] + "|" + f[1]] = f[2];
		}
		for (int i = 0; i < COLORS.Length; i++)
		{
			Make(LASER + ".prefab", LASER + "_" + COLORS[i] + ".prefab", i, map);
			Make(ACTION_BLUE + ".prefab", ACTION + "_" + COLORS[i] + ".prefab", i, map);
			Make(HIT + ".prefab", HIT + "_" + COLORS[i] + ".prefab", i, map);
		}
		AssetDatabase.SaveAssets();
	}

	static void Make(string src, string dst, int ci, Dictionary<string, string> map)
	{
		GameObject go = Object.Instantiate(BattleFxSet.Load(src));
		go.name = Path.GetFileNameWithoutExtension(dst);
		string log = "[ColorLaser] " + go.name + " <- " + Path.GetFileName(src);
		foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
		{
			Material[] ms = r.sharedMaterials;
			for (int k = 0; k < ms.Length; k++)
			{
				Material m = Variant(ms[k], ci, map);
				if (m != ms[k]) log += "\n   " + r.name + ": " + ms[k].name + " -> " + m.name + " (" + m.mainTexture.name + ")";
				ms[k] = m;
			}
			r.sharedMaterials = ms;
		}
		foreach (ParticleSystem ps in go.GetComponentsInChildren<ParticleSystem>(true))
		{
			if (ps.maxParticles > 256) ps.maxParticles = 256;
			Color before = ps.startColor;
			int n = Rehue(new SerializedObject(ps), HUES[ci]);
			if (n > 0) log += "\n   " + ps.name + ": " + n + " colour value(s) -> hue " + (HUES[ci] * 360f).ToString("F0")
				+ "  startColor " + before + " -> " + ps.startColor;
			if (COLORS[ci] == "purple" && ps.name == "core")
			{
				ps.startSize *= PURPLE_CORE;
				log += "\n   core: startSize x" + PURPLE_CORE + " -> " + ps.startSize;
			}
		}
		foreach (Component c in go.GetComponentsInChildren<Component>(true))
			if (c == null) log += "\n   !! missing script";
		PrefabUtility.CreatePrefab(dst, go);
		Object.DestroyImmediate(go);
		AssetImporter ai = AssetImporter.GetAtPath(dst);
		ai.assetBundleName = "effects";
		ai.SaveAndReimport();
		Debug.Log(log);
	}

	// 파랑 머티리얼 → 색 머티리얼: 텍스처가 맵에 있으면 교체, 틴트가 유색이면 색상 회전. 둘 다 아니면 표준 셰이더로 정규화.
	static Material Variant(Material m, int ci, Dictionary<string, string> map)
	{
		if (m == null) return m;
		string path;
		bool mapped = m.mainTexture != null && map.TryGetValue(m.mainTexture.name + "|" + COLORS[ci], out path);
		if (!mapped) path = null;
		bool tinted = m.HasProperty("_TintColor") && Sat(m.GetColor("_TintColor")) > SAT_MIN;
		if (!mapped && !tinted) return m;
		string mp = CL_MAT + m.name + "_" + COLORS[ci] + ".mat";
		Texture2D tex = m.mainTexture as Texture2D;
		if (mapped)
		{
			CopyImport(AssetDatabase.GetAssetPath(m.mainTexture), path);
			tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
			if (tex == null) throw new System.Exception("[ColorLaser] missing texture " + path);
		}
		string texName = tex != null ? tex.name : "";
		string shName = BattleFxSet.StandardShaderFor(texName, m);
		Color tint = tinted ? Hue(m.GetColor("_TintColor"), HUES[ci]) : new Color(0.5f, 0.5f, 0.5f, 0.5f);
		Material v = BattleFxSet.LoadOrCreateParticleMat(mp, tex, shName, tint);
		return v;
	}

	static void CopyImport(string src, string dst)
	{
		TextureImporter si = AssetImporter.GetAtPath(src) as TextureImporter;
		TextureImporter di = AssetImporter.GetAtPath(dst) as TextureImporter;
		if (si == null || di == null) throw new System.Exception("[ColorLaser] no importer for " + (si == null ? src : dst));
		di.textureType = si.textureType;
		di.wrapMode = si.wrapMode;
		di.filterMode = si.filterMode;
		di.mipmapEnabled = false;
		di.alphaIsTransparency = si.alphaIsTransparency;
		int maxSize = Mathf.Clamp(si.maxTextureSize > 0 ? Mathf.Min(si.maxTextureSize, 256) : 256, 32, 256);
		TextureImporterFormat fmt = si.alphaIsTransparency ? TextureImporterFormat.ETC2_RGBA8 : TextureImporterFormat.ETC_RGB4;
		di.textureFormat = fmt;
		di.maxTextureSize = maxSize;
		di.SetPlatformTextureSettings("Android", maxSize, fmt);
		di.SaveAndReimport();
	}

	// 직렬화된 모든 색(Start Color min/max, 그라디언트 키, 속도별 색 …) 중 유색만 색상 교체
	static int Rehue(SerializedObject so, float hue)
	{
		int n = 0;
		SerializedProperty it = so.GetIterator();
		while (it.Next(true))
		{
			if (it.propertyType != SerializedPropertyType.Color || Sat(it.colorValue) <= SAT_MIN) continue;
			it.colorValue = Hue(it.colorValue, hue);
			n++;
		}
		so.ApplyModifiedProperties();
		return n;
	}

	static float Sat(Color c) { float h, s, v; Color.RGBToHSV(c, out h, out s, out v); return s; }

	static Color Hue(Color c, float hue)
	{
		float h, s, v;
		Color.RGBToHSV(c, out h, out s, out v);
		Color o = Color.HSVToRGB(hue, s, v);
		o.a = c.a;
		return o;
	}

	// ================================================================ preview
	// BattleFxSet.LaserTimelineFrame과 같은 장면(1184 attack_action 포즈, 발사점 2개, 정면 3칸 표적) × 색 3개
	public static void Preview()
	{
		foreach (string tag in new string[] { "blue", "orange", "purple", "red" })
		{
			foreach (float t in new float[] { 0.1f, 0.35f }) Timeline(tag, t);
			HitFrame(tag, 0.2f);
		}
	}

	static string P(string basePath, string tag)
	{
		if (tag != "blue") return basePath + "_" + tag + ".prefab";
		return (basePath == ACTION ? ACTION_BLUE : basePath) + ".prefab";
	}

	static void Timeline(string tag, float t)
	{
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		BattleFxSet.Stage(false);
		GameObject u = GameObject.CreatePrimitive(PrimitiveType.Capsule);
		u.transform.position = new Vector3(0f, 0.7f, 3f);
		u.transform.localScale = new Vector3(0.6f, 0.7f, 0.6f);
		Material um = new Material(Shader.Find("Unlit/Color"));
		um.color = new Color(0.35f, 0.38f, 0.45f);
		u.GetComponent<Renderer>().sharedMaterial = um;

		GameObject suit = BattleFxSet.Pose("Assets/1184suit/GameObject/1184_model 1.prefab", null, 0.3f);
		GameObject laser = BattleFxSet.Load(P(LASER, tag));
		GameObject fx = BattleFxSet.Load(P(ACTION, tag));
		foreach (string n in new string[] { "Point001", "Point002" })
		{
			Transform tip = BattleFxSet.FindDeep(suit.transform, n);
			GameObject b = Object.Instantiate(laser);
			b.transform.position = tip.position;
			b.transform.rotation = Quaternion.LookRotation(Vector3.forward);
			b.transform.localScale = new Vector3(1f, 1f, Mathf.Min(t / 0.08f, 1f) * 10f);
			BattleFxSet.Sim(b, t);
			GameObject e = Object.Instantiate(fx);
			e.transform.position = tip.position;
			e.transform.forward = Vector3.forward;
			BattleFxSet.Sim(e, t);
		}
		GameObject h = Object.Instantiate(BattleFxSet.Load(P(HIT, tag)));
		h.transform.position = new Vector3(0f, 0.84f, 3f);
		h.transform.forward = Vector3.forward;
		BattleFxSet.Sim(h, t);
		BattleFxSet.Shot("laser_" + tag + "_t" + t.ToString("F2"), new Vector3(4.2f, 5.2f, -2.2f), new Vector3(0f, 0.7f, 1.6f), 38f, PREVIEW_DIR);
	}

	static void HitFrame(string tag, float t)
	{
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		BattleFxSet.Stage(true);
		GameObject e = Object.Instantiate(BattleFxSet.Load(P(HIT, tag)));
		e.transform.position = new Vector3(0f, 0.84f, 0f);
		e.transform.forward = Vector3.forward;
		BattleFxSet.Sim(e, t);
		BattleFxSet.Shot("hit_" + tag + "_t" + t.ToString("F2"), new Vector3(3.2f, 4.6f, -3.2f), new Vector3(0f, 0.7f, 0f), 30f, PREVIEW_DIR);
	}
}
