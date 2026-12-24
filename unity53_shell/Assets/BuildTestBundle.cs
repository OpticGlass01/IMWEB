// ============================================================================
// Unity 5.3.3 Editor 스크립트 — A-track 테스트용 AssetBundle 빌드
// ============================================================================
// ★★ 반드시 "새 빈(empty) Unity 5.3.3 프로젝트"에서 할 것. 추출된 M.O.E 프로젝트를
//    에디터에서 열지 말 것 — 그건 실행 가능한 프로젝트가 아니라 무한로딩으로 죽음(검증됨).
//    이 에디터는 게임을 "구동"하는 게 아니라 작은 번들 하나만 "굽는" 컴파일러로만 쓴다.
//
// 배치: 위 새 빈 프로젝트(5.3.3p3 권장, 없으면 5.3.3f1)의  Assets/Editor/  폴더에
//       이 파일을 넣으면 상단 메뉴 "MOE > Build Test Bundle (Android)" 가 생김.
//
// ★ 중요 게이트 3개 (틀리면 런타임이 번들을 거부):
//   1. Unity 버전 = 5.3.3 (런타임 5.3.3p3와 동일 minor). 다른 minor(5.4+)면 LoadFromFile=null.
//   2. BuildTarget = Android (LDPlayer=Android). Standalone로 빌드하면 디바이스서 로드 실패.
//   3. 압축 = Uncompressed (첫 테스트에서 LZMA-vs-LoadFromFile 변수 제거). 통과 후 LZ4로 재시도 가능.
//
// 준비 (씬에서):
//   - Step 1 (정적): Cube 하나 만들어 Prefab으로 저장. 이름 무관, 단 인스펙터 하단
//     "AssetBundle" 드롭다운에서 새 번들명 "testbundle" 지정. 에셋명은 prefab 파일명이
//     소문자로 들어가므로, prefab 파일명을 "test_unit.prefab"으로 저장(→ 에셋명 test_unit).
//   - Step 2 (스킨+애니): SkinnedMeshRenderer + 본 2개 + Animator(+루프 클립 가진
//     AnimatorController, 기본 상태로 클립 지정) 가진 GameObject를 "test_unit.prefab"로 저장,
//     같은 번들 "testbundle"에 할당.  (Mixamo FBX를 import해 Animator 붙여도 됨.)
//
// 빌드 → 출력파일  AssetBundlesAndroid/testbundle  를 디바이스로 push (아래 README 참조).
// ============================================================================

using UnityEditor;
using UnityEngine;
using System.IO;

public class BuildTestBundle
{
	[MenuItem("MOE/Build Test Bundle (Android)")]
	static void Build()
	{
		string outDir = "AssetBundlesAndroid";
		if (!Directory.Exists(outDir))
		{
			Directory.CreateDirectory(outDir);
		}
		BuildPipeline.BuildAssetBundles(
			outDir,
			BuildAssetBundleOptions.ChunkBasedCompression,
			BuildTarget.Android);
		AssetDatabase.Refresh();
		Debug.Log("[BuildTestBundle] done -> " + Path.GetFullPath(outDir) +
			"  (push the 'testbundle' file to device OfflineBundle/)");
	}
}
