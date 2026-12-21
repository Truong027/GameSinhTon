#!/usr/bin/env python3
"""EmberIsle V29 — Batch 5A: 14 sculpted real-world PBR BuildPieces -> BUILD_<Id>.fbx.

Pivot & Orientation (Blender Z-up -> Unity Y-up via axis_forward='-Z', axis_up='Y', bake_space_transform=True):
  - NO automatic re-centering (world-anchored pivots match placed prefabs & colliders exactly).
  - Blender +Z -> Unity +Y (up)
  - Blender -Y -> Unity +Z (forward)
  - Floor/Wall/Doorway/Roof stay aligned to 3.0 x 2.5 x 3.0 m snap grid.
  - DeadfallHeavyLog is centered at (0,0,0) for HeavyLogPivot at Unity Y=1.38.
  - CropPlot is hollow inside so Unity SoilBed (1.38x0.14x1.38 at Y=0.28) has zero Z-fighting.
"""

from __future__ import annotations

import math
import os
import random
import sys
import bpy
import bmesh
from mathutils import Euler, Matrix, Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from batch3_common import (  # noqa: E402
    add_beveled_box,
    add_bowl_shell,
    add_cylinder,
    add_ellipsoid,
    add_lathed_organic,
    add_swept_tube,
    export_custom_fbx,
    mat_slot,
    reset_scene,
    save_and_render_sheet,
)

BUILD_OUT = r"E:\GameNew\EmberIsle_Unity\Assets\_Project\Art\Meshes\BuildPieces"


def add_craggy_stone(
    bm: bmesh.types.BMesh,
    center: Vector,
    radii: Vector,
    rot: Euler,
    seed: int,
    mat_idx: int,
    subdiv: int = 2,
    flatten_bottom: bool = False,
) -> None:
    rng = random.Random(seed)
    prev = set(bm.faces)
    res = bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)
    rm = rot.to_matrix()
    p1 = rng.uniform(0.0, math.tau)
    p2 = rng.uniform(0.0, math.tau)
    p3 = rng.uniform(0.0, math.tau)
    for v in res["verts"]:
        d = v.co.normalized()
        n = (
            1.0
            + 0.16 * math.sin(d.x * 3.1 + p1) * math.cos(d.y * 2.8 + p2)
            + 0.12 * math.cos(d.z * 3.7 + p3)
            + rng.uniform(-0.05, 0.05)
        )
        local = Vector((d.x * radii.x * n, d.y * radii.y * n, d.z * radii.z * n))
        if flatten_bottom and local.z < -radii.z * 0.45:
            local.z = -radii.z * 0.45
        v.co = center + rm @ local
    for f in bm.faces:
        if f not in prev:
            f.material_index = mat_idx
            f.smooth = False


def make_obj(name: str) -> tuple[bpy.types.Object, bmesh.types.BMesh]:
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj, bmesh.new()


def build_floor() -> bpy.types.Object:
    obj, bm = make_obj("BUILD_Floor")
    m_wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    m_bark = mat_slot(obj, "Mat_PBR_BarkPine")
    m_iron = mat_slot(obj, "Mat_PBR_IronForged")
    rng = random.Random(101)

    # 3 heavy floor joists underneath
    for jy in (-1.28, 0.0, 1.28):
        add_beveled_box(bm, Vector((0.0, jy, 0.055)), Vector((3.00, 0.18, 0.11)), Euler((0, 0, 0)), 0.014, m_bark, segs=1, smooth=False)

    # 10 individual beveled deck planks running along X with subtle organic height/gap variance
    n_planks = 10
    span_y = 2.98
    pitch = span_y / n_planks
    for i in range(n_planks):
        py = -span_y * 0.5 + pitch * (i + 0.5)
        h_var = rng.uniform(-0.005, 0.006)
        w_var = pitch - rng.uniform(0.016, 0.026)
        tilt = rng.uniform(-0.008, 0.008)
        add_beveled_box(
            bm,
            Vector((0.0, py, 0.135 + h_var)),
            Vector((3.00, w_var, 0.052)),
            Euler((tilt, 0.0, 0.0)),
            0.008,
            m_wood,
            segs=1,
            smooth=False,
        )
        # Paired forged iron nail heads near ends
        for nx in (-1.34, 1.34):
            add_cylinder(bm, Vector((nx, py, 0.163 + h_var)), 0.011, 0.009, 0.008, Euler((0, 0, 0)), m_iron, segs=6, smooth=False)

    # Chamfered perimeter rim trims
    for sy in (-1.42, 1.42):
        add_beveled_box(bm, Vector((0.0, sy, 0.10)), Vector((3.02, 0.16, 0.16)), Euler((0, 0, 0)), 0.016, m_bark, segs=1, smooth=False)

    export_custom_fbx(obj, bm, BUILD_OUT, "BUILD_Floor.fbx")
    return obj


def build_wall() -> bpy.types.Object:
    obj, bm = make_obj("BUILD_Wall")
    m_wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    m_bark = mat_slot(obj, "Mat_PBR_BarkPine")
    m_iron = mat_slot(obj, "Mat_PBR_IronForged")
    rng = random.Random(102)

    # Stout bark corner posts
    for px in (-1.38, 1.38):
        add_cylinder(bm, Vector((px, 0.0, 1.26)), 0.135, 0.122, 2.54, Euler((0, 0, 0)), m_bark, segs=10, smooth=True)
        # Iron base & top collars
        for cz in (0.18, 2.34):
            add_cylinder(bm, Vector((px, 0.0, cz)), 0.142, 0.140, 0.055, Euler((0, 0, 0)), m_iron, segs=10, smooth=False)

    # Horizontal framing rails (back side +Y, front side -Y)
    for rz in (0.12, 1.24, 2.42):
        add_beveled_box(bm, Vector((0.0, 0.0, rz)), Vector((2.92, 0.24, 0.14)), Euler((0, 0, 0)), 0.012, m_bark, segs=1, smooth=False)

    # 10 horizontal beveled siding planks
    n_planks = 10
    z_min, z_max = 0.19, 2.35
    pitch = (z_max - z_min) / n_planks
    for i in range(n_planks):
        pz = z_min + pitch * (i + 0.5)
        y_off = rng.uniform(-0.006, 0.006)
        add_beveled_box(
            bm,
            Vector((0.0, y_off, pz)),
            Vector((2.64, 0.15, pitch - 0.014)),
            Euler((0.0, rng.uniform(-0.004, 0.004), 0.0)),
            0.008,
            m_wood,
            segs=1,
            smooth=False,
        )

    # Diagonal timber brace on interior (+Y) face
    for sign in (-1.0, 1.0):
        add_swept_tube(
            bm,
            [Vector((sign * 1.28, 0.10, 0.20)), Vector((0.0, 0.10, 2.30))],
            [0.055, 0.052],
            [0.035, 0.035],
            m_bark,
            segs=6,
            smooth=False,
        )

    export_custom_fbx(obj, bm, BUILD_OUT, "BUILD_Wall.fbx")
    return obj


