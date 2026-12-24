using System.IO;
using UnityEngine;
using UnityEditor;

// ============================================================================
// MOE/Build Ultimate Hand Prefabs
//
// Builds the two halves of the Kana skill 4 (Ultimate) into the "effects"
// bundle:
//
//   hand_charge.prefab  -> ability_tbl effect_projectile   (spawns at CASTER)
//   hand_attack.prefab  -> ability_tbl effect_hit          (spawns at TARGET)
//
// WHY TWO PREFABS, AND WHY THOSE TWO SLOTS
// ----------------------------------------
// ability_code = ATTACK_SHOWER_CRITICAL routes to CEBattleSkillShower
// (CEManagerBattleControl.cs:697). That coroutine is live DLL code and it does:
//
//   line 49  attackEffect = selectUnit.OPAAAMKOCAO(Effect_Projectile)
//   line 50  buffData     = attackEffect.GetComponent<CEBattleWeaponBuff>()
//   line 54  victimTime   = buffData.m_ApplyTime
//   line 60  CreateEffect_Pos(attackEffect, selectUnit.transform.position, 1f, -1f, true)
//   line 63  attackEffect.eulerAngles.y += camera.GetCurrentRotateValue()
//   line 68  yield return new WaitForSeconds(victimTime)
//   line 72  CreateEffect_Forward(hitEffect, victimNode.transform.position, dir, -1f, -1f)
//   line 74  yield return new WaitForSeconds(0.4f)
//   line 81  per damaged unit: yield return new WaitForSeconds(0.2f)
//   line 83  yield return new WaitForSeconds(0.5f)
//
// So the wind-up length is NOT hardcoded - it is read off this prefab as
// m_ApplyTime. That is the whole 3-second budget knob, and it costs no DLL edit.
//
//   total = APPLY_TIME + 0.4 + 0.2*N + 0.5      (N = units damaged)
//   1.60  + 0.4 + 0.4 + 0.5 = 2.90s at N=2
//   1.60  + 0.4 + 0.6 + 0.5 = 3.10s at N=3
//
// Line 50 calls GetComponent BEFORE the null check on line 58, so
// effect_projectile must NEVER be empty for an ATTACK_SHOWER_* ability.
//
// WHY EVERYTHING IS A PARTICLE, NOT A QUAD
// ----------------------------------------
// CreateEffect_Forward sets  gameObject.transform.forward = dir
// (CEManagerBattleEffect.cs:196), i.e. the hit effect is yawed onto the
// caster->target line. A flat mesh quad would go edge-on at some camera angles.
// ParticleSystem billboards ignore parent rotation, so the hand always faces
// the viewer. The ground ring uses HorizontalBillboard so it lies flat instead.
//
// dir is horizontal, so that root rotation is pure yaw and world "down"
// survives - which is what lets the hand fall along -Y from a child parked at
// +FALL_HEIGHT.
//
// SHADER CHOICE IS MEASURED, NOT GUESSED
// --------------------------------------
// Additive shows a lit box unless RGB is black wherever alpha is 0. Probed:
//   hand_attack  256x256 RGB   (no alpha at all)          -> Additive
//   glowring04   128x128 RGB                              -> Additive
//   dust_stone   128x128 RGB                              -> Additive
//   glow_ball    64x64   Palette                          -> Additive
//   spark01      256x256 RGBA  max RGB under alpha = 15   -> Additive (safe)
//   shockwave_a  256x256 RGBA  max RGB under alpha = 255  -> Alpha Blended
// ============================================================================
public class BuildUltimateHandPrefab
{
    const string DIR    = "Assets/ult_hand";
    const string MATDIR = "Assets/ult_hand/Materials";
    const string BUNDLE = "effects";

    const string OUT_CHARGE = "Assets/ult_hand/hand_charge.prefab";
    const string OUT_HAND   = "Assets/ult_hand/hand_attack.prefab";

    // ---- the two numbers the user specified -------------------------------
    // 3 seconds end to end, and a 13-tile footprint (3x3 plus one tile off the
    // middle of each side = Manhattan radius 2, so 5 tiles tip to tip).
    // 1 tile = 1 world unit (MapNav tileSize = tileSpacing = 1).
    const float APPLY_TIME  = 1.60f;   // wind-up, read by Shower as victimTime
    const float RING_SPAN   = 5.0f;    // diamond tip to tip
    // ----------------------------------------------------------------------

    const float FALL_TIME   = 0.45f;   // hand descent
    const float FALL_HEIGHT = 7.0f;    // spawn height above the target tile
    const float HAND_SIZE   = 9.0f;    // overhangs the footprint, as in the reference
    const float RING_LIFE   = 0.65f;

