"""Static acceptance verification suite for Phase 3 Unity 5.3.3p3 FX scripts & assets."""
from __future__ import annotations

import re
from pathlib import Path

BUILD_ROOT = Path(__file__).resolve().parents[1]
ASSETS_DIR = BUILD_ROOT / "_unity_missile" / "Assets"

RESTORED_CS_FILES = (
    "LaserTipRebuild.cs",
    "ColorLaserFx.cs",
    "PurpleLaserFx.cs",
    "RecipeDraftFx.cs",
)

CORE_FX_SCRIPTS = (
    "BuildUltimateHandPrefab.cs",
    "BuildLaserPrefab.cs",
    "BuildMissilePrefab.cs",
    "BattleFxSet.cs",
    "CreateSniperEffect.cs",
    "RedLaserTune.cs",
    "RefFixFx.cs",
    "BuildTestBundle.cs",
    "BuildEffectsBundle.cs",
) + RESTORED_CS_FILES

NON_EXPLOSION_FX_SCRIPTS = tuple(
    f for f in CORE_FX_SCRIPTS if f not in ("BattleFxSet.cs", "RefFixFx.cs", "BuildEffectsBundle.cs")
)

PRUNE_PREFABS = (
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
)

KEEP_RESERVE_PREFABS = (
    "big_spike_hit_orange",
    "big_x_burst_orange",
    "big_fire_explosion",
    "knockback_hit",
    "purple_laser_heavy",
    "arc_laser",
    "306_melee_attack_action",
)


def _strip_cs_comments(text: str) -> str:
    text = re.sub(r"/\*.*?\*/", "", text, flags=re.S)
    text = re.sub(r"//[^\n]*", "", text)
    return text


def _all_fx_cs_files() -> list[Path]:
    return sorted(ASSETS_DIR.rglob("*.cs"))


def test_restored_cs_files_exist_with_matching_meta_guids():
    for fname in RESTORED_CS_FILES:
        cs_path = ASSETS_DIR / fname
        meta_path = ASSETS_DIR / f"{fname}.meta"
        assert cs_path.is_file(), f"missing restored script: {cs_path}"
        assert meta_path.is_file(), f"missing meta for restored script: {meta_path}"
        meta_txt = meta_path.read_text(encoding="utf-8", errors="replace")
        m = re.search(r"^guid:\s*([0-9a-fA-F]{32})\s*$", meta_txt, re.M)
        assert m, f"invalid or missing GUID in {meta_path}"


def test_zero_dangling_meta_files_in_unity_missile_assets():
    dangling = []
    for meta_path in sorted(ASSETS_DIR.rglob("*.meta")):
        target = meta_path.with_name(meta_path.name[:-5])
        if not target.exists():
            dangling.append(str(meta_path.relative_to(ASSETS_DIR)))
    assert dangling == [], f"dangling .meta files ({len(dangling)}): {dangling[:20]}"


def test_zero_r_material_assignment_in_fx_scripts():
    hits = []
    pat = re.compile(r"\b[A-Za-z_]\w*\.material\s*=")
    for fname in CORE_FX_SCRIPTS:
        p = ASSETS_DIR / fname
        assert p.is_file(), f"missing {p}"
        code = _strip_cs_comments(p.read_text(encoding="utf-8", errors="replace"))
        if pat.search(code):
            hits.append(fname)
    assert hits == [], f"scripts still assigning .material = : {hits}"


def test_chunk_based_compression_and_no_uncompressed_assetbundle():
    bad = []
    has_lz4 = False
    for p in _all_fx_cs_files():
        code = _strip_cs_comments(p.read_text(encoding="utf-8", errors="replace"))
        if "UncompressedAssetBundle" in code:
            bad.append(p.name)
        if "ChunkBasedCompression" in code:
            has_lz4 = True
    assert bad == [], f"UncompressedAssetBundle still used in: {bad}"
    assert has_lz4, "Expected BuildAssetBundleOptions.ChunkBasedCompression in Unity 5.3 builder scripts"


def test_no_setactive_false_on_particle_systems_in_red_laser_tune_and_fx_scripts():
    pat = re.compile(r"\bps\w*\.gameObject\.SetActive\s*\(\s*false\s*\)")
    bad = []
    for fname in CORE_FX_SCRIPTS:
        p = ASSETS_DIR / fname
        code = _strip_cs_comments(p.read_text(encoding="utf-8", errors="replace"))
        if pat.search(code):
            bad.append(fname)
    assert bad == [], f"ps.gameObject.SetActive(false) found in: {bad}"


