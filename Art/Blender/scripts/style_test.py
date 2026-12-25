"""
Style frame v2 for the game's art direction (Milestone 2, step 1).

Builds a small test scene in its own Blender scene called "StyleTest": a slice of board with four
numbered spaces, a single pawn, a two-pawn tower and the die, lit with a warm key and a cool fill.
Renders Art/References/style_test_v2.png and saves the scene to Art/Blender/style_test_v2.blend.

Nothing in the currently open scene is changed or deleted.

Run inside Blender 4.x (Scripting tab > Python console):
    exec(open(r"D:\\Project25\\Art\\Blender\\scripts\\style_test.py").read())
"""
import math
import os
import traceback

import bmesh
import bpy
from mathutils import Vector

ROOT = r"D:\Project25"
LOG = os.path.join(ROOT, "Art", "Blender", "scripts", "style_test.log")
OUT_PNG = os.path.join(ROOT, "Art", "References", "style_test_v2.png")
OUT_BLEND = os.path.join(ROOT, "Art", "Blender", "style_test_v2.blend")

NAVY = (0.035, 0.05, 0.16, 1)
GOLD = (0.83, 0.52, 0.07, 1)
CREAM = (0.90, 0.84, 0.68, 1)
RED = (0.72, 0.05, 0.04, 1)
BLUE = (0.03, 0.20, 0.72, 1)
INK = (0.02, 0.025, 0.06, 1)
WHITE = (0.92, 0.92, 0.90, 1)


def log(message):
    with open(LOG, "a", encoding="utf-8") as f:
        f.write(message + "\n")


def material(name, color, roughness=0.45, coat=0.0, metallic=0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = color
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if "Coat Weight" in bsdf.inputs:
        bsdf.inputs["Coat Weight"].default_value = coat
    return mat


def make_object(name, bm, mat, collection, smooth=True):
    mesh = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    if smooth:
        for poly in mesh.polygons:
            poly.use_smooth = True
    obj = bpy.data.objects.new(name, mesh)
    obj.data.materials.append(mat)
    collection.objects.link(obj)
    return obj


def add_bevel(obj, width, segments=4):
    mod = obj.modifiers.new("Bevel", "BEVEL")
    mod.width = width
    mod.segments = segments
    mod.limit_method = "ANGLE"
    mod.angle_limit = math.radians(40)
    return mod


def rounded_box(name, size, mat, collection, bevel=0.06):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= size[0]
        v.co.y *= size[1]
        v.co.z *= size[2]
    obj = make_object(name, bm, mat, collection)
    add_bevel(obj, bevel)
    return obj


def disc(name, radius, height, mat, collection, bevel=0.02):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=64,
                          radius1=radius, radius2=radius, depth=height)
    obj = make_object(name, bm, mat, collection)
    add_bevel(obj, bevel, 3)
    return obj


# Stackable pawn silhouette: (radius, height). Flat top and wide foot so pawns sit on each other.
PAWN_PROFILE = [
    (0.0, 0.0), (0.10, 0.0), (0.26, 0.0), (0.29, 0.02), (0.29, 0.06), (0.24, 0.10),
    (0.13, 0.17), (0.11, 0.27), (0.14, 0.33), (0.20, 0.37), (0.21, 0.42),
    (0.19, 0.46), (0.08, 0.46), (0.0, 0.46),
]
PAWN_HEIGHT = 0.46


def pawn(name, mat, collection):
    bm = bmesh.new()
    verts = [bm.verts.new((r, 0.0, z)) for r, z in PAWN_PROFILE]
    edges = [bm.edges.new((verts[i], verts[i + 1])) for i in range(len(verts) - 1)]
    bmesh.ops.spin(bm, geom=verts + edges, cent=(0, 0, 0), axis=(0, 0, 1),
                   angle=math.tau, steps=48, use_duplicate=False)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=0.0005)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    obj = make_object(name, bm, mat, collection)
    sub = obj.modifiers.new("Subdivision", "SUBSURF")
    sub.levels = 2
    sub.render_levels = 2
    return obj


