# Dead Flame Ultimate VFX Replacement Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the legacy `hand_charge` / `hand_attack` ultimate prefabs with a Unity 5.3.3p3 Android Dead Flame particle effect built exclusively from the 5 VFX textures in `source_trove/일러스트/픽시/오리지널/레아스`, decouple unrelated `ability_tbl.xml` rows, and publish the verified package to `IMWEB` branch `Particle_Effects`.

**Architecture:** Pure Shuriken particle implementation (Approach A) in `BuildUltimateHandPrefab.cs` using angled `Box` + `ParticleSystemRenderMode.Stretch` emitters for parallel diagonal flame beams and `Billboard`/`HorizontalBillboard` layers for bokeh orbs, damage-synced flash crescendo, 4-point cross flares, additive fire cloud, sparks, and alpha-blended dark smoke. `BuildEffectsBundle.BuildAll()` invokes `BuildUltimateHandPrefab.Build()` before sanitization, while `BattleFxSet.IsAlphaBlendedFx()` guards `_add` materials so `df_fire_add` retains `Particles/Additive`.

**Tech Stack:** Unity 5.3.3p3 C# Editor scripting (`UnityEditor`, `ParticleSystem`, `SerializedObject`), Android ETC/ETC2 `.meta` TextureImporter YAML, XML (`ability_tbl.xml`), Python `pytest` static verification, Git LFS (`IMWEB` `Particle_Effects`).

**Spec:** `VARRYUP_SIA/docs/superpowers/specs/2026-12-28-dead-flame-ultimate-vfx-design.md`

## Global Constraints

