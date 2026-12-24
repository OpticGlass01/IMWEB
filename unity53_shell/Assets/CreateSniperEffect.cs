// ============================================================================
// MOE > Create Sniper Effect (1184)  — SNIPER 클래스 공격 VFX 저작 (Unity 5.3.3p3)
// ============================================================================
// 배경: 캐시에 남은 유닛 공격 이펙트는 ASSAULT(204/306/708_melee)와 SUPPORT(784_bullet)
//   두 클래스분뿐이고 **SNIPER/BOMBARD 세트는 통째로 소실**(2026-08-01 전수 스캔 확정).
//   1184 모델 파일에도 내장 파티클 0개. → 저작이 유일한 경로.
//
// 원본 룩(사용자 제공 스크린샷): 푸른 에너지 슬래시/빔 + 흰 코어 + 잔광.
//   재료는 이미 effects 번들에 존재 — beam / glow_blue_001 / Default-Particle /
//   thickFlashAdd_01 / Flare_Blue_02 (fx_battle/Texture2D 에 임포트됨).
//
// 이 스크립트가 하는 일:
//   1) 위 텍스처로 Particles/Additive 머티리얼 생성(fx_battle/Material/gen_*)
//   2) ParticleSystem 3층 구성 — ① 코어 빔(스트레치) ② 푸른 글로우 확산 ③ 스파크
//   3) 프리팹 `1184_beam_attack_action` 저장 + assetBundleName="effects" 지정
//   → 이후 MOE > Build Test Bundle 한 번이면 effects 번들에 포함됨.
//
// 게임 쪽 배선(이미 준비됨): ability_tbl 7009(1184 전용)의 effect_action 을
//   "1184_beam_attack_action" 으로 바꾸고 push (fast loop, 리빌드 불필요).
//
// ★ 이름 규약이 계약이다: CreateEffect(effPath) 가 파일명으로 LoadAsset 하므로
//   프리팹 이름 == ability_tbl의 effect_action 문자열이어야 한다.
// ★ 파티클은 playOnAwake=true, loop=false 로 둘 것(오프라인 훅이 Play를 강제하지만
//   원본 계약과 동일하게 유지). 셰이더는 반드시 Particles/Additive
//   (이 APK 빌트인엔 파티클 셰이더가 없어 번들 동봉분이 유일한 유효 참조).
// ============================================================================
using UnityEditor;
using UnityEngine;
using System.IO;

public class CreateSniperEffect
{
	const string kDir = "Assets/fx_battle";
	const string kName = "1184_beam_attack_action";

	[MenuItem("MOE/Create Sniper Effect (1184)")]
	static void Create()
	{
		Shader add = Shader.Find("Particles/Additive");
		if (add == null) { Debug.LogError("[SniperFX] Particles/Additive shader not found"); return; }

		Color tint = new Color(0.5f, 0.5f, 0.5f, 0.5f);
		Material mBeam = MakeMat("gen_beam_core", "beam", add, tint);
		Material mGlow = MakeMat("gen_beam_glow", "glow_blue_001", add, tint);
		Material mSpark = MakeMat("gen_beam_spark", "Default-Particle", add, tint);
		if (mBeam == null || mGlow == null || mSpark == null) return;

		GameObject root = new GameObject(kName);

		// ① 코어 빔 — 전방으로 늘어나는 스트레치 빌보드
		ParticleSystem core = AddPS(root, "core", mBeam,
			size: 1.6f, life: 0.35f, speed: 14f, count: 8, cone: 3f, color: new Color(0.75f, 0.9f, 1f, 1f));
		ParticleSystemRenderer rCore = core.GetComponent<ParticleSystemRenderer>();
		rCore.renderMode = ParticleSystemRenderMode.Stretch;
		rCore.lengthScale = 4f;
		rCore.velocityScale = 0.25f;

		// ② 푸른 글로우 — 발사 지점에서 퍼지는 잔광
		ParticleSystem glow = AddPS(root, "glow", mGlow,
			size: 2.6f, life: 0.5f, speed: 1.2f, count: 5, cone: 25f, color: new Color(0.35f, 0.7f, 1f, 1f));

		// ③ 스파크 — 작은 입자 방사
		ParticleSystem spark = AddPS(root, "spark", mSpark,
			size: 0.35f, life: 0.45f, speed: 6f, count: 24, cone: 35f, color: new Color(0.8f, 0.95f, 1f, 1f));

		if (!Directory.Exists(kDir + "/GameObject")) AssetDatabase.CreateFolder(kDir, "GameObject");
		string path = kDir + "/GameObject/" + kName + ".prefab";
		Object prefab = PrefabUtility.CreateEmptyPrefab(path);
		PrefabUtility.ReplacePrefab(root, prefab, ReplacePrefabOptions.ConnectToPrefab);
		Object.DestroyImmediate(root);
		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();

		AssetImporter imp = AssetImporter.GetAtPath(path);
		if (imp != null) { imp.assetBundleName = "effects"; imp.SaveAndReimport(); }

		Debug.Log("[SniperFX] '" + kName + "' 생성 완료 (파티클 3, 번들=effects). "
			+ "이제 MOE > Build Test Bundle (Android) 실행 → ability_tbl 7009 effect_action 을 이 이름으로 교체.");
	}

