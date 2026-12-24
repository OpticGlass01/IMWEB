using System.IO;
using UnityEngine;
using UnityEditor;

// MOE/Build Missile Prefab
//
// Rebuilds Assets/missile/missile_02.prefab from the FBX every time, so
// remodelling in Blender never requires touching the prefab by hand:
//   * picks the densest mesh in the file and drops everything else
//     (a reference plane or a Light exported alongside it would otherwise
//     come in as extra GameObjects)
//   * finds the missile long axis and turns it onto +Z, which is the
//     direction CEBattleWeaponMissile.FixedUpdate points along travel
//   * works out which end is the nose from the cross-section radius and
//     flips 180 if it came out backwards
//   * scales UNIFORMLY to LENGTH and recentres the mesh on the pivot, so the
//     Blender working size and the FBX Scale Factor stop mattering
public class BuildMissilePrefab
{
    const string FBX     = "Assets/missile/missile_02.fbx";
    const string OUT     = "Assets/missile/missile_02.prefab";
    const string MAT     = "Assets/missile/Materials/missile_02.mat";
    const string TEX     = "Assets/missile/missile_02.png";
    // Flame glued to the tail (see AddExhaust). back fire02 = the original enemy
    // booster plume, a 128x32 strip of four 32x32 frames.
    const string FLAMEMAT = "Assets/missile/Materials/missile_flame.mat";
    const string FLAMETEX = "Assets/fx_battle/Texture2D/back fire02.png";
    const int    FLAME_TILES_X = 4;
    const float  FLAME_WIDTH  = 0.30f;   // quad width; the plume fills ~1/3 of a frame's height
    const float  FLAME_LENGTH = 0.42f;   // quad length behind the tail (original shot: plume ~0.75x body)
    const float  FLAME_LOOP   = 0.2f;    // one sprite per loop, alive for the whole loop
    const string BUNDLE  = "effects";

    // 1 tile = 1 world unit (MapNav tileSize = tileSpacing = 1).
    // 0.300 read as too small, 0.900 as too big.
    const float LENGTH = 0.5f;

    // Weapon preset. Used to seed a brand new prefab, and restorable at any time
    // from MOE/Reset Missile Weapon Values -- an existing prefab keeps whatever
    // the Inspector last set, so a rebuild never clobbers hand tuning.
    //   RNDX 0     no sideways spread -> straight line to the target
    //   RNDY 0     no random kick (2026-09-26): the arc now comes from the 424 fire
    //              points' own forward (near-vertical, mirrored, see Fix424FirePoints),
    //              so both missiles of a volley fly as one symmetric pair
    //   SPEED 8    ~0.4s over a 3-tile shot
    //   STRENGTH 3 saturates the distance/2 clamp -> highest arc the engine allows
    const int   SEED_FIRECOUNT = 1;
    const float SEED_PROCEED   = 1f;
    const float SEED_RNDX      = 0f;
    const float SEED_RNDY      = 0f;
    const float SEED_SPEED     = 8f;
    const float SEED_STRENGTH  = 3f;

    [MenuItem("MOE/Reset Missile Weapon Values")]
    static void ResetWeaponValues()
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath(OUT, typeof(GameObject)) as GameObject;
        if (asset == null) { Debug.LogError("[Missile] prefab not found: " + OUT); return; }
        CEBattleWeaponMissile w = asset.GetComponent<CEBattleWeaponMissile>();
        if (w == null) { Debug.LogError("[Missile] prefab has no CEBattleWeaponMissile"); return; }
        Debug.Log("[Missile] was  FireCount=" + w.m_FireCount + "  ProceedTime=" + w.m_FireProceedTime
            + "  AngleRandom=" + w.m_FireAngleRandomX + "/" + w.m_FireAngleRandomY
            + "  Speed=" + w.m_Speed + "  FireStrength=" + w.m_FireStrength);
        w.m_FireCount        = SEED_FIRECOUNT;
        w.m_FireProceedTime  = SEED_PROCEED;
        w.m_FireAngleRandomX = SEED_RNDX;
        w.m_FireAngleRandomY = SEED_RNDY;
        w.m_Speed            = SEED_SPEED;
        w.m_FireStrength     = SEED_STRENGTH;
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(OUT, ImportAssetOptions.ForceUpdate);

