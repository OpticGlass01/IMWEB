"""Copy idle ParticleSystem subtrees from a mother Unity YAML prefab into a target suit prefab.

For example, mother 784 carries 6 persistent idle ParticleSystems anchored on
`` Xtra_L_004``, `` Xtra_R_004``, `` Xtra_L_001``, `` Xtra_R_001``, and
``Bip001 R Hand`` (2 layers). Newly rigged suits targeting mother 784 inherit
those 6 PS subtrees via this module without fileID collisions, with R2 guards:
  1. Validate and stage external .mat, .png, and Mesh GUID dependencies.
  2. Enforce builtin Unity 5.3 Particles/Additive shader on particle materials.
  3. Clamp maxNumParticles <= 32 on every inherited ParticleSystem.
  4. Normalize scalingMode to 1 (Local) on every inherited ParticleSystem.
"""
from __future__ import annotations

import argparse
import json
import os
import re
import shutil
import sys
from pathlib import Path

_PIPE_DIR = Path(__file__).resolve().parent
_MECHA_DIR = _PIPE_DIR.parent.parent
if str(_MECHA_DIR) not in sys.path:
    sys.path.insert(0, str(_MECHA_DIR))

try:
    from stage_suits_from_export import mat_to_53 as _export_mat_to_53
    from stage_suits_from_export import meta_index as _export_meta_index
except ImportError:
    _export_mat_to_53 = None
    _export_meta_index = None

_DOC_HDR_RE = re.compile(r"^--- !u!(\d+) &(-?\d+)([^\n]*\n)", re.M)
_NAME_RE = re.compile(r"^  m_Name:\s*'?([^\r\n']*)'?\r?$", re.M)
_GO_REF_RE = re.compile(r"m_GameObject:\s*\{fileID:\s*(-?\d+)\}")
_FATHER_RE = re.compile(r"m_Father:\s*\{fileID:\s*(-?\d+)\}")
_FID_REF_RE = re.compile(r"\{fileID:\s*(-?\d+)\s*\}")
_GUID_RE = re.compile(r"guid:\s*([0-9a-fA-F]{32})")
_SHADER_LINE_RE = re.compile(
    r"^([ \t]*m_Shader:\s*)\{([^}]*)\}([ \t]*\r?)$",
    re.M,
)
_FILEID_IN_BRACES_RE = re.compile(r"fileID:\s*(-?\d+)")
_SHADER_NAME_RE = re.compile(r'^\s*Shader\s+"([^"]+)"', re.M)
_SCALING_MODE_RE = re.compile(r"^([ \t]*scalingMode:[ \t]*)(-?\d+)([ \t]*\r?)$", re.M)
_MAX_PARTICLES_RE = re.compile(r"^([ \t]*maxNumParticles:[ \t]*)(-?\d+)([ \t]*\r?)$", re.M)
_INIT_MOD_RE = re.compile(r"^([ \t]*InitialModule:[ \t]*\r?\n)", re.M)

BUILTIN_PARTICLES_ADDITIVE_REF = "{fileID: 200, guid: 0000000000000000f000000000000000, type: 0}"
NON_PARTICLE_BUILTIN_SHADER_FIDS = {0, 45, 46}  # null, Standard (Specular), Standard
DEFAULT_MAX_PARTICLES = 32
LOCAL_SCALING_MODE = 1
_STAGE_SUBDIR = {
    ".mat": "Material",
    ".png": "Texture2D",
    ".tga": "Texture2D",
    ".jpg": "Texture2D",
    ".jpeg": "Texture2D",
    ".psd": "Texture2D",
    ".fbx": "Mesh",
    ".obj": "Mesh",
    ".dae": "Mesh",
    ".mesh": "Mesh",
    ".asset": "Asset",
    ".anim": "AnimationClip",
}
_TEX_FOLLOW_EXT = {".prefab", ".mat", ".asset"}


