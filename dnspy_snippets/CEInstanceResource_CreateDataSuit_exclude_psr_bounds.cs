// ============================================================================
// CEInstanceResource.CreateDataSuit — 높이 자동정규화 Bounds 에서 ParticleSystemRenderer 제외
//   (CEInstanceResource_CreateDataSuit_cache.cs 및 G1 을 SUPERSEDE 하는 전체 메서드 드롭인)
//   기준: CEInstanceResource.cs:1999-2301 (특히 2104-2118) & CEInstanceResource_CreateDataSuit_cache.cs:168-181
//
// [문제]
//   슈트 프리팹에 idle 파티클(`ParticleSystemRenderer`)이 붙어 있을 때 기존 정규화가
//   `Bounds bounds = componentsInChildren[0].bounds;` 로 시드하고 모든 `Renderer` 를 합산해
//   파티클 바운드가 기체 높이(`bounds.size.y`)를 오염시켜 `1f / y` 스케일이 축소/왜곡된다.
//
// [해결]
//   `CEInstanceResource_CreateDataSuit_cache.cs` 의 CEPool 프리팹/OBJ/텍스처 캐시와
//   G1 `ApplyShader_Suit` 가드를 그대로 유지하면서, 높이 자동정규화 루프의 **시드와 반복문 모두**에서
//   `UnityEngine.ParticleSystemRenderer` 를 건너뛴다(`bool hasBounds = false`,
//   `UnityEngine.Bounds bounds = default(UnityEngine.Bounds)`). 유효한 렌더러 바운드가 있을 때만
//   (`hasBounds && bounds.size.y > 0.0001f`) `1f / bounds.size.y` 를 적용한다.
//   (dnSpy Edit Method 규약에 따라 `UnityEngine.ParticleSystemRenderer`, `UnityEngine.Bounds` 등 풀네임 사용)
//
// [적용]  dnSpy → CEInstanceResource → CreateDataSuit → Edit Method (C#) → 본문 전체 교체
// ============================================================================