def build_doorway() -> bpy.types.Object:
    """Strictly keeps clear walk-through opening X in [-0.54, +0.54] (1.08 m), Z in [0, 2.00 m]
    matching twin BoxColliders at X=+-1.02, size=(0.96, 2.5, 0.24)."""
    obj, bm = make_obj("BUILD_Doorway")
    m_wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    m_bark = mat_slot(obj, "Mat_PBR_BarkPine")
    m_iron = mat_slot(obj, "Mat_PBR_IronForged")

    # Outer corner posts + inner door jamb posts
    for px, rad in ((-1.38, 0.13), (-0.61, 0.095), (0.61, 0.095), (1.38, 0.13)):
        add_cylinder(bm, Vector((px, 0.0, 1.26)), rad, rad * 0.94, 2.54, Euler((0, 0, 0)), m_bark, segs=10, smooth=True)

    # Side wall plank panels left & right (stay within |X| >= 0.61)
    n_planks = 9
    z_min, z_max = 0.16, 2.36
    pitch = (z_max - z_min) / n_planks
    for side in (-1.0, 1.0):
        cx = side * 1.00
        for rz in (0.10, 1.25, 2.42):
            add_beveled_box(bm, Vector((cx, 0.0, rz)), Vector((0.88, 0.24, 0.14)), Euler((0, 0, 0)), 0.012, m_bark, segs=1, smooth=False)
        for i in range(n_planks):
            pz = z_min + pitch * (i + 0.5)
            add_beveled_box(bm, Vector((cx, 0.0, pz)), Vector((0.76, 0.15, pitch - 0.014)), Euler((0, 0, 0)), 0.008, m_wood, segs=1, smooth=False)
        # Iron hinge straps on inner jamb
        for hz in (0.52, 1.56):
            add_beveled_box(bm, Vector((side * 0.58, -0.09, hz)), Vector((0.14, 0.03, 0.07)), Euler((0, 0, 0)), 0.005, m_iron, segs=1, smooth=False)

    # Top lintel beam & transom planks strictly above Z=2.00
    add_beveled_box(bm, Vector((0.0, 0.0, 2.08)), Vector((1.42, 0.26, 0.16)), Euler((0, 0, 0)), 0.016, m_bark, segs=1, smooth=False)
    add_beveled_box(bm, Vector((0.0, 0.0, 2.42)), Vector((2.96, 0.26, 0.16)), Euler((0, 0, 0)), 0.016, m_bark, segs=1, smooth=False)
    for tz in (2.20, 2.31):
        add_beveled_box(bm, Vector((0.0, 0.0, tz)), Vector((1.22, 0.16, 0.10)), Euler((0, 0, 0)), 0.008, m_wood, segs=1, smooth=False)

    # Corner arch braces inside lintel corners (high enough at Z >= 1.80 so player clears easily)
    for side in (-1.0, 1.0):
        add_swept_tube(
            bm,
            [Vector((side * 0.58, 0.0, 1.80)), Vector((side * 0.36, 0.0, 2.02))],
            [0.042, 0.042],
            [0.048, 0.048],
            m_bark,
            segs=6,
            smooth=False,
        )

    export_custom_fbx(obj, bm, BUILD_OUT, "BUILD_Doorway.fbx")
    return obj


def build_roof() -> bpy.types.Object:
    obj, bm = make_obj("BUILD_Roof")
    m_wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    m_bark = mat_slot(obj, "Mat_PBR_BarkPine")
    m_iron = mat_slot(obj, "Mat_PBR_IronForged")
    rng = random.Random(104)

    # Heavy perimeter fascia beams & rafters
    for sx in (-1.48, 0.0, 1.48):
        add_beveled_box(bm, Vector((sx, 0.0, 0.06)), Vector((0.18, 3.16, 0.14)), Euler((0, 0, 0)), 0.014, m_bark, segs=1, smooth=False)
    for sy in (-1.48, 1.48):
        add_beveled_box(bm, Vector((0.0, sy, 0.07)), Vector((3.16, 0.18, 0.15)), Euler((0, 0, 0)), 0.014, m_bark, segs=1, smooth=False)

    # Layered overlapping cedar/bark shingle rows
    rows = 8
    cols = 10
    row_pitch = 3.10 / rows
    col_pitch = 3.10 / cols
    for r in range(rows):
        ry = -1.55 + row_pitch * (r + 0.5)
        for c in range(cols):
            rx = -1.55 + col_pitch * (c + 0.5)
            z_step = 0.16 + (r % 2) * 0.012 + rng.uniform(-0.004, 0.008)
            add_beveled_box(
                bm,
                Vector((rx, ry, z_step)),
                Vector((col_pitch - 0.012, row_pitch + 0.06, 0.046)),
                Euler((0.045, rng.uniform(-0.01, 0.01), 0.0)),
                0.006,
                m_bark if (r + c) % 3 == 0 else m_wood,
                segs=1,
                smooth=False,
            )

    # Corner iron reinforcement brackets
    for sx in (-1.46, 1.46):
        for sy in (-1.46, 1.46):
            add_beveled_box(bm, Vector((sx, sy, 0.15)), Vector((0.22, 0.22, 0.035)), Euler((0, 0, 0)), 0.005, m_iron, segs=1, smooth=False)

    export_custom_fbx(obj, bm, BUILD_OUT, "BUILD_Roof.fbx")
    return obj


