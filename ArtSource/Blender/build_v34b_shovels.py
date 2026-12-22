#!/usr/bin/env python3
"""Build realistic PBR props for EmberIsle v34b (Wave 2 — 9 FBXs):
- PROP_SoilClod.fbx, PROP_GravelPile.fbx
- 7 Shovels: WoodShovel, FlintShovel, CopperShovel, BronzeShovel, SteelShovel, GoldShovel, ObsidianShovel
All Y-up (axis_forward='-Z', axis_up='Y'), Origin (0,0,0) @ palm grip center, shaft Ø 0.032m.
"""

from __future__ import annotations

import math
import os
import sys
import bpy
import bmesh
from mathutils import Euler, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from batch3_common import (
    ART_OUT,
    add_cylinder,
    add_ellipsoid,
    add_swept_tube,
    mat_slot,
    reset_scene,
)


def unwrap_box_uvs(obj: bpy.types.Object, scale: float = 2.6) -> None:
    me = obj.data
    uv_layer = me.uv_layers.active or me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        n = poly.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            if az >= ax and az >= ay:
                uv_layer.data[li].uv = (co.x * scale, co.y * scale)
            elif ax >= ay:
                uv_layer.data[li].uv = (co.y * scale, co.z * scale)
            else:
                uv_layer.data[li].uv = (co.x * scale, co.z * scale)


def cyl_between(bm: bmesh.types.BMesh, p0: Vector, p1: Vector, r1: float, r2: float, segs: int, mat_idx: int) -> None:
    d = p1 - p0
    length = d.length
    if length < 1e-6:
        return
    center = (p0 + p1) * 0.5
    q = Vector((0.0, 0.0, 1.0)).rotation_difference(d.normalized())
    add_cylinder(bm, center, r1, r2, length, q.to_euler(), mat_idx, segs=segs, smooth=True)


def tube(bm: bmesh.types.BMesh, pts: list[Vector], radii: list[float], segs: int, mat_idx: int, cap_ends: bool = True) -> None:
    add_swept_tube(bm, pts, radii, radii, mat_idx, segs=segs, smooth=True, cap_ends=cap_ends)


def finalize_and_export(name: str, bm: bmesh.types.BMesh, mats: list[str], uv_scale: float = 3.0) -> int:
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(obj)
    for m_name in mats:
        mat_slot(obj, m_name)
    unwrap_box_uvs(obj, scale=uv_scale)
    for p in obj.data.polygons:
        p.use_smooth = True

    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    os.makedirs(ART_OUT, exist_ok=True)
    out_path = os.path.join(ART_OUT, f"{name}.fbx")
    tris = sum(max(0, len(p.vertices) - 2) for p in obj.data.polygons)
    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=True,
        object_types={"MESH"},
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        mesh_smooth_type="FACE",
    )
    print(f"[build_v34b_shovels] Exported {name}.fbx ({tris} tris)")
    return tris


def build_soil_clod() -> int:
    reset_scene()
    bm = bmesh.new()
    # Irregular organic rich loam mound with secondary chunks, pebble & tiny rootlet
    add_ellipsoid(bm, Vector((0.0, 0.0, 0.0)), Vector((0.105, 0.092, 0.070)), Euler((0.12, -0.1, 0.3)), 0, subdiv=2)
    add_ellipsoid(bm, Vector((0.055, 0.032, -0.015)), Vector((0.058, 0.052, 0.045)), Euler((0.2, 0.3, 0.1)), 0, subdiv=2)
    add_ellipsoid(bm, Vector((-0.052, -0.028, 0.010)), Vector((0.050, 0.048, 0.042)), Euler((-0.15, 0.2, 0.4)), 0, subdiv=2)
    add_ellipsoid(bm, Vector((0.012, -0.048, 0.036)), Vector((0.036, 0.032, 0.028)), Euler((0.1, -0.25, 0.2)), 1, subdiv=2)
    # Embedded pebble
    add_ellipsoid(bm, Vector((-0.034, 0.042, 0.028)), Vector((0.024, 0.019, 0.016)), Euler((0.3, 0.1, -0.2)), 2, subdiv=1)
    # Rootlet strand
    tube(bm, [Vector((0.01, 0.0, 0.055)), Vector((0.038, 0.018, 0.082)), Vector((0.056, 0.040, 0.096))], [0.005, 0.0038, 0.002], 6, 3)
    return finalize_and_export("PROP_SoilClod", bm, ["Mat_PBR_SoilWet", "Mat_PBR_ForestFloor", "Mat_PBR_StoneFlint", "Mat_PBR_BarkPine"])


