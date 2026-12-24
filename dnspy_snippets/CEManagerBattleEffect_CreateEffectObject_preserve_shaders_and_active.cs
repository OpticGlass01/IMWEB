// ============================================================================
// CEManagerBattleEffect.CreateEffectObject — 번들 셰이더 보존 + 비활성 자식 ParticleSystem 보존
//   (CEManagerBattleEffect_CreateEffectObject_log_on_fail.cs 를 SUPERSEDE 함)
//
// [수정 사항]
//   1. 셰이더 재바인딩 가드:
//      `shader != null && shader != sharedMaterials[j].shader` 일 때만 재대입.
//      Shader.Find 가 null 이면 번들 내장 셰이더를 보존하고(num2++), 동일 셰이더면 불필요한 쓰기를 생략.
//   2. 비활성 자식 ParticleSystem GameObject 보존:
//      루트 `gameObject.SetActive(true)` 는 유지하되, 자식 ParticleSystem 루프에서
//      `!componentsInChildren2[k].gameObject.activeSelf` (또는 `!activeInHierarchy`) 이면
//      SetActive(true) / Clear(true) / Play(true) 를 실행하지 않고 건너뛴다.
//   3. [OfflineFX] 실패 전용 로깅(`if (num2 > 0)`) 유지.
//
// [적용]  dnSpy → CEManagerBattleEffect → CreateEffectObject → Edit Method (C#) → 메서드 전체 교체
// ============================================================================

private GameObject CreateEffectObject(GameObject effect, Vector3 pos, Quaternion rot, bool IsPlaySound = true)
{
	if (effect == null)
	{
		return null;
	}
	GameObject gameObject = UnityEngine.Object.Instantiate(effect, pos, rot) as GameObject;
	this.m_ManagerBattle.PHBGHMFGOJH.PlayBattleSound(gameObject, IsPlaySound, false);
	int num = 0;
	int num2 = 0;
	int num3 = 0;
	UnityEngine.Renderer[] componentsInChildren = gameObject.GetComponentsInChildren<UnityEngine.Renderer>(true);
	for (int i = 0; i < componentsInChildren.Length; i++)
	{
		if (componentsInChildren[i] == null)
		{
			continue;
		}
		UnityEngine.Material[] sharedMaterials = componentsInChildren[i].sharedMaterials;
		if (sharedMaterials == null)
		{
			continue;
		}
		for (int j = 0; j < sharedMaterials.Length; j++)
		{
			if (!(sharedMaterials[j] == null) && !(sharedMaterials[j].shader == null))
			{
				UnityEngine.Shader shader = UnityEngine.Shader.Find(sharedMaterials[j].shader.name);
				if (shader != null && shader != sharedMaterials[j].shader)
				{
					sharedMaterials[j].shader = shader;
					num++;
				}
				else if (shader == null)
				{
					num2++;
				}
				else
				{
					num++;
				}
			}
		}
	}
	gameObject.SetActive(true);
	UnityEngine.ParticleSystem[] componentsInChildren2 = gameObject.GetComponentsInChildren<UnityEngine.ParticleSystem>(true);
	for (int k = 0; k < componentsInChildren2.Length; k++)
	{
		if (componentsInChildren2[k] == null || !componentsInChildren2[k].gameObject.activeSelf || !componentsInChildren2[k].gameObject.activeInHierarchy)
		{
			continue;
		}
		componentsInChildren2[k].Clear(true);
		componentsInChildren2[k].Play(true);
		num3++;
	}
	if (num2 > 0)
	{
		UnityEngine.Debug.Log(string.Concat(new object[]
		{
			"[OfflineFX] ",
			effect.name,
			" pos=",
			pos,
			" wpos=",
			gameObject.transform.position,
			" mgr=",
			base.transform.position,
			" scale=",
			gameObject.transform.lossyScale,
			" ps=",
			num3,
			" rend=",
			componentsInChildren.Length,
			" shaderFind=OK:",
			num,
			" NULL_keep:",
			num2
		}));
	}
	return gameObject;
}
