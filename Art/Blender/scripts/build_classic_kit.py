"""
Classic kit of parts, v2 (adds the floating-island environment pieces).

Builds every model the Classic board needs as separate, centred meshes (tile, ring, pawn, emblems, die,
home pad, gate, path segment, slab, island, rocks, tree, cloud) and exports them to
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
import random
import traceback

import bmesh
import bpy
from mathutils import Matrix, Vector

ROOT = r"D:\Project25"
LOG = os.path.join(ROOT, "Art", "Blender", "scripts", "build_classic_kit.log")
OUT_FBX = os.path.join(ROOT, "Game", "Project25", "Assets", "_Project", "Resources", "Classic", "ClassicKit.fbx")
OUT_BLEND = os.path.join(ROOT, "Art", "Blender", "classic_kit_v2.blend")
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


def finish(name, bm, collection, material, smooth=True):
    mesh = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    for poly in mesh.polygons:
        poly.use_smooth = smooth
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


def roughen(bm, amount, seed):
    """Pushes every vertex a little, the same way each run, for a chunky hand-cut look."""
    rng = random.Random(seed)
    for v in bm.verts:
        v.co.x += rng.uniform(-amount, amount)
        v.co.y += rng.uniform(-amount, amount)
        v.co.z += rng.uniform(-amount, amount) * 0.6


def build_environment(col, mat):
    # Ground the board sits on: a wide plate whose top meets the underside of the board's rim.
    plate_top = -(SLAB[2] + RIM[2]) + 0.03
    plate = (9.6, 17.6, 0.6)
    box("IslandTop", plate, (0, 0, plate_top - plate[2] * 0.5), col, mat, 0.22)

    # Underside: a faceted rock tapering to a point, as if torn from the ground.
    bm = bmesh.new()
    depth = 6.5
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=True, segments=12, radius1=0.22, radius2=1.0, depth=depth,
                          matrix=Matrix.Translation((0, 0, plate_top - plate[2] - depth * 0.5 + 0.05)))
    top_z = plate_top - plate[2] + 0.05
    for v in bm.verts:
        # Stretch the round cone into the island's oblong footprint, widest at the top.
        v.co.x *= plate[0] * 0.5 * 0.98
        v.co.y *= plate[1] * 0.5 * 0.98
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=2, use_grid_fill=True)
    for v in bm.verts:
        v.select = v.co.z < top_z - 0.2
    rng = random.Random(7)
    for v in bm.verts:
        if v.co.z < top_z - 0.2:
            v.co.x += rng.uniform(-0.35, 0.35)
            v.co.y += rng.uniform(-0.35, 0.35)
            v.co.z += rng.uniform(-0.3, 0.3)
    finish("IslandRock", bm, col, mat, smooth=False)

    # Boulder, about one unit across, sitting on Z = 0.
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=0.5, matrix=Matrix.Translation((0, 0, 0.32)) @ Matrix.Diagonal((1.0, 0.85, 0.7, 1.0)))
    roughen(bm, 0.07, 3)
    finish("Rock", bm, col, mat, smooth=False)

    # Tree: faceted crown on a short trunk, two parts so each takes one colour.
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=True, segments=8, radius1=0.48, radius2=0.0, depth=0.8, matrix=Matrix.Translation((0, 0, 0.72)))
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=True, segments=8, radius1=0.36, radius2=0.0, depth=0.7, matrix=Matrix.Translation((0, 0, 1.18)))
    finish("TreeTop", bm, col, mat, smooth=False)
    cylinder("TreeTrunk", 0.09, 0.4, col, mat, 0.0, segments=8)

    # Cloud: a few soft blobs, about three units wide, centred on its origin.
    bm = bmesh.new()
    for cx, cy, radius in ((0.0, 0.0, 0.9), (0.95, 0.1, 0.65), (-0.9, -0.05, 0.7), (0.3, 0.45, 0.6), (-0.3, -0.4, 0.55)):
        bmesh.ops.create_uvsphere(bm, u_segments=14, v_segments=8, radius=radius,
                                  matrix=Matrix.Translation((cx, cy, 0)) @ Matrix.Diagonal((1.0, 1.0, 0.5, 1.0)))
    finish("Cloud", bm, col, mat)


PART_NAMES = {
    "Tile", "TileRing", "Pawn", "Emblem0", "Emblem1", "Emblem2", "Emblem3", "DieBody", "DiePips", "HomePad",
    "Gate", "PathSegment", "Slab", "SlabRim", "IslandTop", "IslandRock", "Rock", "TreeTop", "TreeTrunk", "Cloud",
}


def remove_previous_kit():
    """Deletes what earlier runs of this script made, so new objects keep their exact names
    (Blender would otherwise call them "Pawn.001" and Unity would not find them)."""
    for obj in list(bpy.data.objects):
        if obj.name.split(".")[0] not in PART_NAMES:
            continue
        scenes = list(obj.users_scene)
        if any(not sc.name.startswith(SCENE_NAME) for sc in scenes):
            continue  # same name, but it lives in someone else's scene: leave it alone
        mesh = obj.data
        bpy.data.objects.remove(obj, do_unlink=True)
        if mesh is not None and mesh.users == 0:
            bpy.data.meshes.remove(mesh)
    for old in [sc for sc in bpy.data.scenes if sc.name.startswith(SCENE_NAME)]:
        try:
            bpy.data.scenes.remove(old)
        except Exception:
            pass
    for col in list(bpy.data.collections):
        if col.name.startswith(SCENE_NAME) and col.users == 0:
            bpy.data.collections.remove(col)


def build():
    remove_previous_kit()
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
    build_environment(col, mat)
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
    renamed = [o.name for o in scene.objects if "." in o.name]
    if renamed:
        raise RuntimeError("Objects were renamed by Blender and Unity will not find them: " + ", ".join(renamed))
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