def build_gravel_pile() -> int:
    reset_scene()
    bm = bmesh.new()
    pebbles = [
        (0.0, 0.0, 0.015, 0.056, 0.048, 0.038, 0),
        (0.058, 0.022, -0.008, 0.046, 0.038, 0.032, 1),
        (-0.055, 0.018, -0.010, 0.048, 0.042, 0.030, 0),
        (0.025, -0.052, -0.012, 0.044, 0.036, 0.028, 2),
        (-0.032, -0.045, 0.012, 0.040, 0.034, 0.028, 1),
        (0.042, 0.054, -0.014, 0.036, 0.030, 0.025, 2),
        (-0.044, 0.055, 0.014, 0.032, 0.028, 0.024, 0),
        (0.008, 0.012, 0.048, 0.036, 0.030, 0.022, 1),
        (0.072, -0.022, -0.018, 0.030, 0.026, 0.020, 0),
        (-0.070, -0.016, -0.020, 0.032, 0.025, 0.022, 2),
    ]
    for idx, (x, y, z, rx, ry, rz, mi) in enumerate(pebbles):
        add_ellipsoid(bm, Vector((x, y, z)), Vector((rx, ry, rz)), Euler((idx * 0.4, idx * 0.25, idx * 0.6)), mi, subdiv=1)
    return finalize_and_export("PROP_GravelPile", bm, ["Mat_PBR_StoneFlint", "Mat_PBR_StoneNeutral", "Mat_PBR_SoilWet"])


def add_curved_spade_blade(bm: bmesh.types.BMesh, mat_idx: int, z_base: float, blade_len: float, half_w: float, thickness: float) -> None:
    rows = 7
    cols = 7
    top_grid = []
    bot_grid = []
    for r in range(rows):
        u = r / (rows - 1)
        z = z_base + blade_len * u
        width_scale = 1.0 if u < 0.45 else math.cos(((u - 0.45) / 0.55) * math.pi * 0.48)
        w = half_w * max(0.08, width_scale)
        t_row = []
        b_row = []
        for c in range(cols):
            v = (c / (cols - 1)) * 2.0 - 1.0
            x = v * w
            # Dish concavity along width + subtle spine ridge at center
            cup = (v * v) * 0.024 * (1.0 - 0.35 * u)
            spine = math.exp(-v * v * 16.0) * 0.008 * (1.0 - u)
            y_front = cup - u * 0.020 - spine
            th = thickness * (1.0 - 0.65 * u)
            t_row.append(bm.verts.new(Vector((x, y_front, z))))
            b_row.append(bm.verts.new(Vector((x, y_front + th, z))))
        top_grid.append(t_row)
        bot_grid.append(b_row)

    for r in range(rows - 1):
        for c in range(cols - 1):
            f1 = bm.faces.new((top_grid[r][c], top_grid[r][c + 1], top_grid[r + 1][c + 1], top_grid[r + 1][c]))
            f1.material_index = mat_idx
            f2 = bm.faces.new((bot_grid[r][c], bot_grid[r + 1][c], bot_grid[r + 1][c + 1], bot_grid[r][c + 1]))
            f2.material_index = mat_idx
    # Stitch outer rim
    for r in range(rows - 1):
        f_l = bm.faces.new((top_grid[r][0], top_grid[r + 1][0], bot_grid[r + 1][0], bot_grid[r][0]))
        f_l.material_index = mat_idx
        f_r = bm.faces.new((top_grid[r][-1], bot_grid[r][-1], bot_grid[r + 1][-1], top_grid[r + 1][-1]))
        f_r.material_index = mat_idx
    for c in range(cols - 1):
        f_b = bm.faces.new((top_grid[0][c], bot_grid[0][c], bot_grid[0][c + 1], top_grid[0][c + 1]))
        f_b.material_index = mat_idx
        f_t = bm.faces.new((top_grid[-1][c], top_grid[-1][c + 1], bot_grid[-1][c + 1], bot_grid[-1][c]))
        f_t.material_index = mat_idx


