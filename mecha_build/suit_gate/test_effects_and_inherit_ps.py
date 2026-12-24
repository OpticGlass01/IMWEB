"""Black-box acceptance tests for Phase 2 gate_effects_bundle.py and inherit_ps.py."""
from __future__ import annotations

import contextlib
import importlib
import inspect
import io
import os
import runpy
import sys
import tempfile
import types
import unittest
from pathlib import Path
from unittest import mock

GATE_DIR = Path(__file__).resolve().parent
MECHA_DIR = GATE_DIR.parent
TRIPO_PIPE_DIR = MECHA_DIR / "suits" / "tripo_pipe"

for _p in (str(GATE_DIR), str(MECHA_DIR), str(TRIPO_PIPE_DIR)):
    if _p not in sys.path:
        sys.path.insert(0, _p)

import inherit_ps

# Unity 5.3.3p3 Android builtin shader path_ids and dummy stub
PARTICLES_ADDITIVE_ID = -1790184940284703994
PARTICLES_ALPHA_BLENDED_ID = 10755  # synthetic builtin ID; name checked alongside ID
PARTICLES_ADDITIVE_SOFT_ID = 10756
MOBILE_PARTICLES_ADD_ID = 10757
PREMULTIPLY_ID = 10758
DUMMY_ADDITIVE_ID = 1528468072800309490

BUILTIN_SHADERS = {
    PARTICLES_ADDITIVE_ID: "Particles/Additive",
    PARTICLES_ALPHA_BLENDED_ID: "Particles/Alpha Blended",
    PARTICLES_ADDITIVE_SOFT_ID: "Particles/Additive (Soft)",
    MOBILE_PARTICLES_ADD_ID: "Mobile/Particles/Additive",
    PREMULTIPLY_ID: "Particles/Alpha Blended Premultiply",
    DUMMY_ADDITIVE_ID: "Particles/Additive",  # AssetRipper stub with fake name
}


