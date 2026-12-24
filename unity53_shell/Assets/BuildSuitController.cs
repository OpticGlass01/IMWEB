using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.IO;
using System.Collections.Generic;

// ============================================================================
// MOE > Build Suit Controller
//
// Why this exists:
//   AssetRipper exports .controller YAML in a MODERN Unity format
//   (AnimatorStateMachine/AnimatorState serializedVersion 6 +
//    m_CorrespondingSourceObject / m_PrefabInstance / m_PrefabAsset field names).
//   Unity 5.3.3 imports the file, keeps the asset name, but never compiles the
//   state machine -> AnimatorController.m_AnimationClips = 0 -> the AssetBundle
//   ships ZERO AnimationClips and the unit never animates. (Verified on
//   suit_424: clips=0, while the editor-authored suit_1184 controller has 11.)
//
// Fix: rebuild the controller through the editor API so Unity itself compiles
//   it. The game plays states BY NAME (CEModelViewUI.CrossFade("suit_idle"),
//   CEBattleUnit...("suit_appear")), so no transitions are needed - only the
//   11 named states and the "state" int parameter the original had.
//
// Usage: select the suit folder in Project view (e.g. Assets/424suit), run the
//   menu. Writes <folder>/_control.controller, matching clips by name
//   ("suit_idle" takes "suit_idle" or "suit_idle_3").
//   Re-run MOE > Fix Suit Prefab afterwards to re-link the new controller.
// ============================================================================
public class BuildSuitController
{
	static readonly string[] STATES = new string[]
	{
		"suit_idle", "suit_move", "suit_appear", "suit_hurt", "suit_ex_idle",
		"suit_attack_ready", "suit_attack_action",
		"suit_skill_ready", "suit_skill_action",
		"suit_ability_ready", "suit_ability_action"
	};

	[MenuItem("MOE/Build Suit Controller (select suit folder)")]
	static void Build()
	{
		Object sel = Selection.activeObject;
		string dir = (sel == null) ? "" : AssetDatabase.GetAssetPath(sel).Replace(Path.DirectorySeparatorChar, '/');
		if (dir.Length == 0 || !AssetDatabase.IsValidFolder(dir))
		{
			Debug.LogError("[BuildSuitController] Select the suit FOLDER in Project view (e.g. Assets/424suit).");
			return;
		}
		BuildFor(dir);
	}

	// Selection-free entry point, callable from batchmode (BuildSuitBatch).
	public static bool BuildFor(string dir)
	{
		List<string> names = new List<string>();
		Dictionary<string, AnimationClip> byName = new Dictionary<string, AnimationClip>();
		foreach (string g in AssetDatabase.FindAssets("t:AnimationClip", new string[] { dir }))
		{
			string p = AssetDatabase.GUIDToAssetPath(g);
			AnimationClip c = AssetDatabase.LoadAssetAtPath<AnimationClip>(p);
			if (c == null || byName.ContainsKey(c.name)) continue;
			byName[c.name] = c;
			names.Add(c.name);
		}
		names.Sort();
		Debug.Log("[BuildSuitController] clips found: " + names.Count + " under " + dir);
		if (names.Count == 0)
		{
			Debug.LogError("[BuildSuitController] no AnimationClip under " + dir + " - aborting.");
			return false;
		}

		string outPath = dir + "/_control.controller";
		if (AssetDatabase.LoadAssetAtPath<Object>(outPath) != null)
		{
			AssetDatabase.DeleteAsset(outPath);
			Debug.Log("[BuildSuitController] deleted stale " + outPath);
		}

		AnimatorController ac = AnimatorController.CreateAnimatorControllerAtPath(outPath);
		if (ac == null)
		{
			Debug.LogError("[BuildSuitController] CreateAnimatorControllerAtPath failed: " + outPath);
			return false;
		}
		ac.AddParameter("state", AnimatorControllerParameterType.Int);
		AnimatorStateMachine sm = ac.layers[0].stateMachine;

		int wired = 0;
		int miss = 0;
		for (int i = 0; i < STATES.Length; i++)
		{
			string want = STATES[i];
			AnimationClip clip = null;
			if (byName.ContainsKey(want))
			{
				clip = byName[want];
			}
			else
			{
				for (int k = 0; k < names.Count; k++)
				{
					if (names[k].StartsWith(want + "_")) { clip = byName[names[k]]; break; }
				}
			}
			AnimatorState st = sm.AddState(want);
			st.motion = clip;
			st.writeDefaultValues = true;
			if (i == 0) sm.defaultState = st;
			if (clip == null) { Debug.LogWarning("[BuildSuitController] NO CLIP for state " + want); miss++; }
			else { Debug.Log("[BuildSuitController] " + want + " <- " + clip.name); wired++; }
		}

		EditorUtility.SetDirty(ac);
		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		Debug.Log("[BuildSuitController] DONE " + outPath + "  states=" + STATES.Length + " wired=" + wired + " missing=" + miss);
		return miss == 0;
	}
}
