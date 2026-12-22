#!/usr/bin/env python3
"""Build realistic PBR boats for EmberIsle Wave 2 (v33b):
- BOAT_WoodenRaft.fbx (2.2m W x 3.4m L, waterline origin, bow +Z Unity / -Y Blender)
- BOAT_ExplorerSailboat.fbx (2.6m W x 5.2m L, separate SailMesh child pivoted at yardarm, bow +Z Unity)
- PROP_WoodenRaft.fbx (handheld miniature raft, ~0.34m max dim, palm origin)
- PROP_ExplorerSailboat.fbx (handheld miniature sailboat, ~0.36m max dim, palm origin)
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
    add_swept_tube,
    mat_slot,
    reset_scene,
)

BOAT_OUT = r"E:\GameNew\EmberIsle_Unity\Assets\_Project\Art\Meshes\Boats"


def unwrap_box_uvs(obj: bpy.types.Object, scale: float = 1.0) -> None:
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


def finalize_mesh_obj(name: str, bm: bmesh.types.BMesh, mat_names: list[str], uv_scale: float = 0.85) -> bpy.types.Object:
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(obj)
    for m_name in mat_names:
        mat_slot(obj, m_name)
    unwrap_box_uvs(obj, scale=uv_scale)
    return obj


def export_fbx_objects(objs: list[bpy.types.Object], out_dir: str, filename: str) -> int:
    bpy.ops.object.select_all(action="DESELECT")
    total_tris = 0
    for o in objs:
        o.select_set(True)
        for p in o.data.polygons:
            total_tris += max(0, len(p.vertices) - 2)
    bpy.context.view_layer.objects.active = objs[0]
    os.makedirs(out_dir, exist_ok=True)
    path = os.path.join(out_dir, filename)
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
    print(f"[build_boats] Exported {filename} ({total_tris} tris) -> {path}")
    return total_tris


def build_wooden_raft_mesh(scale: float = 1.0, obj_name: str = "BOAT_WoodenRaft") -> bpy.types.Object:
    """Blender coords: -Y is bow (+Z in Unity after export), +Z is up (+Y in Unity)."""
    bm = bmesh.new()
    mats = [
        "Mat_PBR_BarkPine",       # 0
        "Mat_PBR_WoodTimber",     # 1
        "Mat_PBR_LeatherFabric",  # 2 (rope lashings)
        "Mat_PBR_IronForged",     # 3 (torch sconce & crate bands)
        "Mat_PBR_EmberGlow",      # 4 (ember core inside torch sconce)
    ]

    # 9 lashed natural pine logs running bow (-Y) to stern (+Y)
    log_count = 9
    total_w = 2.08 * scale
    for i in range(log_count):
        t = (i / (log_count - 1)) - 0.5
        x = t * total_w
        # Slight pointed bow silhouette on outer logs
        edge = abs(t) * 2.0
        length = (3.42 - edge * edge * 0.58) * scale
        radius = (0.125 - (i % 2) * 0.008) * scale
        y_shift = edge * 0.14 * scale
        bow_y = -length * 0.5 + y_shift
        stern_y = length * 0.5 + y_shift * 0.35
        pts = [
            Vector((x, bow_y, 0.04 * scale)),
            Vector((x, bow_y * 0.55, 0.0)),
            Vector((x, 0.0, -0.01 * scale)),
            Vector((x, stern_y * 0.65, 0.0)),
            Vector((x, stern_y, 0.02 * scale)),
        ]
        rxs = [radius * 0.58, radius * 1.02, radius, radius * 1.03, radius * 0.72]
        rzs = [radius * 0.58, radius * 0.96, radius * 0.95, radius * 0.98, radius * 0.70]
        add_swept_tube(bm, pts, rxs, rzs, mat_idx=0, segs=8 if scale > 0.5 else 6, smooth=True)

    # 3 transverse lashed crossbeams
    for by in (-1.02, 0.02, 0.98):
        add_cylinder(
            bm,
            Vector((0.0, by * scale, 0.155 * scale)),
            0.068 * scale,
            0.068 * scale,
            2.12 * scale,
            Euler((0.0, math.pi * 0.5, 0.0)),
            mat_idx=1,
            segs=8 if scale > 0.5 else 6,
            smooth=True,
        )
        # Rope lashing collars along crossbeams
        for lx in (-0.82, -0.30, 0.30, 0.82):
            add_cylinder(
                bm,
                Vector((lx * scale, by * scale, 0.115 * scale)),
                0.088 * scale,
                0.088 * scale,
                0.11 * scale,
                Euler((math.pi * 0.5, 0.0, 0.0)),
                mat_idx=2,
                segs=7,
                smooth=True,
            )

    # Raised slatted timber deck planks in middle & seat plank at stern
    for p_idx in range(6):
        py = (-0.68 + p_idx * 0.27) * scale
        pw = 1.62 * scale
        add_beveled_box(
            bm,
            Vector((0.0, py, 0.215 * scale)),
            Vector((pw, 0.21 * scale, 0.045 * scale)),
            Euler((0.0, 0.0, (p_idx % 2 - 0.5) * 0.015)),
            0.008 * scale,
            mat_idx=1,
            segs=1,
            smooth=False,
        )

    # Low wooden stern bench & steering oar mount
    add_beveled_box(
        bm,
        Vector((0.0, 1.05 * scale, 0.36 * scale)),
        Vector((1.28 * scale, 0.30 * scale, 0.06 * scale)),
        Euler((0.0, 0.0, 0.0)),
        0.01 * scale,
        mat_idx=1,
        segs=1,
    )
    for sx in (-0.48, 0.48):
        add_beveled_box(
            bm,
            Vector((sx * scale, 1.05 * scale, 0.24 * scale)),
            Vector((0.10 * scale, 0.24 * scale, 0.20 * scale)),
            Euler((0.0, 0.0, 0.0)),
            0.008 * scale,
            mat_idx=0,
        )

    # Steering paddle resting on stern rack
    add_cylinder(
        bm,
        Vector((0.56 * scale, 1.18 * scale, 0.42 * scale)),
        0.022 * scale,
        0.022 * scale,
        1.55 * scale,
        Euler((math.radians(66), 0.0, math.radians(-14))),
        mat_idx=1,
        segs=7,
    )
    add_beveled_box(
        bm,
        Vector((0.72 * scale, 1.72 * scale, 0.14 * scale)),
        Vector((0.20 * scale, 0.42 * scale, 0.028 * scale)),
        Euler((math.radians(24), 0.0, math.radians(-14))),
        0.006 * scale,
        mat_idx=1,
    )

    # Bow iron torch sconce (bow = -Y in Blender -> +Z in Unity)
    post_pts = [
        Vector((0.0, -1.36 * scale, 0.14 * scale)),
        Vector((0.0, -1.46 * scale, 0.62 * scale)),
        Vector((0.0, -1.52 * scale, 1.06 * scale)),
    ]
    add_swept_tube(bm, post_pts, [0.055 * scale, 0.042 * scale, 0.036 * scale], [0.055 * scale, 0.042 * scale, 0.036 * scale], mat_idx=0, segs=7)
    add_cylinder(
        bm,
        Vector((0.0, -1.52 * scale, 1.09 * scale)),
        0.068 * scale,
        0.105 * scale,
        0.14 * scale,
        Euler((0.0, 0.0, 0.0)),
        mat_idx=3,
        segs=8,
    )
    add_cylinder(
        bm,
        Vector((0.0, -1.52 * scale, 1.17 * scale)),
        0.062 * scale,
        0.024 * scale,
        0.11 * scale,
        Euler((0.0, 0.0, 0.0)),
        mat_idx=4,
        segs=7,
    )

    # Visual 4-slot lashed deck crate near stern (only on full boat or stylized mini)
    if scale > 0.5:
        # Leave separate clickable chest collider in Unity prefab; keep modest timber frame visual
        add_beveled_box(
            bm,
            Vector((-0.42 * scale, -0.78 * scale, 0.36 * scale)),
            Vector((0.52 * scale, 0.36 * scale, 0.28 * scale)),
            Euler((0.0, 0.0, 0.0)),
            0.015 * scale,
            mat_idx=1,
        )
        add_beveled_box(
            bm,
            Vector((-0.42 * scale, -0.78 * scale, 0.44 * scale)),
            Vector((0.54 * scale, 0.38 * scale, 0.03 * scale)),
            Euler((0.0, 0.0, 0.0)),
            0.005 * scale,
            mat_idx=3,
        )
        # Rope anchor coil at bow
        add_cylinder(
            bm,
            Vector((0.46 * scale, -1.04 * scale, 0.22 * scale)),
            0.14 * scale,
            0.12 * scale,
            0.07 * scale,
            Euler((0.0, 0.0, 0.0)),
            mat_idx=2,
            segs=9,
        )

    return finalize_mesh_obj(obj_name, bm, mats, uv_scale=0.8 / max(scale, 0.1))


def build_explorer_sailboat(scale: float = 1.0, separate_sail: bool = True, prefix: str = "BOAT_ExplorerSailboat") -> list[bpy.types.Object]:
    """Build curved planked sailboat hull, mast, rudder, bow brazier, hold chest & unfurlable SailMesh."""
    bm = bmesh.new()
    mats = [
        "Mat_PBR_WoodTimber",     # 0 (planked hull & deck)
        "Mat_PBR_BarkPine",       # 1 (keel, mast, yardarm)
        "Mat_PBR_IronForged",     # 2 (iron straps, brazier, rudder hinges)
        "Mat_PBR_LeatherFabric",  # 3 (ropes & shrouds)
        "Mat_PBR_EmberGlow",      # 4 (bow brazier ember core)
        "Mat_PBR_ClothTunic",     # 5 (sail when merged for PROP miniature)
    ]

    # Hull stations along Y from bow (-2.65) to stern (+2.45)
    stations = [
        (-2.65, 0.06, 0.08, 0.88, -0.05),
        (-2.15, 0.38, 0.56, 0.82, -0.22),
        (-1.35, 0.78, 1.06, 0.74, -0.34),
        (-0.35, 0.98, 1.28, 0.68, -0.36),
        (0.75, 0.94, 1.22, 0.68, -0.34),
        (1.75, 0.78, 1.02, 0.74, -0.24),
        (2.42, 0.58, 0.76, 0.80, -0.10),
    ]

    # Build thick hollow planked hull (outer + inner shell + gunwale cap)
    outer_rings = []
    inner_rings = []
    wall = 0.085 * scale
    for sy, w_bot, w_top, z_top, z_bot in stations:
        y = sy * scale
        o_pts = [
            Vector((-w_top * scale, y, z_top * scale)),
            Vector((-w_top * 0.94 * scale, y, (z_bot + (z_top - z_bot) * 0.52) * scale)),
            Vector((-w_bot * scale, y, z_bot * scale)),
            Vector((0.0, y, (z_bot - 0.10) * scale)),
            Vector((w_bot * scale, y, z_bot * scale)),
            Vector((w_top * 0.94 * scale, y, (z_bot + (z_top - z_bot) * 0.52) * scale)),
            Vector((w_top * scale, y, z_top * scale)),
        ]
        i_pts = [
            Vector((-(w_top - wall / scale) * scale, y, z_top * scale)),
            Vector((-(w_top * 0.86) * scale, y, (z_bot + (z_top - z_bot) * 0.55) * scale)),
            Vector((-(max(0.03, w_bot - wall * 0.9 / scale)) * scale, y, (z_bot + 0.12) * scale)),
            Vector((0.0, y, (z_bot + 0.08) * scale)),
            Vector(((max(0.03, w_bot - wall * 0.9 / scale)) * scale, y, (z_bot + 0.12) * scale)),
            Vector(((w_top * 0.86) * scale, y, (z_bot + (z_top - z_bot) * 0.55) * scale)),
            Vector(((w_top - wall / scale) * scale, y, z_top * scale)),
        ]
        outer_rings.append([bm.verts.new(p) for p in o_pts])
        inner_rings.append([bm.verts.new(p) for p in i_pts])

    n_st = len(stations)
    n_pt = len(outer_rings[0])
    for s in range(n_st - 1):
        for p in range(n_pt - 1):
            fo = bm.faces.new((outer_rings[s][p], outer_rings[s + 1][p], outer_rings[s + 1][p + 1], outer_rings[s][p + 1]))
            fo.material_index = 1 if p in (2, 3) else 0
            fo.smooth = True
            fi = bm.faces.new((inner_rings[s][p], inner_rings[s][p + 1], inner_rings[s + 1][p + 1], inner_rings[s + 1][p]))
            fi.material_index = 0
            fi.smooth = True
        # Port & starboard gunwale caps
        for side_p in (0, n_pt - 1):
            o0, o1 = outer_rings[s][side_p], outer_rings[s + 1][side_p]
            i0, i1 = inner_rings[s][side_p], inner_rings[s + 1][side_p]
            fg = bm.faces.new((o0, i0, i1, o1) if side_p == 0 else (o0, o1, i1, i0))
            fg.material_index = 1
            fg.smooth = False

    # Solid closed stern transom panel (eliminates backface gap between outer & inner hull)
    add_beveled_box(
        bm,
        Vector((0.0, 2.38 * scale, 0.36 * scale)),
        Vector((1.38 * scale, 0.14 * scale, 0.88 * scale)),
        Euler((0.0, 0.0, 0.0)),
        0.015 * scale,
        mat_idx=0,
    )
    # Close stern transom & bow stem cap
    for p in range(n_pt - 1):
        ft = bm.faces.new((outer_rings[-1][p], inner_rings[-1][p], inner_rings[-1][p + 1], outer_rings[-1][p + 1]))
        ft.material_index = 0
        ft.smooth = False
        fb = bm.faces.new((outer_rings[0][p], outer_rings[0][p + 1], inner_rings[0][p + 1], inner_rings[0][p]))
        fb.material_index = 1
        fb.smooth = False

    # Slatted interior deck & ribs
    for d_idx in range(11):
        dy = (-1.75 + d_idx * 0.37) * scale
        t = 1.0 - abs((dy / scale) - 0.1) / 2.65
        dw = max(0.32, 1.98 * max(0.2, t) ** 0.72) * scale
        add_beveled_box(
            bm,
            Vector((0.0, dy, 0.24 * scale)),
            Vector((dw, 0.28 * scale, 0.055 * scale)),
            Euler((0.0, 0.0, 0.0)),
            0.008 * scale,
            mat_idx=0,
        )
    for ry in (-1.15, -0.35, 0.45, 1.25):
        add_beveled_box(
            bm,
            Vector((0.0, ry * scale, 0.30 * scale)),
            Vector((1.88 * scale if abs(ry) < 0.9 else 1.50 * scale, 0.09 * scale, 0.09 * scale)),
            Euler((0.0, 0.0, 0.0)),
            0.008 * scale,
            mat_idx=1,
        )

    # Stern helm bench & carved rudder blade
    add_beveled_box(
        bm,
        Vector((0.0, 1.72 * scale, 0.56 * scale)),
        Vector((1.58 * scale, 0.42 * scale, 0.07 * scale)),
        Euler((0.0, 0.0, 0.0)),
        0.012 * scale,
        mat_idx=0,
    )
    add_beveled_box(
        bm,
        Vector((0.0, 2.64 * scale, 0.16 * scale)),
        Vector((0.07 * scale, 0.46 * scale, 0.78 * scale)),
        Euler((0.0, 0.0, 0.0)),
        0.01 * scale,
        mat_idx=1,
    )
    # Tiller arm
    add_cylinder(
        bm,
        Vector((0.0, 2.18 * scale, 0.74 * scale)),
        0.032 * scale,
        0.025 * scale,
        0.92 * scale,
        Euler((math.radians(86), 0.0, 0.0)),
        mat_idx=1,
        segs=7,
    )

    # Tall tapered pine mast, yardarm & boom
    mast_x, mast_y = 0.0, -0.25 * scale
    mast_h = 4.35 * scale
    add_cylinder(
        bm,
        Vector((mast_x, mast_y, 0.24 * scale + mast_h * 0.5)),
        0.105 * scale,
        0.058 * scale,
        mast_h,
        Euler((0.0, 0.0, 0.0)),
        mat_idx=1,
        segs=10 if scale > 0.5 else 7,
    )
    # Crow's collar iron band
    add_cylinder(
        bm,
        Vector((mast_x, mast_y, 4.18 * scale)),
        0.10 * scale,
        0.10 * scale,
        0.11 * scale,
        Euler((0.0, 0.0, 0.0)),
        mat_idx=2,
        segs=8,
    )
    # Upper yardarm (sail hangs down from Z = 4.02m)
    yard_z = 4.02 * scale
    yard_w = 2.68 * scale
    add_cylinder(
        bm,
        Vector((mast_x, mast_y - 0.09 * scale, yard_z)),
        0.048 * scale,
        0.048 * scale,
        yard_w,
        Euler((0.0, math.pi * 0.5, 0.0)),
        mat_idx=1,
        segs=8 if scale > 0.5 else 6,
    )
    # Lower boom guide
    add_cylinder(
        bm,
        Vector((mast_x, mast_y - 0.08 * scale, 1.38 * scale)),
        0.036 * scale,
        0.036 * scale,
        2.35 * scale,
        Euler((0.0, math.pi * 0.5, 0.0)),
        mat_idx=1,
        segs=7 if scale > 0.5 else 5,
    )

    # Shroud ropes to gunwales
    if scale > 0.5:
        for sx in (-1.0, 1.0):
            pts = [Vector((sx * 1.12 * scale, -0.25 * scale, 0.70 * scale)), Vector((0.0, -0.25 * scale, 3.92 * scale))]
            add_swept_tube(bm, pts, [0.018 * scale, 0.015 * scale], [0.018 * scale, 0.015 * scale], mat_idx=3, segs=5)
        # Forestay rope to bowsprit
        add_swept_tube(
            bm,
            [Vector((0.0, -2.95 * scale, 1.02 * scale)), Vector((0.0, -0.25 * scale, 4.18 * scale))],
            [0.018 * scale, 0.015 * scale],
            [0.018 * scale, 0.015 * scale],
            mat_idx=3,
            segs=5,
        )

    # Bowsprit & iron bow brazier torch sconce (solidly mounted via vertical iron stanchion + brace)
    add_cylinder(
        bm,
        Vector((0.0, -2.72 * scale, 0.94 * scale)),
        0.072 * scale,
        0.045 * scale,
        1.20 * scale,
        Euler((math.radians(74), 0.0, 0.0)),
        mat_idx=1,
        segs=7,
    )
    # Vertical iron mounting post connecting bowsprit cleanly up into the brazier bowl
    add_cylinder(
        bm,
        Vector((0.0, -2.42 * scale, 1.00 * scale)),
        0.036 * scale,
        0.032 * scale,
        0.38 * scale,
        Euler((0.0, 0.0, 0.0)),
        mat_idx=2,
        segs=8,
    )
    add_cylinder(
        bm,
        Vector((0.0, -2.42 * scale, 0.86 * scale)),
        0.068 * scale,
        0.068 * scale,
        0.09 * scale,
        Euler((math.pi * 0.5, 0.0, 0.0)),
        mat_idx=2,
        segs=8,
    )
    add_cylinder(
        bm,
        Vector((0.0, -2.42 * scale, 1.24 * scale)),
        0.088 * scale,
        0.135 * scale,
        0.18 * scale,
        Euler((0.0, 0.0, 0.0)),
        mat_idx=2,
        segs=8,
    )
    add_cylinder(
        bm,
        Vector((0.0, -2.42 * scale, 1.35 * scale)),
        0.082 * scale,
        0.032 * scale,
        0.13 * scale,
        Euler((0.0, 0.0, 0.0)),
        mat_idx=4,
        segs=7,
    )

    # Mid-deck iron-banded 12-slot hold chest (full sailboat only)
    if scale > 0.5:
        add_beveled_box(
            bm,
            Vector((0.0, 0.72 * scale, 0.44 * scale)),
            Vector((0.88 * scale, 0.50 * scale, 0.36 * scale)),
            Euler((0.0, 0.0, 0.0)),
            0.02 * scale,
            mat_idx=0,
        )
        for bx in (-0.30, 0.30):
            add_beveled_box(
                bm,
                Vector((bx * scale, 0.72 * scale, 0.46 * scale)),
                Vector((0.06 * scale, 0.53 * scale, 0.38 * scale)),
                Euler((0.0, 0.0, 0.0)),
                0.006 * scale,
                mat_idx=2,
            )

    def populate_sail(target_bm: bmesh.types.BMesh, sail_mat_idx: int, z_origin: float) -> None:
        cols, rows = (9, 6) if scale > 0.5 else (5, 4)
        sail_w = 2.48 * scale
        sail_h = 2.58 * scale
        thick = 0.028 * scale
        grid_f = []
        grid_b = []
        for r in range(rows + 1):
            v = r / rows
            row_f = []
            row_b = []
            for c in range(cols + 1):
                u = (c / cols) - 0.5
                x = u * sail_w * (1.0 - 0.08 * v)
                z = -v * sail_h + z_origin
                billow = -math.sin(v * math.pi) * (1.0 - 4.0 * u * u * 0.65) * 0.52 * scale
                y = (-0.34 * scale if separate_sail else 0.0) + billow
                if separate_sail:
                    y = billow
                row_f.append(target_bm.verts.new(Vector((x, y, z))))
                row_b.append(target_bm.verts.new(Vector((x, y + thick, z))))
            grid_f.append(row_f)
            grid_b.append(row_b)
        for r in range(rows):
            for c in range(cols):
                ff = target_bm.faces.new((grid_f[r][c], grid_f[r + 1][c], grid_f[r + 1][c + 1], grid_f[r][c + 1]))
                ff.material_index = sail_mat_idx
                ff.smooth = True
                fb = target_bm.faces.new((grid_b[r][c], grid_b[r][c + 1], grid_b[r + 1][c + 1], grid_b[r + 1][c]))
                fb.material_index = sail_mat_idx
                fb.smooth = True
        # Close all 4 outer sail borders so normals point solidly outward on BOTH front & back faces
        for c in range(cols):
            ft = target_bm.faces.new((grid_f[0][c], grid_f[0][c + 1], grid_b[0][c + 1], grid_b[0][c]))
            ft.material_index = sail_mat_idx
            ft.smooth = False
            fbt = target_bm.faces.new((grid_f[rows][c], grid_b[rows][c], grid_b[rows][c + 1], grid_f[rows][c + 1]))
            fbt.material_index = sail_mat_idx
            fbt.smooth = False
        for r in range(rows):
            fl = target_bm.faces.new((grid_f[r][0], grid_b[r][0], grid_b[r + 1][0], grid_f[r + 1][0]))
            fl.material_index = sail_mat_idx
            fl.smooth = False
            fr = target_bm.faces.new((grid_f[r][cols], grid_f[r + 1][cols], grid_b[r + 1][cols], grid_b[r][cols]))
            fr.material_index = sail_mat_idx
            fr.smooth = False

    if separate_sail:
        hull_obj = finalize_mesh_obj(prefix, bm, mats[:-1], uv_scale=0.65 / max(scale, 0.1))
        bm_sail = bmesh.new()
        populate_sail(bm_sail, 0, z_origin=0.0)
        sail_obj = finalize_mesh_obj("SailMesh", bm_sail, ["Mat_PBR_ClothTunic"], uv_scale=0.8)
        sail_obj.location = Vector((mast_x, mast_y - 0.11 * scale, yard_z))
        return [hull_obj, sail_obj]
    else:
        # Merged miniature sail positioned directly at yardarm
        tmp_bm = bmesh.new()
        populate_sail(tmp_bm, 5, z_origin=yard_z)
        for v in tmp_bm.verts:
            v.co += Vector((mast_x, mast_y - 0.11 * scale, 0.0))
        # Append tmp_bm into bm
        me_tmp = bpy.data.meshes.new("_tmp_sail")
        tmp_bm.to_mesh(me_tmp)
        tmp_bm.free()
        bm.from_mesh(me_tmp)
        bpy.data.meshes.remove(me_tmp)
        prop_obj = finalize_mesh_obj(prefix, bm, mats, uv_scale=1.8)
        return [prop_obj]


def main() -> None:
    reset_scene()
    raft = build_wooden_raft_mesh(scale=1.0, obj_name="BOAT_WoodenRaft")
    export_fbx_objects([raft], BOAT_OUT, "BOAT_WoodenRaft.fbx")

    reset_scene()
    sb_objs = build_explorer_sailboat(scale=1.0, separate_sail=True, prefix="BOAT_ExplorerSailboat")
    export_fbx_objects(sb_objs, BOAT_OUT, "BOAT_ExplorerSailboat.fbx")

    # Handheld miniature PROP FBXs (palm-sized, <= 1200 tris, origin at grip center)
    reset_scene()
    p_raft = build_wooden_raft_mesh(scale=0.10, obj_name="PROP_WoodenRaft")
    export_fbx_objects([p_raft], ART_OUT, "PROP_WoodenRaft.fbx")

    reset_scene()
    p_sb = build_explorer_sailboat(scale=0.068, separate_sail=False, prefix="PROP_ExplorerSailboat")
    export_fbx_objects(p_sb, ART_OUT, "PROP_ExplorerSailboat.fbx")


if __name__ == "__main__":
    main()