	static Material MakeMat(string matName, string texName, Shader sh, Color tint)
	{
		Texture tex = null;
		foreach (string g in AssetDatabase.FindAssets(texName + " t:Texture", new string[] { kDir }))
		{
			string p = AssetDatabase.GUIDToAssetPath(g);
			if (Path.GetFileNameWithoutExtension(p) == texName)
			{
				tex = AssetDatabase.LoadAssetAtPath<Texture>(p);
				break;
			}
		}
		if (tex == null) { Debug.LogError("[SniperFX] 텍스처 없음: " + texName + " (fx_battle/Texture2D 확인)"); return null; }

		if (!Directory.Exists(kDir + "/Material")) AssetDatabase.CreateFolder(kDir, "Material");
		string mp = kDir + "/Material/" + matName + ".mat";
		Material m = AssetDatabase.LoadAssetAtPath<Material>(mp);
		if (m == null)
		{
			m = new Material(sh);
			AssetDatabase.CreateAsset(m, mp);
		}
		m.shader = sh;
		m.mainTexture = tex;
		if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", tint);
		EditorUtility.SetDirty(m);
		AssetDatabase.SaveAssets();
		return m;
	}

	// Unity 5.3 안전 API만 사용 (MainModule 은 5.5+ 이므로 금지)
	static ParticleSystem AddPS(GameObject parent, string name, Material mat,
		float size, float life, float speed, int count, float cone, Color color)
	{
		GameObject go = new GameObject(name);
		go.transform.parent = parent.transform;
		go.transform.localPosition = Vector3.zero;
		go.transform.localRotation = Quaternion.identity;

		ParticleSystem ps = go.AddComponent<ParticleSystem>();
		ps.startSize = size;
		ps.startLifetime = life;
		ps.startSpeed = speed;
		ps.startColor = color;
		ps.maxParticles = Mathf.Min(count * 2, 256);
		ps.loop = false;
		ps.playOnAwake = true;
		ps.gravityModifier = 0f;

		ParticleSystem.EmissionModule em = ps.emission;
		em.enabled = true;
		em.rate = new ParticleSystem.MinMaxCurve(0f);          // 지속 방출 없음
		ParticleSystem.Burst[] bursts = new ParticleSystem.Burst[]
		{
			new ParticleSystem.Burst(0f, (short)count, (short)count)
		};
		em.SetBursts(bursts);

		ParticleSystem.ShapeModule sh = ps.shape;
		sh.enabled = true;
		sh.shapeType = ParticleSystemShapeType.Cone;
		sh.angle = cone;
		sh.radius = 0.1f;

		ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
		r.sharedMaterial = mat;
		r.sortingOrder = 10;
		return ps;
	}
}
