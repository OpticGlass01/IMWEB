## This is Particle_Effect Repo.

When Creating Particle Effect, Refer this (https://www.youtube.com/watch?v=LOWUyonNZF8&list=PLmlRww_SJue4hv5DgojJRaQTW1Jyx_qgt) and align Each Source_trove index character name fits with youtube video name.

## Skill 4 effects

| What | Where |
|---|---|
| Rules (reference video per pixie, `/ffmpeg-skill`) | [CLAUDE.md](CLAUDE.md) |
| Build guide: video → values → Unity, checklist, C# automation review | [fx_tools/SKILL4_EFFECT_GUIDE.md](fx_tools/SKILL4_EFFECT_GUIDE.md) |
| Pixie name → video → texture folder | [fx_tools/SKILL4_REFERENCE.tsv](fx_tools/SKILL4_REFERENCE.tsv) |
| Handoff: what is done and what is left | [docs/HANDOFF_2026-12-29_skill4_effect.md](docs/HANDOFF_2026-12-29_skill4_effect.md) |

### 레아스 "데드 프레임" ([reference video](https://www.youtube.com/watch?v=YxLQuOje8ac))

Both prefabs are in `unity53_shell/Assets/ult_leas/` with their own materials and textures (Unity 5.3.3p3).

| Prefab | Layers | Plays |
|---|---|---|
| `dead_flame` | 13: 7 beams, speed lines, grey flicker, bubbles, white core, fire cloud, whiteout | once per cast, 0 to about 4.4 s |
| `dead_flame_hit` | 8: small bubbles, ring, glow, sparks, star, burst, fireball, fireball core | at the target, 3.7 to about 4.7 s |

To preview, put `dead_flame` at (0, 1.2, -20) and `dead_flame_hit` at (0, 0.9, 0), then press Play. Start Delay counts from the start of the skill in both.

### 에밀리 "롱 스피어" ([reference video](https://www.youtube.com/watch?v=-HpYo11PZSM))

Built from a recipe table by a shared Unity 5.3 editor script. To change the effect, edit the table and run the script again.

| What | Where |
|---|---|
| Recipe, 36 rows | [fx_tools/recipe/emily_long_spear.tsv](fx_tools/recipe/emily_long_spear.tsv) |
| Builder: recipe → textures, materials, prefab, preview renders | [fx_tools/recipe/SkillFxBuilder.cs.txt](fx_tools/recipe/SkillFxBuilder.cs.txt) |
| How to run it and what each column means | [fx_tools/SKILL4_EFFECT_GUIDE.md](fx_tools/SKILL4_EFFECT_GUIDE.md), section 8 |
| Prefab `long_spear_hit`: 6 spears, blast, light pillar, final hit; about 0.8 to 3.6 s | `unity53_shell/Assets/ult_emily/` |
| How it was made: video timings, texture choices, each correction, checks | [fx_tools/recipe/PROCESS_emily_long_spear.md](fx_tools/recipe/PROCESS_emily_long_spear.md) |
| Check a saved prefab against its recipe; put video and renders side by side | [check_recipe.py](fx_tools/recipe/check_recipe.py), [compare_frames.py](fx_tools/recipe/compare_frames.py) |

![Video (left) and Unity render (right)](fx_tools/recipe/emily_compare.jpg)

All layers are centred on the target, so there is one prefab. Put it at the target's feet, (0, 0, 0). The spear mesh is newly made; the original was not in the extracted files.

The prefab was built in Unity 5.3 with an older builder. On 2026-12-29 the 45 stored values that the current builder writes differently (particle caps, root material) were edited directly in the file, without Unity. `check_recipe.py` now finds no differences, but the edited file has not been opened in Unity yet.

### Wave 1: 에레스, 퓨리스, 지니, 라비, 에리얼

**Recipes and textures only. The prefabs are not built yet:** that needs Unity 5.3.3p3, which was not available on the PC where these were made. The pictures compare the video with `preview_recipe.py`, an approximate renderer tuned to the real Unity render of 롱 스피어. They are not Unity renders.

| Pixie, skill, video | Recipe | Prefabs the builder will make | Ends / damage number | Most screen layers at once | Process and picture |
|---|---|---|---|---|---|
| 에레스 "온 더 스테이지" ([video](https://www.youtube.com/watch?v=LOWUyonNZF8)) | [104 rows](fx_tools/recipe/eres_on_the_stage.tsv) | `on_the_stage`, `on_the_stage_hit` | 5.75 s / 4.63 s | 17.5 | [process](fx_tools/recipe/PROCESS_eres_on_the_stage.md), [picture](fx_tools/recipe/eres_compare.jpg) |
| 퓨리스 "마그네틱 선더볼트" ([video](https://www.youtube.com/watch?v=LKGhre0Ns5I)) | [47 rows](fx_tools/recipe/puris_magnetic_thunderbolt.tsv) | `magnetic_thunderbolt`, `magnetic_thunderbolt_hit` | 4.2 s / 3.93 s | 12.6 | [process](fx_tools/recipe/PROCESS_puris_magnetic_thunderbolt.md), [picture](fx_tools/recipe/puris_compare.jpg) |
| 지니 "시스템 리셋" ([video](https://www.youtube.com/watch?v=z-rQRH17Z6w)) | [64 rows](fx_tools/recipe/jini_system_reset.tsv) | `system_reset`, `system_reset_hit` | 7.9 s / 4.65 s (heal) | 14.6 | [process](fx_tools/recipe/PROCESS_jini_system_reset.md), [picture](fx_tools/recipe/jini_compare.jpg) |
| 라비 "배드 붐" ([video](https://www.youtube.com/watch?v=iOUlxzD4KsE)) | [44 rows](fx_tools/recipe/rabi_bad_boom.tsv) | `bad_boom`, `bad_boom_hit` | 4.05 s / 3.1 s | 7.0 | [process](fx_tools/recipe/PROCESS_rabi_bad_boom.md), [picture](fx_tools/recipe/rabi_compare.jpg) |
| 에리얼 "스매싱 어택" ([video](https://www.youtube.com/watch?v=C1fIkifhgYA)) | [123 rows](fx_tools/recipe/ariel_smashing_attack.tsv) | `smashing_attack`, `smashing_attack_hit` | 6.13 s / 5.37 s | 18.2 | [process](fx_tools/recipe/PROCESS_ariel_smashing_attack.md), [picture](fx_tools/recipe/ariel_compare.jpg) |

- Times count from the start of the skill. "Most screen layers at once" is the drawn pixels divided by the screen pixels; 롱 스피어 is about 6. The higher ones need a frame-rate check on a device.
- Textures are in `unity53_shell/Assets/ult_<eres, puris, jini, rabi, ariel>/` with Android import settings. Textures taken from another pixie's folder are listed in each recipe as `# borrow:`.
- Without Unity you can stage textures ([stage_textures.py](fx_tools/recipe/stage_textures.py)), preview ([preview_recipe.py](fx_tools/recipe/preview_recipe.py)) and run the checks (`python -m pytest fx_tools/recipe/test_skill4_recipes.py -q`). See the guide, section 8.

### Status

`dead_flame`, `dead_flame_hit` and `long_spear_hit` are saved prefabs. Wave 1 is recipes and textures, waiting for a Unity 5.3 build. Everything here is the look only. Nothing is connected to the game yet: none of these prefabs has a `CEBattleWeaponBuff`, and no ability row or bundle uses them.
