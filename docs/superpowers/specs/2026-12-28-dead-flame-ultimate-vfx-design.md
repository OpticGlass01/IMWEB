# Dead Flame Ultimate VFX Replacement (`hand_charge` / `hand_attack`)

- **Date:** 2026-12-28
- **Target:** Unity 5.3.3p3 Android (`effects` AssetBundle)
- **Reference:** Master of Eternity — Leahs Ultimate **Dead Flame (데드 프레임)** (`https://www.youtube.com/watch?v=YxLQuOje8ac`)
- **Texture Source Constraint:** Strictly `MasterOfEternity_1.1.7_APKPure\source_trove\일러스트\픽시\오리지널\레아스` (5 VFX textures only; zero hand-effect or external FX textures)

---

## 1. Intent & Why

The legacy `hand_attack` / `hand_charge` ultimate prefabs relied on hand-shape textures that no longer exist for production use and had a flawed hand-shape structure. We are replacing both prefabs completely with a fiery diagonal-beam AoE ultimate modeled on Leahs's **Dead Flame (데드 프레임)**, built exclusively from the 5 particle VFX textures present in the `레아스` source folder.

At the same time, we decouple 5 unrelated non-ultimate rows in `VARRYUP_SIA/game/offline_tables/ability_tbl.xml` that were sharing `hand_attack` or `hand_charge`, so Dead Flame plays exclusively on the AoE shower ultimates (`4242`, `11562`, plus `7011` data parity).

---

## 2. Goals, Non-Goals, and Anti-Goals

