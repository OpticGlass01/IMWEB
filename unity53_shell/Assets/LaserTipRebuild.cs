// ============================================================================
// MOE > Laser Tip Rebuild (1184)  — 레이저를 "팔 끝 총구 2개" 구조로 재조립 (2026-09-24)
// ============================================================================
// 근거:
//   · 1184 리그의 Point001/Point002 = 팔 캐논 끝 총구 헬퍼. attack_ready 0.6s ~
//     attack_action 내내 모델공간 (±0.355, 0.67, 0.56)에서 정면(+Z) 조준 고정 (FK 실측).
//   · 게임 코드: 레이저 투사체는 발사점마다 1발(CEWeaponFire), 레이저 액션 이펙트도
//     발사점마다 CreateEffect_Forward (Unit.cs:3205, 단 class != ASSAULT).
//   ⇒ 빔 2줄 = 발사점 2개 × 단일 빔.  총구 섬광 = laser_beam 자식(muzzle_glow, 2026-10-01).
//
// 단계: PreviewBefore → FixSuit(Point 헬퍼 배선) → BuildLaserPrefab(단일 빔 + 총구 섬광)
//       → BuildAction(옛 stream/flare 정리) → PreviewAfter → BuildBundles
// 배치: Unity.exe -batchmode -quit -buildTarget android -projectPath <이 프로젝트>
//         -executeMethod LaserTipRebuild.All -logFile <log>
// 프리뷰 PNG: <프로젝트>/_preview_lasertip/
// ============================================================================
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class LaserTipRebuild
{
	const string SUIT = "Assets/1184suit/GameObject/1184_model 1.prefab";
	const string ACTION = "Assets/1184suit/GameObject/1184_beam_attack_action.prefab";
	const string LASER = "Assets/laser/laser_beam.prefab";
	const string CLIP = "Assets/1184suit/AnimationClip/suit_attack_action.anim";
	const string PREVIEW_DIR = "_preview_lasertip";
	const float UNIT_SCALE = 1.4f;   // suit_tbl 2004 unit_scale
	const float SIM_TIME = 0.3f;     // 발사 후 프리뷰 시점

	[MenuItem("MOE/Laser Tip Rebuild (1184, all steps)")]
	public static void All()
	{
		// GUI 실행 시: 프리뷰가 새 빈 씬을 열기 전에 열린 씬의 미저장 변경을 묻는다
		if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
		Preview("before", false);
		FixSuit();
		BuildLaserPrefab.Build();
		BuildAction();
		Preview("after", true);
		BuildBundles();
		Debug.Log("[LaserTip] ALL DONE");
	}

	public static void FixSuit()
	{
		GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(SUIT);
		LinkSuitClips.FixPrefabAsset(go);
		GameObject fixedGo = AssetDatabase.LoadAssetAtPath<GameObject>(SUIT);
		// 루트 레이어 2(Ignore Raycast): 오프라인 맵은 MapNav.tilesLayer=0이라 레이어 0 슈트 루트의
		// SphereCollider가 배틀 탭을 가로채 OnTileNodeClick NRE (슈트 세션 10-01 실측, 기기 번들은 이미 2)
		fixedGo.layer = 2;
		EditorUtility.SetDirty(fixedGo);
		AssetDatabase.SaveAssets();
		CESuitResource res = fixedGo.GetComponent<CESuitResource>();
		string names = "";
		for (int i = 0; i < res.m_ListFirePoint_Normal.Length; i++) names += res.m_ListFirePoint_Normal[i].name + " ";
		Debug.Log("[LaserTip] suit fire points: " + names);
	}

	// 액션 이펙트 정리. 발사점마다 CreateEffect_Forward로 스폰되는 독립 이펙트라 빔과 수명이 따로 논다.
	//   (2026-09-25) stream(glow 스트레치 줄기) 제거 — 빔 끝 너머로 날아가는 잔상이 되고,
	//   빔과 겹치는 구간만 두꺼워져 두께가 일정하지 않았다. 빔 몸통은 laser_beam 하나가 담당.
	//   (2026-10-01) flare(glow_blue 총구 섬광) 제거 — 자체 타이머(방출 0.6s + 수명 0.12s, 첫 입자
	//   1/rate 늦음)로 빔(도달 0.08 + 굵기 0.10 + 유지 0.45s)과 생성·소멸이 어긋났다.
	//   같은 섬광을 laser_beam의 자식(muzzle_glow)으로 옮겨 빔과 함께 생성·파괴된다.
	//   ring/lines(BattleFxSet)는 발사 순간 1회성 강조라 여기 남는다.
	public static void BuildAction()
	{
		GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(ACTION);
		GameObject inst = PrefabUtility.InstantiatePrefab(asset) as GameObject;
		string removed = "";
		foreach (string n in new string[] { "beam_L", "stream", "beam_R", "flare" })
		{
			Transform t = inst.transform.Find(n);
			if (t != null) { Object.DestroyImmediate(t.gameObject); removed += n + " "; }
		}
		PrefabUtility.ReplacePrefab(inst, asset, ReplacePrefabOptions.ConnectToPrefab);
		Object.DestroyImmediate(inst);
		AssetDatabase.SaveAssets();
		Debug.Log("[LaserTip] action cleaned: removed " + (removed == "" ? "nothing" : removed) + "(muzzle glow lives in laser_beam)");
	}

	// ---- 프리뷰: 1184 attack_action 포즈 + 레이저(Proceed 상태) + 액션 이펙트(SIM_TIME 시점) ----
	//   before = 현행 배선(레이저=유닛 루트 y0, 액션=center)
	//   after  = 새 배선(레이저·액션 모두 Point001/Point002)
	public static void Preview(string tag, bool atTips)
	{
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

		GameObject lightGo = new GameObject("light");
		Light lt = lightGo.AddComponent<Light>();
		lt.type = LightType.Directional;
		lt.intensity = 1.1f;
		lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

		// Mobile/Diffuse는 _Color가 없어 흰 바닥이 됨 → 가산합성 판별 불가. 어두운 Unlit.
		Material grid = new Material(Shader.Find("Unlit/Color"));
		grid.color = new Color(0.22f, 0.28f, 0.34f);
		Material floor = new Material(Shader.Find("Unlit/Color"));
		floor.color = new Color(0.08f, 0.1f, 0.13f);
		GameObject fl = GameObject.CreatePrimitive(PrimitiveType.Quad);
		fl.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
		fl.transform.position = new Vector3(0f, -0.002f, 3f);
		fl.transform.localScale = new Vector3(14f, 16f, 1f);
		fl.GetComponent<Renderer>().sharedMaterial = floor;
		for (int i = -6; i <= 6; i++)   // 1타일 = 1u 격자 (타일 경계 = ±0.5)
		{
			Line(grid, new Vector3(i + 0.5f, 0f, 3f), new Vector3(0.02f, 0.001f, 16f));
			Line(grid, new Vector3(0f, 0f, i + 3.5f), new Vector3(14f, 0.001f, 0.02f));
		}

		GameObject suitAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SUIT);
		GameObject suit = PrefabUtility.InstantiatePrefab(suitAsset) as GameObject;
		suit.transform.position = Vector3.zero;
		suit.transform.rotation = Quaternion.identity;
		suit.transform.localScale = Vector3.one * UNIT_SCALE;
		AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(CLIP);
		if (clip != null) clip.SampleAnimation(suit, SIM_TIME);

		Transform[] tips = new Transform[] { FindDeep(suit.transform, "Point001"), FindDeep(suit.transform, "Point002") };
		CESuitResource res = suit.GetComponent<CESuitResource>();
		string log = "[LaserTip] preview " + tag + ":";
		for (int i = 0; i < tips.Length; i++)
			if (tips[i] != null) log += " " + tips[i].name + "=" + V(tips[i].position) + " fwd=" + V(tips[i].forward);
		if (res != null && res.m_CenterPoint != null) log += " center=" + V(res.m_CenterPoint.position);
		Debug.Log(log);

		GameObject laser = AssetDatabase.LoadAssetAtPath<GameObject>(LASER);
		GameObject action = AssetDatabase.LoadAssetAtPath<GameObject>(ACTION);
		CEBattleWeaponLaser lw = laser.GetComponent<CEBattleWeaponLaser>();
		float len = lw.m_ScaleRate * 10f / lw.m_BaseDistance;   // PlayAnimation: m_Distance = 10

		if (atTips)
		{
			for (int i = 0; i < tips.Length; i++)
			{
				Spawn(laser, tips[i].position, len);
				SpawnAction(action, tips[i].position);
			}
		}
		else
		{
			Spawn(laser, suit.transform.position, len);                         // 발사점 배열 비어 있음 → 유닛 루트
			Vector3 c = (res != null && res.m_CenterPoint != null) ? res.m_CenterPoint.position : suit.transform.position;
			SpawnAction(action, c);                                              // ASSAULT → center, 유닛 방향
		}

		Shot(tag + "_game", new Vector3(5.5f, 6.5f, -2.5f), new Vector3(0f, 0.6f, 2.2f), 32f, false);
		Shot(tag + "_side", new Vector3(7f, 1.0f, 2.5f), new Vector3(0f, 0.8f, 2.5f), 3.2f, true);
		Shot(tag + "_back", new Vector3(0f, 2.2f, -3.5f), new Vector3(0f, 0.8f, 3f), 40f, false);
	}

	static void Spawn(GameObject laser, Vector3 pos, float len)
	{
		GameObject g = Object.Instantiate(laser);
		g.transform.position = pos;
		g.transform.rotation = Quaternion.LookRotation(Vector3.forward);
		g.transform.localScale = new Vector3(1f, 1f, len);   // Proceed 상태 (m_StartThickness=1 → 두께 1)
		foreach (ParticleSystem ps in g.GetComponentsInChildren<ParticleSystem>(true))   // muzzle_glow
			ps.Simulate(SIM_TIME, false, true);
	}

	static void SpawnAction(GameObject action, Vector3 pos)
	{
		GameObject g = Object.Instantiate(action);
		g.transform.position = pos;
		g.transform.rotation = Quaternion.LookRotation(Vector3.forward);
		foreach (ParticleSystem ps in g.GetComponentsInChildren<ParticleSystem>(true))
			ps.Simulate(SIM_TIME, false, true);
	}

	static void Line(Material m, Vector3 pos, Vector3 scale)
	{
		GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
		g.transform.position = pos;
		g.transform.localScale = scale;
		g.GetComponent<Renderer>().sharedMaterial = m;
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
		Debug.Log("[LaserTip] shot " + name);
	}

	static Transform FindDeep(Transform t, string n)
	{
		if (t.name == n) return t;
		for (int i = 0; i < t.childCount; i++)
		{
			Transform r = FindDeep(t.GetChild(i), n);
			if (r != null) return r;
		}
		return null;
	}

	static string V(Vector3 v)
	{
		return "(" + v.x.ToString("F2") + "," + v.y.ToString("F2") + "," + v.z.ToString("F2") + ")";
	}

	public static void BuildBundles()
	{
		string outDir = "AssetBundlesAndroid";
		if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);
		BuildPipeline.BuildAssetBundles(outDir, BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.Android);
		AssetDatabase.Refresh();
		Debug.Log("[LaserTip] bundles built -> " + Path.GetFullPath(outDir));
	}
}