def _meta_index(root: str | Path) -> dict[str, str]:
    if _export_meta_index is not None:
        return {k.lower(): v for k, v in _export_meta_index(str(root)).items()}
    idx: dict[str, str] = {}
    for d, _, fs in os.walk(str(root)):
        for f in fs:
            if not f.endswith(".meta"):
                continue
            p = os.path.join(d, f)
            with open(p, encoding="utf-8", errors="replace") as fh:
                for line in fh:
                    if line.startswith("guid:"):
                        idx[line.split()[1].strip().lower()] = os.path.normpath(p[:-5])
                        break
    return idx


def _mat_to_53_safe(text: str) -> str:
    """Convert modern list-style material property maps to Unity 5.3 data: form safely."""
    lines = text.splitlines()
    has_list_maps = any(
        re.match(r"^    - ", ln) is not None for ln in lines
    )
    if not has_list_maps:
        return text
    if _export_mat_to_53 is not None:
        return _export_mat_to_53(text)
    map_keys = ("    m_TexEnvs:", "    m_Floats:", "    m_Colors:")
    out: list[str] = []
    inside = False
    for line in text.split("\n"):
        if line in map_keys or line.rstrip() in map_keys:
            inside = True
            out.append(line)
            continue
        if inside:
            if line.startswith("    - "):
                out.append("      data:")
                out.append("        " + line[6:])
                continue
            if line.startswith("      "):
                out.append("  " + line)
                continue
            inside = False
        out.append(line)
    return "\n".join(out)


def _enforce_particles_additive_material(
    mat_text: str,
    mat_path: str,
    exp_idx: dict[str, str],
) -> str:
    """Validate particle shader and rewrite m_Shader to Unity 5.3 builtin Particles/Additive."""
    m = _SHADER_LINE_RE.search(mat_text)
    if not m:
        raise ValueError(f"Particle material missing m_Shader: {mat_path}")
    inner = m.group(2)
    fid_m = _FILEID_IN_BRACES_RE.search(inner)
    fid = int(fid_m.group(1)) if fid_m else 0
    if fid == 0:
        raise ValueError(f"Particle material has null m_Shader (fileID: 0): {mat_path}")

    guid_m = _GUID_RE.search(inner)
    if guid_m:
        sguid = guid_m.group(1).lower()
        if sguid.startswith("0000000000000000"):
            if fid in NON_PARTICLE_BUILTIN_SHADER_FIDS:
                raise ValueError(
                    f"Particle material uses non-particle builtin shader (fileID: {fid}): {mat_path}"
                )
        else:
            shader_file = exp_idx.get(sguid)
            if shader_file and os.path.isfile(shader_file):
                stxt = Path(shader_file).read_text(encoding="utf-8", errors="replace")
                sn_m = _SHADER_NAME_RE.search(stxt)
                if sn_m and "particle" not in sn_m.group(1).lower():
                    raise ValueError(
                        f"Particle material uses non-particle shader '{sn_m.group(1)}': {mat_path}"
                    )

    rewritten = _SHADER_LINE_RE.sub(
        lambda match: f"{match.group(1)}{BUILTIN_PARTICLES_ADDITIVE_REF}{match.group(3)}",
        mat_text,
        count=1,
    )
    return _mat_to_53_safe(rewritten)


