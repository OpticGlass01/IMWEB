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

These are the look only. They are not connected to the game yet: neither has a `CEBattleWeaponBuff`, and no ability row or bundle uses them.
