using System.IO;
using UnityEditor;
using UnityEngine;

// ============================================================================
// MOE/Build Ultimate Hand Prefabs (Dead Flame Replacement)
//
// Builds the two halves of the AoE shower ultimate into the "effects" bundle
// under the existing prefab names so ability_tbl.xml shower rows need no new
// bundle asset names:
//
//   hand_charge.prefab  -> ability_tbl effect_projectile (spawns at CASTER)
//   hand_attack.prefab  -> ability_tbl effect_hit        (spawns at TARGET)
//
// Inspired by Leahs's Dead Flame ultimate, built strictly from the 5 VFX
// textures copied from source_trove/일러스트/픽시/오리지널/레아스:
//   - glow_ball2_grey.png  (64x64 grayscale, black edge)  -> ETC_RGB4 (34)
//   - Default_Particle.png (64x64 RGBA, soft glow orb)    -> ETC2_RGBA8 (47)
//   - Real_Smoke_VFX.png   (64x64 RGBA, fire/smoke cloud) -> ETC2_RGBA8 (47)
//   - dust_star04.png      (64x64 palette+tRNS spark)     -> ETC2_RGBA8 (47)
//   - max_particle_03.png  (128x128 RGBA, RGB=255@a=0)    -> ETC2_RGBA8 (47)
//
// CEBattleSkillShower.StartShower contract:
//   t = 0.00s        : camera follows target; spawns hand_charge at caster,
//                      reads CEBattleWeaponBuff.m_ApplyTime (1.20f)
//   t = 1.20s        : for slot-2 showers (4242, 11562), spawns hand_attack
//                      ONCE at victimNode (y=0) via CreateEffect_Forward
//                      (+Z = horizontal caster->target, +Y = world up)
//   t = 1.60s +0.2*i : damage loop passes JGDIFFGDNNJ=false (no per-victim
//                      hit spawn), so flash_core peaks right at 0.40s local
//                      and a single hand_attack covers the full 3x3 / 5-tile
//                      AoE centerpiece.
// ============================================================================
public class BuildUltimateHandPrefab
{
    const string DIR    = "Assets/ult_hand";
    const string MATDIR = "Assets/ult_hand/Materials";
    const string BUNDLE = "effects";

    const string OUT_CHARGE = "Assets/ult_hand/hand_charge.prefab";
    const string OUT_ATTACK = "Assets/ult_hand/hand_attack.prefab";

    const float APPLY_TIME = 1.20f;

    static readonly Color STANDARD_TINT = new Color(0.5f, 0.5f, 0.5f, 0.5f);

    static readonly Vector3 SPAWN_POS  = new Vector3(-3.6f, 4.6f, -1.6f);
    static readonly Vector3 TARGET_POS = new Vector3(0.0f, 0.9f, 0.0f);

    [MenuItem("MOE/Build Ultimate Hand Prefabs")]
    public static void Build()
    {
        if (!Directory.Exists(MATDIR))
        {
            Directory.CreateDirectory(MATDIR);
            AssetDatabase.Refresh();
        }

        // Enforce Android ETC/ETC2 texture importer settings before building materials.
        // max_particle_03 stores RGB=255 where alpha=0, so ETC2_RGBA8 is mandatory.
        BattleFxSet.ConfigureFxTextureImporter(DIR + "/glow_ball2_grey.png", false);
        BattleFxSet.ConfigureFxTextureImporter(DIR + "/Default_Particle.png", true);
        BattleFxSet.ConfigureFxTextureImporter(DIR + "/Real_Smoke_VFX.png", true);
        BattleFxSet.ConfigureFxTextureImporter(DIR + "/dust_star04.png", true);
        BattleFxSet.ConfigureFxTextureImporter(DIR + "/max_particle_03.png", true);

        Material mBeam  = Mat("df_beam_add",    "glow_ball2_grey",  true);
        Material mGlow  = Mat("df_glow_add",    "Default_Particle", true);
        Material mFlare = Mat("df_flare_add",   "max_particle_03",  true);
        Material mSpark = Mat("df_spark_add",   "dust_star04",      true);
        Material mFire  = Mat("df_fire_add",    "Real_Smoke_VFX",   true);
        Material mSmoke = Mat("df_smoke_alpha", "Real_Smoke_VFX",   false);
        if (mBeam == null || mGlow == null || mFlare == null ||
            mSpark == null || mFire == null || mSmoke == null)
        {
            return;
        }

        BuildCharge(mBeam, mGlow, mFlare, mSpark);
        BuildDeadFlame(mBeam, mGlow, mFlare, mSpark, mFire, mSmoke);

        AssetDatabase.SaveAssets();
        Verify(OUT_CHARGE);
        Verify(OUT_ATTACK);

        Debug.Log("[DeadFlame] charge=" + APPLY_TIME.ToString("F2")
            + "s -> target cascade=1.60s (flash peak @ +0.40s)");
    }

