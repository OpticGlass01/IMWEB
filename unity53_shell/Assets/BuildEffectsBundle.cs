using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// ============================================================================
// MOE > Build Effects Bundle (Android) - Path-independent Unity 5.3.3p3 shell
//
// Coordinates:
//   1) Weapon/offline melee prefabs (offline_melee, offline_shockwave)
//   2) ParticleSystem caps (maxParticles <= 256), active PS GOs, stray component
//      cleanup (Animator/Light/Collider), and builtin particle shader policy
//      (Particles/Additive _TintColor=0.5, Particles/Alpha Blended 0.5 preserving
//      708/204 [0,0,0,0.5] dark underlay, Particles/Additive (Soft) ONLY on
//      original 4x4 explosions)
//   3) Android texture importer policy (ETC_RGB4 / ETC2_RGBA8, no mipmaps, <=256)
//   4) Explicit pruning of superseded & APK-duplicated common FX vs retention
//      of the 32 battle FX + offline_melee + offline_shockwave
//   5) LZ4 ChunkBasedCompression AssetBundle build targeting Android
// ============================================================================
public class BuildEffectsBundle
{
    public const string BUNDLE_NAME = "effects";
    public const int MAX_PARTICLES_CAP = 256;
    public const int MAX_TEX_SIZE = 256;

    static readonly Color STANDARD_TINT = new Color(0.5f, 0.5f, 0.5f, 0.5f);
    static readonly Color DARK_UNDERLAY_TINT = new Color(0f, 0f, 0f, 0.5f);

    public static readonly string[] PRUNE_PREFABS = new string[]
    {
        "1184_beam_attack_hit",
        "1184_beam_attack_hit_red",
        "424_missile_attack_hit_alt",
        "death_suit",
        "death_suit_boss",
        "booster_ally",
        "booster_enemy",
        "dash_ally_booster",
        "dash_ally_sonic_boom",
        "dash_enemy_booster",
        "dash_enemy_sonic_boom",
        "mp_apply",
        "mp_drop",
        "level_up",
        "battle_check_off",
        "battle_check_on",
    };

    public static readonly string[] RETAIN_PREFABS = new string[]
    {
        "hp_script_healing_hit",
        "hand_attack",
        "hand_charge",
        "laser_beam",
        "laser_beam_orange",
        "laser_beam_purple",
        "laser_beam_red",
        "missile_02",
        "big_spike_hit_orange",
        "big_x_burst_orange",
        "big_fire_explosion",
        "knockback_hit",
        "purple_laser",
        "purple_laser_heavy",
        "purple_laser_hit",
        "arc_laser",
        "306_melee_attack_action",
        "204_melee_attack_action",
        "708_melee_attack_action",
        "424_missile_attack_action",
        "424_missile_attack_hit",
        "784_bullet_attack_action",
        "784_bullet_attack_projectile",
        "784_bullet_attack_hit",
        "1184_beam_attack_action",
        "1184_beam_attack_action_orange",
        "1184_beam_attack_action_purple",
        "1184_beam_attack_action_red",
        "1184_beam_attack_hit_orange",
        "1184_beam_attack_hit_purple",
        "hit_blue_beam_sparkle",
        "hit_red_laser_sparkle",
        "offline_melee",
        "offline_shockwave",
    };

    [MenuItem("MOE/Build Effects Bundle (Android)")]
    public static void BuildAll()
    {
        EnsureOfflineWeaponPrefabs();
        BuildUltimateHandPrefab.Build();
        SanitizeAndTagEffects();
        BuildBundles();
    }

