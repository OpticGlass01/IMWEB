// ============================================================================
// Suit clip / prefab tools used by BuildSuitBatch.
//
// MirrorClips - make a borrowed clip set left/right symmetric on THIS rig.
//   A humanoid donor idle is asymmetric by design (weight shift, one arm
//   forward). On a symmetric rig like 202 (spider) that reads as broken
//   rigging. For every clip except locomotion:
//     * side bones: the target side's curves are replaced by the mirror of the
//       source side's curves.
//     * center bones: the lateral component is removed (q_sym = q + M(q)).
//   Locomotion (suit_move) is skipped: a gait is mirror-symmetric only with a
//   half-cycle time shift; a plain copy would make both legs hop in phase.
//
//   Mirror math (per bone b with parent p, both at rest):
//     reflection axis of a frame: Biped side bones (" L " / " R ") always local
//     Z (measured on 6 rigs: q_R = (-x,-y,z,w) exactly); center bones and the
//     rig root = the rig root's X axis expressed in that frame (below Bip001: Z,
//     Bip001: Y, rig root: X). NOT "the local axis closest to world X" for side
//     bones: a clavicle or arm points sideways, so that test picks the bone axis.
//     A = 180 deg about that axis. Mirrored local rotation = A_p * q * A_b,
//     mirrored local position = reflect(p, lateral axis of the parent).
//     The map is linear in the quaternion components, so tangents transform
//     with it exactly. Self-check: the rest pose must map onto itself.
//
// ScalePosition - the original assembled prefabs put a "scale_position" node
//   between the root and Bip001 carrying the unit's size (0.73 - 0.80 on 203,
//   204, 708, 784, 424, 202, 316). Raw rigs (1204, 1224) have none and render
//   ~1/0.75 too big where the view overrides the root scale (hangar, battle).
// ============================================================================
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class SuitClipTools
{
	// ------------------------------------------------------------------ mirror
	public static bool MirrorClips(string id, GameObject prefab, string dir, string srcSide)
	{
		GameObject inst = (GameObject)Object.Instantiate(prefab);
		inst.transform.position = Vector3.zero;
		inst.transform.rotation = Quaternion.identity;
		Transform bip = FindDeep(inst.transform, "Bip001");
		if (bip == null || bip.parent == null) { Object.DestroyImmediate(inst); Debug.LogError("[Mirror] " + id + " no Bip001"); return false; }
		Transform rig = bip.parent;   // clip paths are relative to this
		Vector3 latW = rig.right;
		string src = " " + srcSide + " ", dst = srcSide == "L" ? " R " : " L ";

		// rest self-check: every pair must mirror onto itself, every center bone must be symmetric
		float worstPair = 0f, worstCenter = 0f;
		foreach (Transform t in bip.GetComponentsInChildren<Transform>(true))
		{
			string path = RelPath(rig, t);
			if (path.Contains(src))
			{
				Transform o = rig.Find(path.Replace(src, dst));
				if (o == null) continue;
				Quaternion m = MirrorRot(Axis(t.parent, latW), t.localRotation, Axis(t, latW));
				worstPair = Mathf.Max(worstPair, Quaternion.Angle(m, o.localRotation));
			}
			else if (!path.Contains(dst))
			{
				Quaternion m = MirrorRot(Axis(t.parent, latW), t.localRotation, Axis(t, latW));
				worstCenter = Mathf.Max(worstCenter, Quaternion.Angle(m, t.localRotation));
			}
		}
		Debug.Log("[Mirror] " + id + " rest self-check pairs " + worstPair.ToString("F2") + " deg, centers " + worstCenter.ToString("F2") + " deg");
		if (worstPair > 1f || worstCenter > 1f)
		{
			Object.DestroyImmediate(inst);
			Debug.LogError("[Mirror] " + id + " rest pose is not symmetric under the derived rule - not mirroring");
			return false;
		}

		int clipsDone = 0, pairCurves = 0, centerCurves = 0;
		foreach (string g in AssetDatabase.FindAssets("t:AnimationClip", new string[] { dir }))
		{
			AnimationClip c = AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(g));
			if (c.name.Contains("suit_move")) continue;
			Dictionary<string, bool> paths = new Dictionary<string, bool>();
			foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(c))
				if (b.type == typeof(Transform)) paths[b.path] = true;

			foreach (string path in paths.Keys)
			{
				Transform t = rig.Find(path);
				if (t == null) continue;   // donor-only bone
				if (path.Contains(dst)) continue;   // overwritten from the source side
				Vector3 lp = Axis(t.parent, latW), lb = Axis(t, latW);
				if (path.Contains(src))
				{
					string tp = path.Replace(src, dst);
					if (rig.Find(tp) == null) continue;
					if (CopyRot(c, path, tp, lp, lb, false)) pairCurves++;
					if (CopyPos(c, path, tp, lp, false)) pairCurves++;
					CopyScale(c, path, tp);
				}
				else
				{
					if (CopyRot(c, path, path, lp, lb, true)) centerCurves++;
					if (CopyPos(c, path, path, lp, true)) centerCurves++;
				}
			}
			EditorUtility.SetDirty(c);
			clipsDone++;
		}
		AssetDatabase.SaveAssets();
		Object.DestroyImmediate(inst);
		Debug.Log("[Mirror] " + id + " source side " + srcSide + ": clips=" + clipsDone + " pair curves=" + pairCurves + " center curves=" + centerCurves);
		return true;
	}

	static Vector3 Axis(Transform t, Vector3 latW)
	{
		if (t.name.Contains(" L ") || t.name.Contains(" R ")) return new Vector3(0f, 0f, 1f);
		return Lat(t, latW);
	}

	// lateral unit axis of t's local frame (rounded to the dominant axis)
	static Vector3 Lat(Transform t, Vector3 latW)
	{
		Vector3 v = Quaternion.Inverse(t.rotation) * latW;
		Vector3 a = new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
		if (a.x >= a.y && a.x >= a.z) return new Vector3(1f, 0f, 0f);
		if (a.y >= a.z) return new Vector3(0f, 1f, 0f);
		return new Vector3(0f, 0f, 1f);
	}

	static Quaternion Half(Vector3 axis) { return new Quaternion(axis.x, axis.y, axis.z, 0f); }

	static Quaternion MirrorRot(Vector3 latParent, Quaternion q, Vector3 latBone)
	{
		return Half(latParent) * q * Half(latBone);
	}

	static Vector4 MirrorRot4(Vector3 latParent, Vector4 v, Vector3 latBone)
	{
		// linear in the components: same map for values and tangents
		Quaternion r = MirrorRot(latParent, new Quaternion(v.x, v.y, v.z, v.w), latBone);
		return new Vector4(r.x, r.y, r.z, r.w);
	}

	static Vector3 Reflect(Vector3 p, Vector3 n) { return p - 2f * Vector3.Dot(p, n) * n; }

	static readonly string[] RQ = { "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
	static readonly string[] RP = { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z" };
	static readonly string[] RS = { "m_LocalScale.x", "m_LocalScale.y", "m_LocalScale.z" };

	static AnimationCurve[] Get(AnimationClip c, string path, string[] props)
	{
		AnimationCurve[] r = new AnimationCurve[props.Length];
		for (int i = 0; i < props.Length; i++)
		{
			r[i] = AnimationUtility.GetEditorCurve(c, EditorCurveBinding.FloatCurve(path, typeof(Transform), props[i]));
			if (r[i] == null) return null;
		}
		return r;
	}

	// union of key times, each component resampled there when the keys are not aligned
	static Keyframe[][] Aligned(AnimationCurve[] cs)
	{
		bool same = true;
		for (int i = 1; i < cs.Length && same; i++)
		{
			if (cs[i].length != cs[0].length) { same = false; break; }
			for (int k = 0; k < cs[0].length; k++)
				if (Mathf.Abs(cs[i].keys[k].time - cs[0].keys[k].time) > 1e-5f) { same = false; break; }
		}
		Keyframe[][] r = new Keyframe[cs.Length][];
		if (same) { for (int i = 0; i < cs.Length; i++) r[i] = cs[i].keys; return r; }
		SortedDictionary<float, bool> times = new SortedDictionary<float, bool>();
		foreach (AnimationCurve cv in cs) foreach (Keyframe k in cv.keys) times[k.time] = true;
		for (int i = 0; i < cs.Length; i++)
		{
			List<Keyframe> l = new List<Keyframe>();
			foreach (float t in times.Keys) l.Add(new Keyframe(t, cs[i].Evaluate(t)));
			AnimationCurve tmp = new AnimationCurve(l.ToArray());
			for (int k = 0; k < tmp.length; k++) tmp.SmoothTangents(k, 0f);
			r[i] = tmp.keys;
		}
		return r;
	}

	static void Set(AnimationClip c, string path, string[] props, Keyframe[][] ks)
	{
		for (int i = 0; i < props.Length; i++)
			AnimationUtility.SetEditorCurve(c, EditorCurveBinding.FloatCurve(path, typeof(Transform), props[i]), new AnimationCurve(ks[i]));
	}

	static bool CopyRot(AnimationClip c, string from, string to, Vector3 lp, Vector3 lb, bool center)
	{
		AnimationCurve[] cs = Get(c, from, RQ);
		if (cs == null) return false;
		Keyframe[][] ks = Aligned(cs);
		int n = ks[0].Length;
		Keyframe[][] o = new Keyframe[4][];
		for (int i = 0; i < 4; i++) o[i] = new Keyframe[n];
		for (int k = 0; k < n; k++)
		{
			Vector4 v = new Vector4(ks[0][k].value, ks[1][k].value, ks[2][k].value, ks[3][k].value);
			Vector4 ti = new Vector4(ks[0][k].inTangent, ks[1][k].inTangent, ks[2][k].inTangent, ks[3][k].inTangent);
			Vector4 to4 = new Vector4(ks[0][k].outTangent, ks[1][k].outTangent, ks[2][k].outTangent, ks[3][k].outTangent);
			Vector4 mv = MirrorRot4(lp, v, lb), mi = MirrorRot4(lp, ti, lb), mo = MirrorRot4(lp, to4, lb);
			if (center)
			{
				float s = Vector4.Dot(v, mv) >= 0f ? 1f : -1f;
				Vector4 sv = v + s * mv;
				float len = sv.magnitude;
				if (len < 1e-6f) { mv = v; mi = ti; mo = to4; }
				else { mv = sv / len; mi = (ti + s * mi) / len; mo = (to4 + s * mo) / len; }
			}
			for (int i = 0; i < 4; i++)
			{
				Keyframe kf = ks[i][k];
				kf.value = mv[i]; kf.inTangent = mi[i]; kf.outTangent = mo[i];
				o[i][k] = kf;
			}
		}
		Set(c, to, RQ, o);
		return true;
	}

	static bool CopyPos(AnimationClip c, string from, string to, Vector3 lp, bool center)
	{
		AnimationCurve[] cs = Get(c, from, RP);
		if (cs == null) return false;
		Keyframe[][] ks = Aligned(cs);
		int n = ks[0].Length;
		Keyframe[][] o = new Keyframe[3][];
		for (int i = 0; i < 3; i++) o[i] = new Keyframe[n];
		for (int k = 0; k < n; k++)
		{
			Vector3 v = new Vector3(ks[0][k].value, ks[1][k].value, ks[2][k].value);
			Vector3 ti = new Vector3(ks[0][k].inTangent, ks[1][k].inTangent, ks[2][k].inTangent);
			Vector3 to3 = new Vector3(ks[0][k].outTangent, ks[1][k].outTangent, ks[2][k].outTangent);
			Vector3 mv = Reflect(v, lp), mi = Reflect(ti, lp), mo = Reflect(to3, lp);
			if (center) { mv = (v + mv) * 0.5f; mi = (ti + mi) * 0.5f; mo = (to3 + mo) * 0.5f; }
			for (int i = 0; i < 3; i++)
			{
				Keyframe kf = ks[i][k];
				kf.value = mv[i]; kf.inTangent = mi[i]; kf.outTangent = mo[i];
				o[i][k] = kf;
			}
		}
		Set(c, to, RP, o);
		return true;
	}

	static void CopyScale(AnimationClip c, string from, string to)
	{
		AnimationCurve[] cs = Get(c, from, RS);
		if (cs == null) return;
		for (int i = 0; i < 3; i++)
			AnimationUtility.SetEditorCurve(c, EditorCurveBinding.FloatCurve(to, typeof(Transform), RS[i]), cs[i]);
	}

	// ------------------------------------------------------------------ scale_position
	public static bool ScalePosition(string id, string builtPath, float s)
	{
		GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(builtPath);
		GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
		if (inst == null) { Debug.LogError("[ScalePos] " + id + " instantiate failed"); return false; }
		Transform bip = FindDeep(inst.transform, "Bip001");
		if (bip == null || bip.parent != inst.transform)
		{
			Debug.LogError("[ScalePos] " + id + " Bip001 is not a direct child of the root - left unchanged");
			Object.DestroyImmediate(inst);
			return false;
		}
		GameObject sp = new GameObject("scale_position");
		sp.transform.SetParent(inst.transform, false);
		sp.transform.localPosition = Vector3.zero;
		sp.transform.localRotation = Quaternion.identity;
		sp.transform.localScale = Vector3.one * s;
		bip.SetParent(sp.transform, false);   // keep local values: Bip001 (and its animated position) now scale with the node

		// root-level helpers that stand for the body move with it
		string moved = "";
		CESuitResource res = inst.GetComponent<CESuitResource>();
		if (res != null && res.m_CenterPoint != null && res.m_CenterPoint.parent == inst.transform)
		{
			res.m_CenterPoint.localPosition *= s;
			moved += " center";
		}
		SphereCollider sc = inst.GetComponent<SphereCollider>();
		if (sc != null) { sc.center *= s; moved += " collider.center"; }
		if (res != null && res.m_ListFirePoint_Normal != null)
			foreach (Transform f in res.m_ListFirePoint_Normal)
				if (f != null && f.parent == inst.transform && f != res.m_CenterPoint) { f.localPosition *= s; moved += " " + f.name; }

		PrefabUtility.ReplacePrefab(inst, asset, ReplacePrefabOptions.ConnectToPrefab);
		Object.DestroyImmediate(inst);
		AssetDatabase.SaveAssets();
		Debug.Log("[ScalePos] " + id + " scale_position=" + s + " moved:" + moved);
		return true;
	}

	// ------------------------------------------------------------------ feet / center
	// The hangar camera looks at m_CenterPoint from a distance set by the root
	// SphereCollider (r 0.5 on every suit) and the platform circle is a fixed UI
	// texture, so a suit stands on the circle only when (center - feet) is the
	// same for every suit. The lobby carousel also places units by the center.
	// Feet = lowest skinned vertex while suit_idle plays (bind-pose bounds lie:
	// 1224's rest mesh reaches 0.44 below the ground).
	public static float IdleFootY(GameObject asset)
	{
		GameObject g = (GameObject)Object.Instantiate(asset);
		g.SetActive(true);   // an inactive instance never evaluates its Animator -> rest pose
		g.transform.position = Vector3.zero;
		g.transform.rotation = Quaternion.identity;
		Animator an = g.GetComponent<Animator>();
		List<float> mins = new List<float>();
		float[] ts = { 0.1f, 0.35f, 0.6f, 0.85f };
		foreach (float t in ts)
		{
			if (an != null)
			{
				an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
				an.Rebind();
				an.Play("suit_idle", 0, t);
				an.Update(0f);
				an.Update(0.02f);
			}
			float m = float.MaxValue;
			foreach (SkinnedMeshRenderer smr in g.GetComponentsInChildren<SkinnedMeshRenderer>(true))
			{
				Mesh baked = new Mesh();
				smr.BakeMesh(baked);
				Matrix4x4 w = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
				foreach (Vector3 v in baked.vertices) m = Mathf.Min(m, w.MultiplyPoint3x4(v).y);
				Object.DestroyImmediate(baked);
			}
			foreach (MeshRenderer mr in g.GetComponentsInChildren<MeshRenderer>(true))
				m = Mathf.Min(m, mr.bounds.min.y);
			if (m < float.MaxValue) mins.Add(m);
		}
		Object.DestroyImmediate(g);
		if (mins.Count == 0) return 0f;
		mins.Sort();
		return mins[mins.Count / 2];
	}

	public static float CenterY(GameObject asset)
	{
		CESuitResource res = asset.GetComponent<CESuitResource>();
		return (res != null && res.m_CenterPoint != null) ? res.m_CenterPoint.position.y - asset.transform.position.y : float.NaN;
	}

	// y = center height above the root; radius = hangar framing (camera distance
	// follows the SphereCollider size); lift > 0 raises scale_position so the idle
	// feet reach the ground.
	public static bool SetCenterY(string id, string builtPath, float y, float radius, float lift)
	{
		GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(builtPath);
		GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
		CESuitResource res = inst.GetComponent<CESuitResource>();
		if (res == null || res.m_CenterPoint == null || res.m_CenterPoint.parent != inst.transform)
		{
			Debug.LogError("[Center] " + id + " center is missing or not a root child - left unchanged");
			Object.DestroyImmediate(inst);
			return false;
		}
		Vector3 p = res.m_CenterPoint.localPosition; p.y = y; res.m_CenterPoint.localPosition = p;
		SphereCollider sc = inst.GetComponent<SphereCollider>();
		if (sc != null) { Vector3 c = sc.center; c.y = y; sc.center = c; sc.radius = radius; }
		if (lift > 0f)
		{
			Transform sp = inst.transform.Find("scale_position");
			if (sp == null) { Debug.LogError("[Center] " + id + " no scale_position to lift"); Object.DestroyImmediate(inst); return false; }
			sp.localPosition += new Vector3(0f, lift, 0f);
		}
		PrefabUtility.ReplacePrefab(inst, asset, ReplacePrefabOptions.ConnectToPrefab);
		Object.DestroyImmediate(inst);
		AssetDatabase.SaveAssets();
		return true;
	}

	// 784's prefab carries 6 glow ParticleSystems whose shaders do not survive
	// the offline runtime (black diamonds). The old bundle had them disabled by a
	// UnityPy patch; drop the components, keep the transforms (a fire point may
	// be one of them).
	public static int StripParticles(string builtPath)
	{
		GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(builtPath);
		GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
		int n = 0;
		foreach (ParticleSystem ps in inst.GetComponentsInChildren<ParticleSystem>(true))
		{
			ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
			Object.DestroyImmediate(ps);
			if (r != null) Object.DestroyImmediate(r);
			n++;
		}
		PrefabUtility.ReplacePrefab(inst, asset, ReplacePrefabOptions.ConnectToPrefab);
		Object.DestroyImmediate(inst);
		AssetDatabase.SaveAssets();
		return n;
	}

	// ------------------------------------------------------------------ symmetry metric
	// max distance between a left bone and the mirror of its right partner, in root space
	public static float Asymmetry(GameObject g)
	{
		Transform bip = FindDeep(g.transform, "Bip001");
		if (bip == null) return -1f;
		float worst = 0f;
		foreach (Transform t in bip.GetComponentsInChildren<Transform>(true))
		{
			if (!t.name.Contains(" L ")) continue;
			Transform o = FindDeep(g.transform, t.name.Replace(" L ", " R "));
			if (o == null) continue;
			Vector3 a = g.transform.InverseTransformPoint(t.position);
			Vector3 b = g.transform.InverseTransformPoint(o.position);
			b.x = -b.x;
			worst = Mathf.Max(worst, (a - b).magnitude);
		}
		return worst;
	}

	// ------------------------------------------------------------------ util
	static string RelPath(Transform root, Transform t)
	{
		string p = t.name;
		for (Transform c = t.parent; c != null && c != root; c = c.parent) p = c.name + "/" + p;
		return p;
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
