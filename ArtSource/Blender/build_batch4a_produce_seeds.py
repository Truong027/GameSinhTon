#!/usr/bin/env python3
"""Build 35 sculpted mid-poly real-world Seed, Crop & Fruit/Nut FBX props for EmberIsle v26 Batch 4A.

Covers:
  - 15 Seed Pouches (with pleated gathered lips, double twine ties, wax/tag seals & spilled seeds)
  - 12 Farmable Crops (Turnip, Carrot, Potato, Tomato, Corn, Wheat, Cabbage, Pumpkin, Strawberry, Onion, Garlic, ChiliPepper)
  -  8 Orchard Fruits & Nuts (RedApple, GreenPear, IslandPeach, GoldenLemon, WildOrange, Coconut, IslandBanana, WildAcorn)

Target: ~250–900 tris (500–1,100 hero props), Y-up, clean UV unwrap, calibrated non-plastic PBR slots.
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
    add_curved_leaf,
    add_cylinder,
    add_ellipsoid,
    add_gathered_pouch,
    add_lathed_organic,
    add_swept_tube,
    finalize_and_export,
    mat_slot,
    reset_scene,
    save_and_render_sheet,
)


def make_seed_pouch(
    obj: bpy.types.Object,
    bm: bmesh.types.BMesh,
    contents_mat: str,
    pouch_mat: str = "Mat_PBR_PaperParchment",
    label_mat: str | None = None,
    seed_count: int = 4,
    seed_r: float = 0.010,
    seal_mat: str | None = None,
) -> None:
    m_p = mat_slot(obj, pouch_mat)
    m_t = mat_slot(obj, "Mat_PBR_LeatherFabric")
    m_c = mat_slot(obj, contents_mat)
    m_l = mat_slot(obj, label_mat or contents_mat)
    m_s = mat_slot(obj, seal_mat) if seal_mat else None
    add_gathered_pouch(
        bm,
        center=Vector((0.0, 0.0, -0.075)),
        radius=0.062,
        height=0.150,
        mat_pouch=m_p,
        mat_tie=m_t,
        mat_label=m_l,
        mat_contents=m_c,
        seed_count=seed_count,
        seal_mat=m_s,
        seed_r=seed_r,
    )


def build_turnip(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_white = mat_slot(obj, "Mat_PBR_ProduceCream")
    m_purple = mat_slot(obj, "Mat_PBR_ProducePurple")
    m_leaf = mat_slot(obj, "Mat_PBR_LeafFresh")
    m_stem = mat_slot(obj, "Mat_PBR_LeafDeep")

    # White bulbous lower root
    add_lathed_organic(
        bm,
        Vector((0, 0, -0.06)),
        [
            (0.0, -0.062),
            (0.008, -0.042),
            (0.022, -0.020),
            (0.056, 0.004),
            (0.068, 0.028),
            (0.062, 0.050),
            (0.042, 0.064),
            (0.0, 0.066),
        ],
        m_white,
        segs=14,
        lobe_count=5,
        lobe_amp=0.04,
        asym_x=0.006,
    )
    # Purple-violet crown shoulder cap overlapping top
    add_lathed_organic(
        bm,
        Vector((0, 0, -0.06)),
        [
            (0.067, 0.029),
            (0.065, 0.046),
            (0.050, 0.062),
            (0.026, 0.072),
            (0.0, 0.075),
        ],
        m_purple,
        segs=14,
        lobe_count=5,
        lobe_amp=0.04,
        asym_x=0.006,
    )
    # Arched leafy crown
    for k in range(5):
        a = (k / 5.0) * math.tau + 0.2
        pitch = -0.78 - 0.14 * (k % 2)
        add_swept_tube(
            bm,
            [Vector((0, 0, 0.012)), Vector((math.cos(a) * 0.022, math.sin(a) * 0.022, 0.058))],
            [0.005, 0.004],
            [0.005, 0.004],
            m_stem,
            segs=5,
        )
        add_curved_leaf(
            bm,
            Vector((math.cos(a) * 0.018, math.sin(a) * 0.018, 0.050)),
            length=0.095 + 0.018 * (k % 2),
            width=0.044,
            arch=0.032,
            cup=0.008,
            rot=Euler((0.0, pitch, a)),
            mat_idx=m_leaf,
            steps=4,
            thickness=0.0025,
        )


def build_carrot(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_org = mat_slot(obj, "Mat_PBR_ProduceOrange")
    m_stem = mat_slot(obj, "Mat_PBR_LeafDeep")
    m_leaf = mat_slot(obj, "Mat_PBR_LeafFresh")

    # Ribbed organic curved carrot body
    prof = [
        (0.0, -0.115),
        (0.009, -0.090),
        (0.017, -0.058),
        (0.024, -0.020),
        (0.030, 0.018),
        (0.034, 0.048),
        (0.032, 0.072),
        (0.020, 0.082),
        (0.0, 0.084),
    ]
    add_lathed_organic(bm, Vector((0, 0, 0)), prof, m_org, segs=12, lobe_count=6, lobe_amp=0.035, asym_x=0.010, asym_y=0.004)
    # Feathery compound greens
    for k in range(5):
        a = (k / 5.0) * math.tau + 0.15
        p0 = Vector((math.cos(a) * 0.008, math.sin(a) * 0.008, 0.078))
        p1 = Vector((math.cos(a) * 0.032, math.sin(a) * 0.032, 0.132))
        p2 = Vector((math.cos(a) * 0.056, math.sin(a) * 0.056, 0.168))
        add_swept_tube(bm, [p0, p1, p2], [0.0045, 0.0032, 0.0020], [0.0045, 0.0032, 0.0020], m_stem, segs=5)
        add_curved_leaf(bm, p1, 0.058, 0.026, 0.016, 0.005, Euler((0.0, -0.55, a + 0.4)), m_leaf, steps=3, thickness=0.002)
        add_curved_leaf(bm, p1, 0.052, 0.024, 0.014, 0.005, Euler((0.0, -0.75, a - 0.4)), m_leaf, steps=3, thickness=0.002)


def build_potato(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_skin = mat_slot(obj, "Mat_PBR_ProduceBrown")
    m_eye = mat_slot(obj, "Mat_PBR_BarkPine")

    # Hero lumpy tuber + smaller companion
    add_lathed_organic(
        bm,
        Vector((-0.020, 0.0, 0.0)),
        [
            (0.0, -0.048),
            (0.032, -0.040),
            (0.046, -0.015),
            (0.050, 0.014),
            (0.040, 0.042),
            (0.022, 0.060),
            (0.0, 0.064),
        ],
        m_skin,
        segs=12,
        rot=Euler((0.18, 1.35, 0.25)),
        lobe_count=3,
        lobe_amp=0.12,
        asym_x=0.010,
    )
    add_lathed_organic(
        bm,
        Vector((0.056, 0.034, -0.020)),
        [
            (0.0, -0.034),
            (0.024, -0.026),
            (0.034, 0.0),
            (0.028, 0.026),
            (0.0, 0.038),
        ],
        m_skin,
        segs=10,
        rot=Euler((-0.3, 1.1, -0.5)),
        lobe_count=3,
        lobe_amp=0.10,
    )
    # Recessed dark potato eyes
    for pos in [Vector((-0.036, -0.036, 0.018)), Vector((0.002, -0.042, -0.012)), Vector((-0.048, 0.010, -0.022)), Vector((0.038, 0.002, -0.008))]:
        add_ellipsoid(bm, pos, Vector((0.008, 0.006, 0.005)), Euler((0.2, 0.3, 0.1)), m_eye, subdiv=1)


def build_tomato(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_red = mat_slot(obj, "Mat_PBR_ProduceRed")
    m_leaf = mat_slot(obj, "Mat_PBR_LeafDeep")

    def tomato_body(pos: Vector, rad: float, lobes: int = 5) -> None:
        add_lathed_organic(
            bm,
            pos,
            [
                (0.0, -rad * 0.68),
                (rad * 0.62, -rad * 0.64),
                (rad * 0.96, -rad * 0.32),
                (rad * 1.02, 0.0),
                (rad * 0.92, rad * 0.38),
                (rad * 0.56, rad * 0.62),
                (rad * 0.16, rad * 0.48),  # stem dimple
                (0.0, rad * 0.46),
            ],
            m_red,
            segs=14,
            lobe_count=lobes,
            lobe_amp=0.055,
        )
        # Star calyx sepals
        for k in range(5):
            a = (k / 5.0) * math.tau
            add_curved_leaf(
                bm,
                pos + Vector((0, 0, rad * 0.52)),
                length=rad * 0.52,
                width=rad * 0.18,
                arch=rad * 0.10,
                cup=0.003,
                rot=Euler((0.0, 0.22, a)),
                mat_idx=m_leaf,
                steps=2,
                thickness=0.0022,
            )

    tomato_body(Vector((-0.022, 0.0, 0.0)), 0.058, lobes=5)
    tomato_body(Vector((0.046, 0.026, -0.012)), 0.042, lobes=4)
    # Linking vine stem
    add_swept_tube(
        bm,
        [Vector((-0.022, 0.0, 0.028)), Vector((-0.010, 0.008, 0.068)), Vector((0.028, 0.022, 0.062)), Vector((0.046, 0.026, 0.012))],
        [0.0055, 0.005, 0.0045, 0.0045],
        [0.0055, 0.005, 0.0045, 0.0045],
        m_leaf,
        segs=5,
    )


def build_corn(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_cob = mat_slot(obj, "Mat_PBR_ProduceYellow")
    m_husk = mat_slot(obj, "Mat_PBR_LeafFresh")
    m_silk = mat_slot(obj, "Mat_PBR_ProduceCopper")
    m_stem = mat_slot(obj, "Mat_PBR_BarkPine")

    # Plump kernel cob with subtle vertical rows & ringed bumps
    cob_prof = []
    steps = 12
    for i in range(steps + 1):
        t = i / steps
        z = -0.088 + t * 0.182
        base_r = 0.032 * math.sin(min(1.0, t * 0.92 + 0.12) * math.pi * 0.85) + 0.008 * (1.0 - t)
        if i == 0 or i == steps:
            base_r = 0.0
        else:
            base_r *= (1.0 + 0.08 * math.sin(i * math.pi))
        cob_prof.append((base_r, z))
    add_lathed_organic(bm, Vector((0, 0, 0.015)), cob_prof, m_cob, segs=12, lobe_count=6, lobe_amp=0.06)

    # Stem stub
    add_cylinder(bm, Vector((0, 0, -0.082)), 0.012, 0.016, 0.028, Euler((0, 0, 0)), m_stem, segs=8)
    # 3 peeled-back rounded husks cradling the lower cob
    for k in range(3):
        a = (k / 3.0) * math.tau + 0.35
        add_curved_leaf(
            bm,
            Vector((math.cos(a) * 0.015, math.sin(a) * 0.015, -0.072)),
            length=0.140,
            width=0.068,
            arch=-0.022,
            cup=-0.010,
            rot=Euler((0.0, -1.24, a)),
            mat_idx=m_husk,
            steps=5,
            thickness=0.0032,
        )
    # Wispy golden-copper silk tassel at crown
    for k in range(4):
        a = (k / 4.0) * math.tau
        add_swept_tube(
            bm,
            [Vector((0, 0, 0.105)), Vector((math.cos(a) * 0.014, math.sin(a) * 0.014, 0.126)), Vector((math.cos(a) * 0.026, math.sin(a) * 0.026, 0.118))],
            [0.0035, 0.0028, 0.0018],
            [0.0035, 0.0028, 0.0018],
            m_silk,
            segs=4,
        )


def build_wheat(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_wheat = mat_slot(obj, "Mat_PBR_LeafWheat")
    m_tie = mat_slot(obj, "Mat_PBR_LeatherFabric")
    m_gold = mat_slot(obj, "Mat_PBR_ProduceYellow")

    # Gather 9 gracefully fanning stalks tied at waist
    for k in range(9):
        a = (k / 9.0) * math.tau
        spread = 0.016 if k == 0 else 0.064
        dx = math.cos(a) * spread
        dy = math.sin(a) * spread * 0.85
        p0 = Vector((-dx * 0.35, -dy * 0.35, -0.110))
        p1 = Vector((0.0, 0.0, -0.025))
        p2 = Vector((dx * 0.58, dy * 0.58, 0.060))
        p3 = Vector((dx * 1.05, dy * 1.05, 0.118))
        add_swept_tube(bm, [p0, p1, p2, p3], [0.0045, 0.0042, 0.0038, 0.0030], [0.0045, 0.0042, 0.0038, 0.0030], m_wheat, segs=5)
        # Multi-lobed wheat ear head
        dir_v = (p3 - p2).normalized()
        ear_rot = dir_v.to_track_quat("Z", "Y").to_euler()
        add_lathed_organic(
            bm,
            p2 + (p3 - p2) * 0.65,
            [(0.0, -0.044), (0.013, -0.022), (0.016, 0.0), (0.013, 0.024), (0.007, 0.042), (0.0, 0.052)],
            m_gold if (k % 2 == 0) else m_wheat,
            segs=7,
            rot=ear_rot,
            lobe_count=3,
            lobe_amp=0.22,
        )
    # Waist twine wrap
    add_cylinder(bm, Vector((0, 0, -0.026)), 0.022, 0.024, 0.022, Euler((0, 0, 0)), m_tie, segs=12)


def build_cabbage(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_core = mat_slot(obj, "Mat_PBR_ProduceGreen")
    m_leaf = mat_slot(obj, "Mat_PBR_LeafFresh")
    m_outer = mat_slot(obj, "Mat_PBR_LeafDeep")
    m_stem = mat_slot(obj, "Mat_PBR_ProduceCream")

    # Crisp layered inner heart
    add_lathed_organic(
        bm,
        Vector((0, 0, 0)),
        [(0.0, -0.058), (0.048, -0.050), (0.072, -0.018), (0.076, 0.020), (0.056, 0.054), (0.0, 0.066)],
        m_core,
        segs=14,
        lobe_count=6,
        lobe_amp=0.055,
    )
    # Cut pale stem stub at base
    add_cylinder(bm, Vector((0, 0, -0.062)), 0.020, 0.025, 0.022, Euler((0, 0, 0)), m_stem, segs=10)
    # Two rings of broad rounded cupped outer leaves hugging closely around the round cabbage heart
    for ring_i, (cnt, r_base, ang_spread, h_top, mat) in enumerate([
        (5, 0.078, 1.48, 0.058, m_leaf),
        (5, 0.088, 1.62, 0.044, m_outer),
    ]):
        for k in range(cnt):
            a_center = (k / cnt) * math.tau + ring_i * 0.62
            u_steps = 5
            v_steps = 4
            grid_o = []
            grid_i = []
            for vi in range(v_steps + 1):
                vt = vi / v_steps  # 0 bottom -> 1 rounded ruffled top lip
                phi = -1.15 + vt * (1.15 + math.asin(min(0.95, h_top / r_base)))
                flare = 1.0 + (0.14 if ring_i == 1 else 0.06) * math.pow(vt, 2.0)
                w_scale = 0.55 + 0.45 * math.sin(vt * math.pi * 0.78)
                row_o = []
                row_i = []
                for ui in range(u_steps + 1):
                    ut = (ui / u_steps) - 0.5
                    ang = a_center + ut * ang_spread * w_scale
                    ruffle = 0.005 * math.sin(ut * 10.0) * math.pow(vt, 1.8)
                    rad_o = (r_base * flare + ruffle) * math.cos(phi)
                    rad_i = rad_o - 0.0045
                    zz = r_base * math.sin(phi) + 0.004 * math.sin(ut * math.pi)
                    row_o.append(bm.verts.new(Vector((math.cos(ang) * rad_o, math.sin(ang) * rad_o, zz))))
                    row_i.append(bm.verts.new(Vector((math.cos(ang) * rad_i, math.sin(ang) * rad_i, zz))))
                grid_o.append(row_o)
                grid_i.append(row_i)
            for vi in range(v_steps):
                for ui in range(u_steps):
                    fo = bm.faces.new((grid_o[vi][ui], grid_o[vi][ui + 1], grid_o[vi + 1][ui + 1], grid_o[vi + 1][ui]))
                    fo.material_index = mat
                    fo.smooth = True
                    fi = bm.faces.new((grid_i[vi][ui], grid_i[vi + 1][ui], grid_i[vi + 1][ui + 1], grid_i[vi][ui + 1]))
                    fi.material_index = mat
                    fi.smooth = True
            # Stitch rounded outer edge along top lip
            for ui in range(u_steps):
                fe = bm.faces.new((grid_o[v_steps][ui], grid_o[v_steps][ui + 1], grid_i[v_steps][ui + 1], grid_i[v_steps][ui]))
                fe.material_index = mat
                fe.smooth = True


def build_pumpkin(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_org = mat_slot(obj, "Mat_PBR_ProduceOrange")
    m_stem = mat_slot(obj, "Mat_PBR_BarkPine")
    m_vine = mat_slot(obj, "Mat_PBR_LeafDeep")

    # Deeply 10-ribbed oblate heirloom pumpkin
    add_lathed_organic(
        bm,
        Vector((0, 0, 0)),
        [
            (0.0, -0.048),
            (0.036, -0.066),
            (0.078, -0.056),
            (0.098, -0.020),
            (0.098, 0.020),
            (0.076, 0.054),
            (0.034, 0.062),
            (0.016, 0.044),  # top well
            (0.0, 0.040),
        ],
        m_org,
        segs=20,
        lobe_count=10,
        lobe_amp=0.10,
    )
    # Curved ribbed woody stem
    add_swept_tube(
        bm,
        [Vector((0, 0, 0.038)), Vector((0.006, 0.002, 0.072)), Vector((0.022, -0.008, 0.098)), Vector((0.034, -0.012, 0.108))],
        [0.022, 0.015, 0.011, 0.008],
        [0.020, 0.014, 0.010, 0.008],
        m_stem,
        segs=7,
    )
    # Curling vine tendril
    add_swept_tube(
        bm,
        [Vector((0.014, -0.006, 0.078)), Vector((0.046, 0.018, 0.082)), Vector((0.062, 0.036, 0.066)), Vector((0.052, 0.052, 0.052))],
        [0.004, 0.0032, 0.0026, 0.002],
        [0.004, 0.0032, 0.0026, 0.002],
        m_vine,
        segs=5,
    )


def build_strawberry(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_red = mat_slot(obj, "Mat_PBR_BerryOrganic")
    m_leaf = mat_slot(obj, "Mat_PBR_LeafFresh")
    m_seed = mat_slot(obj, "Mat_PBR_ProduceYellow")

    def single_berry(pos: Vector, sc: float, tilt: Euler) -> None:
        add_lathed_organic(
            bm,
            pos,
            [
                (0.0, -0.042 * sc),
                (0.016 * sc, -0.028 * sc),
                (0.032 * sc, -0.004 * sc),
                (0.036 * sc, 0.016 * sc),
                (0.026 * sc, 0.030 * sc),
                (0.0, 0.034 * sc),
            ],
            m_red,
            segs=10,
            rot=tilt,
            lobe_count=5,
            lobe_amp=0.05,
        )
        rm = tilt.to_matrix()
        for k in range(5):
            a = (k / 5.0) * math.tau
            add_curved_leaf(
                bm,
                pos + rm @ Vector((0, 0, 0.036 * sc)),
                length=0.034 * sc,
                width=0.016 * sc,
                arch=0.005 * sc,
                cup=0.002,
                rot=(rm @ Euler((0.0, 0.25, a)).to_matrix()).to_euler(),
                mat_idx=m_leaf,
                steps=2,
                thickness=0.0018,
            )
        # Subtle surface achenes (golden seeds)
        for k in range(4):
            a = (k / 4.0) * math.tau + 0.3
            sp = pos + rm @ Vector((math.cos(a) * 0.031 * sc, math.sin(a) * 0.031 * sc, 0.006 * sc))
            add_ellipsoid(bm, sp, Vector((0.003 * sc, 0.003 * sc, 0.004 * sc)), Euler((0, 0, a)), m_seed, subdiv=0)

    single_berry(Vector((-0.028, -0.010, 0.0)), 1.0, Euler((0.18, -0.25, 0.0)))
    single_berry(Vector((0.032, -0.006, -0.008)), 0.86, Euler((0.20, 0.32, 0.4)))
    single_berry(Vector((0.004, 0.034, -0.012)), 0.80, Euler((-0.25, 0.12, -0.3)))
    # Shared green stem cluster
    add_swept_tube(bm, [Vector((-0.020, -0.006, 0.028)), Vector((0.0, 0.004, 0.070)), Vector((0.026, -0.002, 0.024))], [0.004, 0.0045, 0.004], [0.004, 0.0045, 0.004], m_leaf, segs=5)


def build_onion(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_skin = mat_slot(obj, "Mat_PBR_ProduceCopper")
    m_root = mat_slot(obj, "Mat_PBR_BarkPine")
    m_neck = mat_slot(obj, "Mat_PBR_LeafWheat")

    add_lathed_organic(
        bm,
        Vector((0, 0, -0.012)),
        [
            (0.0, -0.048),
            (0.038, -0.044),
            (0.062, -0.018),
            (0.064, 0.012),
            (0.050, 0.044),
            (0.022, 0.072),
            (0.014, 0.098),
            (0.0, 0.102),
        ],
        m_skin,
        segs=14,
        lobe_count=7,
        lobe_amp=0.03,
        asym_x=0.004,
    )
    # Dry pinched top twist & papery root tuft
    add_swept_tube(bm, [Vector((0, 0, 0.078)), Vector((0.008, -0.006, 0.112)), Vector((0.020, -0.010, 0.124))], [0.010, 0.007, 0.004], [0.010, 0.007, 0.004], m_neck, segs=5)
    for k in range(5):
        a = (k / 5.0) * math.tau
        add_swept_tube(
            bm,
            [Vector((math.cos(a) * 0.010, math.sin(a) * 0.010, -0.058)), Vector((math.cos(a) * 0.022, math.sin(a) * 0.022, -0.078))],
            [0.0032, 0.0018],
            [0.0032, 0.0018],
            m_root,
            segs=4,
        )


def build_garlic(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_cream = mat_slot(obj, "Mat_PBR_ProduceCream")
    m_root = mat_slot(obj, "Mat_PBR_BarkPine")
    m_stalk = mat_slot(obj, "Mat_PBR_LeafWheat")

    # Sculpted 6-clove ridged bulb
    add_lathed_organic(
        bm,
        Vector((-0.012, 0.0, 0.0)),
        [
            (0.0, -0.040),
            (0.034, -0.036),
            (0.056, -0.014),
            (0.058, 0.014),
            (0.042, 0.040),
            (0.018, 0.062),
            (0.012, 0.088),
            (0.0, 0.092),
        ],
        m_cream,
        segs=18,
        lobe_count=6,
        lobe_amp=0.14,
    )
    add_cylinder(bm, Vector((-0.012, 0.0, -0.042)), 0.020, 0.016, 0.012, Euler((0, 0, 0)), m_root, segs=10)
    add_cylinder(bm, Vector((-0.012, 0.0, 0.086)), 0.011, 0.009, 0.028, Euler((0.08, 0.10, 0.0)), m_stalk, segs=8)
    # 2 loose curved garlic cloves beside bulb
    for pos, rot in [(Vector((0.052, -0.024, -0.024)), Euler((0.35, 1.0, -0.6))), (Vector((0.048, 0.022, -0.028)), Euler((-0.28, 1.15, 0.4)))]:
        add_lathed_organic(
            bm,
            pos,
            [(0.0, -0.026), (0.016, -0.014), (0.018, 0.006), (0.008, 0.024), (0.0, 0.032)],
            m_cream,
            segs=8,
            rot=rot,
            asym_x=0.005,
        )


def build_chili_pepper(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_red = mat_slot(obj, "Mat_PBR_ProduceRed")
    m_green = mat_slot(obj, "Mat_PBR_LeafDeep")

    def one_chili(base: Vector, yaw: float, length: float, curve: float) -> None:
        pts = []
        rxs = []
        rzs = []
        rm = Euler((0, 0, yaw)).to_matrix()
        for i in range(8):
            t = i / 7.0
            local = Vector((t * length, math.sin(t * math.pi * 0.9) * curve, -t * 0.036 - t * t * 0.022))
            pts.append(base + rm @ local)
            rad = 0.022 * (1.0 - t * 0.86) * (0.78 + 0.22 * math.sin(t * math.pi * 0.7))
            rxs.append(max(0.003, rad))
            rzs.append(max(0.003, rad * 0.90))
        add_swept_tube(bm, pts, rxs, rzs, m_red, segs=9)
        # Green flared calyx + curved stem
        stem_dir = (pts[0] - pts[1]).normalized()
        add_swept_tube(
            bm,
            [pts[0] + stem_dir * 0.004, pts[0] + stem_dir * 0.032 + Vector((0, 0, 0.018)), pts[0] + stem_dir * 0.048 + Vector((0, 0, 0.032))],
            [0.014, 0.0055, 0.004],
            [0.014, 0.0055, 0.004],
            m_green,
            segs=7,
        )

    one_chili(Vector((-0.056, -0.010, 0.028)), -0.35, 0.145, 0.028)
    one_chili(Vector((-0.048, 0.020, 0.014)), 0.42, 0.130, -0.024)


def build_red_apple(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_red = mat_slot(obj, "Mat_PBR_ProduceRed")
    m_stem = mat_slot(obj, "Mat_PBR_BarkPine")
    m_leaf = mat_slot(obj, "Mat_PBR_LeafFresh")

    add_lathed_organic(
        bm,
        Vector((0, 0, 0)),
        [
            (0.0, -0.044),
            (0.020, -0.054),
            (0.046, -0.046),
            (0.060, -0.014),
            (0.062, 0.016),
            (0.052, 0.046),
            (0.026, 0.054),
            (0.010, 0.034),  # deep apple stem hollow
            (0.0, 0.030),
        ],
        m_red,
        segs=16,
        lobe_count=5,
        lobe_amp=0.045,
        asym_x=0.003,
    )
    add_swept_tube(bm, [Vector((0, 0, 0.030)), Vector((0.005, 0.002, 0.062)), Vector((0.014, -0.004, 0.082))], [0.0048, 0.0042, 0.0038], [0.0048, 0.0042, 0.0038], m_stem, segs=6)
    add_curved_leaf(bm, Vector((0.006, 0.002, 0.060)), 0.056, 0.030, 0.016, 0.006, Euler((0.0, 0.25, 0.45)), m_leaf, steps=4, thickness=0.0024)


def build_green_pear(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_grn = mat_slot(obj, "Mat_PBR_ProduceGreen")
    m_stem = mat_slot(obj, "Mat_PBR_BarkPine")
    m_leaf = mat_slot(obj, "Mat_PBR_LeafDeep")

    add_lathed_organic(
        bm,
        Vector((0, 0, 0)),
        [
            (0.0, -0.056),
            (0.030, -0.062),
            (0.056, -0.040),
            (0.058, -0.008),
            (0.042, 0.024),
            (0.028, 0.050),
            (0.020, 0.072),
            (0.008, 0.068),
            (0.0, 0.064),
        ],
        m_grn,
        segs=16,
        lobe_count=5,
        lobe_amp=0.03,
        asym_x=0.007,
    )
    add_swept_tube(bm, [Vector((0.002, 0, 0.064)), Vector((0.010, 0.002, 0.092)), Vector((0.020, -0.004, 0.104))], [0.0045, 0.004, 0.0038], [0.0045, 0.004, 0.0038], m_stem, segs=6)
    add_curved_leaf(bm, Vector((0.008, 0.002, 0.086)), 0.048, 0.024, 0.012, 0.005, Euler((0.0, 0.30, -0.6)), m_leaf, steps=3, thickness=0.0022)


def build_island_peach(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_peach = mat_slot(obj, "Mat_PBR_ProducePeach")
    m_stem = mat_slot(obj, "Mat_PBR_BarkPine")
    m_leaf = mat_slot(obj, "Mat_PBR_LeafFresh")

    # Plump peach with unmistakable cleft crease along one side
    segs = 16
    profile = [
        (0.0, -0.056),
        (0.028, -0.050),
        (0.054, -0.024),
        (0.060, 0.008),
        (0.054, 0.038),
        (0.034, 0.056),
        (0.010, 0.042),
        (0.0, 0.038),
    ]
    rings = []
    for rad, zz in profile:
        if rad <= 1e-5:
            rings.append([bm.verts.new(Vector((0, 0, zz)))])
        else:
            ring = []
            for s in range(segs):
                a = (s / segs) * math.tau
                # Single peach suture groove at a = 0
                cleft = 1.0 - 0.13 * math.exp(-((math.sin(a * 0.5)) ** 2) * 18.0)
                ring.append(bm.verts.new(Vector((math.cos(a) * rad * cleft, math.sin(a) * rad, zz))))
            rings.append(ring)
    for pi in range(len(rings) - 1):
        r0, r1 = rings[pi], rings[pi + 1]
        if len(r0) == 1:
            for s in range(segs):
                sn = (s + 1) % segs
                f = bm.faces.new((r0[0], r1[sn], r1[s]))
                f.material_index = m_peach
                f.smooth = True
        elif len(r1) == 1:
            for s in range(segs):
                sn = (s + 1) % segs
                f = bm.faces.new((r0[s], r0[sn], r1[0]))
                f.material_index = m_peach
                f.smooth = True
        else:
            for s in range(segs):
                sn = (s + 1) % segs
                f = bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
                f.material_index = m_peach
                f.smooth = True
    add_cylinder(bm, Vector((0, 0, 0.052)), 0.005, 0.004, 0.028, Euler((0.15, 0.1, 0)), m_stem, segs=6)
    add_curved_leaf(bm, Vector((0, 0, 0.054)), 0.068, 0.022, 0.014, 0.005, Euler((0.0, 0.18, 0.8)), m_leaf, steps=4, thickness=0.002)
    add_curved_leaf(bm, Vector((0, 0, 0.054)), 0.058, 0.020, 0.012, 0.004, Euler((0.0, 0.34, 2.3)), m_leaf, steps=4, thickness=0.002)


def build_golden_lemon(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_yel = mat_slot(obj, "Mat_PBR_ProduceYellow")
    m_leaf = mat_slot(obj, "Mat_PBR_LeafDeep")
    m_stem = mat_slot(obj, "Mat_PBR_BarkPine")

    # Tapered oval citrus with authentic umbos (nipples) at both ends
    add_lathed_organic(
        bm,
        Vector((0, 0, 0)),
        [
            (0.0, -0.072),
            (0.014, -0.064),
            (0.022, -0.050),
            (0.044, -0.028),
            (0.050, 0.0),
            (0.044, 0.028),
            (0.022, 0.052),
            (0.015, 0.064),
            (0.0, 0.072),
        ],
        m_yel,
        segs=14,
        rot=Euler((0.15, 1.38, 0.25)),
        lobe_count=5,
        lobe_amp=0.02,
    )
    add_cylinder(bm, Vector((-0.072, -0.014, 0.014)), 0.006, 0.004, 0.022, Euler((0, 1.35, 0.25)), m_stem, segs=6)
    add_curved_leaf(bm, Vector((-0.066, -0.012, 0.018)), 0.054, 0.028, 0.014, 0.006, Euler((0.0, -0.25, 1.9)), m_leaf, steps=4, thickness=0.0024)


def build_wild_orange(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_org = mat_slot(obj, "Mat_PBR_ProduceOrange")
    m_leaf = mat_slot(obj, "Mat_PBR_LeafDeep")
    m_stem = mat_slot(obj, "Mat_PBR_BarkPine")

    add_lathed_organic(
        bm,
        Vector((0, 0, 0)),
        [
            (0.0, -0.052),
            (0.032, -0.048),
            (0.056, -0.026),
            (0.062, 0.0),
            (0.056, 0.028),
            (0.034, 0.048),
            (0.0, 0.052),
        ],
        m_org,
        segs=16,
        lobe_count=8,
        lobe_amp=0.018,
    )
    # Calyx button & twin citrus leaves
    add_cylinder(bm, Vector((0, 0, 0.054)), 0.011, 0.009, 0.008, Euler((0, 0, 0)), m_leaf, segs=8)
    add_cylinder(bm, Vector((0, 0, 0.064)), 0.0045, 0.004, 0.020, Euler((0.1, 0.1, 0)), m_stem, segs=6)
    add_curved_leaf(bm, Vector((0, 0, 0.060)), 0.056, 0.028, 0.012, 0.006, Euler((0.0, 0.22, 0.5)), m_leaf, steps=3, thickness=0.0024)
    add_curved_leaf(bm, Vector((0, 0, 0.060)), 0.046, 0.024, 0.010, 0.005, Euler((0.0, 0.30, -1.6)), m_leaf, steps=3, thickness=0.0024)


def build_coconut(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_husk = mat_slot(obj, "Mat_PBR_BarkPine")
    m_meat = mat_slot(obj, "Mat_PBR_ProduceCream")
    m_shell = mat_slot(obj, "Mat_PBR_ProduceBrown")
    m_milk = mat_slot(obj, "Mat_PBR_CrystalGem")

    # Whole fibrous coconut tilted back + cracked open half revealing thick white meat
    add_lathed_organic(
        bm,
        Vector((-0.028, 0.024, 0.004)),
        [(0.0, -0.058), (0.042, -0.048), (0.060, -0.012), (0.058, 0.026), (0.036, 0.056), (0.0, 0.066)],
        m_husk,
        segs=14,
        rot=Euler((0.25, -0.30, 0.2)),
        lobe_count=3,
        lobe_amp=0.07,
    )
    # Open half bowl sitting in front
    segs = 14
    rm = Euler((0.55, 0.22, -0.45)).to_matrix()
    center = Vector((0.042, -0.024, -0.016))
    prof = [
        (0.0, -0.052, m_shell),
        (0.038, -0.040, m_husk),
        (0.056, -0.008, m_husk),
        (0.058, 0.012, m_shell),
        (0.052, 0.014, m_meat),
        (0.040, 0.006, m_meat),
        (0.030, -0.016, m_meat),
        (0.0, -0.026, m_milk),
    ]
    rings = []
    for rad, zz, _ in prof:
        if rad <= 1e-5:
            rings.append([bm.verts.new(center + rm @ Vector((0, 0, zz)))])
        else:
            rings.append([
                bm.verts.new(center + rm @ Vector((math.cos((s / segs) * math.tau) * rad, math.sin((s / segs) * math.tau) * rad, zz)))
                for s in range(segs)
            ])
    for pi in range(len(rings) - 1):
        r0, r1 = rings[pi], rings[pi + 1]
        fm = prof[pi + 1][2]
        if len(r0) == 1:
            for s in range(segs):
                sn = (s + 1) % segs
                f = bm.faces.new((r0[0], r1[sn], r1[s]))
                f.material_index = fm
                f.smooth = True
        elif len(r1) == 1:
            for s in range(segs):
                sn = (s + 1) % segs
                f = bm.faces.new((r0[s], r0[sn], r1[0]))
                f.material_index = fm
                f.smooth = True
        else:
            for s in range(segs):
                sn = (s + 1) % segs
                f = bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
                f.material_index = fm
                f.smooth = True


def build_island_banana(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_yel = mat_slot(obj, "Mat_PBR_ProduceYellow")
    m_crown = mat_slot(obj, "Mat_PBR_LeafDeep")
    m_tip = mat_slot(obj, "Mat_PBR_MeatBurnt")

    # Iconic hand of 4 curved 5-sided bananas joined at a fibrous crown stalk
    for k in range(4):
        spread_y = (k - 1.5) * 0.026
        yaw = (k - 1.5) * 0.14
        pts = []
        rxs = []
        rzs = []
        for i in range(7):
            t = i / 6.0
            x = -0.088 + t * 0.175
            z = 0.048 - math.sin(t * math.pi) * 0.072 - (1.0 - t) * 0.008
            y = spread_y + math.sin(t * math.pi) * yaw * 0.08
            pts.append(Vector((x, y, z)))
            rad = 0.020 * math.sin(min(1.0, t * 0.88 + 0.06) * math.pi) + 0.004
            rxs.append(rad)
            rzs.append(rad * 0.92)
        add_swept_tube(bm, pts, rxs, rzs, m_yel, segs=6, smooth=True)
        # Blossom tip
        add_ellipsoid(bm, pts[0] + Vector((-0.003, 0, 0)), Vector((0.0045, 0.0042, 0.0042)), Euler((0, 0, 0)), m_tip, subdiv=0)
    # Thick crown stem joining all 4 necks
    add_swept_tube(
        bm,
        [Vector((0.086, -0.042, 0.046)), Vector((0.094, 0.0, 0.056)), Vector((0.086, 0.042, 0.046))],
        [0.011, 0.016, 0.011],
        [0.011, 0.014, 0.011],
        m_crown,
        segs=7,
    )
    add_cylinder(bm, Vector((0.106, 0.0, 0.066)), 0.011, 0.009, 0.032, Euler((0, 0.95, 0)), m_crown, segs=7)


def build_wild_acorn(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_nut = mat_slot(obj, "Mat_PBR_ProduceCopper")
    m_cap = mat_slot(obj, "Mat_PBR_BarkPine")
    m_leaf = mat_slot(obj, "Mat_PBR_LeafWheat")

    def single_acorn(pos: Vector, rot: Euler, sc: float = 1.0) -> None:
        add_lathed_organic(
            bm,
            pos,
            [
                (0.0, -0.040 * sc),
                (0.010 * sc, -0.028 * sc),
                (0.026 * sc, -0.010 * sc),
                (0.030 * sc, 0.014 * sc),
                (0.024 * sc, 0.028 * sc),
                (0.0, 0.030 * sc),
            ],
            m_nut,
            segs=10,
            rot=rot,
        )
        # Bumpy cupola cap overlapping upper third
        add_lathed_organic(
            bm,
            pos,
            [
                (0.032 * sc, 0.010 * sc),
                (0.034 * sc, 0.022 * sc),
                (0.026 * sc, 0.036 * sc),
                (0.008 * sc, 0.044 * sc),
                (0.005 * sc, 0.060 * sc),
                (0.0, 0.062 * sc),
            ],
            m_cap,
            segs=10,
            rot=rot,
            lobe_count=8,
            lobe_amp=0.06,
        )

    single_acorn(Vector((-0.028, -0.014, 0.0)), Euler((0.35, -0.45, 0.2)), 1.0)
    single_acorn(Vector((0.032, -0.006, -0.008)), Euler((0.28, 0.55, -0.3)), 0.90)
    single_acorn(Vector((0.004, 0.036, -0.014)), Euler((-0.42, 0.12, 0.4)), 0.84)
    # Dry oak twig & autumn leaf
    add_swept_tube(bm, [Vector((-0.022, -0.010, 0.050)), Vector((0.0, 0.0, 0.068)), Vector((0.038, 0.008, 0.062))], [0.005, 0.0055, 0.0045], [0.005, 0.0055, 0.0045], m_cap, segs=5)
    add_curved_leaf(bm, Vector((0.0, 0.0, 0.066)), 0.072, 0.036, 0.014, 0.006, Euler((0.0, 0.18, 1.35)), m_leaf, steps=4, thickness=0.0022)


BUILDERS = {
    # 1. 15 Seed Pouches
    "BerrySeed": lambda o, bm: make_seed_pouch(o, bm, "Mat_PBR_BerryOrganic", "Mat_PBR_LeatherFabric", "Mat_PBR_BerryOrganic", 4, 0.009, "Mat_PBR_ProduceRed"),
    "EmberHerbSeed": lambda o, bm: make_seed_pouch(o, bm, "Mat_PBR_ProduceOrange", "Mat_PBR_PaperParchment", "Mat_PBR_LeafFresh", 4, 0.009, "Mat_PBR_ProduceRed"),
    "SunRootSeed": lambda o, bm: make_seed_pouch(o, bm, "Mat_PBR_LeafWheat", "Mat_PBR_LeatherFabric", "Mat_PBR_ProduceYellow", 4, 0.010, "Mat_PBR_ProduceCopper"),
    "TurnipSeed": lambda o, bm: make_seed_pouch(o, bm, "Mat_PBR_ProducePurple", "Mat_PBR_PaperParchment", "Mat_PBR_ProducePurple", 4, 0.008),
    "CarrotSeed": lambda o, bm: make_seed_pouch(o, bm, "Mat_PBR_ProduceOrange", "Mat_PBR_PaperParchment", "Mat_PBR_ProduceOrange", 4, 0.008),
    "PotatoSeed": lambda o, bm: make_seed_pouch(o, bm, "Mat_PBR_ProduceBrown", "Mat_PBR_LeatherFabric", "Mat_PBR_ProduceBrown", 3, 0.014),
    "TomatoSeed": lambda o, bm: make_seed_pouch(o, bm, "Mat_PBR_ProduceRed", "Mat_PBR_PaperParchment", "Mat_PBR_ProduceRed", 4, 0.008),
    "CornSeed": lambda o, bm: make_seed_pouch(o, bm, "Mat_PBR_ProduceYellow", "Mat_PBR_LeatherFabric", "Mat_PBR_ProduceYellow", 5, 0.010),
    "WheatSeed": lambda o, bm: make_seed_pouch(o, bm, "Mat_PBR_LeafWheat", "Mat_PBR_LeatherFabric", "Mat_PBR_LeafWheat", 5, 0.009),
    "CabbageSeed": lambda o, bm: make_seed_pouch(o, bm, "Mat_PBR_LeafFresh", "Mat_PBR_PaperParchment", "Mat_PBR_LeafFresh", 4, 0.008),
    "PumpkinSeed": lambda o, bm: make_seed_pouch(o, bm, "Mat_PBR_ProduceCream", "Mat_PBR_LeatherFabric", "Mat_PBR_ProduceOrange", 4, 0.012),
    "StrawberrySeed": lambda o, bm: make_seed_pouch(o, bm, "Mat_PBR_BerryOrganic", "Mat_PBR_PaperParchment", "Mat_PBR_BerryOrganic", 4, 0.008),
    "OnionSeed": lambda o, bm: make_seed_pouch(o, bm, "Mat_PBR_ProduceCopper", "Mat_PBR_PaperParchment", "Mat_PBR_ProduceCopper", 4, 0.009),
    "GarlicSeed": lambda o, bm: make_seed_pouch(o, bm, "Mat_PBR_ProduceCream", "Mat_PBR_LeatherFabric", "Mat_PBR_ProduceCream", 3, 0.013),
    "ChiliPepperSeed": lambda o, bm: make_seed_pouch(o, bm, "Mat_PBR_ProduceRed", "Mat_PBR_PaperParchment", "Mat_PBR_ProduceRed", 4, 0.009, "Mat_PBR_ProduceOrange"),
    # 2. 12 Farmable Crops
    "Turnip": build_turnip,
    "Carrot": build_carrot,
    "Potato": build_potato,
    "Tomato": build_tomato,
    "Corn": build_corn,
    "Wheat": build_wheat,
    "Cabbage": build_cabbage,
    "Pumpkin": build_pumpkin,
    "Strawberry": build_strawberry,
    "Onion": build_onion,
    "Garlic": build_garlic,
    "ChiliPepper": build_chili_pepper,
    # 3. 8 Orchard Fruits & Nuts
    "RedApple": build_red_apple,
    "GreenPear": build_green_pear,
    "IslandPeach": build_island_peach,
    "GoldenLemon": build_golden_lemon,
    "WildOrange": build_wild_orange,
    "Coconut": build_coconut,
    "IslandBanana": build_island_banana,
    "WildAcorn": build_wild_acorn,
}


def main() -> int:
    reset_scene()
    objs = []
    for item_id, fn in BUILDERS.items():
        mesh = bpy.data.meshes.new(f"Mesh_PROP_{item_id}")
        obj = bpy.data.objects.new(f"PROP_{item_id}", mesh)
        bpy.context.collection.objects.link(obj)
        bm = bmesh.new()
        fn(obj, bm)
        tris, mats, dims = finalize_and_export(obj, bm, item_id)
        print(f"[Batch4A] {item_id:18s} | tris={tris:4d} | mats={mats} | dims=({dims[0]:.2f},{dims[1]:.2f},{dims[2]:.2f})")
        objs.append((item_id, obj))

    save_and_render_sheet(
        objs,
        "PROPS_Batch4A_ProduceSeeds.blend",
        "blender_props_batch4a_sheet.png",
        cols=7,
        cell_x=0.34,
        cell_y=0.30,
        res_x=2100,
        res_y=1200,
        cam_dist=3.9,
        lens=44.0,
        rot_deg=(28.0, -8.0, 22.0),
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
