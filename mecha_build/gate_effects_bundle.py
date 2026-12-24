#!/usr/bin/env python3
# ============================================================================
# Battle Effects Bundle Gate (UnityPy) — Unity 5.3.3p3 Android validation
#   Usage:
#     python gate_effects_bundle.py <bundle_path> [--ability-tbl PATH]
#                                   [--allow-4x4-explosion NAMES...]
#   Checks:
#     1. ability_tbl.xml resolution (when --ability-tbl given): non-empty
#        effect_action/effect_projectile/effect_hit exist in bundle or
#        offline_melee/offline_shockwave aliases; bundle effect_projectile
#        prefabs carry a CEBattleWeapon* MonoBehaviour.
#     2. Strict builtin shader allowlist: Particles/Additive (builtin path_id),
#        Particles/Alpha Blended, and Particles/Additive (Soft) ONLY on
#        allowlisted 4x4 sheet explosions; rejects Mobile/Particles/*,
#        Premultiply, <NULL>, AssetRipper dummy shaders, and stale _Color tints.
#     3. Zero null/missing materials on renderers, zero missing MonoScripts,
#        zero stray Animator/Avatar/AnimatorController/AnimationClip/Light.
#     4. Android textures strictly ETC_RGB4 (34) or ETC2_RGBA8 (47) and <= 256px.
#     5. ParticleSystems: maxNumParticles <= 256, finite positive lengthInSec,
#        and zero inactive ParticleSystem GameObjects (m_IsActive == True).
# ============================================================================
from __future__ import annotations

import argparse
import math
import os
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

try:
    import UnityPy
except ImportError:
    UnityPy = None

PARTICLES_ADDITIVE = -1790184940284703994  # builtin_extra Particles/Additive path_id
DUMMY_SHADER_IDS = {
    1528468072800309490,  # AssetRipper stub shader with fake builtin name
}
ALLOWED_SHADERS = {
    "Particles/Additive",
    "Particles/Alpha Blended",
    "Particles/Additive (Soft)",
}
MESH_ALLOWED_SHADERS = {"Unlit/Texture"}
SOFT_SHADER = "Particles/Additive (Soft)"
DEFAULT_4X4_EXPLOSION_PREFABS = {
    "784_bullet_attack_hit",
    "purple_laser_hit",
    "1184_beam_attack_hit_orange",
    "1184_beam_attack_hit_purple",
}
OFFLINE_EFFECT_ALIASES = {"offline_melee", "offline_shockwave"}
STRAY_CLASSES = {"Animator", "Avatar", "AnimatorController", "AnimationClip", "Light"}
ANDROID_TEX_FORMATS = {34: "ETC_RGB4", 47: "ETC2_RGBA8"}
MAX_TEX_SIZE = 256
MAX_PARTICLES = 256


def _pptr_path_id(pptr) -> int:
    if pptr is None:
        return 0
    if isinstance(pptr, dict):
        return int(pptr.get("m_PathID", pptr.get("path_id", 0)) or 0)
    pid = getattr(pptr, "path_id", None)
    if pid is None:
        pid = getattr(pptr, "m_PathID", 0)
    return int(pid or 0)


def _safe_read(obj):
    if obj is None:
        return None
    try:
        return obj.read()
    except Exception:
        return None


def _safe_typetree(obj):
    if obj is None or not hasattr(obj, "read_typetree"):
        return None
    try:
        tt = obj.read_typetree()
        return tt if isinstance(tt, dict) else None
    except Exception:
        return None


def _shader_name(sh_data, sh_tt=None) -> str:
    if sh_data is not None:
        pf = getattr(sh_data, "m_ParsedForm", None)
        if pf is not None:
            name = getattr(pf, "m_Name", None)
            if name:
                return str(name)
        name = getattr(sh_data, "m_Name", None)
        if name:
            return str(name)
    if isinstance(sh_tt, dict):
        pf = sh_tt.get("m_ParsedForm")
        if isinstance(pf, dict) and pf.get("m_Name"):
            return str(pf["m_Name"])
        if sh_tt.get("m_Name"):
            return str(sh_tt["m_Name"])
    return ""