        GameObject chk = AssetDatabase.LoadAssetAtPath(OUT, typeof(GameObject)) as GameObject;
        CEBattleWeaponMissile v = chk.GetComponent<CEBattleWeaponMissile>();
        Debug.Log("[Missile] now  FireCount=" + v.m_FireCount + "  ProceedTime=" + v.m_FireProceedTime
            + "  AngleRandom=" + v.m_FireAngleRandomX + "/" + v.m_FireAngleRandomY
            + "  Speed=" + v.m_Speed + "  FireStrength=" + v.m_FireStrength);
    }

    [MenuItem("MOE/Build Missile Prefab")]
    public static void Build()
    {
        GameObject src = AssetDatabase.LoadAssetAtPath(FBX, typeof(GameObject)) as GameObject;
        if (src == null) { Debug.LogError("[Missile] FBX not found: " + FBX); return; }

        // Carry the weapon tuning across a rebuild. Once the prefab exists the
        // numbers belong to whoever last touched them in the Inspector, and this
        // menu rebuilds the prefab from scratch -- without this the seeds below
        // would silently overwrite hand-tuned values every time.
        int   sFireCount = SEED_FIRECOUNT;
        float sProceed = SEED_PROCEED, sRndX = SEED_RNDX, sRndY = SEED_RNDY;
        float sSpeed = SEED_SPEED, sStrength = SEED_STRENGTH;
        bool  carried = false;
        GameObject prevAsset = AssetDatabase.LoadAssetAtPath(OUT, typeof(GameObject)) as GameObject;
        if (prevAsset != null)
        {
            CEBattleWeaponMissile pw = prevAsset.GetComponent<CEBattleWeaponMissile>();
            if (pw != null)
            {
                sFireCount = pw.m_FireCount;
                sProceed   = pw.m_FireProceedTime;
                sRndX      = pw.m_FireAngleRandomX;
                sRndY      = pw.m_FireAngleRandomY;
                sSpeed     = pw.m_Speed;
                sStrength  = pw.m_FireStrength;
                carried    = true;
            }
        }

        GameObject root = new GameObject("missile_02");
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        GameObject model = (GameObject)Object.Instantiate(src);
        model.name = "missile_02";
        model.transform.parent = root.transform;
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        // ---- keep only the densest mesh ----
        MeshFilter[] mfs = model.GetComponentsInChildren<MeshFilter>(true);
        MeshFilter keep = null;
        for (int i = 0; i < mfs.Length; i++)
        {
            if (mfs[i].sharedMesh == null) continue;
            if (keep == null || mfs[i].sharedMesh.vertexCount > keep.sharedMesh.vertexCount) keep = mfs[i];
        }
        if (keep == null) { Debug.LogError("[Missile] no mesh in FBX"); Object.DestroyImmediate(root); return; }
        Debug.Log("[Missile] meshes in FBX = " + mfs.Length + ", keeping " + keep.name + " with " + keep.sharedMesh.vertexCount + " verts");
        for (int i = 0; i < mfs.Length; i++)
            if (mfs[i] != keep) Object.DestroyImmediate(mfs[i].gameObject);
        Light[] lights = model.GetComponentsInChildren<Light>(true);
        for (int i = 0; i < lights.Length; i++) Object.DestroyImmediate(lights[i].gameObject);
        Animator[] anims = model.GetComponentsInChildren<Animator>(true);
        for (int i = 0; i < anims.Length; i++) Object.DestroyImmediate(anims[i]);
        Collider[] cols = model.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++) Object.DestroyImmediate(cols[i]);

        // The .mat was auto-created when the OLD fbx was imported. The new fbx
        // carries no material slots at all, so nothing refreshes it any more --
        // own it here instead of trusting whatever the importer left behind.
        MeshRenderer mr = keep.GetComponent<MeshRenderer>();
        // Unlit (2026-09-26): battle lighting is tuned for the toon-shaded suits and
        // blew the lit Mobile/Diffuse body (texture grey ~175) out to white. The game
        // itself swaps Mobile/Diffuse for Mobile/Unlit on battle objects
        // (CEManagerBattle), so an unlit body is what reads correctly there.
        Shader bodySh = Shader.Find("Unlit/Texture");
        if (bodySh == null) bodySh = Shader.Find("Mobile/Diffuse");
        Material mat = AssetDatabase.LoadAssetAtPath(MAT, typeof(Material)) as Material;
        if (mat == null)
        {
            if (!Directory.Exists("Assets/missile/Materials"))
            { Directory.CreateDirectory("Assets/missile/Materials"); AssetDatabase.Refresh(); }
            mat = new Material(bodySh);
            AssetDatabase.CreateAsset(mat, MAT);
        }
        if (bodySh != null) mat.shader = bodySh;
        Texture bodyTex = AssetDatabase.LoadAssetAtPath(TEX, typeof(Texture)) as Texture;
        if (bodyTex == null) Debug.LogError("[Missile] body texture missing: " + TEX);
        else mat.mainTexture = bodyTex;
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        if (mr != null) mr.sharedMaterials = new Material[] { mat };
        Debug.Log("[Missile] material " + MAT + "  shader=" + mat.shader.name
            + "  mainTexture=" + (mat.mainTexture == null ? "NULL" : mat.mainTexture.name));

        Transform mt = keep.transform;
        Bounds w0 = mr.bounds;
        Debug.Log("[Missile] as imported  size=" + Fmt(w0.size) + "  center=" + Fmt(w0.center));

        // ---- long axis -> +Z ----
        int axis = 2;
        if (w0.size.x >= w0.size.y && w0.size.x >= w0.size.z) axis = 0;
        else if (w0.size.y >= w0.size.x && w0.size.y >= w0.size.z) axis = 1;
        Vector3 euler = Vector3.zero;
        if (axis == 0) euler = new Vector3(0f, -90f, 0f);
        else if (axis == 1) euler = new Vector3(90f, 0f, 0f);
        model.transform.localRotation = Quaternion.Euler(euler);
        Debug.Log("[Missile] long axis = " + "XYZ"[axis] + "  -> child rotation " + Fmt(euler));

        // ---- which end is the nose? thinner cross-section wins ----
        if (NoseIsAtNegativeZ(keep, mt))
        {
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation;
            Debug.Log("[Missile] nose pointed -Z, flipped 180 about Y");
        }
        else Debug.Log("[Missile] nose already points +Z");

        // ---- uniform scale to LENGTH, then recentre on the pivot ----
        Bounds w1 = mr.bounds;
        float s = (w1.size.z > 0.000001f) ? LENGTH / w1.size.z : 1f;
        model.transform.localScale = model.transform.localScale * s;
        Bounds w2 = mr.bounds;
        model.transform.localPosition -= w2.center;

        CEBattleWeaponMissile w = root.AddComponent<CEBattleWeaponMissile>();
        w.m_FireCount        = sFireCount;
        w.m_FireProceedTime  = sProceed;
        // CEWeaponFire builds the launch direction as
        //     forward + up * rndY + right * rndX
        // so rndX pushes the missile sideways and rndY pushes it up. Zeroing X
        // keeps the horizontal path a straight line to the target and leaves the
        // arc entirely on the vertical axis.
        w.m_FireAngleRandomX = sRndX;
        w.m_FireAngleRandomY = sRndY;
        // iTween "speed" is world units/sec. 1 (class default) crawled, 6 outran
        // the smoke: at 6 the puffs end up 0.24u apart and the trail reads as
        // dots. 4 gives a ~0.75s flight over a 3-tile shot and 0.16u spacing.
        w.m_Speed            = sSpeed;
        // Arc height. CEWeaponFire kicks the path out to
        //     firepoint + dir * m_FireStrength      dir = forward + up*rndY
        // and iTween splines through that point, so how far off the straight
        // line the kick sits IS the arc. m_FireStrength is clamped to
        // distance/2, so 3 saturates the clamp on every shot in range 2..4 and
        // gives the highest arc the engine allows -- roughly 3x the old 1f.
        w.m_FireStrength     = sStrength;

        Debug.Log("[Missile] weapon values " + (carried ? "CARRIED OVER from the existing prefab" : "seeded (no existing prefab)")
            + "  FireCount=" + sFireCount + "  ProceedTime=" + sProceed
            + "  AngleRandom=" + sRndX + "/" + sRndY
            + "  Speed=" + sSpeed + "  FireStrength=" + sStrength);

        AddExhaust(root, -LENGTH * 0.5f);
        AddSmoke(root, -LENGTH * 0.5f - FLAME_LENGTH);

        PrefabUtility.CreatePrefab(OUT, root);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(OUT, ImportAssetOptions.ForceUpdate);
        AssetImporter ai = AssetImporter.GetAtPath(OUT);
        if (ai != null) { ai.assetBundleName = BUNDLE; ai.SaveAndReimport(); }

        // ---- verify from disk ----
        GameObject chk = AssetDatabase.LoadAssetAtPath(OUT, typeof(GameObject)) as GameObject;
        if (chk == null) { Debug.LogError("[Missile] prefab did not save"); return; }
        GameObject vi = (GameObject)Object.Instantiate(chk);
        vi.transform.position = Vector3.zero;
        vi.transform.rotation = Quaternion.identity;
        vi.transform.localScale = Vector3.one;
        MeshRenderer vr = vi.GetComponentInChildren<MeshRenderer>();   // not the exhaust
        CEBattleWeaponMissile vw = vi.GetComponent<CEBattleWeaponMissile>();
        Bounds v = vr.bounds;
        Debug.Log("[Missile] SAVED " + OUT + "  bundle=" + (ai != null ? ai.assetBundleName : "?")
            + "  weapon on root=" + (vw != null)
            + "  shader=" + vr.sharedMaterial.shader.name
            + "  children=" + vi.transform.childCount);
        Debug.Log("[Missile] in battle  size=" + Fmt(v.size) + "  center=" + Fmt(v.center)
            + "   (1 tile = 1.0u, centre must be about 0,0,0)");
        Debug.Log("[Missile] weapon  FireCount=" + vw.m_FireCount + "  ProceedTime=" + vw.m_FireProceedTime
            + "  AngleRandom=" + vw.m_FireAngleRandomX + "/" + vw.m_FireAngleRandomY
            + "  Speed=" + vw.m_Speed + "  FireStrength=" + vw.m_FireStrength);
        ParticleSystem[] vps = vi.GetComponentsInChildren<ParticleSystem>(true);
        if (vps.Length == 0) Debug.LogWarning("[Missile] particle systems MISSING");
        for (int i = 0; i < vps.Length; i++)
        {
            ParticleSystem p = vps[i];
            Debug.Log("[Missile]   " + p.name
                + "  playOnAwake=" + p.playOnAwake + "  loop=" + p.loop
                + "  space=" + p.simulationSpace
                + "  life=" + p.startLifetime.ToString("F2")
                + "  size=" + p.startSize.ToString("F2")
                + "  z=" + p.transform.localPosition.z.ToString("F3")
                + "  mat=" + p.GetComponent<ParticleSystemRenderer>().sharedMaterial.name);
        }
        Object.DestroyImmediate(vi);
    }

    // Exhaust flame glued to the tail (2026-09-26). Same recipe as the original
    // dash_*_booster (1.9.1 Resources/_effect/_battle), the game's own "fire that
    // rides a moving object":
    //   * LOCAL simulation space -- the flame moves and turns with the missile.
    //     The old World-space exhaust (and the smoke trail) stayed where each
    //     particle was born and drew an afterimage along the whole flight path.
    //   * Stretched Billboard -- the sprite lies along the flight axis and still
    //     faces the camera, so it never goes edge-on the way a mesh quad would.
    //   * one sprite at a time: burst 1 per FLAME_LOOP loop, alive for the whole
    //     loop, flickering through the 4 frames of back fire02.
    // The emitter points along +Z (flight direction) with a token speed only to
    // give the stretch a direction; a stretched particle is drawn BACKWARD from
    // its position, so the plume starts at the tail and trails behind it.
    static void AddExhaust(GameObject root, float tailZ)
    {
        // Particles/Additive with standardized _TintColor = 0.5 (= x1).
        Material m = LoadOrCreateParticleMaterial(FLAMEMAT, FLAMETEX, "Particles/Additive", new Color(0.5f, 0.5f, 0.5f, 0.5f));
        if (m == null) { Debug.LogWarning("[Missile] flame material/texture missing, skipping exhaust"); return; }

        GameObject go = new GameObject("exhaust");
        go.transform.parent = root.transform;
        go.transform.localPosition = new Vector3(0f, 0f, tailZ);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.loop = true;
        ps.playOnAwake = true;
        ps.startLifetime = FLAME_LOOP;
        ps.startSpeed = 0.01f;
        ps.startSize = FLAME_WIDTH;
        ps.startColor = Color.white;   // colour comes from the material tint
        ps.maxParticles = 4;
        ps.gravityModifier = 0f;
        ps.simulationSpace = ParticleSystemSimulationSpace.Local;
        SerializedObject so = new SerializedObject(ps);
        so.FindProperty("lengthInSec").floatValue = FLAME_LOOP;   // ParticleSystem.duration is read-only in 5.3
        so.ApplyModifiedProperties();

        ParticleSystem.EmissionModule em = ps.emission;
        em.enabled = true;
        em.rate = new ParticleSystem.MinMaxCurve(0f);
        em.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 1) });

        ParticleSystem.ShapeModule shp = ps.shape;
        shp.enabled = false;          // straight out along the emitter's +Z

        ParticleSystem.TextureSheetAnimationModule tsa = ps.textureSheetAnimation;
        tsa.enabled = true;
        tsa.numTilesX = FLAME_TILES_X;
        tsa.numTilesY = 1;
        tsa.cycleCount = 1;

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = m;
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.lengthScale = FLAME_LENGTH / FLAME_WIDTH;
        r.velocityScale = 0f;
        r.maxParticleSize = 1f;
        r.sortingOrder = 10;

        Debug.Log("[Missile] exhaust flame at z=" + tailZ.ToString("F3")
            + "  tex=" + (m.mainTexture == null ? "NULL" : m.mainTexture.name)
            + "  shader=" + m.shader.name
            + "  local space, stretched " + FLAME_WIDTH + " x " + FLAME_LENGTH
            + ", 1 sprite per " + FLAME_LOOP + "s");
    }

    // Grey smoke trail (2026-11-19). The original battle recordings the user supplied
    // (11-19, 424-class missile volleys) show a thick grey trail left in the WORLD behind
    // every missile -- the 09-26 removal of the World-space smoke ("afterimage") was the
    // wrong call. Measured on 20261119-1250-41 (1 tile = 101 px, frame 20 = background):
    //   * trail screen colour (93,98,110) over bg (28,39,59) -> grey at alpha ~0.4
    //   * single-trail half-width 14-18 px -> ~0.3-0.35 tile across once settled
    //   * visible from launch (f26) to ~f44 -> ~0.6 s life
    //   * starts behind the flame, not at the nozzle
    // Recipe = the original game smoke: smoke01 + Particles/Alpha Blended Billboard
    // (death_suit/fireExplosion/smoke, ps_catalog), emitted by DISTANCE so the trail
    // density does not depend on m_Speed.
    // Limit: CEWeaponFire.OnDamageEventMissile Destroy()s the missile on arrival, so the
    // trail vanishes at impact (the original lingers ~0.3 s more) -- needs a DLL hook
    // that unparents this child before the Destroy.
    const string SMOKEMAT = "Assets/fx_battle/Material/smoke01.mat";
    const string SMOKETEX = "Assets/fx_battle/Texture2D/smoke01.png";
    const float SMOKE_LIFE_MIN = 0.5f, SMOKE_LIFE_MAX = 0.7f;
    // 1st pass 0.18-0.26 x1.5 rendered a 0.19-tile-wide trail (smoke01's soft edge shows ~70% of
    // the quad) -> 0.28-0.40 x1.8 for the measured ~0.33 visible width (wider as it ages).
    const float SMOKE_SIZE_MIN = 0.28f, SMOKE_SIZE_MAX = 0.40f;
    const float SMOKE_GROW = 1.8f;
    const float SMOKE_PER_UNIT = 14f;                              // puff every ~0.07u
    // alpha 0.45 stacked to ~0.55 where puffs overlap (preview add +90 vs the recording's ~+65) -> 0.33
    static readonly Color SMOKE_COL = new Color(0.86f, 0.86f, 0.9f, 0.33f);

    static Material LoadOrCreateParticleMaterial(string matPath, string texPath, string shaderName, Color tint)
    {
        Shader sh = Shader.Find(shaderName);
        if (sh == null) { Debug.LogWarning("[Missile] shader not found: " + shaderName); return null; }

        string dir = Path.GetDirectoryName(matPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) { Directory.CreateDirectory(dir); AssetDatabase.Refresh(); }

        Material m = AssetDatabase.LoadAssetAtPath(matPath, typeof(Material)) as Material;
        if (m == null)
        {
            Texture tex = AssetDatabase.LoadAssetAtPath(texPath, typeof(Texture)) as Texture;
            if (tex == null) { Debug.LogWarning("[Missile] texture missing: " + texPath); return null; }
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, matPath);
            m.mainTexture = tex;
        }
        else if (m.mainTexture == null)
        {
            Texture tex = AssetDatabase.LoadAssetAtPath(texPath, typeof(Texture)) as Texture;
            if (tex != null) m.mainTexture = tex;
        }
        m.shader = sh;
        if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", tint);
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssets();
        return m;
    }

    static void AddSmoke(GameObject root, float z)
    {
        Material m = LoadOrCreateParticleMaterial(SMOKEMAT, SMOKETEX, "Particles/Alpha Blended", new Color(0.5f, 0.5f, 0.5f, 0.5f));
        if (m == null) { Debug.LogWarning("[Missile] smoke material missing: " + SMOKEMAT); return; }

        GameObject go = new GameObject("smoke");
        go.transform.parent = root.transform;
        go.transform.localPosition = new Vector3(0f, 0f, z);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.loop = true;
        ps.playOnAwake = true;
        ps.startSpeed = 0f;
        ps.startColor = SMOKE_COL;
        ps.maxParticles = 120;
        ps.gravityModifier = 0f;
        ps.simulationSpace = ParticleSystemSimulationSpace.World;
        SerializedObject so = new SerializedObject(ps);
        so.FindProperty("lengthInSec").floatValue = 1f;
        BattleFxSet.SetRandomConst(so, "InitialModule.startLifetime", SMOKE_LIFE_MIN, SMOKE_LIFE_MAX);
        BattleFxSet.SetRandomConst(so, "InitialModule.startSize", SMOKE_SIZE_MIN, SMOKE_SIZE_MAX);
        so.FindProperty("InitialModule.startRotation.minMaxState").intValue = 3;
        so.FindProperty("InitialModule.startRotation.scalar").floatValue = 6.2831853f;
        so.FindProperty("InitialModule.startRotation.minCurve").animationCurveValue = AnimationCurve.Linear(0f, 0f, 1f, 0f);
        so.FindProperty("InitialModule.startRotation.maxCurve").animationCurveValue = AnimationCurve.Linear(0f, 1f, 1f, 1f);
        so.FindProperty("EmissionModule.m_Type").intValue = 1;      // 1 = Distance (5.3 has no rateOverDistance API)
        so.FindProperty("EmissionModule.rate.scalar").floatValue = SMOKE_PER_UNIT;
        so.FindProperty("ShapeModule.enabled").boolValue = false;
        so.FindProperty("SizeModule.enabled").boolValue = true;
        so.FindProperty("SizeModule.curve.minMaxState").intValue = 1;   // curve
        so.FindProperty("SizeModule.curve.scalar").floatValue = SMOKE_GROW;
        so.FindProperty("SizeModule.curve.maxCurve").animationCurveValue = AnimationCurve.Linear(0f, 1f / SMOKE_GROW, 1f, 1f);
        so.ApplyModifiedProperties();

        // alpha 0 -> 1 (first 10%) -> 0, colour stays grey
        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(g);

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = m;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.maxParticleSize = 1f;
        r.sortingOrder = 5;            // under the flame (10)

        Debug.Log("[Missile] smoke at z=" + z.ToString("F3") + "  mat=" + m.name + " shader=" + m.shader.name
            + " tint=" + (m.HasProperty("_TintColor") ? m.GetColor("_TintColor").ToString() : "-")
            + "  world space, " + SMOKE_PER_UNIT + "/u, life " + SMOKE_LIFE_MIN + "-" + SMOKE_LIFE_MAX
            + ", size " + SMOKE_SIZE_MIN + "-" + SMOKE_SIZE_MAX + " x" + SMOKE_GROW);
    }

    // nose = the end with the smaller cross-section, measured on the outer
    // fifth at each end so fins near the tail do not confuse it
    static bool NoseIsAtNegativeZ(MeshFilter mf, Transform mt)
    {
        Vector3[] vs = mf.sharedMesh.vertices;
        float zmin = float.MaxValue, zmax = float.MinValue;
        Vector3[] p = new Vector3[vs.Length];
        for (int i = 0; i < vs.Length; i++)
        {
            p[i] = mt.TransformPoint(vs[i]);
            if (p[i].z < zmin) zmin = p[i].z;
            if (p[i].z > zmax) zmax = p[i].z;
        }
        float span = zmax - zmin;
        if (span <= 0.000001f) return false;
        float lo = zmin + span * 0.2f, hi = zmax - span * 0.2f;
        float rLo = 0f, rHi = 0f;
        Vector3 c = new Vector3(0f, 0f, 0f);
        for (int i = 0; i < p.Length; i++) c += p[i];
        c /= p.Length;
        for (int i = 0; i < p.Length; i++)
        {
            float dx = p[i].x - c.x, dy = p[i].y - c.y;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            if (p[i].z <= lo && r > rLo) rLo = r;
            if (p[i].z >= hi && r > rHi) rHi = r;
        }
        Debug.Log("[Missile] end radii   -Z end=" + rLo.ToString("F4") + "   +Z end=" + rHi.ToString("F4"));
        return rLo < rHi;
    }

    static string Fmt(Vector3 v)
    {
        return "(" + v.x.ToString("F4") + ", " + v.y.ToString("F4") + ", " + v.z.ToString("F4") + ")";
    }
}
