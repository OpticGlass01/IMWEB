// ============================================================================
// MOE > Missile Flame Rebuild — 배기 불꽃을 미사일에 고정 (2026-09-26)
// ============================================================================
// 단계: Preview("before") → BuildMissilePrefab.Build() → Preview("after") → 번들 빌드
// 프리뷰: 미사일을 m_Speed로 FLIGHT초 비행시키며 파티클을 스텝마다 Simulate →
//   World 공간이면 지나온 경로에 불꽃/연기가 남고(잔상), Local이면 꼬리에만 붙는다.
//   after 에는 비교용으로 aw_fireline_01(이전 불꽃 텍스처) 변형 1줄을 같이 그린다(저장 안 함).
// 프리뷰 PNG: <프로젝트>/_preview_missile/
// ============================================================================
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class MissileFlameRebuild
{
	const string MISSILE = "Assets/missile/missile_02.prefab";
	const string ALT_TEX = "Assets/fx_battle/Texture2D/aw_fireline_01-CAB-16996484c8a8eced1cb073b72c13ca9b-4325083340061619221.png";
	const string PREVIEW_DIR = "_preview_missile";
	const float FLIGHT = 0.25f, DT = 0.02f, HEIGHT = 0.8f;

	[MenuItem("MOE/Missile Flame Rebuild (all steps)")]
	public static void All()
	{
		if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
		Preview("before", false);
		BuildMissilePrefab.Build();
		Preview("after", true);
		LaserTipRebuild.BuildBundles();
		Debug.Log("[MissileFlame] ALL DONE");
	}

	public static void Preview(string tag, bool withAlt)
	{
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		GameObject lightGo = new GameObject("light");
		Light lt = lightGo.AddComponent<Light>();
		lt.type = LightType.Directional;
		lt.intensity = 1.1f;
		lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
		Material floor = new Material(Shader.Find("Unlit/Color"));
		floor.color = new Color(0.08f, 0.1f, 0.13f);
		GameObject fl = GameObject.CreatePrimitive(PrimitiveType.Quad);
		fl.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
		fl.transform.position = new Vector3(0f, -0.002f, 1f);
		fl.transform.localScale = new Vector3(12f, 8f, 1f);
		fl.GetComponent<Renderer>().sharedMaterial = floor;

		GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(MISSILE);
		Fly(asset, 0f, null);
		if (withAlt)
		{
			Material alt = new Material(Shader.Find("Particles/Additive"));
			alt.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
			alt.mainTexture = AssetDatabase.LoadAssetAtPath<Texture>(ALT_TEX);
			Fly(asset, 1.2f, alt);
		}

		Shot(tag + "_game", new Vector3(0.2f, 5.5f, -3.5f), new Vector3(0f, HEIGHT, 0.6f), 34f, false);
		Shot(tag + "_side", new Vector3(-1f, HEIGHT + 0.6f, -8f), new Vector3(-1f, HEIGHT + 0.6f, 0f), 1.6f, true);
		Shot(tag + "_close", new Vector3(0.6f, HEIGHT + 1.2f, -1.6f), new Vector3(0.6f, HEIGHT, 0f), 22f, false);
	}

	// 루트를 +X로 m_Speed 등속 비행(CEBattleWeaponMissile.FixedUpdate처럼 forward=진행방향),
	// 매 스텝 파티클 Simulate. 최종 위치 x = +0.6
	static void Fly(GameObject asset, float row, Material swap)
	{
		GameObject g = Object.Instantiate(asset);
		CEBattleWeaponMissile w = g.GetComponent<CEBattleWeaponMissile>();
		float speed = w != null ? w.m_Speed : 8f;
		Vector3 end = new Vector3(0.6f, HEIGHT + row, row * 0.5f);
		Vector3 dir = Vector3.right;
		g.transform.rotation = Quaternion.LookRotation(dir);
		ParticleSystem[] ps = g.GetComponentsInChildren<ParticleSystem>(true);
		if (swap != null)
			foreach (ParticleSystem p in ps)
			{
				if (p.name != "exhaust") continue;
				p.GetComponent<ParticleSystemRenderer>().sharedMaterial = swap;
				ParticleSystem.TextureSheetAnimationModule tsa = p.textureSheetAnimation;
				tsa.enabled = false;   // aw_fireline_01 = 1 frame
			}
		int steps = Mathf.RoundToInt(FLIGHT / DT);
		for (int i = 0; i <= steps; i++)
		{
			g.transform.position = end - dir * speed * (FLIGHT - i * DT);
			foreach (ParticleSystem p in ps) p.Simulate(DT, false, i == 0);
		}
		string log = "[MissileFlame] " + (swap != null ? "alt(aw_fireline_01)" : "prefab") + " speed=" + speed;
		foreach (ParticleSystem p in ps)
		{
			ParticleSystem.Particle[] buf = new ParticleSystem.Particle[p.maxParticles];
			int n = p.GetParticles(buf);
			float far = 0f;
			for (int k = 0; k < n; k++)
			{
				Vector3 wp = p.simulationSpace == ParticleSystemSimulationSpace.Local ? p.transform.TransformPoint(buf[k].position) : buf[k].position;
				far = Mathf.Max(far, (wp - g.transform.position).magnitude);
			}
			log += "  " + p.name + ": " + p.simulationSpace + " alive=" + n + " farthest from missile=" + far.ToString("F2") + "u";
		}
		Debug.Log(log);
	}

	static void Shot(string name, Vector3 from, Vector3 at, float fovOrSize, bool ortho)
	{
		GameObject cg = new GameObject("cam");
		Camera cam = cg.AddComponent<Camera>();
		cam.clearFlags = CameraClearFlags.SolidColor;
		cam.backgroundColor = new Color(0.05f, 0.06f, 0.08f);
		cam.orthographic = ortho;
		if (ortho) cam.orthographicSize = fovOrSize; else cam.fieldOfView = fovOrSize;
		cam.nearClipPlane = 0.05f;
		cam.farClipPlane = 100f;
		cg.transform.position = from;
		cg.transform.LookAt(at);
		RenderTexture rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
		cam.targetTexture = rt;
		cam.Render();
		RenderTexture.active = rt;
		Texture2D tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
		tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
		tex.Apply();
		RenderTexture.active = null;
		cam.targetTexture = null;
		if (!Directory.Exists(PREVIEW_DIR)) Directory.CreateDirectory(PREVIEW_DIR);
		File.WriteAllBytes(Path.Combine(PREVIEW_DIR, name + ".png"), tex.EncodeToPNG());
		Object.DestroyImmediate(rt);
		Object.DestroyImmediate(cg);
	}
}