def _tex_format_int(fmt) -> int:
    if isinstance(fmt, bool):
        return -1
    if isinstance(fmt, int):
        return fmt
    if hasattr(fmt, "value"):
        try:
            return int(fmt.value)
        except Exception:
            pass
    name = getattr(fmt, "name", str(fmt))
    if name == "ETC_RGB4":
        return 34
    if name == "ETC2_RGBA8":
        return 47
    try:
        return int(name)
    except Exception:
        return -1


def _extract_colors(mat_data, mat_tt) -> dict[str, tuple[float, float, float, float]]:
    colors: dict[str, tuple[float, float, float, float]] = {}

    def _rgba(v) -> tuple[float, float, float, float] | None:
        if isinstance(v, dict):
            if all(k in v for k in ("r", "g", "b", "a")):
                return (float(v["r"]), float(v["g"]), float(v["b"]), float(v["a"]))
            return None
        if all(hasattr(v, k) for k in ("r", "g", "b", "a")):
            return (float(v.r), float(v.g), float(v.b), float(v.a))
        return None

    def _ingest(entries):
        if isinstance(entries, dict):
            for k, v in entries.items():
                col = _rgba(v)
                if col is not None:
                    colors[str(k)] = col
        elif isinstance(entries, (list, tuple)):
            for item in entries:
                if isinstance(item, (list, tuple)) and len(item) == 2:
                    k, v = item
                    kname = getattr(k, "name", k)
                    col = _rgba(v)
                    if col is not None:
                        colors[str(kname)] = col
                elif isinstance(item, dict) and "first" in item and "second" in item:
                    first = item["first"]
                    kname = first.get("name", first) if isinstance(first, dict) else first
                    col = _rgba(item["second"])
                    if col is not None:
                        colors[str(kname)] = col

    if isinstance(mat_tt, dict):
        sp = mat_tt.get("m_SavedProperties")
        if isinstance(sp, dict):
            _ingest(sp.get("m_Colors"))
    if mat_data is not None:
        sp = getattr(mat_data, "m_SavedProperties", None)
        if sp is not None:
            _ingest(getattr(sp, "m_Colors", None))
    return colors


def _extract_container_roots(env, obj_by_id: dict[int, object]) -> dict[str, int]:
    """Map prefab name -> root GameObject path_id from bundle container or root Transforms."""
    prefabs: dict[str, int] = {}

    def _register(asset_path: str, pptr) -> None:
        pid = _pptr_path_id(pptr)
        if pid == 0 or pid not in obj_by_id:
            return
        obj = obj_by_id[pid]
        if getattr(getattr(obj, "type", None), "name", "") != "GameObject":
            return
        stem = Path(str(asset_path)).stem
        if stem:
            prefabs[stem] = pid
        go_data = _safe_read(obj)
        go_name = getattr(go_data, "m_Name", None)
        if go_name:
            prefabs.setdefault(str(go_name), pid)

    container = getattr(env, "container", None)
    if isinstance(container, dict):
        for apath, pptr in container.items():
            _register(apath, pptr)
    elif container:
        try:
            for apath, pptr in container:
                _register(apath, pptr)
        except Exception:
            pass

    for obj in getattr(env, "objects", ()):
        if getattr(getattr(obj, "type", None), "name", "") != "AssetBundle":
            continue
        ab = _safe_read(obj)
        mc = getattr(ab, "m_Container", None) if ab is not None else None
        if isinstance(mc, dict):
            for apath, entry in mc.items():
                asset_pptr = entry.get("asset") if isinstance(entry, dict) else getattr(entry, "asset", None)
                _register(apath, asset_pptr)
        elif mc:
            for item in mc:
                if isinstance(item, (list, tuple)) and len(item) == 2:
                    apath, entry = item
                    asset_pptr = entry.get("asset") if isinstance(entry, dict) else getattr(entry, "asset", None)
                    _register(apath, asset_pptr)

    if not prefabs:
        for obj in getattr(env, "objects", ()):
            if getattr(getattr(obj, "type", None), "name", "") != "Transform":
                continue
            tr_data = _safe_read(obj)
            tr_tt = _safe_typetree(obj)
            father_pid = _pptr_path_id(
                getattr(tr_data, "m_Father", None) if tr_data is not None else None
            )
            if father_pid == 0 and tr_tt:
                father_pid = _pptr_path_id(tr_tt.get("m_Father"))
            if father_pid != 0:
                continue
            go_pid = _pptr_path_id(
                getattr(tr_data, "m_GameObject", None) if tr_data is not None else None
            )
            if go_pid == 0 and tr_tt:
                go_pid = _pptr_path_id(tr_tt.get("m_GameObject"))
            go_obj = obj_by_id.get(go_pid)
            go_data = _safe_read(go_obj)
            go_name = getattr(go_data, "m_Name", None)
            if go_name:
                prefabs[str(go_name)] = go_pid
    return prefabs


