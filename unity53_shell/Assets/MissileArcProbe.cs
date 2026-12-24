// ============================================================================
// MOE > Missile Arc Probe (424) — 424 발사점에서 나가는 미사일 궤도를 엔진 공식 그대로 재현 (2026-09-26)
// ============================================================================
// CEWeaponFire.NIFPLLDGONH:
//   dir  = normalize(fp.forward + fp.up * Random(-rndY, rndY) + fp.right * Random(-rndX, rndX))
//   s    = m_FireStrength, clamp: s <= dist/2 (그리고 dist/s <= 50)
//   kick = fp.position + dir * s
//   path = fp → kick → (kick에서 target 방향으로 s 간격 점들) → target   (iTween Catmull-Rom)
// 424를 unit_scale 1.4, +Z를 보게 세우고 suit_attack_action 자세에서 fire_point_001/002를 읽어
// 목표(정면 DIST칸, 중심 높이 CENTER_Y)까지 d2 = -rndY / 0 / +rndY 경로의 최고점·최저점을 로그와 PNG로 남긴다.
// 프리뷰 PNG: <프로젝트>/_preview_missile_arc/
// ============================================================================
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class MissileArcProbe
{
	const string SUIT = "Assets/424suit/GameObject/prefab_model_fixed.prefab";
	const string MISSILE = "Assets/missile/missile_02.prefab";
	const string PREVIEW_DIR = "_preview_missile_arc";
	const float UNIT_SCALE = 1.4f;   // suit_tbl 2005 unit_scale
	const float CENTER_Y = 0.84f;    // 목표 유닛 center 높이(0.6 x 1.4)

	[MenuItem("MOE/Missile Arc Probe (424)")]
	public static void Probe()
	{
		Render("probe", 3f);
	}

	public static void Render(string tag, float dist)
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
		fl.transform.position = new Vector3(0f, -0.002f, 2f);
		fl.transform.localScale = new Vector3(8f, 10f, 1f);
		fl.GetComponent<Renderer>().sharedMaterial = floor;

		GameObject suit = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(SUIT));
		suit.transform.position = Vector3.zero;
		suit.transform.rotation = Quaternion.identity;
		suit.transform.localScale = Vector3.one * UNIT_SCALE;
		Animator an = suit.GetComponent<Animator>();
		an.Rebind();
		an.Play("suit_attack_action", 0, 0.2f);
		an.Update(0f);
		an.Update(0.05f);

		CEBattleWeaponMissile w = AssetDatabase.LoadAssetAtPath<GameObject>(MISSILE).GetComponent<CEBattleWeaponMissile>();
		Vector3 target = new Vector3(0f, CENTER_Y, dist);
		GameObject tgt = GameObject.CreatePrimitive(PrimitiveType.Sphere);
		tgt.transform.position = target;
		tgt.transform.localScale = Vector3.one * 0.15f;

		string log = "[MissileArc] " + tag + "  rndX=" + w.m_FireAngleRandomX + " rndY=" + w.m_FireAngleRandomY
			+ " strength=" + w.m_FireStrength + " dist=" + dist + "\n";
		string[] names = new string[] { "fire_point_001", "fire_point_002" };
		float[] d2s = w.m_FireAngleRandomY > 0f
			? new float[] { -w.m_FireAngleRandomY, 0f, w.m_FireAngleRandomY }
			: new float[] { 0f };
		Color[] cols = new Color[] { new Color(1f, 0.3f, 0.3f), new Color(1f, 1f, 1f), new Color(0.3f, 1f, 0.4f) };
		foreach (string n in names)
		{
			Transform fp = FindDeep(suit.transform, n);
			log += "  " + n + " pos=" + V(fp.position) + " fwd=" + V(fp.forward) + " up=" + V(fp.up) + " right=" + V(fp.right) + "\n";
			for (int k = 0; k < d2s.Length; k++)
			{
				Vector3[] path = EnginePath(fp, target, w.m_FireStrength, d2s[k], 0f);
				List<Vector3> pts = Spline(path, 64);
				float top = float.MinValue, low = float.MaxValue;
				foreach (Vector3 p in pts) { top = Mathf.Max(top, p.y); low = Mathf.Min(low, p.y); }
				log += "     d2=" + d2s[k].ToString("F2") + "  kick=" + V(path[1]) + "  apex y=" + top.ToString("F2")
					+ " (+" + (top - fp.position.y).ToString("F2") + " over fire point)  lowest y=" + low.ToString("F2") + "\n";
				Line(pts, d2s.Length == 1 ? cols[2] : cols[k]);
			}
		}
		Debug.Log(log);

		Shot(tag + "_side", new Vector3(-7f, 1.2f, dist * 0.5f), new Vector3(0f, 1.2f, dist * 0.5f), 2.2f, true);
		Shot(tag + "_game", new Vector3(3.5f, 5f, -2.5f), new Vector3(0f, 0.8f, dist * 0.5f), 34f, false);
		Shot(tag + "_front", new Vector3(0f, 1.5f, -6f), new Vector3(0f, 1f, dist * 0.5f), 2.2f, true);
	}

	// CEWeaponFire.NIFPLLDGONH 경로 생성 그대로
	public static Vector3[] EnginePath(Transform fp, Vector3 target, float strength, float d2, float d)
	{
		Vector3 dir = (fp.position + fp.forward + fp.up * d2 + fp.right * d) - fp.position;
		dir.Normalize();
		float num = strength;
		float mag = (target - fp.position).magnitude;
		if (num > 0f)
		{
			if (mag / num > 50f) num = mag / 50f;
			else if (num > mag / 2f) num = mag / 2f;
		}
		Vector3 kick = fp.position + dir * num;
		float step = (fp.position - kick).magnitude;
		List<Vector3> list = new List<Vector3>();
		list.Add(fp.position);
		if (step <= 0f) list.Add(target);
		else
		{
			list.Add(kick);
			Vector3 nrm = (target - kick).normalized;
			Vector3 p = kick;
			for (int i = 0; i < 50; i++)
			{
				p += nrm * step;
				if ((target - p).magnitude <= step * 1.1f) break;
				list.Add(p);
			}
			list.Add(target);
		}
		return list.ToArray();
	}

	// iTween 경로 보간: 양 끝 제어점 외삽 + 균일 Catmull-Rom
	static List<Vector3> Spline(Vector3[] path, int samples)
	{
		Vector3[] pts = new Vector3[path.Length + 2];
		System.Array.Copy(path, 0, pts, 1, path.Length);
		pts[0] = pts[1] + (pts[1] - pts[2]);
		pts[pts.Length - 1] = pts[pts.Length - 2] + (pts[pts.Length - 2] - pts[pts.Length - 3]);
		List<Vector3> o = new List<Vector3>();
		int sections = pts.Length - 3;
		for (int s = 0; s <= samples; s++)
		{
			float t = s / (float)samples;
			int cur = Mathf.Min(Mathf.FloorToInt(t * sections), sections - 1);
			float u = t * sections - cur;
			Vector3 a = pts[cur], b = pts[cur + 1], c = pts[cur + 2], dd = pts[cur + 3];
			o.Add(0.5f * ((-a + 3f * b - 3f * c + dd) * (u * u * u) + (2f * a - 5f * b + 4f * c - dd) * (u * u) + (-a + c) * u + 2f * b));
		}
		return o;
	}

	static void Line(List<Vector3> pts, Color c)
	{
		GameObject g = new GameObject("path");
		LineRenderer lr = g.AddComponent<LineRenderer>();
		Material m = new Material(Shader.Find("Unlit/Color"));
		m.color = c;
		lr.sharedMaterial = m;
		lr.SetWidth(0.04f, 0.04f);
		lr.SetVertexCount(pts.Count);
		for (int i = 0; i < pts.Count; i++) lr.SetPosition(i, pts[i]);
	}

	static void Shot(string name, Vector3 from, Vector3 at, float fovOrSize, bool ortho)
	{
		GameObject cg = new GameObject("cam");
		Camera cam = cg.AddComponent<Camera>();
		cam.clearFlags = CameraClearFlags.SolidColor;
		cam.backgroundColor = new Color(0.2f, 0.22f, 0.26f);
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
}
