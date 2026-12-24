// ============================================================================
// MOE > 424 Clip Proportion Fix — 차용 클립셋의 위치 커브를 424 뼈 길이로 보정 (2026-09-25)
// ============================================================================
// 증상: 배틀에서 424의 메시 섬(파츠)이 서로 겹침. 에디터 레스트 포즈는 정상.
// 원인: Assets/424suit/clips(11개)는 다른 리그에서 차용한 세트라, 루트 외 모든 본의
//   위치 커브가 "공여 리그의 뼈 길이" 상수다. 재생 순간 424 골격이 공여 비율로 접힌다.
//     UpperArm  -0.041 (424 레스트 -0.198)     Clavicle z ±0.048 (424 ±0.191)
//     Thigh z   ±0.053 (424 ±0.199)            Spine     -0.058 (424 -0.119)
//   → 어깨·골반·팔이 몸통 안으로 들어가 섬이 겹친다. (회전 커브는 무관)
// 보정: Bip001(루트) 제외 모든 본 위치 커브의 키 값에 (424 레스트 − 공여 중앙값)을 더함.
//   상수 커브 → 424 레스트 그대로, 움직이는 커브(Thigh 등) → 움직임 모양 보존 + 424 골격.
//   공여 중앙값 = 클립셋 전체 키의 축별 중앙값(= 공여 뼈 길이). 재실행해도 오프셋 0 → 멱등.
//   회전, 루트 위치(COM 상하·점프)는 그대로 둔다.
// 프리뷰 PNG: <프로젝트>/_preview_424/  (rest | Animator 재생 idle | Animator 재생 attack_ready)
// ============================================================================
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public class Fix424Clips
{
	const string PREFAB = "Assets/424suit/GameObject/prefab_model_fixed.prefab";
	const string CONTROLLER = "Assets/424suit/_control.controller";
	const string CLIP_DIR = "Assets/424suit/";
	const string RIG_ROOT = "scale_position";   // 클립 경로(Bip001/…)의 기준 노드
	const string ROOT_BONE = "Bip001";
	const string PREVIEW_DIR = "_preview_424";

	// 레이저 v2(단일 빔 흰 코어·노이즈 0 / 줄기 제거·섬광 1/2) + 424 클립 보정 + 번들 빌드 한 번에
	[MenuItem("MOE/Laser v2 + 424 Clip Fix (all steps)")]
	public static void All()
	{
		if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
		Preview("before");
		Fix();
		Preview("after");
		BuildLaserPrefab.Build();
		LaserTipRebuild.BuildAction();
		LaserTipRebuild.Preview("after", true);
		LaserTipRebuild.BuildBundles();
		Debug.Log("[Fix424] ALL DONE");
	}

	[MenuItem("MOE/424 Clip Proportion Fix")]
	public static void Fix()
	{
		Transform rig = FindDeep(AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB).transform, RIG_ROOT);
		List<AnimationClip> clips = Clips();

		// 1) 공여 뼈 길이 = 클립셋 전체 키값의 (경로, 축)별 중앙값
		Dictionary<string, List<float>> vals = new Dictionary<string, List<float>>();
		foreach (AnimationClip clip in clips)
			foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(clip))
			{
				if (!IsBonePosition(b)) continue;
				string k = b.path + "|" + b.propertyName;
				if (!vals.ContainsKey(k)) vals[k] = new List<float>();
				foreach (Keyframe kf in AnimationUtility.GetEditorCurve(clip, b).keys) vals[k].Add(kf.value);
			}

		// 2) 모든 키에 (424 레스트 − 중앙값) 가산
		Dictionary<string, float> offsets = new Dictionary<string, float>();
		int shifted = 0, unbound = 0;
		foreach (AnimationClip clip in clips)
		{
			foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(clip))
			{
				if (!IsBonePosition(b)) continue;
				Transform t = rig.Find(b.path);
				if (t == null) { unbound++; continue; }   // 공여 리그에만 있는 본 → 424에 없음, 무시
				string k = b.path + "|" + b.propertyName;
				float d = Axis(t.localPosition, b.propertyName) - Median(vals[k]);
				offsets[k] = d;
				if (Mathf.Abs(d) < 0.00001f) continue;
				AnimationCurve cv = AnimationUtility.GetEditorCurve(clip, b);
				Keyframe[] ks = cv.keys;
				for (int i = 0; i < ks.Length; i++) ks[i].value += d;
				cv.keys = ks;
				AnimationUtility.SetEditorCurve(clip, b, cv);
				shifted++;
			}
			EditorUtility.SetDirty(clip);
		}
		AssetDatabase.SaveAssets();

		string log = "[Fix424] clips=" + clips.Count + " curves shifted=" + shifted + " unbound(skipped)=" + unbound + "\n";
		List<string> keys = new List<string>(offsets.Keys);
		keys.Sort();
		foreach (string k in keys)
			if (Mathf.Abs(offsets[k]) >= 0.005f)
				log += "  " + k.Substring(k.LastIndexOf('/') + 1) + "  +" + offsets[k].ToString("F3") + "\n";
		Debug.Log(log);
	}

	static List<AnimationClip> Clips()
	{
		AnimatorController ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER);
		List<AnimationClip> clips = new List<AnimationClip>();
		foreach (AnimationClip c in ac.animationClips)
		{
			if (clips.Contains(c)) continue;
			if (!AssetDatabase.GetAssetPath(c).StartsWith(CLIP_DIR))
			{
				Debug.LogWarning("[Fix424] skip clip outside " + CLIP_DIR + ": " + AssetDatabase.GetAssetPath(c));
				continue;
			}
			clips.Add(c);
		}
		return clips;
	}

	static bool IsBonePosition(EditorCurveBinding b)
	{
		return b.type == typeof(Transform) && b.propertyName.StartsWith("m_LocalPosition.") && b.path != ROOT_BONE;
	}

	static float Axis(Vector3 v, string prop)
	{
		if (prop.EndsWith(".x")) return v.x;
		if (prop.EndsWith(".y")) return v.y;
		return v.z;
	}

	static float Median(List<float> l)
	{
		List<float> s = new List<float>(l);
		s.Sort();
		return s[s.Count / 2];
	}

	// ---- 프리뷰: 실제 Animator(런타임과 같은 바인딩)로 상태 재생 후 렌더 ----
	public static void Preview(string tag)
	{
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		GameObject lightGo = new GameObject("light");
		Light lt = lightGo.AddComponent<Light>();
		lt.type = LightType.Directional;
		lt.intensity = 1.1f;
		lightGo.transform.rotation = Quaternion.Euler(40f, 150f, 0f);

		GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
		string[] states = new string[] { null, "suit_idle", "suit_attack_ready" };   // null = 레스트
		string log = "[Fix424] preview " + tag + ":";
		for (int i = 0; i < states.Length; i++)
		{
			GameObject g = (GameObject)Object.Instantiate(asset);
			g.transform.position = new Vector3((i - 1) * 1.4f, 0f, 0f);
			Transform clav = FindDeep(g.transform, "Bip001 L Clavicle");
			Vector3 before = clav.position;
			if (states[i] != null)
			{
				Animator an = g.GetComponent<Animator>();
				an.Rebind();
				an.Play(states[i], 0, 0.3f);
				an.Update(0f);
				an.Update(0.05f);
			}
			log += "  [" + (states[i] == null ? "rest" : states[i]) + "] L Clavicle moved " + (clav.position - before).magnitude.ToString("F3")
				+ " shoulder width " + (clav.position - FindDeep(g.transform, "Bip001 R Clavicle").position).magnitude.ToString("F3");
		}
		Debug.Log(log);

		Shot(tag + "_front", new Vector3(0f, 0.55f, 5f), new Vector3(0f, 0.4f, 0f));
		Shot(tag + "_back", new Vector3(0f, 0.55f, -5f), new Vector3(0f, 0.4f, 0f));
		Shot(tag + "_34", new Vector3(3.5f, 2.2f, 3.5f), new Vector3(0f, 0.35f, 0f));
	}

	static void Shot(string name, Vector3 from, Vector3 at)
	{
		GameObject cg = new GameObject("cam");
		Camera cam = cg.AddComponent<Camera>();
		cam.clearFlags = CameraClearFlags.SolidColor;
		cam.backgroundColor = new Color(0.45f, 0.45f, 0.48f);
		cam.orthographic = true;
		cam.orthographicSize = 1.1f;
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
}
