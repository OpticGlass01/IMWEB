# Particle Effects Remediation & End-to-End Technical Review Notes

**Branch:** `Particle_Effects` (`https://github.com/OpticGlass01/IMWEB`)  
**Companion Repo Push:** `VARRYUP_SIA_objects` -> `objects` (`be4c22a8c6fa4ee198c73c3182da002a3c99a298`)  
**Target Runtime:** Unity 5.3.3p3 Android (LDPlayer 9 / GLES 2-3)  
**Date:** 2026-12-24

---

## 1. Executive Summary & Delivery Routing

Phases 1-4 of the VarryUp SIA battle VFX and build-pipeline remediation plan have been implemented, statically verified, and staged to `OpticGlass01/IMWEB` (`Particle_Effects` branch) with Git LFS tracking for binary assets.

- **5 GB Git LFS Volume Rule:** Total staged deliverable payload prior to `.gitattributes` and this notes file is **110,049,825 bytes (104.952 MiB / 0.102492 GiB)** across **1,152 files**, with largest single file `fx_tools/tex_index.json` at **54,945,949 bytes (52.401 MiB)**. Because total volume is `<= 5 GB` and no file exceeds GitHub/LFS limits, deliverables are pushed directly via Git LFS and **`deployeffect.zip` was skipped**.
- **Excluded Build Caches / Ephemeral Outputs:** Unity `Library/`, `Temp/`, and Python `__pycache__/` directories were excluded from git staging.

---

## 2. Phase-by-Phase Implementation Review

### Phase 1 — Offline VFX Tables (`offline_tables/ability_tbl.xml`, `tools/test_offline_vfx_tables.py`)
- Updated melee rows `7003` (`ATTACK_CRITICAL`), `12042` (`ATTACK`), and `12242` (`ATTACK_STUN_BOOM`) from broken `effect_hit="offline_hand_attack"` to `"hand_attack"` (preserving `effect_action=""`, `effect_projectile="offline_melee"`).
- Rewired the only three `HEALING` / `INJECTION_BUFF` rows (`7841`, `7842`, `80041`) off `784_bullet_attack_*`:
  - `effect_action=""` on all three rows.
  - `effect_projectile="offline_shockwave"` (carries `CEBattleWeaponMelee`, avoiding `Unit.cs:106` NRE, `Unit.cs:1463` `"P Load Fail"`, and `Unit.cs:1625` `eWeaponType.Buff` early return that would skip `effect_hit`, while allowing `Unit.OBGDICLCPJK` `ULTIMATE`+`ALLY` heal/buff routing).
  - `effect_hit="hp_script_healing_hit"` on `7841` (`HEALING`) and `"hand_charge"` on `7842` / `80041` (`INJECTION_BUFF`).
- Left `buff_battle_tbl.xml` untouched (out of R1 scope; `784_bullet_attack_hit` remains in the retained `effects` bundle with `maxNumParticles` capped).

### Phase 2 — Automated Validation & Suit Idle Tooling (`mecha_build/`)
Pushed cleanly to `VARRYUP_SIA_objects` (`objects` branch, commit `be4c22a8c6fa4ee198c73c3182da002a3c99a298`) and mirrored into this branch:
- `mecha_build/gate_effects_bundle.py`: Mirrors `gate_suit_bundle.py` CLI and `[PASS]`/`[FAIL]` + `RESULT: PASS|FAIL` contract; validates `ability_tbl.xml` resolution, root-only `CEBattleWeapon*` on `effect_projectile` prefabs, strict builtin shader allowlist (`Particles/Additive`, `Particles/Alpha Blended`, `Particles/Additive (Soft)` restricted to allowlisted 4x4 sheet explosions, `Unlit/Texture` permitted only on `MeshRenderer` and rejected on `ParticleSystemRenderer`), zero null materials / stale `Mobile/Particles/*` tints / missing `MonoScript`s / stray `Animator`-`Avatar`-`AnimatorController`-`AnimationClip`-`Light` classes, Android texture formats `ETC_RGB4` (`34`) / `ETC2_RGBA8` (`47`) with `max(width, height) <= 256`, `maxNumParticles <= 256`, finite positive `lengthInSec`/`duration`, and active parent/child `ParticleSystem` GameObjects.
- `mecha_build/suits/tripo_pipe/inherit_ps.py`: Preserves original 4-arg `inherit_idle_particle_systems` signature while validating/staging external `.mat`/`.png`/`Mesh` GUIDs, enforcing builtin `Particles/Additive` (`fileID: 200`), clamping `maxNumParticles <= 32`, and normalizing `scalingMode: 1` (`Local`).
- `mecha_build/suit_gate/test_effects_and_inherit_ps.py`: 15 unit tests (with mocked `UnityPy` coverage) verifying all `gate_effects_bundle.py` and `inherit_ps.py` invariants.