def _make_fake_effects_bundle(
    *,
    prefabs=None,
    mat_shader_id=PARTICLES_ADDITIVE_ID,
    mat_shader_name=None,
    null_material=False,
    missing_monoscript=False,
    stray_classes=(),
    tex_format=34,
    tex_size=(128, 128),
    max_particles=64,
    inactive_ps=False,
    is_4x4_explosion=False,
    weapon_script_on_proj=True,
    stale_mobile_tint=False,
):
    ns = types.SimpleNamespace
    objs = []
    obj_by_id = {}

    class _Obj:
        def __init__(self, tname, data=None, typetree=None, path_id=0):
            self.type = ns(name=tname)
            self.path_id = path_id
            self._data = data or ns()
            self._tt = typetree or {}
            obj_by_id[path_id] = self

        def read(self):
            return self._data

        def read_typetree(self):
            return self._tt

    def _pptr(pid):
        def _read():
            if pid == 0 or pid not in obj_by_id:
                raise KeyError(f"missing pptr {pid}")
            return obj_by_id[pid].read()

        return ns(file_id=0, path_id=pid, m_PathID=pid, read=_read)

    next_id = 100

    def alloc_id():
        nonlocal next_id
        next_id += 1
        return next_id

    if prefabs is None:
        prefabs = [
            ("hand_attack", False),
            ("hp_script_healing_hit", False),
            ("missile_02", True),
        ]

    # Shader + Texture + Material + MonoScript
    sh_id = alloc_id()
    sh_name = mat_shader_name or BUILTIN_SHADERS.get(mat_shader_id, "Particles/Additive")
    if mat_shader_id != 0:
        sh_obj = _Obj(
            "Shader",
            ns(m_Name=sh_name, m_ParsedForm=ns(m_Name=sh_name)),
            {"m_Name": sh_name, "m_ParsedForm": {"m_Name": sh_name}},
            path_id=sh_id,
        )
        # Keep the requested builtin/dummy path_id on the shader object itself
        del obj_by_id[sh_id]
        sh_obj.path_id = mat_shader_id
        obj_by_id[mat_shader_id] = sh_obj

    tex_id = alloc_id()
    w, h = tex_size
    objs.append(
        _Obj(
            "Texture2D",
            ns(m_Name="fx_tex", m_Width=w, m_Height=h, m_TextureFormat=tex_format),
            {"m_Name": "fx_tex", "m_Width": w, "m_Height": h, "m_TextureFormat": tex_format},
            path_id=tex_id,
        )
    )

    mat_id = alloc_id()
    tex_envs = [(ns(name="_MainTex"), ns(m_Texture=_pptr(tex_id)))]
    colors = [(ns(name="_TintColor"), ns(r=0.5, g=0.5, b=0.5, a=0.5))]
    if stale_mobile_tint:
        colors.append((ns(name="_Color"), ns(r=1.0, g=0.0, b=0.0, a=1.0)))
    mat_tt = {
        "m_Name": "fx_mat",
        "m_Shader": {"m_FileID": 0, "m_PathID": mat_shader_id},
        "m_SavedProperties": {
            "m_TexEnvs": {"_MainTex": {"m_Texture": {"m_FileID": 0, "m_PathID": tex_id}}},
            "m_Colors": {"_TintColor": {"r": 0.5, "g": 0.5, "b": 0.5, "a": 0.5}},
        },
    }
    objs.append(
        _Obj(
            "Material",
            ns(
                m_Name="fx_mat",
                m_Shader=_pptr(mat_shader_id) if mat_shader_id != 0 else ns(file_id=0, path_id=0),
                m_SavedProperties=ns(m_TexEnvs=tex_envs, m_Colors=colors, m_Floats=[]),
            ),
            mat_tt,
            path_id=mat_id,
        )
    )
    if mat_shader_id != 0:
        objs.append(obj_by_id[mat_shader_id])

    weapon_ms_id = alloc_id()
    objs.append(
        _Obj(
            "MonoScript",
            ns(m_Name="CEBattleWeaponMissile", m_ClassName="CEBattleWeaponMissile"),
            {"m_Name": "CEBattleWeaponMissile", "m_ClassName": "CEBattleWeaponMissile"},
            path_id=weapon_ms_id,
        )
    )

    container = {}
    ab_container = []

    for pname, is_proj in prefabs:
        root_go_id = alloc_id()
        root_tr_id = alloc_id()
        ps_go_id = alloc_id()
        ps_tr_id = alloc_id()
        ps_id = alloc_id()
        psr_id = alloc_id()

        root_comps = [{"component": {"m_FileID": 0, "m_PathID": root_tr_id}}]
        if is_proj and weapon_script_on_proj:
            mb_id = alloc_id()
            ms_ref = 0 if missing_monoscript else weapon_ms_id
            objs.append(
                _Obj(
                    "MonoBehaviour",
                    ns(m_GameObject=_pptr(root_go_id), m_Script=_pptr(ms_ref)),
                    {
                        "m_GameObject": {"m_FileID": 0, "m_PathID": root_go_id},
                        "m_Script": {"m_FileID": 0, "m_PathID": ms_ref},
                    },
                    path_id=mb_id,
                )
            )
            root_comps.append({"component": {"m_FileID": 0, "m_PathID": mb_id}})

        objs.append(
            _Obj(
                "GameObject",
                ns(m_Name=pname, m_IsActive=True, m_Component=root_comps),
                {"m_Name": pname, "m_IsActive": True, "m_Component": root_comps},
                path_id=root_go_id,
            )
        )
        objs.append(
            _Obj(
                "Transform",
                ns(m_GameObject=_pptr(root_go_id), m_Father=_pptr(0), m_Children=[_pptr(ps_tr_id)]),
                {
                    "m_GameObject": {"m_FileID": 0, "m_PathID": root_go_id},
                    "m_Father": {"m_FileID": 0, "m_PathID": 0},
                    "m_Children": [{"m_FileID": 0, "m_PathID": ps_tr_id}],
                },
                path_id=root_tr_id,
            )
        )
        ps_comps = [
            {"component": {"m_FileID": 0, "m_PathID": ps_tr_id}},
            {"component": {"m_FileID": 0, "m_PathID": ps_id}},
            {"component": {"m_FileID": 0, "m_PathID": psr_id}},
        ]
        objs.append(
            _Obj(
                "GameObject",
                ns(m_Name="fx_child", m_IsActive=not inactive_ps, m_Component=ps_comps),
                {"m_Name": "fx_child", "m_IsActive": not inactive_ps, "m_Component": ps_comps},
                path_id=ps_go_id,
            )
        )
        objs.append(
            _Obj(
                "Transform",
                ns(m_GameObject=_pptr(ps_go_id), m_Father=_pptr(root_tr_id), m_Children=[]),
                {
                    "m_GameObject": {"m_FileID": 0, "m_PathID": ps_go_id},
                    "m_Father": {"m_FileID": 0, "m_PathID": root_tr_id},
                    "m_Children": [],
                },
                path_id=ps_tr_id,
            )
        )
        uv_mod = (
            {"enabled": True, "tilesX": 4, "tilesY": 4}
            if is_4x4_explosion
            else {"enabled": False, "tilesX": 1, "tilesY": 1}
        )
        objs.append(
            _Obj(
                "ParticleSystem",
                ns(m_GameObject=_pptr(ps_go_id), lengthInSec=1.0),
                {
                    "m_GameObject": {"m_FileID": 0, "m_PathID": ps_go_id},
                    "lengthInSec": 1.0,
                    "InitialModule": {"maxNumParticles": max_particles},
                    "UVModule": uv_mod,
                },
                path_id=ps_id,
            )
        )
        mat_refs = [] if null_material else [_pptr(mat_id)]
        mat_tt_refs = [] if null_material else [{"m_FileID": 0, "m_PathID": mat_id}]
        if null_material:
            mat_refs = [ns(file_id=0, path_id=0)]
            mat_tt_refs = [{"m_FileID": 0, "m_PathID": 0}]
        objs.append(
            _Obj(
                "ParticleSystemRenderer",
                ns(m_GameObject=_pptr(ps_go_id), m_Materials=mat_refs),
                {
                    "m_GameObject": {"m_FileID": 0, "m_PathID": ps_go_id},
                    "m_Materials": mat_tt_refs,
                },
                path_id=psr_id,
            )
        )
        asset_path = f"assets/fx/{pname}.prefab"
        container[asset_path] = _pptr(root_go_id)
        ab_container.append((asset_path, ns(asset=_pptr(root_go_id))))

    if missing_monoscript and not any(o.type.name == "MonoBehaviour" for o in objs):
        mb_id = alloc_id()
        objs.append(
            _Obj(
                "MonoBehaviour",
                ns(m_GameObject=_pptr(0), m_Script=ns(file_id=0, path_id=0)),
                {"m_GameObject": {"m_FileID": 0, "m_PathID": 0}, "m_Script": {"m_FileID": 0, "m_PathID": 0}},
                path_id=mb_id,
            )
        )

    for stray in stray_classes:
        objs.append(_Obj(stray, ns(m_Name=f"stray_{stray}"), {"m_Name": f"stray_{stray}"}, path_id=alloc_id()))

    ab_id = alloc_id()
    objs.append(_Obj("AssetBundle", ns(m_Name="effects", m_Container=ab_container), {"m_Name": "effects"}, path_id=ab_id))

    return ns(objects=objs, container=container)