    // ---------------- caster side: hand_charge (1.20s) ---------------------
    static void BuildCharge(Material mBeam, Material mGlow, Material mFlare, Material mSpark)
    {
        GameObject root = NewRoot("hand_charge");

        // 1. charge_core: growing fiery energy core (deep orange -> white-gold)
        ParticleSystem core = NewPS(root, "charge_core", new Vector3(0f, 1.0f, 0f), Quaternion.identity);
        core.startLifetime = APPLY_TIME;
        core.startSize     = 2.4f;
        core.startSpeed    = 0f;
        core.startColor    = Color.white;
        core.maxParticles  = 4;
        SetDuration(core, APPLY_TIME);
        Bursts(core, new ParticleSystem.Burst[] { BurstAt(0f, 1) });
        SizeCurve(core, AnimationCurve.Linear(0f, 0.20f, 1f, 1.10f));
        ColorGrad(core,
            new GradientColorKey[] {
                new GradientColorKey(new Color(1.0f, 0.42f, 0.08f), 0.0f),
                new GradientColorKey(new Color(1.0f, 0.72f, 0.24f), 0.55f),
                new GradientColorKey(new Color(1.0f, 0.95f, 0.72f), 1.0f) },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(1.0f, 0.18f),
                new GradientAlphaKey(0.95f, 0.85f),
                new GradientAlphaKey(0.0f, 1.0f) });
        Rend(core, mBeam, ParticleSystemRenderMode.Billboard, 10);