### Phase 3 — Unity 5.3.3p3 Shell, Editor Scripts & Asset Reconciliation (`unity53_shell/`, `fx_tools/`, `baseline/`)
- **Restored Missing Scripts:** Restored `LaserTipRebuild.cs` (from `_unity_draft`) and `ColorLaserFx.cs`, `PurpleLaserFx.cs`, `RecipeDraftFx.cs` (from `_quarantine_20261117_redtune_copy`) matching existing `.cs.meta` GUIDs.
- **Dangling `.meta` Reconciliation:** Audited and resolved all **204** dangling `.meta` files in `_unity_missile/Assets/` (**189** recovered from sibling build directories + **8** missing textures reconstructed from `fx_tools/tex_index.json` + **7** unreferenced orphan `.meta`s pruned -> **0** remaining dangling `.meta` files). See `fx_tools/RECONCILIATION_MANIFEST.md`.
- **Editor Script Fixes:**
  - `BuildUltimateHandPrefab.cs`: Fixed `lengthInSec` (from default `5.0`), `ParticleSystemRenderer.maxParticleSize` (from default `0.5`), and `"Particles/Alpha Blended"` (replacing `"Mobile/Particles/Alpha Blended"`), **without modifying the deferred hand-shape structure**.
  - `BuildLaserPrefab.cs`: Replaced single-plane/box FBX with runtime 2-plane crossed laser beam `Mesh` (`>= 8` `Vector3` vertices, orthogonal XZ/YZ planes), clean load-or-create material helpers (`r.sharedMaterial`, `_TintColor = 0.5`), and `EditorUtility.SetDirty` + `AssetDatabase.SaveAssets()`.
  - `BuildMissilePrefab.cs`: Replaced `r.material = m` with `r.sharedMaterial = m` and updated `AddExhaust` (`missile_flame.mat`) to clean load-or-create with standardized builtin particle shaders.
  - `BattleFxSet.cs`: Standardized `VariantMat`, `GrayMat`, and `LineMat` to builtin `Particles/Additive` (`_TintColor = 0.5`), `Particles/Alpha Blended` (`0.5`), and `Particles/Additive (Soft)` strictly for original 4x4 sheet explosions (`aw_explosion_03/04/05`); added explicit Android texture importer settings (`ETC_RGB4 (34)` / `ETC2_RGBA8 (47)` + `alphaIsTransparency = 1`, `enableMipMap = 0`, `maxTextureSize <= 256`); stopped emitting superseded `424_missile_attack_hit_alt`.
  - `CreateSniperEffect.cs`: Switched `"Mobile/Particles/Additive"` -> `"Particles/Additive"`, `r.material` -> `r.sharedMaterial`, and unguarded `CreateAsset` -> clean load-or-create helper.
  - `RedLaserTune.cs`: Removed `ps.gameObject.SetActive(false)` on `core`/`halo` (disables emission instead of deactivating PS GameObjects).
  - `RefFixFx.cs`, `BuildTestBundle.cs`, `LaserTipRebuild.cs`: Switched `UncompressedAssetBundle` -> `BuildAssetBundleOptions.ChunkBasedCompression` (LZ4) and unified 4x4-only `Particles/Additive (Soft)` rules.
  - `BuildEffectsBundle.cs`: Added path-independent batch build entrypoint (`ChunkBasedCompression`), `DoesSourceTextureHaveAlpha()` alpha detection for Android texture importer settings, `maxNumParticles <= 256` clamping, `708`/`204_melee_attack_action` `[0,0,0,0.5]` Alpha Blended underlay preservation, `offline_melee` / `offline_shockwave` synthesis (`CEBattleWeaponMelee`), and pruning of the 16 superseded/APK-duplicated prefabs while retaining the 32 battle FX + reserve variants.