def build_shovel(item_id: str, blade_mat: str, shaft_mat: str, collar_mat: str, blade_len: float, half_w: float) -> int:
    reset_scene()
    bm = bmesh.new()
    # Shaft Ø 0.032m centered at palm grip (0,0,0), extends down to D-handle (-0.42m) & up to spade socket (+0.48m)
    cyl_between(bm, Vector((0.0, 0.0, -0.34)), Vector((0.0, 0.0, 0.44)), 0.0160, 0.0155, 12, 0)
    # Leather palm grip wrap centered right at origin (0,0,0)
    cyl_between(bm, Vector((0.0, 0.0, -0.095)), Vector((0.0, 0.0, 0.095)), 0.0172, 0.0172, 12, 3)
    # Rear T-bar / D-grip pommel
    cyl_between(bm, Vector((-0.068, 0.0, -0.355)), Vector((0.068, 0.0, -0.355)), 0.0145, 0.0145, 10, 0)
    # Socket collar joining shaft to spade blade
    cyl_between(bm, Vector((0.0, 0.0, 0.39)), Vector((0.0, -0.008, 0.50)), 0.0205, 0.0175, 12, 2)
    # Rolled shoulder footrest
    cyl_between(bm, Vector((-half_w * 0.92, 0.018, 0.468)), Vector((half_w * 0.92, 0.018, 0.468)), 0.011, 0.011, 10, 1)
    # Curved dish spade blade
    add_curved_spade_blade(bm, 1, 0.465, blade_len, half_w, 0.011)

    return finalize_and_export(f"PROP_{item_id}", bm, [shaft_mat, blade_mat, collar_mat, "Mat_PBR_LeatherFabric"])


def main() -> int:
    total = 0
    total += build_soil_clod()
    total += build_gravel_pile()
    specs = [
        ("WoodShovel", "Mat_PBR_BarkPine", "Mat_PBR_WoodTimber", "Mat_PBR_DryGrassStraw", 0.28, 0.115),
        ("FlintShovel", "Mat_PBR_StoneFlint", "Mat_PBR_WoodTimber", "Mat_PBR_DryGrassStraw", 0.29, 0.118),
        ("CopperShovel", "Mat_PBR_MetalCopper", "Mat_PBR_WoodTimber", "Mat_PBR_MetalBronze", 0.30, 0.122),
        ("BronzeShovel", "Mat_PBR_MetalBronze", "Mat_PBR_WoodTimber", "Mat_PBR_MetalCopper", 0.31, 0.125),
        ("SteelShovel", "Mat_PBR_MetalSteel", "Mat_PBR_WoodTimber", "Mat_PBR_IronForged", 0.32, 0.130),
        ("GoldShovel", "Mat_PBR_MetalGold", "Mat_PBR_WoodTimber", "Mat_PBR_MetalBronze", 0.31, 0.128),
        ("ObsidianShovel", "Mat_PBR_ObsidianGlass", "Mat_PBR_WoodTimber", "Mat_PBR_MetalSilver", 0.33, 0.132),
    ]
    for args in specs:
        total += build_shovel(*args)
    print(f"[build_v34b_shovels] DONE — 9 FBX props exported ({total} total tris).")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