    public static string ResolveOutputDir()
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-bundleOut" && !string.IsNullOrEmpty(args[i + 1]))
            {
                return Path.GetFullPath(args[i + 1]);
            }
        }
        string envOut = Environment.GetEnvironmentVariable("MOE_BUNDLE_OUT");
        if (!string.IsNullOrEmpty(envOut))
        {
            return Path.GetFullPath(envOut);
        }
        return Path.GetFullPath("AssetBundlesAndroid");
    }

    public static void EnsureOfflineWeaponPrefabs()
    {
        BattleFxSet.Dir(BattleFxSet.OUT);
        BuildOfflineMeleePrefab("offline_melee", false);
        BuildOfflineMeleePrefab("offline_shockwave", true);
        AssetDatabase.SaveAssets();
    }

    static void BuildOfflineMeleePrefab(string name, bool withShockwaveRing)
    {
        GameObject root = new GameObject(name);
        CEBattleWeaponMelee melee = root.AddComponent<CEBattleWeaponMelee>();
        melee.m_AttackDamageTime = new float[] { 0.3f };
        melee.m_MoveSpeed = 0f;

        if (withShockwaveRing)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(BattleFxSet.TEX + "shockwave07.png");
            if (tex != null)
            {
                Material mat = BattleFxSet.LoadOrCreateParticleMat(
                    BattleFxSet.MAT + "shockwave07.mat",
                    tex,
                    "Particles/Additive",
                    STANDARD_TINT);
                ParticleSystem ring = BattleFxSet.NewPS(root.transform, "shockwave", mat);
                BattleFxSet.Burst(ring, 0f, 1);
                ring.startLifetime = 0.4f;
                ring.startSize = 3.0f;
                ring.maxParticles = 4;
                ParticleSystemRenderer r = ring.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                r.sharedMaterial = mat;
                r.maxParticleSize = 4f;
            }
        }

        string p = BattleFxSet.OUT + name + ".prefab";
        PrefabUtility.CreatePrefab(p, root);
        UnityEngine.Object.DestroyImmediate(root);
        AssetImporter ai = AssetImporter.GetAtPath(p);
        if (ai != null)
        {
            ai.assetBundleName = BUNDLE_NAME;
            ai.SaveAndReimport();
        }
    }

    public static void SanitizeAndTagEffects()
    {
        HashSet<string> pruneSet = new HashSet<string>(PRUNE_PREFABS);
        HashSet<string> retainSet = new HashSet<string>(RETAIN_PREFABS);
        Dictionary<string, string> prefabByName = new Dictionary<string, string>();

        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new string[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string name = Path.GetFileNameWithoutExtension(path);

            if (pruneSet.Contains(name))
            {
                AssetImporter ai = AssetImporter.GetAtPath(path);
                if (ai != null && !string.IsNullOrEmpty(ai.assetBundleName))
                {
                    ai.assetBundleName = "";
                    ai.SaveAndReimport();
                }
                continue;
            }

            if (retainSet.Contains(name))
            {
                // Prefer Assets/fx_battle/Custom or Assets/laser or Assets/missile or Assets/ult_hand over Draft
                if (path.Contains("/Draft/") || path.Contains("/rec_draft/")) continue;
                if (!prefabByName.ContainsKey(name) || path.Contains("/Custom/"))
                {
                    prefabByName[name] = path;
                }
            }
        }

        foreach (KeyValuePair<string, string> kv in prefabByName)
        {
            SanitizePrefab(kv.Key, kv.Value);
            AssetImporter ai = AssetImporter.GetAtPath(kv.Value);
            if (ai != null)
            {
                ai.assetBundleName = BUNDLE_NAME;
                ai.SaveAndReimport();
            }
        }
        AssetDatabase.SaveAssets();
    }

    // SkillFxBuilder(fx_tools/recipe)로 만든 폴더. 셰이더는 레시피의 blend 열이 정하므로 텍스처 이름 규칙으로 바꾸지 않는다.
    static readonly string[] RECIPE_DIRS = new string[]
    {
        "Assets/ult_emily/", "Assets/ult_eres/", "Assets/ult_puris/", "Assets/ult_jini/", "Assets/ult_rabi/", "Assets/ult_ariel/",
        "Assets/ult_airin/", "Assets/ult_neiz/", "Assets/ult_debi/", "Assets/ult_anna/", "Assets/ult_april/",
        "Assets/ult_aki/", "Assets/ult_qubi/", "Assets/ult_maydi/", "Assets/ult_yulia/", "Assets/ult_mayo/",
        "Assets/ult_rita/", "Assets/ult_rasis/", "Assets/ult_kana/", "Assets/ult_rodi/", "Assets/ult_karu/",
        "Assets/ult_florence/", "Assets/ult_rahel/", "Assets/ult_ophelia/", "Assets/ult_madeleine/", "Assets/ult_crua/", "Assets/ult_miku/",
        "Assets/ult_bri/", "Assets/ult_noel/", "Assets/ult_lucy/", "Assets/ult_rocinante/", "Assets/ult_laila/", "Assets/ult_ami/",
    };

    static void SanitizePrefab(string prefabName, string path)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null) return;
        GameObject inst = PrefabUtility.InstantiatePrefab(asset) as GameObject;
        if (inst == null) inst = UnityEngine.Object.Instantiate(asset) as GameObject;
        if (inst == null) return;
        inst.name = prefabName;

        bool dirty = false;
        foreach (Animator a in inst.GetComponentsInChildren<Animator>(true)) { UnityEngine.Object.DestroyImmediate(a); dirty = true; }
        foreach (Light l in inst.GetComponentsInChildren<Light>(true)) { UnityEngine.Object.DestroyImmediate(l); dirty = true; }
        foreach (Collider c in inst.GetComponentsInChildren<Collider>(true)) { UnityEngine.Object.DestroyImmediate(c); dirty = true; }

        bool isDarkMelee = (prefabName == "708_melee_attack_action" || prefabName == "204_melee_attack_action");

        foreach (ParticleSystem ps in inst.GetComponentsInChildren<ParticleSystem>(true))
        {
            if (ps.maxParticles > MAX_PARTICLES_CAP)
            {
                ps.maxParticles = MAX_PARTICLES_CAP;
                dirty = true;
            }
            if (!ps.gameObject.activeSelf)
            {
                ps.gameObject.SetActive(true);
                ps.playOnAwake = false;
                ParticleSystem.EmissionModule em = ps.emission;
                em.enabled = false;
                em.rate = new ParticleSystem.MinMaxCurve(0f);
                em.SetBursts(new ParticleSystem.Burst[0]);
                dirty = true;
            }

            ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
            if (r != null && r.sharedMaterial != null)
            {
                Material m = r.sharedMaterial;
                string texName = m.mainTexture != null ? m.mainTexture.name : "";
                bool fromRecipe = m.shader != null && Array.Exists(RECIPE_DIRS, d => path.StartsWith(d));
                string targetShader = fromRecipe ? m.shader.name : BattleFxSet.StandardShaderFor(texName, m);
                bool keepDark = isDarkMelee && BattleFxSet.IsDarkUnderlay(m);
                Color targetTint = keepDark ? DARK_UNDERLAY_TINT : STANDARD_TINT;

                if (m.shader == null || m.shader.name != targetShader)
                {
                    Shader sh = Shader.Find(targetShader);
                    if (sh != null) { m.shader = sh; EditorUtility.SetDirty(m); dirty = true; }
                }
                if (m.HasProperty("_TintColor"))
                {
                    Color cur = m.GetColor("_TintColor");
                    if (keepDark)
                    {
                        if (cur != DARK_UNDERLAY_TINT) { m.SetColor("_TintColor", DARK_UNDERLAY_TINT); EditorUtility.SetDirty(m); }
                    }
                    else if (m.shader != null && m.shader.name != "Particles/Additive (Soft)")
                    {
                        if (cur != STANDARD_TINT) { m.SetColor("_TintColor", STANDARD_TINT); EditorUtility.SetDirty(m); }
                    }
                }
                if (m.mainTexture != null)
                {
                    string texPath = AssetDatabase.GetAssetPath(m.mainTexture);
                    if (!string.IsNullOrEmpty(texPath))
                    {
                        TextureImporter ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
                        bool hasAlpha = (ti != null && (ti.DoesSourceTextureHaveAlpha() || ti.alphaIsTransparency))
                            || targetShader == "Particles/Alpha Blended";
                        BattleFxSet.ConfigureFxTextureImporter(texPath, hasAlpha);
                    }
                }
            }
        }

        if (dirty)
        {
            PrefabUtility.CreatePrefab(path, inst);
        }
        UnityEngine.Object.DestroyImmediate(inst);
    }

    public static void BuildBundles()
    {
        string outDir = ResolveOutputDir();
        if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);

        List<string> assetPaths = new List<string>();
        foreach (string p in AssetDatabase.GetAssetPathsFromAssetBundle(BUNDLE_NAME))
        {
            string name = Path.GetFileNameWithoutExtension(p);
            if (Array.IndexOf(RETAIN_PREFABS, name) >= 0)
            {
                assetPaths.Add(p);
            }
        }

        AssetBundleBuild[] builds = new AssetBundleBuild[]
        {
            new AssetBundleBuild
            {
                assetBundleName = BUNDLE_NAME,
                assetNames = assetPaths.ToArray(),
            }
        };

        BuildPipeline.BuildAssetBundles(
            outDir,
            builds,
            BuildAssetBundleOptions.ChunkBasedCompression,
            BuildTarget.Android);
        AssetDatabase.Refresh();
        Debug.Log("[EffectsBundle] built " + assetPaths.Count + " prefabs (LZ4 ChunkBasedCompression) -> " + outDir);
    }
}
