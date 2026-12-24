// ============================================================================
// MOE > Red Laser Tune — 빨강 레이저를 원본 전투 녹화(2026-11-17, 사용자 제공)의 실측값에 맞춘다
// ============================================================================
// ColorLaserFx.Build()가 만든 red 변형 위에 덮어쓴다(ColorLaserFx.All이 Build 직후 호출).
// 실측(프레임 184~197 평균, 가산 기여 = 프레임 − 빔 직전 배경, 1칸 = 수직 91px):
//   빔 단면  코어 평탄부 ±0.06칸 (238,150,143) · 반치폭 ±0.12칸 · 헤일로 ±0.30칸에서 0 (H≈4°, 코어 채도 0.4)
//            → Assets/laser/laser_beam_red_ref.png (생성: mecha_build/fx_tools/make_red_beam.py, 상자 두께 0.60u 그대로)
//   총구     밝은 코어 0.18~0.26칸, 빛무리 ~0.45칸, 프레임마다 크기 흔들림 → muzzle_glow 크기 무작위 범위
//   명중     지속 중 표적 주변 빔 밖 밝은 픽셀 0.2%(먼 구간 0.0%) = 흰 구슬 없음 → hit의 흰 core·halo 끔
// 배치: Unity.exe -batchmode -quit -buildTarget android -projectPath <프로젝트> -executeMethod RedLaserTune.All
// ============================================================================
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class RedLaserTune
{
	const string TEX_SRC = "Assets/laser/laser_beam_red.png";
	const string TEX = "Assets/laser/laser_beam_red_ref.png";
	const string MAT = "Assets/fx_battle/Material/color_laser/laser_beam_red.mat";
	const string LASER = "Assets/laser/laser_beam_red.prefab";
	const string HIT = BattleFxSet.OUT + "1184_beam_attack_hit_red.prefab";
	const float MUZZLE_MIN = 0.35f, MUZZLE_MAX = 0.5f;
	static readonly string[] HIT_OFF = { "core", "halo" };
	const string PREVIEW_DIR = "_preview_redtune";

	[MenuItem("MOE/Red Laser Tune (all steps)")]
	public static void All()
	{
		Apply();
		Preview();
		ColorLaserFx.Preview();
		LaserTipRebuild.BuildBundles();
		Debug.Log("[RedTune] ALL DONE");
	}

	public static void Apply()
	{
		AssetDatabase.ImportAsset(TEX, ImportAssetOptions.ForceUpdate);
		CopyImport(TEX_SRC, TEX);
		Material m = AssetDatabase.LoadAssetAtPath<Material>(MAT);
		m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(TEX);
		if (m.mainTexture == null) throw new System.Exception("[RedTune] missing " + TEX);
		EditorUtility.SetDirty(m);
		Debug.Log("[RedTune] " + MAT + " tex=" + m.mainTexture.name + " tint=" + m.GetColor("_TintColor"));

		Edit(LASER, go =>
		{
			foreach (ParticleSystem ps in go.GetComponentsInChildren<ParticleSystem>(true))
			{
				if (ps.name != "muzzle_glow") continue;
				SerializedObject so = new SerializedObject(ps);
				BattleFxSet.SetRandomConst(so, "InitialModule.startSize", MUZZLE_MIN, MUZZLE_MAX);
				so.ApplyModifiedProperties();
				Debug.Log("[RedTune] muzzle_glow size " + MUZZLE_MIN + "~" + MUZZLE_MAX + " colour " + ps.startColor);
			}
		});
		Edit(HIT, go =>
		{
			foreach (ParticleSystem ps in go.GetComponentsInChildren<ParticleSystem>(true))
			{
				bool off = System.Array.IndexOf(HIT_OFF, ps.name) >= 0;
				if (off)
				{
					// Keep child active so CEManagerBattleEffect never fights inactive state; disable emission instead.
					ps.playOnAwake = false;
					ParticleSystem.EmissionModule em = ps.emission;
					em.enabled = false;
					em.rate = new ParticleSystem.MinMaxCurve(0f);
					em.SetBursts(new ParticleSystem.Burst[0]);
				}
				Debug.Log("[RedTune] hit child " + ps.name + (off ? "  -> emission OFF" : "") + "  size " + ps.startSize + " life " + ps.startLifetime + " col " + ps.startColor);
			}
		});
		AssetDatabase.SaveAssets();
	}

	static void Edit(string path, System.Action<GameObject> f)
	{
		GameObject go = Object.Instantiate(BattleFxSet.Load(path));
		go.name = Path.GetFileNameWithoutExtension(path);
		f(go);
		PrefabUtility.CreatePrefab(path, go);
		Object.DestroyImmediate(go);
		AssetImporter ai = AssetImporter.GetAtPath(path);
		ai.assetBundleName = "effects";
		ai.SaveAndReimport();
	}

	static void CopyImport(string src, string dst)
	{
		TextureImporter si = AssetImporter.GetAtPath(src) as TextureImporter;
		TextureImporter di = AssetImporter.GetAtPath(dst) as TextureImporter;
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

	// 단면 검증용: 검은 배경, 정사영 위에서 내려다봄, 빔 +Z 방향, 화면 1칸 = 100px → 픽셀 행이 곧 칸 단위 단면
	public static void Preview()
	{
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		GameObject b = Object.Instantiate(BattleFxSet.Load(LASER));
		b.transform.position = Vector3.zero;
		b.transform.rotation = Quaternion.LookRotation(Vector3.forward);
		b.transform.localScale = new Vector3(1f, 1f, 10f);
		BattleFxSet.Sim(b, 0.3f);
		GameObject cg = new GameObject("cam");
		Camera c = cg.AddComponent<Camera>();
		c.orthographic = true;
		c.orthographicSize = 1.6f;              // 320px 높이 = 3.2칸 → 100px/칸
		c.clearFlags = CameraClearFlags.SolidColor;
		c.backgroundColor = Color.black;
		cg.transform.position = new Vector3(0f, 5f, 2.4f);
		cg.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.left);
		RenderTexture rt = new RenderTexture(480, 320, 24);
		c.targetTexture = rt;
		c.Render();
		RenderTexture.active = rt;
		Texture2D t = new Texture2D(480, 320, TextureFormat.RGB24, false);
		t.ReadPixels(new Rect(0, 0, 480, 320), 0, 0);
		RenderTexture.active = null;
		Directory.CreateDirectory(PREVIEW_DIR);
		File.WriteAllBytes(PREVIEW_DIR + "/beam_profile_top.png", t.EncodeToPNG());
		Debug.Log("[RedTune] wrote " + PREVIEW_DIR + "/beam_profile_top.png");
	}
}
