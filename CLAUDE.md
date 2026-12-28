# CLAUDE.md

Rules for the `Particle_Effects` branch.

## Skill 4 Particle Effect Reference (rule)

The reference for every pixie's Skill 4 (ultimate) particle effect is this playlist: https://www.youtube.com/playlist?list=PLmlRww_SJue4hv5DgojJRaQTW1Jyx_qgt

- **Name match:** the `{이름}` in the video title `마스터 오브 이터니티(M.O.E.) {이름} 궁극기 - {스킬명}` = the folder `source_trove/일러스트/픽시/오리지널/{이름}/` = the pixie's name in the tables (`pixie_tbl.name_id` → `text_tbl` `kor`). Match by name only, never by playlist position, `view_order` or `model_id`.
- **Lookup:** `fx_tools/SKILL4_REFERENCE.tsv` (name, skill, folder, video). `folder` is relative to `source_trove/일러스트/픽시/`. `source_trove` and `pixie_tbl.xml` / `text_tbl.xml` are in the main game project, not in this repo.
- **Before making or changing a Skill 4 effect,** watch that pixie's own video and take shape, colour and timing from it. Do not substitute another pixie's video or an invented design.
- **Use the `/ffmpeg-skill` skill whenever a YouTube video is the reference for a Unity particle effect** (this playlist or any other). Download the video first (`uvx --python 3.12 yt-dlp <url>`), then use `ffmpeg-skill look` for the overview and close ranges, and take the timing, shape and colour from those frames, not from memory or the title.
- **Build order and checklist:** follow `fx_tools/SKILL4_EFFECT_GUIDE.md` (read the video, infer the values, build in Unity 5.3, compare the saved prefab and a render with the video) for every new Skill 4 effect.
- **No video in the playlist:** 이누에, 캐시 (folders exist), and pixies with no folder (에벨스, the empty slot 107). Ask the user which reference to use.
- **Exception:** the 하츠네미쿠 video maps to `픽시/콜라보/미쿠/`.