def build_campfire() -> bpy.types.Object:
    obj, bm = make_obj("BUILD_Campfire")
    m_stone = mat_slot(obj, "Mat_PBR_StoneFlint")
    m_ash = mat_slot(obj, "Mat_PBR_MeatBurnt")
    m_ember = mat_slot(obj, "Mat_PBR_EmberGlow")
    m_bark = mat_slot(obj, "Mat_PBR_BarkPine")
    m_iron = mat_slot(obj, "Mat_PBR_IronForged")

    # 11 irregular craggy hearth ring stones anchored slightly below Z=0
    for i in range(11):
        a = i * math.tau / 11.0 + (i % 2) * 0.07
        rad = 0.54 + (i % 3) * 0.032
        sx = 0.18 + (i % 2) * 0.035
        sy = 0.15 + (i % 3) * 0.025
        sz = 0.15 + ((i + 1) % 2) * 0.04
        add_craggy_stone(
            bm,
            Vector((math.cos(a) * rad, math.sin(a) * rad, 0.06)),
            Vector((sx, sy, sz)),
            Euler((0.08 * (i % 3), 0.12 * ((i + 1) % 2), a + 0.3)),
            200 + i,
            m_stone,
            subdiv=2,
            flatten_bottom=True,
        )

    # Recessed charred ash ring & glowing ember core (anchored Z=-0.06 for slopes)
    add_ellipsoid(bm, Vector((0.0, 0.0, 0.01)), Vector((0.60, 0.60, 0.09)), Euler((0, 0, 0)), m_ash, subdiv=2, smooth=True)
    add_ellipsoid(bm, Vector((0.0, 0.0, 0.05)), Vector((0.36, 0.36, 0.10)), Euler((0, 0, 0)), m_ember, subdiv=2, smooth=True)

    # Glowing charcoal lumps
    for k in range(6):
        a = k * math.tau / 6.0 + 0.2
        add_craggy_stone(
            bm,
            Vector((math.cos(a) * 0.18, math.sin(a) * 0.18, 0.09)),
            Vector((0.08, 0.065, 0.055)),
            Euler((0.2, 0.3, a)),
            240 + k,
            m_ember if k % 2 == 0 else m_ash,
            subdiv=1,
        )

    # 6 crossed tapered firewood logs
    for l in range(6):
        a = l * math.tau / 6.0 + 0.28
        d = Vector((math.cos(a), math.sin(a), 0.0))
        add_swept_tube(
            bm,
            [-d * 0.42 + Vector((0, 0, 0.08)), d * 0.04 + Vector((0, 0, 0.18)), d * 0.24 + Vector((0, 0, 0.29))],
            [0.068, 0.060, 0.048],
            [0.062, 0.056, 0.046],
            m_bark,
            segs=8,
            smooth=True,
        )

    # Forged iron 6-bar grate at Z=0.52 (matches GrillSlot_0..2 at Unity Y=0.58)
    for y_rail in (-0.24, 0.24):
        add_cylinder(bm, Vector((0.0, y_rail, 0.52)), 0.017, 0.017, 0.90, Euler((0, math.pi * 0.5, 0)), m_iron, segs=8, smooth=True)
    for x_rail in (-0.44, 0.44):
        add_cylinder(bm, Vector((x_rail, 0.0, 0.52)), 0.018, 0.018, 0.52, Euler((math.pi * 0.5, 0, 0)), m_iron, segs=8, smooth=True)
        # Support stake anchored deep (Z=-0.25) with decorative finial cap
        add_cylinder(bm, Vector((x_rail, 0.0, 0.155)), 0.024, 0.020, 0.81, Euler((0, 0, 0)), m_iron, segs=8, smooth=True)
        add_ellipsoid(bm, Vector((x_rail, 0.0, 0.57)), Vector((0.030, 0.030, 0.024)), Euler((0, 0, 0)), m_iron, subdiv=1)
        # Stabilizing side brackets
        for sy in (-1.0, 1.0):
            add_swept_tube(
                bm,
                [Vector((x_rail, 0.0, 0.34)), Vector((x_rail, sy * 0.18, 0.51))],
                [0.011, 0.011],
                [0.011, 0.011],
                m_iron,
                segs=6,
            )
    for g in range(6):
        gy = -0.18 + (g / 5.0) * 0.36
        add_cylinder(bm, Vector((0.0, gy, 0.52)), 0.010, 0.010, 0.88, Euler((0, math.pi * 0.5, 0)), m_iron, segs=6, smooth=True)

    export_custom_fbx(obj, bm, BUILD_OUT, "BUILD_Campfire.fbx")
    return obj