def _collect_hierarchy(env, obj_by_id: dict[int, object], prefabs: dict[str, int]) -> dict:
    """Index Transform/GameObject/Component links so each PS/MonoBehaviour/Material maps to prefabs."""
    tr_by_go: dict[int, int] = {}
    tr_children: dict[int, list[int]] = {}
    tr_father: dict[int, int] = {}
    tr_go: dict[int, int] = {}
    go_comps: dict[int, list[int]] = {}

    for obj in getattr(env, "objects", ()):
        tname = getattr(getattr(obj, "type", None), "name", "")
        if tname == "GameObject":
            go_data = _safe_read(obj)
            go_tt = _safe_typetree(obj)
            comps = getattr(go_data, "m_Component", None) if go_data is not None else None
            if comps is None and go_tt:
                comps = go_tt.get("m_Component")
            cids: list[int] = []
            for c in comps or ():
                if isinstance(c, dict):
                    comp = c.get("component")
                    if comp is None and len(c) == 1:
                        comp = next(iter(c.values()))
                    cid = _pptr_path_id(comp)
                elif isinstance(c, (list, tuple)) and len(c) >= 2:
                    cid = _pptr_path_id(c[1])
                else:
                    cid = _pptr_path_id(getattr(c, "component", c))
                if cid:
                    cids.append(cid)
            go_comps[obj.path_id] = cids
        elif tname == "Transform":
            tr_data = _safe_read(obj)
            tr_tt = _safe_typetree(obj)
            go_pid = _pptr_path_id(getattr(tr_data, "m_GameObject", None) if tr_data is not None else None)
            if go_pid == 0 and tr_tt:
                go_pid = _pptr_path_id(tr_tt.get("m_GameObject"))
            if go_pid:
                tr_by_go[go_pid] = obj.path_id
                tr_go[obj.path_id] = go_pid
            father_pid = _pptr_path_id(getattr(tr_data, "m_Father", None) if tr_data is not None else None)
            if father_pid == 0 and tr_tt:
                father_pid = _pptr_path_id(tr_tt.get("m_Father"))
            tr_father[obj.path_id] = father_pid
            ch_list = getattr(tr_data, "m_Children", None) if tr_data is not None else None
            if ch_list is None and tr_tt:
                ch_list = tr_tt.get("m_Children")
            tr_children[obj.path_id] = [
                _pptr_path_id(ch) for ch in (ch_list or ()) if _pptr_path_id(ch) != 0
            ]

    go_to_prefabs: dict[int, set[str]] = {}
    root_go_to_prefabs: dict[int, set[str]] = {}
    prefab_gos: dict[str, set[int]] = {}
    for pname, root_go_id in prefabs.items():
        root_go_to_prefabs.setdefault(root_go_id, set()).add(pname)
        visited_go: set[int] = set()
        stack = [root_go_id]
        while stack:
            gid = stack.pop()
            if gid in visited_go:
                continue
            visited_go.add(gid)
            go_to_prefabs.setdefault(gid, set()).add(pname)
            tr_id = tr_by_go.get(gid)
            if tr_id is not None:
                for ch_tr in tr_children.get(tr_id, ()):
                    ch_go = tr_go.get(ch_tr)
                    if ch_go is not None and ch_go not in visited_go:
                        stack.append(ch_go)
        prefab_gos[pname] = visited_go

    return {
        "go_comps": go_comps,
        "go_to_prefabs": go_to_prefabs,
        "root_go_to_prefabs": root_go_to_prefabs,
        "prefab_gos": prefab_gos,
        "tr_by_go": tr_by_go,
        "tr_father": tr_father,
        "tr_go": tr_go,
    }


