using System.IO;
using UnityEngine;
using UnityEditor;

// MOE/Build Laser Prefab
//
// Builds Assets/laser/laser_beam.prefab to the contract CEBattleWeaponLaser
// expects:
//   * CEBattleWeaponLaser sits on the ROOT (Unit.cs does GetComponent on root)
//   * the beam mesh starts AT the origin and runs along +Z, length 1 at scale 1
//     (Update() writes localScale.z = m_ScaleRate * m_Distance / m_BaseDistance)
//   * cross section is THICKNESS at scale 1 (Update() grows localScale.x/y to 1)
//
// SINGLE BEAM (2026-09-24): the two parallel beams in the reference shot come
// from the suit's TWO FIRE POINTS, not from the prefab. CEWeaponFire spawns
// one laser per CESuitResource.m_ListFirePoint_Normal entry (1184 = Point001 /
// Point002 at the arm-cannon tips), so a twin prefab would draw four beams.
public class BuildLaserPrefab
{
    const string MESH_ASSET = "Assets/laser/laser_beam_crossed.asset";
    const string TEX    = "Assets/laser/laser_beam.png";
    const string MATDIR = "Assets/laser/Materials";
    const string MAT    = "Assets/laser/Materials/laser_beam.mat";
    const string OUT    = "Assets/laser/laser_beam.prefab";
    const string BUNDLE = "effects";
    const string GLOWMAT = "Assets/laser/Materials/laser_glow.mat";
    const string GLOWTEX = "Assets/fx_battle/Texture2D/glow_blue_001.png";
    static readonly Color NEUTRAL_TINT = new Color(0.5f, 0.5f, 0.5f, 0.5f);
    // 2026-11-12: 0.45 -> 0.25. The original laser shot (ref_8) shows a ~0.15-tile white muzzle dot; 0.45 read ~2x big.
    const float  GLOW_SIZE = 0.25f;
    // 2026-11-12: royal-blue tint (H225, S0.25) on the cyan glow_blue_001 (H203) -> the original blue (ref_5/10 H223-231).
    // Saturated, so ColorLaserFx re-hues it for every colour variant.
    static readonly Color GLOW_COL = new Color(0.75f, 0.8125f, 1f, 1f);

    // 1 tile = 1 world unit. The old single beam was 0.18 across and read as a
    // thread; 0.60 per beam, the two arm tips sit ~1.0 apart in battle.
    const float THICKNESS  = 0.60f;
    const float LENGTH     = 1.0f;   // runtime multiplies this by m_ScaleRate