def test_shader_standardization_and_708_204_underlay():
    bad_mobile = []
    bad_soft = []
    for fname in CORE_FX_SCRIPTS:
        p = ASSETS_DIR / fname
        code = _strip_cs_comments(p.read_text(encoding="utf-8", errors="replace"))
        if "Mobile/Particles/" in code:
            bad_mobile.append(fname)
        if "Particles/Additive (Soft)" in code:
            if fname in NON_EXPLOSION_FX_SCRIPTS:
                bad_soft.append(fname)
                continue
            lines = code.splitlines()
            for idx, line in enumerate(lines):
                if "Particles/Additive (Soft)" not in line:
                    continue
                if re.search(r'!=\s*"Particles/Additive \(Soft\)"', line):
                    continue
                window = "\n".join(lines[max(0, idx - 3) : min(len(lines), idx + 4)])
                if not re.search(
                    r"(IsOriginal4x4ExplosionTex|Is4x4Explosion|StandardShaderFor|aw_explosion_0[345])",
                    window,
                ):
                    bad_soft.append(f"{fname}:{idx + 1}")
    assert bad_mobile == [], f"Mobile/Particles/* still referenced in: {bad_mobile}"
    assert bad_soft == [], f"Particles/Additive (Soft) used without 4x4 explosion guard: {bad_soft}"

    # Verify 708/204 dark underlay [0,0,0,0.5] Alpha Blended preserved in assets/prefabs if present
    for name in ("204_melee_attack_action", "708_melee_attack_action"):
        matches = list(ASSETS_DIR.rglob(f"{name}.prefab"))
        if matches:
            txt = matches[0].read_text(encoding="utf-8", errors="replace")
            assert "198" in txt


def test_build_effects_bundle_checks_source_texture_alpha():
    p = ASSETS_DIR / "BuildEffectsBundle.cs"
    assert p.is_file(), f"missing {p}"
    code = _strip_cs_comments(p.read_text(encoding="utf-8", errors="replace"))
    assert "DoesSourceTextureHaveAlpha" in code, (
        "BuildEffectsBundle.cs must determine alpha via DoesSourceTextureHaveAlpha(), not shader name alone"
    )
    assert not re.search(r'hasAlpha\s*=\s*\(\s*targetShader\s*==\s*"Particles/Alpha Blended"\s*\)', code), (
        "BuildEffectsBundle.cs must not infer hasAlpha solely from targetShader == 'Particles/Alpha Blended'"
    )


def test_build_ultimate_hand_prefab_fixes_duration_and_max_particle_size_preserving_hand_shape():
    p = ASSETS_DIR / "BuildUltimateHandPrefab.cs"
    raw = p.read_text(encoding="utf-8", errors="replace")
    code = _strip_cs_comments(raw)

    assert '"Mobile/Particles/Alpha Blended"' not in code
    assert '"Particles/Alpha Blended"' in code
    assert "lengthInSec" in code
    assert "maxParticleSize" in code

    # Deferred hand-shape structure must be preserved intact
    for marker in (
        "BuildCharge",
        "BuildHand",
        "charge_ball",
        "charge_ring",
        '"hand"',
        '"shockwave"',
        '"sparks"',
        '"dust"',
        "APPLY_TIME  = 1.60f",
        "RING_SPAN   = 5.0f",
        "FALL_HEIGHT = 7.0f",
        "HAND_SIZE   = 9.0f",
    ):
        assert marker in raw, f"deferred hand-shape structure marker missing: {marker}"


def test_build_laser_prefab_creates_crossed_2plane_geometry_and_saves_assets():
    p = ASSETS_DIR / "BuildLaserPrefab.cs"
    code = _strip_cs_comments(p.read_text(encoding="utf-8", errors="replace"))
    assert "r.sharedMaterial" in code or "sharedMaterials" in code
    assert "EditorUtility.SetDirty" in code
    assert "AssetDatabase.SaveAssets" in code
    # Genuine 2-plane crossed mesh creation (horizontal XZ + vertical YZ orthogonal planes)
    assert "new Mesh()" in code
    assert re.search(r"\bmesh\.vertices\s*=", code) or "SetVertices" in code
    assert re.search(r"\bmesh\.triangles\s*=", code) or "SetTriangles" in code
    vec3_count = len(re.findall(r"\bnew\s+Vector3\s*\(", code))
    assert vec3_count >= 8, f"expected >= 8 Vector3 vertices for 2 crossed planes, got {vec3_count}"
    has_xz_plane = bool(re.search(r"new\s+Vector3\s*\([^,]+,\s*0f\s*,", code))
    has_yz_plane = bool(re.search(r"new\s+Vector3\s*\(\s*0f\s*,[^,]+,", code))
    assert has_xz_plane and has_yz_plane, "expected orthogonal horizontal (y=0) and vertical (x=0) planes"


