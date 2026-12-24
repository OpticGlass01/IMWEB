// ============================================================================
// MOE 수트 번들 준비 자동화 (Unity 5.3.3p3 에디터 전용, BuildTestBundle.cs 옆에 배치)
//  메뉴 1: MOE > Link Suit Clips   — 선택한 _control 컨트롤러의 각 state에
//          같은 폴더의 <state이름>.anim 클립을 Motion으로 자동 연결.
//  메뉴 2: MOE > Fix Suit Prefab   — 선택한 프리팹(prefab_model 또는 원시 리그)의
//          Animator enable + rootmotion off + 루트 Position(0,0,0)
//          + 전 머티리얼 셰이더 Mobile/Diffuse 교체
//          + CESuitResource 보장/배선 (708부터: 컴포넌트 없으면 추가,
//            m_CenterPoint="center" 자식, fire_point_* 수집, 재질/텍스처,
//            모든 배열 필드 빈 배열 보장 — 런타임 null-NRE 방지)
//          + [1184부터: 조립 프리팹 없는 유닛 자동 조립]
//            · Animator.controller 비었으면 같은 유닛 폴더의 _control 자동 연결
//            · 렌더러 재질이 없거나 Default-Material이면 유닛 폴더의
//              *_quality* → *_default* 순으로 자동 배정
//            · "center" 자식이 없으면 렌더러 결합바운드 중심에 자동 생성.
//  사용: Project 뷰에서 대상 에셋 선택 → 메뉴 실행 → Console 로그 확인.
//  (204 이후 다른 유닛에도 그대로 재사용 — 폴더 규약만 지키면 됨.)
// ============================================================================
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using System.IO;

