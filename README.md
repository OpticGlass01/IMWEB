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

### Status

The three prefabs are the look only. They are not connected to the game yet: none has a `CEBattleWeaponBuff`, and no ability row or bundle uses them.
