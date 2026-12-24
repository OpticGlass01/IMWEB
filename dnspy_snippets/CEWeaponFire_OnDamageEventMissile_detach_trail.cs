// ============================================================================
// CEObfuscator.CEWeaponFire.OnDamageEventMissile — 미사일 착탄 시 "smoke" 트레일 분리 및 잔여 연기 보존
//   기준: Assembly-CSharp/CEObfuscator/CEWeaponFire.cs:413-430
//
// [문제]
//   착탄 즉시 `UnityEngine.Object.Destroy(FFNCIELMPLN.gameObject)` 를 호출해
//   미사일 자식 `"smoke"`(World-space ParticleSystem)까지 그 프레임에 통째로 파괴되어
//   비행 궤적 연기가 착탄 순간 증발한다.
//
// [해결]
//   Destroy 직전에 `"smoke"` 자식을 찾아 부모에서 분리(`smoke.parent = null`)하고,
//   하위 `UnityEngine.ParticleSystem` 들의 방출만 정지(`enableEmission = false` + `Stop(false)`,
//   `Clear()` 금지)해 기존 월드 공간 연기 입자를 남긴 뒤 `Destroy(smoke.gameObject, 1.0f)` 로 정리한다.
//   (dnSpy Edit Method 규약에 따라 원본 메서드에 없던 UnityEngine.Transform / ParticleSystem 풀네임 사용)
//
// [적용]  dnSpy → CEObfuscator.CEWeaponFire → OnDamageEventMissile(CEBattleWeaponMissile) → Edit Method (C#)
// ============================================================================

private void OnDamageEventMissile(CEBattleWeaponMissile FFNCIELMPLN)
{
	if (FFNCIELMPLN == null)
	{
		return;
	}
	OMIJDCCBBKP fireInfo = FFNCIELMPLN.m_FireInfo;
	fireInfo.FBNPGNJFIFP = ++fireInfo.FBNPGNJFIFP;
	if (FFNCIELMPLN.m_FireInfo.FBNPGNJFIFP >= FFNCIELMPLN.m_FireInfo.NEMJBJAMOAP)
	{
		this.GDNNBOBBPDF(FFNCIELMPLN, false, true, 0f);
	}
	else if (FFNCIELMPLN.m_FireInfo.FBNPGNJFIFP == 1)
	{
		this.GDNNBOBBPDF(FFNCIELMPLN, true, false, 0f);
	}
	else
	{
		this.GDNNBOBBPDF(FFNCIELMPLN, false, false, 0f);
	}
	UnityEngine.Transform smoke = FFNCIELMPLN.transform.Find("smoke");
	if (smoke != null)
	{
		smoke.parent = null;
		UnityEngine.ParticleSystem[] trailSystems = smoke.GetComponentsInChildren<UnityEngine.ParticleSystem>(true);
		for (int i = 0; i < trailSystems.Length; i++)
		{
			if (trailSystems[i] != null)
			{
				trailSystems[i].enableEmission = false;
				trailSystems[i].Stop(false);
			}
		}
		UnityEngine.Object.Destroy(smoke.gameObject, 1.0f);
	}
	UnityEngine.Object.Destroy(FFNCIELMPLN.gameObject);
}
