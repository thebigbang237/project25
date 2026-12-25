"""
Classic kit of parts, v1.

Builds every model the Classic board needs as separate, centred meshes (tile, ring, pawn, emblems, die,
home pad, gate, path segment, slab) and exports them to
Game/Project25/Assets/_Project/Resources/Classic/ClassicKit.fbx.

Layout and colour are NOT in the models: Unity places the parts along whatever route is configured and
paints them from the active theme, so new routes and themes reuse this kit unchanged.

Conventions: one Blender unit = one board unit. Parts stand on Z = 0 (origin at bottom centre), except the
die (centred on its origin) and the slab (top face at Z = 0). Each object uses a single material.

Run inside Blender 4.x (Scripting tab > Python console):
    exec(open(r"D:\\Project25\\Art\\Blender\\scripts\\build_classic_kit.py").read())
Nothing in the currently open scene is changed or deleted.
"""
import math
import os
import traceback

import bmesh
import bpy
from mathutils import Matrix, Vector

ROOT = r"D:\Project25"
LOG = os.path.join(ROOT, "Art", "Blender", "scripts", "build_classic_kit.log")
OUT_FBX = os.path.join(ROOT, "Game", "Project25", "Assets", "_Project", "Resources", "Classic", "ClassicKit.fbx")
OUT_BLEND = os.path.join(ROOT, "Art", "Blender", "classic_kit_v1.blend")
SCENE_NAME = "ClassicKit"

# Sizes in board units. Keep in step with ClassicKit.cs.
TILE_RADIUS, TILE_HEIGHT = 0.42, 0.14
RING_RADIUS, RING_HEIGHT = 0.49, 0.05
PAWN_HEIGHT = 0.43
DIE_SIZE = 0.42
PAD_SIZE, PAD_HEIGHT = 1.35, 0.08
SLAB = (7.3, 15.4, 0.4)
RIM = (7.5, 15.6, 0.18)


def log(message):
    with open(LOG, "a", encoding="utf-8") as f:
        f.write(message + "\n")


def finish(name, bm, collection, material):
    mesh = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    for poly in mesh.polygons:
        poly.use_smooth = True
    obj = bpy.data.objects.new(name, mesh)
    obj.data.materials.append(material)
    collection.objects.link(obj)
    return obj


def bevel(obj, width, segments=3):
    mod = obj.modifiers.new("Bevel", "BEVEL")
    mod.width = width
    mod.segments = segments
    mod.limit_method = "ANGLE"
    mod.angle_limit = math.radians(40)


def box_into(bm, size, centre):
    matrix = Matrix.Translation(centre) @ Matrix.Diagonal((size[0], size[1], size[2], 1.0))
    bmesh.ops.create_cube(bm, size=1.0, matrix=matrix)


def box(name, size, centre, collection, material, bevel_width):
    bm = bmesh.new()
    box_into(bm, size, centre)
    obj = finish(name, bm, collection, material)
    bevel(obj, bevel_width)
    return obj


def cylinder(name, radius, height, collection, material, bevel_width, segments=48):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segments,
                          radius1=radius, radius2=radius, depth=height,
                          matrix=Matrix.Translation((0, 0, height * 0.5)))
    obj = finish(name, bm, collection, material)
    if bevel_width > 0:
        bevel(obj, bevel_width)
    return obj


def lathe(name, profile, collection, material, steps=32, subdivide=1):
    bm = bmesh.new()
    verts = [bm.verts.new((r, 0.0, z)) for r, z in profile]
    edges = [bm.edges.new((verts[i], verts[i + 1])) for i in range(len(verts) - 1)]
    bmesh.ops.spin(bm, geom=verts + edges, cent=(0, 0, 0), axis=(0, 0, 1),
                   angle=math.tau, steps=steps, use_duplicate=False)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=0.0005)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    obj = finish(name, bm, collection, material)
    if subdivide > 0:
        sub = obj.modifiers.new("Subdivision", "SUBSURF")
        sub.levels = subdivide
        sub.render_levels = subdivide
    return obj


# Stackable pawn: wide foot, waist, flat cap. (radius, height) at full height 0.46, scaled to PAWN_HEIGHT.
PAWN_PROFILE = [
    (0.0, 0.0), (0.10, 0.0), (0.26, 0.0), (0.29, 0.02), (0.29, 0.06), (0.24, 0.10),
    (0.13, 0.17), (0.11, 0.27), (0.14, 0.33), (0.20, 0.37), (0.21, 0.42),
    (0.19, 0.46), (0.08, 0.46), (0.0, 0.46),
]

