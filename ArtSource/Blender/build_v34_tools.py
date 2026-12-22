#!/usr/bin/env python3
"""Build realistic PBR props for EmberIsle v34a (Wave 1):
- PROP_FreshGrassBlade.fbx   (fresh vibrant curved grass sheaf tied at base)
- PROP_PlantString.fbx       (hand-spun cordage coil + loose tail)
- PROP_Twine.fbx             (braided 2-ply twine spool wound on wooden core)
- PROP_ReinforcedRope.fbx    (heavy coiled climbing/nautical rope + leather band)
- PROP_FlintShears.fbx       (pivoted twin flint/iron-rivet grass shears, origin @ grip)
- PROP_WoodSickle.fbx        (carved ashwood handle + curved flint crescent blade & lashing, origin @ grip)

Conventions (Real-World 3D Prop Law):
- Export Y-up (axis_forward='-Z', axis_up='Y', bake_space_transform=True)
- Origin (0,0,0) at palm grip center for handheld tools
- Tool shaft Ø 0.030-0.036 m
- Materials use exact Mat_PBR_* names mapped by EmberIsleAssetImporter
"""

from __future__ import annotations

import math
import os
import sys
import bpy
import bmesh
from mathutils import Euler, Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from batch3_common import (
    ART_OUT,
    add_cylinder,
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


def finalize_and_export(name: str, bm: bmesh.types.BMesh, mats: list[str], uv_scale: float = 3.2) -> int:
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
    print(f"[build_v34_tools] Exported {name}.fbx ({tris} tris) -> {out_path}")
    return tris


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
        v0 = bm.verts.new(p - side * w)
        v1 = bm.verts.new(p + normal * t)
        v2 = bm.verts.new(p + side * w)
        v3 = bm.verts.new(p - normal * t)
        rings.append((v0, v1, v2, v3))

    for i in range(len(rings) - 1):
        a = rings[i]
        b = rings[i + 1]
        for k in range(4):
            kn = (k + 1) % 4
            f = bm.faces.new((a[k], a[kn], b[kn], b[k]))
            f.material_index = mat_idx
    f0 = bm.faces.new((rings[0][3], rings[0][2], rings[0][1], rings[0][0]))
    f0.material_index = mat_idx
    f1 = bm.faces.new((rings[-1][0], rings[-1][1], rings[-1][2], rings[-1][3]))
    f1.material_index = mat_idx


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


def add_torus_coil(
    bm: bmesh.types.BMesh,
    center: Vector,
    major_r: float,
    minor_r: float,
    turns: float,
    pitch: float,
    segs_per_turn: int,
    mat_idx: int,
    axis: str = "Z",
) -> None:
    total = int(max(12, turns * segs_per_turn))
    pts = []
    radii = []
    for i in range(total + 1):
        u = i / total
        ang = u * turns * math.tau
        c = math.cos(ang)
        s = math.sin(ang)
        offset_ax = (u - 0.5) * pitch * turns
        if axis == "Z":
            pts.append(center + Vector((c * major_r, s * major_r, offset_ax)))
        else:
            pts.append(center + Vector((c * major_r, offset_ax, s * major_r)))
        radii.append(minor_r)
    tube(bm, pts, radii, segs=8, mat_idx=mat_idx, cap_ends=True)


def build_fresh_grass_blade() -> int:
    reset_scene()
    bm = bmesh.new()
    # Fresh sheaf of 11 gracefully arched blades tied with a thin grass band
    blade_specs = [
        (0.0, 0.0, 0.25, 0.03),
        (0.015, 0.012, 0.23, 0.07),
        (-0.016, 0.010, 0.24, -0.06),
        (0.022, -0.010, 0.21, 0.11),
        (-0.020, -0.012, 0.22, -0.10),
        (0.008, 0.020, 0.22, 0.05),
        (-0.010, -0.020, 0.20, -0.05),
        (0.028, 0.005, 0.19, 0.13),
        (-0.026, 0.004, 0.18, -0.13),
        (0.004, -0.024, 0.17, 0.04),
        (-0.006, 0.024, 0.18, -0.04),
    ]
    for idx, (bx, by, height, sway) in enumerate(blade_specs):
        pts = []
        widths = []
        ang = idx * 0.58
        dx = math.cos(ang) * abs(sway) * 0.85
        dy = math.sin(ang) * abs(sway) * 0.65
        for s in range(7):
            u = s / 6.0
            pts.append(Vector((
                bx + dx * (u ** 1.65) + sway * 0.28 * u,
                by + dy * (u ** 1.75),
                -0.06 + height * u - 0.022 * (u ** 3),
            )))
            widths.append(0.015 * (1.0 - u * 0.84) + 0.002)
        add_blade_ribbon(bm, pts, widths, 0.0038, 0 if idx % 3 != 0 else 1)

    # Binding tie near bottom
    add_torus_coil(bm, Vector((0.0, 0.0, 0.008)), 0.032, 0.0052, 2.2, 0.009, 14, 2, axis="Z")
    return finalize_and_export(
        "PROP_FreshGrassBlade",
        bm,
        ["Mat_PBR_LeafFresh", "Mat_PBR_LeafDeep", "Mat_PBR_DryGrassStraw"],
    )


def build_plant_string() -> int:
    reset_scene()
    bm = bmesh.new()
    # Loose coiled hand-spun fiber string + trailing strand
    add_torus_coil(bm, Vector((0.0, 0.0, 0.0)), 0.056, 0.0068, 4.2, 0.012, 16, 0, axis="Z")
    tail = [
        Vector((0.056, 0.0, 0.024)),
        Vector((0.082, 0.018, 0.016)),
        Vector((0.105, -0.010, 0.004)),
        Vector((0.118, -0.032, -0.010)),
    ]
    tube(bm, tail, [0.0062, 0.0058, 0.0055, 0.0045], segs=7, mat_idx=0, cap_ends=True)
    # Cross tie band
    add_torus_coil(bm, Vector((0.0, -0.056, 0.0)), 0.024, 0.0048, 2.0, 0.007, 12, 1, axis="Y")
    return finalize_and_export("PROP_PlantString", bm, ["Mat_PBR_DryGrassStraw", "Mat_PBR_LeafFresh"])


def build_twine() -> int:
    reset_scene()
    bm = bmesh.new()
    # Wooden spool core
    cyl_between(bm, Vector((0.0, 0.0, -0.075)), Vector((0.0, 0.0, 0.075)), 0.020, 0.020, 12, 0)
    cyl_between(bm, Vector((0.0, 0.0, -0.078)), Vector((0.0, 0.0, -0.062)), 0.058, 0.058, 16, 0)
    cyl_between(bm, Vector((0.0, 0.0, 0.062)), Vector((0.0, 0.0, 0.078)), 0.058, 0.058, 16, 0)
    # Tightly wound twine layers
    add_torus_coil(bm, Vector((0.0, 0.0, 0.0)), 0.044, 0.0078, 7.5, 0.014, 14, 1, axis="Z")
    add_torus_coil(bm, Vector((0.0, 0.0, 0.0)), 0.054, 0.0072, 6.0, 0.016, 14, 2, axis="Z")
    return finalize_and_export(
        "PROP_Twine",
        bm,
        ["Mat_PBR_WoodTimber", "Mat_PBR_DryGrassStraw", "Mat_PBR_LeatherFabric"],
    )


def build_reinforced_rope() -> int:
    reset_scene()
    bm = bmesh.new()
    # Heavy braided nautical coil bound with leather wrap
    add_torus_coil(bm, Vector((0.0, 0.0, 0.0)), 0.095, 0.0145, 4.4, 0.026, 16, 0, axis="Z")
    add_torus_coil(bm, Vector((0.0, 0.0, 0.0)), 0.074, 0.0130, 3.0, 0.024, 14, 0, axis="Z")
    add_torus_coil(bm, Vector((0.0, -0.088, 0.0)), 0.042, 0.0085, 2.5, 0.014, 12, 1, axis="Y")
    # Small brass clasp ring
    add_torus_coil(bm, Vector((0.098, 0.028, 0.018)), 0.020, 0.0045, 1.0, 0.0, 14, 2, axis="Z")
    return finalize_and_export(
        "PROP_ReinforcedRope",
        bm,
        ["Mat_PBR_DryGrassStraw", "Mat_PBR_LeatherFabric", "Mat_PBR_MetalBronze"],
    )


def build_flint_shears() -> int:
    reset_scene()
    bm = bmesh.new()
    # Hand grip centered at (0,0,0), shaft runs along +Z, blades project forward (+Z) & open slightly
    # Two wrapped wooden handles (total grip diameter ~0.032m when closed)
    tube(
        bm,
        [Vector((-0.016, 0.0, -0.10)), Vector((-0.014, 0.0, 0.0)), Vector((-0.008, 0.0, 0.085))],
        [0.012, 0.0135, 0.012],
        segs=10,
        mat_idx=0,
    )
    tube(
        bm,
        [Vector((0.016, 0.0, -0.10)), Vector((0.014, 0.0, 0.0)), Vector((0.008, 0.0, 0.085))],
        [0.012, 0.0135, 0.012],
        segs=10,
        mat_idx=0,
    )
    # Leather grip wraps right around origin (palm seat)
    cyl_between(bm, Vector((-0.014, 0.0, -0.055)), Vector((-0.013, 0.0, 0.055)), 0.0145, 0.0145, 10, 1)
    cyl_between(bm, Vector((0.014, 0.0, -0.055)), Vector((0.013, 0.0, 0.055)), 0.0145, 0.0145, 10, 1)

    # Rear leaf spring U-loop joining handles
    spring_pts = [
        Vector((-0.016, 0.0, -0.10)),
        Vector((-0.022, 0.0, -0.14)),
        Vector((0.0, 0.0, -0.165)),
        Vector((0.022, 0.0, -0.14)),
        Vector((0.016, 0.0, -0.10)),
    ]
    tube(bm, spring_pts, [0.007] * 5, segs=8, mat_idx=3, cap_ends=False)

    # Pivot bolt & washer
    cyl_between(bm, Vector((0.0, -0.014, 0.095)), Vector((0.0, 0.014, 0.095)), 0.011, 0.011, 10, 3)

    # Twin opposing flint blades slightly crossed in shearing angle
    blade_l = [
        Vector((-0.007, -0.003, 0.082)),
        Vector((-0.020, -0.004, 0.145)),
        Vector((-0.028, -0.004, 0.215)),
        Vector((-0.024, -0.004, 0.275)),
    ]
    blade_r = [
        Vector((0.007, 0.003, 0.082)),
        Vector((0.020, 0.004, 0.145)),
        Vector((0.028, 0.004, 0.215)),
        Vector((0.024, 0.004, 0.275)),
    ]
    add_blade_ribbon(bm, blade_l, [0.030, 0.034, 0.024, 0.006], 0.0085, 2)
    add_blade_ribbon(bm, blade_r, [0.030, 0.034, 0.024, 0.006], 0.0085, 2)

    return finalize_and_export(
        "PROP_FlintShears",
        bm,
        ["Mat_PBR_WoodTimber", "Mat_PBR_LeatherFabric", "Mat_PBR_StoneFlint", "Mat_PBR_IronForged"],
    )


def build_wood_sickle() -> int:
    reset_scene()
    bm = bmesh.new()
    # Shaft Ø 0.032m centered at origin (0,0,0), pointing up along +Z Blender -> +Y Unity
    handle_pts = [
        Vector((0.0, 0.0, -0.105)),
        Vector((0.0, 0.0, -0.030)),
        Vector((0.0, 0.0, 0.045)),
        Vector((0.0, -0.006, 0.125)),
        Vector((0.0, -0.015, 0.195)),
    ]
    tube(bm, handle_pts, [0.0185, 0.0160, 0.0162, 0.0175, 0.0160], segs=12, mat_idx=0)
    # Cord lashing wrap at palm grip & neck collar
    add_torus_coil(bm, Vector((0.0, 0.0, -0.015)), 0.0175, 0.0032, 3.0, 0.007, 14, 1, axis="Z")
    add_torus_coil(bm, Vector((0.0, -0.014, 0.188)), 0.0185, 0.0040, 4.0, 0.008, 14, 1, axis="Z")

    # Sweeping crescent flint harvesting blade curving forward (-Y Blender -> +Z Unity)
    crescent_pts = []
    crescent_w = []
    for i in range(12):
        u = i / 11.0
        ang = u * math.pi * 0.92
        r_arc = 0.145
        y = -0.015 - r_arc * math.sin(ang) * 1.15 - u * 0.035
        z = 0.185 + (1.0 - math.cos(ang)) * r_arc * 0.88
        crescent_pts.append(Vector((0.0, y, z)))
        crescent_w.append(0.036 * (1.0 - 0.72 * (u ** 1.35)) + 0.006)
    add_blade_ribbon(bm, crescent_pts, crescent_w, 0.010, 2)

    return finalize_and_export(
        "PROP_WoodSickle",
        bm,
        ["Mat_PBR_WoodTimber", "Mat_PBR_DryGrassStraw", "Mat_PBR_StoneFlint"],
    )


def main() -> int:
    total = 0
    total += build_fresh_grass_blade()
    total += build_plant_string()
    total += build_twine()
    total += build_reinforced_rope()
    total += build_flint_shears()
    total += build_wood_sickle()
    print(f"[build_v34_tools] DONE — 6 FBX props exported ({total} total tris).")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