### Phase 4 — Runtime dnSpy C# Patch Snippets (`dnspy_snippets/`, `tools/test_dnspy_snippets.py`)
All four snippets comply with `dnspy-edit-method-usings.md` (fully qualified `UnityEngine.*` and `System.IO.*` types, zero bare `using` directives):
1. `CEInstanceResource_CreateEffect_cache.cs`: Persistent `UnityEngine.AssetBundle` handle (reused via `Resources.FindObjectsOfTypeAll<UnityEngine.AssetBundle>()` or loaded once without per-prefab `Unload(false)`), negative-cache `"OfflineEffectCache"`, and `offline_melee` / `offline_shockwave` `CEBattleWeaponMelee` fallback.
2. `CEManagerBattleEffect_CreateEffectObject_preserve_shaders_and_active.cs`: Guards `shader != null && shader != sharedMaterials[j].shader`, preserves intentionally inactive child `ParticleSystem` GameObjects (`!activeSelf`), and keeps failure-only `[OfflineFX]` logging.
3. `CEWeaponFire_OnDamageEventMissile_detach_trail.cs`: Finds child `"smoke"` before `Destroy(FFNCIELMPLN.gameObject)`, detaches (`smoke.parent = null`), stops particle emission without `Clear()`, and calls `UnityEngine.Object.Destroy(smoke.gameObject, 1.0f)`.
4. `CEInstanceResource_CreateDataSuit_exclude_psr_bounds.cs`: Excludes `UnityEngine.ParticleSystemRenderer` in **both** the initial `bounds` seed and the accumulation loop (`hasBounds`) during suit height auto-normalization.

---

## 3. Gate 1 & Gate 2 Review Findings, Hardening Fixes & Verification

### Hardening Applied During Gate 1 & Gate 2
1. **Gate 1 / Post-Repair Hardening:**
   - `gate_effects_bundle.py` & `test_effects_and_inherit_ps.py`: Allowed `Unlit/Texture` on `MeshRenderer`-only materials while rejecting it on `ParticleSystemRenderer`; enforced `CEBattleWeapon*` attachment specifically on prefab root; caught nested inactive parent GameObjects wrapping active child `ParticleSystem`s.
   - `test_fx_build_scripts.py`: Tightened `BuildLaserPrefab.cs` check (requires `new Mesh()`, `mesh.vertices`/`mesh.triangles`, `>= 8` `Vector3` vertices, orthogonal XZ/YZ planes), tightened `Particles/Additive (Soft)` check (forbids it outside explosion scripts and requires local 4x4 explosion guard context), and added `DoesSourceTextureHaveAlpha()` check on `BuildEffectsBundle.cs`.
2. **Gate 2 Reviewer Shard B Sync Fix:**
   - Synced `C:\Users\bssho\Downloads\build\build\fx_tools\test_fx_build_scripts.py` -> `C:\Users\bssho\Downloads\build\build\_imweb_particle_effects_stage\fx_tools\test_fx_build_scripts.py` and verified byte-for-byte SHA-256 match (`DEF3CF1DC570E4A190ED7C6EFC6877D260AF5647E06757F75ABB082BC63A7695`).