def _run_gate_effects(env, argv):
    gate_script = MECHA_DIR / "gate_effects_bundle.py"
    if not gate_script.is_file():
        raise AssertionError(f"Missing deliverable: {gate_script}")
    fake_unitypy = types.ModuleType("UnityPy")
    fake_unitypy.load = lambda _p: env
    buf = io.StringIO()
    rc = 0
    with (
        mock.patch.dict(sys.modules, {"UnityPy": fake_unitypy}),
        mock.patch.object(sys, "argv", ["gate_effects_bundle.py", *argv]),
        contextlib.redirect_stdout(buf),
    ):
        try:
            runpy.run_path(str(gate_script), run_name="__main__")
        except SystemExit as exc:
            rc = int(exc.code) if exc.code is not None else 0
    return rc, buf.getvalue()


class GateEffectsBundleTests(unittest.TestCase):
    def _write_ability_tbl(self, td: str, rows_xml: str) -> str:
        p = Path(td) / "ability_tbl.xml"
        p.write_text(f'<?xml version="1.0" encoding="utf-8"?>\n<ability_tbl>\n{rows_xml}\n</ability_tbl>\n', encoding="utf-8")
        return str(p)

    def test_gate_passes_clean_effects_bundle_and_ability_tbl(self):
        with tempfile.TemporaryDirectory() as td:
            bundle = Path(td) / "effects"
            bundle.write_bytes(b"fake-bundle")
            tbl = self._write_ability_tbl(
                td,
                '  <data id="7003" effect_action="" effect_projectile="offline_melee" effect_hit="hand_attack" />\n'
                '  <data id="7841" effect_action="" effect_projectile="offline_shockwave" effect_hit="hp_script_healing_hit" />\n'
                '  <data id="7010" effect_action="" effect_projectile="missile_02" effect_hit="hand_attack" />',
            )
            env = _make_fake_effects_bundle()
            rc, out = _run_gate_effects(env, [str(bundle), "--ability-tbl", tbl])
            self.assertEqual(rc, 0, out)
            self.assertIn("RESULT: PASS", out)

    def test_gate_fails_unresolved_ability_tbl_effect(self):
        with tempfile.TemporaryDirectory() as td:
            bundle = Path(td) / "effects"
            bundle.write_bytes(b"fake-bundle")
            tbl = self._write_ability_tbl(
                td,
                '  <data id="7003" effect_action="" effect_projectile="offline_melee" effect_hit="offline_hand_attack" />',
            )
            rc, out = _run_gate_effects(_make_fake_effects_bundle(), [str(bundle), "--ability-tbl", tbl])
            self.assertNotEqual(rc, 0, out)
            self.assertIn("RESULT: FAIL", out)

    def test_gate_fails_missing_cebattleweapon_on_effect_projectile(self):
        with tempfile.TemporaryDirectory() as td:
            bundle = Path(td) / "effects"
            bundle.write_bytes(b"fake-bundle")
            tbl = self._write_ability_tbl(
                td,
                '  <data id="7010" effect_action="" effect_projectile="missile_02" effect_hit="hand_attack" />',
            )
            env = _make_fake_effects_bundle(weapon_script_on_proj=False)
            rc, out = _run_gate_effects(env, [str(bundle), "--ability-tbl", tbl])
            self.assertNotEqual(rc, 0, out)
            self.assertIn("RESULT: FAIL", out)

    def test_gate_rejects_disallowed_and_dummy_shaders(self):
        with tempfile.TemporaryDirectory() as td:
            bundle = Path(td) / "effects"
            bundle.write_bytes(b"fake-bundle")
            for bad_id, bad_name in (
                (0, None),
                (MOBILE_PARTICLES_ADD_ID, "Mobile/Particles/Additive"),
                (PREMULTIPLY_ID, "Particles/Alpha Blended Premultiply"),
                (DUMMY_ADDITIVE_ID, "Particles/Additive"),
            ):
                with self.subTest(shader_id=bad_id, shader_name=bad_name):
                    env = _make_fake_effects_bundle(mat_shader_id=bad_id, mat_shader_name=bad_name)
                    rc, out = _run_gate_effects(env, [str(bundle)])
                    self.assertNotEqual(rc, 0, out)
                    self.assertIn("RESULT: FAIL", out)

    def test_gate_additive_soft_only_allowed_on_4x4_explosions(self):
        with tempfile.TemporaryDirectory() as td:
            bundle = Path(td) / "effects"
            bundle.write_bytes(b"fake-bundle")
            env_bad = _make_fake_effects_bundle(
                prefabs=[("laser_beam", True)],
                mat_shader_id=PARTICLES_ADDITIVE_SOFT_ID,
                is_4x4_explosion=False,
            )
            rc_bad, out_bad = _run_gate_effects(env_bad, [str(bundle)])
            self.assertNotEqual(rc_bad, 0, out_bad)

            env_ok = _make_fake_effects_bundle(
                prefabs=[("big_fire_explosion", False)],
                mat_shader_id=PARTICLES_ADDITIVE_SOFT_ID,
                is_4x4_explosion=True,
            )
            rc_ok, out_ok = _run_gate_effects(
                env_ok, [str(bundle), "--allow-4x4-explosion", "big_fire_explosion"]
            )
            self.assertEqual(rc_ok, 0, out_ok)

    def test_gate_fails_null_material_and_missing_monoscript(self):
        with tempfile.TemporaryDirectory() as td:
            bundle = Path(td) / "effects"
            bundle.write_bytes(b"fake-bundle")
            for kw in ({"null_material": True}, {"missing_monoscript": True}):
                with self.subTest(**kw):
                    rc, out = _run_gate_effects(_make_fake_effects_bundle(**kw), [str(bundle)])
                    self.assertNotEqual(rc, 0, out)

    def test_gate_fails_stray_animator_avatar_light_classes(self):
        with tempfile.TemporaryDirectory() as td:
            bundle = Path(td) / "effects"
            bundle.write_bytes(b"fake-bundle")
            for cls in ("Animator", "Avatar", "Light", "AnimatorController", "AnimationClip"):
                with self.subTest(stray_class=cls):
                    rc, out = _run_gate_effects(_make_fake_effects_bundle(stray_classes=(cls,)), [str(bundle)])
                    self.assertNotEqual(rc, 0, out)

    def test_gate_fails_non_etc_or_oversized_textures(self):
        with tempfile.TemporaryDirectory() as td:
            bundle = Path(td) / "effects"
            bundle.write_bytes(b"fake-bundle")
            for fmt, size in ((5, (64, 64)), (34, (512, 256)), (47, (256, 512))):
                with self.subTest(tex_format=fmt, tex_size=size):
                    env = _make_fake_effects_bundle(tex_format=fmt, tex_size=size)
                    rc, out = _run_gate_effects(env, [str(bundle)])
                    self.assertNotEqual(rc, 0, out)

    def test_gate_fails_max_particles_over_256_and_inactive_ps(self):
        with tempfile.TemporaryDirectory() as td:
            bundle = Path(td) / "effects"
            bundle.write_bytes(b"fake-bundle")
            for kw in ({"max_particles": 257}, {"inactive_ps": True}):
                with self.subTest(**kw):
                    rc, out = _run_gate_effects(_make_fake_effects_bundle(**kw), [str(bundle)])
                    self.assertNotEqual(rc, 0, out)

    def test_gate_rejects_soft_shader_by_mat_name_on_non_allowlisted_prefab(self):
        with tempfile.TemporaryDirectory() as td:
            bundle = Path(td) / "effects"
            bundle.write_bytes(b"fake-bundle")
            env = _make_fake_effects_bundle(
                prefabs=[("hand_attack", False)],
                mat_shader_id=PARTICLES_ADDITIVE_SOFT_ID,
                is_4x4_explosion=True,
            )
            for o in env.objects:
                if o.type.name == "Material":
                    o._data.m_Name = "aw_explosion_05"
                    o._tt["m_Name"] = "aw_explosion_05"
            rc, out = _run_gate_effects(env, [str(bundle)])
            self.assertNotEqual(rc, 0, out)

    def test_gate_fails_nested_inactive_parent_go_over_active_ps_child(self):
        with tempfile.TemporaryDirectory() as td:
            bundle = Path(td) / "effects"
            bundle.write_bytes(b"fake-bundle")
            env = _make_fake_effects_bundle()
            for o in env.objects:
                if o.type.name == "GameObject" and getattr(o._data, "m_Name", None) == "hand_attack":
                    o._data.m_IsActive = False
                    o._tt["m_IsActive"] = False
            rc, out = _run_gate_effects(env, [str(bundle)])
            self.assertNotEqual(rc, 0, out)

    def test_gate_requires_cebattleweapon_on_prefab_root_not_child(self):
        with tempfile.TemporaryDirectory() as td:
            bundle = Path(td) / "effects"
            bundle.write_bytes(b"fake-bundle")
            tbl = self._write_ability_tbl(
                td,
                '  <data id="7010" effect_action="" effect_projectile="missile_02" effect_hit="" />',
            )
            env = _make_fake_effects_bundle(prefabs=[("missile_02", False)])
            child_go_id = next(
                o.path_id for o in env.objects
                if o.type.name == "GameObject" and getattr(o._data, "m_Name", None) == "fx_child"
            )
            ms_id = next(o.path_id for o in env.objects if o.type.name == "MonoScript")
            mb_ns = types.SimpleNamespace
            class _ChildWeaponMB:
                type = mb_ns(name="MonoBehaviour")
                path_id = 99991
                def read(self):
                    return mb_ns(
                        m_GameObject=mb_ns(file_id=0, path_id=child_go_id, m_PathID=child_go_id),
                        m_Script=mb_ns(file_id=0, path_id=ms_id, m_PathID=ms_id),
                    )
                def read_typetree(self):
                    return {
                        "m_GameObject": {"m_FileID": 0, "m_PathID": child_go_id},
                        "m_Script": {"m_FileID": 0, "m_PathID": ms_id},
                    }
            env.objects.append(_ChildWeaponMB())
            rc, out = _run_gate_effects(env, [str(bundle), "--ability-tbl", tbl])
            self.assertNotEqual(rc, 0, out)

    def test_gate_allows_unlit_texture_on_mesh_renderer_only_and_rejects_on_psr(self):
        ns = types.SimpleNamespace
        with tempfile.TemporaryDirectory() as td:
            bundle = Path(td) / "effects"
            bundle.write_bytes(b"fake-bundle")

            # 1) ParticleSystemRenderer using Unlit/Texture -> FAIL
            env_psr = _make_fake_effects_bundle(
                prefabs=[("hand_attack", False)],
                mat_shader_id=10759,
                mat_shader_name="Unlit/Texture",
            )
            rc_psr, out_psr = _run_gate_effects(env_psr, [str(bundle)])
            self.assertNotEqual(rc_psr, 0, out_psr)

            # 2) Separate MeshRenderer using Unlit/Texture (while PSR uses Particles/Additive) -> PASS
            env_mesh = _make_fake_effects_bundle(prefabs=[("missile_02", True)])
            unlit_sh_id = 10759
            unlit_mat_id = 99992
            mr_id = 99993
            go_id = next(
                o.path_id for o in env_mesh.objects
                if o.type.name == "GameObject" and getattr(o._data, "m_Name", None) == "missile_02"
            )

            class _SimpleObj:
                def __init__(self, tname, data, tt, pid):
                    self.type = ns(name=tname)
                    self.path_id = pid
                    self._data = data
                    self._tt = tt

                def read(self):
                    return self._data

                def read_typetree(self):
                    return self._tt

            unlit_sh = _SimpleObj(
                "Shader",
                ns(m_Name="Unlit/Texture", m_ParsedForm=ns(m_Name="Unlit/Texture")),
                {"m_Name": "Unlit/Texture", "m_ParsedForm": {"m_Name": "Unlit/Texture"}},
                unlit_sh_id,
            )
            unlit_mat = _SimpleObj(
                "Material",
                ns(
                    m_Name="missile_hull_mat",
                    m_Shader=ns(file_id=0, path_id=unlit_sh_id, m_PathID=unlit_sh_id, read=unlit_sh.read),
                    m_SavedProperties=ns(m_TexEnvs=[], m_Colors=[], m_Floats=[]),
                ),
                {"m_Name": "missile_hull_mat", "m_Shader": {"m_FileID": 0, "m_PathID": unlit_sh_id}},
                unlit_mat_id,
            )
            mesh_rend = _SimpleObj(
                "MeshRenderer",
                ns(
                    m_GameObject=ns(file_id=0, path_id=go_id, m_PathID=go_id),
                    m_Materials=[ns(file_id=0, path_id=unlit_mat_id, m_PathID=unlit_mat_id, read=unlit_mat.read)],
                ),
                {
                    "m_GameObject": {"m_FileID": 0, "m_PathID": go_id},
                    "m_Materials": [{"m_FileID": 0, "m_PathID": unlit_mat_id}],
                },
                mr_id,
            )
            env_mesh.objects.extend([unlit_sh, unlit_mat, mesh_rend])
            rc_mesh, out_mesh = _run_gate_effects(env_mesh, [str(bundle)])
            self.assertEqual(rc_mesh, 0, out_mesh)


