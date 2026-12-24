// ============================================================================
// MOE > 424 Missile Pair Fix — 424 미사일 2발을 좌우 대칭 한 쌍으로, 궤도를 높게 (2026-09-26)
// ============================================================================
// 엔진(CEWeaponFire.NIFPLLDGONH): 발사점마다 m_FireCount발, 꺾임점 = fp + normalize(fp.forward
//   + fp.up*Random(-rndY,rndY) + fp.right*Random(-rndX,rndX)) * min(m_FireStrength, 거리/2).
// 실측(MissileArcProbe, attack_action 자세): fire_point_001 forward (0.52,0.74,0.42),
//   fire_point_002 forward (-0.60,0.36,0.71) — 리그 비대칭이라 한 발은 높고 한 발은 낮았고,
//   rndY=1 무작위로 매번 위/아래가 바뀌어 한 발은 바닥 밑(-0.13)까지 파고들었다.
// 수정: rndY=0(무작위 제거) + 두 발사점의 forward를 attack_action 자세에서 월드 기준
//   (±OUT, UP, FWD) 거울 대칭이 되도록 localRotation 재설정. 부모(종아리) 기준 로컬값이라
//   유닛이 어느 방향을 보든 같이 돈다. 상승 성분 0.55(평균) → 0.95. 꺾임 거리 상한(거리/2)은
//   DLL 코드라 수직(1.0)이 한계.
// ============================================================================
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class Fix424FirePoints
{
	const string SUIT = "Assets/424suit/GameObject/prefab_model_fixed.prefab";
	const string MISSILE = "Assets/missile/missile_02.prefab";
	const string POSE = "suit_attack_action";
	const float POSE_T = 0.2f;
	// fire_point_001 = 유닛 오른쪽(+X). 002는 X만 반전.
	static readonly Vector3 DIR_R = new Vector3(0.20f, 0.95f, 0.25f);

	[MenuItem("MOE/424 Missile Pair Fix (all steps)")]
	public static void All()
	{
		if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
		MissileArcProbe.Render("before", 3f);
		Fix();
		MissileArcProbe.Render("after", 3f);
		MissileArcProbe.Render("after_d2", 2f);
		MissileArcProbe.Render("after_d4", 4f);
		LaserTipRebuild.BuildBundles();
		Debug.Log("[FirePair] ALL DONE");
	}

	public static void Fix()
	{
		GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(SUIT);
		GameObject inst = (GameObject)Object.Instantiate(asset);
		inst.transform.position = Vector3.zero;
		inst.transform.rotation = Quaternion.identity;
		inst.transform.localScale = Vector3.one * 1.4f;
		Animator an = inst.GetComponent<Animator>();
		an.Rebind();
		an.Play(POSE, 0, POSE_T);
		an.Update(0f);
		an.Update(0.05f);

		string log = "[FirePair]";
		string[] names = new string[] { "fire_point_001", "fire_point_002" };
		for (int i = 0; i < names.Length; i++)
		{
			Transform fpPose = FindDeep(inst.transform, names[i]);
			Vector3 want = DIR_R;
			if (fpPose.position.x < 0f) want.x = -want.x;
			want.Normalize();
			// 월드 목표 회전 → 포즈 중인 부모 기준 로컬 회전
			Quaternion world = Quaternion.LookRotation(want, Vector3.forward);   // forward가 거의 수직이라 up 힌트는 +Z
			Quaternion local = Quaternion.Inverse(fpPose.parent.rotation) * world;
			Transform fpAsset = FindDeep(asset.transform, names[i]);
			log += "  " + names[i] + " fwd " + V(fpPose.forward) + " -> " + V(want) + " (local " + fpAsset.localEulerAngles + " -> " + local.eulerAngles + ")";
			fpAsset.localRotation = local;
		}
		// 루트 레이어 2(Ignore Raycast): 오프라인 맵은 MapNav.tilesLayer=0이라 레이어 0 슈트 루트의
		// SphereCollider가 배틀 탭을 가로채 OnTileNodeClick NRE (슈트 세션 10-01 실측, 기기 번들은 이미 2)
		asset.layer = 2;
		EditorUtility.SetDirty(asset);
		Object.DestroyImmediate(inst);

		// 발사 시점 흔들림 확인: attack_action 전 구간에서 수정된 forward
		GameObject chk = (GameObject)Object.Instantiate(asset);
		chk.transform.localScale = Vector3.one * 1.4f;
		Animator ca = chk.GetComponent<Animator>();
		for (float t = 0f; t <= 1.001f; t += 0.25f)
		{
			ca.Rebind();
			ca.Play(POSE, 0, t);
			ca.Update(0f);
			ca.Update(0.01f);
			log += "\n   t=" + t.ToString("F2") + "  001 " + V(FindDeep(chk.transform, names[0]).forward) + "  002 " + V(FindDeep(chk.transform, names[1]).forward);
		}
		Object.DestroyImmediate(chk);

		GameObject m = AssetDatabase.LoadAssetAtPath<GameObject>(MISSILE);
		CEBattleWeaponMissile w = m.GetComponent<CEBattleWeaponMissile>();
		log += "\n   missile rndX " + w.m_FireAngleRandomX + "->0  rndY " + w.m_FireAngleRandomY + "->0";
		w.m_FireAngleRandomX = 0f;
		w.m_FireAngleRandomY = 0f;
		EditorUtility.SetDirty(m);
		AssetDatabase.SaveAssets();
		Debug.Log(log);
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