PIPS = {
    1: [(0, 0)],
    2: [(-1, -1), (1, 1)],
    3: [(-1, -1), (0, 0), (1, 1)],
    4: [(-1, -1), (-1, 1), (1, -1), (1, 1)],
    5: [(-1, -1), (-1, 1), (0, 0), (1, -1), (1, 1)],
    6: [(-1, -1), (-1, 0), (-1, 1), (1, -1), (1, 0), (1, 1)],
}
# Opposite faces add up to seven. (normal, u, v, value)
DIE_FACES = [
    (Vector((0, 0, 1)), Vector((1, 0, 0)), Vector((0, 1, 0)), 6),
    (Vector((0, 0, -1)), Vector((1, 0, 0)), Vector((0, 1, 0)), 1),
    (Vector((0, -1, 0)), Vector((1, 0, 0)), Vector((0, 0, 1)), 3),
    (Vector((0, 1, 0)), Vector((1, 0, 0)), Vector((0, 0, 1)), 4),
    (Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1)), 2),
    (Vector((-1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1)), 5),
]


def build():
    for old in [sc for sc in bpy.data.scenes if sc.name.startswith(SCENE_NAME)]:
        try:
            bpy.data.scenes.remove(old)
        except Exception:
            pass
    scene = bpy.data.scenes.new(SCENE_NAME)
    col = bpy.data.collections.new(SCENE_NAME + " Parts")
    scene.collection.children.link(col)
    mat = bpy.data.materials.new("Kit")

    cylinder("Tile", TILE_RADIUS, TILE_HEIGHT, col, mat, 0.03)
    cylinder("TileRing", RING_RADIUS, RING_HEIGHT, col, mat, 0.012)

    scale_r, scale_z = 0.93, PAWN_HEIGHT / 0.46
    lathe("Pawn", [(r * scale_r, z * scale_z) for r, z in PAWN_PROFILE], col, mat)

    # Player emblems sit on the pawn's cap: a second cue besides colour.
    cylinder("Emblem0", 0.075, 0.02, col, mat, 0.0, segments=24)
    lathe("Emblem1", [(0.045, 0.0), (0.09, 0.0), (0.09, 0.02), (0.045, 0.02), (0.045, 0.0)], col, mat, steps=24, subdivide=0)
    box("Emblem2", (0.13, 0.13, 0.02), (0, 0, 0.01), col, mat, 0.004)
    cylinder("Emblem3", 0.095, 0.02, col, mat, 0.0, segments=3)

    die_body = box("DieBody", (DIE_SIZE, DIE_SIZE, DIE_SIZE), (0, 0, 0), col, mat, DIE_SIZE * 0.14)
    die_body.modifiers["Bevel"].segments = 4
    bm = bmesh.new()
    half, step = DIE_SIZE * 0.5, DIE_SIZE * 0.26
    for normal, u, v, value in DIE_FACES:
        rotation = normal.to_track_quat("Z", "Y").to_matrix().to_4x4()
        for a, b in PIPS[value]:
            position = normal * (half - DIE_SIZE * 0.004) + u * (a * step) + v * (b * step)
            matrix = Matrix.Translation(position) @ rotation @ Matrix.Diagonal((1.0, 1.0, 0.22, 1.0))
            bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=6, radius=DIE_SIZE * 0.085, matrix=matrix)
    finish("DiePips", bm, col, mat)

    box("HomePad", (PAD_SIZE, PAD_SIZE, PAD_HEIGHT), (0, 0, PAD_HEIGHT * 0.5), col, mat, 0.03)

    # Checkpoint gate: two pillars and a lintel.
    bm = bmesh.new()
    box_into(bm, (0.32, 0.32, 1.0), (-1.2, 0, 0.5))
    box_into(bm, (0.32, 0.32, 1.0), (1.2, 0, 0.5))
    box_into(bm, (3.0, 0.4, 0.26), (0, 0, 1.13))
    gate = finish("Gate", bm, col, mat)
    bevel(gate, 0.04)

    # One unit long along Y; Unity stretches and turns it between two spaces.
    box("PathSegment", (0.1, 1.0, 0.04), (0, 0, 0.02), col, mat, 0.008)

    box("Slab", SLAB, (0, 0, -SLAB[2] * 0.5), col, mat, 0.12)
    box("SlabRim", RIM, (0, 0, -SLAB[2] - RIM[2] * 0.5 + 0.03), col, mat, 0.06)
    return scene


def export(scene):
    os.makedirs(os.path.dirname(OUT_FBX), exist_ok=True)
    bpy.context.window.scene = scene
    bpy.ops.export_scene.fbx(
        filepath=OUT_FBX,
        use_selection=False,
        object_types={"MESH"},
        use_mesh_modifiers=True,
        apply_scale_options="FBX_SCALE_UNITS",
        bake_space_transform=True,
        axis_forward="-Z",
        axis_up="Y",
        add_leaf_bones=False,
        bake_anim=False,
    )


def main():
    if os.path.exists(LOG):
        os.remove(LOG)
    log("started")
    scene = build()
    log("built %d objects" % len(scene.objects))
    export(scene)
    log("exported " + OUT_FBX + " (%d bytes)" % os.path.getsize(OUT_FBX))
    bpy.data.libraries.write(OUT_BLEND, {scene}, fake_user=True)
    log("saved " + OUT_BLEND)
    log("done")


try:
    main()
except Exception:
    log("ERROR\n" + traceback.format_exc())
    raise
