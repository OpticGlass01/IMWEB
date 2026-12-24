"""Static acceptance tests for Phase 4 dnSpy C# patch snippets."""
from __future__ import annotations

import re
from pathlib import Path

GAME_DIR = Path(__file__).resolve().parents[1]
SNIPPETS_DIR = GAME_DIR / "dnspy_snippets"

SNIPPET_1 = SNIPPETS_DIR / "CEInstanceResource_CreateEffect_cache.cs"
SNIPPET_2 = SNIPPETS_DIR / "CEManagerBattleEffect_CreateEffectObject_preserve_shaders_and_active.cs"
SNIPPET_3 = SNIPPETS_DIR / "CEWeaponFire_OnDamageEventMissile_detach_trail.cs"
SNIPPET_4 = SNIPPETS_DIR / "CEInstanceResource_CreateDataSuit_exclude_psr_bounds.cs"

ALL_SNIPPETS = (SNIPPET_1, SNIPPET_2, SNIPPET_3, SNIPPET_4)


def _strip_comments_and_strings(text: str) -> str:
    text = re.sub(r"/\*.*?\*/", "", text, flags=re.S)
    text = re.sub(r"//[^\n]*", "", text)
    text = re.sub(r'"(?:\\.|[^"\\])*"', '""', text)
    return text


def _assert_no_bare_type(code: str, type_name: str, expected_prefix: str, snippet_name: str) -> None:
    # Reject bare usage like `new ParticleSystemRenderer` or `Transform ` not preceded by `expected_prefix` or `.`
    for m in re.finditer(rf"(?<![\w.]){re.escape(type_name)}\b", code):
        raise AssertionError(
            f"{snippet_name}: bare `{type_name}` must be qualified as `{expected_prefix}{type_name}` "
            f"per dnspy-edit-method-usings.md"
        )


def test_all_four_snippets_exist():
    for path in ALL_SNIPPETS:
        assert path.is_file(), f"missing dnSpy snippet: {path}"


def test_dnspy_edit_method_usings_rule_across_snippets():
    for path in ALL_SNIPPETS:
        raw = path.read_text(encoding="utf-8")
        code = _strip_comments_and_strings(raw)
        assert not re.search(r"^\s*using\s+[A-Za-z_][\w.]*\s*;", code, re.M), (
            f"{path.name}: bare using directive not allowed in dnSpy Edit Method snippet"
        )
        # Newly introduced BCL/Unity types must never appear unqualified.
        _assert_no_bare_type(code, "Resources", "UnityEngine.", path.name)
        _assert_no_bare_type(code, "ParticleSystemRenderer", "UnityEngine.", path.name)
        _assert_no_bare_type(code, "File", "System.IO.", path.name)
        _assert_no_bare_type(code, "Path", "System.IO.", path.name)

    # Snippet #3 (OnDamageEventMissile) had neither Transform nor ParticleSystem in original method.
    s3_code = _strip_comments_and_strings(SNIPPET_3.read_text(encoding="utf-8"))
    _assert_no_bare_type(s3_code, "Transform", "UnityEngine.", SNIPPET_3.name)
    _assert_no_bare_type(s3_code, "ParticleSystem", "UnityEngine.", SNIPPET_3.name)
    _assert_no_bare_type(s3_code, "Object", "UnityEngine.", SNIPPET_3.name)


def test_snippet_1_create_effect_persistent_bundle_handle():
    raw = SNIPPET_1.read_text(encoding="utf-8")
    code = _strip_comments_and_strings(raw)
    assert "CreateEffect(" in code
    assert "OfflineEffectCache" in raw
    assert "CEWeaponEffect_Tool" in code
    assert "OfflineBundle/effects" in raw
    assert "UnityEngine.Resources.FindObjectsOfTypeAll" in code
    assert "LoadFromFile" in code
    # Must NOT unload the effects AssetBundle after each LoadAsset call
    assert not re.search(r"\.Unload\s*\(\s*false\s*\)", code), (
        "Snippet #1 must keep a persistent AssetBundle handle without per-prefab Unload(false)"
    )
    assert "offline_melee" in raw and "offline_shockwave" in raw
    assert "CEBattleWeaponMelee" in code


def test_snippet_2_create_effect_object_preserves_shaders_and_inactive_children():
    raw = SNIPPET_2.read_text(encoding="utf-8")
    code = _strip_comments_and_strings(raw)
    assert "CreateEffectObject(" in code
    assert "Shader.Find" in code
    assert re.search(r"shader\s*!=\s*null\s*&&\s*shader\s*!=\s*sharedMaterials\s*\[\s*\w+\s*\]\.shader", code), (
        "Snippet #2 must guard sharedMaterials[j].shader assignment with shader != null && shader != sharedMaterials[j].shader"
    )
    assert re.search(r"!\s*componentsInChildren2\s*\[\s*\w+\s*\]\.gameObject\.activeSelf", code), (
        "Snippet #2 must skip inactive child ParticleSystem GameObjects (!activeSelf)"
    )
    assert "if (num2 > 0)" in code
    assert "[OfflineFX]" in raw


def test_snippet_3_on_damage_event_missile_detaches_smoke_trail():
    raw = SNIPPET_3.read_text(encoding="utf-8")
    code = _strip_comments_and_strings(raw)
    assert "OnDamageEventMissile(CEBattleWeaponMissile FFNCIELMPLN)" in code
    assert '"smoke"' in raw
    assert re.search(r"Find\s*\(", code)
    assert re.search(r"\.parent\s*=\s*null", code)
    assert "UnityEngine.ParticleSystem" in code
    # Must stop emission without clearing existing world-space smoke puffs
    assert ("Stop(false)" in code or "enableEmission = false" in code)
    assert ".Clear(" not in code
    assert re.search(r"UnityEngine\.Object\.Destroy\s*\([^,]+,\s*1(\.0)?f\s*\)", code)
    assert "UnityEngine.Object.Destroy(FFNCIELMPLN.gameObject)" in code


def test_snippet_4_create_data_suit_excludes_psr_from_seed_and_loop():
    raw = SNIPPET_4.read_text(encoding="utf-8")
    code = _strip_comments_and_strings(raw)
    assert "CreateDataSuit(" in code
    assert "UnityEngine.ParticleSystemRenderer" in code
    # Must not blindly seed Bounds with componentsInChildren[0].bounds
    assert "componentsInChildren[0].bounds" not in code, (
        "Snippet #4 must not blindly seed Bounds with componentsInChildren[0].bounds"
    )
    # Must skip ParticleSystemRenderer inside the bounds calculation loop
    assert re.search(r"is\s+UnityEngine\.ParticleSystemRenderer", code)
    # Must still compute height auto-normalization when valid non-PSR bounds exist
    assert "1f / y" in code or "1f / bounds.size.y" in code
