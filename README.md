

Dead Flame replacement for `hand_charge` / `hand_attack` is complete, reviewed, verified, and pushed to `https://github.com/OpticGlass01/IMWEB/tree/Particle_Effects` (`40f7102..0f1bb77`, remote HEAD verified at `0f1bb77cdee56db35668dc2697283b47ca57c3d5` with Git LFS).

### Summary of Changes
- **Textures & cleanup (`Assets/ult_hand/`):** Deleted all 28 legacy hand files (6 PNGs, 6 old `Materials/*.mat`, stale binary `hand_charge.prefab` / `hand_attack.prefab`, and their `.meta`s) and copied strictly the 5 VFX PNGs from [레아스](file:///C:/Users/bssho/Downloads/VarryUpBackend/MasterOfEternity_1.1.7_APKPure/source_trove/일러스트/픽시/오리지널/레아스) with fresh unique Unity 5.3 Android `.meta` files (`glow_ball2_grey` = `ETC_RGB4 (34)` / `alphaIsTransparency: 0`; `Default_Particle`, `Real_Smoke_VFX`, `dust_star04`, and `max_particle_03` = `ETC2_RGBA8 (47)` / `alphaIsTransparency: 1`; all `enableMipMap: 0`, `maxTextureSize: 256`).
- **Unity 5.3.3p3 builders:**
  - [BuildUltimateHandPrefab.cs](file:///C:/Users/bssho/Downloads/build/build/_unity_missile/Assets/BuildUltimateHandPrefab.cs): Rewritten as pure Shuriken Dead Flame (`public static void Build()`, 6 `df_*` materials, `hand_charge` `1.20s` / 5 layers / `maxParticles=68`, `hand_attack` `1.60s` / 10 layers / `maxParticles=192` with diagonal `Box` + `Stretch` beams, `cameraVelocityScale = 0f`, `velocityScale = 0f`, `maxParticleSize = 10f`, `r.sharedMaterial`, `lengthInSec`, `flash_core` peak at `+0.40s`, and `CEBattleWeaponBuff.m_ApplyTime = 1.20f`).
  - [BattleFxSet.cs](file:///C:/Users/bssho/Downloads/build/build/_unity_missile/Assets/BattleFxSet.cs#L343-L348): Added `if (srcMat != null && srcMat.name.EndsWith("_add")) return false;` before `Real_Smoke` in `IsAlphaBlendedFx()` so `df_fire_add` keeps `Particles/Additive`.
  - [BuildEffectsBundle.cs](file:///C:/Users/bssho/Downloads/build/build/_unity_missile/Assets/BuildEffectsBundle.cs#L89-L96): Invokes `BuildUltimateHandPrefab.Build();` in `BuildAll()` between `EnsureOfflineWeaponPrefabs()` and `SanitizeAndTagEffects()`.
- **Tables & tests:**
  - [ability_tbl.xml](file:///C:/Users/bssho/Downloads/VarryUpBackend/VARRYUP_SIA/game/offline_tables/ability_tbl.xml): Rewired `7003`/`12042`/`12242` → `big_fire_explosion` and `7842`/`80041` → `hp_script_healing_hit`; `hand_charge`/`hand_attack` are exclusive to `7011`, `4242`, `11562`.
  - Updated [test_fx_build_scripts.py](file:///C:/Users/bssho/Downloads/build/build/fx_tools/test_fx_build_scripts.py) and [test_offline_vfx_tables.py](file:///C:/Users/bssho/Downloads/VarryUpBackend/VARRYUP_SIA/game/tools/test_offline_vfx_tables.py).
- **Mirrored & pushed:** Synced to `_imweb_particle_effects_stage`, updated `PARTICLE_EFFECTS_REVIEW_NOTES.md`, included [2026-12-28-dead-flame-ultimate-vfx-design.md](file:///C:/Users/bssho/Downloads/VarryUpBackend/VARRYUP_SIA/docs/superpowers/specs/2026-12-28-dead-flame-ultimate-vfx-design.md) and [2026-12-28-dead-flame-ultimate-vfx.md](file:///C:/Users/bssho/Downloads/VarryUpBackend/VARRYUP_SIA/docs/superpowers/plans/2026-12-28-dead-flame-ultimate-vfx.md), and pushed via Git LFS (`4/4` new LFS objects uploaded; working tree `89.75 MiB < 5 GB`). Temp clone removed.

### Verification
- `pytest test_fx_build_scripts.py test_offline_vfx_tables.py -v`: **20/20 passed** (`14` FX script tests + `6` table tests, in `1.07s`).
- `py_compile VARRYUP_SIA_objects/mecha_build/gate_effects_bundle.py`: **exit 0**.
- Zero pre-existing `*_add.mat` collisions in `_unity_missile/Assets`.
- `VARRYUP_SIA` stayed on `Strategy` at `10cfabd` (no new commits).
- `git ls-remote origin refs/heads/Particle_Effects`: `0f1bb77cdee56db35668dc2697283b47ca57c3d5` (exact match with local commit `0f1bb77`).
- *Not executed locally:* Live Unity 5.3.3p3 `effects` bundle compile, `UnityPy` binary gate check, and LDPlayer 9 visual QA (neither Unity 5.3.3p3 nor `UnityPy` is installed on this host).

### Final Review & Fixes (`40f7102..6e5330f` → `0f1bb77`)
A fresh `pro` code review reported **0 Critical, 2 Important, 3 Minor**. Both Important issues were fixed via TDD (RED→GREEN) before pushing:
1. **`startColor × ColorOverLifetime` double-multiplication:** Set `startColor = Color.white` on all 9 gradient-colored layers in `BuildUltimateHandPrefab.cs` so alpha/amber ramps aren't dimmed or reddened.
2. **Silent early return on missing assets:** Replaced `Debug.LogError(...); return null;` / early `return;` in `Mat()` / `Build()` / `Verify()` with `throw new System.InvalidOperationException(...)` so batchmode builds fail fast instead of shipping a bundle missing `hand_charge`/`hand_attack`.

### Rulings I Made
- Left `RecipeDraftFx.cs` untouched, kept `test_fx_build_scripts.py`'s `ASSETS_DIR` pointing at `_unity_missile/Assets`, and kept `charge_flare`/`charge_embers` ending at `1.35s` (`CEBattleWeaponBuff` persists `10s`) — matches Spec §2 Non-Goals and §5.3. *Cost if wrong:* `RecipeDraftFx` fails only if invoked manually; `test_fx_build_scripts.py` must be run from `build/fx_tools`.

### Deferred Minors
1. `test_ult_hand_contains_only_five_leahs_textures_with_android_metas` bans `hand_charge.prefab`/`hand_attack.prefab` filenames (valid pre-build; would need content/GUID checks if re-run after Unity generates prefabs).
2. Redundant `AssetDatabase.ImportAsset` before `ai.SaveAndReimport()` in `Save()` and un-deduplicated `ConfigureFxTextureImporter` calls per PS in `BuildEffectsBundle.SanitizePrefab()`.
3. Redundant `m.shader = sh;` on the `new Material(sh)` creation branch in `Mat()`.