public class LinkSuitClips
{
	[MenuItem("MOE/Link Suit Clips (select _control)")]
	static void Link()
	{
		AnimatorController ctrl = Selection.activeObject as AnimatorController;
		if (ctrl == null)
		{
			Debug.LogError("[LinkSuitClips] Project 뷰에서 _control (AnimatorController)을 먼저 선택하세요.");
			return;
		}
		string dir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(ctrl)).Replace('\\', '/');
		int linked = 0, missing = 0;
		foreach (AnimatorControllerLayer layer in ctrl.layers)
		{
			foreach (ChildAnimatorState cs in layer.stateMachine.states)
			{
				AnimatorState st = cs.state;
				string p = dir + "/" + st.name + ".anim";
				AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(p);
				if (clip != null) { st.motion = clip; linked++; }
				else { Debug.LogWarning("[LinkSuitClips] 클립 없음: " + p); missing++; }
			}
		}
		EditorUtility.SetDirty(ctrl);
		AssetDatabase.SaveAssets();
		Debug.Log("[LinkSuitClips] linked=" + linked + " missing=" + missing + "  (" + dir + ")");
	}

	// 메뉴 3: MOE > Fix Effect Materials v2 — AssetRipper 더미 셰이더 제거 + 빌트인 재바인딩.
	//   v1(이름 Find 리맵)의 함정: 프로젝트 안의 동명 더미 에셋이 Shader.Find를 가로채서
	//   42/50이 그대로 남았고, 더미 6개가 번들에 포함돼 가산합성이 불투명으로 깨짐(검은 쿼드).
	//   v2 절차: ① 전 머티리얼의 셰이더 이름 기록 → ② Assets 하위 .shader 전부 삭제(이
	//   프로젝트의 실제 렌더링은 전부 빌트인) → ③ 기록된 이름으로 Shader.Find 재바인딩
	//   (파일식 이름은 별칭 맵으로 보정) → 미해결 목록 리포트.
	[MenuItem("MOE/Fix Effect Materials (delete dummies + rebind builtin)")]
	static void FixEffectMaterials()
	{
		// 파일식 더미 이름 → 빌트인 정식 이름
		System.Collections.Generic.Dictionary<string, string> alias = new System.Collections.Generic.Dictionary<string, string>();
		alias["Mobile-Particle-Add"] = "Particles/Additive";
		alias["Mobile-Particle-Alpha"] = "Particles/Alpha Blended";
		alias["Particle Add"] = "Particles/Additive";
		alias["Particle AddSmooth"] = "Particles/Additive (Soft)";
		alias["Particle Alpha Blend"] = "Particles/Alpha Blended";
		alias["Particle Premultiply Blend"] = "Particles/Premultiply Blend";
		alias["Alpha-Diffuse"] = "Transparent/Diffuse";
		alias["Alpha-VertexLit"] = "Transparent/VertexLit";
		alias["Normal-VertexLit"] = "VertexLit";
		alias["UI-Default"] = "UI/Default";

		// ① 기록
		System.Collections.Generic.List<Material> matList = new System.Collections.Generic.List<Material>();
		System.Collections.Generic.List<string> shNames = new System.Collections.Generic.List<string>();
		foreach (string g in AssetDatabase.FindAssets("t:Material"))
		{
			Material m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
			if (m == null || m.shader == null) continue;
			matList.Add(m);
			shNames.Add(m.shader.name);
		}
		// ② 더미 셰이더 에셋 삭제
		int deleted = 0;
		foreach (string g in AssetDatabase.FindAssets("t:Shader"))
		{
			string p = AssetDatabase.GUIDToAssetPath(g);
			if (p.StartsWith("Assets/") && p.EndsWith(".shader"))
			{
				AssetDatabase.DeleteAsset(p); deleted++;
			}
		}
		AssetDatabase.Refresh();
		// ③ 빌트인 재바인딩
		int rebound = 0;
		System.Collections.Generic.List<string> unresolved = new System.Collections.Generic.List<string>();
		for (int i = 0; i < matList.Count; i++)
		{
			string n = shNames[i];
			Shader sh = Shader.Find(n);
			if (sh == null && alias.ContainsKey(n)) sh = Shader.Find(alias[n]);
			if (sh == null && n.StartsWith("Hidden/")) sh = Shader.Find(n.Substring(7));
			if (sh != null)
			{
				matList[i].shader = sh; rebound++; EditorUtility.SetDirty(matList[i]);
			}
			else
			{
				unresolved.Add(matList[i].name + " (" + n + ")");
				matList[i].shader = Shader.Find("Particles/Additive"); // 최후 폴백 — 미해결도 가산으로
				EditorUtility.SetDirty(matList[i]);
			}
		}
		AssetDatabase.SaveAssets();
		Debug.Log("[FixEffectMat v2] dummyShaderDeleted=" + deleted + " rebound=" + rebound
			+ " unresolved(가산 폴백)=" + unresolved.Count
			+ ((unresolved.Count > 0) ? (" :: " + string.Join(" | ", unresolved.ToArray())) : ""));
	}

	[MenuItem("MOE/Fix Suit Prefab (select prefab_model)")]
	static void FixPrefab()
	{
		GameObject go = Selection.activeGameObject;
		if (go == null)
		{
			Debug.LogError("[FixSuitPrefab] Project 뷰에서 prefab_model 프리팹을 먼저 선택하세요.");
			return;
		}
		FixPrefabAsset(go);
	}

	// 선택(Selection) 의존부만 분리 — 배치모드(-executeMethod)에서도 호출 가능.
	public static void FixPrefabAsset(GameObject go)
	{
		// 유닛 폴더 루트(선택 프리팹 기준 두 단계 위: <unit>suit/GameObject/x.prefab → <unit>suit)
		string unitDir = Path.GetDirectoryName(Path.GetDirectoryName(AssetDatabase.GetAssetPath(go))).Replace('\\', '/');
		// ★ 프리팹 구조 편집은 반드시 씬 인스턴스에서 (5.3: 프리팹 에셋 트랜스폼에
		//   new GameObject 부모지정은 차단됨 → 댕글링 참조 → 빌드 네이티브 크래시. 2026-07-19 실증)
		GameObject inst = PrefabUtility.InstantiatePrefab(go) as GameObject;
		if (inst == null)
		{
			Debug.LogError("[FixSuitPrefab] 인스턴스 생성 실패 — 선택이 프리팹 에셋인지 확인.");
			return;
		}
		inst.transform.localPosition = Vector3.zero;
		Animator anim = inst.GetComponent<Animator>();
		if (anim == null) anim = inst.GetComponentInChildren<Animator>(true);
		if (anim != null)
		{
			anim.enabled = true;
			anim.applyRootMotion = false;
			// [자동 조립] 컨트롤러 미연결 유닛(1184류): 유닛 폴더의 _control 검색·연결
			if (anim.runtimeAnimatorController == null)
			{
				foreach (string g in AssetDatabase.FindAssets("_control t:AnimatorController", new string[] { unitDir }))
				{
					RuntimeAnimatorController rc = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AssetDatabase.GUIDToAssetPath(g));
					if (rc != null) { anim.runtimeAnimatorController = rc; Debug.Log("[FixSuitPrefab] controller 자동연결: " + AssetDatabase.GUIDToAssetPath(g)); break; }
				}
			}
			if (anim.avatar == null)
			{
				foreach (string g in AssetDatabase.FindAssets("t:Avatar", new string[] { unitDir }))
				{
					Avatar av = AssetDatabase.LoadAssetAtPath<Avatar>(AssetDatabase.GUIDToAssetPath(g));
					if (av != null) { anim.avatar = av; Debug.Log("[FixSuitPrefab] avatar 자동연결: " + av.name); break; }
				}
			}
		}
		// [자동 조립] 재질 없음/Default-Material → 유닛 폴더의 *_quality* > *_default* 배정
		Material unitMat = null;
		foreach (string g in AssetDatabase.FindAssets("t:Material", new string[] { unitDir }))
		{
			Material c = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
			if (c == null) continue;
			if (c.name.Contains("_quality")) { unitMat = c; break; }
			if (unitMat == null && c.name.Contains("_default")) unitMat = c;
		}
		Shader md = Shader.Find("Mobile/Diffuse");
		int mats = 0;
		foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
		{
			Material[] shared = r.sharedMaterials;
			bool changed = false;
			for (int si = 0; si < shared.Length; si++)
			{
				if (unitMat != null && (shared[si] == null || shared[si].name.StartsWith("Default-Material")))
				{
					shared[si] = unitMat; changed = true;
					Debug.Log("[FixSuitPrefab] 재질 자동배정: " + r.name + " <- " + unitMat.name);
				}
			}
			if (changed) { r.sharedMaterials = shared; }
			foreach (Material m in r.sharedMaterials)
			{
				if (m != null && md != null) { m.shader = md; mats++; EditorUtility.SetDirty(m); }
			}
		}
		// CESuitResource 보장 + 배선 (m_CenterPoint는 캐러셀/배틀 좌표 기준이라 필수)
		CESuitResource res = inst.GetComponent<CESuitResource>();
		if (res == null) res = inst.AddComponent<CESuitResource>();
		Transform center = null;
		System.Collections.Generic.List<Transform> fires = new System.Collections.Generic.List<Transform>();
		foreach (Transform t in inst.GetComponentsInChildren<Transform>(true))
		{
			if (t.name == "center" && center == null) center = t;
			else if (t.name.StartsWith("fire_point")) fires.Add(t);
		}
		// [총구 헬퍼] fire_point_* 가 없는 원시 리그는 3ds Max 포인트 헬퍼 PointNNN 이
		//   무기/총구 부착점이다 (784·1224 = R Hand, 1184 = 팔 캐논 끝 Xtra02/Xtra02Opp —
		//   1184는 attack_ready 0.6s~attack_action 내내 정면 조준 고정, FK 실측 2026-09-24).
		//   center 단일 폴백보다 우선 — 레이저 액션 이펙트가 총구마다 스폰된다(Unit.cs:3205).
		if (fires.Count == 0)
		{
			foreach (Transform t in inst.GetComponentsInChildren<Transform>(true))
			{
				if (t.name.Length == 8 && t.name.StartsWith("Point")) fires.Add(t);
			}
		}
		fires.Sort(delegate(Transform a, Transform b) { return string.Compare(a.name, b.name); });
		// [자동 조립] center 없는 원시 리그: 렌더러 결합바운드 중심에 생성 (씬 인스턴스라 합법)
		if (center == null)
		{
			Renderer[] rl = inst.GetComponentsInChildren<Renderer>(true);
			if (rl.Length > 0)
			{
				Bounds bb = rl[0].bounds;
				for (int bi = 1; bi < rl.Length; bi++) bb.Encapsulate(rl[bi].bounds);
				GameObject cgo = new GameObject("center");
				cgo.transform.parent = inst.transform;
				cgo.transform.position = bb.center;
				center = cgo.transform;
				Debug.Log("[FixSuitPrefab] center 자동생성 @ " + bb.center);
			}
		}
		// [HP바/초상 높이] 배틀 오버레이 위치 = center + SphereCollider.radius
		//   (Unit.NIHIFANKJGB = NAPBKMKLHCA(center) + GetComponent<SphereCollider>().radius).
		//   콜라이더가 없으면 오버레이가 가슴 높이에 붙어 "너무 낮게" 보인다 — 원본 프리팹은
		//   전부 SphereCollider 보유(784 r0.5@y1.25 / 708 r0.5@y0.6 / 203 r0.4@y0.48 / 204 r0.5@y0.56).
		//   원시 리그(1184류)엔 없으므로 center 높이 기준으로 생성. (2026-08-01 실측)
		if (inst.GetComponent<SphereCollider>() == null)
		{
			SphereCollider sc = inst.AddComponent<SphereCollider>();
			sc.radius = 0.5f;
			float cy = (center != null) ? inst.transform.InverseTransformPoint(center.position).y : 0.6f;
			sc.center = new Vector3(0f, cy, 0f);
			Debug.Log("[FixSuitPrefab] SphereCollider 자동추가 r=0.5 center.y=" + cy.ToString("F2"));
		}
		res.m_CenterPoint = center;
		// [발사점/트리거] 비-ASSAULT 유닛의 공격 액션 이펙트는 m_ListFirePoint_Normal을
		//   순회해 부착된다 — 배열이 비면 for 루프가 0회 → 이펙트가 아예 안 뜬다
		//   (게임 코드 Unit.cs: CESuitResource!=null && 배열 empty = 폴백 없음, 최악 케이스).
		//   fire_point_* 자식이 없으면 center를 단일 발사점으로 폴백해 최소한 중심에서 재생.
		//   (2026-07-21 확정: 708/1184엔 fire_point 자식이 없어 이펙트 소실이었음.)
		Transform[] fireArr = (fires.Count > 0) ? fires.ToArray()
			: ((center != null) ? new Transform[] { center } : new Transform[0]);
		res.m_ListFirePoint_Normal = fireArr;
		res.m_ListFirePoint_Skill = fireArr;
		if (res.m_SuitEffect == null) res.m_SuitEffect = new sSuitEffectData[0];
		Material firstMat = null;
		foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
		{
			if (r.sharedMaterial != null) { firstMat = r.sharedMaterial; break; }
		}
		res.Material_Default = firstMat;
		res.Material_Quality = firstMat;
		if (firstMat != null && firstMat.mainTexture != null)
			res.suitTexture = new Texture[] { firstMat.mainTexture };
		else if (res.suitTexture == null)
			res.suitTexture = new Texture[0];
		string centerName = (center != null) ? center.name : "NULL";
		int fireCount = fireArr.Length;
		string fireSrc = (fires.Count > 0) ? fires[0].name.StartsWith("Point") ? "Point-helper" : "fire_point" : "center-fallback";
		string matName = (firstMat != null) ? firstMat.name : "NULL";
		string texName = (res.suitTexture.Length > 0 && res.suitTexture[0] != null) ? res.suitTexture[0].name : "none";
		if (center == null) Debug.LogError("[FixSuitPrefab] 'center' 자식을 찾지도 만들지도 못함 — m_CenterPoint null이면 배틀에서 NRE!");

		// ── 인스턴스 상태를 프리팹 에셋에 커밋 후 정리 ──
		PrefabUtility.ReplacePrefab(inst, go, ReplacePrefabOptions.ConnectToPrefab);
		UnityEngine.Object.DestroyImmediate(inst);
		AssetDatabase.SaveAssets();
		Debug.Log("[FixSuitPrefab] pos=(0,0,0) animator=on rootmotion=off materials->Mobile/Diffuse x" + mats
			+ " | CESuitResource: center=" + centerName
			+ " fire=" + fireCount + "(" + fireSrc + ") mat=" + matName + " tex=" + texName
			+ " | 커밋=ReplacePrefab");
	}
}