def build_workbench() -> bpy.types.Object:
    obj, bm = make_obj("BUILD_Workbench")
    m_wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    m_bark = mat_slot(obj, "Mat_PBR_BarkPine")
    m_iron = mat_slot(obj, "Mat_PBR_IronForged")
    m_leather = mat_slot(obj, "Mat_PBR_LeatherFabric")

    # 4 stout beveled timber legs
    for lx in (-0.76, 0.76):
        for ly in (-0.34, 0.34):
            add_beveled_box(bm, Vector((lx, ly, 0.41)), Vector((0.12, 0.12, 0.82)), Euler((0, 0, 0)), 0.012, m_bark, segs=1, smooth=False)
            add_beveled_box(bm, Vector((lx, ly, 0.03)), Vector((0.145, 0.145, 0.06)), Euler((0, 0, 0)), 0.006, m_iron, segs=1, smooth=False)

    # Lower stretchers & storage shelf
    for lx in (-0.76, 0.76):
        add_beveled_box(bm, Vector((lx, 0.0, 0.24)), Vector((0.08, 0.68, 0.09)), Euler((0, 0, 0)), 0.008, m_bark, segs=1, smooth=False)
    for ly in (-0.28, 0.28):
        add_beveled_box(bm, Vector((0.0, ly, 0.24)), Vector((1.52, 0.08, 0.09)), Euler((0, 0, 0)), 0.008, m_bark, segs=1, smooth=False)
    for i in range(4):
        sy = -0.24 + i * 0.16
        add_beveled_box(bm, Vector((0.0, sy, 0.295)), Vector((1.44, 0.14, 0.035)), Euler((0, 0, 0)), 0.005, m_wood, segs=1, smooth=False)

    # Thick 6-plank beveled tabletop (top around Z=0.90)
    for i in range(6):
        py = -0.375 + i * 0.15
        add_beveled_box(bm, Vector((0.0, py, 0.85)), Vector((1.84, 0.140, 0.10)), Euler((0, 0, 0)), 0.010, m_wood, segs=1, smooth=False)
    # Apron skirts
    for sy in (-0.38, 0.38):
        add_beveled_box(bm, Vector((0.0, sy, 0.76)), Vector((1.56, 0.055, 0.10)), Euler((0, 0, 0)), 0.006, m_bark, segs=1, smooth=False)

    # Forged bench anvil on right side (+X)
    add_beveled_box(bm, Vector((0.46, 0.02, 0.93)), Vector((0.30, 0.20, 0.06)), Euler((0, 0, 0)), 0.008, m_iron, segs=1, smooth=False)
    add_beveled_box(bm, Vector((0.46, 0.02, 0.99)), Vector((0.20, 0.13, 0.09)), Euler((0, 0, 0)), 0.008, m_iron, segs=1, smooth=False)
    add_beveled_box(bm, Vector((0.44, 0.02, 1.07)), Vector((0.36, 0.17, 0.085)), Euler((0, 0, 0)), 0.008, m_iron, segs=1, smooth=False)
    add_cylinder(bm, Vector((0.69, 0.02, 1.07)), 0.065, 0.015, 0.19, Euler((0, math.pi * 0.5, 0)), m_iron, segs=10, smooth=True)

    # Front vise jaw & screw handle (Blender -Y is front facing Unity +Z)
    add_beveled_box(bm, Vector((-0.54, -0.49, 0.80)), Vector((0.34, 0.07, 0.16)), Euler((0, 0, 0)), 0.008, m_iron, segs=1, smooth=False)
    add_cylinder(bm, Vector((-0.54, -0.56, 0.79)), 0.022, 0.022, 0.12, Euler((math.pi * 0.5, 0, 0)), m_iron, segs=8, smooth=True)
    add_cylinder(bm, Vector((-0.54, -0.60, 0.79)), 0.012, 0.012, 0.26, Euler((0, 0.4, math.pi * 0.5)), m_iron, segs=8, smooth=True)

    # Resting carpenter mallet + leather tool roll on left
    add_cylinder(bm, Vector((-0.34, 0.08, 0.925)), 0.018, 0.016, 0.34, Euler((math.pi * 0.5, 0, 0.42)), m_wood, segs=8, smooth=True)
    add_beveled_box(bm, Vector((-0.41, 0.22, 0.945)), Vector((0.16, 0.085, 0.085)), Euler((0, 0, 0.42)), 0.010, m_bark, segs=1, smooth=False)
    add_cylinder(bm, Vector((-0.08, 0.24, 0.935)), 0.042, 0.042, 0.26, Euler((0, math.pi * 0.5, -0.2)), m_leather, segs=10, smooth=True)

    export_custom_fbx(obj, bm, BUILD_OUT, "BUILD_Workbench.fbx")
    return obj


def build_respawn_bed() -> bpy.types.Object:
    """Pillow at Blender (0, +0.68, 0.52) -> Unity (0, 0.52, -0.68)."""
    obj, bm = make_obj("BUILD_RespawnBed")
    m_bark = mat_slot(obj, "Mat_PBR_BarkPine")
    m_wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    m_leather = mat_slot(obj, "Mat_PBR_LeatherFabric")
    m_cloth = mat_slot(obj, "Mat_PBR_ClothTunic")
    m_pillow = mat_slot(obj, "Mat_PBR_PaperParchment")

    # 4 corner posts (taller headboard posts at +Y)
    for sx in (-0.51, 0.51):
        add_cylinder(bm, Vector((sx, 0.95, 0.44)), 0.068, 0.060, 0.88, Euler((0, 0, 0)), m_bark, segs=10, smooth=True)
        add_cylinder(bm, Vector((sx, -0.95, 0.29)), 0.065, 0.058, 0.58, Euler((0, 0, 0)), m_bark, segs=10, smooth=True)
        add_ellipsoid(bm, Vector((sx, 0.95, 0.90)), Vector((0.068, 0.068, 0.045)), Euler((0, 0, 0)), m_wood, subdiv=1)
        add_ellipsoid(bm, Vector((sx, -0.95, 0.60)), Vector((0.064, 0.064, 0.040)), Euler((0, 0, 0)), m_wood, subdiv=1)

    # Frame rails & headboard slats
    for sx in (-0.51, 0.51):
        add_beveled_box(bm, Vector((sx, 0.0, 0.24)), Vector((0.09, 1.94, 0.16)), Euler((0, 0, 0)), 0.012, m_bark, segs=1, smooth=False)
    for sy in (-0.95, 0.95):
        add_beveled_box(bm, Vector((0.0, sy, 0.24)), Vector((1.06, 0.09, 0.16)), Euler((0, 0, 0)), 0.012, m_bark, segs=1, smooth=False)
    for hz in (0.50, 0.68, 0.80):
        add_beveled_box(bm, Vector((0.0, 0.95, hz)), Vector((1.00, 0.065, 0.11)), Euler((0, 0, 0)), 0.008, m_wood, segs=1, smooth=False)

    # Slatted mattress base
    for i in range(6):
        add_beveled_box(bm, Vector((0.0, -0.74 + i * 0.30, 0.29)), Vector((0.98, 0.18, 0.04)), Euler((0, 0, 0)), 0.006, m_wood, segs=1, smooth=False)

    # Padded woven mattress
    add_beveled_box(bm, Vector((0.0, -0.02, 0.395)), Vector((0.94, 1.82, 0.17)), Euler((0, 0, 0)), 0.045, m_leather, segs=2, smooth=True)

    # Folded woven wool blanket draped over lower two-thirds (-Y foot end)
    add_beveled_box(bm, Vector((0.0, -0.34, 0.445)), Vector((1.00, 1.20, 0.12)), Euler((0, 0, 0)), 0.042, m_cloth, segs=2, smooth=True)
    # Turned-back top cuff fold
    add_beveled_box(bm, Vector((0.0, 0.22, 0.50)), Vector((0.99, 0.24, 0.065)), Euler((0.08, 0, 0)), 0.022, m_pillow, segs=2, smooth=True)

    # Plump sculpted linen pillow at Blender (0, +0.68, 0.52) -> Unity (0, 0.52, -0.68)
    add_ellipsoid(bm, Vector((0.0, 0.68, 0.53)), Vector((0.37, 0.18, 0.085)), Euler((-0.14, 0.0, 0.02)), m_pillow, subdiv=3, smooth=True)

    export_custom_fbx(obj, bm, BUILD_OUT, "BUILD_RespawnBed.fbx")
    return obj