def load_ability_tbl_effects(ability_tbl_path: str | Path) -> list[dict[str, str]]:
    """Parse ability_tbl.xml rows and return effect_action/effect_projectile/effect_hit tuples."""
    tree = ET.parse(str(ability_tbl_path))
    root = tree.getroot()
    rows: list[dict[str, str]] = []
    for elem in root.findall(".//data"):
        rows.append(
            {
                "id": (elem.attrib.get("id") or "").strip(),
                "effect_action": (elem.attrib.get("effect_action") or "").strip(),
                "effect_projectile": (elem.attrib.get("effect_projectile") or "").strip(),
                "effect_hit": (elem.attrib.get("effect_hit") or "").strip(),
            }
        )
    return rows


def validate_effects_env(
    env,
    *,
    ability_tbl: str | Path | None = None,
    allow_4x4_explosion: set[str] | list[str] | tuple[str, ...] | None = None,
    max_tex_size: int = MAX_TEX_SIZE,
    max_particles: int = MAX_PARTICLES,
) -> tuple[bool, list[tuple[bool, str, str]]]:
    """Run all R2 validations on a loaded UnityPy environment.

    Returns ``(ok, results)`` where each result entry is ``(passed, label, detail)``.
    """
    results: list[tuple[bool, str, str]] = []

    def check(cond: bool, label: str, detail: str = "") -> None:
        results.append((bool(cond), label, detail))

    objs = list(getattr(env, "objects", ()))
    obj_by_id: dict[int, object] = {}
    for o in objs:
        pid = getattr(o, "path_id", 0)
        if pid != 0:
            obj_by_id[pid] = o

    prefabs = _extract_container_roots(env, obj_by_id)
    hier = _collect_hierarchy(env, obj_by_id, prefabs)

    # Categorize objects
    materials: list[object] = []
    textures: list[object] = []
    particle_systems: list[object] = []
    renderers: list[object] = []
    monos: list[object] = []
    monoscripts: dict[int, str] = {}
    stray_objs: list[tuple[str, str]] = []

    for o in objs:
        tname = getattr(getattr(o, "type", None), "name", "")
        if tname == "Material":
            materials.append(o)
        elif tname == "Texture2D":
            textures.append(o)
        elif tname == "ParticleSystem":
            particle_systems.append(o)
        elif tname.endswith("Renderer"):
            renderers.append(o)
        elif tname == "MonoBehaviour":
            monos.append(o)
        elif tname == "MonoScript":
            ms_data = _safe_read(o)
            ms_tt = _safe_typetree(o)
            cname = (
                getattr(ms_data, "m_ClassName", None)
                or (ms_tt.get("m_ClassName") if ms_tt else None)
                or getattr(ms_data, "m_Name", None)
                or (ms_tt.get("m_Name") if ms_tt else None)
                or ""
            )
            monoscripts[o.path_id] = str(cname)
        elif tname in STRAY_CLASSES:
            d = _safe_read(o)
            stray_objs.append((tname, str(getattr(d, "m_Name", o.path_id))))

    # 1. Stray Animator / Avatar / AnimatorController / AnimationClip / Light
    check(
        len(stray_objs) == 0,
        "zero stray Animator/Avatar/AnimatorController/AnimationClip/Light",
        "" if not stray_objs else f"found={stray_objs[:8]}",
    )

    # 2. MonoScript references on all MonoBehaviours + map prefab weapon scripts
    missing_ms: list[str] = []
    prefab_weapon_scripts: dict[str, list[str]] = {}
    for mb in monos:
        mb_data = _safe_read(mb)
        mb_tt = _safe_typetree(mb)
        ms_pptr = getattr(mb_data, "m_Script", None) if mb_data is not None else None
        ms_pid = _pptr_path_id(ms_pptr)
        if ms_pid == 0 and mb_tt:
            ms_pid = _pptr_path_id(mb_tt.get("m_Script"))

        cname = monoscripts.get(ms_pid, "")
        if not cname and ms_pptr is not None and hasattr(ms_pptr, "read"):
            ms_read = _safe_read(ms_pptr)
            if ms_read is not None:
                cname = str(getattr(ms_read, "m_ClassName", None) or getattr(ms_read, "m_Name", "") or "")
        if ms_pid == 0 or not cname:
            missing_ms.append(f"mb@{mb.path_id}->script={ms_pid}")
            continue

        go_pid = _pptr_path_id(getattr(mb_data, "m_GameObject", None) if mb_data is not None else None)
        if go_pid == 0 and mb_tt:
            go_pid = _pptr_path_id(mb_tt.get("m_GameObject"))
        for pname in hier["root_go_to_prefabs"].get(go_pid, ()):
            if cname.startswith("CEBattleWeapon"):
                prefab_weapon_scripts.setdefault(pname, []).append(cname)

    check(
        len(missing_ms) == 0,
        "zero missing MonoScripts",
        "" if not missing_ms else ", ".join(missing_ms[:8]),
    )

    # 3. Renderer material references + PS <-> Material <-> 4x4 UV pairing
    null_mat_errs: list[str] = []
    ps_by_go: dict[int, tuple[object, dict | None]] = {}
    for ps in particle_systems:
        ps_data = _safe_read(ps)
        ps_tt = _safe_typetree(ps)
        go_pid = _pptr_path_id(getattr(ps_data, "m_GameObject", None) if ps_data is not None else None)
        if go_pid == 0 and ps_tt:
            go_pid = _pptr_path_id(ps_tt.get("m_GameObject"))
        if go_pid:
            ps_by_go[go_pid] = (ps_data, ps_tt)

    mat_users: dict[int, list[tuple[str, bool]]] = {}  # mat_pid -> [(prefab_name, ps_is_4x4)]
    mat_renderer_types: dict[int, set[str]] = {}
    for rend in renderers:
        r_data = _safe_read(rend)
        r_tt = _safe_typetree(rend)
        r_type = getattr(getattr(rend, "type", None), "name", "Renderer")
        go_pid = _pptr_path_id(getattr(r_data, "m_GameObject", None) if r_data is not None else None)
        if go_pid == 0 and r_tt:
            go_pid = _pptr_path_id(r_tt.get("m_GameObject"))
        pnames = sorted(hier["go_to_prefabs"].get(go_pid, ())) or ["<unparented>"]

        mats_list = getattr(r_data, "m_Materials", None) if r_data is not None else None
        if mats_list is None and r_tt:
            mats_list = r_tt.get("m_Materials")
        if not mats_list:
            null_mat_errs.append(f"{r_type}@{rend.path_id}({pnames[0]}):empty")
            continue

        ps_is_4x4 = False
        if r_type == "ParticleSystemRenderer" and go_pid in ps_by_go:
            _, ps_tt = ps_by_go[go_pid]
            if isinstance(ps_tt, dict):
                uv = ps_tt.get("UVModule")
                if isinstance(uv, dict):
                    ps_is_4x4 = bool(uv.get("enabled", False)) and int(uv.get("tilesX", 1)) == 4 and int(uv.get("tilesY", 1)) == 4

        for idx, mref in enumerate(mats_list):
            mpid = _pptr_path_id(mref)
            if mpid == 0:
                null_mat_errs.append(f"{r_type}@{rend.path_id}({pnames[0]})[{idx}]=0")
                continue
            mobj = obj_by_id.get(mpid)
            if mobj is None and hasattr(mref, "read"):
                mobj = _safe_read(mref)
            if mobj is None:
                null_mat_errs.append(f"{r_type}@{rend.path_id}({pnames[0]})[{idx}]=missing({mpid})")
                continue
            mat_renderer_types.setdefault(mpid, set()).add(r_type)
            for pname in pnames:
                mat_users.setdefault(mpid, []).append((pname, ps_is_4x4))

    check(
        len(null_mat_errs) == 0,
        "zero null/missing renderer materials",
        "" if not null_mat_errs else ", ".join(null_mat_errs[:8]),
    )

    # 4. Strict Builtin Shader Allowlist & Stale Mobile/Particles/* Check
    allowed_4x4_set = set(DEFAULT_4X4_EXPLOSION_PREFABS) | {str(x) for x in (allow_4x4_explosion or ())}
    shader_errs: list[str] = []
    stale_tint_errs: list[str] = []

    for mobj in materials:
        m_data = _safe_read(mobj)
        m_tt = _safe_typetree(mobj)
        m_name = str(
            (getattr(m_data, "m_Name", None) if m_data is not None else None)
            or (m_tt.get("m_Name") if m_tt else None)
            or f"mat@{mobj.path_id}"
        )
        sh_pptr = getattr(m_data, "m_Shader", None) if m_data is not None else None
        sh_pid = _pptr_path_id(sh_pptr)
        if sh_pid == 0 and m_tt:
            sh_pid = _pptr_path_id(m_tt.get("m_Shader"))

        if sh_pid == 0:
            shader_errs.append(f"{m_name}:<NULL>(0)")
            continue
        if sh_pid in DUMMY_SHADER_IDS:
            shader_errs.append(f"{m_name}:AssetRipperDummy({sh_pid})")
            continue

        sh_obj = obj_by_id.get(sh_pid)
        sh_data = _safe_read(sh_obj) if sh_obj is not None else _safe_read(sh_pptr)
        sh_tt = _safe_typetree(sh_obj) if sh_obj is not None else None
        sh_name = _shader_name(sh_data, sh_tt)

        if not sh_name:
            if sh_pid == PARTICLES_ADDITIVE:
                sh_name = "Particles/Additive"
            else:
                shader_errs.append(f"{m_name}:unresolved_shader({sh_pid})")
                continue

        rtypes = mat_renderer_types.get(mobj.path_id, set())
        if sh_name in MESH_ALLOWED_SHADERS:
            if rtypes != {"MeshRenderer"}:
                shader_errs.append(f"{m_name}:{sh_name}_on_non_MeshRenderer({sorted(rtypes)})")
                continue
        elif sh_name not in ALLOWED_SHADERS:
            shader_errs.append(f"{m_name}:{sh_name}({sh_pid})")
            continue

        if sh_name == "Particles/Additive" and sh_pid != PARTICLES_ADDITIVE:
            shader_errs.append(f"{m_name}:non_builtin_Particles/Additive({sh_pid})")
            continue

        if sh_name == SOFT_SHADER:
            users = mat_users.get(mobj.path_id, [])
            prefabs_allowed = bool(users) and all(pname in allowed_4x4_set for pname, _ in users)
            all_4x4_uv = bool(users) and all(is_4x4 for _, is_4x4 in users)
            if not (prefabs_allowed and all_4x4_uv):
                shader_errs.append(
                    f"{m_name}:Additive(Soft) outside allowlisted 4x4 explosion (users={users})"
                )

        # Stale Mobile/Particles/* tint/property leftovers
        if sh_name in ALLOWED_SHADERS:
            colors = _extract_colors(m_data, m_tt)
            if "_Color" in colors:
                r, g, b, a = colors["_Color"]
                is_white = all(abs(c - 1.0) <= 1e-3 for c in (r, g, b, a))
                if not is_white or "_TintColor" not in colors:
                    stale_tint_errs.append(f"{m_name}:_Color={colors['_Color']}")
        keywords = getattr(m_data, "m_ShaderKeywords", None) if m_data is not None else None
        if isinstance(keywords, (list, tuple)) and any("MOBILE" in str(k).upper() for k in keywords):
            stale_tint_errs.append(f"{m_name}:keywords={keywords}")

    check(
        len(shader_errs) == 0,
        "strict builtin shader allowlist",
        "" if not shader_errs else ", ".join(shader_errs[:8]),
    )
    check(
        len(stale_tint_errs) == 0,
        "zero stale Mobile/Particles/* tints",
        "" if not stale_tint_errs else ", ".join(stale_tint_errs[:8]),
    )

    # 5. Android Texture Format & Size
    tex_errs: list[str] = []
    for tobj in textures:
        t_data = _safe_read(tobj)
        t_tt = _safe_typetree(tobj)
        tname = str(
            (getattr(t_data, "m_Name", None) if t_data is not None else None)
            or (t_tt.get("m_Name") if t_tt else None)
            or f"tex@{tobj.path_id}"
        )
        w = int(
            (getattr(t_data, "m_Width", 0) if t_data is not None else 0)
            or (t_tt.get("m_Width", 0) if t_tt else 0)
        )
        h = int(
            (getattr(t_data, "m_Height", 0) if t_data is not None else 0)
            or (t_tt.get("m_Height", 0) if t_tt else 0)
        )
        fmt_raw = getattr(t_data, "m_TextureFormat", None) if t_data is not None else None
        if fmt_raw is None and t_tt:
            fmt_raw = t_tt.get("m_TextureFormat")
        fmt = _tex_format_int(fmt_raw)
        if fmt not in ANDROID_TEX_FORMATS:
            tex_errs.append(f"{tname}:fmt={fmt_raw}")
        if w <= 0 or h <= 0 or max(w, h) > max_tex_size:
            tex_errs.append(f"{tname}:size={w}x{h}")

    check(
        len(tex_errs) == 0,
        f"textures ETC_RGB4/ETC2_RGBA8 and <= {max_tex_size}px",
        "" if not tex_errs else ", ".join(tex_errs[:8]),
    )

    # 6. ParticleSystem Bounds & Inactive GameObject (including ancestors) Check
    def _is_go_active(gid: int) -> bool:
        gobj = obj_by_id.get(gid)
        if gobj is None:
            return False
        gdata = _safe_read(gobj)
        gtt = _safe_typetree(gobj)
        if gdata is not None and hasattr(gdata, "m_IsActive"):
            return bool(gdata.m_IsActive)
        if isinstance(gtt, dict) and "m_IsActive" in gtt:
            return bool(gtt["m_IsActive"])
        return True

    ps_errs: list[str] = []
    for ps in particle_systems:
        ps_data = _safe_read(ps)
        ps_tt = _safe_typetree(ps) or {}
        go_pid = _pptr_path_id(getattr(ps_data, "m_GameObject", None) if ps_data is not None else None)
        if go_pid == 0:
            go_pid = _pptr_path_id(ps_tt.get("m_GameObject"))
        go_obj = obj_by_id.get(go_pid)
        go_data = _safe_read(go_obj) if go_obj is not None else None
        go_tt = _safe_typetree(go_obj) if go_obj is not None else None
        go_name = str(
            (getattr(go_data, "m_Name", None) if go_data is not None else None)
            or (go_tt.get("m_Name") if go_tt else None)
            or f"ps@{ps.path_id}"
        )

        # Active in hierarchy check (PS GameObject + every ancestor Transform -> GameObject)
        if not go_pid:
            ps_errs.append(f"{go_name}:missing_GameObject")
        cur_go = go_pid
        visited_anc: set[int] = set()
        while cur_go and cur_go not in visited_anc:
            visited_anc.add(cur_go)
            if not _is_go_active(cur_go):
                if cur_go == go_pid:
                    ps_errs.append(f"{go_name}:inactive(m_IsActive=False)")
                else:
                    anc_data = _safe_read(obj_by_id.get(cur_go))
                    anc_name = getattr(anc_data, "m_Name", cur_go) if anc_data is not None else cur_go
                    ps_errs.append(f"{go_name}:inactive_ancestor({anc_name})")
                break
            cur_tr = hier["tr_by_go"].get(cur_go)
            if cur_tr is None:
                break
            father_tr = hier["tr_father"].get(cur_tr, 0)
            if father_tr == 0:
                break
            cur_go = hier["tr_go"].get(father_tr, 0)

        # maxNumParticles check
        init_mod = ps_tt.get("InitialModule") if isinstance(ps_tt, dict) else None
        if isinstance(init_mod, dict) and "maxNumParticles" in init_mod:
            max_num = int(init_mod["maxNumParticles"])
            if max_num > max_particles or max_num < 0:
                ps_errs.append(f"{go_name}:maxNumParticles={max_num}>{max_particles}")
        elif ps_data is not None and hasattr(ps_data, "maxParticles"):
            max_num = int(ps_data.maxParticles)
            if max_num > max_particles or max_num < 0:
                ps_errs.append(f"{go_name}:maxParticles={max_num}>{max_particles}")

        # lengthInSec / duration check
        dur = ps_tt.get("lengthInSec")
        if dur is None and ps_data is not None:
            dur = getattr(ps_data, "lengthInSec", getattr(ps_data, "duration", None))
        if dur is not None:
            try:
                dur_f = float(dur)
                if not math.isfinite(dur_f) or dur_f <= 0.0:
                    ps_errs.append(f"{go_name}:lengthInSec={dur}")
            except (TypeError, ValueError):
                ps_errs.append(f"{go_name}:lengthInSec={dur}")

    check(
        len(ps_errs) == 0,
        f"ParticleSystem maxNumParticles<={max_particles}, finite duration, active GO",
        "" if not ps_errs else ", ".join(ps_errs[:8]),
    )

    # 7. ability_tbl.xml resolution & CEBattleWeapon* on effect_projectile
    if ability_tbl is not None:
        tbl_path = Path(ability_tbl)
        if not tbl_path.is_file():
            check(False, "ability_tbl.xml exists", str(tbl_path))
        else:
            rows = load_ability_tbl_effects(tbl_path)
            unresolved: list[str] = []
            missing_weapon: list[str] = []
            for row in rows:
                rid = row["id"] or "?"
                for field in ("effect_action", "effect_projectile", "effect_hit"):
                    val = row[field]
                    if not val or val in OFFLINE_EFFECT_ALIASES:
                        continue
                    if val not in prefabs:
                        unresolved.append(f"row={rid}:{field}={val}")
                    elif field == "effect_projectile" and not prefab_weapon_scripts.get(val):
                        missing_weapon.append(f"row={rid}:{val}")
            check(
                len(unresolved) == 0,
                f"ability_tbl.xml resolution ({len(rows)} rows)",
                "" if not unresolved else ", ".join(unresolved[:8]),
            )
            check(
                len(missing_weapon) == 0,
                "effect_projectile prefabs carry CEBattleWeapon*",
                "" if not missing_weapon else ", ".join(missing_weapon[:8]),
            )

    ok = all(passed for passed, _, _ in results)
    return ok, results


