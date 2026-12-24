// ============================================================================
// ASCII ONLY - Unity 5.3 reads BOM-less source with the system codepage (CP949).
//
// SuitFbxAssemble - turn an authored skinned FBX (Blender, skinned to 708's
//   skeleton) into a suit prefab laid out like the original assembled prefabs,
//   with the bone STRUCTURE of another rig, so that BuildSuitBatch runs the rest
//   unchanged (controller, proportion fix, CESuitResource, center rule, bundle):
//     prefab_model          Animator (unit avatar), SphereCollider
//       <mesh>              SkinnedMeshRenderer, <id>_quality (Mobile/Diffuse)
//       center
//       scale_position      708's scale and offset (the mesh was fitted to 708)
//         Bip001 ...        the structure rig's tree (Reference/<struct>_rest.txt)
//
// Bones the mesh is skinned to keep their joints where the FBX has them (the
//   mesh's own proportions) and take Biped rest frames from 708 (left bones: the
//   Biped mirror of the right partner, q = (-x,-y,z,w), p = (x,y,-z) - the rig's
//   left side was rebuilt from the right in Blender stage 5a). Why: the FBX comes
//   back from Blender with Blender bone frames (bone along local +Y), while the
//   clips write ABSOLUTE local rotations in Biped frames (bone along -X); played
//   as is, every limb would turn by the frame difference. The mesh is rebound
//   with bindposes from the new frames; the rest pose is unchanged (checked by
//   baking before and after).
// Bones only the structure rig has (1184: arm cannons Xtra01/02, tips
//   Point001/002, Xtra03/04) are added with that rig's local values, positions
//   scaled by the pelvis-height ratio. Bones only 708 has (fingers, nubs) are
//   left out.
// Avatar: built from this skeleton with Bip001 directly under a temporary root
//   (the layout a model import has), so its paths are "Bip001/..." and its
//   default pose is THIS rest pose, not a donor's. Probe (Oct 2026), playing
//   suit_idle / suit_attack_ready on this prefab: donor 1184 avatar and the
//   temporary-root avatar bind identically (50.6 / 149.6 deg); an avatar rooted
//   at scale_position or prefab_model, or none, binds nothing (0.0 deg).
// ============================================================================
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class SuitFbxAssemble
{
	struct Rest { public string parent; public Vector3 p; public Quaternion q; public Vector3 s; }

	const float MAX_JOINT_SHIFT = 0.002f;   // re-framing must not move a joint (FBX float noise ~1e-5)
	const float BOUNDS_MARGIN = 1.0f;       // tight rest box like a model import: the lobby normalizes height by renderer bounds

	public static string Assemble(string id, string fbxName, string texName, string structRig)
	{
		string dir = "Assets/" + id + "suit";
		string fbx = dir + "/" + fbxName;
		ModelImporter mi = AssetImporter.GetAtPath(fbx) as ModelImporter;
		if (mi == null) { Debug.LogError("[FbxSuit] " + id + " no model at " + fbx); return null; }
		mi.importMaterials = false;
		mi.importAnimation = false;
		mi.animationType = ModelImporterAnimationType.Generic;
		mi.optimizeGameObjects = false;
		mi.SaveAndReimport();

		Dictionary<string, Rest> rest = LoadRest(dir + "/Reference/708_rest.txt");
		Dictionary<string, Rest> tree = LoadRest(dir + "/Reference/" + structRig + "_rest.txt");
		Dictionary<string, List<string>> kids = new Dictionary<string, List<string>>();
		foreach (KeyValuePair<string, Rest> kv in tree)
		{
			if (!kids.ContainsKey(kv.Value.parent)) kids[kv.Value.parent] = new List<string>();
			kids[kv.Value.parent].Add(kv.Key);
		}
		float ratio = rest["Bip001"].p.y / tree["Bip001"].p.y;   // structure-rig-only bones: pelvis-height ratio

		GameObject src = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
		src.transform.position = Vector3.zero;
		src.transform.rotation = Quaternion.identity;
		Transform bip = FindDeep(src.transform, "Bip001");
		SkinnedMeshRenderer smr = src.GetComponentInChildren<SkinnedMeshRenderer>(true);
		if (bip == null || smr == null) { Object.DestroyImmediate(src); Debug.LogError("[FbxSuit] " + id + " no Bip001 / SkinnedMeshRenderer"); return null; }
		Vector3[] restVerts = Bake(smr);
		Dictionary<string, Vector3> before = new Dictionary<string, Vector3>();
		foreach (Transform t in bip.GetComponentsInChildren<Transform>(true)) before[t.name] = t.position;

		// re-frame top-down along the structure rig's tree; create what the FBX does not carry
		List<string> order = new List<string>();
		order.Add("Bip001");
		int added = 0, own = 0;
		for (int i = 0; i < order.Count; i++)
		{
			string n = order[i];
			Rest r;
			if (rest.ContainsKey(n)) r = Target(rest, n);
			else
			{
				r = tree[n];
				r.p *= ratio;
				own++;
			}
			Transform t = (n == "Bip001") ? bip : FindDeep(bip, n);
			if (t == null)
			{
				Transform par = FindDeep(bip, tree[n].parent);
				t = new GameObject(n).transform;
				t.SetParent(par, false);
				added++;
			}
			t.localPosition = r.p;
			t.localRotation = r.q;
			t.localScale = r.s;
			if (kids.ContainsKey(n)) order.AddRange(kids[n]);
		}
		Debug.Log("[FbxSuit] " + id + " structure " + structRig + ": " + order.Count + " bones, " + own + " from " + structRig + " (positions x" + ratio.ToString("F3") + ")");
		float worst = 0f;
		string moved = "";
		foreach (KeyValuePair<string, Vector3> kv in before)
		{
			float d = (FindDeep(bip, kv.Key).position - kv.Value).magnitude;
			worst = Mathf.Max(worst, d);
			if (d > MAX_JOINT_SHIFT) moved += " " + kv.Key + "=" + d.ToString("F4");
		}
		Debug.Log("[FbxSuit] " + id + " re-framed " + order.Count + " nodes (" + added + " added), worst joint shift " + worst.ToString("F5") + moved);
		if (worst > MAX_JOINT_SHIFT)
		{
			Object.DestroyImmediate(src);
			Debug.LogError("[FbxSuit] " + id + " the FBX skeleton is not 708's - not assembling");
			return null;
		}

		// rebind: bindposes from the new frames, same vertices
		EnsureFolder(dir, "Mesh");
		EnsureFolder(dir, "Material");
		EnsureFolder(dir, "GameObject");
		Mesh mesh = (Mesh)Object.Instantiate(smr.sharedMesh);
		mesh.name = smr.sharedMesh.name;
		Transform[] bones = smr.bones;
		Matrix4x4[] bp = new Matrix4x4[bones.Length];
		for (int i = 0; i < bones.Length; i++) bp[i] = bones[i].worldToLocalMatrix * smr.transform.localToWorldMatrix;
		mesh.bindposes = bp;
		AssetDatabase.CreateAsset(mesh, dir + "/Mesh/" + mesh.name + ".asset");
		smr.sharedMesh = mesh;
		Vector3[] after = Bake(smr);
		float drift = 0f;
		for (int i = 0; i < after.Length; i++) drift = Mathf.Max(drift, (after[i] - restVerts[i]).magnitude);
		Bounds lb = new Bounds();
		Matrix4x4 toWorld = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
		for (int i = 0; i < after.Length; i++)
		{
			Vector3 v = smr.rootBone.InverseTransformPoint(toWorld.MultiplyPoint3x4(after[i]));
			if (i == 0) lb = new Bounds(v, Vector3.zero); else lb.Encapsulate(v);
		}
		lb.extents *= BOUNDS_MARGIN;
		smr.localBounds = lb;
		Debug.Log("[FbxSuit] " + id + " rebound " + bones.Length + " bones, rest-pose vertex drift " + drift.ToString("F6") + " (verts " + after.Length + "), localBounds " + lb);
		if (drift > MAX_JOINT_SHIFT)
		{
			Object.DestroyImmediate(src);
			Debug.LogError("[FbxSuit] " + id + " rebinding moved the rest pose - not assembling");
			return null;
		}

		Material mat = new Material(Shader.Find("Mobile/Diffuse"));
		mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/" + texName);
		AssetDatabase.CreateAsset(mat, dir + "/Material/" + id + "_quality.mat");
		smr.sharedMaterial = mat;

		EnsureFolder(dir, "Avatar");
		GameObject avRoot = new GameObject(id + "_avatar_root");
		bip.SetParent(avRoot.transform, false);
		Avatar avatar = AvatarBuilder.BuildGenericAvatar(avRoot, "");
		avatar.name = id + "Avatar";
		AssetDatabase.CreateAsset(avatar, dir + "/Avatar/" + id + "Avatar.asset");
		if (!avatar.isValid) Debug.LogError("[FbxSuit] " + id + " generic avatar is not valid");

		GameObject root = new GameObject("prefab_model");
		Transform sp = new GameObject("scale_position").transform;
		sp.SetParent(root.transform, false);
		sp.localPosition = rest["scale_position"].p;
		sp.localRotation = rest["scale_position"].q;
		sp.localScale = rest["scale_position"].s;
		bip.SetParent(sp, false);
		Object.DestroyImmediate(avRoot);
		smr.transform.SetParent(root.transform, true);
		Transform center = new GameObject("center").transform;
		center.SetParent(root.transform, false);
		center.localPosition = rest["center"].p;
		Animator an = root.AddComponent<Animator>();
		an.avatar = avatar;
		an.applyRootMotion = false;
		an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
		SphereCollider sc = root.AddComponent<SphereCollider>();
		sc.radius = 0.5f;
		sc.center = new Vector3(0f, center.localPosition.y, 0f);
		Object.DestroyImmediate(src);

		string outPath = dir + "/GameObject/prefab_model.prefab";
		PrefabUtility.CreatePrefab(outPath, root);
		Object.DestroyImmediate(root);
		AssetDatabase.SaveAssets();
		Debug.Log("[FbxSuit] " + id + " assembled " + outPath + " avatar=" + (avatar != null ? avatar.name : "NULL") + " material=" + mat.name + " tex=" + (mat.mainTexture != null ? mat.mainTexture.name : "NULL"));
		return outPath;
	}

	// 708's rest, except the left side: Biped mirror of the right partner
	static Rest Target(Dictionary<string, Rest> rest, string n)
	{
		if (!n.Contains(" L ")) return rest[n];
		Rest r = rest[n.Replace(" L ", " R ")];
		Rest m = r;
		m.parent = rest[n].parent;
		m.p = new Vector3(r.p.x, r.p.y, -r.p.z);
		m.q = new Quaternion(-r.q.x, -r.q.y, r.q.z, r.q.w);
		return m;
	}

	static Vector3[] Bake(SkinnedMeshRenderer smr)
	{
		Mesh m = new Mesh();
		smr.BakeMesh(m);
		Vector3[] v = m.vertices;
		Object.DestroyImmediate(m);
		return v;
	}

	static Dictionary<string, Rest> LoadRest(string path)
	{
		Dictionary<string, Rest> d = new Dictionary<string, Rest>();
		foreach (string line in File.ReadAllLines(path))
		{
			string[] f = line.Split('|');
			if (f.Length < 5) continue;
			float[] p = Nums(f[2]), q = Nums(f[3]), s = Nums(f[4]);
			Rest r = new Rest();
			r.parent = f[1];
			r.p = new Vector3(p[0], p[1], p[2]);
			r.q = new Quaternion(q[0], q[1], q[2], q[3]);
			r.s = new Vector3(s[0], s[1], s[2]);
			d[f[0]] = r;
		}
		return d;
	}

	static float[] Nums(string s)
	{
		string[] a = s.Split(' ');
		float[] r = new float[a.Length];
		for (int i = 0; i < a.Length; i++) r[i] = float.Parse(a[i], System.Globalization.CultureInfo.InvariantCulture);
		return r;
	}

	static void EnsureFolder(string parent, string name)
	{
		if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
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