def build_storage_chest() -> bpy.types.Object:
    """Iron lock hasp at Blender (0, -0.34, 0.45) -> Unity (0, 0.45, +0.34)."""
    obj, bm = make_obj("BUILD_StorageChest")
    m_wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    m_bark = mat_slot(obj, "Mat_PBR_BarkPine")
    m_iron = mat_slot(obj, "Mat_PBR_IronForged")

    # Plinth feet
    for sx in (-0.48, 0.48):
        add_beveled_box(bm, Vector((sx, 0.0, 0.04)), Vector((0.12, 0.64, 0.08)), Euler((0, 0, 0)), 0.010, m_bark, segs=1, smooth=False)

    # Plank box body
    add_beveled_box(bm, Vector((0.0, 0.0, 0.34)), Vector((1.06, 0.64, 0.52)), Euler((0, 0, 0)), 0.016, m_wood, segs=1, smooth=False)

    # Dark trim corner bands & bottom rim
    for sx in (-0.52, 0.52):
        for sy in (-0.31, 0.31):
            add_beveled_box(bm, Vector((sx, sy, 0.34)), Vector((0.055, 0.055, 0.54)), Euler((0, 0, 0)), 0.006, m_iron, segs=1, smooth=False)
    add_beveled_box(bm, Vector((0.0, 0.0, 0.595)), Vector((1.10, 0.68, 0.06)), Euler((0, 0, 0)), 0.010, m_bark, segs=1, smooth=False)

    # Arched barrel-vaulted lid made of sculpted curved staves
    n_staves = 7
    for i in range(n_staves):
        ang = -0.82 + (i / (n_staves - 1)) * 1.64
        sy = math.sin(ang) * 0.30
        sz = 0.61 + math.cos(ang) * 0.145
        add_beveled_box(
            bm,
            Vector((0.0, sy, sz)),
            Vector((1.08, 0.12, 0.058)),
            Euler((-ang, 0.0, 0.0)),
            0.008,
            m_bark if i in (0, n_staves - 1) else m_wood,
            segs=1,
            smooth=False,
        )
    # Lid end-caps
    for sx in (-0.525, 0.525):
        add_cylinder(bm, Vector((sx, 0.0, 0.60)), 0.31, 0.31, 0.05, Euler((0, math.pi * 0.5, 0)), m_bark, segs=12, smooth=False)

    # 3 forged iron arch straps
    for sx in (-0.42, 0.0, 0.42):
        pts = [Vector((sx, math.sin(a) * 0.345, 0.61 + math.cos(a) * 0.175)) for a in [-1.05 + k * 0.21 for k in range(11)]]
        add_swept_tube(bm, pts, [0.026] * len(pts), [0.016] * len(pts), m_iron, segs=6, smooth=False)

    # Front lock plate & clasp hasp at Blender -Y -> Unity +Z
    add_beveled_box(bm, Vector((0.0, -0.335, 0.47)), Vector((0.18, 0.04, 0.18)), Euler((0, 0, 0)), 0.008, m_iron, segs=1, smooth=False)
    add_beveled_box(bm, Vector((0.0, -0.358, 0.52)), Vector((0.068, 0.032, 0.15)), Euler((0.08, 0, 0)), 0.006, m_iron, segs=1, smooth=False)
    add_cylinder(bm, Vector((0.0, -0.365, 0.43)), 0.026, 0.026, 0.025, Euler((math.pi * 0.5, 0, 0)), m_iron, segs=10, smooth=True)

    # Side drop-ring handles
    for sx in (-0.55, 0.55):
        add_beveled_box(bm, Vector((sx, 0.0, 0.40)), Vector((0.03, 0.14, 0.08)), Euler((0, 0, 0)), 0.005, m_iron, segs=1, smooth=False)
        pts = [Vector((sx + (0.028 if sx > 0 else -0.028), math.cos(a) * 0.065, 0.35 + math.sin(a) * 0.055)) for a in [k * math.tau / 10 for k in range(11)]]
        add_swept_tube(bm, pts, [0.011] * len(pts), [0.011] * len(pts), m_iron, segs=6, cap_ends=False)

    export_custom_fbx(obj, bm, BUILD_OUT, "BUILD_StorageChest.fbx")
    return obj


