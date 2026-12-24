// ============================================================================
// CEInstanceResource.CreateEffect  —  오프라인 이펙트 캐시 + 영구 AssetBundle 핸들
//
// [문제]
//   1. 기존 CreateEffect_cache 는 매 미스(미캐시 프리팹)마다 OfflineBundle/effects 를
//      AssetBundle.LoadFromFile → LoadAsset → Unload(false) 했다.
//      Unload(false) 후 같은 번들을 다시 열면 여러 이펙트가 공유하는 텍스처·머티리얼·
//      셰이더가 **중복 사본으로 쌓인다**.
//   2. effPath 가 null 이면 Path.GetFileName/StartsWith 에서 NullReferenceException 위험.
//
// [해결]  — Edit Method only (새 필드 불가)
//   - UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.AssetBundle>() 로 이미 로드된
//     "effects" 번들 핸들을 재사용하고, 없을 때만 LoadFromFile 로 1회 로드한다.
//   - Unload(false) 를 호출하지 않고 번들 핸들을 유지해 공유 에셋 중복 로드를 제거한다.
//   - DontDestroyOnLoad 홀더 "OfflineEffectCache" 아래에 이펙트 이름별 자식을 만들고,
//     CEWeaponEffect_Tool.m_Effect_Start 슬롯에 프리팹 참조를 보관한다(미존재 시 null 네거티브 캐시).
//   - 번들/프리팹이 없을 때 offline_melee / offline_shockwave 는 CEBattleWeaponMelee 폴백을 생성한다.
//   - dnSpy Edit Method (C#) 규약에 따라 원본 메서드에 없던 BCL/Unity 타입은 모두 풀네임으로 기재.
//
// [적용]  dnSpy → CEInstanceResource → CreateEffect(string) → Edit Method (C#) → 메서드 전체 교체
// ============================================================================

	public GameObject CreateEffect(string effPath)
	{
		if (string.IsNullOrEmpty(effPath) || effPath.Trim().Length == 0)
		{
			return null;
		}
		if (CEInstance.instance.GetResourceImportType() == eResourceImportType.Patch)
		{
			string rootPath = "effect";
			string fileName = System.IO.Path.GetFileName(effPath);
			if (string.IsNullOrEmpty(fileName))
			{
				return null;
			}
			return CEInstanceIndependenceI<CEInstanceSceneChanger>.instance.m_Pool.GetPoolObject(ePatchDataCategory.effect, rootPath, fileName, typeof(GameObject), true, false) as GameObject;
		}
		string fileName2 = System.IO.Path.GetFileName(effPath);
		if (string.IsNullOrEmpty(fileName2))
		{
			return null;
		}
		GameObject fxCache = GameObject.Find("OfflineEffectCache");
		if (fxCache == null)
		{
			fxCache = new GameObject("OfflineEffectCache");
			UnityEngine.Object.DontDestroyOnLoad(fxCache);
		}
		Transform fxSlot = fxCache.transform.Find(fileName2);
		if (fxSlot != null)
		{
			CEWeaponEffect_Tool fxRef = fxSlot.GetComponent<CEWeaponEffect_Tool>();
			if (fxRef != null && fxRef.m_Effect_Start != null)
			{
				return fxRef.m_Effect_Start;
			}
		}
		string path = Application.persistentDataPath + "/OfflineBundle/effects";
		if (fxSlot == null)
		{
			UnityEngine.AssetBundle effectsBundle = null;
			UnityEngine.AssetBundle[] loadedBundles = UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.AssetBundle>();
			if (loadedBundles != null)
			{
				for (int bi = 0; bi < loadedBundles.Length; bi++)
				{
					UnityEngine.AssetBundle candidate = loadedBundles[bi];
					if (candidate != null && (string.Equals(candidate.name, "effects", System.StringComparison.OrdinalIgnoreCase) || candidate.name.EndsWith("/effects", System.StringComparison.OrdinalIgnoreCase) || (string.IsNullOrEmpty(candidate.name) && candidate.Contains(fileName2))))
					{
						effectsBundle = candidate;
						break;
					}
				}
			}
			if (effectsBundle == null && System.IO.File.Exists(path))
			{
				effectsBundle = UnityEngine.AssetBundle.LoadFromFile(path);
			}
			if (effectsBundle != null)
			{
				GameObject gameObject = effectsBundle.LoadAsset(fileName2, typeof(GameObject)) as GameObject;
				// 영구 AssetBundle 핸들을 유지한다(Unload(false) 금지) → 프리팹 간 공유 텍스처/머티리얼/셰이더 중복 제거.
				GameObject fxSlotGo = new GameObject(fileName2);
				fxSlotGo.transform.parent = fxCache.transform;
				CEWeaponEffect_Tool fxSlotRef = fxSlotGo.AddComponent<CEWeaponEffect_Tool>();
				fxSlotRef.m_UseEffect = false;
				fxSlotRef.m_Effect_Start = gameObject;
				if (gameObject != null)
				{
					ParticleSystem[] componentsInChildren = gameObject.GetComponentsInChildren<ParticleSystem>(true);
					for (int i = 0; i < componentsInChildren.Length; i++)
					{
						componentsInChildren[i].playOnAwake = true;
					}
					return gameObject;
				}
			}
		}
		if (effPath.StartsWith("offline_melee") || effPath.StartsWith("offline_shockwave"))
		{
			GameObject gameObject2 = new GameObject("OfflineProjectile");
			CEBattleWeaponMelee cebattleWeaponMelee = gameObject2.AddComponent<CEBattleWeaponMelee>();
			cebattleWeaponMelee.m_AttackDamageTime = new float[]
			{
				0.3f
			};
			cebattleWeaponMelee.m_MoveSpeed = 0f;
			string path2 = Application.persistentDataPath + "/OfflineImg/shockwave07.png";
			if (System.IO.File.Exists(path2))
			{
				Material fxMat = null;
				Transform fxMatSlot = fxCache.transform.Find("__offline_shockwave_mat");
				if (fxMatSlot != null)
				{
					MeshRenderer fxMatHolder = fxMatSlot.GetComponent<MeshRenderer>();
					if (fxMatHolder != null)
					{
						fxMat = fxMatHolder.sharedMaterial;
					}
				}
				if (fxMat == null)
				{
					Shader shockShader = Shader.Find("Particles/Additive");
					if (shockShader != null)
					{
						Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, false);
						texture2D.LoadImage(System.IO.File.ReadAllBytes(path2));
						fxMat = new Material(shockShader);
						fxMat.mainTexture = texture2D;
						GameObject fxMatGo = new GameObject("__offline_shockwave_mat");
						fxMatGo.transform.parent = fxCache.transform;
						MeshRenderer fxMatRenderer = fxMatGo.AddComponent<MeshRenderer>();
						fxMatRenderer.enabled = false;
						fxMatRenderer.sharedMaterial = fxMat;
					}
				}
				if (fxMat != null)
				{
					GameObject gameObject3 = GameObject.CreatePrimitive(PrimitiveType.Quad);
					UnityEngine.Object.Destroy(gameObject3.GetComponent<Collider>());
					gameObject3.transform.parent = gameObject2.transform;
					gameObject3.transform.localPosition = new Vector3(0f, 0.2f, 0f);
					gameObject3.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
					gameObject3.transform.localScale = new Vector3(3f, 3f, 3f);
					gameObject3.GetComponent<MeshRenderer>().sharedMaterial = fxMat;
					UnityEngine.Object.Destroy(gameObject3, 0.5f);
				}
			}
			UnityEngine.Object.Destroy(gameObject2, 3f);
			return gameObject2;
		}
		return null;
	}