public GameObject CreateDataSuit(eResourceSuit_Prefab resourceType, int modelId, int TextureID = 0, int EffectID = 0, bool IsQualityMaterial = false)
{
	string text = "prefab_model";
	if (CEInstance.instance.GetResourceImportType() != eResourceImportType.Patch)
	{
		string text2 = "suit_" + modelId;
		string text3 = string.Empty;
		string str = "suit_" + modelId;
		float num = 0f;
		try
		{
			string text4 = Application.persistentDataPath + "/OfflineTbl/suit_bundle_tbl.xml";
			if (System.IO.File.Exists(text4))
			{
				System.Xml.XmlDocument xmlDocument = new System.Xml.XmlDocument();
				xmlDocument.Load(text4);
				System.Xml.XmlNodeList elementsByTagName = xmlDocument.GetElementsByTagName("suit");
				string b = modelId.ToString();
				int i = 0;
				while (i < elementsByTagName.Count)
				{
					System.Xml.XmlElement xmlElement = elementsByTagName[i] as System.Xml.XmlElement;
					if (xmlElement != null && xmlElement.GetAttribute("model_id") == b)
					{
						string attribute = xmlElement.GetAttribute("bundle");
						if (!string.IsNullOrEmpty(attribute))
						{
							text2 = attribute;
						}
						string attribute2 = xmlElement.GetAttribute("asset");
						if (!string.IsNullOrEmpty(attribute2))
						{
							text3 = attribute2;
						}
						string attribute3 = xmlElement.GetAttribute("texture");
						if (!string.IsNullOrEmpty(attribute3))
						{
							str = attribute3;
						}
						string attribute4 = xmlElement.GetAttribute("scale");
						float num2;
						if (!string.IsNullOrEmpty(attribute4) && float.TryParse(attribute4, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out num2))
						{
							num = num2;
							break;
						}
						break;
					}
					else
					{
						i++;
					}
				}
			}
		}
		catch (System.Exception ex)
		{
			Debug.LogWarning("[SuitReg] parse failed, convention fallback: " + ex.Message);
		}
		CEPool pool = CEInstanceIndependenceI<CEInstanceSceneChanger>.instance.m_Pool;
		try
		{
			string path = Application.persistentDataPath + "/OfflineBundle/" + text2;
			object pooled = pool.GetFindPoolObject(ePatchDataCategory.suit, path + "/", text3);
			GameObject gameObject = pooled as GameObject;
			if (gameObject == null && System.IO.File.Exists(path))
			{
				AssetBundle assetBundle = AssetBundle.LoadFromFile(path);
				if (assetBundle != null)
				{
					if (!string.IsNullOrEmpty(text3))
					{
						gameObject = (assetBundle.LoadAsset(text3, typeof(GameObject)) as GameObject);
					}
					if (gameObject == null)
					{
						UnityEngine.Object[] array = assetBundle.LoadAllAssets(typeof(GameObject));
						if (array != null)
						{
							for (int j = 0; j < array.Length; j++)
							{
								GameObject gameObject2 = array[j] as GameObject;
								if (gameObject2 != null && gameObject2.GetComponentInChildren<Animator>() != null)
								{
									gameObject = gameObject2;
									break;
								}
							}
							if (gameObject == null && array.Length != 0)
							{
								gameObject = (array[0] as GameObject);
							}
						}
					}
					assetBundle.Unload(false);
					if (gameObject != null)
					{
						Debug.Log("[SuitCache] disk " + text2 + " model=" + modelId);
						if (pooled == null)
						{
							pool.AddPoolObject(ePatchDataCategory.suit, path + "/", text3, gameObject, false, false);
						}
					}
				}
			}
			if (gameObject != null)
			{
				GameObject gameObject3 = UnityEngine.Object.Instantiate<GameObject>(gameObject);
				gameObject3.name = "OfflineSuit_" + modelId;
				gameObject3.transform.position = Vector3.zero;
				gameObject3.transform.rotation = Quaternion.identity;
				if (num > 0f)
				{
					gameObject3.transform.localScale = Vector3.one * num;
				}
				else
				{
					gameObject3.transform.localScale = Vector3.one;
					UnityEngine.Renderer[] componentsInChildren = gameObject3.GetComponentsInChildren<UnityEngine.Renderer>();
					if (componentsInChildren != null && componentsInChildren.Length != 0)
					{
						bool hasBounds = false;
						UnityEngine.Bounds bounds = default(UnityEngine.Bounds);
						for (int k = 0; k < componentsInChildren.Length; k++)
						{
							if (componentsInChildren[k] == null || componentsInChildren[k] is UnityEngine.ParticleSystemRenderer)
							{
								continue;
							}
							if (!hasBounds)
							{
								bounds = componentsInChildren[k].bounds;
								hasBounds = true;
							}
							else
							{
								bounds.Encapsulate(componentsInChildren[k].bounds);
							}
						}
						if (hasBounds && bounds.size.y > 0.0001f)
						{
							gameObject3.transform.localScale = Vector3.one * (1f / bounds.size.y);
						}
					}
				}
				if (TextureID != 0 || EffectID != 0)
				{
					try
					{
						this.ApplyShader_Suit(gameObject3, modelId, TextureID, EffectID, IsQualityMaterial);
					}
					catch (System.Exception exG1)
					{
						Debug.LogWarning("[SuitReg] ApplyShader_Suit failed " + modelId + " : " + exG1.Message);
					}
				}
				return gameObject3;
			}
		}
		catch (System.Exception ex2)
		{
			Debug.LogWarning("[OfflineBundle] " + text2 + " load failed, OBJ fallback: " + ex2.Message);
		}
		GameObject gameObject4 = new GameObject("OfflineSuit_" + modelId);
		string path2 = string.Concat(new object[]
		{
			Application.persistentDataPath,
			"/OfflineMesh/",
			modelId,
			".obj"
		});
		if (!System.IO.File.Exists(path2))
		{
			return gameObject4;
		}
		object pooledMesh = pool.GetFindPoolObject(ePatchDataCategory.suit, path2, string.Empty);
		Mesh mesh = pooledMesh as Mesh;
		if (mesh == null)
		{
			System.Collections.Generic.List<Vector3> list = new System.Collections.Generic.List<Vector3>();
			System.Collections.Generic.List<Vector2> list2 = new System.Collections.Generic.List<Vector2>();
			System.Collections.Generic.List<Vector3> list3 = new System.Collections.Generic.List<Vector3>();
			System.Collections.Generic.List<int> list4 = new System.Collections.Generic.List<int>();
			System.Globalization.CultureInfo invariantCulture = System.Globalization.CultureInfo.InvariantCulture;
			char[] separator = new char[]
			{
				' '
			};
			char[] separator2 = new char[]
			{
				'/'
			};
			foreach (string text5 in System.IO.File.ReadAllLines(path2))
			{
				if (text5.Length >= 2)
				{
					char c = text5[0];
					char c2 = text5[1];
					if (c == 'v' && c2 == ' ')
					{
						string[] array3 = text5.Split(separator, System.StringSplitOptions.RemoveEmptyEntries);
						list.Add(new Vector3(float.Parse(array3[1], invariantCulture), float.Parse(array3[2], invariantCulture), float.Parse(array3[3], invariantCulture)));
					}
					else if (c == 'v' && c2 == 't')
					{
						string[] array4 = text5.Split(separator, System.StringSplitOptions.RemoveEmptyEntries);
						list2.Add(new Vector2(float.Parse(array4[1], invariantCulture), float.Parse(array4[2], invariantCulture)));
					}
					else if (c == 'v' && c2 == 'n')
					{
						string[] array5 = text5.Split(separator, System.StringSplitOptions.RemoveEmptyEntries);
						list3.Add(new Vector3(float.Parse(array5[1], invariantCulture), float.Parse(array5[2], invariantCulture), float.Parse(array5[3], invariantCulture)));
					}
					else if (c == 'f' && c2 == ' ')
					{
						string[] array6 = text5.Split(separator, System.StringSplitOptions.RemoveEmptyEntries);
						int item = int.Parse(array6[1].Split(separator2)[0], invariantCulture) - 1;
						int item2 = int.Parse(array6[2].Split(separator2)[0], invariantCulture) - 1;
						int item3 = int.Parse(array6[3].Split(separator2)[0], invariantCulture) - 1;
						list4.Add(item);
						list4.Add(item2);
						list4.Add(item3);
						list4.Add(item);
						list4.Add(item3);
						list4.Add(item2);
					}
				}
			}
			if (list.Count > 0)
			{
				for (int m = 0; m < list.Count; m++)
				{
					Vector3 vector = list[m];
					list[m] = new Vector3(vector.x, vector.z, -vector.y);
				}
				for (int n = 0; n < list3.Count; n++)
				{
					Vector3 vector2 = list3[n];
					list3[n] = new Vector3(vector2.x, vector2.z, -vector2.y);
				}
				Vector3 vector3 = list[0];
				Vector3 vector4 = list[0];
				for (int num3 = 1; num3 < list.Count; num3++)
				{
					Vector3 vector5 = list[num3];
					if (vector5.x < vector3.x)
					{
						vector3.x = vector5.x;
					}
					if (vector5.y < vector3.y)
					{
						vector3.y = vector5.y;
					}
					if (vector5.z < vector3.z)
					{
						vector3.z = vector5.z;
					}
					if (vector5.x > vector4.x)
					{
						vector4.x = vector5.x;
					}
					if (vector5.y > vector4.y)
					{
						vector4.y = vector5.y;
					}
					if (vector5.z > vector4.z)
					{
						vector4.z = vector5.z;
					}
				}
				float num4 = vector4.y - vector3.y;
				float num5 = (num4 > 0.0001f) ? (1f / num4) : 1f;
				float num6 = (vector3.x + vector4.x) * 0.5f;
				float num7 = (vector3.y + vector4.y) * 0.5f;
				float num8 = (vector3.z + vector4.z) * 0.5f;
				for (int num9 = 0; num9 < list.Count; num9++)
				{
					Vector3 vector6 = list[num9];
					list[num9] = new Vector3((vector6.x - num6) * num5, (vector6.y - num7) * num5 + 0.5f, (vector6.z - num8) * num5);
				}
			}
			mesh = new Mesh();
			mesh.vertices = list.ToArray();
			if (list2.Count == list.Count)
			{
				mesh.uv = list2.ToArray();
			}
			mesh.triangles = list4.ToArray();
			if (list3.Count == list.Count)
			{
				mesh.normals = list3.ToArray();
			}
			else
			{
				mesh.RecalculateNormals();
			}
			mesh.RecalculateBounds();
			Debug.Log("[SuitCache] obj " + modelId);
			if (pooledMesh == null)
			{
				pool.AddPoolObject(ePatchDataCategory.suit, path2, string.Empty, mesh, false, false);
			}
		}
		gameObject4.AddComponent<MeshFilter>().sharedMesh = mesh;
		UnityEngine.Renderer renderer = gameObject4.AddComponent<MeshRenderer>();
		Shader shader = Shader.Find("Mobile/Diffuse");
		if (shader == null)
		{
			shader = Shader.Find("Diffuse");
		}
		if (shader == null)
		{
			shader = Shader.Find("Standard");
		}
		if (shader == null)
		{
			shader = Shader.Find("Unlit/Texture");
		}
		Material material = new Material(shader);
		string path3 = Application.persistentDataPath + "/OfflineImg/" + str + ".png";
		object pooledTex = pool.GetFindPoolObject(ePatchDataCategory.suit, path3, string.Empty);
		Texture2D texture2D = pooledTex as Texture2D;
		if (texture2D == null && System.IO.File.Exists(path3))
		{
			texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, true);
			texture2D.LoadImage(System.IO.File.ReadAllBytes(path3));
			texture2D.filterMode = FilterMode.Trilinear;
			texture2D.anisoLevel = 4;
			if (pooledTex == null)
			{
				pool.AddPoolObject(ePatchDataCategory.suit, path3, string.Empty, texture2D, false, false);
			}
		}
		if (texture2D != null)
		{
			material.mainTexture = texture2D;
		}
		renderer.material = material;
		return gameObject4;
	}
	string rootPath = string.Format("s{0}", modelId);
	GameObject gameObject5 = CEInstanceIndependenceI<CEInstanceSceneChanger>.instance.m_Pool.GetPoolObject(ePatchDataCategory.suit, rootPath, text, typeof(GameObject), false, false) as GameObject;
	if (gameObject5 == null)
	{
		string text6 = string.Format("Can not found {0} in s{1}", text, modelId);
		Crittercism.LeaveBreadcrumb(text6);
		Debug.Log(text6);
		return null;
	}
	GameObject gameObject6 = UnityEngine.Object.Instantiate<GameObject>(gameObject5);
	this.ApplyShader_Suit(gameObject6, modelId, TextureID, EffectID, IsQualityMaterial);
	CEUtility.ReattachmentRenderer(gameObject6);
	return gameObject6;
}