    [MenuItem("MOE/Build Laser Prefab")]
    public static void Build()
    {
        if (!Directory.Exists(MATDIR)) { Directory.CreateDirectory(MATDIR); AssetDatabase.Refresh(); }

        Material mat = LoadOrCreateParticleMaterial(MAT, TEX, "Particles/Additive", NEUTRAL_TINT);
        if (mat == null) return;

        Mesh crossedMesh = LoadOrCreateCrossedBeamMesh();

        // ---- root at origin, identity, so world == root local ----
        GameObject root = new GameObject("laser_beam");
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        // 2-plane crossed laser beam geometry starting at z=0 and extending +Z by LENGTH
        GameObject beam = new GameObject("beam");
        beam.transform.parent = root.transform;
        beam.transform.localPosition = Vector3.zero;
        beam.transform.localRotation = Quaternion.identity;
        beam.transform.localScale = Vector3.one;

        MeshFilter mf = beam.AddComponent<MeshFilter>();
        mf.sharedMesh = crossedMesh;
        MeshRenderer mr = beam.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        Debug.Log("[Laser] 2-plane crossed beam mesh  size=" + Fmt(mr.bounds.size) + "  center=" + Fmt(mr.bounds.center));

        // ---- weapon component on the ROOT ----
        // PlayAnimation ignores the target distance and hardcodes m_Distance = 10:
        // in the original the attack range limit lives only in the data
        // (ability distance_start/end) and the beam is always drawn 10 tiles long.
        //     length = m_ScaleRate * 10 / m_BaseDistance = 10 tiles
        // (2026-09-26: was 4 tiles; restored to the original 10.)
        CEBattleWeaponLaser w = root.AddComponent<CEBattleWeaponLaser>();
        w.m_BaseDistance   = 10f;
        w.m_ScaleRate      = 10f;
        // Update() adds Random.Range(NoiseMin, NoiseMax) to the thickness EVERY frame, so
        // +-0.06 made the beam flicker. 0 = constant thickness (also the class default).
        w.m_NoiseMin       = 0f;
        w.m_NoiseMax       = 0f;
        w.m_TimeDelay      = 0f;
        w.m_TimeReach      = 0.08f;
        w.m_TimeScale      = 0.10f;
        w.m_TimeProceed    = 0.45f;

        // The size ramp is hardcoded in Update(): the Scale phase grows x/y from
        // m_StartThickness up to 1, and the UnActive phase shrinks them 1 -> 0.
        // Holding one size therefore needs these two off the defaults (0.2 / 0.5).
        w.m_StartThickness = 1f;

        // No shrink-away at all. Start() only rewrites m_TimeUnActive when it is
        // <= 0 (it would become 0.1), so a tiny positive survives; the first
        // Update of the UnActive phase already has m_Time > this and destroys the
        // object outright, so the 1 -> 0 scale line never runs.
        w.m_TimeUnActive   = 0.001f;

        AddMuzzleGlow(root);

        // ---- save ----
        PrefabUtility.CreatePrefab(OUT, root);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(OUT, ImportAssetOptions.ForceUpdate);
        AssetImporter ai = AssetImporter.GetAtPath(OUT);
        if (ai != null) { ai.assetBundleName = BUNDLE; ai.SaveAndReimport(); }

        // ---- verify what actually landed on disk ----
        GameObject chk = AssetDatabase.LoadAssetAtPath(OUT, typeof(GameObject)) as GameObject;
        if (chk == null) { Debug.LogError("[Laser] prefab did not save"); return; }
        GameObject inst = (GameObject)Object.Instantiate(chk);
        inst.transform.position = Vector3.zero;
        inst.transform.rotation = Quaternion.identity;
        inst.transform.localScale = Vector3.one;
        CEBattleWeaponLaser vw = inst.GetComponent<CEBattleWeaponLaser>();
        Renderer[] rs = inst.GetComponentsInChildren<MeshRenderer>();
        Bounds all = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) all.Encapsulate(rs[i].bounds);
        float len = all.size.z * vw.m_ScaleRate * 10f / vw.m_BaseDistance;
        Debug.Log("[Laser] SAVED " + OUT
            + "  bundle=" + (ai != null ? ai.assetBundleName : "?")
            + "  weapon on root=" + (vw != null)
            + "  beams=" + rs.Length
            + "  shader=" + rs[0].sharedMaterial.shader.name);
        for (int i = 0; i < rs.Length; i++)
            Debug.Log("[Laser]   " + rs[i].name + "  size=" + Fmt(rs[i].bounds.size) + "  center=" + Fmt(rs[i].bounds.center));
        Debug.Log("[Laser] at scale 1   span X=" + all.size.x.ToString("F3")
            + "   center X=" + all.center.x.ToString("F4") + " (must be 0.0000)"
            + "   z range " + all.min.z.ToString("F4") + " .. " + all.max.z.ToString("F4")
            + "   (near end must be 0.0000)");
        Debug.Log("[Laser] in battle     one beam per fire point, " + THICKNESS.ToString("F2") + "u thick, "
            + "length=" + len.ToString("F2") + "u   (1 tile = 1u)");
        ParticleSystem glow = inst.GetComponentInChildren<ParticleSystem>();
        Debug.Log("[Laser] muzzle glow   " + (glow == null ? "MISSING" : glow.name + " " + glow.simulationSpace
            + " size=" + glow.startSize + " shader=" + glow.GetComponent<ParticleSystemRenderer>().sharedMaterial.shader.name));
        Object.DestroyImmediate(inst);
    }

    // Muzzle glow = child of the weapon root (2026-10-01). It used to be the flare in the
    // separate action effect (1184_beam_attack_action), which runs on its own clock: emission
    // 0.6s + particle life 0.12s, first particle 1/rate late -- while the beam lives
    // Reach 0.08 + Scale 0.10 + Proceed 0.45s and is then Destroy()ed. As a child of the beam it
    // is created and destroyed in the same frames as the beam.
    //   * World simulation + Local scaling: the root's localScale is animated by the weapon
    //     (Start sets z = 0, Reach grows z to 10), so the glow must not inherit it.
    //   * burst 1 at t=0 so it shows on the beam's first frame, then rate 40 x life 0.12 with
    //     random rotation = the same shimmer as the old flare.
    //   * duration 1.0s, not looping: longer than the beam at any frame rate, and if the weapon
    //     ever failed to destroy itself the glow still stops on its own.
    //   * Particles/Additive, not Mobile/Particles/Additive: weapon instances go through
    //     CEUtility.ReattachmentRenderer (Shader.Find with no null check); the beam's own shader
    //     is known to resolve there. Tint 0.5 = x1, same colour as the Mobile variant.
    static void AddMuzzleGlow(GameObject root)
    {
        Material m = LoadOrCreateParticleMaterial(GLOWMAT, GLOWTEX, "Particles/Additive", NEUTRAL_TINT);
        if (m == null) return;

        GameObject go = new GameObject("muzzle_glow");
        go.transform.parent = root.transform;
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.loop = false;
        ps.playOnAwake = true;
        ps.startLifetime = 0.12f;
        ps.startSpeed = 0f;
        ps.startSize = GLOW_SIZE;
        ps.startColor = GLOW_COL;
        ps.maxParticles = 16;
        ps.simulationSpace = ParticleSystemSimulationSpace.World;
        SerializedObject so = new SerializedObject(ps);
        so.FindProperty("lengthInSec").floatValue = 1f;
        so.FindProperty("scalingMode").intValue = 1;   // Local
        so.FindProperty("InitialModule.startRotation.minMaxState").intValue = 3;
        so.FindProperty("InitialModule.startRotation.scalar").floatValue = 6.2831853f;
        so.FindProperty("InitialModule.startRotation.minCurve").animationCurveValue = AnimationCurve.Linear(0f, 0f, 1f, 0f);
        so.FindProperty("InitialModule.startRotation.maxCurve").animationCurveValue = AnimationCurve.Linear(0f, 1f, 1f, 1f);
        so.ApplyModifiedProperties();

        ParticleSystem.EmissionModule em = ps.emission;
        em.enabled = true;
        em.rate = new ParticleSystem.MinMaxCurve(40f);
        em.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 1) });
        ParticleSystem.ShapeModule shp = ps.shape;
        shp.enabled = false;

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = m;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.maxParticleSize = 1f;
    }

    static Material LoadOrCreateParticleMaterial(string matPath, string texPath, string shaderName, Color tint)
    {
        Shader sh = Shader.Find(shaderName);
        if (sh == null) { Debug.LogError("[Laser] Shader not found: " + shaderName); return null; }

        string dir = Path.GetDirectoryName(matPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) { Directory.CreateDirectory(dir); AssetDatabase.Refresh(); }

        Material m = AssetDatabase.LoadAssetAtPath(matPath, typeof(Material)) as Material;
        if (m == null)
        {
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, matPath);
        }
        m.shader = sh;
        Texture2D tex = AssetDatabase.LoadAssetAtPath(texPath, typeof(Texture2D)) as Texture2D;
        if (tex != null) m.mainTexture = tex;
        else Debug.LogWarning("[Laser] texture missing: " + texPath);
        if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", tint);
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssets();
        return m;
    }

    // 2-plane crossed laser beam geometry (horizontal XZ + vertical YZ, double-sided).
    static Mesh LoadOrCreateCrossedBeamMesh()
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath(MESH_ASSET, typeof(Mesh)) as Mesh;
        if (mesh == null)
        {
            mesh = new Mesh();
            mesh.name = "laser_beam_crossed";
            AssetDatabase.CreateAsset(mesh, MESH_ASSET);
        }

        float h = THICKNESS * 0.5f;
        float L = LENGTH;
        Vector3[] verts = new Vector3[]
        {
            // Plane 1: horizontal XZ (y = 0) front + back
            new Vector3(-h, 0f, 0f), new Vector3( h, 0f, 0f), new Vector3( h, 0f, L), new Vector3(-h, 0f, L),
            new Vector3(-h, 0f, 0f), new Vector3( h, 0f, 0f), new Vector3( h, 0f, L), new Vector3(-h, 0f, L),
            // Plane 2: vertical YZ (x = 0) front + back
            new Vector3(0f, -h, 0f), new Vector3(0f,  h, 0f), new Vector3(0f,  h, L), new Vector3(0f, -h, L),
            new Vector3(0f, -h, 0f), new Vector3(0f,  h, 0f), new Vector3(0f,  h, L), new Vector3(0f, -h, L),
        };
        Vector2[] uvs = new Vector2[]
        {
            new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f),
            new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f),
            new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f),
            new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f),
        };
        int[] tris = new int[]
        {
            0, 1, 2,  0, 2, 3,
            4, 6, 5,  4, 7, 6,
            8, 9, 10, 8, 10, 11,
            12, 14, 13, 12, 15, 14,
        };

        mesh.Clear();
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssets();
        return mesh;
    }

    static string Fmt(Vector3 v)
    {
        return "(" + v.x.ToString("F4") + ", " + v.y.ToString("F4") + ", " + v.z.ToString("F4") + ")";
    }
}