### Verification Results
| Check | Scope | Result |
|---|---|---|
| `py -3.14 -m unittest discover -s VARRYUP_SIA_objects/mecha_build/suit_gate -p "test_*.py" -v` | Phase 2 + existing `suit_gate` | **PASS** (52/52 tests) |
| `py -3.14 -m pytest VARRYUP_SIA/game/tools/test_offline_vfx_tables.py VARRYUP_SIA/game/tools/test_dnspy_snippets.py -v` | Phase 1 + Phase 4 | **PASS** (11/11 tests) |
| `py -3.14 -m pytest C:/Users/bssho/Downloads/build/build/fx_tools/test_fx_build_scripts.py -v` | Phase 3 static checks | **PASS** (13/13 tests) |
| `$env:IMWEB_TMP = $env:TEMP; py -3.14 VARRYUP_SIA/game/tools/test_tools.py` | `VARRYUP_SIA` tools | **PASS** (`OK 18`) |
| `py -3.14 VARRYUP_SIA/game/tools/precommit_check.py --all` | `VARRYUP_SIA` hygiene | **PASS** (`0 violation(s)`) |
| `py -3.14 VARRYUP_SIA_objects/mecha_build/gate_effects_bundle.py .../backup_20261121_twinfire/device/effects --ability-tbl ...` | Live binary bundle gate | **Expected fail-closed exit 1** (`UnityPy not installed`) |

---

## 4. Local Tooling Limitations (Not Executed Locally)

1. **Unity 5.3.3p3 Editor Not Installed:** `E:\` and `C:\Program Files\Unity\Hub\Editor` are absent on the authoring workstation. Consequently, **live Unity 5.3.3 AssetBundle compilation (`BuildEffectsBundle`) and in-Editor / LDPlayer 9 visual & runtime verification were NOT performed locally**.
2. **`UnityPy` Not Installed:** No local Python environment has `UnityPy` installed, so `gate_effects_bundle.py` could not parse live binary AssetBundles (`baseline/backup_20261121_twinfire/device/effects`) locally; all gate rules were verified via mocked `UnityPy` unit tests.

---

## 5. Git LFS Tracking & Excluded/Packaged Files

- **Git LFS Tracked Patterns (`.gitattributes`):** `*.png`, `*.fbx`, `*.FBX`, `*.tga`, `*.psd`, `*.asset`, `*.wav`, `*.mp3`, `*.ogg`, `*.exr`, `*.tif`, `*.testbundle`, `baseline/backup_20261121_twinfire/device/effects`, `baseline/backup_20261121_twinfire/device/suit_1184`, `baseline/backup_20261121_twinfire/bundles/AssetBundlesAndroid`.
- **Regular Git Tracked:** `.cs`, `.xml`, `.py`, `.md`, `.json`, `.tsv`, `.meta`, `.prefab`, `.mat`, `.anim`, `.controller`, `.obj`, `.txt`, `.manifest`.
- **Excluded into `deployeffect.zip`:** None (total payload `104.952 MiB <= 5 GB`; `deployeffect.zip` not created).

---

## 6. Remaining Follow-Up Work (On Build / Test Host)

1. **Compile `effects` Bundle in Unity 5.3.3p3:** Open `unity53_shell` in Unity 5.3.3p3 (Android target) and run `BuildEffectsBundle` to generate the LZ4 `ChunkBasedCompression` `effects` AssetBundle.
2. **Run Live Binary Gate:** In an environment with `UnityPy` installed, run:
   ```bash
   python mecha_build/gate_effects_bundle.py <built_effects_bundle> --ability-tbl offline_tables/ability_tbl.xml
   ```
3. **Patch `Assembly-CSharp.dll` via dnSpy:** Apply all 4 `dnspy_snippets/*.cs` methods using `Edit Method (C#)`.
4. **On-Device Verification (LDPlayer 9 / Android):** Deploy built `effects`, `offline_tables/ability_tbl.xml`, and patched `Assembly-CSharp.dll` and verify laser crossed-plane visuals, missile smoke trail detach, heal/buff FX (`7841`/`7842`/`80041`), melee hits (`7003`/`12042`/`12242`), and suit idle PS height normalization.
5. **Deferred Hand-Shape Redesign:** Once visual reference artwork is provided, redesign `hand_attack` / `hand_charge` geometry/hierarchy in `BuildUltimateHandPrefab.cs` (deliberately deferred per R3).