    static readonly Color PURPLE_HAND = new Color(0.72f, 0.45f, 0.90f, 1f);
    static readonly Color PURPLE_RING = new Color(0.80f, 0.35f, 1.00f, 1f);
    static readonly Color PURPLE_GLOW = new Color(0.65f, 0.30f, 0.95f, 1f);

    [MenuItem("MOE/Build Ultimate Hand Prefabs")]
    static void Build()
    {
        if (!Directory.Exists(MATDIR)) { Directory.CreateDirectory(MATDIR); AssetDatabase.Refresh(); }

        Material mHand  = Mat("hand_attack", "hand_attack",      true);
        Material mRing  = Mat("shockwave",   "shockwave_a",      false);
        Material mGlow  = Mat("glow_purple", "glow_ball_purple", true);
        Material mGRing = Mat("glowring",    "glowring04",       true);
        Material mSpark = Mat("spark",       "spark01",          true);
        Material mDust  = Mat("dust",        "dust_stone",       true);
        if (mHand == null || mRing == null || mGlow == null ||
            mGRing == null || mSpark == null || mDust == null) return;

        BuildCharge(mGlow, mGRing);
        BuildHand(mHand, mRing, mSpark, mDust);

        AssetDatabase.SaveAssets();
        Verify(OUT_CHARGE);
        Verify(OUT_HAND);

        Debug.Log("[Ult] timeline  charge " + APPLY_TIME.ToString("F2")
            + "s -> hand falls " + FALL_HEIGHT.ToString("F1") + "u in " + FALL_TIME.ToString("F2")
            + "s -> ring to " + RING_SPAN.ToString("F1") + "u over " + RING_LIFE.ToString("F2") + "s");
        Debug.Log("[Ult] Shower total = " + APPLY_TIME.ToString("F2")
            + " + 0.4 + 0.2*N + 0.5   ->  N=2: "
            + (APPLY_TIME + 0.4f + 0.4f + 0.5f).ToString("F2") + "s   N=3: "
            + (APPLY_TIME + 0.4f + 0.6f + 0.5f).ToString("F2") + "s");
    }

    // ---------------- caster side: the charge ------------------------------
    static void BuildCharge(Material mGlow, Material mGRing)
    {
        GameObject root = NewRoot("hand_charge");

        // gathering ball of light, grows for the whole wind-up
        ParticleSystem ball = NewPS(root, "charge_ball", new Vector3(0f, 1.0f, 0f), Vector3.zero);
        ball.startLifetime = APPLY_TIME;
        ball.startSize     = 2.2f;
        ball.startSpeed    = 0f;
        ball.startColor    = PURPLE_GLOW;
        ball.maxParticles  = 4;
        SetDuration(ball, APPLY_TIME);
        OneShot(ball, 1, 0f);
        Size(ball, 0.15f, 1.0f);
        Fade(ball, 0.0f, 0.10f, 0.85f, 1.0f);
        Rend(ball, mGlow, ParticleSystemRenderMode.Billboard, 10);

        // flat ring on the ground under the caster - the disc under the
        // attacking mech in the reference shot sits in exactly this slot
        ParticleSystem ring = NewPS(root, "charge_ring", new Vector3(0f, 0.06f, 0f), Vector3.zero);
        ring.startLifetime = APPLY_TIME;
        ring.startSize     = 3.2f;
        ring.startSpeed    = 0f;
        ring.startColor    = PURPLE_RING;
        ring.maxParticles  = 4;
        SetDuration(ring, APPLY_TIME);
        OneShot(ring, 1, 0f);
        Size(ring, 1.35f, 0.60f);   // contracts inward as the power gathers
        Fade(ring, 0.0f, 0.12f, 0.70f, 1.0f);
        Rend(ring, mGRing, ParticleSystemRenderMode.HorizontalBillboard, 8);

        // the timing contract with CEBattleSkillShower
        CEBattleWeaponBuff buff = root.AddComponent<CEBattleWeaponBuff>();
        buff.m_ApplyTime    = APPLY_TIME;
        buff.m_VictimTarget = false;

        Save(root, OUT_CHARGE);
    }

