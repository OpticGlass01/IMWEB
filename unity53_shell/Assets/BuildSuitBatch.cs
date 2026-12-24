// ============================================================================
// MOE > Build Suit Batch - cached suits staged by
//   mecha_build/stage_suits_from_export.py  ->  suit_<id> AssetBundles.
//
// batchmode:
//   Unity.exe -batchmode -quit -projectPath <proj>
//             -executeMethod BuildSuitBatch.Run -logFile <log> [-suits 9001,784]
//
// Per unit (authored FBX units first run SuitFbxAssemble to make the prefab):
//   1. BuildSuitController.BuildFor  - rebuild _control through the editor API
//      (AssetRipper's controller YAML imports but never compiles -> 0 clips).
//   2. borrowed clip sets only: ProportionFix - shift every bone position key
//      by (this rig's rest - donor median). The 424 lesson: a borrowed set's
//      position keys are the DONOR's bone lengths, so playing it folds this
//      rig into the donor's proportions and the mesh islands overlap.
//   3. LinkSuitClips.FixPrefabAsset - Animator/controller/Avatar link,
//      Mobile/Diffuse, CESuitResource (center, fire points, texture), collider.
//   4. Preview PNGs (rest / idle / attack_ready / move) + numeric fold check.
//   5. Explicit AssetBundleBuild[] - ignores editor bundle tags, so every
//      suit bundle is self-contained (the runtime never loads dependencies).
// ============================================================================
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public class BuildSuitBatch
{
	class Unit
	{
		public string id, prefab, built;   // built = the _fixed.prefab actually assembled and bundled
		public bool borrowed;
		public bool mirror;        // make the borrowed clips left/right symmetric (SuitClipTools.MirrorClips)
		public float scalePos;     // >0: insert scale_position with this scale (SuitClipTools.ScalePosition)
		public bool stripParticles;
		public float frame = 1f;   // hangar framing factor for a unit much taller than the rest (collider radius and center offset scale with it)
		public bool lift;          // raise scale_position so the idle feet stand on the ground
		public string fbx, tex, rig;   // authored skinned FBX + texture in the unit folder, bone structure rig: assemble the prefab first (SuitFbxAssemble)
		public string[] donors;    // clip sets from several units: AnimationClip/<donor>/, proportion-fixed one donor at a time
		public Unit(string i, string p, bool b, bool m, float s) { id = i; prefab = p; borrowed = b; mirror = m; scalePos = s; }
		public Unit Particles() { stripParticles = true; return this; }
		public Unit Tall(float f) { frame = f; lift = true; return this; }
		public Unit Fbx(string f, string t, string r) { fbx = f; tex = t; rig = r; return this; }
		public Unit Donors(params string[] d) { donors = d; return this; }
	}

	static readonly Unit[] UNITS = new Unit[]
	{
		// scale 0.75 = middle of the originals' scale_position (0.73 - 0.80)
		new Unit("1204", "Assets/1204suit/GameObject/1204_model 1.prefab", false, false, 0.75f),
		new Unit("1224", "Assets/1224suit/GameObject/1224_model 1.prefab", false, false, 0.75f),
		new Unit("202",  "Assets/202suit/GameObject/prefab_model.prefab",  true,  true,  0f),   // clips from 1224 (humanoid idle on a spider -> mirror)
		new Unit("316",  "Assets/316suit/GameObject/prefab_model.prefab",  true,  false, 0f),   // clips from 1184
		// original assembled prefabs whose old bundles lost CESuitResource (script
		// stripped at build -> empty 32-byte MonoBehaviour): no hangar focus, no fire points
		new Unit("203",  "Assets/203suit/GameObject/prefab_model.prefab",  false, false, 0f),
		new Unit("204",  "Assets/204suit/GameObject/prefab_model.prefab",  false, false, 0f),
		// 784: 1.8 tall (others 0.8 - 1.3) and its idle feet sink 0.28 below the ground
		new Unit("784",  "Assets/784suit/GameObject/prefab_model.prefab",  false, false, 0f).Particles().Tall(1.4f),
		// 9001 Crimson Vanguard: Blender mesh (mecha_build/cv_stage*.py, staged by
		// stage_cv_suit.py) on 1184's bone structure with the mesh's own proportions;
		// idle / ex_idle from 1184, the battle states from 784. Its idle feet sink
		// 0.095 below the ground (1184's stance on longer legs) -> lift, frame 1
		new Unit("9001", "Assets/9001suit/GameObject/prefab_model.prefab", false, false, 0f).Fbx("crimson_vanguard.fbx", "cv_diffuse.png", "1184").Donors("1184", "784").Tall(1f),
	};

	// center - feet for every suit (hangar circle, lobby carousel); 0 = measure only
	// 0.47 = median over units already on the circle (202 .408, 1204 .462, 1184 .470, 316 .520, 424 .642)
	public static float CENTER_ABOVE_FEET = 0.47f;
	// prefabs whose bundles already sit correctly on the hangar circle - measured for calibration only
	static readonly string[] REFERENCE = new string[]
	{
		"Assets/424suit/GameObject/prefab_model_fixed.prefab",
		"Assets/1184suit/GameObject/1184_model 1.prefab",
	};

	const string OUT = "AssetBundlesAndroid_suits";
	const string PREVIEW = "_preview_suits";
	static readonly string[] POSES = new string[] { null, "suit_idle", "suit_attack_ready", "suit_move" };

	[MenuItem("MOE/Build Suit Batch")]
	public static void Run()
	{
		// batchmode starts with no usable scene, and FixPrefabAsset works on a
		// scene instance (PrefabUtility.InstantiatePrefab) - without this it gets
		// null and silently skips the whole assembly.
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		List<AssetBundleBuild> builds = new List<AssetBundleBuild>();
		string[] only = OnlyUnits();
		foreach (Unit u in UNITS)
		{
			if (only != null && System.Array.IndexOf(only, u.id) < 0) continue;
			string dir = "Assets/" + u.id + "suit";
			if (u.fbx != null && SuitFbxAssemble.Assemble(u.id, u.fbx, u.tex, u.rig) == null)
			{
				Debug.LogError("[SuitBatch] " + u.id + " FBX assembly failed - not bundling");
				continue;
			}
			if (AssetDatabase.LoadAssetAtPath<GameObject>(u.prefab) == null)
			{
				Debug.LogError("[SuitBatch] " + u.id + " prefab missing: " + u.prefab);
				continue;
			}
			if (!BuildSuitController.BuildFor(dir))
			{
				Debug.LogError("[SuitBatch] " + u.id + " controller incomplete - not bundling");
				continue;
			}
			if (u.donors != null)
				foreach (string d in u.donors) ProportionFix(u.id + "/" + d, AssetDatabase.LoadAssetAtPath<GameObject>(u.prefab), dir + "/AnimationClip/" + d);
			else if (u.borrowed) ProportionFix(u.id, AssetDatabase.LoadAssetAtPath<GameObject>(u.prefab), dir);
			if (u.mirror)
			{
				GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(u.prefab);
				if (!SuitClipTools.MirrorClips(u.id, src, dir, PickSourceSide(u.id, src, dir)))
				{
					Debug.LogError("[SuitBatch] " + u.id + " mirror failed - not bundling");
					continue;
				}
			}
			// AssetRipper's YAML prefabs carry no "--- !u!1001 Prefab" doc, so Unity
			// does not treat them as prefabs and InstantiatePrefab returns null -
			// FixPrefabAsset then skips everything. Rebuild a real prefab every run
			// from the untouched source so the result is deterministic.
			u.built = RebuildPrefabAsset.RebuildFor(u.prefab);
			if (u.built == null)
			{
				Debug.LogError("[SuitBatch] " + u.id + " prefab rebuild failed - not bundling");
				continue;
			}
			ForceOwnController(u.id, dir, u.built);
			LinkSuitClips.FixPrefabAsset(AssetDatabase.LoadAssetAtPath<GameObject>(u.built));
			if (u.scalePos > 0f && !SuitClipTools.ScalePosition(u.id, u.built, u.scalePos))
			{
				Debug.LogError("[SuitBatch] " + u.id + " scale_position failed - not bundling");
				continue;
			}
			if (u.stripParticles) Debug.Log("[SuitBatch] " + u.id + " stripped particle systems: " + SuitClipTools.StripParticles(u.built));
			{
				GameObject ba = AssetDatabase.LoadAssetAtPath<GameObject>(u.built);
				float foot = SuitClipTools.IdleFootY(ba), cy = SuitClipTools.CenterY(ba);
				string msg = "[Center] " + u.id + " idle feet " + foot.ToString("F3") + " center " + cy.ToString("F3") + " (center-feet " + (cy - foot).ToString("F3") + ")";
				float lift = (u.lift && foot < 0f) ? -foot : 0f;
				float target = foot + lift + CENTER_ABOVE_FEET * u.frame;
				if (CENTER_ABOVE_FEET > 0f && SuitClipTools.SetCenterY(u.id, u.built, target, 0.5f * u.frame, lift))
					msg += " -> center " + target.ToString("F3") + " radius " + (0.5f * u.frame).ToString("F2") + (lift > 0f ? " lift " + lift.ToString("F3") : "")
						+ " | re-measured feet " + SuitClipTools.IdleFootY(AssetDatabase.LoadAssetAtPath<GameObject>(u.built)).ToString("F3");
				Debug.Log(msg);
			}
			Report(u.id, AssetDatabase.LoadAssetAtPath<GameObject>(u.built));

			AssetBundleBuild b = new AssetBundleBuild();
			b.assetBundleName = "suit_" + u.id;
			b.assetNames = new string[] { u.built };
			builds.Add(b);
		}
		AssetDatabase.SaveAssets();
		foreach (string r in REFERENCE)
		{
			GameObject ra = AssetDatabase.LoadAssetAtPath<GameObject>(r);
			if (ra == null) { Debug.Log("[Center] reference missing " + r); continue; }
			float foot = SuitClipTools.IdleFootY(ra), cy = SuitClipTools.CenterY(ra);
			Debug.Log("[Center] reference " + ra.name + " idle feet " + foot.ToString("F3") + " center " + cy.ToString("F3") + " (center-feet " + (cy - foot).ToString("F3") + ")");
		}

		foreach (Unit u in UNITS) if (u.built != null) Preview(u);

		if (!Directory.Exists(OUT)) Directory.CreateDirectory(OUT);
		BuildPipeline.BuildAssetBundles(OUT, builds.ToArray(),
			BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.Android);
		Debug.Log("[SuitBatch] DONE bundles=" + builds.Count + " -> " + Path.GetFullPath(OUT));
	}

	// "-suits 9001,784" on the command line builds only those units (null = all)
	static string[] OnlyUnits()
	{
		string[] a = System.Environment.GetCommandLineArgs();
		for (int i = 0; i < a.Length - 1; i++)
			if (a[i] == "-suits") return a[i + 1].Split(',');
		return null;
	}

	// ------------------------------------------------------------------ fix
	static void ProportionFix(string id, GameObject prefab, string dir)
	{
		Transform bip = FindDeep(prefab.transform, "Bip001");
		if (bip == null || bip.parent == null) { Debug.LogError("[SuitBatch] " + id + " no Bip001"); return; }
		Transform rig = bip.parent;   // clip paths are "Bip001/..." relative to this

		List<AnimationClip> clips = new List<AnimationClip>();
		foreach (string g in AssetDatabase.FindAssets("t:AnimationClip", new string[] { dir }))
			clips.Add(AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(g)));

		// donor bone length = median of every key of that (path, axis) across the whole set
		Dictionary<string, List<float>> vals = new Dictionary<string, List<float>>();
		foreach (AnimationClip c in clips)
			foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(c))
			{
				if (!IsPos(b)) continue;
				string k = b.path + "|" + b.propertyName;
				if (!vals.ContainsKey(k)) vals[k] = new List<float>();
				foreach (Keyframe kf in AnimationUtility.GetEditorCurve(c, b).keys) vals[k].Add(kf.value);
			}

		Dictionary<string, float> off = new Dictionary<string, float>();
		int shifted = 0, unbound = 0;
		foreach (AnimationClip c in clips)
		{
			foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(c))
			{
				if (!IsPos(b)) continue;
				Transform t = rig.Find(b.path);
				if (t == null) { unbound++; continue; }   // donor-only bone (e.g. 202 has no Calf/Foot/Hand)
				string k = b.path + "|" + b.propertyName;
				float d = Axis(t.localPosition, b.propertyName) - Median(vals[k]);
				off[k] = d;
				if (Mathf.Abs(d) < 0.00001f) continue;
				AnimationCurve cv = AnimationUtility.GetEditorCurve(c, b);
				Keyframe[] ks = cv.keys;
				for (int i = 0; i < ks.Length; i++) ks[i].value += d;
				cv.keys = ks;
				AnimationUtility.SetEditorCurve(c, b, cv);
				shifted++;
			}
			EditorUtility.SetDirty(c);
		}
		AssetDatabase.SaveAssets();

		string log = "[SuitBatch] " + id + " ProportionFix clips=" + clips.Count + " shifted=" + shifted + " unbound=" + unbound;
		List<string> keys = new List<string>(off.Keys);
		keys.Sort();
		foreach (string k in keys)
			if (Mathf.Abs(off[k]) >= 0.02f)
				log += "\n    " + k.Substring(k.LastIndexOf('/') + 1) + "  " + off[k].ToString("+0.000;-0.000");
		Debug.Log(log);
	}

	// root Bip001 is included: its rest height IS this rig's pelvis height, and
	// the donor's is not - leaving it would float or sink the whole unit.
	static bool IsPos(EditorCurveBinding b)
	{
		return b.type == typeof(Transform) && b.propertyName.StartsWith("m_LocalPosition.");
	}

	// FixPrefabAsset links the unit's _control only when the Animator slot is
	// empty. A source prefab can point at a controller GUID that already exists
	// in the shell under another unit (s203's controller GUID = 424suit's), and
	// the bundle then ships the other unit's clips. Always link our own.
	static void ForceOwnController(string id, string dir, string builtPath)
	{
		RuntimeAnimatorController own = null;
		foreach (string g in AssetDatabase.FindAssets("_control t:AnimatorController", new string[] { dir }))
		{
			own = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AssetDatabase.GUIDToAssetPath(g));
			if (own != null) break;
		}
		GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(builtPath);
		// s784's source prefab root is saved inactive; CreateDataSuit hands the
		// instance out without SetActive, so the unit would never show (the old
		// 784 lobby vanishing, fixed then by suit_784_rootfix)
		// Offline battle maps set MapNav.tilesLayer = 0 (CEMapStartBattle.cs:115),
		// and the battle touch ray (TMNController._rayMask) includes it. The suit
		// root's SphereCollider sat on layer 0 too, so a tap that met a suit's
		// sphere was routed to OnTileNodeClick with no TileNode -> NRE
		// (CEManagerBattleControl.HMJAHPHGHGO). The sphere is only needed for the
		// hangar framing (bounds), which ignores layers: park the root on
		// Ignore Raycast. The root has no renderer, so nothing drawn changes.
		if (asset.layer != 2)
		{
			asset.layer = 2;
			EditorUtility.SetDirty(asset);
			AssetDatabase.SaveAssets();
		}
		if (!asset.activeSelf)
		{
			asset.SetActive(true);
			EditorUtility.SetDirty(asset);
			AssetDatabase.SaveAssets();
			Debug.Log("[SuitBatch] " + id + " root was inactive - activated");
		}
		Animator an = asset.GetComponent<Animator>();
		if (own == null || an == null) { Debug.LogError("[SuitBatch] " + id + " no own controller/animator"); return; }
		if (an.runtimeAnimatorController == own) return;
		Debug.Log("[SuitBatch] " + id + " controller relinked: " + (an.runtimeAnimatorController != null ? AssetDatabase.GetAssetPath(an.runtimeAnimatorController) : "none") + " -> " + AssetDatabase.GetAssetPath(own));
		an.runtimeAnimatorController = own;
		EditorUtility.SetDirty(asset);
		AssetDatabase.SaveAssets();
	}

	// The side whose suit_idle stays closer to this rig's rest stance is kept;
	// the other side becomes its mirror.
	static string PickSourceSide(string id, GameObject prefab, string dir)
	{
		Transform bip = FindDeep(prefab.transform, "Bip001");
		Transform rig = bip.parent;
		float l = 0f, r = 0f;
		foreach (string g in AssetDatabase.FindAssets("suit_idle t:AnimationClip", new string[] { dir }))
		{
			AnimationClip c = AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(g));
			if (c.name != "suit_idle") continue;
			Dictionary<string, bool> seen = new Dictionary<string, bool>();
			foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(c))
			{
				if (b.type != typeof(Transform) || !b.propertyName.StartsWith("m_LocalRotation") || seen.ContainsKey(b.path)) continue;
				seen[b.path] = true;
				bool isL = b.path.Contains(" L "), isR = b.path.Contains(" R ");
				if (!isL && !isR) continue;
				Transform t = rig.Find(b.path);
				if (t == null) continue;
				Quaternion q = new Quaternion(
					Eval(c, b.path, "m_LocalRotation.x"), Eval(c, b.path, "m_LocalRotation.y"),
					Eval(c, b.path, "m_LocalRotation.z"), Eval(c, b.path, "m_LocalRotation.w"));
				float a = Quaternion.Angle(Norm(q), t.localRotation);
				if (isL) l += a; else r += a;
			}
		}
		string side = l <= r ? "L" : "R";
		Debug.Log("[SuitBatch] " + id + " idle deviation from rest: L " + l.ToString("F1") + " deg, R " + r.ToString("F1") + " deg -> keep " + side);
		return side;
	}

	static float Eval(AnimationClip c, string path, string prop)
	{
		AnimationCurve cv = AnimationUtility.GetEditorCurve(c, EditorCurveBinding.FloatCurve(path, typeof(Transform), prop));
		return cv == null ? 0f : cv.Evaluate(0f);
	}

	static Quaternion Norm(Quaternion q)
	{
		float m = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
		return m < 1e-6f ? Quaternion.identity : new Quaternion(q.x / m, q.y / m, q.z / m, q.w / m);
	}

	// ------------------------------------------------------------------ report
	static void Report(string id, GameObject prefab)
	{
		Animator an = prefab.GetComponent<Animator>();
		AnimatorController ac = (an != null) ? an.runtimeAnimatorController as AnimatorController : null;
		Bounds bb = new Bounds();
		bool any = false;
		foreach (Renderer r in prefab.GetComponentsInChildren<Renderer>(true))
		{
			if (!any) { bb = r.bounds; any = true; } else bb.Encapsulate(r.bounds);
		}
		CESuitResource res = prefab.GetComponent<CESuitResource>();
		Debug.Log("[SuitBatch] " + id + " REPORT"
			+ " animatorOnRoot=" + (an != null)
			+ " controller=" + (ac != null ? ac.name : "NULL")
			+ " clips=" + (ac != null ? ac.animationClips.Length : 0)
			+ " avatar=" + (an != null && an.avatar != null ? an.avatar.name : "NULL")
			+ " height=" + (any ? bb.size.y.ToString("F3") : "?")
			+ " center=" + (res != null && res.m_CenterPoint != null ? res.m_CenterPoint.name : "NULL")
			+ " fire=" + (res != null && res.m_ListFirePoint_Normal != null ? res.m_ListFirePoint_Normal.Length : -1)
			+ " tex=" + (res != null && res.suitTexture != null && res.suitTexture.Length > 0 && res.suitTexture[0] != null ? res.suitTexture[0].name : "NONE"));
	}

	// ------------------------------------------------------------------ preview
	// Plays each state through the real Animator (same bindings as runtime) and
	// renders it; logs how far the shoulder width moves from rest. A borrowed
	// set that was NOT proportion-fixed collapses the shoulders (424: 0.279 -> 0.070).
	static void Preview(Unit u)
	{
		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		GameObject lg = new GameObject("light");
		Light lt = lg.AddComponent<Light>();
		lt.type = LightType.Directional;
		lt.intensity = 1.1f;
		lg.transform.rotation = Quaternion.Euler(40f, 150f, 0f);

		GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(u.built);
		Bounds all = new Bounds();
		bool any = false;
		string log = "[SuitBatch] " + u.id + " preview";
		float restW = -1f;
		float step = 1.6f;
		GameObject probe = (GameObject)Object.Instantiate(asset);
		foreach (Renderer pr in probe.GetComponentsInChildren<Renderer>(true)) step = Mathf.Max(step, pr.bounds.size.x * 1.1f);
		Object.DestroyImmediate(probe);
		for (int i = 0; i < POSES.Length; i++)
		{
			GameObject g = (GameObject)Object.Instantiate(asset);
			g.transform.position = new Vector3((i - 1.5f) * step, 0f, 0f);
			// Raw rigs (1204/1224/1184) ship cullingMode CullUpdateTransforms: bones
			// only update while a renderer is visible, and no camera exists yet here,
			// so the pose would silently stay at rest. Preview instance only - the
			// runtime unit is on screen and animates normally (1184 is live-verified).
			Animator ac0 = g.GetComponent<Animator>();
			if (ac0 != null) ac0.cullingMode = AnimatorCullingMode.AlwaysAnimate;
			if (POSES[i] != null)
			{
				Animator an = g.GetComponent<Animator>();
				an.Rebind();
				an.Play(POSES[i], 0, 0.3f);
				an.Update(0f);
				an.Update(0.05f);
			}
			Transform l = FindDeep(g.transform, "Bip001 L Clavicle");
			Transform r = FindDeep(g.transform, "Bip001 R Clavicle");
			float w = (l != null && r != null) ? (l.position - r.position).magnitude : -1f;
			if (i == 0)
			{
				restW = w;
				Bounds hb = new Bounds();
				bool h = false;
				foreach (Renderer rr in g.GetComponentsInChildren<Renderer>(true))
				{
					if (!h) { hb = rr.bounds; h = true; } else hb.Encapsulate(rr.bounds);
				}
				log += "  rest height=" + (h ? hb.size.y.ToString("F3") : "?") + " minY=" + (h ? hb.min.y.ToString("F3") : "?");
			}
			log += "  [" + (POSES[i] ?? "rest") + "] shoulder " + w.ToString("F3")
				+ (i > 0 && restW > 0f ? " (" + (100f * w / restW).ToString("F0") + "%)" : "")
				+ " asym " + SuitClipTools.Asymmetry(g).ToString("F3");
			foreach (Renderer rr in g.GetComponentsInChildren<Renderer>(true))
			{
				if (!any) { all = rr.bounds; any = true; } else all.Encapsulate(rr.bounds);
			}
		}
		Debug.Log(log);

		float size = Mathf.Max(all.size.y * 0.62f, all.size.x * 0.62f * 720f / 1280f);
		Vector3 c = all.center;
		Shot(u.id + "_front", c + new Vector3(0f, 0f, 6f), c, size);
		Shot(u.id + "_34", c + new Vector3(4.2f, 2.6f, 4.2f), c, size);
	}

	static void Shot(string name, Vector3 from, Vector3 at, float size)
	{
		GameObject cg = new GameObject("cam");
		Camera cam = cg.AddComponent<Camera>();
		cam.clearFlags = CameraClearFlags.SolidColor;
		cam.backgroundColor = new Color(0.45f, 0.45f, 0.48f);
		cam.orthographic = true;
		cam.orthographicSize = size;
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
		if (!Directory.Exists(PREVIEW)) Directory.CreateDirectory(PREVIEW);
		File.WriteAllBytes(Path.Combine(PREVIEW, name + ".png"), tex.EncodeToPNG());
		Object.DestroyImmediate(rt);
		Object.DestroyImmediate(cg);
	}

	// ------------------------------------------------------------------ util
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
