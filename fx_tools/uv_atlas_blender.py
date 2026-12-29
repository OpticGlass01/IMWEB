# Run inside Blender (python ../bmcp.py code uv_atlas_blender.py -t 300). Builds its own scene "UV_vs_Recolor"
# (the user's scenes are untouched): per texture, row "sep" = 4 quads each with its own recoloured texture,
# row "atlas" = 4 quads sharing one 2x2 atlas, colour chosen only by the quad's UV rectangle.
# Big quads ~200 px (mip 0), small quads ~12 px (minified -> mip levels). Additive look: emission = rgb * alpha on black.
import bpy, os, json

FX = os.path.expanduser("~/Downloads/M.O.EGarabage/MasterOfEternity_1.1.7_APKPure/mecha_build/fx_tools/")
T2D = os.path.expanduser("~/Downloads/M.O.EGarabage/MasterOfEternity_1.1.7_APKPure/assets/Texture2D/")
OUT = FX + "uv_vs_recolor/"
TEX = ["beam", "max_particle_02"]
COLORS = ["orig", "orange", "blue", "purple"]
PX_PER_UNIT = 100

sc = bpy.data.scenes.get("UV_vs_Recolor") or bpy.data.scenes.new("UV_vs_Recolor")
for o in list(sc.collection.objects):
    bpy.data.objects.remove(o, do_unlink=True)
w = bpy.data.worlds.get("uvrc_world") or bpy.data.worlds.new("uvrc_world")
w.color = (0, 0, 0)
w.use_nodes = True
bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND")
bg.inputs[0].default_value = (0, 0, 0, 1)
sc.world = w
r = sc.render
r.engine = "BLENDER_EEVEE"
r.film_transparent = False
r.image_settings.file_format = "PNG"
r.image_settings.color_mode = "RGB"
sc.view_settings.view_transform = "Standard"     # no AgX/Filmic tone curve: pixel = texel
sc.view_settings.look = "None"
sc.view_settings.exposure = 0
sc.view_settings.gamma = 1


def img(path):
    return bpy.data.images.load(path, check_existing=True)


def mat(name, image):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    tex = nt.nodes.new("ShaderNodeTexImage"); tex.image = image; tex.interpolation = "Linear"; tex.extension = "EXTEND"
    mul = nt.nodes.new("ShaderNodeVectorMath"); mul.operation = "SCALE"
    em = nt.nodes.new("ShaderNodeEmission"); em.inputs["Strength"].default_value = 1.0
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    nt.links.new(tex.outputs["Color"], mul.inputs[0])
    nt.links.new(tex.outputs["Alpha"], mul.inputs["Scale"])
    nt.links.new(mul.outputs[0], em.inputs["Color"])
    nt.links.new(em.outputs[0], out.inputs["Surface"])
    return m


def quad(name, x, y, s, m, uv):
    me = bpy.data.meshes.new(name)
    h = s / 2
    me.from_pydata([(x - h, y - h, 0), (x + h, y - h, 0), (x + h, y + h, 0), (x - h, y + h, 0)], [], [(0, 1, 2, 3)])
    lay = me.uv_layers.new()
    u0, v0, u1, v1 = uv
    for loop, co in zip(lay.data, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]):
        loop.uv = co
    me.materials.append(m)
    ob = bpy.data.objects.new(name, me)
    sc.collection.objects.link(ob)
    return ob


# atlas cell i: column i%2, image row i//2 from the top; Blender UV origin is bottom-left
cell_uv = lambda i: ((i % 2) / 2, 1 - (i // 2 + 1) / 2, (i % 2 + 1) / 2, 1 - (i // 2) / 2)
quads = {}
for k, t in enumerate(TEX):
    x0 = k * 9.6
    am = mat(f"uvrc_{t}_atlas", img(OUT + f"{t}_atlas.png"))
    for scale, s, step, ys in (("big", 2.0, 2.2, (0.0, -2.3)), ("small", 0.12, 0.3, (-4.0, -4.3))):
        for i, c in enumerate(COLORS):
            p = T2D + t + ".png" if c == "orig" else FX + f"recolor_out/{c}/{t}_{c}.png"
            sm = mat(f"uvrc_{t}_{c}", img(p))
            quads[f"{t}|{scale}|sep|{c}"] = quad(f"{t}_{scale}_sep_{c}", x0 + i * step, ys[0], s, sm, (0, 0, 1, 1))
            quads[f"{t}|{scale}|atlas|{c}"] = quad(f"{t}_{scale}_atlas_{c}", x0 + i * step, ys[1], s, am, cell_uv(i))

xs = [v.co.x for o in quads.values() for v in o.data.vertices] + [o.location.x for o in quads.values()]
ys_ = [v.co.y for o in quads.values() for v in o.data.vertices]
pad = 0.4
x_lo, x_hi, y_lo, y_hi = min(xs) - pad, max(xs) + pad, min(ys_) - pad, max(ys_) + pad
cd = bpy.data.cameras.get("uvrc_cam") or bpy.data.cameras.new("uvrc_cam")
cd.type = "ORTHO"
cd.ortho_scale = x_hi - x_lo
cam = bpy.data.objects.new("uvrc_cam", cd)
sc.collection.objects.link(cam)
cam.location = ((x_lo + x_hi) / 2, (y_lo + y_hi) / 2, 10)
cam.rotation_euler = (0, 0, 0)
sc.camera = cam
r.resolution_x = round((x_hi - x_lo) * PX_PER_UNIT)
r.resolution_y = round((y_hi - y_lo) * PX_PER_UNIT)
r.resolution_percentage = 100

# ortho top-down camera: pixel = (world - frame corner) * PX_PER_UNIT (world_to_camera_view would need this scene's
# depsgraph, but the socket context holds the user's view layer)
cells = {}
for key, o in quads.items():
    px = [(v.co.x - x_lo) * PX_PER_UNIT for v in o.data.vertices]; py = [(y_hi - v.co.y) * PX_PER_UNIT for v in o.data.vertices]
    cells[key] = [round(min(px)), round(min(py)), round(max(px)), round(max(py))]
json.dump(cells, open(OUT + "cells.json", "w"), indent=0)

r.filepath = OUT + "render.png"
bpy.ops.render.render(write_still=True, scene=sc.name)
try:
    bpy.ops.wm.save_as_mainfile(filepath=OUT + "uv_vs_recolor.blend", copy=True)
    saved = True
except Exception as e:
    saved = str(e)
prefs = bpy.context.preferences.system
print(json.dumps({"res": [r.resolution_x, r.resolution_y], "quads": len(quads), "blend_saved": saved,
                  "aniso": getattr(prefs, "anisotropic_filter", None),
                  "mip_prefs": {a: getattr(prefs, a) for a in dir(prefs) if "mip" in a.lower()}}))