    // ---------------- target side: the hand + impact -----------------------
    static void BuildHand(Material mHand, Material mRing, Material mSpark, Material mDust)
    {
        GameObject root = NewRoot("hand_attack");

        // The emitter sits FALL_HEIGHT above the tile and is rotated so its
        // local +Z (the cone axis) points at world -Y: Rx(90) maps (0,0,1) to
        // (0,-1,0). One particle, constant speed, dead the instant it lands.
        ParticleSystem hand = NewPS(root, "hand",
            new Vector3(0f, FALL_HEIGHT, 0f), new Vector3(90f, 0f, 0f));
        hand.startLifetime   = FALL_TIME;
        hand.startSize       = HAND_SIZE;
        hand.startSpeed      = FALL_HEIGHT / FALL_TIME;   // 15.56 u/s
        hand.startColor      = PURPLE_HAND;
        hand.maxParticles    = 4;
        hand.simulationSpace = ParticleSystemSimulationSpace.World;
        SetDuration(hand, FALL_TIME);
        OneShot(hand, 1, 0f);
        Size(hand, 0.45f, 1.0f);      // grows as it closes on the ground
        Fade(hand, 0.0f, 0.06f, 1.0f, 1.0f);
        Rend(hand, mHand, ParticleSystemRenderMode.Billboard, 12);

        // ground shockwave, opens to the full 5-tile diamond span
        ParticleSystem ring = NewPS(root, "shockwave", new Vector3(0f, 0.06f, 0f), Vector3.zero);
        ring.startDelay    = FALL_TIME;
        ring.startLifetime = RING_LIFE;
        ring.startSize     = RING_SPAN;
        ring.startSpeed    = 0f;
        ring.startColor    = PURPLE_RING;
        ring.maxParticles  = 4;
        SetDuration(ring, FALL_TIME + RING_LIFE);
        OneShot(ring, 1, 0f);
        Size(ring, 0.05f, 1.0f);
        Fade(ring, 0.0f, 0.05f, 0.95f, 1.0f);
        Rend(ring, mRing, ParticleSystemRenderMode.HorizontalBillboard, 6);

        // impact sparks, thrown upward
        ParticleSystem spark = NewPS(root, "sparks", new Vector3(0f, 0.15f, 0f), new Vector3(-90f, 0f, 0f));
        spark.startDelay      = FALL_TIME;
        spark.startLifetime   = 0.50f;
        spark.startSize       = 0.55f;
        spark.startSpeed      = 6.5f;
        spark.startColor      = PURPLE_RING;
        spark.maxParticles    = 48;
        spark.gravityModifier = 3.5f;
        spark.simulationSpace = ParticleSystemSimulationSpace.World;
        SetDuration(spark, FALL_TIME + 0.50f);
        OneShot(spark, 24, 0f);
        Cone(spark, 42f, 1.4f);
        Size(spark, 1.0f, 0.25f);
        Fade(spark, 0.0f, 0.04f, 0.9f, 1.0f);
        Rend(spark, mSpark, ParticleSystemRenderMode.Billboard, 11);

        // debris rolling outward along the ground
        ParticleSystem dust = NewPS(root, "dust", new Vector3(0f, 0.10f, 0f), new Vector3(-90f, 0f, 0f));
        dust.startDelay      = FALL_TIME;
        dust.startLifetime   = 0.85f;
        dust.startSize       = 1.1f;
        dust.startSpeed      = 2.6f;
        dust.startColor      = new Color(0.70f, 0.55f, 0.85f, 1f);
        dust.maxParticles    = 32;
        dust.simulationSpace = ParticleSystemSimulationSpace.World;
        SetDuration(dust, FALL_TIME + 0.85f);
        OneShot(dust, 14, 0f);
        Cone(dust, 78f, RING_SPAN * 0.25f);
        Size(dust, 0.5f, 1.9f);
        Fade(dust, 0.0f, 0.10f, 0.55f, 1.0f);
        Rend(dust, mDust, ParticleSystemRenderMode.Billboard, 5);

        Save(root, OUT_HAND);
    }

    // ---------------- helpers ---------------------------------------------
    static Material Mat(string name, string tex, bool additive)
    {
        string shaderName = additive ? "Particles/Additive" : "Particles/Alpha Blended";
        Shader sh = Shader.Find(shaderName);
        if (sh == null) { Debug.LogError("[Ult] shader not found: " + shaderName); return null; }

        string path = MATDIR + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath(path, typeof(Material)) as Material;
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        m.shader = sh;

        Texture2D t = AssetDatabase.LoadAssetAtPath(DIR + "/" + tex + ".png", typeof(Texture2D)) as Texture2D;
        if (t == null) { Debug.LogError("[Ult] texture missing: " + DIR + "/" + tex + ".png"); return null; }
        m.mainTexture = t;
        if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
        EditorUtility.SetDirty(m);

        Debug.Log("[Ult] mat " + name + "  shader=" + sh.name + "  tex=" + t.name
            + " " + t.width + "x" + t.height);
        return m;
    }