        // 2. charge_flare: sharp golden-white 4-point ignition glint
        ParticleSystem flare = NewPS(root, "charge_flare", new Vector3(0f, 1.0f, 0f), Quaternion.identity);
        flare.startDelay    = 0.45f;
        flare.startLifetime = 0.55f;
        flare.startSize     = 3.0f;
        flare.startSpeed    = 0f;
        flare.startColor    = Color.white;
        flare.maxParticles  = 4;
        SetDuration(flare, 1.00f);
        Bursts(flare, new ParticleSystem.Burst[] { BurstAt(0f, 1), BurstAt(0.35f, 1) });
        SizeCurve(flare, AnimationCurve.Linear(0f, 0.35f, 1f, 1.15f));
        ColorGrad(flare,
            new GradientColorKey[] {
                new GradientColorKey(new Color(1.0f, 0.88f, 0.52f), 0.0f),
                new GradientColorKey(new Color(1.0f, 0.97f, 0.84f), 0.5f),
                new GradientColorKey(new Color(1.0f, 0.70f, 0.25f), 1.0f) },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(1.0f, 0.20f),
                new GradientAlphaKey(0.75f, 0.65f),
                new GradientAlphaKey(0.0f, 1.0f) });
        Rend(flare, mFlare, ParticleSystemRenderMode.Billboard, 12);

        // 3. charge_vortex_streaks: rising stretched gold-orange energy lines
        ParticleSystem streaks = NewPS(root, "charge_vortex_streaks",
            new Vector3(0f, 0.2f, 0f), Quaternion.Euler(-90f, 0f, 0f));
        streaks.startLifetime = 0.35f;
        streaks.startSize     = 0.14f;
        streaks.startSpeed    = 4.8f;
        streaks.startColor    = new Color(1.0f, 0.62f, 0.18f, 1f);
        streaks.maxParticles  = 24;
        SetDuration(streaks, 1.10f);
        Bursts(streaks, new ParticleSystem.Burst[] {
            BurstAt(0.00f, 4), BurstAt(0.25f, 4), BurstAt(0.50f, 4), BurstAt(0.75f, 4) });
        Cone(streaks, 12f, 0.9f);
        SizeCurve(streaks, AnimationCurve.Linear(0f, 1.0f, 1f, 0.35f));
        ColorGrad(streaks,
            new GradientColorKey[] {
                new GradientColorKey(new Color(1.0f, 0.90f, 0.55f), 0.0f),
                new GradientColorKey(new Color(1.0f, 0.50f, 0.12f), 1.0f) },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(0.95f, 0.20f),
                new GradientAlphaKey(0.0f, 1.0f) });
        RendStretch(streaks, mBeam, 7.0f, 9);

        // 4. charge_embers: rising 4-point warm orange-gold embers
        ParticleSystem embers = NewPS(root, "charge_embers",
            new Vector3(0f, 0.2f, 0f), Quaternion.Euler(-90f, 0f, 0f));
        embers.startLifetime   = 0.55f;
        embers.startSize       = 0.36f;
        embers.startSpeed      = 2.8f;
        embers.startColor      = new Color(1.0f, 0.72f, 0.28f, 1f);
        embers.maxParticles    = 32;
        embers.simulationSpace = ParticleSystemSimulationSpace.World;
        SetDuration(embers, 1.20f);
        Bursts(embers, new ParticleSystem.Burst[] {
            BurstAt(0.00f, 4), BurstAt(0.20f, 4), BurstAt(0.40f, 4), BurstAt(0.60f, 4), BurstAt(0.80f, 4) });
        Cone(embers, 22f, 1.2f);
        SizeCurve(embers, AnimationCurve.Linear(0f, 1.0f, 1f, 0.25f));
        ColorGrad(embers,
            new GradientColorKey[] {
                new GradientColorKey(new Color(1.0f, 0.92f, 0.62f), 0.0f),
                new GradientColorKey(new Color(1.0f, 0.45f, 0.10f), 1.0f) },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(1.0f, 0.15f),
                new GradientAlphaKey(0.80f, 0.65f),
                new GradientAlphaKey(0.0f, 1.0f) });
        Rend(embers, mSpark, ParticleSystemRenderMode.Billboard, 11);

        // 5. charge_ground_glow: contracting warm amber disc under caster
        ParticleSystem ground = NewPS(root, "charge_ground_glow", new Vector3(0f, 0.06f, 0f), Quaternion.identity);
        ground.startLifetime = APPLY_TIME;
        ground.startSize     = 3.4f;
        ground.startSpeed    = 0f;
        ground.startColor    = new Color(1.0f, 0.50f, 0.12f, 1f);
        ground.maxParticles  = 4;
        SetDuration(ground, APPLY_TIME);
        Bursts(ground, new ParticleSystem.Burst[] { BurstAt(0f, 1) });
        SizeCurve(ground, AnimationCurve.Linear(0f, 1.30f, 1f, 0.65f));
        ColorGrad(ground,
            new GradientColorKey[] {
                new GradientColorKey(new Color(1.0f, 0.48f, 0.10f), 0.0f),
                new GradientColorKey(new Color(1.0f, 0.80f, 0.35f), 1.0f) },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(0.85f, 0.15f),
                new GradientAlphaKey(0.75f, 0.82f),
                new GradientAlphaKey(0.0f, 1.0f) });
        Rend(ground, mGlow, ParticleSystemRenderMode.HorizontalBillboard, 6);

        // Timing contract consumed by CEBattleSkillShower
        CEBattleWeaponBuff buff = root.AddComponent<CEBattleWeaponBuff>();
        buff.m_ApplyTime    = APPLY_TIME;
        buff.m_VictimTarget = false;

        Save(root, OUT_CHARGE);
    }

    // ---------------- target side: hand_attack Dead Flame (1.60s) ----------
    static void BuildDeadFlame(
        Material mBeam, Material mGlow, Material mFlare,
        Material mSpark, Material mFire, Material mSmoke)
    {
        GameObject root = NewRoot("hand_attack");
        Quaternion slashRot = Quaternion.LookRotation((TARGET_POS - SPAWN_POS).normalized);

        // 1. guide_streaks: crisp parallel white-gold hairline slashes
        ParticleSystem guide = NewPS(root, "guide_streaks", SPAWN_POS, slashRot);
        guide.startLifetime = 0.34f;
        guide.startSize     = 0.11f;
        guide.startSpeed    = 28.0f;
        guide.startColor    = new Color(1.0f, 0.96f, 0.80f, 1f);
        guide.maxParticles  = 20;
        SetDuration(guide, 0.44f);
        Bursts(guide, new ParticleSystem.Burst[] { BurstAt(0.00f, 6), BurstAt(0.10f, 6) });
        Box(guide, new Vector3(4.0f, 2.0f, 0.3f));
        ColorGrad(guide,
            new GradientColorKey[] {
                new GradientColorKey(new Color(1.0f, 0.98f, 0.86f), 0.0f),
                new GradientColorKey(new Color(1.0f, 0.72f, 0.25f), 1.0f) },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(1.0f, 0.12f),
                new GradientAlphaKey(0.90f, 0.60f),
                new GradientAlphaKey(0.0f, 1.0f) });
        RendStretch(guide, mBeam, 16.0f, 11);

        // 2. beam_torrent: main parallel blazing orange-gold flame shafts
        ParticleSystem torrent = NewPS(root, "beam_torrent", SPAWN_POS, slashRot);
        torrent.startDelay    = 0.04f;
        torrent.startLifetime = 0.42f;
        torrent.startSize     = 0.85f;
        torrent.startSpeed    = 22.0f;
        torrent.startColor    = Color.white;
        torrent.maxParticles  = 28;
        SetDuration(torrent, 0.66f);
        Bursts(torrent, new ParticleSystem.Burst[] {
            BurstAt(0.00f, 7), BurstAt(0.10f, 8), BurstAt(0.20f, 7) });
        Box(torrent, new Vector3(3.8f, 1.8f, 0.4f));
        ColorGrad(torrent,
            new GradientColorKey[] {
                new GradientColorKey(new Color(1.0f, 0.96f, 0.78f), 0.00f),
                new GradientColorKey(new Color(1.0f, 0.52f, 0.10f), 0.45f),
                new GradientColorKey(new Color(0.9f, 0.18f, 0.04f), 1.00f) },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(1.0f, 0.14f),
                new GradientAlphaKey(0.85f, 0.62f),
                new GradientAlphaKey(0.0f, 1.0f) });
        RendStretch(torrent, mBeam, 9.0f, 10);

        // 3. beam_glow_bed: soft wide amber additive bed framing the beam shafts
        ParticleSystem glowBed = NewPS(root, "beam_glow_bed", SPAWN_POS, slashRot);
        glowBed.startDelay    = 0.06f;
        glowBed.startLifetime = 0.46f;
        glowBed.startSize     = 1.75f;
        glowBed.startSpeed    = 18.0f;
        glowBed.startColor    = new Color(1.0f, 0.58f, 0.16f, 0.55f);
        glowBed.maxParticles  = 18;
        SetDuration(glowBed, 0.64f);
        Bursts(glowBed, new ParticleSystem.Burst[] { BurstAt(0.00f, 5), BurstAt(0.12f, 6) });
        Box(glowBed, new Vector3(4.2f, 2.0f, 0.4f));
        ColorGrad(glowBed,
            new GradientColorKey[] {
                new GradientColorKey(new Color(1.0f, 0.72f, 0.30f), 0.0f),
                new GradientColorKey(new Color(1.0f, 0.40f, 0.08f), 1.0f) },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(0.55f, 0.18f),
                new GradientAlphaKey(0.45f, 0.60f),
                new GradientAlphaKey(0.0f, 1.0f) });
        RendStretch(glowBed, mGlow, 5.5f, 8);

        // 4. bokeh_orbs: overlapping soft circular gold/warm-white glow orbs
        ParticleSystem bokeh = NewPS(root, "bokeh_orbs", new Vector3(0f, 1.3f, 0f), Quaternion.identity);
        bokeh.startDelay    = 0.08f;
        bokeh.startLifetime = 0.80f;
        bokeh.startSize     = 2.6f;
        bokeh.startSpeed    = 1.4f;
        bokeh.startColor    = new Color(1.0f, 0.86f, 0.56f, 0.48f);
        bokeh.maxParticles  = 20;
        SetDuration(bokeh, 1.20f);
        Bursts(bokeh, new ParticleSystem.Burst[] {
            BurstAt(0.00f, 5), BurstAt(0.16f, 5), BurstAt(0.32f, 4) });
        Sphere(bokeh, 2.8f);
        RandomRange(bokeh, "InitialModule.startSize", 1.6f, 3.4f);
        ColorGrad(bokeh,
            new GradientColorKey[] {
                new GradientColorKey(new Color(1.0f, 0.94f, 0.76f), 0.0f),
                new GradientColorKey(new Color(1.0f, 0.66f, 0.24f), 0.6f),
                new GradientColorKey(new Color(0.95f, 0.42f, 0.12f), 1.0f) },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(0.50f, 0.22f),
                new GradientAlphaKey(0.35f, 0.65f),
                new GradientAlphaKey(0.0f, 1.0f) });
        Rend(bokeh, mGlow, ParticleSystemRenderMode.Billboard, 9);

        // 5. flash_core: bright white-gold crescendo synced to 0.40s damage pop
        //    (0.32 + 0.24 * 0.34 = 0.4016s)
        ParticleSystem flash = NewPS(root, "flash_core", new Vector3(0f, 1.0f, 0f), Quaternion.identity);
        flash.startDelay    = 0.32f;
        flash.startLifetime = 0.34f;
        flash.startSize     = 8.0f;
        flash.startSpeed    = 0f;
        flash.startColor    = new Color(1.0f, 0.96f, 0.82f, 0.95f);
        flash.maxParticles  = 4;
        SetDuration(flash, 0.66f);
        Bursts(flash, new ParticleSystem.Burst[] { BurstAt(0f, 1) });
        SizeCurve(flash, AnimationCurve.Linear(0f, 0.55f, 1f, 1.20f));
        ColorGrad(flash,
            new GradientColorKey[] {
                new GradientColorKey(new Color(1.0f, 0.98f, 0.88f), 0.0f),
                new GradientColorKey(new Color(1.0f, 0.94f, 0.72f), 0.35f),
                new GradientColorKey(new Color(1.0f, 0.56f, 0.16f), 1.0f) },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(0.95f, 0.24f),
                new GradientAlphaKey(0.55f, 0.55f),
                new GradientAlphaKey(0.0f, 1.0f) });
        Rend(flash, mGlow, ParticleSystemRenderMode.Billboard, 13);

        // 6. cross_flares: sharp 4-point gold-white glints on impact peak
        ParticleSystem flares = NewPS(root, "cross_flares", new Vector3(0f, 1.1f, 0f), Quaternion.identity);
        flares.startDelay    = 0.32f;
        flares.startLifetime = 0.42f;
        flares.startSize     = 4.4f;
        flares.startSpeed    = 0.4f;
        flares.startColor    = Color.white;
        flares.maxParticles  = 10;
        SetDuration(flares, 0.74f);
        Bursts(flares, new ParticleSystem.Burst[] { BurstAt(0f, 6) });
        Sphere(flares, 1.8f);
        RandomRange(flares, "InitialModule.startSize", 3.6f, 5.2f);
        RandomRange(flares, "InitialModule.startRotation", 0f, 6.2831853f);
        SizeCurve(flares, AnimationCurve.Linear(0f, 0.40f, 1f, 1.15f));
        ColorGrad(flares,
            new GradientColorKey[] {
                new GradientColorKey(new Color(1.0f, 0.97f, 0.84f), 0.0f),
                new GradientColorKey(new Color(1.0f, 0.68f, 0.22f), 1.0f) },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(1.0f, 0.18f),
                new GradientAlphaKey(0.75f, 0.55f),
                new GradientAlphaKey(0.0f, 1.0f) });
        Rend(flares, mFlare, ParticleSystemRenderMode.Billboard, 14);

        // 7. fireball_core: expanding additive inner fire cloud (protected by _add suffix)
        ParticleSystem fire = NewPS(root, "fireball_core", new Vector3(0f, 0.9f, 0f), Quaternion.identity);
        fire.startDelay    = 0.36f;
        fire.startLifetime = 0.72f;
        fire.startSize     = 2.4f;
        fire.startSpeed    = 1.8f;
        fire.startColor    = Color.white;
        fire.maxParticles  = 16;
        SetDuration(fire, 1.08f);
        Bursts(fire, new ParticleSystem.Burst[] { BurstAt(0f, 12) });
        Sphere(fire, 1.5f);
        RandomRange(fire, "InitialModule.startRotation", 0f, 6.2831853f);
        SizeCurve(fire, AnimationCurve.Linear(0f, 0.65f, 1f, 1.75f));
        ColorGrad(fire,
            new GradientColorKey[] {
                new GradientColorKey(new Color(1.0f, 0.85f, 0.35f), 0.0f),
                new GradientColorKey(new Color(1.0f, 0.32f, 0.06f), 0.65f),
                new GradientColorKey(new Color(0.65f, 0.10f, 0.02f), 1.0f) },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(1.0f, 0.12f),
                new GradientAlphaKey(0.75f, 0.55f),
                new GradientAlphaKey(0.0f, 1.0f) });
        Rend(fire, mFire, ParticleSystemRenderMode.Billboard, 11);

        // 8. sparks: outward-bursting 4-point fiery embers
        ParticleSystem sparks = NewPS(root, "sparks",
            new Vector3(0f, 0.4f, 0f), Quaternion.Euler(-90f, 0f, 0f));
        sparks.startDelay      = 0.38f;
        sparks.startLifetime   = 0.80f;
        sparks.startSize       = 0.50f;
        sparks.startSpeed      = 6.8f;
        sparks.startColor      = new Color(1.0f, 0.78f, 0.32f, 1f);
        sparks.maxParticles    = 48;
        sparks.gravityModifier = 1.8f;
        sparks.simulationSpace = ParticleSystemSimulationSpace.World;
        SetDuration(sparks, 1.18f);
        Bursts(sparks, new ParticleSystem.Burst[] { BurstAt(0f, 36) });
        Cone(sparks, 60f, 1.6f);
        SizeCurve(sparks, AnimationCurve.Linear(0f, 1.0f, 1f, 0.20f));
        ColorGrad(sparks,
            new GradientColorKey[] {
                new GradientColorKey(new Color(1.0f, 0.94f, 0.65f), 0.0f),
                new GradientColorKey(new Color(1.0f, 0.44f, 0.10f), 1.0f) },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(1.0f, 0.08f),
                new GradientAlphaKey(0.85f, 0.60f),
                new GradientAlphaKey(0.0f, 1.0f) });
        Rend(sparks, mSpark, ParticleSystemRenderMode.Billboard, 12);

        // 9. lingering_smoke: alpha-blended warm ember-to-charcoal smoke resolving at 1.60s
        ParticleSystem smoke = NewPS(root, "lingering_smoke",
            new Vector3(0f, 0.35f, 0f), Quaternion.Euler(-90f, 0f, 0f));
        smoke.startDelay      = 0.42f;
        smoke.startLifetime   = 1.18f;
        smoke.startSize       = 1.9f;
        smoke.startSpeed      = 1.8f;
        smoke.startColor      = Color.white;
        smoke.maxParticles    = 24;
        smoke.simulationSpace = ParticleSystemSimulationSpace.World;
        SetDuration(smoke, 1.60f);
        Bursts(smoke, new ParticleSystem.Burst[] { BurstAt(0f, 16) });
        Cone(smoke, 72f, 1.9f);
        RandomRange(smoke, "InitialModule.startRotation", 0f, 6.2831853f);
        SizeCurve(smoke, AnimationCurve.Linear(0f, 0.75f, 1f, 2.20f));
        ColorGrad(smoke,
            new GradientColorKey[] {
                new GradientColorKey(new Color(0.30f, 0.14f, 0.08f), 0.0f),
                new GradientColorKey(new Color(0.12f, 0.10f, 0.10f), 0.65f),
                new GradientColorKey(new Color(0.12f, 0.10f, 0.10f), 1.0f) },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(0.85f, 0.14f),
                new GradientAlphaKey(0.55f, 0.58f),
                new GradientAlphaKey(0.0f, 1.0f) });
        Rend(smoke, mSmoke, ParticleSystemRenderMode.Billboard, 5);

        // 10. ground_scorch: horizontal warm amber glow anchoring full 5-tile AoE footprint
        ParticleSystem scorch = NewPS(root, "ground_scorch", new Vector3(0f, 0.06f, 0f), Quaternion.identity);
        scorch.startDelay    = 0.34f;
        scorch.startLifetime = 0.98f;
        scorch.startSize     = 5.4f;
        scorch.startSpeed    = 0f;
        scorch.startColor    = new Color(1.0f, 0.48f, 0.10f, 1f);
        scorch.maxParticles  = 4;
        SetDuration(scorch, 1.32f);
        Bursts(scorch, new ParticleSystem.Burst[] { BurstAt(0f, 1) });
        SizeCurve(scorch, AnimationCurve.Linear(0f, 0.30f, 1f, 1.05f));
        ColorGrad(scorch,
            new GradientColorKey[] {
                new GradientColorKey(new Color(1.0f, 0.68f, 0.24f), 0.0f),
                new GradientColorKey(new Color(1.0f, 0.36f, 0.06f), 1.0f) },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(0.95f, 0.10f),
                new GradientAlphaKey(0.60f, 0.55f),
                new GradientAlphaKey(0.0f, 1.0f) });
        Rend(scorch, mGlow, ParticleSystemRenderMode.HorizontalBillboard, 4);

        Save(root, OUT_ATTACK);
    }

    // ---------------- helpers ----------------------------------------------
    static Material Mat(string matName, string texStem, bool additive)
    {
        string shaderName = additive ? "Particles/Additive" : "Particles/Alpha Blended";
        Shader sh = Shader.Find(shaderName);
        if (sh == null)
        {
            Debug.LogError("[DeadFlame] shader not found: " + shaderName);
            return null;
        }

        string path = MATDIR + "/" + matName + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = sh;

        string texPath = DIR + "/" + texStem + ".png";
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (tex == null)
        {
            Debug.LogError("[DeadFlame] texture missing: " + texPath);
            return null;
        }
        m.mainTexture = tex;
        if (m.HasProperty("_TintColor"))
        {
            m.SetColor("_TintColor", STANDARD_TINT);
        }
        EditorUtility.SetDirty(m);

        Debug.Log("[DeadFlame] mat " + matName + "  shader=" + sh.name
            + "  tex=" + tex.name + " " + tex.width + "x" + tex.height);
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

    static ParticleSystem NewPS(GameObject root, string name, Vector3 pos, Quaternion rot)
    {
        GameObject g = new GameObject(name);
        g.transform.parent        = root.transform;
        g.transform.localPosition = pos;
        g.transform.localRotation = rot;
        g.transform.localScale    = Vector3.one;

        ParticleSystem ps = g.AddComponent<ParticleSystem>();
        ps.loop            = false;
        ps.playOnAwake     = true;
        ps.startDelay      = 0f;
        ps.gravityModifier = 0f;
        ps.simulationSpace = ParticleSystemSimulationSpace.Local;
        ps.startRotation   = 0f;
        ParticleSystem.ShapeModule sh = ps.shape;
        sh.enabled = false;
        return ps;
    }

    static ParticleSystem.Burst BurstAt(float time, int count)
    {
        return new ParticleSystem.Burst(time, (short)count, (short)count);
    }

    static void Bursts(ParticleSystem ps, ParticleSystem.Burst[] bursts)
    {
        ParticleSystem.EmissionModule em = ps.emission;
        em.enabled = true;
        em.rate = new ParticleSystem.MinMaxCurve(0f);
        em.SetBursts(bursts);
    }

    static void Box(ParticleSystem ps, Vector3 size)
    {
        ParticleSystem.ShapeModule sh = ps.shape;
        sh.enabled   = true;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.box       = size;
    }

    static void Sphere(ParticleSystem ps, float radius)
    {
        ParticleSystem.ShapeModule sh = ps.shape;
        sh.enabled   = true;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius    = radius;
    }

    static void Cone(ParticleSystem ps, float angle, float radius)
    {
        ParticleSystem.ShapeModule sh = ps.shape;
        sh.enabled   = true;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle     = angle;
        sh.radius    = radius;
    }

    static void SizeCurve(ParticleSystem ps, AnimationCurve curve)
    {
        ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size    = new ParticleSystem.MinMaxCurve(1f, curve);
    }

    static void ColorGrad(ParticleSystem ps, GradientColorKey[] colors, GradientAlphaKey[] alphas)
    {
        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(colors, alphas);
        col.color = new ParticleSystem.MinMaxGradient(g);
    }

    static void RandomRange(ParticleSystem ps, string propPath, float min, float max)
    {
        SerializedObject so = new SerializedObject(ps);
        BattleFxSet.SetRandomConst(so, propPath, min, max);
        so.ApplyModifiedProperties();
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
        r.sharedMaterial  = m;
        r.renderMode      = mode;
        r.maxParticleSize = 10f;
        r.sortingOrder    = order;
    }

    static void RendStretch(ParticleSystem ps, Material m, float lengthScale, int order)
    {
        ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial      = m;
        r.renderMode          = ParticleSystemRenderMode.Stretch;
        r.lengthScale         = lengthScale;
        r.velocityScale       = 0f;
        r.cameraVelocityScale = 0f;
        r.maxParticleSize     = 10f;
        r.sortingOrder        = order;
    }

    static void Save(GameObject root, string path)
    {
        PrefabUtility.CreatePrefab(path, root);
        Object.DestroyImmediate(root);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        AssetImporter ai = AssetImporter.GetAtPath(path);
        if (ai != null)
        {
            ai.assetBundleName = BUNDLE;
            ai.SaveAndReimport();
        }
    }

    static void Verify(string path)
    {
        GameObject chk = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (chk == null)
        {
            Debug.LogError("[DeadFlame] prefab did not save: " + path);
            return;
        }
        AssetImporter ai = AssetImporter.GetAtPath(path);
        ParticleSystem[] pss = chk.GetComponentsInChildren<ParticleSystem>(true);
        CEBattleWeaponBuff b = chk.GetComponent<CEBattleWeaponBuff>();
        Debug.Log("[DeadFlame] SAVED " + path
            + "  bundle=" + (ai != null ? ai.assetBundleName : "?")
            + "  systems=" + pss.Length
            + (b != null ? ("  m_ApplyTime=" + b.m_ApplyTime.ToString("F2")) : ""));
        for (int i = 0; i < pss.Length; i++)
        {
            ParticleSystemRenderer r = pss[i].GetComponent<ParticleSystemRenderer>();
            Debug.Log("[DeadFlame]   " + pss[i].name
                + "  delay=" + pss[i].startDelay.ToString("F2")
                + "  life=" + pss[i].startLifetime.ToString("F2")
                + "  size=" + pss[i].startSize.ToString("F2")
                + "  speed=" + pss[i].startSpeed.ToString("F2")
                + "  mode=" + r.renderMode
                + "  mat=" + (r.sharedMaterial == null ? "NULL" : r.sharedMaterial.name));
        }
    }
}
