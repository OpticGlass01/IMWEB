// ============================================================================
// ASCII ONLY - do not add non-ASCII text to this file.
// Unity 5.3's Mono reads source without a BOM using the system ANSI codepage
// (CP949 here), so UTF-8 comments decode as garbage and break compilation,
// which silently removes the whole MOE menu.
//
// Purpose: some AssetRipper .prefab files have no "--- !u!1001 Prefab:" doc.
// That doc declares the file as a prefab and names its root, so without it:
//   * dragging the file into the Hierarchy crashes Unity natively
//     (HandleSetTransformFatherDragAndDrop)
//   * PrefabUtility.InstantiatePrefab() returns null, so MOE/Fix Suit Prefab
//     cannot run
// Check with: grep -c "^--- !u!1001 " file.prefab   (0 means affected)
//
// This tool rebuilds a real prefab without going through the drag path:
//   load asset -> plain Instantiate into the scene -> CreatePrefab -> destroy
// Output is "<name>_fixed.prefab" and it does contain the 1001 doc, so
// MOE/Fix Suit Prefab works on it afterwards.
// ============================================================================
using UnityEngine;
using UnityEditor;
using System.IO;

public class RebuildPrefabAsset
{
	[MenuItem("MOE/Rebuild Prefab Asset (select a .prefab in Project)")]
	static void Rebuild()
	{
		Object sel = Selection.activeObject;
		if (sel == null)
		{
			Debug.LogError("[RebuildPrefab] Select a .prefab in the Project view first.");
			return;
		}
		string path = AssetDatabase.GetAssetPath(sel).Replace(Path.DirectorySeparatorChar, '/');
		if (!path.EndsWith(".prefab"))
		{
			Debug.LogError("[RebuildPrefab] Not a .prefab: " + path);
			return;
		}
		GameObject made = AssetDatabase.LoadAssetAtPath<GameObject>(RebuildFor(path));
		if (made != null) Selection.activeObject = made;
	}

	// Selection-free entry point, callable from batchmode (BuildSuitBatch).
	// Returns the path of the rebuilt "<name>_fixed.prefab", or null.
	public static string RebuildFor(string path)
	{
		Object sel = AssetDatabase.LoadMainAssetAtPath(path);

		// NOTE: never grep the file as text. This project serialises assets in
		// BINARY (5.3.3p3 header), so a "--- !u!1001" text search always returns
		// false and reads as a failure even when the prefab is perfectly fine.
		Debug.Log("[RebuildPrefab] " + path + "  source PrefabType = " + PrefabUtility.GetPrefabType(sel));

		GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
		if (asset == null)
		{
			Debug.LogError("[RebuildPrefab] Could not load a GameObject from: " + path);
			return null;
		}

		// Never use the drag/reparent path - that is where Unity crashes.
		GameObject inst = Object.Instantiate(asset) as GameObject;
		if (inst == null)
		{
			Debug.LogError("[RebuildPrefab] Instantiate failed.");
			return null;
		}
		inst.name = asset.name;
		inst.transform.localPosition = Vector3.zero;
		inst.transform.localRotation = Quaternion.identity;
		inst.transform.localScale = Vector3.one;

		string outPath = Path.GetDirectoryName(path).Replace(Path.DirectorySeparatorChar, '/')
			+ "/" + Path.GetFileNameWithoutExtension(path) + "_fixed.prefab";
		GameObject made = PrefabUtility.CreatePrefab(outPath, inst);
		Object.DestroyImmediate(inst);
		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();

		bool ok = (made != null) && (PrefabUtility.GetPrefabObject(made) != null);

		int nodes = 0;
		if (made != null) nodes = made.GetComponentsInChildren<Transform>(true).Length;

		Debug.Log("[RebuildPrefab] created -> " + outPath
			+ "   prefabObject=" + (ok ? "OK" : "NULL")
			+ "   transforms=" + nodes
			+ "   (prefabObject=OK means success; now run MOE/Fix Suit Prefab on it)");

		return ok ? outPath : null;
	}
}