def _normalize_ps_body(
    body: str,
    *,
    max_particles: int = DEFAULT_MAX_PARTICLES,
    scaling_mode: int = LOCAL_SCALING_MODE,
) -> str:
    """Enforce scalingMode == 1 (Local) and maxNumParticles <= max_particles on a !u!198 block."""
    newline = "\r\n" if "\r\n" in body else "\n"

    # 1. scalingMode: 1 (Local)
    if _SCALING_MODE_RE.search(body):
        body = _SCALING_MODE_RE.sub(
            lambda m: f"{m.group(1)}{scaling_mode}{m.group(3)}",
            body,
            count=1,
        )
    else:
        hdr_m = re.match(r"^(ParticleSystem:[ \t]*\r?\n)", body)
        if hdr_m:
            pos = hdr_m.end()
            body = body[:pos] + f"  scalingMode: {scaling_mode}{newline}" + body[pos:]
        else:
            if not body.endswith(("\n", "\r")):
                body += newline
            body += f"  scalingMode: {scaling_mode}{newline}"

    # 2. maxNumParticles <= max_particles
    mp_m = _MAX_PARTICLES_RE.search(body)
    if mp_m:
        cur = int(mp_m.group(2))
        clamped = max_particles if (cur < 0 or cur > max_particles) else cur
        body = _MAX_PARTICLES_RE.sub(
            lambda m: f"{m.group(1)}{clamped}{m.group(3)}",
            body,
            count=1,
        )
    elif _INIT_MOD_RE.search(body):
        init_m = _INIT_MOD_RE.search(body)
        pos = init_m.end()
        body = body[:pos] + f"    maxNumParticles: {max_particles}{newline}" + body[pos:]
    else:
        if not body.endswith(("\n", "\r")):
            body += newline
        body += f"  InitialModule:{newline}    maxNumParticles: {max_particles}{newline}"

    return body


def _collect_non_builtin_guids(text: str, *, skip_shader_line: bool = False) -> set[str]:
    guids: set[str] = set()
    for line in text.splitlines():
        if skip_shader_line and line.lstrip().startswith("m_Shader:"):
            continue
        for g in _GUID_RE.findall(line):
            gl = g.lower()
            if not gl.startswith("0000000000000000"):
                guids.add(gl)
    return guids


def _validate_and_stage_guids(
    seed_guids: set[str],
    *,
    export_root: str | Path | None,
    stage_dir: str | Path | None,
    validate_external_guids: bool,
) -> tuple[set[str], list[str]]:
    """Resolve external .mat/.png/Mesh GUIDs transitively, validate shaders, and optionally stage."""
    if not seed_guids:
        return set(), []
    if export_root is None and stage_dir is None:
        return set(), []

    exp_idx: dict[str, str] = {}
    if export_root is not None:
        exp_idx.update(_meta_index(export_root))
    stage_idx: dict[str, str] = {}
    if stage_dir is not None and Path(stage_dir).exists():
        stage_idx = _meta_index(stage_dir)
        if export_root is None:
            exp_idx.update(stage_idx)

    todo = sorted(seed_guids)
    visited: set[str] = set()
    resolved: dict[str, str] = {}
    processed_mats: dict[str, str] = {}
    missing: set[str] = set()

    while todo:
        g = todo.pop()
        if g in visited:
            continue
        visited.add(g)
        src = exp_idx.get(g)
        if src is None or not os.path.isfile(src):
            missing.add(g)
            continue
        resolved[g] = src
        ext = Path(src).suffix.lower()
        if ext == ".mat":
            raw_mat = Path(src).read_text(encoding="utf-8", errors="replace")
            processed_mats[g] = _enforce_particles_additive_material(raw_mat, src, exp_idx)
            for dep in _collect_non_builtin_guids(raw_mat, skip_shader_line=True):
                if dep not in visited:
                    todo.append(dep)
        elif ext in _TEX_FOLLOW_EXT:
            raw_txt = Path(src).read_text(encoding="utf-8", errors="replace")
            for dep in _collect_non_builtin_guids(raw_txt, skip_shader_line=False):
                if dep not in visited:
                    todo.append(dep)

    if validate_external_guids and missing:
        raise FileNotFoundError(
            "Unresolved external asset GUID(s) in inherited ParticleSystem subtrees: "
            + ", ".join(sorted(missing))
        )

    staged_files: list[str] = []
    if stage_dir is not None:
        stage_root = Path(stage_dir)
        stage_root.mkdir(parents=True, exist_ok=True)
        for g in sorted(resolved):
            src = resolved[g]
            ext = Path(src).suffix.lower()
            subdir = _STAGE_SUBDIR.get(ext, "Other")
            dst_dir = stage_root / subdir
            dst_dir.mkdir(parents=True, exist_ok=True)
            if g in stage_idx and os.path.isfile(stage_idx[g]):
                dst = Path(stage_idx[g])
                if ext == ".mat" and g in processed_mats:
                    dst.write_text(processed_mats[g], encoding="utf-8", newline="\n")
                staged_files.append(str(dst))
                continue

            name = os.path.basename(src)
            dst = dst_dir / name
            stem, suf = os.path.splitext(name)
            idx_n = 1
            while dst.exists():
                dst = dst_dir / f"{stem}_{idx_n}{suf}"
                idx_n += 1

            if ext == ".mat" and g in processed_mats:
                dst.write_text(processed_mats[g], encoding="utf-8", newline="\n")
            else:
                shutil.copy2(src, dst)

            meta_src = src + ".meta"
            if os.path.isfile(meta_src):
                shutil.copy2(meta_src, str(dst) + ".meta")
            else:
                Path(str(dst) + ".meta").write_text(
                    f"fileFormatVersion: 2\nguid: {g}\n",
                    encoding="utf-8",
                )
            staged_files.append(str(dst))

    return set(resolved.keys()), staged_files


