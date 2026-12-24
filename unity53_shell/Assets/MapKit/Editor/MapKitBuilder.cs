// ============================================================================
// MOE > Build Map Env (kit01)  -  battle map background bundle "map_env_kit01"
// ============================================================================
// Battle maps were scene bundles from the dead CDN (CEInstanceResource.LoadBattleMap);
// offline the grid/spawns/triggers are synthesized in CEMapStartBattle.InitMapData and
// this bundle adds only the VISUALS: one prefab instantiated under OfflineMapRoot.
//
// Frame contract (= synth MapNav): 1 unit = 1 tile, tile (x,z) centered at (x,0,z),
// playable grid 0..8. Units stand at y=0 and the range quads sit at y=0/+0.02/+0.03,
// so every surface here stays below 0 (floor -0.05). No colliders (taps must hit tiles),
// layer 2.
// Look: ONE atlas (mecha_build/map_kit/make_atlas.py, cell indices below) in two
// materials - opaque Unlit/Texture (crops of the panel templates in assets/Texture2D)
// + Particles/Additive (original glow textures). Restyle = change a cell, geometry stays.
//
// batchmode:
//   Unity.exe -batchmode -quit -projectPath <proj> -executeMethod MapKitBuilder.Run -logFile <log>
// out: AssetBundlesAndroid_map/map_env_kit01 + _preview_map/*.png
// ============================================================================
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class MapKitBuilder
{
	const string DIR = "Assets/MapKit";
	const string NAME = "map_env_kit01";
	const string OUT = "AssetBundlesAndroid_map";
	const string PREVIEW = "_preview_map";

	// atlas cells (make_atlas.py)
	const int FLOOR_A = 0, WALK_TOP = 4, WALK_SIDE = 5, RACK_FRONT = 6, RACK_TOP = 7, RACK_SIDE = 8,
		PYLON = 9, PIT_FLOOR = 10, PIT_WALL = 11, SKIRT = 12, TARGET_PAD = 13, BEACON_TOP = 14,
		GRID_LINE = 56, CURTAIN = 57, BEAM = 58, DISC = 59;
	const int CELLS = 8;

	const float FLOOR_Y = -0.05f, DECAL_Y = -0.03f, GRID_Y = -0.012f, PIT_Y = -0.6f, SKIRT_Y = -1.5f, CURTAIN_H = 0.4f;

	// 15x15 around the 9x9 playable grid: row 0 = z 11 ... row 14 = z -3, col 0 = x -3.
	// '.' floor  '#' rack  'p' pit  'B' beacon 2x2 (floor under it)
	static readonly string[] MAP = new string[]
	{
		"pp##..ppp..##pp",
		"pp#BB.ppp...#pp",
		"p..BB.........#",
		"##...........##",
		"#.............#",
		"pp...........pp",
		"pp...........pp",
		"pp.............",
		"#............BB",
		"#............BB",
		"pp............#",
		"pp...........pp",
		"#...ppp.......p",
		"##..ppp..##..pp",
		"pp#.ppp..##.ppp",
	};
	const int X0 = -3, Z0 = 11;   // tile of MAP[0][0]

	// lavender walkway strips along tile edges (polyline corners, tile units)
	static readonly Vector2[][] WALKS = new Vector2[][]
	{
		new Vector2[] { new Vector2(-2.5f, 7.5f), new Vector2(3.5f, 7.5f), new Vector2(3.5f, 4.5f) },
		new Vector2[] { new Vector2(5.5f, -2.5f), new Vector2(5.5f, 1.5f), new Vector2(10.5f, 1.5f) },
		new Vector2[] { new Vector2(8.5f, 10.5f), new Vector2(8.5f, 5.5f), new Vector2(11.5f, 5.5f) },
	};

	class Buf
	{
		public List<Vector3> v = new List<Vector3>();
		public List<Vector2> uv = new List<Vector2>();
		public List<int> t = new List<int>();

		// corners o, o+u, o+u+v, o+v; front face = the side where u is right and v is up
		public void Quad(Vector3 o, Vector3 u, Vector3 w, int cell, bool rotUV)
		{
			int b = v.Count;
			v.Add(o); v.Add(o + u); v.Add(o + u + w); v.Add(o + w);
			float pad = 2f / (256f * CELLS);   // stay off the neighbour cell (bilinear/mips)
			float c0 = (cell % CELLS) / (float)CELLS + pad, c1 = (cell % CELLS + 1) / (float)CELLS - pad;
			float r1 = 1f - (cell / CELLS) / (float)CELLS - pad, r0 = 1f - (cell / CELLS + 1) / (float)CELLS + pad;
			if (!rotUV) { uv.Add(new Vector2(c0, r0)); uv.Add(new Vector2(c1, r0)); uv.Add(new Vector2(c1, r1)); uv.Add(new Vector2(c0, r1)); }
			else { uv.Add(new Vector2(c0, r1)); uv.Add(new Vector2(c0, r0)); uv.Add(new Vector2(c1, r0)); uv.Add(new Vector2(c1, r1)); }
			t.Add(b); t.Add(b + 3); t.Add(b + 2);
			t.Add(b); t.Add(b + 2); t.Add(b + 1);
		}

		public void Top(float x0, float z0, float x1, float z1, float y, int cell, bool rotUV)
		{
			Quad(new Vector3(x0, y, z0), new Vector3(x1 - x0, 0, 0), new Vector3(0, 0, z1 - z0), cell, rotUV);
		}

		// outward-facing vertical walls of the box x0..x1, z0..z1, y0..y1 (no bottom)
		public void Sides(float x0, float z0, float x1, float z1, float y0, float y1, int cellZ, int cellX)
		{
			Vector3 h = new Vector3(0, y1 - y0, 0);
			Quad(new Vector3(x0, y0, z0), new Vector3(x1 - x0, 0, 0), h, cellZ, false);   // -Z
			Quad(new Vector3(x1, y0, z1), new Vector3(x0 - x1, 0, 0), h, cellZ, false);   // +Z
			Quad(new Vector3(x1, y0, z0), new Vector3(0, 0, z1 - z0), h, cellX, false);   // +X
			Quad(new Vector3(x0, y0, z1), new Vector3(0, 0, z0 - z1), h, cellX, false);   // -X
		}

		public void Box(float cx, float cz, float sx, float sz, float y0, float y1, int top, int sideZ, int sideX)
		{
			float x0 = cx - sx / 2, x1 = cx + sx / 2, z0 = cz - sz / 2, z1 = cz + sz / 2;
			Top(x0, z0, x1, z1, y1, top, false);
			Sides(x0, z0, x1, z1, y0, y1, sideZ, sideX);
		}

		public Mesh ToMesh(string name)
		{
			Mesh m = new Mesh();
			m.name = name;
			m.vertices = v.ToArray();
			m.uv = uv.ToArray();
			m.triangles = t.ToArray();
			m.RecalculateNormals();
			m.RecalculateBounds();
			return m;
		}
	}

	static char At(int x, int z)
	{
		int r = Z0 - z, c = x - X0;
		if (r < 0 || r >= MAP.Length || c < 0 || c >= MAP[r].Length) return ' ';
		return MAP[r][c];
	}

	[MenuItem("MOE/Build Map Env (kit01)")]
	public static void Run()
	{
		string atlasPath = DIR + "/atlas_kit01.png";
		TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(atlasPath);
		ti.textureType = TextureImporterType.Advanced;
		ti.wrapMode = TextureWrapMode.Clamp;
		ti.mipmapEnabled = true;
		ti.filterMode = FilterMode.Trilinear;
		ti.anisoLevel = 4;
		ti.maxTextureSize = 2048;
		ti.textureFormat = TextureImporterFormat.AutomaticCompressed;
		ti.SaveAndReimport();
		Texture2D atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(atlasPath);

		Material opaque = SaveMat(new Material(Shader.Find("Unlit/Texture")), atlas, DIR + "/kit01_opaque.mat");
		Material glowM = new Material(Shader.Find("Particles/Additive"));
		glowM.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));   // 2 x tint x tex = tex
		Material glow = SaveMat(glowM, atlas, DIR + "/kit01_glow.mat");

		Buf o = new Buf(), g = new Buf();
		System.Random rnd = new System.Random(11);
		int[] floorVar = new int[] { FLOOR_A, FLOOR_A, FLOOR_A, FLOOR_A, 1, 2, 3 };

		for (int r = 0; r < MAP.Length; r++)
		{
			for (int c = 0; c < MAP[r].Length; c++)
			{
				int x = X0 + c, z = Z0 - r;
				char k = MAP[r][c];
				float x0 = x - 0.5f, x1 = x + 0.5f, z0 = z - 0.5f, z1 = z + 0.5f;
				bool playable = x >= 0 && x <= 8 && z >= 0 && z <= 8;
				if (playable && k != '.') Debug.LogError("[MapKit] playable tile " + x + "," + z + " is '" + k + "' - visuals would lie about the grid");
				if (k == '.' || k == 'B')
				{
					int fv = floorVar[rnd.Next(floorVar.Length)];
					if (playable && fv == 3) fv = FLOOR_A;   // red accent reads as a hazard: decor ring only
					o.Top(x0, z0, x1, z1, FLOOR_Y, fv, rnd.Next(2) == 0);
				}
				else if (k == '#')
				{
					float h = 1.0f + (float)rnd.NextDouble() * 0.9f;
					o.Box(x, z, 0.92f, 0.92f, FLOOR_Y, h, RACK_TOP, RACK_FRONT, RACK_SIDE);
					o.Top(x0, z0, x1, z1, FLOOR_Y - 0.001f, FLOOR_A, false);   // gap between racks
				}
				else if (k == 'p')
				{
					o.Top(x0, z0, x1, z1, PIT_Y, PIT_FLOOR, false);
					Vector3 h = new Vector3(0, FLOOR_Y - PIT_Y, 0);
					// pit walls face INTO the pit; a cyan curtain (common_obs_006) rises from the rim
					Vector3 cu = new Vector3(0, CURTAIN_H, 0);
					if (At(x, z + 1) != 'p') { o.Quad(new Vector3(x0, PIT_Y, z1), new Vector3(1, 0, 0), h, PIT_WALL, false); g.Quad(new Vector3(x0, FLOOR_Y, z1), new Vector3(1, 0, 0), cu, CURTAIN, false); }
					if (At(x, z - 1) != 'p') { o.Quad(new Vector3(x1, PIT_Y, z0), new Vector3(-1, 0, 0), h, PIT_WALL, false); g.Quad(new Vector3(x1, FLOOR_Y, z0), new Vector3(-1, 0, 0), cu, CURTAIN, false); }
					if (At(x + 1, z) != 'p') { o.Quad(new Vector3(x1, PIT_Y, z1), new Vector3(0, 0, -1), h, PIT_WALL, false); g.Quad(new Vector3(x1, FLOOR_Y, z1), new Vector3(0, 0, -1), cu, CURTAIN, false); }
					if (At(x - 1, z) != 'p') { o.Quad(new Vector3(x0, PIT_Y, z0), new Vector3(0, 0, 1), h, PIT_WALL, false); g.Quad(new Vector3(x0, FLOOR_Y, z0), new Vector3(0, 0, 1), cu, CURTAIN, false); }
				}
				// platform skirt where the map ends
				float top = k == 'p' ? PIT_Y : FLOOR_Y;
				Vector3 sk = new Vector3(0, top - SKIRT_Y, 0);
				if (At(x, z - 1) == ' ') o.Quad(new Vector3(x0, SKIRT_Y, z0), new Vector3(1, 0, 0), sk, SKIRT, false);
				if (At(x, z + 1) == ' ') o.Quad(new Vector3(x1, SKIRT_Y, z1), new Vector3(-1, 0, 0), sk, SKIRT, false);
				if (At(x + 1, z) == ' ') o.Quad(new Vector3(x1, SKIRT_Y, z0), new Vector3(0, 0, 1), sk, SKIRT, false);
				if (At(x - 1, z) == ' ') o.Quad(new Vector3(x0, SKIRT_Y, z1), new Vector3(0, 0, -1), sk, SKIRT, false);
				if (playable) g.Top(x0, z0, x1, z1, GRID_Y, GRID_LINE, false);
			}
		}

		// walkways: 1-tile segments so the texture never stretches
		foreach (Vector2[] line in WALKS)
		{
			for (int i = 0; i + 1 < line.Length; i++)
			{
				Vector2 a = line[i], b = line[i + 1];
				bool alongX = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.y - a.y);
				float len = alongX ? Mathf.Abs(b.x - a.x) : Mathf.Abs(b.y - a.y);
				float s = alongX ? Mathf.Sign(b.x - a.x) : Mathf.Sign(b.y - a.y);
				for (float d = 0; d < len - 0.01f; d += 1f)
				{
					float p0 = (alongX ? a.x : a.y) + s * d, p1 = p0 + s * Mathf.Min(1f, len - d);
					float lo = Mathf.Min(p0, p1) - 0.15f, hi = Mathf.Max(p0, p1) + 0.15f;   // overlap at corners
					if (alongX) { o.Top(lo, a.y - 0.15f, hi, a.y + 0.15f, DECAL_Y, WALK_TOP, false); o.Sides(lo, a.y - 0.15f, hi, a.y + 0.15f, FLOOR_Y, DECAL_Y, WALK_SIDE, WALK_SIDE); }
					else { o.Top(a.x - 0.15f, lo, a.x + 0.15f, hi, DECAL_Y, WALK_TOP, true); o.Sides(a.x - 0.15f, lo, a.x + 0.15f, hi, FLOOR_Y, DECAL_Y, WALK_SIDE, WALK_SIDE); }
				}
			}
		}

		// target pad decal on the grid centre
		o.Top(3f, 3f, 5f, 5f, DECAL_Y, TARGET_PAD, false);

		// beacons: base + 4 pylons + glow disc + crossed light beam
		foreach (Vector2 bc in new Vector2[] { new Vector2(0.5f, 9.5f), new Vector2(9.5f, 2.5f) })
		{
			o.Box(bc.x, bc.y, 1.8f, 1.8f, FLOOR_Y, 0.12f, BEACON_TOP, PYLON, PYLON);
			foreach (Vector2 off in new Vector2[] { new Vector2(-0.72f, -0.72f), new Vector2(0.72f, -0.72f), new Vector2(0.72f, 0.72f), new Vector2(-0.72f, 0.72f) })
				o.Box(bc.x + off.x, bc.y + off.y, 0.22f, 0.22f, 0.12f, 1.3f, PYLON, PYLON, PYLON);
			g.Top(bc.x - 0.8f, bc.y - 0.8f, bc.x + 0.8f, bc.y + 0.8f, 0.14f, DISC, false);
			g.Quad(new Vector3(bc.x - 0.7f, 0.14f, bc.y), new Vector3(1.4f, 0, 0), new Vector3(0, 5f, 0), BEAM, false);
			g.Quad(new Vector3(bc.x, 0.14f, bc.y - 0.7f), new Vector3(0, 0, 1.4f), new Vector3(0, 5f, 0), BEAM, false);
		}

		Mesh om = SaveMesh(o.ToMesh(NAME + "_opaque"), DIR + "/" + NAME + "_opaque.asset");
		Mesh gm = SaveMesh(g.ToMesh(NAME + "_glow"), DIR + "/" + NAME + "_glow.asset");

		EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		GameObject root = new GameObject(NAME);
		Part(root, "opaque", om, opaque);
		Part(root, "glow", gm, glow);
		foreach (Transform tr in root.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = 2;   // Ignore Raycast
		string prefabPath = DIR + "/" + NAME + ".prefab";
		PrefabUtility.CreatePrefab(prefabPath, root);
		Debug.Log("[MapKit] opaque verts=" + om.vertexCount + " tris=" + om.triangles.Length / 3 + "  glow verts=" + gm.vertexCount);

		Preview(root);

		if (!Directory.Exists(OUT)) Directory.CreateDirectory(OUT);
		AssetBundleBuild ab = new AssetBundleBuild();
		ab.assetBundleName = NAME;
		ab.assetNames = new string[] { prefabPath };
		BuildPipeline.BuildAssetBundles(OUT, new AssetBundleBuild[] { ab },
			BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.Android);
		Debug.Log("[MapKit] DONE -> " + Path.GetFullPath(Path.Combine(OUT, NAME)));
	}

	static void Part(GameObject root, string name, Mesh mesh, Material mat)
	{
		GameObject go = new GameObject(name);
		go.transform.SetParent(root.transform, false);
		go.AddComponent<MeshFilter>().sharedMesh = mesh;
		MeshRenderer mr = go.AddComponent<MeshRenderer>();
		mr.sharedMaterial = mat;
		mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		mr.receiveShadows = false;
		mr.useLightProbes = false;
		mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
	}

	static Material SaveMat(Material m, Texture2D tex, string path)
	{
		m.mainTexture = tex;
		AssetDatabase.DeleteAsset(path);
		AssetDatabase.CreateAsset(m, path);
		return m;
	}

	static Mesh SaveMesh(Mesh m, string path)
	{
		AssetDatabase.DeleteAsset(path);
		AssetDatabase.CreateAsset(m, path);
		return m;
	}

	// battle camera (Battle.unity): perspective FOV 20, pitch 45, distance ~17, yaw 45 (+90 steps)
	static void Preview(GameObject root)
	{
		if (!Directory.Exists(PREVIEW)) Directory.CreateDirectory(PREVIEW);
		// unit stand-ins on the synth spawns (players x=2, enemies x=6), ~1.2 tall
		int[] pz = new int[] { 4, 3, 5, 2 };
		foreach (int z in pz) StandIn(new Vector3(2, 0, z), new Color(0.3f, 0.6f, 1f));
		for (int z = 3; z <= 5; z++) StandIn(new Vector3(6, 0, z), new Color(1f, 0.35f, 0.3f));
		Shot("battle_default", new Vector3(4, 0, 4), 45f, 45f, 17f);
		Shot("battle_rot135_close", new Vector3(3, 0, 4), 135f, 45f, 12f);
		Shot("overview", new Vector3(4, 0, 4), 45f, 60f, 40f);
	}

	static void StandIn(Vector3 p, Color c)
	{
		GameObject s = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
		s.transform.position = p + new Vector3(0, 0.6f, 0);
		s.transform.localScale = new Vector3(0.5f, 0.6f, 0.5f);
		Material m = new Material(Shader.Find("Unlit/Color"));
		m.color = c;
		s.GetComponent<Renderer>().sharedMaterial = m;
	}

	static void Shot(string name, Vector3 pivot, float yaw, float pitch, float dist)
	{
		GameObject cg = new GameObject("cam");
		Camera cam = cg.AddComponent<Camera>();
		cam.fieldOfView = 20f;
		cam.nearClipPlane = 0.3f;
		cam.farClipPlane = 1000f;
		cam.clearFlags = CameraClearFlags.SolidColor;
		cam.backgroundColor = Color.black;
		Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
		cg.transform.rotation = rot;
		cg.transform.position = rot * new Vector3(0, 0, -dist) + pivot;
		RenderTexture rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
		cam.targetTexture = rt;
		cam.Render();
		RenderTexture.active = rt;
		Texture2D tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
		tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
		tex.Apply();
		RenderTexture.active = null;
		cam.targetTexture = null;
		File.WriteAllBytes(Path.Combine(PREVIEW, name + ".png"), tex.EncodeToPNG());
		Object.DestroyImmediate(cg);
		Object.DestroyImmediate(rt);
	}
}
