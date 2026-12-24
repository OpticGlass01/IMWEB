// ============================================================================
// [MOE 오프라인 복원] 원본 Assembly-CSharp의 CESuitResource 직렬화 계약 재현.
//  - 함께 두는 CESuitResource.cs.meta의 GUID 8d9bca180da85f7cb9e6d34ef526db63 는
//    AssetRipper 익스포트 프리팹(prefab_model)의 m_Script 참조와 동일 →
//    프리팹의 MonoBehaviour가 이 스크립트로 되살아난다. (GUID 변경 금지!)
//  - 번들에는 MonoScript(어셈블리 Assembly-CSharp / 클래스 CESuitResource)로
//    실리므로, 게임 런타임에서는 실제 게임 DLL의 CESuitResource로 해석된다.
//    필드는 이름 기준 매칭 — 여기 선언된 필드만 번들 데이터에 직렬화된다.
//  - 배열 필드는 전부 선언 유지 필수: 런타임에 null 가드 없는 경로가 있음
//    (CEInstanceResource.RescaleSuitEffect의 m_SuitEffect.Length,
//     Unit의 m_ListFirePoint_* 길이 루프 등). 빈 배열이면 안전, null이면 NRE.
//  - 실제 배선(center/fire_point/재질/텍스처)은 MOE > Fix Suit Prefab 메뉴가 수행.
// ============================================================================
using UnityEngine;

public class CESuitResource : MonoBehaviour
{
	public Transform m_CenterPoint;
	public Transform[] m_ListFirePoint_Normal;
	public Transform[] m_ListFirePoint_Skill;
	public Material Material_Default;
	public Material Material_Quality;
	public Texture[] suitTexture;
	public sSuitEffectData[] m_SuitEffect;
}

[System.Serializable]
public class sSuitEffectData
{
	public GameObject[] m_EffectData;
}