- Texture source strictly limited to `MasterOfEternity_1.1.7_APKPure\source_trove\일러스트\픽시\오리지널\레아스`: ONLY `Default_Particle.png`, `glow_ball2_grey.png`, `Real_Smoke_VFX.png`, `dust_star04.png`, `max_particle_03.png`.
- Zero legacy hand textures (`hand_attack.png`, `shockwave_a.png`, `glowring04.png`, `glow_ball_purple.png`, `spark01.png`, `dust_stone.png`), old hand `.mat` files, or stale binary hand `.prefab`s may remain in `Assets/ult_hand/`.
- Android texture import: `glow_ball2_grey.png` → `ETC_RGB4 (34)`, `alphaIsTransparency: 0`; `Default_Particle.png`, `Real_Smoke_VFX.png`, `dust_star04.png`, and **`max_particle_03.png`** → `ETC2_RGBA8 (47)`, `alphaIsTransparency: 1`; all 5 have `enableMipMap: 0` and `maxTextureSize: 256`.
- Builtin particle shaders only (`Particles/Additive`, `Particles/Alpha Blended`), `_TintColor = (0.5, 0.5, 0.5, 0.5)`, zero `Mobile/Particles/*`, zero `.material =` assignments (use `r.sharedMaterial`), zero stray `Animator`/`Light`/`Collider`.
- Unity 5.3.3p3 C# API only: no `MainModule`/`.main`, `rateOverTime`, `TextureImporterType.Default`, `TextureImporterPlatformSettings`, `SaveAsPrefabAsset`; use `BattleFxSet.SetRandomConst(so, ...)` + `so.ApplyModifiedProperties()` for random `startSize` / `startRotation`, and `SerializedObject` `lengthInSec` on every `ParticleSystem`.
- Zero hardcoded user/drive paths (`E:\`, `C:\Users\<user>`) anywhere in `_unity_missile/Assets/*.cs` (including comments).
- `CEBattleSkillShower.cs` / `Assembly-CSharp` untouched; `hand_charge` root attaches `CEBattleWeaponBuff` (`m_ApplyTime = 1.20f`, `m_VictimTarget = false`); `maxParticles <= 256` per PS; `r.maxParticleSize = 10f`; `r.cameraVelocityScale = 0f` and `r.velocityScale = 0f` on every `Stretch` renderer.
- `VARRYUP_SIA` stays on `Strategy` with zero new commits; push final package via Git LFS to `https://github.com/OpticGlass01/IMWEB` branch `Particle_Effects`.

## Review Focus

1. **`max_particle_03.png` white-square artifact under `ETC_RGB4`:** `max_particle_03` stores `RGB=255` where `alpha=0`; if its `.meta` or C# importer sets `ETC_RGB4` (`34`) or `alphaIsTransparency: 0`, cross flares render as opaque white squares (pinned in Task 1 & Task 2).
2. **`BuildEffectsBundle.SanitizePrefab()` downgrading `df_fire_add`:** `BattleFxSet.IsAlphaBlendedFx()` previously matched all `Real_Smoke*` textures; without an explicit `_add` opt-out before `Real_Smoke`, sanitization silently converts `df_fire_add` to `Particles/Alpha Blended` (pinned in Task 2).
3. **Unity 5.3.3p3 compile breaks & camera-pan beam warp:** Using Unity 5.5+ APIs (`.main`, `MinMaxCurve` on `startSize`) fails compilation on the Unity 5.3 build PC, and omitting `cameraVelocityScale = 0f` on `Stretch` renderers skews diagonal beams during camera pan (pinned in Task 2).
4. **Dangling `.meta` files or stale hand assets surviving cleanup:** Deleting legacy PNGs/materials/prefabs without removing their `.meta` files breaks `test_zero_dangling_meta_files_in_unity_missile_assets`, and keeping stale binary `.prefab`s risks shipping the old purple hand (pinned in Task 1 & Task 2).
5. **Delivery drift or `VARRYUP_SIA` `Strategy` branch pollution:** Failing to mirror all updated files into `IMWEB` `Particle_Effects` or accidentally committing inside `VARRYUP_SIA` breaks downstream handoff or dirties unrelated branch history (pinned in Task 4).

---

### Task 1: Replace `Assets/ult_hand/` with Strict 5 `레아스` Textures, Android `.meta`s, and Legacy Cleanup

**Files:**
- Delete: `<BUILD>\_unity_missile\Assets\ult_hand\{hand_attack,shockwave_a,glowring04,glow_ball_purple,spark01,dust_stone}.png` and their `.meta` files
- Delete: `<BUILD>\_unity_missile\Assets\ult_hand\Materials\{hand_attack,shockwave,glowring,glow_purple,spark,dust}.mat` and their `.meta` files
- Delete: `<BUILD>\_unity_missile\Assets\ult_hand\{hand_charge,hand_attack}.prefab` and their `.meta` files
- Create: `<BUILD>\_unity_missile\Assets\ult_hand\{Default_Particle,glow_ball2_grey,Real_Smoke_VFX,dust_star04,max_particle_03}.png` and matching `.png.meta` files
- Test: `<BUILD>\fx_tools\test_fx_build_scripts.py`

**Interfaces:**
- Consumes: Source PNGs from `<GAME>\MasterOfEternity_1.1.7_APKPure\source_trove\일러스트\픽시\오리지널\레아스\` (exact `-CAB-...` filenames in Spec §3).
- Produces: Clean `Assets/ult_hand/` containing ONLY the 5 canonical PNGs + Unity 5.3 `.meta` files (matching `dust_stone.png.meta` / `shockwave_a.png.meta` YAML schema) and empty `Assets/ult_hand/Materials/` directory (retaining `Materials.meta`).

- [ ] **Step 1: Add failing texture-hygiene & `.meta` format test to `test_fx_build_scripts.py`**

Add `test_ult_hand_contains_only_five_leahs_textures_with_android_metas()` to `<BUILD>\fx_tools\test_fx_build_scripts.py` asserting:
- `Assets/ult_hand/*.png` set is strictly `{"Default_Particle.png", "glow_ball2_grey.png", "Real_Smoke_VFX.png", "dust_star04.png", "max_particle_03.png"}`.
- Each PNG matches the exact SHA-256 of its `-CAB-...` source file in `source_trove/일러스트/픽시/오리지널/레아스` (when source folder is present).
- Zero `.mat` files from the legacy hand set (`hand_attack.mat`, `shockwave.mat`, `glowring.mat`, `glow_purple.mat`, `spark.mat`, `dust.mat`) and zero stale binary `hand_charge.prefab` / `hand_attack.prefab` remain in `Assets/ult_hand/`.
- Each of the 5 `.png.meta` files has a unique valid 32-hex `guid:`, `enableMipMap: 0`, `maxTextureSize: 256`, and exact format/alpha pair:
  - `glow_ball2_grey.png.meta`: `textureFormat: 34`, `alphaIsTransparency: 0`
  - `Default_Particle.png.meta`, `Real_Smoke_VFX.png.meta`, `dust_star04.png.meta`, `max_particle_03.png.meta`: `textureFormat: 47`, `alphaIsTransparency: 1`.

- [ ] **Step 2: Run the new test to verify it fails**

Run: `pytest <BUILD>\fx_tools\test_fx_build_scripts.py -k test_ult_hand_contains_only_five_leahs_textures_with_android_metas -v`
Expected: FAIL (legacy hand PNGs/materials/prefabs still present, 5 `레아스` PNGs missing).

- [ ] **Step 3: Clean `Assets/ult_hand/` and copy the 5 `레아스` PNGs with Unity 5.3 `.meta` files**

- Remove the 6 obsolete PNGs + `.meta`s, 6 old `Materials/*.mat` + `.meta`s, and stale `hand_charge.prefab` / `hand_attack.prefab` + `.meta`s (keep `Assets/ult_hand/Materials/` directory and `Materials.meta`).
- Copy byte-for-byte from `source_trove\일러스트\픽시\오리지널\레아스`:
  - `Default_Particle-CAB-b69e37a1cde6d4db96842ab5123b6e3b-16524887457758830099.png` → `Default_Particle.png`
  - `glow_ball2_grey-CAB-b69e37a1cde6d4db96842ab5123b6e3b-10138854807765460185.png` → `glow_ball2_grey.png`
  - `Real_Smoke_VFX-CAB-b69e37a1cde6d4db96842ab5123b6e3b-3922390806253282944.png` → `Real_Smoke_VFX.png`
  - `dust_star04-CAB-b69e37a1cde6d4db96842ab5123b6e3b-8891000646852262176.png` → `dust_star04.png`
  - `max_particle_03-CAB-b69e37a1cde6d4db96842ab5123b6e3b-13302578287227935450.png` → `max_particle_03.png`
- Generate Unity 5.3 `TextureImporter` `.meta` files (matching the 57-line YAML structure of the removed `ult_hand/*.png.meta`) with 5 fresh unique 32-hex GUIDs, `enableMipMap: 0`, `maxTextureSize: 256`, `textureFormat: 34` / `alphaIsTransparency: 0` for `glow_ball2_grey.png.meta`, and `textureFormat: 47` / `alphaIsTransparency: 1` for the other 4.

- [ ] **Step 4: Run texture-hygiene & dangling-meta tests to verify they pass**

Run: `pytest <BUILD>\fx_tools\test_fx_build_scripts.py -k "test_ult_hand_contains_only_five_leahs_textures_with_android_metas or test_zero_dangling_meta_files_in_unity_missile_assets" -v`
Expected: 2 passed.

---

### Task 2: Rewrite `BuildUltimateHandPrefab.cs` (Dead Flame) and Wire `BattleFxSet.cs` + `BuildEffectsBundle.cs`

**Files:**
- Modify: `<BUILD>\_unity_missile\Assets\BuildUltimateHandPrefab.cs`
- Modify: `<BUILD>\_unity_missile\Assets\BattleFxSet.cs:343-353`
- Modify: `<BUILD>\_unity_missile\Assets\BuildEffectsBundle.cs:89-96`
- Modify Test: `<BUILD>\fx_tools\test_fx_build_scripts.py`

**Interfaces:**
- Consumes: Task 1's 5 PNGs in `Assets/ult_hand/`; `BattleFxSet.ConfigureFxTextureImporter(string texPath, bool forceAlpha)` (`BattleFxSet.cs:393`); `BattleFxSet.SetRandomConst(SerializedObject so, string path, float min, float max)` (`BattleFxSet.cs:549`).
- Produces:
  - `public static void BuildUltimateHandPrefab.Build()` with `[MenuItem("MOE/Build Ultimate Hand Prefabs")]`, generating the 6 `df_*` materials in `Assets/ult_hand/Materials/` and saving `Assets/ult_hand/hand_charge.prefab` + `Assets/ult_hand/hand_attack.prefab` tagged to bundle `"effects"`.
  - `BattleFxSet.IsAlphaBlendedFx(string texName, Material srcMat)` returning `false` when `srcMat != null && srcMat.name.EndsWith("_add")`.
  - `BuildEffectsBundle.BuildAll()` calling `BuildUltimateHandPrefab.Build();` after `EnsureOfflineWeaponPrefabs();` and before `SanitizeAndTagEffects();`.

- [ ] **Step 1: Replace legacy hand test and add Dead Flame + sanitizer + bundle-hook tests in `test_fx_build_scripts.py`**

In `<BUILD>\fx_tools\test_fx_build_scripts.py`:
- Replace `test_build_ultimate_hand_prefab_fixes_duration_and_max_particle_size_preserving_hand_shape` with `test_build_ultimate_hand_prefab_dead_flame_spec_and_sanitizer_hooks()` asserting:
  - `BuildUltimateHandPrefab.cs`:
    - `public static void Build()` signature and `[MenuItem("MOE/Build Ultimate Hand Prefabs")]`.
    - References ONLY the 5 `레아스` texture stems (`Default_Particle`, `glow_ball2_grey`, `Real_Smoke_VFX`, `dust_star04`, `max_particle_03`) and zero legacy hand texture names (`"hand_attack"`, `"shockwave_a"`, `"glowring04"`, `"glow_ball_purple"`, `"spark01"`, `"dust_stone"` as texture arguments; zero `FALL_HEIGHT`, `HAND_SIZE`, `PURPLE_HAND`, `charge_ball`, `charge_ring`).
    - Calls `BattleFxSet.ConfigureFxTextureImporter` with `false` for `glow_ball2_grey` and `true` for the other 4 (especially `max_particle_03`).
    - Defines all 6 material names (`df_beam_add`, `df_glow_add`, `df_flare_add`, `df_spark_add`, `df_fire_add`, `df_smoke_alpha`), `APPLY_TIME = 1.20f`, `CEBattleWeaponBuff`, all 5 `hand_charge` layers (`charge_core`, `charge_flare`, `charge_vortex_streaks`, `charge_embers`, `charge_ground_glow`), and all 10 `hand_attack` layers (`guide_streaks`, `beam_torrent`, `beam_glow_bed`, `bokeh_orbs`, `flash_core`, `cross_flares`, `fireball_core`, `sparks`, `lingering_smoke`, `ground_scorch`).
    - Uses `ParticleSystemRenderMode.Stretch`, sets `cameraVelocityScale = 0f`, `velocityScale = 0f`, `maxParticleSize = 10f`, `sharedMaterial`, `lengthInSec`, `BattleFxSet.SetRandomConst`, `Quaternion.LookRotation`, `ParticleSystemShapeType.Box`, `Particles/Additive`, and `Particles/Alpha Blended`; zero `Mobile/Particles/*`.
    - Every literal `maxParticles` assignment is `<= 256`.
  - `BattleFxSet.cs`: `IsAlphaBlendedFx` checks `EndsWith("_add")` and returns `false` BEFORE `Real_Smoke`.
  - `BuildEffectsBundle.cs`: `BuildAll()` calls `BuildUltimateHandPrefab.Build()` after `EnsureOfflineWeaponPrefabs()` and before `SanitizeAndTagEffects()`.
- Update `test_all_retain_prefabs_exist_on_disk_or_synthesized()` so synthesized prefabs are `("offline_melee", "offline_shockwave", "hand_charge", "hand_attack")` (verified alongside `BuildUltimateHandPrefab.Build()` presence in `BuildAll()`).

- [ ] **Step 2: Run `test_fx_build_scripts.py` to verify the new tests fail**

Run: `pytest <BUILD>\fx_tools\test_fx_build_scripts.py -v`
Expected: FAIL on `test_build_ultimate_hand_prefab_dead_flame_spec_and_sanitizer_hooks` and `test_all_retain_prefabs_exist_on_disk_or_synthesized`.

- [ ] **Step 3: Guard `BattleFxSet.IsAlphaBlendedFx` and hook `BuildEffectsBundle.BuildAll`**

- In `<BUILD>\_unity_missile\Assets\BattleFxSet.cs:343-353`, immediately after the `sword_02alpha` check in `IsAlphaBlendedFx(string texName, Material srcMat)`, insert:
  `if (srcMat != null && srcMat.name.EndsWith("_add")) return false;`
- In `<BUILD>\_unity_missile\Assets\BuildEffectsBundle.cs:90-95`, insert `BuildUltimateHandPrefab.Build();` inside `BuildAll()` between `EnsureOfflineWeaponPrefabs();` and `SanitizeAndTagEffects();`.

- [ ] **Step 4: Rewrite `BuildUltimateHandPrefab.cs` for Dead Flame (Approach A)**

In `<BUILD>\_unity_missile\Assets\BuildUltimateHandPrefab.cs`:
- Header comment uses relative path `source_trove/일러스트/픽시/오리지널/레아스` (no `C:\Users\<user>` or `E:\`).
- `public static void Build()` with `[MenuItem("MOE/Build Ultimate Hand Prefabs")]`:
  1. Ensure `MATDIR = "Assets/ult_hand/Materials"` exists.
  2. Call `BattleFxSet.ConfigureFxTextureImporter(DIR + "/glow_ball2_grey.png", false);` and `BattleFxSet.ConfigureFxTextureImporter(..., true);` for `Default_Particle.png`, `Real_Smoke_VFX.png`, `dust_star04.png`, `max_particle_03.png`.
  3. Load-or-create the 6 materials from Spec §5.2 (`df_beam_add`, `df_glow_add`, `df_flare_add`, `df_spark_add`, `df_fire_add` using `Particles/Additive`; `df_smoke_alpha` using `Particles/Alpha Blended`), all with `_TintColor = new Color(0.5f, 0.5f, 0.5f, 0.5f)`.
  4. Build `hand_charge.prefab` (`APPLY_TIME = 1.20f`, root `CEBattleWeaponBuff` with `m_ApplyTime = 1.20f`, `m_VictimTarget = false`) with the exact 5 child layers in Spec §5.3 (`charge_core`, `charge_flare`, `charge_vortex_streaks`, `charge_embers`, `charge_ground_glow`).
  5. Build `hand_attack.prefab` (`1.60s` total, `SPAWN_POS = (-3.6f, 4.6f, -1.6f)`, `TARGET_POS = (0f, 0.9f, 0f)`, `SLASH_ROT = Quaternion.LookRotation((TARGET_POS - SPAWN_POS).normalized)`) with the exact 10 child layers in Spec §5.4 (`guide_streaks`, `beam_torrent`, `beam_glow_bed`, `bokeh_orbs`, `flash_core`, `cross_flares`, `fireball_core`, `sparks`, `lingering_smoke`, `ground_scorch`).
  6. Use helper methods for: multi-burst emission (`Bursts(ps, Burst[])`), `Box` (`sh.shapeType = ParticleSystemShapeType.Box; sh.box = size;`), `Sphere` (`ParticleSystemShapeType.Sphere; sh.radius = r;`), `Cone`, `ColorGrad(ps, GradientColorKey[], GradientAlphaKey[])`, `SizeCurve(ps, AnimationCurve)`, `RandomRange(ps, propPath, min, max)` wrapping `BattleFxSet.SetRandomConst(so, ...) + so.ApplyModifiedProperties()`, `SetDuration(ps, duration)` setting `lengthInSec`, `Rend` (`sharedMaterial`, `maxParticleSize = 10f`, `sortingOrder`), and `RendStretch` (also setting `renderMode = ParticleSystemRenderMode.Stretch`, `lengthScale`, `velocityScale = 0f`, `cameraVelocityScale = 0f`).
  7. Save both prefabs, tag `"effects"`, `AssetDatabase.SaveAssets()`, and run `Verify(OUT_CHARGE)` / `Verify(OUT_ATTACK)`.

- [ ] **Step 5: Run the entire `test_fx_build_scripts.py` suite to verify all checks pass**

Run: `pytest <BUILD>\fx_tools\test_fx_build_scripts.py -v`
Expected: ALL tests PASS (zero skipped, zero failed, including Unity 5.3 API check, zero `.material =`, zero hardcoded paths, zero dangling `.meta`, and Dead Flame spec assertions).

---

### Task 3: Rewire Unrelated Rows in `ability_tbl.xml` and Sync `test_offline_vfx_tables.py`

**Files:**
- Modify: `<GAME>\VARRYUP_SIA\game\offline_tables\ability_tbl.xml:5,18,24,27,50`
- Modify Test: `<GAME>\VARRYUP_SIA\game\tools\test_offline_vfx_tables.py:98-125`

**Interfaces:**
- Consumes: `RETAINED_32_PREFABS` in `test_offline_vfx_tables.py` (`big_fire_explosion`, `hp_script_healing_hit`, `hand_charge`, `hand_attack`).
- Produces: Updated `ability_tbl.xml` where `hand_charge` / `hand_attack` are used exclusively by AoE shower ultimates `7011`, `4242`, `11562`.

- [ ] **Step 1: Update assertions and add exclusivity test in `test_offline_vfx_tables.py`**

In `<GAME>\VARRYUP_SIA\game\tools\test_offline_vfx_tables.py`:
- Rename/update `test_melee_rows_7003_12042_12242_use_hand_attack` → `test_melee_rows_7003_12042_12242_use_big_fire_explosion` asserting `row["effect_hit"] == "big_fire_explosion"` for `7003`, `12042`, `12242`.
- Update `test_ally_healing_and_buff_rows_rewired_off_784_bullet` so `expected_hits` asserts `"hp_script_healing_hit"` for `7841`, `7842`, and `80041`.
- Add `test_dead_flame_hand_prefabs_exclusive_to_shower_ultimates()` asserting that across ALL rows and ALL `EFFECT_COLUMNS` in `ability_tbl.xml`, the set of rows referencing `hand_charge` or `hand_attack` is strictly `{"7011", "4242", "11562"}`, and each of those 3 has `effect_projectile == "hand_charge"` and `effect_hit == "hand_attack"`.

- [ ] **Step 2: Run `test_offline_vfx_tables.py` to verify tests fail before editing XML**

Run: `pytest <GAME>\VARRYUP_SIA\game\tools\test_offline_vfx_tables.py -v`
Expected: FAIL on the 3 updated/added tests.

- [ ] **Step 3: Edit the 5 rows in `ability_tbl.xml`**

In `<GAME>\VARRYUP_SIA\game\offline_tables\ability_tbl.xml`:
- Rows `7003` (line 5), `12042` (line 18), `12242` (line 24): change `effect_hit="hand_attack"` → `effect_hit="big_fire_explosion"`.
- Rows `7842` (line 27), `80041` (line 50): change `effect_hit="hand_charge"` → `effect_hit="hp_script_healing_hit"`.
- Leave `7011`, `4242`, `11562` and all other rows untouched.

- [ ] **Step 4: Run `test_offline_vfx_tables.py` to verify all tests pass**

Run: `pytest <GAME>\VARRYUP_SIA\game\tools\test_offline_vfx_tables.py -v`
Expected: ALL 6 tests PASS.

---

### Task 4: Mirror Updated Package to `IMWEB` `Particle_Effects` and Push via Git LFS

**Files:**
- Sync local staging mirror: `<BUILD>\_imweb_particle_effects_stage\` (`unity53_shell/Assets/ult_hand/`, `unity53_shell/Assets/{BuildUltimateHandPrefab,BattleFxSet,BuildEffectsBundle}.cs`, `fx_tools/test_fx_build_scripts.py`)
- Update & push in temporary worktree/clone of `https://github.com/OpticGlass01/IMWEB` branch `Particle_Effects`:
  - `unity53_shell/Assets/ult_hand/` (exact mirror of cleaned 5 PNGs + `.meta`s + empty `Materials/`)
  - `unity53_shell/Assets/BuildUltimateHandPrefab.cs`
  - `unity53_shell/Assets/BattleFxSet.cs`
  - `unity53_shell/Assets/BuildEffectsBundle.cs`
  - `fx_tools/test_fx_build_scripts.py`
  - `offline_tables/ability_tbl.xml`
  - `tools/test_offline_vfx_tables.py`
  - `docs/superpowers/specs/2026-12-28-dead-flame-ultimate-vfx-design.md`
  - `docs/superpowers/plans/2026-12-28-dead-flame-ultimate-vfx.md`
  - `PARTICLE_EFFECTS_REVIEW_NOTES.md` (append Dead Flame replacement notes & static verification summary)

**Interfaces:**
- Consumes: All verified artifacts from Tasks 1–3 plus the spec and this plan.
- Produces: Clean commit pushed to `https://github.com/OpticGlass01/IMWEB` branch `Particle_Effects` (Git LFS, `< 5 GB`), with `VARRYUP_SIA` `Strategy` commit history untouched.

- [ ] **Step 1: Sync `_imweb_particle_effects_stage` and prepare `Particle_Effects` git checkout**

- Mirror the cleaned `Assets/ult_hand/`, updated 3 C# scripts, and `test_fx_build_scripts.py` into `<BUILD>\_imweb_particle_effects_stage\`.
- Check out `origin/Particle_Effects` into a clean temporary directory (e.g., under conversation scratch or `<BUILD>\_imweb_particle_effects_git`), verify `git lfs install`, copy all updated files (and delete removed legacy `unity53_shell/Assets/ult_hand/*` hand PNGs/mats/prefabs/metas so `git status` shows clean removals + 5 additions), copy spec & plan under `docs/superpowers/`, and append the Dead Flame update section to `PARTICLE_EFFECTS_REVIEW_NOTES.md`.

- [ ] **Step 2: Run full static verification across both local workspace and staged clone**

Run:
- `pytest <BUILD>\fx_tools\test_fx_build_scripts.py <GAME>\VARRYUP_SIA\game\tools\test_offline_vfx_tables.py -v`
- `& "python.exe" -m py_compile <GAME>\VARRYUP_SIA_objects\mecha_build\gate_effects_bundle.py`
- Verify total size of the `Particle_Effects` working tree is well under 5 GB (`< 200 MiB`).
- Verify `git -C <GAME>\VARRYUP_SIA log -1 --oneline` is unchanged (no accidental commits on `Strategy`).

Expected: All pytest suites PASS, `py_compile` exits 0, `VARRYUP_SIA` HEAD unchanged.

- [ ] **Step 3: Commit and push to `IMWEB` `Particle_Effects` via Git LFS**

Run in the `Particle_Effects` clone:
- `git add -A`
- `git status -sb` (confirm zero unintended files, zero legacy hand assets)
- `git commit -m "feat(vfx): replace hand_charge/hand_attack with Leahs Dead Flame using 레아스 textures"`
- `git push origin Particle_Effects`
- `git ls-remote origin refs/heads/Particle_Effects`

Expected: Remote `Particle_Effects` SHA matches local `git rev-parse HEAD`; clean up temporary clone directory if created outside `_imweb_particle_effects_stage`.