### Goals
- Keep the existing `hand_charge` (caster windup) and `hand_attack` (target AoE blast) prefab names in the `effects` AssetBundle so shower ultimates work without introducing new bundle asset names.
- Recreate Dead Flame's 4 reference beats in a **Battle-Synced Cascade (~3.0s total: `1.20s` caster windup + `1.60s` target AoE blast)** sized for a single center-tile 3×3 / 5-tile AoE centerpiece:
  1. Sharp diagonal flame slash-beam + crisp parallel hairline guide streaks (`0.00–0.44s`),
  2. Parallel multi-beam orange-gold torrent + soft glowing circular bokeh orbs (`0.04–0.95s`),
  3. Bright white-gold flash crescendo + sharp 4-point cross flares peaking right at `0.40s` (synced with `CEBattleSkillShower`'s damage pop),
  4. Expanding inner fiery explosion cloud, outward-bursting 4-point embers, warm ground scorch glow, and lingering dark warm smoke (`0.36–1.60s`).
- Remove all obsolete hand-effect PNGs, materials, and stale binary hand `.prefab`s from `Assets/ult_hand/` so zero non-`레아스` assets remain in that folder.
- Rewire the 5 unrelated non-ultimate rows in `VARRYUP_SIA/game/offline_tables/ability_tbl.xml` and update `VARRYUP_SIA/game/tools/test_offline_vfx_tables.py` to match:
  - Single-target melee rows `7003`, `12042`, `12242`: `effect_hit="hand_attack"` → `"big_fire_explosion"`
  - Ally `INJECTION_BUFF` rows `7842`, `80041`: `effect_hit="hand_charge"` → `"hp_script_healing_hit"`
- Ensure complete Unity 5.3.3p3 Android compatibility and full compliance with `BuildEffectsBundle.cs` and `gate_effects_bundle.py`.
- Deliver the updated local workspace files (`_unity_missile` + `VARRYUP_SIA`) and push the updated package to `https://github.com/OpticGlass01/IMWEB` branch `Particle_Effects` via Git LFS, leaving `VARRYUP_SIA`'s `Strategy` branch uncommitted/untouched.

### Non-Goals
- Battle map blackout/dimming and Leahs's 2D eye cut-in banner (battle UI/camera/DLL concerns outside the `effects` AssetBundle).
- Modifying `Assembly-CSharp` / `CEBattleSkillShower.cs` (slot-3 `7011` remains untouched in `ability_tbl.xml` for data parity while offline ultimates execute live in slot 2 via `4242`/`11562`, per `VARRYUP_SIA/game/docs/knowledge/skill4-pixie-ultimate-gate.md`).
- Hard-edged hollow lens-flare ring graphics (no hollow ring texture exists in `레아스`; soft glowing bokeh orbs are used instead).
- Running Unity 5.3.3p3 Editor or `UnityPy` on this workstation (neither is installed locally; deliverables must be ready-to-run in Unity 5.3.3p3 batchmode and statically verified).
- Updating legacy preview helper `RecipeDraftFx.cs`.

### Anti-Goals
- Referencing or retaining ANY texture outside `source_trove\일러스트\픽시\오리지널\레아스` (zero reuse of `hand_attack.png`, `shockwave_a.png`, `glowring04.png`, `glow_ball_purple.png`, `spark01.png`, `dust_stone.png`, or `Assets/fx_battle/Texture2D/*`).
- White-square rendering artifact on `max_particle_03` (occurs if imported as `ETC_RGB4` instead of `ETC2_RGBA8`, because `max_particle_03` stores `RGB=255` where `alpha=0`).
- `BuildEffectsBundle.SanitizePrefab()` silently downgrading `df_fire_add` (`Real_Smoke_VFX` Additive) to `Particles/Alpha Blended`.
- Edge-on disappearing beam geometry when rotating the tactical battle camera.
- Violating `maxParticles <= 256`, default `lengthInSec = 5.0`, default `maxParticleSize = 0.5`, `.material` cloning, `Mobile/Particles/*` shaders, or stray `Animator`/`Light`/`Collider` components.

---

## 3. Constraints & Runtime Contract

### Strict Texture Inventory
Source directory: `<GAME>\MasterOfEternity_1.1.7_APKPure\source_trove\일러스트\픽시\오리지널\레아스`
Destination directory: `<BUILD>\_unity_missile\Assets\ult_hand\`

Copy ONLY these 5 PNGs (stripping the `-CAB-...` suffixes):

| Source Filename | Dest Filename | Spec & Measured Channels | Mandatory Android Import |
|---|---|---|---|
| `Default_Particle-CAB-b69e37a1cde6d4db96842ab5123b6e3b-16524887457758830099.png` | `Default_Particle.png` | 64×64 RGBA (`ctype=6`), `maxRGB@a0=1`, `edgeRGB=0`, `edgeA=0` | `ETC2_RGBA8 (47)`, `alphaIsTransparency=1`, `enableMipMap=0`, `maxTextureSize=256` |
| `glow_ball2_grey-CAB-b69e37a1cde6d4db96842ab5123b6e3b-10138854807765460185.png` | `glow_ball2_grey.png` | 64×64 Grayscale (`ctype=0`), black border, no alpha | `ETC_RGB4 (34)`, `alphaIsTransparency=0`, `enableMipMap=0`, `maxTextureSize=256` |
| `Real_Smoke_VFX-CAB-b69e37a1cde6d4db96842ab5123b6e3b-3922390806253282944.png` | `Real_Smoke_VFX.png` | 64×64 RGBA (`ctype=6`), `alpha=[0,203]`, `maxRGB@a0=12`, `edgeRGB=0` | `ETC2_RGBA8 (47)`, `alphaIsTransparency=1`, `enableMipMap=0`, `maxTextureSize=256` |
| `dust_star04-CAB-b69e37a1cde6d4db96842ab5123b6e3b-8891000646852262176.png` | `dust_star04.png` | 64×64 Palette (`ctype=3`) + `tRNS` (242), `maxRGB@a0=0`, edge `(0,0,0,0)` | `ETC2_RGBA8 (47)`, `alphaIsTransparency=1`, `enableMipMap=0`, `maxTextureSize=256` |
| `max_particle_03-CAB-b69e37a1cde6d4db96842ab5123b6e3b-13302578287227935450.png` | `max_particle_03.png` | 128×128 RGBA (`ctype=6`), **`maxRGB@a0=255`, `edgeRGB=255`, `edgeA=0`** | **`ETC2_RGBA8 (47)` MANDATORY**, `alphaIsTransparency=1`, `enableMipMap=0`, `maxTextureSize=256` |

### `CEBattleSkillShower.StartShower` Runtime Contract
Verified from `CEBattleSkillShower.cs:36-87`, `Unit.cs:2346-2511`, and `skill4-pixie-ultimate-gate.md`:
- `t = 0.00s`: Battle camera follows `target.transform`; `hand_charge` (`effect_projectile`) spawns once at `selectUnit.transform.position`; reads `CEBattleWeaponBuff.m_ApplyTime` (`1.20f`) — `effect_projectile` must carry `CEBattleWeaponBuff` and never be null.
- `t = 1.20s`: Caster plays `suit_ability_action`; for slot-2 showers (`4242`, `11562`, where `!selectUnit.PNJCMJIBCJH()`), `hand_attack` (`effect_hit`) spawns **once** at `victimNode.transform.position` (`y = 0`) via `CreateEffect_Forward(hitEffect, victimNode.transform.position, dir, -1f, -1f)` (root `+Z` = horizontal caster→target direction, `+Y` = world up).
- `t = 1.60s, 1.80s, 2.00s...`: Damage loop calls `curUnit.JNEHANDJNBH(..., false)` (`JGDIFFGDNNJ = false`), which pops damage numbers every `0.20s` and **skips** `Unit.PIHIDFODEDP` — so `hand_attack` does **not** spawn per victim. A single `hand_attack` instance at `victimNode` carries the entire 3×3 (`apply_range_id="4"`) / 5-tile diamond (`apply_range_id="5"`) AoE visual with zero multi-instance whiteout stacking.
- Total shower coroutine duration: `1.20 + 0.40 + 0.20*N + 0.50` → `2.50s` (`N=2`), `2.70s` (`N=3`), `2.90s` (`N=4`), with `hand_attack` finishing cleanly at `t = 2.80s` (`1.20 + 1.60`).

### Unity 5.3.3p3 & Gate Rules
- Shaders: builtin `Particles/Additive` and `Particles/Alpha Blended` only; `_TintColor = (0.5, 0.5, 0.5, 0.5)`; zero `_Color` or `Mobile/Particles/*`.
- Renderers: `r.sharedMaterial` (never `.material`), `r.maxParticleSize = 10f`; on stretched beam systems use `ParticleSystemRenderMode.Stretch`, `r.cameraVelocityScale = 0f`, `r.velocityScale = 0f`, explicit `r.lengthScale`.
- ParticleSystems: explicit `SerializedObject` `lengthInSec` (never default `5.0f`), `loop = false`, `playOnAwake = true`, `maxParticles <= 256`, active GameObjects (`m_IsActive == true`), zero `Animator`/`Light`/`Collider`.
- `BattleFxSet.IsAlphaBlendedFx`: add `if (srcMat != null && srcMat.name.EndsWith("_add")) return false;` before `texName.StartsWith("Real_Smoke")` so `df_fire_add` keeps `Particles/Additive` when `BuildEffectsBundle.SanitizePrefab()` runs.

---

## 4. Approaches Considered

| Approach | Summary | Tradeoffs | Decision |
|---|---|---|---|
| **A — Pure Shuriken Particles (`Stretch` Diagonal Beams + Billboards)** | Zero custom meshes. Angled `Box` emitters fire strictly parallel `Stretch` flame streaks diagonally through `victimNode`, layered with billboard bokeh orbs, flash crescendo, 4-point cross flares, additive fire cloud, embers, ground scorch, and alpha-blended dark smoke. | View-angle proof under any camera rotation; zero mesh serialization risk for headless Unity 5.3 builds; streaks travel rapidly across the target rather than holding static locked bars. | **Selected** |
| **B — Hybrid Crossed-Ribbon Meshes + Shuriken** | Procedural 3-plane crossed ribbon `Mesh` asset via `ParticleSystemRenderMode.Mesh` for stationary swelling beam shafts + Shuriken for impact/bokeh/smoke. | Closer to locked laser bars in a freeze-frame, but introduces `.asset` mesh dependencies, steeper-angle clipping, and higher blind-build risk without a local Unity 5.3 editor. | Rejected |
| **C — Beams on `hand_charge` (Caster) + Compact Fireball on `hand_attack`** | Moves diagonal beams to caster windup and keeps `hand_attack` compact. | Spawns beams on the caster tile while `Follow(target)` pans the camera to the target `1–4` tiles away, risking off-center or off-screen beams. | Rejected |

---

## 5. Architecture & Exact Layer Specification

### 5.1 Asset Hygiene (`Assets/ult_hand/`)
- **Delete obsolete hand assets:** `hand_attack.png`, `shockwave_a.png`, `glowring04.png`, `glow_ball_purple.png`, `spark01.png`, `dust_stone.png`, their `.meta` files, all 6 old `Materials/*.mat` (+ `.meta`), and stale binary `hand_charge.prefab` / `hand_attack.prefab` (+ `.meta`) so zero legacy hand assets can survive or leak into the bundle.
- **Add strictly the 5 `레아스` PNGs** (`Default_Particle.png`, `glow_ball2_grey.png`, `Real_Smoke_VFX.png`, `dust_star04.png`, `max_particle_03.png`) with valid Unity 5.3 `.meta` files encoding the Android importer settings from §3.

### 5.2 Materials (`Assets/ult_hand/Materials/`)
All 6 materials are created via clean load-or-create with `_TintColor = (0.5, 0.5, 0.5, 0.5)`:

| Material | Texture | Shader | Role |
|---|---|---|---|
| `df_beam_add.mat` | `glow_ball2_grey.png` | `Particles/Additive` | Diagonal guide streaks, core flame torrent, caster charge core & rising vortex streaks |
| `df_glow_add.mat` | `Default_Particle.png` | `Particles/Additive` | Beam outer glow bed, bokeh orbs, white-gold crescendo flash, ground glows |
| `df_flare_add.mat` | `max_particle_03.png` | `Particles/Additive` | Sharp 4-point cross flares on caster lock-in & AoE impact peak |
| `df_spark_add.mat` | `dust_star04.png` | `Particles/Additive` | Rising caster embers & outward-bursting impact star sparks |
| `df_fire_add.mat` | `Real_Smoke_VFX.png` | `Particles/Additive` | Expanding hot inner fireball cloud (protected by `_add` guard in `BattleFxSet.IsAlphaBlendedFx`) |
| `df_smoke_alpha.mat` | `Real_Smoke_VFX.png` | `Particles/Alpha Blended` | Lingering dark ember-to-charcoal post-blast smoke |

### 5.3 Prefab 1 — `Assets/ult_hand/hand_charge.prefab` (Caster Windup, `1.20s`)
Root attaches `CEBattleWeaponBuff` (`m_ApplyTime = 1.20f`, `m_VictimTarget = false`). Total `maxParticles = 68`.

| Layer | Mat | RenderMode (Order) | Timing (`delay` / `emit` / `life` / `lengthInSec`) | Shape & Transform | Motion, Size & Color Ramp | `maxParticles` |
|---|---|---|---|---|---|---|
| `charge_core` | `df_beam_add` | `Billboard` (10) | `0.00 / burst 1@0 / 1.20 / 1.20` | Local `(0, 1.0, 0)`, no shape | `speed=0`, `size=2.4`, grows `0.20→1.10`, deep orange `(1.0,0.42,0.08)` → white-gold `(1.0,0.95,0.72)` | `4` |
| `charge_flare` | `df_flare_add` | `Billboard` (12) | `0.45 / bursts 1@0,1@0.35 / 0.55 / 1.00` | Local `(0, 1.0, 0)`, no shape | `speed=0`, `size=3.0`, grows `0.35→1.15`, golden-white sharp 4-point ignition glint | `4` |
| `charge_vortex_streaks` | `df_beam_add` | `Stretch` `len=7.0` (9) | `0.00 / bursts 4×4 (0..0.75s) / 0.35 / 1.10` | Local `(0, 0.2, 0)`, rot `(-90,0,0)`, `Cone(angle=12, r=0.9)` | `speed=4.8`, `size=0.14`, `cameraVelocityScale=0`, `velocityScale=0`, gold-orange rising streaks | `24` |
| `charge_embers` | `df_spark_add` | `Billboard` (11) | `0.00 / bursts 5×4 (0..0.80s) / 0.55 / 1.20` | Local `(0, 0.2, 0)`, rot `(-90,0,0)`, `Cone(angle=22, r=1.2)` | `speed=2.8`, `size=0.36`, `World` space, warm orange-gold 4-point embers | `32` |
| `charge_ground_glow` | `df_glow_add` | `HorizontalBillboard` (6) | `0.00 / burst 1@0 / 1.20 / 1.20` | Local `(0, 0.06, 0)`, no shape | `speed=0`, `size=3.4`, contracts `1.30→0.65`, warm amber `(1.0,0.50,0.12)` | `4` |

### 5.4 Prefab 2 — `Assets/ult_hand/hand_attack.prefab` (Target Dead Flame AoE Centerpiece, `1.60s`)
Sized for a single center-tile spawn at `victimNode` (`y = 0`) covering the full 3×3 / 5-tile AoE footprint (`~5.0u` span).
Diagonal sweep axis in root local space (`+Z` = caster→target, `+Y` = up):
- `SPAWN_POS = new Vector3(-3.6f, 4.6f, -1.6f)`
- `TARGET_POS = new Vector3(0.0f, 0.9f, 0.0f)`
- `SLASH_ROT = Quaternion.LookRotation((TARGET_POS - SPAWN_POS).normalized)` — `ParticleSystemShapeType.Box` emits strictly along local `+Z`, producing crisp parallel diagonal beams slashing through the target cluster from upper-left-front toward lower-right-back.

Total `maxParticles = 192` (max single PS = `48`, well under the `256` cap).

| Layer | Mat | RenderMode (Order) | Timing (`delay` / `emit` / `life` / `lengthInSec`) | Shape & Transform | Motion, Size & Color Ramp | `maxParticles` |
|---|---|---|---|---|---|---|
| `guide_streaks` | `df_beam_add` | `Stretch` `len=16.0` (11) | `0.00 / bursts 6@0, 6@0.10 / 0.34 / 0.44` | `SPAWN_POS`, `SLASH_ROT`, `Box(4.0, 2.0, 0.3)` | `speed=28.0`, `size=0.11`, crisp white-gold hairline parallel guide lines slashing across cluster | `20` |
| `beam_torrent` | `df_beam_add` | `Stretch` `len=9.0` (10) | `0.04 / bursts 7@0, 8@0.10, 7@0.20 / 0.42 / 0.66` | `SPAWN_POS`, `SLASH_ROT`, `Box(3.8, 1.8, 0.4)` | `speed=22.0`, `size=0.85`, hot white-gold `(1,0.96,0.78)` → blaze orange `(1,0.52,0.10)` → deep red-orange `(0.9,0.18,0.04)` | `28` |
| `beam_glow_bed` | `df_glow_add` | `Stretch` `len=5.5` (8) | `0.06 / bursts 5@0, 6@0.12 / 0.46 / 0.64` | `SPAWN_POS`, `SLASH_ROT`, `Box(4.2, 2.0, 0.4)` | `speed=18.0`, `size=1.75`, warm amber `(1,0.58,0.16, 0.55)` broad additive glow bed around shafts | `18` |
| `bokeh_orbs` | `df_glow_add` | `Billboard` (9) | `0.08 / bursts 5@0, 5@0.16, 4@0.32 / 0.80 / 1.20` | Local `(0, 1.3, 0)`, `Sphere(r=2.8)` | `speed=1.4`, `size=1.6..3.4` (TwoConstants), soft overlapping gold/warm-white orbs `alpha=0.35..0.55` | `20` |
| `flash_core` | `df_glow_add` | `Billboard` (13) | `0.32 / burst 1@0 / 0.34 / 0.66` | Local `(0, 1.0, 0)`, no shape | `speed=0`, `size=8.0`, rapid spike peaking at `t=0.24` (`0.40s` global = damage pop!) white-gold `(1,0.96,0.82, 0.95)` → clean fade | `4` |
| `cross_flares` | `df_flare_add` | `Billboard` (14) | `0.32 / burst 6@0 / 0.42 / 0.74` | Local `(0, 1.1, 0)`, `Sphere(r=1.8)` | `speed=0.4`, `size=3.6..5.2`, random `startRotation` `0..2π`, sharp gold-white 4-point cross glints | `10` |
| `fireball_core` | `df_fire_add` | `Billboard` (11) | `0.36 / burst 12@0 / 0.72 / 1.08` | Local `(0, 0.9, 0)`, `Sphere(r=1.5)` | `speed=1.8`, `size=2.4`, grows `0.65→1.75`, yellow-orange `(1,0.85,0.35)` → flame orange `(1,0.32,0.06)` → fade | `16` |
| `sparks` | `df_spark_add` | `Billboard` (12) | `0.38 / burst 36@0 / 0.80 / 1.18` | Local `(0, 0.4, 0)`, rot `(-90,0,0)`, `Cone(angle=60, r=1.6)` | `speed=6.8`, `gravityModifier=1.8`, `World` space, `size=0.50`, shrinks `1.0→0.2`, outward 4-point embers | `48` |
| `lingering_smoke` | `df_smoke_alpha` | `Billboard` (5) | `0.42 / burst 16@0 / 1.18 / 1.60` | Local `(0, 0.35, 0)`, rot `(-90,0,0)`, `Cone(angle=72, r=1.9)` | `speed=1.8`, `World` space, `size=1.9`, grows `0.75→2.2`, ember brown `(0.30,0.14,0.08)` → charcoal `(0.12,0.10,0.10)` fading by `1.60s` | `24` |
| `ground_scorch` | `df_glow_add` | `HorizontalBillboard` (4) | `0.34 / burst 1@0 / 0.98 / 1.32` | Local `(0, 0.06, 0)`, no shape | `speed=0`, `size=5.4`, expands `0.30→1.05`, warm orange-amber `(1,0.48,0.10)` anchoring full 5-tile footprint | `4` |

### 5.5 Pipeline & Table Integration
- `<BUILD>\_unity_missile\Assets\BuildUltimateHandPrefab.cs`:
  - Make `Build()` `public static`; keep `[MenuItem("MOE/Build Ultimate Hand Prefabs")]` for batch stability.
  - Enforce `BattleFxSet.ConfigureFxTextureImporter(path, hasAlpha)` on all 5 textures (`hasAlpha = false` for `glow_ball2_grey.png`; `hasAlpha = true` for `Default_Particle.png`, `Real_Smoke_VFX.png`, `dust_star04.png`, `max_particle_03.png`).
  - Build the 6 `df_*` materials and both Dead Flame prefabs (`hand_charge.prefab`, `hand_attack.prefab`), setting `r.sharedMaterial`, `r.maxParticleSize = 10f`, `lengthInSec`, and tagging both to bundle `"effects"`.
- `<BUILD>\_unity_missile\Assets\BattleFxSet.cs`:
  - In `IsAlphaBlendedFx(string texName, Material srcMat)`, insert `if (srcMat != null && srcMat.name.EndsWith("_add")) return false;` before `texName.StartsWith("Real_Smoke")` so `df_fire_add` retains `Particles/Additive` while `df_smoke_alpha` remains `Particles/Alpha Blended`.
- `<BUILD>\_unity_missile\Assets\BuildEffectsBundle.cs`:
  - Call `BuildUltimateHandPrefab.Build();` inside `BuildAll()` after `EnsureOfflineWeaponPrefabs();` and before `SanitizeAndTagEffects();` so headless bundle builds always regenerate Dead Flame cleanly.
- `<GAME>\VARRYUP_SIA\game\offline_tables\ability_tbl.xml`:
  - Rows `7003`, `12042`, `12242`: `effect_hit="big_fire_explosion"`
  - Rows `7842`, `80041`: `effect_hit="hp_script_healing_hit"`
  - Rows `7011`, `4242`, `11562`: unchanged (`effect_projectile="hand_charge"`, `effect_hit="hand_attack"`).
- `<GAME>\VARRYUP_SIA\game\tools\test_offline_vfx_tables.py`:
  - Update the two Phase 1 assertions (`test_melee_rows_7003_12042_12242_use_hand_attack` and `test_ally_healing_and_buff_rows_rewired_off_784_bullet`) to assert the new Dead Flame exclusivity (`big_fire_explosion` on `7003`/`12042`/`12242`, `hp_script_healing_hit` on `7842`/`80041`, and `hand_charge`/`hand_attack` exclusively on `7011`/`4242`/`11562`).

---

## 6. Left to the Builder

- Exact `AnimationCurve` tangents/easing knots and subtle per-particle randomization (`MinMaxCurve` TwoConstants) within the specified bounds.
- Generating valid Unity 5.3 `.meta` files (fresh 32-hex GUIDs + Android `TextureImporter` platform settings) for the 5 copied PNGs.
- Static verification suite (running `test_offline_vfx_tables.py`, verifying zero legacy hand texture references remain in `Assets/ult_hand/` or `BuildUltimateHandPrefab.cs`, checking C# Unity 5.3 API compliance and `.meta` format fields, and running `gate_effects_bundle.py` unit/static checks).
- Staging and pushing the updated package (including this spec and review notes) to `https://github.com/OpticGlass01/IMWEB` branch `Particle_Effects` via Git LFS, without touching `VARRYUP_SIA`'s `Strategy` branch commits.

---

## 7. Calls Made by Author (for User Review)

- **Single AoE sizing:** Corrected from per-victim scaling to full 3×3 / 5-tile AoE sizing (`~5.0u` span, bold `0.95` white-gold flash peak) after confirming `CEBattleSkillShower.cs:80` suppresses per-victim `PIHIDFODEDP` spawning.
- **Unrelated table rows:** Mapped `7003`/`12042`/`12242` → `big_fire_explosion` and `7842`/`80041` → `hp_script_healing_hit` using already-retained `effects` bundle prefabs, and synced `test_offline_vfx_tables.py`.
- **Legacy cleanup:** Full removal of the 6 obsolete hand PNGs, 6 old `Materials/*.mat`, and stale binary hand `.prefab`s from `Assets/ult_hand/`.
- **Pipeline hooks:** Added the `_add` suffix guard in `BattleFxSet.IsAlphaBlendedFx()` and wired `BuildUltimateHandPrefab.Build()` into `BuildEffectsBundle.BuildAll()`.
- **Spec location:** Placed at `VARRYUP_SIA/docs/superpowers/specs/2026-12-28-dead-flame-ultimate-vfx-design.md`.