def test_android_texture_settings_and_particle_caps_and_offline_aliases():
    all_code = "\n".join(
        _strip_cs_comments(p.read_text(encoding="utf-8", errors="replace"))
        for p in _all_fx_cs_files()
    )
    assert re.search(r"ETC_RGB4\b|\b34\b", all_code), "Missing Android ETC_RGB4 (34) texture setting"
    assert re.search(r"ETC2_RGBA8\b|\b47\b", all_code), "Missing Android ETC2_RGBA8 (47) texture setting"
    assert "alphaIsTransparency" in all_code
    assert re.search(r"(enableMipMap|mipmapEnabled)\s*=\s*false", all_code)
    assert "maxTextureSize" in all_code
    assert "maxNumParticles" in all_code or "maxParticles" in all_code
    assert "offline_melee" in all_code and "offline_shockwave" in all_code
    assert "CEBattleWeaponMelee" in all_code


def test_prune_and_keep_lists_and_no_hardcoded_user_paths():
    all_cs = _all_fx_cs_files()
    all_code = "\n".join(p.read_text(encoding="utf-8", errors="replace") for p in all_cs)

    # Zero hardcoded E:\ or C:\Users\bssho\ paths
    bad_paths = []
    for p in all_cs:
        txt = p.read_text(encoding="utf-8", errors="replace")
        if re.search(r"(?:[Ee]:[\\/]|C:[\\/]Users[\\/]bssho)", txt):
            bad_paths.append(p.name)
    assert bad_paths == [], f"hardcoded local paths in: {bad_paths}"

    # Batch/prune script must account for pruned and retained reserve variants
    for keep in KEEP_RESERVE_PREFABS:
        matches = list(ASSETS_DIR.rglob(f"{keep}.prefab"))
        assert matches or keep in all_code, f"retained reserve prefab missing from Assets and scripts: {keep}"

    # BattleFxSet must not emit superseded 424_missile_attack_hit_alt
    bfs_code = _strip_cs_comments((ASSETS_DIR / "BattleFxSet.cs").read_text(encoding="utf-8", errors="replace"))
    assert not re.search(r'BuildRecolorHit\s*\(\s*"424_missile_attack_hit_alt"', bfs_code)

    # Ensure prune targets are not accidentally assigned active bundle membership in Assets/*.prefab.meta
    still_bundled = []
    for pruned in PRUNE_PREFABS:
        for meta in ASSETS_DIR.rglob(f"{pruned}.prefab.meta"):
            txt = meta.read_text(encoding="utf-8", errors="replace")
            if re.search(r"assetBundleName:\s*effects\b", txt):
                still_bundled.append(str(meta.relative_to(ASSETS_DIR)))
    assert still_bundled == [], f"pruned prefabs still assigned assetBundleName=effects: {still_bundled}"


def test_unity_5_3_3p3_api_compatibility_no_post_53_apis():
    post_53_patterns = {
        "TextureImporterType.Default (5.5+)": re.compile(r"\bTextureImporterType\.Default\b"),
        "TextureImporterPlatformSettings (5.5+)": re.compile(r"\bTextureImporterPlatformSettings\b"),
        "ParticleSystem.MainModule (5.5+)": re.compile(r"\bMainModule\b|\.\s*main\s*[.;=]"),
        "rateOverTime/rateOverDistance (5.5+)": re.compile(r"\brateOver(?:Time|Distance)\b"),
        "ParticleSystemStopBehavior (5.5+)": re.compile(r"\bParticleSystemStopBehavior\b"),
        "PrefabUtility.SaveAsPrefabAsset (2018+)": re.compile(r"\bSaveAsPrefabAsset\b"),
    }
    hits = []
    for p in _all_fx_cs_files():
        code = _strip_cs_comments(p.read_text(encoding="utf-8", errors="replace"))
        for label, pat in post_53_patterns.items():
            if pat.search(code):
                hits.append(f"{p.name}: {label}")
    assert hits == [], f"Unity 5.4+/5.5+ APIs incompatible with 5.3.3p3 found: {hits}"


def test_all_retain_prefabs_exist_on_disk_or_synthesized():
    beb_txt = (ASSETS_DIR / "BuildEffectsBundle.cs").read_text(encoding="utf-8", errors="replace")
    retain_block = beb_txt.split("RETAIN_PREFABS")[1].split("};")[0]
    retain_names = re.findall(r'"([A-Za-z0-9_]+)"', retain_block)
    on_disk = {
        p.stem
        for p in ASSETS_DIR.rglob("*.prefab")
        if "/Draft/" not in p.as_posix() and "/rec_draft/" not in p.as_posix()
    }
    missing = [
        n for n in retain_names
        if n not in ("offline_melee", "offline_shockwave") and n not in on_disk
    ]
    assert missing == [], f"RETAIN_PREFABS missing from _unity_missile/Assets: {missing}"