PIPS = {
    1: [(0, 0)],
    2: [(-1, -1), (1, 1)],
    3: [(-1, -1), (0, 0), (1, 1)],
    4: [(-1, -1), (-1, 1), (1, -1), (1, 1)],
    5: [(-1, -1), (-1, 1), (0, 0), (1, -1), (1, 1)],
    6: [(-1, -1), (-1, 0), (-1, 1), (1, -1), (1, 0), (1, 1)],
}
# Opposite faces add up to seven.
DIE_FACES = [
    (Vector((0, 0, 1)), Vector((1, 0, 0)), Vector((0, 1, 0)), 6),
    (Vector((0, 0, -1)), Vector((1, 0, 0)), Vector((0, 1, 0)), 1),
    (Vector((0, -1, 0)), Vector((1, 0, 0)), Vector((0, 0, 1)), 3),
    (Vector((0, 1, 0)), Vector((1, 0, 0)), Vector((0, 0, 1)), 4),
    (Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1)), 2),
    (Vector((-1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1)), 5),
]


def die(name, size, body_mat, pip_mat, collection):
    body = rounded_box(name, (size, size, size), body_mat, collection, bevel=size * 0.14)
    half = size * 0.5
    step = size * 0.26
    for normal, u, v, value in DIE_FACES:
        for a, b in PIPS[value]:
            bm = bmesh.new()
            bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=10, radius=size * 0.085)
            pip = make_object(name + " pip", bm, pip_mat, collection)
            pip.parent = body
            pip.location = normal * (half - size * 0.004) + u * (a * step) + v * (b * step)
            pip.rotation_euler = normal.to_track_quat("Z", "Y").to_euler()
            pip.scale = (1.0, 1.0, 0.22)
    return body


def number(text, location, mat, collection):
    curve = bpy.data.curves.new("Number " + text, "FONT")
    curve.body = text
    curve.size = 0.34
    curve.extrude = 0.006
    curve.align_x = "CENTER"
    curve.align_y = "CENTER"
    obj = bpy.data.objects.new("Number " + text, curve)
    obj.location = location
    obj.data.materials.append(mat)
    collection.objects.link(obj)
    return obj