    static GameObject NewRoot(string name)
    {
        GameObject g = new GameObject(name);
        g.transform.position   = Vector3.zero;
        g.transform.rotation   = Quaternion.identity;
        g.transform.localScale = Vector3.one;
        return g;
    }

    static ParticleSystem NewPS(GameObject root, string name, Vector3 pos, Vector3 euler)
    {
        GameObject g = new GameObject(name);
        g.transform.parent        = root.transform;
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(euler);
        g.transform.localScale    = Vector3.one;

        ParticleSystem ps = g.AddComponent<ParticleSystem>();
        ps.loop            = false;
        ps.playOnAwake     = true;      // CreateEffect forces this anyway
        ps.startDelay      = 0f;
        ps.gravityModifier = 0f;
        ps.simulationSpace = ParticleSystemSimulationSpace.Local;
        ps.startRotation   = 0f;
        return ps;
    }

    // emission by burst only - duration is read-only in 5.3, so a burst is the
    // only way to get an exact one-shot count
    static void OneShot(ParticleSystem ps, int count, float time)
    {
        ParticleSystem.EmissionModule em = ps.emission;
        em.enabled = true;
        em.rate = new ParticleSystem.MinMaxCurve(0f);
        em.SetBursts(new ParticleSystem.Burst[] {
            new ParticleSystem.Burst(time, (short)count, (short)count) });
    }

    static void Cone(ParticleSystem ps, float angle, float radius)
    {
        ParticleSystem.ShapeModule s = ps.shape;
        s.enabled   = true;
        s.shapeType = ParticleSystemShapeType.Cone;
        s.angle     = angle;
        s.radius    = radius;
    }

    static void Size(ParticleSystem ps, float from, float to)
    {
        ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, from, 1f, to));
    }

    // alpha 0 -> peak at t1 -> hold to t2 -> 0 at t3
    static void Fade(ParticleSystem ps, float a0, float t1, float t2, float t3)
    {
        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] {
                new GradientAlphaKey(a0, 0f),
                new GradientAlphaKey(1f, t1),
                new GradientAlphaKey(1f, t2),
                new GradientAlphaKey(0f, t3) });
        col.color = new ParticleSystem.MinMaxGradient(g);
    }

    static void SetDuration(ParticleSystem ps, float duration)
    {
        SerializedObject so = new SerializedObject(ps);
        so.FindProperty("lengthInSec").floatValue = duration;
        so.ApplyModifiedProperties();
    }

    static void Rend(ParticleSystem ps, Material m, ParticleSystemRenderMode mode, int order)
    {
        ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
        // sharedMaterial, NOT material: touching .material in edit mode clones
        // the asset into an unsaved instance that then gets baked into the
        // prefab instead of the .mat reference.
        r.sharedMaterial  = m;
        r.renderMode      = mode;
        r.maxParticleSize = 10f;
        r.sortingOrder    = order;
    }

    static void Save(GameObject root, string path)
    {
        PrefabUtility.CreatePrefab(path, root);
        Object.DestroyImmediate(root);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        AssetImporter ai = AssetImporter.GetAtPath(path);
        if (ai != null) { ai.assetBundleName = BUNDLE; ai.SaveAndReimport(); }
    }

    static void Verify(string path)
    {
        GameObject chk = AssetDatabase.LoadAssetAtPath(path, typeof(GameObject)) as GameObject;
        if (chk == null) { Debug.LogError("[Ult] prefab did not save: " + path); return; }
        AssetImporter ai = AssetImporter.GetAtPath(path);
        ParticleSystem[] pss = chk.GetComponentsInChildren<ParticleSystem>(true);
        CEBattleWeaponBuff b = chk.GetComponent<CEBattleWeaponBuff>();
        Debug.Log("[Ult] SAVED " + path
            + "  bundle=" + (ai != null ? ai.assetBundleName : "?")
            + "  systems=" + pss.Length
            + (b != null ? ("  m_ApplyTime=" + b.m_ApplyTime.ToString("F2")) : ""));
        for (int i = 0; i < pss.Length; i++)
        {
            ParticleSystemRenderer r = pss[i].GetComponent<ParticleSystemRenderer>();
            Debug.Log("[Ult]   " + pss[i].name
                + "  delay=" + pss[i].startDelay.ToString("F2")
                + "  life=" + pss[i].startLifetime.ToString("F2")
                + "  size=" + pss[i].startSize.ToString("F2")
                + "  speed=" + pss[i].startSpeed.ToString("F2")
                + "  mode=" + r.renderMode
                + "  mat=" + (r.sharedMaterial == null ? "NULL" : r.sharedMaterial.name));
        }
    }
}