def parse_args(argv: list[str] | None = None):
    ap = argparse.ArgumentParser(description="Validate a built Unity battle effects AssetBundle.")
    ap.add_argument("bundle_path", help="Path to built Unity effects AssetBundle")
    ap.add_argument("--ability-tbl", default=None, help="Path to ability_tbl.xml for effect reference validation")
    ap.add_argument(
        "--allow-4x4-explosion",
        nargs="*",
        default=[],
        help="Additional 4x4 sheet explosion prefab/material names allowed to use Particles/Additive (Soft)",
    )
    ap.add_argument("--max-tex-size", type=int, default=MAX_TEX_SIZE, help="Max allowed texture dimension (default 256)")
    ap.add_argument("--max-particles", type=int, default=MAX_PARTICLES, help="Max allowed maxNumParticles (default 256)")
    return ap.parse_args(argv)


def main(
    bundle_path: str,
    *,
    ability_tbl: str | None = None,
    allow_4x4_explosion: list[str] | None = None,
    max_tex_size: int = MAX_TEX_SIZE,
    max_particles: int = MAX_PARTICLES,
) -> int:
    if UnityPy is None:
        print("[FAIL] UnityPy not installed (required to inspect AssetBundle)")
        print("RESULT: FAIL")
        return 1
    if not os.path.exists(bundle_path):
        print(f"[FAIL] bundle not found: {bundle_path}")
        print("RESULT: FAIL")
        return 1

    env = UnityPy.load(bundle_path)
    ok, results = validate_effects_env(
        env,
        ability_tbl=ability_tbl,
        allow_4x4_explosion=allow_4x4_explosion,
        max_tex_size=max_tex_size,
        max_particles=max_particles,
    )
    for passed, label, detail in results:
        mark = "PASS" if passed else "FAIL"
        print(f"[{mark}] {label}" + (f" {detail}" if detail else ""))
    print("RESULT:", "PASS" if ok else "FAIL")
    return 0 if ok else 1


if __name__ == "__main__":
    ns = parse_args()
    sys.exit(
        main(
            ns.bundle_path,
            ability_tbl=ns.ability_tbl,
            allow_4x4_explosion=ns.allow_4x4_explosion,
            max_tex_size=ns.max_tex_size,
            max_particles=ns.max_particles,
        )
    )