class InheritPsHardeningTests(unittest.TestCase):
    @staticmethod
    def _mother_and_target_yaml(
        *,
        max_particles=128,
        scaling_mode=0,
        mat_guid="11111111111111111111111111111111",
        mesh_guid="22222222222222222222222222222222",
    ):
        mother = (
            "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n"
            "--- !u!1 &10\nGameObject:\n  m_Name: '784_model'\n  m_Component:\n  - 4: {fileID: 11}\n"
            "--- !u!4 &11\nTransform:\n  m_GameObject: {fileID: 10}\n  m_Father: {fileID: 0}\n  m_Children:\n  - {fileID: 21}\n"
            "--- !u!1 &20\nGameObject:\n  m_Name: 'Bip001 R Hand'\n  m_Component:\n  - 4: {fileID: 21}\n"
            "--- !u!4 &21\nTransform:\n  m_GameObject: {fileID: 20}\n  m_Father: {fileID: 11}\n  m_Children:\n  - {fileID: 201}\n"
            "--- !u!1 &200\nGameObject:\n  m_Name: 'ps_idle'\n  m_Component:\n  - 4: {fileID: 201}\n  - 198: {fileID: 202}\n  - 199: {fileID: 203}\n"
            "--- !u!4 &201\nTransform:\n  m_GameObject: {fileID: 200}\n  m_Father: {fileID: 21}\n  m_Children: []\n"
            "--- !u!198 &202\nParticleSystem:\n  m_GameObject: {fileID: 200}\n  looping: 1\n"
            f"  scalingMode: {scaling_mode}\n"
            "  InitialModule:\n"
            f"    maxNumParticles: {max_particles}\n"
            f"  ShapeModule:\n    m_Mesh: {{fileID: 4300000, guid: {mesh_guid}, type: 3}}\n"
            "--- !u!199 &203\nParticleSystemRenderer:\n  m_GameObject: {fileID: 200}\n"
            "  m_Materials:\n"
            f"  - {{fileID: 2100000, guid: {mat_guid}, type: 2}}\n"
            f"  m_Mesh: {{fileID: 4300000, guid: {mesh_guid}, type: 3}}\n"
        )
        target = (
            "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n"
            "--- !u!1 &1010\nGameObject:\n  m_Name: 'm5'\n  m_Component:\n  - 4: {fileID: 1011}\n"
            "--- !u!4 &1011\nTransform:\n  m_GameObject: {fileID: 1010}\n  m_Father: {fileID: 0}\n  m_Children:\n  - {fileID: 1021}\n"
            "--- !u!1 &1020\nGameObject:\n  m_Name: 'Bip001 R Hand'\n  m_Component:\n  - 4: {fileID: 1021}\n"
            "--- !u!4 &1021\nTransform:\n  m_GameObject: {fileID: 1020}\n  m_Father: {fileID: 1011}\n  m_Children: []\n"
        )
        return mother, target

    def test_inherit_ps_preserves_signature_and_clamps_max_particles_and_scaling_mode(self):
        sig = inspect.signature(inherit_ps.inherit_idle_particle_systems)
        params = list(sig.parameters.keys())
        self.assertEqual(params[:4], ["mother_prefab_path", "target_prefab_path", "out_prefab_path", "bone_map"])

        with tempfile.TemporaryDirectory() as td:
            mp = Path(td) / "mother.prefab"
            tp = Path(td) / "target.prefab"
            op = Path(td) / "out.prefab"
            mother, target = self._mother_and_target_yaml(max_particles=200, scaling_mode=0)
            mp.write_text(mother, encoding="utf-8")
            tp.write_text(target, encoding="utf-8")
            res = inherit_ps.inherit_idle_particle_systems(mp, tp, op)
            self.assertEqual(res["copied_ps_count"], 1)
            out_txt = op.read_text(encoding="utf-8")
            self.assertIn("scalingMode: 1", out_txt)
            self.assertIn("maxNumParticles: 32", out_txt)
            self.assertNotIn("maxNumParticles: 200", out_txt)

    def test_inherit_ps_validates_and_stages_guids_and_enforces_additive_shader(self):
        with tempfile.TemporaryDirectory() as td:
            root = Path(td)
            export_dir = root / "export"
            stage_dir = root / "stage"
            export_dir.mkdir()
            stage_dir.mkdir()

            mat_guid = "11111111111111111111111111111111"
            mesh_guid = "22222222222222222222222222222222"
            tex_guid = "33333333333333333333333333333333"

            (export_dir / "fx.png").write_bytes(b"PNG")
            (export_dir / "fx.png.meta").write_text(f"fileFormatVersion: 2\nguid: {tex_guid}\n", encoding="utf-8")
            (export_dir / "mesh.fbx").write_bytes(b"FBX")
            (export_dir / "mesh.fbx.meta").write_text(f"fileFormatVersion: 2\nguid: {mesh_guid}\n", encoding="utf-8")
            (export_dir / "fx.mat").write_text(
                "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!21 &2100000\nMaterial:\n"
                "  m_Name: fx\n"
                "  m_Shader: {fileID: 10700, guid: 0000000000000000f000000000000000, type: 0}\n"
                "  m_SavedProperties:\n    m_TexEnvs:\n"
                f"    - _MainTex:\n        m_Texture: {{fileID: 2800000, guid: {tex_guid}, type: 3}}\n",
                encoding="utf-8",
            )
            (export_dir / "fx.mat.meta").write_text(f"fileFormatVersion: 2\nguid: {mat_guid}\n", encoding="utf-8")

            mp = root / "mother.prefab"
            tp = root / "target.prefab"
            op = root / "out.prefab"
            mother, target = self._mother_and_target_yaml(
                max_particles=64, scaling_mode=2, mat_guid=mat_guid, mesh_guid=mesh_guid
            )
            mp.write_text(mother, encoding="utf-8")
            tp.write_text(target, encoding="utf-8")

            sig = inspect.signature(inherit_ps.inherit_idle_particle_systems)
            kwargs = {}
            if "export_root" in sig.parameters:
                kwargs["export_root"] = export_dir
            if "stage_dir" in sig.parameters:
                kwargs["stage_dir"] = stage_dir
            res = inherit_ps.inherit_idle_particle_systems(mp, tp, op, **kwargs)
            self.assertEqual(res["copied_ps_count"], 1)
            if kwargs:
                staged_mat = list(stage_dir.rglob("fx.mat"))
                staged_png = list(stage_dir.rglob("fx.png"))
                staged_mesh = list(stage_dir.rglob("mesh.fbx"))
                self.assertTrue(staged_mat and staged_png and staged_mesh)
                mat_txt = staged_mat[0].read_text(encoding="utf-8")
                self.assertIn("200", mat_txt)  # Unity 5.3 Particles/Additive builtin fileID

                # Missing GUID should fail cleanly when export_root validation is active
                (export_dir / "fx.png.meta").unlink()
                with self.assertRaises(Exception):
                    inherit_ps.inherit_idle_particle_systems(mp, tp, op, **kwargs)


if __name__ == "__main__":
    unittest.main()
