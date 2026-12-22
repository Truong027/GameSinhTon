#!/usr/bin/env python3
"""Build all 55 remaining realistic PBR FBX props for EmberIsle Wave 3 (v34c):
- 5 Shears   (Copper, Bronze, Iron, Steel, Obsidian)
- 6 Sickles  (Flint, Copper, Bronze, Iron, Steel, Obsidian)
- 6 Hoes     (Wood, Flint, Bronze, Iron, Steel, Obsidian)
- 6 Hammers  (WoodMallet, Flint, Copper, Bronze, Steel, Obsidian)
- 6 Saws     (Flint, Copper, Bronze, Iron, Steel, Obsidian)
- 6 Chisels  (Flint, Copper, Bronze, Iron, Steel, Obsidian)
- 5 Axes     (Bronze, Silver, Gold, Obsidian, Crystal)
- 5 Pickaxes (Bronze, Silver, Gold, Obsidian, Crystal)
- 4 Fishing Rods (Bamboo, Reinforced, Carbon, Crystal) — exact tip Blender (0,-0.32,0.88) -> Unity (0,+0.88,+0.32)
- 6 Fishing Baits & Lures (EarthwormBait, BerryLure, ShrimpBait, GlowWormLure, SpinnerLure, AbyssalCrystalLure)

All exported Y-up (axis_forward='-Z', axis_up='Y'), Origin (0,0,0) @ palm grip center, shaft Ø 0.030-0.036 m.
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
    add_beveled_box,
    add_cylinder,
    add_ellipsoid,
    add_swept_tube,
    mat_slot,
    reset_scene,
)


def unwrap_box_uvs(obj: bpy.types.Object, scale: float = 2.8) -> None:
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


def box(bm: bmesh.types.BMesh, center: Vector, size: Vector, rot: Euler, mat_idx: int, bevel: float = 0.004) -> None:
    add_beveled_box(bm, center, size, rot, bevel, mat_idx)


def add_blade_ribbon(bm: bmesh.types.BMesh, pts: list[Vector], widths: list[float], thickness: float, mat_idx: int) -> None:
    rings = []
    for i, p in enumerate(pts):
        if i == 0:
            tangent = (pts[1] - pts[0]).normalized()
        elif i == len(pts) - 1:
            tangent = (pts[-1] - pts[-2]).normalized()
        else:
            tangent = (pts[i + 1] - pts[i - 1]).normalized()
        side = tangent.cross(Vector((0.0, 1.0, 0.0)))
        if side.length < 1e-4:
            side = tangent.cross(Vector((1.0, 0.0, 0.0)))
        side.normalize()
        normal = side.cross(tangent).normalized()
        w = widths[i] * 0.5
        t = thickness * (0.35 + 0.65 * (1.0 - i / max(1, len(pts) - 1)))
        rings.append((
            bm.verts.new(p - side * w),
            bm.verts.new(p + normal * t),
            bm.verts.new(p + side * w),
            bm.verts.new(p - normal * t),
        ))
    for i in range(len(rings) - 1):
        a, b = rings[i], rings[i + 1]
        for k in range(4):
            kn = (k + 1) % 4
            f = bm.faces.new((a[k], a[kn], b[kn], b[k]))
            f.material_index = mat_idx
    bm.faces.new((rings[0][3], rings[0][2], rings[0][1], rings[0][0])).material_index = mat_idx
    bm.faces.new((rings[-1][0], rings[-1][1], rings[-1][2], rings[-1][3])).material_index = mat_idx


def export_prop(name: str, bm: bmesh.types.BMesh, mats: list[str], uv_scale: float = 3.0) -> int:
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(obj)
    for m in mats:
        mat_slot(obj, m)
    unwrap_box_uvs(obj, scale=uv_scale)
    for p in obj.data.polygons:
        p.use_smooth = True

    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    os.makedirs(ART_OUT, exist_ok=True)
    path = os.path.join(ART_OUT, f"{name}.fbx")
    tris = sum(max(0, len(p.vertices) - 2) for p in obj.data.polygons)
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"MESH"},
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        mesh_smooth_type="FACE",
    )
    return tris


def build_shears(item_id: str, blade_mat: str, trim_mat: str) -> int:
    reset_scene()
    bm = bmesh.new()
    tube(bm, [Vector((-0.016, 0.0, -0.10)), Vector((-0.014, 0.0, 0.0)), Vector((-0.008, 0.0, 0.088))], [0.012, 0.0135, 0.012], 10, 0)
    tube(bm, [Vector((0.016, 0.0, -0.10)), Vector((0.014, 0.0, 0.0)), Vector((0.008, 0.0, 0.088))], [0.012, 0.0135, 0.012], 10, 0)
    cyl_between(bm, Vector((-0.014, 0.0, -0.055)), Vector((-0.013, 0.0, 0.055)), 0.0145, 0.0145, 10, 1)
    cyl_between(bm, Vector((0.014, 0.0, -0.055)), Vector((0.013, 0.0, 0.055)), 0.0145, 0.0145, 10, 1)
    tube(bm, [Vector((-0.016, 0.0, -0.10)), Vector((-0.022, 0.0, -0.14)), Vector((0.0, 0.0, -0.168)), Vector((0.022, 0.0, -0.14)), Vector((0.016, 0.0, -0.10))], [0.007] * 5, 8, 3, False)
    cyl_between(bm, Vector((0.0, -0.014, 0.096)), Vector((0.0, 0.014, 0.096)), 0.011, 0.011, 10, 3)
    add_blade_ribbon(bm, [Vector((-0.007, -0.003, 0.082)), Vector((-0.020, -0.004, 0.148)), Vector((-0.028, -0.004, 0.220)), Vector((-0.022, -0.004, 0.285))], [0.030, 0.034, 0.023, 0.005], 0.008, 2)
    add_blade_ribbon(bm, [Vector((0.007, 0.003, 0.082)), Vector((0.020, 0.004, 0.148)), Vector((0.028, 0.004, 0.220)), Vector((0.022, 0.004, 0.285))], [0.030, 0.034, 0.023, 0.005], 0.008, 2)
    return export_prop(f"PROP_{item_id}", bm, ["Mat_PBR_WoodTimber", "Mat_PBR_LeatherFabric", blade_mat, trim_mat])


def build_sickle(item_id: str, blade_mat: str, collar_mat: str) -> int:
    reset_scene()
    bm = bmesh.new()
    tube(bm, [Vector((0.0, 0.0, -0.11)), Vector((0.0, 0.0, -0.02)), Vector((0.0, 0.0, 0.06)), Vector((0.0, -0.008, 0.14)), Vector((0.0, -0.016, 0.20))], [0.018, 0.016, 0.0162, 0.0175, 0.016], 12, 0)
    cyl_between(bm, Vector((0.0, 0.0, -0.055)), Vector((0.0, 0.0, 0.055)), 0.0172, 0.0172, 12, 3)
    cyl_between(bm, Vector((0.0, -0.014, 0.175)), Vector((0.0, -0.017, 0.215)), 0.020, 0.019, 12, 1)
    pts, ws = [], []
    for i in range(12):
        u = i / 11.0
        ang = u * math.pi * 0.94
        pts.append(Vector((0.0, -0.016 - 0.15 * math.sin(ang) * 1.16 - u * 0.036, 0.19 + (1.0 - math.cos(ang)) * 0.132)))
        ws.append(0.036 * (1.0 - 0.72 * (u ** 1.35)) + 0.006)
    add_blade_ribbon(bm, pts, ws, 0.009, 2)
    return export_prop(f"PROP_{item_id}", bm, ["Mat_PBR_WoodTimber", collar_mat, blade_mat, "Mat_PBR_LeatherFabric"])


def build_hoe(item_id: str, blade_mat: str, collar_mat: str) -> int:
    reset_scene()
    bm = bmesh.new()
    # Long handle Ø 0.032m centered at palm (0,0,0)
    cyl_between(bm, Vector((0.0, 0.0, -0.36)), Vector((0.0, 0.0, 0.56)), 0.0160, 0.0155, 12, 0)
    cyl_between(bm, Vector((0.0, 0.0, -0.09)), Vector((0.0, 0.0, 0.09)), 0.0172, 0.0172, 12, 3)
    # Head collar
    cyl_between(bm, Vector((0.0, 0.0, 0.50)), Vector((0.0, 0.0, 0.585)), 0.0215, 0.0195, 12, 1)
    # Angled hoe tang & flat garden blade projecting forward (-Y Blender -> +Z Unity)
    box(bm, Vector((0.0, -0.095, 0.542)), Vector((0.155, 0.175, 0.016)), Euler((math.radians(68), 0.0, 0.0)), 2, bevel=0.003)
    box(bm, Vector((0.0, -0.045, 0.558)), Vector((0.042, 0.085, 0.022)), Euler((math.radians(15), 0.0, 0.0)), 1, bevel=0.003)
    return export_prop(f"PROP_{item_id}", bm, ["Mat_PBR_WoodTimber", collar_mat, blade_mat, "Mat_PBR_LeatherFabric"])


def build_hammer(item_id: str, head_mat: str, collar_mat: str, is_mallet: bool = False) -> int:
    reset_scene()
    bm = bmesh.new()
    cyl_between(bm, Vector((0.0, 0.0, -0.18)), Vector((0.0, 0.0, 0.36)), 0.0165, 0.0155, 12, 0)
    cyl_between(bm, Vector((0.0, 0.0, -0.085)), Vector((0.0, 0.0, 0.085)), 0.0178, 0.0178, 12, 3)
    if is_mallet:
        cyl_between(bm, Vector((0.0, -0.115, 0.34)), Vector((0.0, 0.115, 0.34)), 0.056, 0.056, 16, 2)
        cyl_between(bm, Vector((0.0, -0.120, 0.34)), Vector((0.0, -0.105, 0.34)), 0.059, 0.059, 16, 1)
        cyl_between(bm, Vector((0.0, 0.105, 0.34)), Vector((0.0, 0.120, 0.34)), 0.059, 0.059, 16, 1)
    else:
        box(bm, Vector((0.0, 0.0, 0.34)), Vector((0.074, 0.215, 0.068)), Euler((0.0, 0.0, 0.0)), 2, bevel=0.008)
        cyl_between(bm, Vector((0.0, -0.118, 0.34)), Vector((0.0, -0.095, 0.34)), 0.036, 0.032, 12, 1)
        box(bm, Vector((0.0, 0.112, 0.34)), Vector((0.066, 0.048, 0.022)), Euler((0.0, 0.0, 0.0)), 2, bevel=0.004)
    return export_prop(f"PROP_{item_id}", bm, ["Mat_PBR_WoodTimber", collar_mat, head_mat, "Mat_PBR_LeatherFabric"])


def build_saw(item_id: str, blade_mat: str, rivet_mat: str) -> int:
    reset_scene()
    bm = bmesh.new()
    # Ergonomic D-grip handle centered at (0,0,0)
    tube(bm, [Vector((0.0, 0.04, -0.065)), Vector((0.0, 0.015, 0.0)), Vector((0.0, 0.045, 0.068))], [0.018, 0.017, 0.019], 10, 0)
    box(bm, Vector((0.0, 0.095, 0.0)), Vector((0.026, 0.095, 0.145)), Euler((0.0, 0.0, 0.0)), 0, bevel=0.008)
    # 3 Brass/metal mounting rivets
    for rz in (-0.035, 0.0, 0.035):
        cyl_between(bm, Vector((-0.016, 0.055, rz)), Vector((0.016, 0.055, rz)), 0.006, 0.006, 8, 1)
    # Tapered steel saw plate extending forward (-Y Blender -> +Z Unity)
    add_blade_ribbon(
        bm,
        [Vector((0.0, -0.02, 0.01)), Vector((0.0, -0.18, 0.015)), Vector((0.0, -0.34, 0.012)), Vector((0.0, -0.49, 0.005))],
        [0.105, 0.092, 0.072, 0.044],
        0.0065,
        2,
    )
    # Sculpted serrated teeth along cutting edge
    for i in range(11):
        ty = -0.06 - i * 0.038
        box(bm, Vector((0.0, ty, -0.042 + i * 0.0018)), Vector((0.005, 0.020, 0.018)), Euler((math.radians(38), 0.0, 0.0)), 2, bevel=0.001)
    return export_prop(f"PROP_{item_id}", bm, ["Mat_PBR_WoodTimber", rivet_mat, blade_mat])


def build_chisel(item_id: str, blade_mat: str, ferrule_mat: str) -> int:
    reset_scene()
    bm = bmesh.new()
    # Turned wooden mallet-head handle centered @ origin (0,0,0)
    cyl_between(bm, Vector((0.0, 0.0, -0.145)), Vector((0.0, 0.0, 0.085)), 0.0175, 0.0160, 12, 0)
    cyl_between(bm, Vector((0.0, 0.0, -0.155)), Vector((0.0, 0.0, -0.135)), 0.0190, 0.0180, 12, 1)
    cyl_between(bm, Vector((0.0, 0.0, 0.072)), Vector((0.0, 0.0, 0.102)), 0.0180, 0.0150, 12, 1)
    # Forged shank tapering into flat beveled chisel blade
    cyl_between(bm, Vector((0.0, 0.0, 0.100)), Vector((0.0, 0.0, 0.195)), 0.0105, 0.0105, 8, 2)
    box(bm, Vector((0.0, 0.0, 0.255)), Vector((0.032, 0.010, 0.125)), Euler((0.0, 0.0, 0.0)), 2, bevel=0.002)
    return export_prop(f"PROP_{item_id}", bm, ["Mat_PBR_WoodTimber", ferrule_mat, blade_mat])


def build_axe(item_id: str, head_mat: str, collar_mat: str) -> int:
    reset_scene()
    bm = bmesh.new()
    tube(bm, [Vector((0.0, 0.0, -0.28)), Vector((0.0, 0.01, -0.08)), Vector((0.0, 0.0, 0.08)), Vector((0.0, -0.015, 0.34)), Vector((0.0, -0.01, 0.50))], [0.019, 0.0165, 0.0160, 0.0172, 0.0185], 12, 0)
    cyl_between(bm, Vector((0.0, 0.0, -0.08)), Vector((0.0, 0.0, 0.08)), 0.0172, 0.0172, 12, 3)
    box(bm, Vector((0.0, -0.015, 0.43)), Vector((0.044, 0.072, 0.088)), Euler((0.0, 0.0, 0.0)), 1, bevel=0.005)
    # Swept curved felling axe bit pointing forward (-Y Blender -> +Z Unity)
    add_blade_ribbon(bm, [Vector((0.0, -0.03, 0.43)), Vector((0.0, -0.10, 0.425)), Vector((0.0, -0.17, 0.415)), Vector((0.0, -0.215, 0.405))], [0.068, 0.095, 0.128, 0.148], 0.024, 2)
    box(bm, Vector((0.0, 0.042, 0.432)), Vector((0.038, 0.046, 0.056)), Euler((0.0, 0.0, 0.0)), 2, bevel=0.005)
    return export_prop(f"PROP_{item_id}", bm, ["Mat_PBR_WoodTimber", collar_mat, head_mat, "Mat_PBR_LeatherFabric"])


def build_pickaxe(item_id: str, head_mat: str, collar_mat: str) -> int:
    reset_scene()
    bm = bmesh.new()
    cyl_between(bm, Vector((0.0, 0.0, -0.28)), Vector((0.0, 0.0, 0.52)), 0.0170, 0.0160, 12, 0)
    cyl_between(bm, Vector((0.0, 0.0, -0.085)), Vector((0.0, 0.0, 0.085)), 0.0180, 0.0180, 12, 3)
    box(bm, Vector((0.0, 0.0, 0.45)), Vector((0.052, 0.088, 0.072)), Euler((0.0, 0.0, 0.0)), 1, bevel=0.006)
    # Curved twin tapered spikes
    tube(bm, [Vector((0.0, -0.02, 0.45)), Vector((0.0, -0.12, 0.435)), Vector((0.0, -0.22, 0.395)), Vector((0.0, -0.295, 0.340))], [0.026, 0.020, 0.012, 0.004], 8, 2)
    tube(bm, [Vector((0.0, 0.02, 0.45)), Vector((0.0, 0.12, 0.435)), Vector((0.0, 0.22, 0.395)), Vector((0.0, 0.285, 0.345))], [0.026, 0.020, 0.012, 0.004], 8, 2)
    return export_prop(f"PROP_{item_id}", bm, ["Mat_PBR_WoodTimber", collar_mat, head_mat, "Mat_PBR_LeatherFabric"])


def build_fishing_rod(item_id: str, blank_mat: str, reel_mat: str, grip_mat: str) -> int:
    reset_scene()
    bm = bmesh.new()
    # Exact tip matches RodTipSocket: Blender (0, -0.32, 0.88) -> Unity (0, +0.88, +0.32)
    pts = [
        Vector((0.0, 0.06, -0.18)),
        Vector((0.0, 0.0, 0.0)),
        Vector((0.0, -0.05, 0.22)),
        Vector((0.0, -0.11, 0.44)),
        Vector((0.0, -0.20, 0.66)),
        Vector((0.0, -0.32, 0.88)),
    ]
    radii = [0.0170, 0.0155, 0.0125, 0.0096, 0.0070, 0.0042]
    tube(bm, pts, radii, 10, 0)
    # Grip wrap centered at (0,0,0)
    cyl_between(bm, Vector((0.0, 0.035, -0.11)), Vector((0.0, -0.028, 0.11)), 0.0175, 0.0168, 12, 2)
    # Spinning reel mounted forward of grip
    cyl_between(bm, Vector((-0.022, -0.062, 0.115)), Vector((0.022, -0.062, 0.115)), 0.030, 0.030, 14, 1)
    cyl_between(bm, Vector((0.022, -0.062, 0.115)), Vector((0.055, -0.062, 0.115)), 0.007, 0.007, 8, 1)
    cyl_between(bm, Vector((0.055, -0.088, 0.115)), Vector((0.055, -0.036, 0.115)), 0.008, 0.008, 8, 2)
    # 3 Line guide rings
    for idx in (2, 3, 4):
        p = pts[idx]
        cyl_between(bm, p + Vector((-0.004, -0.016, 0.0)), p + Vector((0.004, -0.016, 0.0)), 0.011, 0.011, 10, 1)
    return export_prop(f"PROP_{item_id}", bm, [blank_mat, reel_mat, grip_mat])


def build_bait(item_id: str, main_mat: str, accent_mat: str, kind: str) -> int:
    reset_scene()
    bm = bmesh.new()
    if kind == "worm":
        tube(bm, [Vector((-0.06, 0.0, 0.0)), Vector((-0.025, 0.020, 0.010)), Vector((0.018, -0.018, 0.005)), Vector((0.058, 0.012, -0.004))], [0.011, 0.012, 0.011, 0.007], 8, 0)
        tube(bm, [Vector((-0.04, -0.025, 0.012)), Vector((0.0, -0.005, 0.024)), Vector((0.04, -0.028, 0.014))], [0.009, 0.010, 0.007], 8, 1)
    elif kind == "shrimp":
        tube(bm, [Vector((0.0, 0.055, 0.0)), Vector((0.0, 0.01, 0.018)), Vector((0.0, -0.042, 0.004)), Vector((0.0, -0.072, -0.022))], [0.018, 0.022, 0.015, 0.006], 10, 0)
        add_ellipsoid(bm, Vector((0.0, 0.065, 0.006)), Vector((0.018, 0.022, 0.016)), Euler((0.0, 0.0, 0.0)), 1, subdiv=1)
    elif kind == "berry":
        add_ellipsoid(bm, Vector((0.0, 0.0, 0.0)), Vector((0.040, 0.040, 0.036)), Euler((0.0, 0.0, 0.0)), 0, subdiv=2)
        cyl_between(bm, Vector((0.0, 0.0, -0.058)), Vector((0.0, 0.0, -0.032)), 0.008, 0.006, 8, 1)
        tube(bm, [Vector((0.0, 0.0, -0.058)), Vector((0.024, 0.0, -0.078)), Vector((0.038, 0.0, -0.052))], [0.004] * 3, 6, 1)
    elif kind == "spinner":
        cyl_between(bm, Vector((0.0, 0.0, -0.055)), Vector((0.0, 0.0, 0.055)), 0.008, 0.008, 8, 1)
        add_ellipsoid(bm, Vector((0.026, 0.0, 0.010)), Vector((0.022, 0.006, 0.042)), Euler((0.2, 0.4, 0.0)), 0, subdiv=1)
        add_ellipsoid(bm, Vector((0.0, 0.0, -0.045)), Vector((0.016, 0.016, 0.018)), Euler((0.0, 0.0, 0.0)), 1, subdiv=1)
    else: # crystal lure
        cyl_between(bm, Vector((0.0, 0.0, -0.068)), Vector((0.0, 0.0, 0.068)), 0.026, 0.006, 6, 0)
        cyl_between(bm, Vector((0.0, 0.0, 0.068)), Vector((0.0, 0.0, 0.012)), 0.006, 0.026, 6, 0)
        cyl_between(bm, Vector((0.0, 0.0, -0.088)), Vector((0.0, 0.0, -0.060)), 0.012, 0.012, 8, 1)
    return export_prop(f"PROP_{item_id}", bm, [main_mat, accent_mat])


def main() -> int:
    total = 0
    count = 0
    def run(tris: int) -> None:
        nonlocal total, count
        total += tris
        count += 1

    # 5 Shears
    for iid, bm, tm in [
        ("CopperShears", "Mat_PBR_MetalCopper", "Mat_PBR_MetalBronze"),
        ("BronzeShears", "Mat_PBR_MetalBronze", "Mat_PBR_MetalCopper"),
        ("IronShears", "Mat_PBR_IronForged", "Mat_PBR_MetalSteel"),
        ("SteelShears", "Mat_PBR_MetalSteel", "Mat_PBR_IronForged"),
        ("ObsidianShears", "Mat_PBR_ObsidianGlass", "Mat_PBR_MetalSilver"),
    ]: run(build_shears(iid, bm, tm))

    # 6 Sickles
    for iid, bm, cm in [
        ("FlintSickle", "Mat_PBR_StoneFlint", "Mat_PBR_DryGrassStraw"),
        ("CopperSickle", "Mat_PBR_MetalCopper", "Mat_PBR_MetalBronze"),
        ("BronzeSickle", "Mat_PBR_MetalBronze", "Mat_PBR_MetalCopper"),
        ("IronSickle", "Mat_PBR_IronForged", "Mat_PBR_MetalSteel"),
        ("SteelSickle", "Mat_PBR_MetalSteel", "Mat_PBR_IronForged"),
        ("ObsidianSickle", "Mat_PBR_ObsidianGlass", "Mat_PBR_MetalSilver"),
    ]: run(build_sickle(iid, bm, cm))

    # 6 Hoes
    for iid, bm, cm in [
        ("WoodHoe", "Mat_PBR_BarkPine", "Mat_PBR_DryGrassStraw"),
        ("FlintHoe", "Mat_PBR_StoneFlint", "Mat_PBR_DryGrassStraw"),
        ("BronzeHoe", "Mat_PBR_MetalBronze", "Mat_PBR_MetalCopper"),
        ("IronHoe", "Mat_PBR_IronForged", "Mat_PBR_MetalSteel"),
        ("SteelHoe", "Mat_PBR_MetalSteel", "Mat_PBR_IronForged"),
        ("ObsidianHoe", "Mat_PBR_ObsidianGlass", "Mat_PBR_MetalSilver"),
    ]: run(build_hoe(iid, bm, cm))

    # 6 Hammers
    for iid, hm, cm, is_m in [
        ("WoodMallet", "Mat_PBR_BarkPine", "Mat_PBR_DryGrassStraw", True),
        ("FlintHammer", "Mat_PBR_StoneFlint", "Mat_PBR_DryGrassStraw", False),
        ("CopperHammer", "Mat_PBR_MetalCopper", "Mat_PBR_MetalBronze", False),
        ("BronzeHammer", "Mat_PBR_MetalBronze", "Mat_PBR_MetalCopper", False),
        ("SteelHammer", "Mat_PBR_MetalSteel", "Mat_PBR_IronForged", False),
        ("ObsidianHammer", "Mat_PBR_ObsidianGlass", "Mat_PBR_MetalSilver", False),
    ]: run(build_hammer(iid, hm, cm, is_m))

    # 6 Saws
    for iid, bm, rm in [
        ("FlintSaw", "Mat_PBR_StoneFlint", "Mat_PBR_DryGrassStraw"),
        ("CopperSaw", "Mat_PBR_MetalCopper", "Mat_PBR_MetalBronze"),
        ("BronzeSaw", "Mat_PBR_MetalBronze", "Mat_PBR_MetalCopper"),
        ("IronSaw", "Mat_PBR_IronForged", "Mat_PBR_MetalSteel"),
        ("SteelSaw", "Mat_PBR_MetalSteel", "Mat_PBR_IronForged"),
        ("ObsidianSaw", "Mat_PBR_ObsidianGlass", "Mat_PBR_MetalSilver"),
    ]: run(build_saw(iid, bm, rm))

    # 6 Chisels
    for iid, bm, fm in [
        ("FlintChisel", "Mat_PBR_StoneFlint", "Mat_PBR_DryGrassStraw"),
        ("CopperChisel", "Mat_PBR_MetalCopper", "Mat_PBR_MetalBronze"),
        ("BronzeChisel", "Mat_PBR_MetalBronze", "Mat_PBR_MetalCopper"),
        ("IronChisel", "Mat_PBR_IronForged", "Mat_PBR_MetalSteel"),
        ("SteelChisel", "Mat_PBR_MetalSteel", "Mat_PBR_IronForged"),
        ("ObsidianChisel", "Mat_PBR_ObsidianGlass", "Mat_PBR_MetalSilver"),
    ]: run(build_chisel(iid, bm, fm))

    # 5 Extended Axes
    for iid, hm, cm in [
        ("BronzeAxe", "Mat_PBR_MetalBronze", "Mat_PBR_MetalCopper"),
        ("SilverAxe", "Mat_PBR_MetalSilver", "Mat_PBR_MetalSteel"),
        ("GoldAxe", "Mat_PBR_MetalGold", "Mat_PBR_MetalBronze"),
        ("ObsidianAxe", "Mat_PBR_ObsidianGlass", "Mat_PBR_MetalSilver"),
        ("CrystalAxe", "Mat_PBR_CrystalConduit", "Mat_PBR_MetalSilver"),
    ]: run(build_axe(iid, hm, cm))

    # 5 Extended Pickaxes
    for iid, hm, cm in [
        ("BronzePickaxe", "Mat_PBR_MetalBronze", "Mat_PBR_MetalCopper"),
        ("SilverPickaxe", "Mat_PBR_MetalSilver", "Mat_PBR_MetalSteel"),
        ("GoldPickaxe", "Mat_PBR_MetalGold", "Mat_PBR_MetalBronze"),
        ("ObsidianPickaxe", "Mat_PBR_ObsidianGlass", "Mat_PBR_MetalSilver"),
        ("CrystalPickaxe", "Mat_PBR_CrystalConduit", "Mat_PBR_MetalSilver"),
    ]: run(build_pickaxe(iid, hm, cm))

    # 4 Upgraded Fishing Rods
    for iid, bm, rm, gm in [
        ("BambooFishingRod", "Mat_PBR_LeafWheat", "Mat_PBR_MetalBronze", "Mat_PBR_DryGrassStraw"),
        ("ReinforcedFishingRod", "Mat_PBR_IronForged", "Mat_PBR_MetalSteel", "Mat_PBR_LeatherFabric"),
        ("CarbonFishingRod", "Mat_PBR_ObsidianGlass", "Mat_PBR_MetalSilver", "Mat_PBR_LeatherFabric"),
        ("CrystalFishingRod", "Mat_PBR_CrystalConduit", "Mat_PBR_MetalGold", "Mat_PBR_LeatherFabric"),
    ]: run(build_fishing_rod(iid, bm, rm, gm))

    # 6 Fishing Baits & Lures
    for iid, mm, am, kd in [
        ("EarthwormBait", "Mat_PBR_ProducePeach", "Mat_PBR_ProduceBrown", "worm"),
        ("BerryLure", "Mat_PBR_BerryOrganic", "Mat_PBR_MetalBronze", "berry"),
        ("ShrimpBait", "Mat_PBR_CrustaceanShell", "Mat_PBR_ProduceOrange", "shrimp"),
        ("GlowWormLure", "Mat_PBR_CrystalConduit", "Mat_PBR_EmberGlow", "worm"),
        ("SpinnerLure", "Mat_PBR_MetalGold", "Mat_PBR_MetalSilver", "spinner"),
        ("AbyssalCrystalLure", "Mat_PBR_CrystalConduit", "Mat_PBR_ObsidianGlass", "crystal"),
    ]: run(build_bait(iid, mm, am, kd))

    print(f"[build_v34c_tools] DONE — {count} FBX props exported ({total} total tris).")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