def build_spike_trap() -> bpy.types.Object:
    obj, bm = make_obj("BUILD_SpikeTrap")
    m_bark = mat_slot(obj, "Mat_PBR_BarkPine")
    m_wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    m_iron = mat_slot(obj, "Mat_PBR_IronForged")
    m_rope = mat_slot(obj, "Mat_PBR_LeatherFabric")
    rng = random.Random(109)

    # Heavy lashed perimeter timber frame anchored at Z=-0.04
    for sy in (-0.68, 0.0, 0.68):
        add_beveled_box(bm, Vector((0.0, sy, 0.05)), Vector((1.62, 0.16, 0.14)), Euler((0, 0, 0)), 0.016, m_bark, segs=1, smooth=False)
    for sx in (-0.68, 0.0, 0.68):
        add_beveled_box(bm, Vector((sx, 0.0, 0.06)), Vector((0.16, 1.62, 0.14)), Euler((0, 0, 0)), 0.016, m_bark, segs=1, smooth=False)

    # 9 sharpened tilted wooden stakes with iron tips & rope lashings
    for ix in (-1, 0, 1):
        for iy in (-1, 0, 1):
            px = ix * 0.45
            py = iy * 0.45
            tx = rng.uniform(-0.10, 0.10) + iy * 0.05
            ty = rng.uniform(-0.10, 0.10) - ix * 0.05
            rot = Euler((tx, ty, rng.uniform(0, math.tau)))
            rm = rot.to_matrix()
            p0 = Vector((px, py, 0.02))
            p_mid = p0 + rm @ Vector((0, 0, 0.68))
            p_tip = p0 + rm @ Vector((0, 0, 0.94))
            add_swept_tube(bm, [p0, p_mid], [0.082, 0.036], [0.082, 0.036], m_wood, segs=8, smooth=True)
            add_swept_tube(bm, [p0 + rm @ Vector((0, 0, 0.60)), p_tip], [0.039, 0.004], [0.039, 0.004], m_iron, segs=8, smooth=True)
            add_cylinder(bm, p0 + rm @ Vector((0, 0, 0.12)), 0.086, 0.082, 0.075, rot, m_rope, segs=8, smooth=True)

    export_custom_fbx(obj, bm, BUILD_OUT, "BUILD_SpikeTrap.fbx")
    return obj


def build_crop_plot() -> bpy.types.Object:
    """Hollow raised planter box — NO solid floor filling interior so Unity SoilBed (1.38x0.14x1.38 at Y=0.28)
    sits cleanly inside without any Z-fighting."""
    obj, bm = make_obj("BUILD_CropPlot")
    m_wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    m_bark = mat_slot(obj, "Mat_PBR_BarkPine")
    m_iron = mat_slot(obj, "Mat_PBR_IronForged")

    # 4 corner anchor posts (anchored Z=-0.10 for slopes)
    for sx in (-0.78, 0.78):
        for sy in (-0.78, 0.78):
            add_beveled_box(bm, Vector((sx, sy, 0.16)), Vector((0.15, 0.15, 0.52)), Euler((0, 0, 0)), 0.016, m_bark, segs=1, smooth=False)
            add_beveled_box(bm, Vector((sx, sy, 0.425)), Vector((0.165, 0.165, 0.035)), Euler((0, 0, 0)), 0.006, m_iron, segs=1, smooth=False)

    # 2 stacked plank tiers on all 4 sides leaving interior X/Y in [-0.71, +0.71] completely HOLLOW
    for z_tier in (0.09, 0.25):
        for sy in (-0.76, 0.76):
            add_beveled_box(bm, Vector((0.0, sy, z_tier)), Vector((1.56, 0.09, 0.15)), Euler((0, 0, 0)), 0.010, m_wood, segs=1, smooth=False)
        for sx in (-0.76, 0.76):
            add_beveled_box(bm, Vector((sx, 0.0, z_tier)), Vector((0.09, 1.56, 0.15)), Euler((0, 0, 0)), 0.010, m_wood, segs=1, smooth=False)

    # Beveled wide top cap lip framing the soil bed nicely
    for sy in (-0.76, 0.76):
        add_beveled_box(bm, Vector((0.0, sy, 0.36)), Vector((1.66, 0.14, 0.065)), Euler((0, 0, 0)), 0.010, m_bark, segs=1, smooth=False)
    for sx in (-0.76, 0.76):
        add_beveled_box(bm, Vector((sx, 0.0, 0.36)), Vector((0.14, 1.40, 0.065)), Euler((0, 0, 0)), 0.010, m_bark, segs=1, smooth=False)

    export_custom_fbx(obj, bm, BUILD_OUT, "BUILD_CropPlot.fbx")
    return obj