def _parse_yaml_docs(text: str) -> tuple[str, list[tuple[str, int, str, str]]]:
    matches = list(_DOC_HDR_RE.finditer(text))
    if not matches:
        return text, []
    preamble = text[: matches[0].start()]
    docs: list[tuple[str, int, str, str]] = []
    for idx, m in enumerate(matches):
        end = matches[idx + 1].start() if idx + 1 < len(matches) else len(text)
        cls_id = m.group(1)
        fid = int(m.group(2))
        hdr_tail = m.group(3)
        body = text[m.end() : end]
        docs.append((cls_id, fid, hdr_tail, body))
    return preamble, docs


def _index_prefab(docs: list[tuple[str, int, str, str]]) -> dict:
    doc_by_fid: dict[int, tuple[str, int, str, str]] = {fid: d for d in docs for fid in (d[1],)}
    go_names: dict[int, str] = {}
    tr_by_fid: dict[int, dict] = {}
    tr_by_go: dict[int, int] = {}
    comps_by_go: dict[int, list[int]] = {}
    children_of_tr: dict[int, list[int]] = {}

    for cls_id, fid, _, body in docs:
        if cls_id == "1":
            nm = _NAME_RE.search(body)
            go_names[fid] = nm.group(1) if nm else ""
        else:
            gm = _GO_REF_RE.search(body)
            if gm:
                gid = int(gm.group(1))
                comps_by_go.setdefault(gid, []).append(fid)
                if cls_id == "4":
                    fm = _FATHER_RE.search(body)
                    father = int(fm.group(1)) if fm else 0
                    tr_by_fid[fid] = {"go": gid, "father": father}
                    tr_by_go[gid] = fid
                    children_of_tr.setdefault(father, []).append(fid)

    return {
        "doc_by_fid": doc_by_fid,
        "go_names": go_names,
        "tr_by_fid": tr_by_fid,
        "tr_by_go": tr_by_go,
        "comps_by_go": comps_by_go,
        "children_of_tr": children_of_tr,
    }


def _collect_subtree_fids(tr_fid: int, m_idx: dict) -> set[int]:
    """Collect all Transform/GameObject/Component fileIDs under `tr_fid` recursively."""
    out: set[int] = set()
    stack = [tr_fid]
    while stack:
        cur_tr = stack.pop()
        if cur_tr not in m_idx["tr_by_fid"] or cur_tr in out:
            continue
        out.add(cur_tr)
        gid = m_idx["tr_by_fid"][cur_tr]["go"]
        out.add(gid)
        for cfid in m_idx["comps_by_go"].get(gid, ()):
            out.add(cfid)
        for ch_tr in m_idx["children_of_tr"].get(cur_tr, ()):
            stack.append(ch_tr)
    return out


