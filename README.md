## This is Particle_Effect Repo.

When Creating Particle Effect, Refer this (https://www.youtube.com/watch?v=LOWUyonNZF8&list=PLmlRww_SJue4hv5DgojJRaQTW1Jyx_qgt) and align Each Source_trove index character name fits with youtube video name.

## Battle effects (basic attacks and suit skills)

Reference for rebuilding lasers, missiles, bullets, melee, buffs, dashes, leaps, knockbacks and pulls, measured from gameplay videos and read from the original 1.1.7 APK. No prefabs yet. Written in Korean.

| What | Where |
|---|---|
| Guide: structure, base effects and colour children, timing, mesh motion, enemies and bosses | [fx_tools/BATTLE_FX_GUIDE.md](fx_tools/BATTLE_FX_GUIDE.md) |
| Tables (skills, layers, movement, clips, textures) and scene pictures | [fx_tools/battle_fx/](fx_tools/battle_fx/) |
| Zip of everything above plus the original textures and the evidence notes (Git LFS, 27 MB) | [battle_fx_deploy/](battle_fx_deploy/) |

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

The prefab was built in Unity 5.3 with an older builder. On 2026-12-29 the 45 stored values that the current builder writes differently (particle caps, root material) were edited directly in the file, without Unity. `check_recipe.py` finds no differences, and the edited file opens and renders in Unity 5.3.

### Wave 1: 에레스, 퓨리스, 지니, 라비, 에리얼

Recipes, textures and prefabs. The prefabs were built in Unity 5.3.3p3 on 2026-12-29, and `check_recipe.py` finds no difference between the stored values and the recipes. In the pictures the video is on the left and the Unity render on the right.

| Pixie, skill, video | Recipe | Prefabs | Ends / damage number | Most screen layers at once | Process and picture |
|---|---|---|---|---|---|
| 에레스 "온 더 스테이지" ([video](https://www.youtube.com/watch?v=LOWUyonNZF8)) | [104 rows](fx_tools/recipe/eres_on_the_stage.tsv) | `on_the_stage`, `on_the_stage_hit` | 5.75 s / 4.63 s | 17.5 | [process](fx_tools/recipe/PROCESS_eres_on_the_stage.md), [picture](fx_tools/recipe/eres_compare.jpg) |
| 퓨리스 "마그네틱 선더볼트" ([video](https://www.youtube.com/watch?v=LKGhre0Ns5I)) | [48 rows](fx_tools/recipe/puris_magnetic_thunderbolt.tsv) | `magnetic_thunderbolt`, `magnetic_thunderbolt_hit` | 4.2 s / 3.93 s | 13.9 | [process](fx_tools/recipe/PROCESS_puris_magnetic_thunderbolt.md), [picture](fx_tools/recipe/puris_compare.jpg) |
| 지니 "시스템 리셋" ([video](https://www.youtube.com/watch?v=z-rQRH17Z6w)) | [64 rows](fx_tools/recipe/jini_system_reset.tsv) | `system_reset`, `system_reset_hit` | 7.9 s / 4.65 s (heal) | 14.5 | [process](fx_tools/recipe/PROCESS_jini_system_reset.md), [picture](fx_tools/recipe/jini_compare.jpg) |
| 라비 "배드 붐" ([video](https://www.youtube.com/watch?v=iOUlxzD4KsE)) | [44 rows](fx_tools/recipe/rabi_bad_boom.tsv) | `bad_boom`, `bad_boom_hit` | 4.05 s / 3.1 s | 7.0 | [process](fx_tools/recipe/PROCESS_rabi_bad_boom.md), [picture](fx_tools/recipe/rabi_compare.jpg) |
| 에리얼 "스매싱 어택" ([video](https://www.youtube.com/watch?v=C1fIkifhgYA)) | [123 rows](fx_tools/recipe/ariel_smashing_attack.tsv) | `smashing_attack`, `smashing_attack_hit` | 6.13 s / 5.37 s | 18.2 | [process](fx_tools/recipe/PROCESS_ariel_smashing_attack.md), [picture](fx_tools/recipe/ariel_compare.jpg) |

- Times count from the start of the skill. "Most screen layers at once" is the drawn pixels divided by the screen pixels; 롱 스피어 is about 6. The higher ones need a frame-rate check on a device.
- Textures are in `unity53_shell/Assets/ult_<eres, puris, jini, rabi, ariel>/` with Android import settings. Textures taken from another pixie's folder are listed in each recipe as `# borrow:`.
- Without Unity you can stage textures ([stage_textures.py](fx_tools/recipe/stage_textures.py)), preview ([preview_recipe.py](fx_tools/recipe/preview_recipe.py)) and run the checks (`python -m pytest fx_tools/recipe/test_skill4_recipes.py -q`). See the guide, section 8.

### Wave 2: 아이린, 네이즈, 데비, 안나, 에이프릴

Recipes and textures only. **The prefabs are not built yet:** that needs a PC with Unity 5.3.3p3. In the pictures the video is on the left and `preview_recipe.py` (an approximate render, not Unity) on the right.

| Pixie, skill, video | Recipe | Prefabs to build | Ends / damage number | Most screen layers at once | Process and picture |
|---|---|---|---|---|---|
| 아이린 "밀키 웨이" ([video](https://www.youtube.com/watch?v=ZabM_oHYbQg)) | [63 rows](fx_tools/recipe/airin_milky_way.tsv) | `milky_way`, `milky_way_hit` | 7.26 s / 4.7 s (heal) | 11.1 | [process](fx_tools/recipe/PROCESS_airin_milky_way.md), [picture](fx_tools/recipe/airin_compare.jpg) |
| 네이즈 "1000t 어택" ([video](https://www.youtube.com/watch?v=c-dICzcrgLA)) | [70 rows](fx_tools/recipe/neiz_1000t_attack.tsv) | `n1000t_attack`, `n1000t_attack_hit` | 3.3 s / 2.07 s | 11.6 | [process](fx_tools/recipe/PROCESS_neiz_1000t_attack.md), [picture](fx_tools/recipe/neiz_compare.jpg) |
| 데비 "데들리 키스" ([video](https://www.youtube.com/watch?v=baWBlddou6Y)) | [53 rows](fx_tools/recipe/debi_deadly_kiss.tsv) | `deadly_kiss`, `deadly_kiss_hit` | 3.97 s / 3.5 s | 11.3 | [process](fx_tools/recipe/PROCESS_debi_deadly_kiss.md), [picture](fx_tools/recipe/debi_compare.jpg) |
| 안나 "미스터리 사인" ([video](https://www.youtube.com/watch?v=zC9u8dsAKm8)) | [110 rows](fx_tools/recipe/anna_mystery_sign.tsv) | `mystery_sign`, `mystery_sign_hit` | 6.44 s / none (buff) | 12.2 | [process](fx_tools/recipe/PROCESS_anna_mystery_sign.md), [picture](fx_tools/recipe/anna_compare.jpg) |
| 에이프릴 "리플렉션 미러" ([video](https://www.youtube.com/watch?v=EWw7mw8NKDw)) | [82 rows](fx_tools/recipe/april_reflection_mirror.tsv) | `reflection_mirror`, `reflection_mirror_hit` | 4.85 s / 4.3 s | 11.0 | [process](fx_tools/recipe/PROCESS_april_reflection_mirror.md), [picture](fx_tools/recipe/april_compare.jpg) |

- Screen layers are measured at the camera distance used for the comparison, over every frame at 30 fps. A closer camera covers more (에이프릴 15.8, 아이린 12.8, 데비 12.5 at distance 1).
- Textures are in `unity53_shell/Assets/ult_<airin, neiz, debi, anna, april>/`. Copy that folder into the Unity project before the build; the borrowed textures are in it.

### Wave 3: 아키, 큐비, 메이디, 율리아, 마요, 리타, 라시스, 카나, 로디, 카루

Recipes and textures only, made the same way as Wave 2. **The prefabs are not built yet** (Unity 5.3.3p3 needed). In the pictures the video is on the left and `preview_recipe.py` (an approximate render, not Unity) on the right.

| Pixie, skill, video | Recipe | Prefabs to build | Ends / damage number | Most screen layers at once | Process and picture |
|---|---|---|---|---|---|
| 아키 "데스 크로스" ([video](https://www.youtube.com/watch?v=3lFyPdymY78)) | [62 rows](fx_tools/recipe/aki_death_cross.tsv) | `death_cross`, `death_cross_hit` | 5.32 s / 4.30 s | 14.1 | [process](fx_tools/recipe/PROCESS_aki_death_cross.md), [picture](fx_tools/recipe/aki_compare.jpg) |
| 큐비 "드레인 소울" ([video](https://www.youtube.com/watch?v=LRxu1XtMkZ4)) | [50 rows](fx_tools/recipe/qubi_drain_soul.tsv) | `drain_soul`, `drain_soul_hit` | 4.67 s / 4.23 s | 12.6 | [process](fx_tools/recipe/PROCESS_qubi_drain_soul.md), [picture](fx_tools/recipe/qubi_compare.jpg) |
| 메이디 "클린업" ([video](https://www.youtube.com/watch?v=mqQNe0GRdQ0)) | [108 rows](fx_tools/recipe/maydi_clean_up.tsv) | `clean_up`, `clean_up_hit` | 4.64 s / 3.73 s | 13.0 | [process](fx_tools/recipe/PROCESS_maydi_clean_up.md), [picture](fx_tools/recipe/maydi_compare.jpg) |
| 율리아 "에시드 붐" ([video](https://www.youtube.com/watch?v=PMj6-tmgHDY)) | [41 rows](fx_tools/recipe/yulia_acid_boom.tsv) | `acid_boom_hit` | 7.0 s / 4.33 s | 14.3 | [process](fx_tools/recipe/PROCESS_yulia_acid_boom.md), [picture](fx_tools/recipe/yulia_compare.jpg) |
| 마요 "레드 스핀" ([video](https://www.youtube.com/watch?v=Iy0Z2GzT1_E)) | [41 rows](fx_tools/recipe/mayo_red_spin.tsv) | `red_spin`, `red_spin_hit` | 5.53 s / 4.65 s | 17.5 | [process](fx_tools/recipe/PROCESS_mayo_red_spin.md), [picture](fx_tools/recipe/mayo_compare.jpg) |
| 리타 "아이스 크래쉬" ([video](https://www.youtube.com/watch?v=ypMxLMLtucQ)) | [108 rows](fx_tools/recipe/rita_ice_crash.tsv) | `ice_crash_hit` | 5.07 s / 3.83 s | 12.4 | [process](fx_tools/recipe/PROCESS_rita_ice_crash.md), [picture](fx_tools/recipe/rita_compare.jpg) |
| 라시스 "슈팅 스타" ([video](https://www.youtube.com/watch?v=9FbSt0AxFzs)) | [109 rows](fx_tools/recipe/rasis_shooting_star.tsv) | `shooting_star`, `shooting_star_hit` | 6.2 s / 5.23 s | 6.2 | [process](fx_tools/recipe/PROCESS_rasis_shooting_star.md), [picture](fx_tools/recipe/rasis_compare.jpg) |
| 카나 "나이트메어" ([video](https://www.youtube.com/watch?v=jrA5CzAnNFY)) | [99 rows](fx_tools/recipe/kana_nightmare.tsv) | `nightmare_hit` | 3.83 s / 3.00 s | 15.5 | [process](fx_tools/recipe/PROCESS_kana_nightmare.md), [picture](fx_tools/recipe/kana_compare.jpg) |
| 로디 "사운드 웨이브" ([video](https://www.youtube.com/watch?v=sE9BMWNVwtQ)) | [82 rows](fx_tools/recipe/rodi_sound_wave.tsv) | `sound_wave_hit` | 7.47 s / 6.32 s | 11.2 | [process](fx_tools/recipe/PROCESS_rodi_sound_wave.md), [picture](fx_tools/recipe/rodi_compare.jpg) |
| 카루 "백본" ([video](https://www.youtube.com/watch?v=vAiLuYLdHcw)) | [64 rows](fx_tools/recipe/karu_backbone.tsv) | `backbone`, `backbone_hit` | 5.27 s / 4.53 s | 11.4 | [process](fx_tools/recipe/PROCESS_karu_backbone.md), [picture](fx_tools/recipe/karu_compare.jpg) |

- Screen layers are measured at the comparison camera of each skill, over every frame. The target is 12; the higher ones need a frame-rate check on a device first.
- Textures are in `unity53_shell/Assets/ult_<aki, qubi, maydi, yulia, mayo, rita, rasis, kana, rodi, karu>/`. Copy that folder into the Unity project before the build.

### Wave 4: 플로렌스, 라헬, 오필리아, 마들렌, 크루아, 하츠네미쿠, 브리, 노엘, 루시, 로시난테, 라일라, 아미

Recipes and textures only, made the same way as Waves 2 and 3. **The prefabs are not built yet** (Unity 5.3.3p3 needed). In the pictures the video is on the left and `preview_recipe.py` (an approximate render, not Unity) on the right.

| Pixie, skill, video | Recipe | Prefabs to build | Ends / damage number | Most screen layers at once | Process and picture |
|---|---|---|---|---|---|
| 플로렌스 "윙 오브 엔젤" ([video](https://www.youtube.com/watch?v=G_3uJWw5KJU)) | [35 rows](fx_tools/recipe/florence_wing_of_angel.tsv) | `wing_of_angel`, `wing_of_angel_hit` | 7.40 s / 4.83 s (heal) | 8.1 | [process](fx_tools/recipe/PROCESS_florence_wing_of_angel.md), [picture](fx_tools/recipe/florence_compare.jpg) |
| 라헬 "에어 레이드" ([video](https://www.youtube.com/watch?v=nR65y2ehs0c)) | [110 rows](fx_tools/recipe/rahel_air_raid.tsv) | `air_raid`, `air_raid_hit`, `air_raid_ship` | 6.48 s / 5.57 s | 4.7 | [process](fx_tools/recipe/PROCESS_rahel_air_raid.md), [picture](fx_tools/recipe/rahel_compare.jpg) |
| 오필리아 "언리미트네스" ([video](https://www.youtube.com/watch?v=43T8onumLfo)) | [29 rows](fx_tools/recipe/ophelia_unlimitness.tsv) | `unlimitness`, `unlimitness_hit` | 5.93 s / 4.43 s (buff) | 13.0 | [process](fx_tools/recipe/PROCESS_ophelia_unlimitness.md), [picture](fx_tools/recipe/ophelia_compare.jpg) |
| 마들렌 "아스가르드 어택" ([video](https://www.youtube.com/watch?v=-iJdusfuHO4)) | [110 rows](fx_tools/recipe/madeleine_asgard_attack.tsv) | `asgard_attack`, `asgard_attack_hit`, `asgard_attack_ship` | 8.46 s / 7.37 s | 10.8 | [process](fx_tools/recipe/PROCESS_madeleine_asgard_attack.md), [picture](fx_tools/recipe/madeleine_compare.jpg) |
| 크루아 "오버드라이브" ([video](https://www.youtube.com/watch?v=W3_I6fEosDs)) | [62 rows](fx_tools/recipe/crua_overdrive.tsv) | `overdrive_hit` | 5.55 s / 4.03 s (buff) | 15.5 | [process](fx_tools/recipe/PROCESS_crua_overdrive.md), [picture](fx_tools/recipe/crua_compare.jpg) |
| 하츠네미쿠 "퓨어 보이스" ([video](https://www.youtube.com/watch?v=ywyh-lS8z6w)) | [110 rows](fx_tools/recipe/miku_pure_voice.tsv) | `pure_voice`, `pure_voice_hit`, `pure_voice_speaker` | 8.27 s / 5.60 s (heal) | 7.0 | [process](fx_tools/recipe/PROCESS_miku_pure_voice.md), [picture](fx_tools/recipe/miku_compare.jpg) |
| 브리 "크림슨 카니발" ([video](https://www.youtube.com/watch?v=KJsy_vHRNig)) | [108 rows](fx_tools/recipe/bri_crimson_carnival.tsv) | `crimson_carnival`, `crimson_carnival_hit` | 7.17 s / 5.43 s | 13.9 | [process](fx_tools/recipe/PROCESS_bri_crimson_carnival.md), [picture](fx_tools/recipe/bri_compare.jpg) |
| 노엘 "리버스 크로니클" ([video](https://www.youtube.com/watch?v=UFRn4EvGyWo)) | [61 rows](fx_tools/recipe/noel_reverse_chronicle.tsv) | `reverse_chronicle`, `reverse_chronicle_hit` | 4.90 s / 5.43 s (heal) | 11.8 | [process](fx_tools/recipe/PROCESS_noel_reverse_chronicle.md), [picture](fx_tools/recipe/noel_compare.jpg) |
| 루시 "사바스 서클" ([video](https://www.youtube.com/watch?v=rUDnzat-3rk)) | [110 rows](fx_tools/recipe/lucy_sabbath_circle.tsv) | `sabbath_circle_hit` | 6.40 s / 5.43 s | 11.4 | [process](fx_tools/recipe/PROCESS_lucy_sabbath_circle.md), [picture](fx_tools/recipe/lucy_compare.jpg) |
| 로시난테 "피어싱 소드" ([video](https://www.youtube.com/watch?v=RzMibmPwGn8)) | [110 rows](fx_tools/recipe/rocinante_piercing_sword.tsv) | `piercing_sword`, `piercing_sword_hit` | 6.27 s / 5.10 s | 8.5 | [process](fx_tools/recipe/PROCESS_rocinante_piercing_sword.md), [picture](fx_tools/recipe/rocinante_compare.jpg) |
| 라일라 "히다야트" ([video](https://www.youtube.com/watch?v=0wNkDxhhSLs)) | [62 rows](fx_tools/recipe/laila_hidayat.tsv) | `hidayat`, `hidayat_hit` | 7.47 s / 6.7 s (buff) | 10.5 | [process](fx_tools/recipe/PROCESS_laila_hidayat.md), [picture](fx_tools/recipe/laila_compare.jpg) |
| 아미 "하울링 볼케이노" ([video](https://www.youtube.com/watch?v=uJ6RWvyYqtw)) | [109 rows](fx_tools/recipe/ami_howling_volcano.tsv) | `howling_volcano`, `howling_volcano_ground`, `howling_volcano_hit` | 6.2 s / 5.37 s | 10.6 | [process](fx_tools/recipe/PROCESS_ami_howling_volcano.md), [picture](fx_tools/recipe/ami_compare.jpg) |

- Screen layers are measured at the comparison camera of each skill, over every frame. The target is 12; the higher ones need a frame-rate check on a device first.
- Textures are in `unity53_shell/Assets/ult_<florence, rahel, ophelia, madeleine, crua, miku, bri, noel, lucy, rocinante, laila, ami>/`. Copy that folder into the Unity project before the build.

### Status

Everything here is the look only. 레아스, 에밀리 and Wave 1 are saved prefabs; Waves 2, 3 and 4 still have to be built in Unity 5.3. Nothing is connected to the game yet: none of these prefabs has a `CEBattleWeaponBuff`, and no ability row or bundle uses them.