def build_stone_smelter() -> bpy.types.Object:
    """Glowing arched firebox opening at Blender (0, -0.48, 0.32) -> Unity (0, 0.32, +0.48)."""
    obj, bm = make_obj("BUILD_StoneSmelter")
    m_stone = mat_slot(obj, "Mat_PBR_StoneFlint")
    m_stone_n = mat_slot(obj, "Mat_PBR_StoneNeutral")
    m_iron = mat_slot(obj, "Mat_PBR_IronForged")
    m_ember = mat_slot(obj, "Mat_PBR_EmberGlow")
    m_ash = mat_slot(obj, "Mat_PBR_MeatBurnt")

    # Sculpted beehive smelter core anchored at Z=-0.12
    profile = [
        (0.72, -0.12),
        (0.74, 0.08),
        (0.68, 0.45),
        (0.60, 0.85),
        (0.46, 1.24),
        (0.32, 1.40),
        (0.29, 1.88),
        (0.34, 1.98),
        (0.21, 1.98),
        (0.19, 1.60),
    ]
    add_lathed_organic(bm, Vector((0, 0, 0)), profile, m_stone, segs=14, lobe_count=7, lobe_amp=0.04, smooth=False, cap_bottom=True, cap_top=False)

    # Ring of irregular fitted masonry stones around base
    for i in range(10):
        a = i * math.tau / 10.0
        if abs(math.sin(a) + 1.0) < 0.22 and math.cos(a) < 0.3:
            continue  # leave mouth clear at -Y
        add_craggy_stone(
            bm,
            Vector((math.cos(a) * 0.68, math.sin(a) * 0.68, 0.09)),
            Vector((0.20, 0.16, 0.18)),
            Euler((0.05, 0.08, a)),
            300 + i,
            m_stone_n if i % 3 == 0 else m_stone,
            subdiv=1,
            flatten_bottom=True,
        )

    # Forged iron reinforcing chimney bands
    for bz, brad in ((0.88, 0.60), (1.30, 0.43), (1.76, 0.305)):
        pts = [Vector((math.cos(a) * brad, math.sin(a) * brad, bz)) for a in [k * math.tau / 14 for k in range(15)]]
        add_swept_tube(bm, pts, [0.022] * len(pts), [0.032] * len(pts), m_iron, segs=6, cap_ends=False)

    # Front arched hearth firebox facing Blender -Y (Unity +Z)
    for sx in (-0.23, 0.23):
        add_beveled_box(bm, Vector((sx, -0.56, 0.27)), Vector((0.12, 0.26, 0.48)), Euler((0.06, 0, 0)), 0.016, m_stone_n, segs=1, smooth=False)
    add_beveled_box(bm, Vector((0.0, -0.54, 0.54)), Vector((0.58, 0.28, 0.13)), Euler((0.06, 0, 0)), 0.018, m_stone_n, segs=1, smooth=False)
    # Stone hearth lip apron
    add_beveled_box(bm, Vector((0.0, -0.68, 0.06)), Vector((0.68, 0.30, 0.14)), Euler((0, 0, 0)), 0.018, m_stone, segs=1, smooth=False)
    # Recessed glowing molten/ember core & iron grate bars
    add_beveled_box(bm, Vector((0.0, -0.49, 0.28)), Vector((0.36, 0.18, 0.38)), Euler((0, 0, 0)), 0.020, m_ember, segs=1, smooth=True)
    for gx in (-0.11, 0.0, 0.11):
        add_cylinder(bm, Vector((gx, -0.61, 0.28)), 0.012, 0.012, 0.42, Euler((0.06, 0, 0)), m_iron, segs=6, smooth=True)
    # Ash spill mound in front
    add_ellipsoid(bm, Vector((0.0, -0.78, 0.05)), Vector((0.26, 0.16, 0.06)), Euler((0, 0, 0)), m_ash, subdiv=1)

    export_custom_fbx(obj, bm, BUILD_OUT, "BUILD_StoneSmelter.fbx")
    return obj


def build_deadfall_trap() -> bpy.types.Object:
    obj, bm = make_obj("BUILD_DeadfallTrap")
    m_bark = mat_slot(obj, "Mat_PBR_BarkPine")
    m_wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    m_rope = mat_slot(obj, "Mat_PBR_LeatherFabric")
    m_iron = mat_slot(obj, "Mat_PBR_IronForged")

    # Heavy ground sill rails anchored at Z=-0.04
    for sy in (-0.42, 0.42):
        add_beveled_box(bm, Vector((0.0, sy, 0.04)), Vector((1.98, 0.13, 0.11)), Euler((0, 0, 0)), 0.014, m_bark, segs=1, smooth=False)
    for sx in (-0.92, 0.92):
        add_beveled_box(bm, Vector((sx, 0.0, 0.05)), Vector((0.14, 0.96, 0.11)), Euler((0, 0, 0)), 0.014, m_wood, segs=1, smooth=False)
        # Stout A-frame legs rising to peak Z=1.52
        for sy in (-0.42, 0.42):
            add_swept_tube(
                bm,
                [Vector((sx, sy, 0.04)), Vector((sx, 0.0, 1.54))],
                [0.068, 0.052],
                [0.068, 0.052],
                m_bark,
                segs=8,
                smooth=True,
            )
        # Peak iron bracket & lashing wrap
        add_ellipsoid(bm, Vector((sx, 0.0, 1.44)), Vector((0.11, 0.10, 0.095)), Euler((0, 0, 0)), m_rope, subdiv=1)
        add_cylinder(bm, Vector((sx, 0.0, 1.38)), 0.025, 0.025, 0.22, Euler((math.pi * 0.5, 0, 0)), m_iron, segs=8)

    # Central figure-4 trigger stake & cross-lever
    add_cylinder(bm, Vector((0.0, 0.0, 0.28)), 0.036, 0.022, 0.60, Euler((0, 0, 0)), m_wood, segs=7, smooth=True)
    add_swept_tube(bm, [Vector((-0.34, 0.0, 0.14)), Vector((0.0, 0.0, 0.54)), Vector((0.46, 0.0, 0.46))], [0.020, 0.018, 0.016], [0.020, 0.018, 0.016], m_wood, segs=6)

    export_custom_fbx(obj, bm, BUILD_OUT, "BUILD_DeadfallTrap.fbx")
    return obj


def build_deadfall_heavy_log() -> bpy.types.Object:
    """Centered at (0,0,0) for HeavyLogPivot at Unity Y=1.38."""
    obj, bm = make_obj("BUILD_DeadfallHeavyLog")
    m_bark = mat_slot(obj, "Mat_PBR_BarkPine")
    m_stone = mat_slot(obj, "Mat_PBR_StoneFlint")
    m_iron = mat_slot(obj, "Mat_PBR_IronForged")
    m_rope = mat_slot(obj, "Mat_PBR_LeatherFabric")

    # Massive rough-hewn timber beam X=-1.05..+1.05
    add_cylinder(bm, Vector((0.0, 0.0, 0.0)), 0.195, 0.180, 2.12, Euler((0, math.pi * 0.5, 0)), m_bark, segs=12, smooth=True)
    # Iron end bands
    for ex in (-0.98, 0.98):
        add_cylinder(bm, Vector((ex, 0.0, 0.0)), 0.200, 0.198, 0.07, Euler((0, math.pi * 0.5, 0)), m_iron, segs=12, smooth=False)

    # Heavy ballast boulder strapped to top
    add_craggy_stone(bm, Vector((0.0, 0.0, 0.20)), Vector((0.40, 0.30, 0.28)), Euler((0.08, -0.05, 0.2)), 401, m_stone, subdiv=2)
    for rx in (-0.24, 0.24):
        pts = [Vector((rx, math.cos(a) * 0.215, math.sin(a) * 0.225 + 0.06)) for a in [k * math.tau / 12 for k in range(13)]]
        add_swept_tube(bm, pts, [0.022] * len(pts), [0.022] * len(pts), m_rope, segs=6, cap_ends=False)

    # 4 downward forged-iron drop spikes
    for sx in (-0.72, -0.26, 0.26, 0.72):
        add_cylinder(bm, Vector((sx, 0.0, -0.23)), 0.006, 0.044, 0.26, Euler((0, 0, 0)), m_iron, segs=8, smooth=True)

    export_custom_fbx(obj, bm, BUILD_OUT, "BUILD_DeadfallHeavyLog.fbx")
    return obj