def _append_child_to_transform(body: str, child_tr_fid: int) -> str:
    newline = "\r\n" if "\r\n" in body else "\n"
    if re.search(r"m_Children:\s*\[\]", body):
        return re.sub(
            r"m_Children:\s*\[\]",
            f"m_Children:{newline}  - {{fileID: {child_tr_fid}}}",
            body,
            count=1,
        )
    m = re.search(r"^([ \t]*m_Children:\r?\n)", body, re.M)
    if m:
        pos = m.end()
        return body[:pos] + f"  - {{fileID: {child_tr_fid}}}{newline}" + body[pos:]
    raise ValueError("Transform body has no m_Children field")


def inherit_idle_particle_systems(
    mother_prefab_path: str | Path,
    target_prefab_path: str | Path,
    out_prefab_path: str | Path,
    bone_map: dict[str, str] | None = None,
    export_root: str | Path | None = None,
    stage_dir: str | Path | None = None,
    validate_external_guids: bool = True,
    max_particles: int = DEFAULT_MAX_PARTICLES,
    scaling_mode: int = LOCAL_SCALING_MODE,
) -> dict:
    """Copy all ParticleSystem subtrees attached to matching bones from `mother` to `target`."""
    mother_txt = Path(mother_prefab_path).read_text(encoding="utf-8")
    target_txt = Path(target_prefab_path).read_text(encoding="utf-8")
    _, m_docs = _parse_yaml_docs(mother_txt)
    t_pre, t_docs = _parse_yaml_docs(target_txt)

    m_idx = _index_prefab(m_docs)
    t_idx = _index_prefab(t_docs)

    target_tr_by_name: dict[str, int] = {}
    for tr_fid, info in t_idx["tr_by_fid"].items():
        name = t_idx["go_names"].get(info["go"], "")
        if name:
            target_tr_by_name[name] = tr_fid
            target_tr_by_name.setdefault(name.lstrip(), tr_fid)

    # Identify every Transform in mother whose subtree contains >=1 ParticleSystem (!u!198)
    ps_tr_nodes: set[int] = set()
    for cls_id, fid, _, body in m_docs:
        if cls_id != "198":
            continue
        gm = _GO_REF_RE.search(body)
        if not gm:
            continue
        gid = int(gm.group(1))
        tr_fid = m_idx["tr_by_go"].get(gid)
        if tr_fid is not None:
            ps_tr_nodes.add(tr_fid)

    # Ascend from each PS Transform to find the highest PS-bearing node whose father is a mapped bone
    ps_roots: list[tuple[int, str, int]] = []
    seen_roots: set[int] = set()
    for tr_fid in sorted(ps_tr_nodes):
        cur = tr_fid
        while cur in m_idx["tr_by_fid"]:
            fa = m_idx["tr_by_fid"][cur]["father"]
            if fa in ps_tr_nodes:
                cur = fa
                continue
            break
        if cur in seen_roots:
            continue
        fa = m_idx["tr_by_fid"].get(cur, {}).get("father", 0)
        if fa not in m_idx["tr_by_fid"]:
            continue
        parent_name = m_idx["go_names"].get(m_idx["tr_by_fid"][fa]["go"], "")
        mapped_name = (bone_map or {}).get(parent_name, parent_name)
        tgt_parent_tr = target_tr_by_name.get(mapped_name) or target_tr_by_name.get(mapped_name.lstrip())
        if tgt_parent_tr is None:
            continue
        seen_roots.add(cur)
        ps_roots.append((cur, parent_name, tgt_parent_tr))

    used_target_fids = {d[1] for d in t_docs}
    next_fid = max(used_target_fids, default=100000) + 100000
    t_docs_mut = [[c, fid, ht, body] for (c, fid, ht, body) in t_docs]
    t_pos_by_fid = {fid: i for i, (_, fid, _, _) in enumerate(t_docs_mut)}

    new_docs_blocks: list[list] = []
    new_file_ids: list[int] = []
    parent_records: list[str] = []
    copied_ps_count = 0
    referenced_guids: set[str] = set()

    for root_tr, m_parent_name, tgt_parent_tr in ps_roots:
        sub_fids = sorted(_collect_subtree_fids(root_tr, m_idx))
        remap: dict[int, int] = {}
        for old_fid in sub_fids:
            while next_fid in used_target_fids:
                next_fid += 1
            remap[old_fid] = next_fid
            used_target_fids.add(next_fid)
            new_file_ids.append(next_fid)
            next_fid += 1

        new_root_tr = remap[root_tr]
        t_idx_p = t_pos_by_fid[tgt_parent_tr]
        t_docs_mut[t_idx_p][3] = _append_child_to_transform(t_docs_mut[t_idx_p][3], new_root_tr)
        parent_records.append(m_parent_name)

        for old_fid in sub_fids:
            cls_id, _, hdr_tail, body = m_idx["doc_by_fid"][old_fid]
            new_body = _FID_REF_RE.sub(
                lambda m: f"{{fileID: {remap[int(m.group(1))]}}}" if int(m.group(1)) in remap else m.group(0),
                body,
            )
            if old_fid == root_tr:
                new_body = _FATHER_RE.sub(f"m_Father: {{fileID: {tgt_parent_tr}}}", new_body, count=1)
            if cls_id == "198":
                copied_ps_count += 1
                new_body = _normalize_ps_body(
                    new_body,
                    max_particles=max_particles,
                    scaling_mode=scaling_mode,
                )
            referenced_guids |= _collect_non_builtin_guids(new_body)
            new_docs_blocks.append([cls_id, remap[old_fid], hdr_tail, new_body])

    validated_guids, staged_files = _validate_and_stage_guids(
        referenced_guids,
        export_root=export_root,
        stage_dir=stage_dir,
        validate_external_guids=validate_external_guids,
    )

    all_blocks = t_docs_mut + new_docs_blocks
    rendered = t_pre + "".join(f"--- !u!{c} &{fid}{ht}{body}" for c, fid, ht, body in all_blocks)
    out_p = Path(out_prefab_path)
    out_p.parent.mkdir(parents=True, exist_ok=True)
    out_p.write_text(rendered, encoding="utf-8", newline="")

    return {
        "copied_ps_count": copied_ps_count,
        "copied_subtrees": len(ps_roots),
        "parents": parent_records,
        "new_file_ids": new_file_ids,
        "collisions": 0,
        "out_prefab": str(out_p),
        "referenced_guids": sorted(referenced_guids),
        "validated_guids": sorted(validated_guids),
        "staged_files": staged_files,
        "max_particles_cap": max_particles,
        "scaling_mode": scaling_mode,
    }


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description="Inherit mother idle ParticleSystems into target suit prefab.")
    ap.add_argument("mother_prefab")
    ap.add_argument("target_prefab")
    ap.add_argument("out_prefab")
    ap.add_argument("--bone-map", default=None, help="Optional JSON file mapping mother bone -> target bone")
    ap.add_argument("--export-root", default=None, help="ExportedProject Assets root for GUID validation/staging")
    ap.add_argument("--stage-dir", default=None, help="Target Unity Assets directory to stage .mat/.png/Mesh dependencies")
    ap.add_argument("--max-particles", type=int, default=DEFAULT_MAX_PARTICLES, help="Clamp maxNumParticles (default 32)")
    ap.add_argument("--no-validate-guids", action="store_true", help="Do not fail on unresolved external GUIDs")
    args = ap.parse_args(argv)
    bmap = json.loads(Path(args.bone_map).read_text(encoding="utf-8")) if args.bone_map else None
    res = inherit_idle_particle_systems(
        args.mother_prefab,
        args.target_prefab,
        args.out_prefab,
        bone_map=bmap,
        export_root=args.export_root,
        stage_dir=args.stage_dir,
        validate_external_guids=not args.no_validate_guids,
        max_particles=args.max_particles,
    )
    print("INHERIT_PS", json.dumps(res))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