def build():
    # Remove scenes left by earlier runs of this script (never anything else).
    for old in [sc for sc in bpy.data.scenes if sc.name.startswith("StyleTest")]:
        try:
            bpy.data.scenes.remove(old)
        except Exception:
            pass
    scene = bpy.data.scenes.new("StyleTest")
    col = bpy.data.collections.new("StyleTest Assets")
    scene.collection.children.link(col)

    m_navy = material("ST Navy", NAVY, roughness=0.55)
    m_gold = material("ST Gold", GOLD, roughness=0.35, metallic=0.0, coat=0.3)
    m_cream = material("ST Cream", CREAM, roughness=0.5)
    m_red = material("ST Red", RED, roughness=0.3, coat=0.6)
    m_blue = material("ST Blue", BLUE, roughness=0.3, coat=0.6)
    m_ink = material("ST Ink", INK, roughness=0.4)
    m_white = material("ST White", WHITE, roughness=0.3, coat=0.5)

    # Board slice: navy slab with a thin gold rim underneath.
    slab = rounded_box("Board Slab", (6.4, 3.4, 0.36), m_navy, col, bevel=0.1)
    slab.location = (0, 0, -0.18)
    rim = rounded_box("Board Rim", (6.6, 3.6, 0.16), m_gold, col, bevel=0.06)
    rim.location = (0, 0, -0.36)

    xs = [-2.1, -0.7, 0.7, 2.1]
    path = rounded_box("Path", (4.2, 0.12, 0.03), m_gold, col, bevel=0.01)
    path.location = (0, 0.25, 0.015)
    for i, x in enumerate(xs):
        tile = disc("Space %d" % (i + 1), 0.46, 0.07, m_cream, col)
        tile.location = (x, 0.25, 0.035)
        ring = disc("Space Ring %d" % (i + 1), 0.52, 0.03, m_gold, col, bevel=0.01)
        ring.location = (x, 0.25, 0.015)
        if i in (1, 3):
            number(str(i + 1), (x, 0.25, 0.071), m_ink, col)

    single = pawn("Pawn Red", m_red, col)
    single.location = (xs[0], 0.25, 0.07)

    for level in range(2):
        p = pawn("Pawn Blue %d" % (level + 1), m_blue, col)
        p.location = (xs[2], 0.25, 0.07 + level * PAWN_HEIGHT)

    d = die("Die", 0.46, m_white, m_ink, col)
    d.location = (-1.4, -1.05, 0.23)
    d.rotation_euler = (0, 0, math.radians(28))

    # Lighting: warm key, cool fill, cool rim from behind.
    key = bpy.data.lights.new("Key", "SUN")
    key.energy = 3.2
    key.color = (1.0, 0.93, 0.82)
    key.angle = math.radians(8)
    key_obj = bpy.data.objects.new("Key", key)
    key_obj.rotation_euler = (math.radians(48), math.radians(8), math.radians(-38))
    col.objects.link(key_obj)

    fill = bpy.data.lights.new("Fill", "AREA")
    fill.energy = 220
    fill.color = (0.62, 0.76, 1.0)
    fill.size = 6
    fill_obj = bpy.data.objects.new("Fill", fill)
    fill_obj.location = (-5, -4, 4)
    fill_obj.rotation_euler = (Vector((0, 0, 0)) - Vector(fill_obj.location)).to_track_quat("-Z", "Y").to_euler()
    col.objects.link(fill_obj)

    rim_light = bpy.data.lights.new("Rim", "AREA")
    rim_light.energy = 380
    rim_light.color = (0.55, 0.7, 1.0)
    rim_light.size = 4
    rim_obj = bpy.data.objects.new("Rim", rim_light)
    rim_obj.location = (3, 5, 3)
    rim_obj.rotation_euler = (Vector((0, 0, 0.3)) - Vector(rim_obj.location)).to_track_quat("-Z", "Y").to_euler()
    col.objects.link(rim_obj)

    world = bpy.data.worlds.new("StyleTest World")
    world.use_nodes = True
    background = world.node_tree.nodes.get("Background")
    background.inputs["Color"].default_value = (0.004, 0.007, 0.02, 1)
    background.inputs["Strength"].default_value = 1.0
    scene.world = world

    cam_data = bpy.data.cameras.new("StyleTest Camera")
    cam_data.lens = 50
    cam = bpy.data.objects.new("StyleTest Camera", cam_data)
    cam.location = (0.4, -9.6, 6.4)
    cam.rotation_euler = (Vector((0, 0.0, 0.15)) - Vector(cam.location)).to_track_quat("-Z", "Y").to_euler()
    col.objects.link(cam)
    scene.camera = cam

    scene.render.resolution_x = 1600
    scene.render.resolution_y = 1000
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = OUT_PNG
    for engine in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE"):
        try:
            scene.render.engine = engine
            break
        except TypeError:
            continue
    for attr, value in (("taa_render_samples", 64), ("use_raytracing", True), ("use_gtao", True)):
        try:
            setattr(scene.eevee, attr, value)
        except Exception:
            pass
    try:
        scene.view_settings.look = "AgX - Medium High Contrast"
    except Exception:
        pass
    return scene


def main():
    if os.path.exists(LOG):
        os.remove(LOG)
    log("started")
    scene = build()
    log("scene built with engine " + scene.render.engine)
    bpy.ops.render.render(write_still=True, scene=scene.name)
    log("rendered " + OUT_PNG)
    bpy.data.libraries.write(OUT_BLEND, {scene}, fake_user=True)
    log("saved " + OUT_BLEND)
    try:
        bpy.context.window.scene = scene
    except Exception:
        pass
    log("done")


try:
    main()
except Exception:
    log("ERROR\n" + traceback.format_exc())
    raise