def build_brazier_palisade() -> bpy.types.Object:
    """Elevated iron fire basket at Blender (0, -0.30, 1.86) -> Unity (0, 1.86, +0.30),
    matching PalisadeFireLight (0, 2.08, +0.30) & PalisadeFlames (0, 1.92, +0.30)."""
    obj, bm = make_obj("BUILD_BrazierPalisade")
    m_bark = mat_slot(obj, "Mat_PBR_BarkPine")
    m_wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    m_iron = mat_slot(obj, "Mat_PBR_IronForged")
    m_ember = mat_slot(obj, "Mat_PBR_EmberGlow")
    m_rope = mat_slot(obj, "Mat_PBR_LeatherFabric")

    # 5 stout sharpened palisade logs anchored Z=-0.18
    for p in range(-2, 3):
        px = p * 0.56
        h_var = (abs(p) % 2) * 0.08
        add_cylinder(bm, Vector((px, 0.0, 0.89 + h_var * 0.5)), 0.145, 0.125, 2.16 + h_var, Euler((0, 0, 0)), m_bark, segs=10, smooth=True)
        add_cylinder(bm, Vector((px, 0.0, 2.18 + h_var)), 0.124, 0.012, 0.44, Euler((0, 0, 0)), m_wood, segs=10, smooth=True)
        # Rope lashing collars at crossbeams
        for lz in (0.62, 1.24):
            add_cylinder(bm, Vector((px, 0.0, lz)), 0.150, 0.148, 0.075, Euler((0, 0, 0)), m_rope, segs=10, smooth=True)

    # Dual horizontal heavy crossbeams
    for lz in (0.62, 1.24):
        add_beveled_box(bm, Vector((0.0, 0.0, lz)), Vector((2.86, 0.28, 0.16)), Euler((0, 0, 0)), 0.016, m_wood, segs=1, smooth=False)

    # Cantilevered iron bracket arm holding fire basket forward at Blender -Y = -0.30 (Unity +Z = +0.30)
    add_beveled_box(bm, Vector((0.0, -0.18, 1.48)), Vector((0.12, 0.34, 0.10)), Euler((0, 0, 0)), 0.010, m_iron, segs=1, smooth=False)
    add_swept_tube(bm, [Vector((0.0, -0.05, 1.26)), Vector((0.0, -0.30, 1.60))], [0.028, 0.026], [0.028, 0.026], m_iron, segs=8)

    # Caged iron brazier bowl & vertical ribs centered at Blender (0, -0.30, 1.60..1.90)
    add_bowl_shell(bm, Vector((0.0, -0.30, 1.60)), 0.17, 0.31, 0.28, 0.032, m_iron, segs=12)
    for r in range(6):
        a = r * math.tau / 6.0
        add_swept_tube(
            bm,
            [
                Vector((math.cos(a) * 0.18, -0.30 + math.sin(a) * 0.18, 1.62)),
                Vector((math.cos(a) * 0.33, -0.30 + math.sin(a) * 0.33, 1.94)),
            ],
            [0.016, 0.014],
            [0.016, 0.014],
            m_iron,
            segs=6,
        )
    # Glowing ember mound
    add_ellipsoid(bm, Vector((0.0, -0.30, 1.84)), Vector((0.24, 0.24, 0.12)), Euler((0, 0, 0)), m_ember, subdiv=2, smooth=True)

    export_custom_fbx(obj, bm, BUILD_OUT, "BUILD_BrazierPalisade.fbx")
    return obj


def main() -> None:
    reset_scene()
    builders = [
        ("Floor", build_floor),
        ("Wall", build_wall),
        ("Doorway", build_doorway),
        ("Roof", build_roof),
        ("Campfire", build_campfire),
        ("Workbench", build_workbench),
        ("RespawnBed", build_respawn_bed),
        ("StorageChest", build_storage_chest),
        ("SpikeTrap", build_spike_trap),
        ("CropPlot", build_crop_plot),
        ("StoneSmelter", build_stone_smelter),
        ("DeadfallTrap", build_deadfall_trap),
        ("DeadfallHeavyLog", build_deadfall_heavy_log),
        ("BrazierPalisade", build_brazier_palisade),
    ]
    objs: list[tuple[str, bpy.types.Object]] = []
    for name, fn in builders:
        o = fn()
        o.data.calc_loop_triangles()
        print(f"[Build5A] {name}: tris={len(o.data.loop_triangles)}, mats={len(o.data.materials)}")
        objs.append((name, o))

    # Re-scale slightly for sheet presentation only (FBXs already exported at exact 1:1 meter scale!)
    for _, o in objs:
        o.scale = (0.42, 0.42, 0.42)
    save_and_render_sheet(
        objs,
        blend_filename="PROPS_Batch5A_BuildPieces.blend",
        sheet_filename="blender_v29_buildpieces_sheet.png",
        cols=5,
        cell_x=1.65,
        cell_y=1.55,
        res_x=1920,
        res_y=1150,
        cam_dist=10.6,
        lens=36.0,
        rot_deg=(24.0, 0.0, -28.0),
    )


if __name__ == "__main__":
    main()
