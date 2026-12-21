#!/usr/bin/env python3
"""Build 50 sculpted realistic Seafood FBX props for EmberIsle Batch 3A (#134-#183)."""

from __future__ import annotations

import math
import os
import sys
import bpy
import bmesh
from mathutils import Euler, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from batch3_common import (
    add_beveled_box,
    add_cylinder,
    add_ellipsoid,
    add_fin_blade,
    add_swept_tube,
    finalize_and_export,
    mat_slot,
    reset_scene,
    save_and_render_sheet,
)


def build_fish(
    obj: bpy.types.Object,
    bm: bmesh.types.BMesh,
    body_mat: str,
    fin_mat: str,
    accent_mat: str,
    length: float = 0.28,
    height: float = 0.09,
    width: float = 0.042,
    tail_spread: float = 0.068,
    snout_len: float = 0.0,
    stripe_count: int = 0,
    spiky: bool = False,
    lantern: bool = False,
    flat: bool = False,
) -> None:
    m_body = mat_slot(obj, body_mat)
    m_fin = mat_slot(obj, fin_mat)
    m_acc = mat_slot(obj, accent_mat)
    m_eye = mat_slot(obj, "Mat_PBR_ObsidianGlass")

    hl = length * 0.5
    if flat:
        height, width = width * 0.85, height * 1.15

    # Streamlined lofted body along X (+X head, -X tail)
    pts = [
        Vector((-hl, 0.0, 0.0)),
        Vector((-hl * 0.55, 0.0, 0.002)),
        Vector((-hl * 0.05, 0.0, 0.005)),
        Vector((hl * 0.48, 0.0, 0.003)),
        Vector((hl, 0.0, -0.004)),
    ]
    rxs = [width * 0.14, width * 0.40, width * 0.56, width * 0.46, width * 0.12]
    rzs = [height * 0.18, height * 0.44, height * 0.54, height * 0.44, height * 0.14]
    add_swept_tube(bm, pts, rxs, rzs, m_body, segs=10, smooth=True, cap_ends=True)

    # Forked tail fin
    add_fin_blade(
        bm,
        Vector((-hl * 0.92, 0, 0.010)),
        Vector((-hl * 0.92, 0, -0.010)),
        Vector((-hl - tail_spread * 0.85, 0, tail_spread * 0.65)),
        Vector((-hl - tail_spread * 0.85, 0, -tail_spread * 0.65)),
        0.007,
        m_fin,
    )
    # Dorsal & pectoral fins
    add_fin_blade(
        bm,
        Vector((-hl * 0.25, 0, height * 0.42)),
        Vector((hl * 0.22, 0, height * 0.40)),
        Vector((-hl * 0.36, 0, height * (0.98 if spiky else 0.78))),
        Vector((hl * 0.16, 0, height * (0.86 if spiky else 0.68))),
        0.006,
        m_fin,
    )
    for sy in (-1.0, 1.0):
        add_fin_blade(
            bm,
            Vector((hl * 0.28, sy * width * 0.38, -height * 0.08)),
            Vector((hl * 0.10, sy * width * 0.38, -height * 0.14)),
            Vector((-hl * 0.02, sy * width * 0.92, -height * 0.22)),
            Vector((hl * 0.06, sy * width * 0.76, -height * 0.26)),
            0.005,
            m_fin,
        )
        # Eyes
        add_ellipsoid(bm, Vector((hl * 0.62, sy * width * 0.32, height * 0.16)), Vector((0.010, 0.008, 0.010)), Euler((0, 0, 0)), m_eye, subdiv=1)

    if snout_len > 0.0:
        add_swept_tube(
            bm,
            [Vector((hl * 0.88, 0, 0)), Vector((hl + snout_len, 0, 0.004))],
            [width * 0.14, 0.003],
            [height * 0.12, 0.003],
            m_acc,
            segs=6,
        )

    for i in range(stripe_count):
        sx = -hl * 0.42 + (i / max(1, stripe_count - 1)) * (hl * 0.82)
        add_beveled_box(bm, Vector((sx, 0, height * 0.08)), Vector((0.012, width * 0.92, height * 0.66)), Euler((0, 0.15, 0)), 0.002, m_acc, segs=1, smooth=False)

    if spiky:
        for i in range(5):
            ang = -0.7 + i * 0.35
            add_swept_tube(
                bm,
                [Vector((math.sin(ang) * hl * 0.4, 0, height * 0.34)), Vector((math.sin(ang) * hl * 0.55, 0, height * 0.98))],
                [0.007, 0.002],
                [0.007, 0.002],
                m_acc,
                segs=5,
            )

    if lantern:
        m_glow = mat_slot(obj, "Mat_PBR_CrystalConduit")
        add_swept_tube(
            bm,
            [Vector((hl * 0.62, 0, height * 0.36)), Vector((hl * 0.95, 0, height * 0.86)), Vector((hl * 1.15, 0, height * 0.62))],
            [0.005, 0.004, 0.003],
            [0.005, 0.004, 0.003],
            m_fin,
            segs=5,
        )
        add_ellipsoid(bm, Vector((hl * 1.18, 0, height * 0.54)), Vector((0.020, 0.018, 0.020)), Euler((0, 0, 0)), m_glow, subdiv=1)


def build_eel(obj: bpy.types.Object, bm: bmesh.types.BMesh, body_mat: str, fin_mat: str, crest_mat: str, length: float = 0.38, thickness: float = 0.028) -> None:
    m_b = mat_slot(obj, body_mat)
    m_f = mat_slot(obj, fin_mat)
    m_c = mat_slot(obj, crest_mat)
    pts = [Vector((-length * 0.5 + (i / 6.0) * length, math.sin(i * 1.05) * 0.055, math.cos(i * 0.65) * 0.012)) for i in range(7)]
    rxs = [thickness * 0.38, thickness * 0.65, thickness * 0.88, thickness, thickness * 0.95, thickness * 0.82, thickness * 0.55]
    rzs = [r * 1.25 for r in rxs]
    add_swept_tube(bm, pts, rxs, rzs, m_b, segs=8, smooth=True)
    # Continuous flowing dorsal crest
    for i in range(5):
        add_fin_blade(bm, pts[i] + Vector((0, 0, rzs[i] * 0.8)), pts[i + 1] + Vector((0, 0, rzs[i + 1] * 0.8)), pts[i] + Vector((0, 0, rzs[i] * 1.85)), pts[i + 1] + Vector((0, 0, rzs[i + 1] * 1.85)), 0.005, m_f)
    add_ellipsoid(bm, pts[-1] + Vector((0.016, 0, 0.012)), Vector((0.018, 0.014, 0.016)), Euler((0, 0, 0)), m_c, subdiv=1)


def build_puffer_or_urchin(obj: bpy.types.Object, bm: bmesh.types.BMesh, body_mat: str, spine_mat: str, is_urchin: bool = False) -> None:
    m_b = mat_slot(obj, body_mat)
    m_s = mat_slot(obj, spine_mat)
    r = 0.068 if is_urchin else 0.072
    add_ellipsoid(bm, Vector((0, 0, 0)), Vector((r, r * 0.95, r * (0.68 if is_urchin else 0.88))), Euler((0, 0, 0)), m_b, subdiv=2)
    dirs = [
        Vector((1, 0, 0.2)), Vector((-1, 0, 0.2)), Vector((0, 1, 0.2)), Vector((0, -1, 0.2)),
        Vector((0.7, 0.7, 0.35)), Vector((-0.7, 0.7, 0.35)), Vector((0.7, -0.7, 0.35)), Vector((-0.7, -0.7, 0.35)),
        Vector((0.4, 0.2, 0.88)), Vector((-0.4, -0.2, 0.88)), Vector((0.1, -0.5, 0.85)), Vector((-0.2, 0.5, 0.85)),
    ]
    sp_len = 0.058 if is_urchin else 0.028
    for d in dirs:
        dn = d.normalized()
        add_swept_tube(bm, [dn * (r * 0.65), dn * (r * 0.65 + sp_len)], [0.008, 0.002], [0.008, 0.002], m_s, segs=5)
    if not is_urchin:
        add_fin_blade(bm, Vector((-r * 0.9, 0, 0.012)), Vector((-r * 0.9, 0, -0.012)), Vector((-r - 0.052, 0, 0.036)), Vector((-r - 0.052, 0, -0.036)), 0.006, m_s)


def build_prawn_lobster(obj: bpy.types.Object, bm: bmesh.types.BMesh, body_mat: str, leg_mat: str, length: float = 0.28, lobster: bool = False) -> None:
    m_b = mat_slot(obj, body_mat)
    m_l = mat_slot(obj, leg_mat)
    m_eye = mat_slot(obj, "Mat_PBR_ObsidianGlass")
    # Curved segmented carapace & tail
    pts = [
        Vector((-length * 0.44, 0, -0.014)),
        Vector((-length * 0.20, 0, 0.014)),
        Vector((0.02, 0, 0.024)),
        Vector((length * 0.24, 0, 0.014)),
        Vector((length * 0.42, 0, -0.002)),
    ]
    scale = 1.45 if lobster else 1.0
    rxs = [0.016 * scale, 0.024 * scale, 0.032 * scale, 0.030 * scale, 0.018 * scale]
    rzs = [0.014 * scale, 0.022 * scale, 0.028 * scale, 0.026 * scale, 0.015 * scale]
    add_swept_tube(bm, pts, rxs, rzs, m_b, segs=8, smooth=True)
    # Tail fan
    add_fin_blade(bm, pts[0] + Vector((0, 0.012, 0)), pts[0] + Vector((0, -0.012, 0)), pts[0] + Vector((-0.058 * scale, 0.042 * scale, -0.012)), pts[0] + Vector((-0.058 * scale, -0.042 * scale, -0.012)), 0.006, m_l)
    # Claws (large for lobster) + antennae
    for sy in (-1.0, 1.0):
        add_swept_tube(bm, [Vector((length * 0.36, sy * 0.018, 0.004)), Vector((length * 0.56, sy * 0.068, 0.016)), Vector((length * 0.72, sy * 0.095, -0.008))], [0.004, 0.0025, 0.0018], [0.004, 0.0025, 0.0018], m_l, segs=4)
        add_ellipsoid(bm, Vector((length * 0.36, sy * 0.016 * scale, 0.020 * scale)), Vector((0.008, 0.008, 0.008)), Euler((0, 0, 0)), m_eye, subdiv=1)
        if lobster:
            add_ellipsoid(bm, Vector((length * 0.56, sy * 0.058, 0.0)), Vector((0.048, 0.026, 0.022)), Euler((0, 0, sy * -0.4)), m_b, subdiv=1)
            add_swept_tube(bm, [Vector((length * 0.30, sy * 0.028, 0.0)), Vector((length * 0.50, sy * 0.048, 0.0))], [0.012, 0.010], [0.012, 0.010], m_l, segs=6)
        for lg in range(3):
            lx = -0.03 + lg * 0.045
            add_swept_tube(bm, [Vector((lx, sy * 0.022 * scale, 0.0)), Vector((lx - 0.01, sy * 0.052 * scale, -0.032))], [0.005, 0.003], [0.005, 0.003], m_l, segs=5)


def build_crab(obj: bpy.types.Object, bm: bmesh.types.BMesh, shell_mat: str, leg_mat: str) -> None:
    m_s = mat_slot(obj, shell_mat)
    m_l = mat_slot(obj, leg_mat)
    m_eye = mat_slot(obj, "Mat_PBR_ObsidianGlass")
    add_ellipsoid(bm, Vector((0, 0, 0.008)), Vector((0.088, 0.072, 0.036)), Euler((0, 0, 0)), m_s, subdiv=2)
    for sy in (-1.0, 1.0):
        # Heavy pincers
        add_swept_tube(bm, [Vector((0.045, sy * 0.056, 0.0)), Vector((0.105, sy * 0.088, 0.010)), Vector((0.140, sy * 0.048, 0.008))], [0.016, 0.024, 0.014], [0.014, 0.022, 0.012], m_s, segs=7)
        add_ellipsoid(bm, Vector((0.078, sy * 0.022, 0.030)), Vector((0.009, 0.009, 0.009)), Euler((0, 0, 0)), m_eye, subdiv=1)
        for k in range(3):
            ang = 0.35 + k * 0.55
            p0 = Vector((math.cos(ang + 1.1) * 0.058, sy * 0.058, 0.0))
            p1 = Vector((p0.x - 0.032, sy * 0.118, 0.008))
            p2 = Vector((p0.x - 0.046, sy * 0.146, -0.026))
            add_swept_tube(bm, [p0, p1, p2], [0.011, 0.008, 0.005], [0.011, 0.008, 0.005], m_l, segs=5)


def build_shell_bivalve(obj: bpy.types.Object, bm: bmesh.types.BMesh, outer_mat: str, inner_mat: str, elongated: bool = False, fan: bool = False, spiral: bool = False) -> None:
    m_o = mat_slot(obj, outer_mat)
    m_i = mat_slot(obj, inner_mat)
    if spiral:
        add_ellipsoid(bm, Vector((0, 0, 0)), Vector((0.095, 0.068, 0.034)), Euler((0, 0, 0.2)), m_o, subdiv=2)
        add_ellipsoid(bm, Vector((0.025, 0.010, 0.018)), Vector((0.048, 0.042, 0.022)), Euler((0, 0, 0.4)), m_i, subdiv=2)
        for i in range(4):
            a = i * 0.7
            add_ellipsoid(bm, Vector((-0.02 + math.cos(a) * 0.038, math.sin(a) * 0.028, 0.024)), Vector((0.012, 0.010, 0.010)), Euler((0, 0, 0)), m_i, subdiv=1)
        return

    sx = 0.118 if elongated else (0.088 if fan else 0.082)
    sy = 0.042 if elongated else (0.094 if fan else 0.068)
    add_ellipsoid(bm, Vector((0, 0, -0.012)), Vector((sx, sy, 0.028)), Euler((0.08, 0, 0)), m_o, subdiv=2)
    add_ellipsoid(bm, Vector((0, 0, 0.018)), Vector((sx * 0.94, sy * 0.90, 0.024)), Euler((-0.18, 0, 0)), m_o, subdiv=2)
    add_ellipsoid(bm, Vector((0, -0.008, 0.006)), Vector((sx * 0.62, sy * 0.58, 0.016)), Euler((0, 0, 0)), m_i, subdiv=1)


def build_octopus_squid(obj: bpy.types.Object, bm: bmesh.types.BMesh, body_mat: str, under_mat: str, squid: bool = False) -> None:
    m_b = mat_slot(obj, body_mat)
    m_u = mat_slot(obj, under_mat)
    m_eye = mat_slot(obj, "Mat_PBR_ObsidianGlass")
    if squid:
        add_swept_tube(bm, [Vector((-0.04, 0, 0.01)), Vector((0.08, 0, 0.015)), Vector((0.18, 0, 0.01))], [0.042, 0.052, 0.012], [0.036, 0.042, 0.010], m_b, segs=10)
        add_fin_blade(bm, Vector((0.08, 0, 0.012)), Vector((0.16, 0, 0.012)), Vector((0.11, 0.062, 0.012)), Vector((0.17, 0.032, 0.012)), 0.006, m_u)
        add_fin_blade(bm, Vector((0.08, 0, 0.012)), Vector((0.16, 0, 0.012)), Vector((0.11, -0.062, 0.012)), Vector((0.17, -0.032, 0.012)), 0.006, m_u)
        for i in range(6):
            sy = (i - 2.5) * 0.018
            add_swept_tube(bm, [Vector((-0.03, sy * 0.7, 0.0)), Vector((-0.11, sy * 1.15, -0.008)), Vector((-0.17, sy * 1.4, 0.004))], [0.011, 0.007, 0.004], [0.011, 0.007, 0.004], m_u, segs=5)
    else:
        add_ellipsoid(bm, Vector((0, 0, 0.048)), Vector((0.062, 0.058, 0.054)), Euler((0.2, 0, 0)), m_b, subdiv=2)
        for sy in (-1.0, 1.0):
            add_ellipsoid(bm, Vector((0.036, sy * 0.036, 0.026)), Vector((0.010, 0.010, 0.010)), Euler((0, 0, 0)), m_eye, subdiv=1)
        for i in range(8):
            a = (i / 8.0) * math.tau
            pts = [
                Vector((math.cos(a) * 0.036, math.sin(a) * 0.036, 0.010)),
                Vector((math.cos(a + 0.25) * 0.095, math.sin(a + 0.25) * 0.095, -0.012)),
                Vector((math.cos(a + 0.65) * 0.125, math.sin(a + 0.65) * 0.125, 0.006)),
            ]
            add_swept_tube(bm, pts, [0.016, 0.011, 0.005], [0.014, 0.010, 0.005], m_b if i % 2 == 0 else m_u, segs=6)


def build_seaweed(obj: bpy.types.Object, bm: bmesh.types.BMesh, main_mat: str, trim_mat: str, mode: str = "kelp") -> None:
    m1 = mat_slot(obj, main_mat)
    m2 = mat_slot(obj, trim_mat)
    if mode == "nori":
        for i in range(4):
            add_beveled_box(bm, Vector((i * 0.008 - 0.012, i * 0.004, i * 0.012 - 0.018)), Vector((0.175, 0.135, 0.009)), Euler((0, 0, 0.08 * i)), 0.002, m1 if i % 2 == 0 else m2, segs=1)
        return
    if mode == "grapes":
        add_swept_tube(bm, [Vector((-0.09, 0, -0.01)), Vector((0.0, 0.01, 0.0)), Vector((0.09, -0.01, 0.005))], [0.008, 0.007, 0.005], [0.008, 0.007, 0.005], m2, segs=6)
        for i in range(14):
            t = i / 13.0
            a = i * 1.4
            p = Vector((-0.075 + t * 0.15, math.cos(a) * 0.032, math.sin(a) * 0.026 + 0.008))
            add_ellipsoid(bm, p, Vector((0.017, 0.017, 0.017)), Euler((0, 0, 0)), m1, subdiv=1)
        return
    # Flowing kelp / wakame / dulse fronds
    for k in range(4):
        oy = (k - 1.5) * 0.028
        pts = [Vector((-0.14 + i * 0.07, oy + math.sin(i * 1.2 + k) * 0.018, math.cos(i + k) * 0.010)) for i in range(5)]
        add_swept_tube(bm, pts, [0.006, 0.018, 0.026, 0.020, 0.008], [0.006, 0.005, 0.005, 0.004, 0.003], m1 if k % 2 == 0 else m2, segs=6)


def build_sea_cucumber(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_b = mat_slot(obj, "Mat_PBR_BarkPine")
    m_n = mat_slot(obj, "Mat_PBR_LeafDeep")
    pts = [Vector((-0.11, 0.01, 0)), Vector((-0.04, -0.01, 0.012)), Vector((0.04, 0.008, 0.010)), Vector((0.11, -0.005, 0))]
    add_swept_tube(bm, pts, [0.022, 0.034, 0.034, 0.020], [0.018, 0.028, 0.028, 0.016], m_b, segs=10)
    for x in (-0.06, -0.02, 0.02, 0.06):
        for sy in (-1.0, 1.0):
            add_ellipsoid(bm, Vector((x, sy * 0.026, 0.020)), Vector((0.010, 0.009, 0.010)), Euler((0, 0, 0)), m_n, subdiv=1)


def build_caviar_tin(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_tin = mat_slot(obj, "Mat_PBR_MetalGold")
    m_rim = mat_slot(obj, "Mat_PBR_MetalBronze")
    m_egg = mat_slot(obj, "Mat_PBR_ProduceYellow")
    add_cylinder(bm, Vector((0, 0, -0.010)), 0.072, 0.074, 0.046, Euler((0, 0, 0)), m_tin, segs=16, cap_mat=m_rim)
    for i in range(13):
        r = 0.0 if i == 0 else (0.026 if i < 6 else 0.050)
        a = i * 1.15
        add_ellipsoid(bm, Vector((math.cos(a) * r, math.sin(a) * r, 0.018)), Vector((0.014, 0.014, 0.012)), Euler((0, 0, 0)), m_egg, subdiv=1)


BUILDERS = {
    # 1. Coastal & Lagoon (10)
    "SilverSardine": lambda o, bm: build_fish(o, bm, "Mat_PBR_MetalSilver", "Mat_PBR_FishScale", "Mat_PBR_MetalSteel", 0.24, 0.064, 0.030, 0.046),
    "CoastalMackerel": lambda o, bm: build_fish(o, bm, "Mat_PBR_FishScale", "Mat_PBR_MetalSteel", "Mat_PBR_ObsidianGlass", 0.28, 0.078, 0.038, 0.056, stripe_count=4),
    "SandFlounder": lambda o, bm: build_fish(o, bm, "Mat_PBR_ProduceBrown", "Mat_PBR_ProduceCream", "Mat_PBR_StoneFlint", 0.27, 0.112, 0.028, 0.048, flat=True),
    "LagoonBream": lambda o, bm: build_fish(o, bm, "Mat_PBR_LeafSage", "Mat_PBR_MetalSilver", "Mat_PBR_FishScale", 0.26, 0.105, 0.044, 0.056),
    "SpottedMullet": lambda o, bm: build_fish(o, bm, "Mat_PBR_StoneFlint", "Mat_PBR_MetalSilver", "Mat_PBR_ProduceCream", 0.27, 0.076, 0.038, 0.054, stripe_count=3),
    "GoldenSnapper": lambda o, bm: build_fish(o, bm, "Mat_PBR_ProducePeach", "Mat_PBR_MetalGold", "Mat_PBR_ProduceYellow", 0.29, 0.104, 0.046, 0.062),
    "SeaBass": lambda o, bm: build_fish(o, bm, "Mat_PBR_FishScale", "Mat_PBR_LeafSage", "Mat_PBR_MetalSilver", 0.31, 0.098, 0.046, 0.060),
    "RedGrouper": lambda o, bm: build_fish(o, bm, "Mat_PBR_ProduceRed", "Mat_PBR_ProduceOrange", "Mat_PBR_ProduceCream", 0.30, 0.110, 0.052, 0.052),
    "EmeraldCatfish": lambda o, bm: build_fish(o, bm, "Mat_PBR_LeafFresh", "Mat_PBR_LeafDeep", "Mat_PBR_ProduceYellow", 0.30, 0.088, 0.052, 0.050, snout_len=0.042),
    "TidepoolGoby": lambda o, bm: build_fish(o, bm, "Mat_PBR_ProduceCopper", "Mat_PBR_LeafWheat", "Mat_PBR_BarkPine", 0.22, 0.072, 0.038, 0.044),
    # 2. Coral Reef (10)
    "ReefParrotfish": lambda o, bm: build_fish(o, bm, "Mat_PBR_CrystalConduit", "Mat_PBR_PetalPink", "Mat_PBR_ProduceGreen", 0.28, 0.102, 0.044, 0.058),
    "BlueTang": lambda o, bm: build_fish(o, bm, "Mat_PBR_FishScale", "Mat_PBR_ProduceYellow", "Mat_PBR_ObsidianGlass", 0.24, 0.116, 0.036, 0.054, stripe_count=2),
    "ClownWrasse": lambda o, bm: build_fish(o, bm, "Mat_PBR_ProduceOrange", "Mat_PBR_PetalWhite", "Mat_PBR_ObsidianGlass", 0.26, 0.092, 0.042, 0.052, stripe_count=3),
    "Lionfish": lambda o, bm: build_fish(o, bm, "Mat_PBR_ProduceRed", "Mat_PBR_PetalWhite", "Mat_PBR_ProduceOrange", 0.25, 0.104, 0.042, 0.064, stripe_count=4, spiky=True),
    "MorayEel": lambda o, bm: build_eel(o, bm, "Mat_PBR_LeafDeep", "Mat_PBR_ProduceYellow", "Mat_PBR_LeafFresh", 0.38, 0.030),
    "StripedTriggerfish": lambda o, bm: build_fish(o, bm, "Mat_PBR_ProduceYellow", "Mat_PBR_ObsidianGlass", "Mat_PBR_ProduceOrange", 0.25, 0.118, 0.038, 0.052, stripe_count=3),
    "CoralGrouper": lambda o, bm: build_fish(o, bm, "Mat_PBR_PetalPink", "Mat_PBR_ProduceRed", "Mat_PBR_PetalWhite", 0.29, 0.108, 0.048, 0.056),
    "SpottedPuffer": lambda o, bm: build_puffer_or_urchin(o, bm, "Mat_PBR_ProduceYellow", "Mat_PBR_ProduceCream", is_urchin=False),
    "BarredBarracuda": lambda o, bm: build_fish(o, bm, "Mat_PBR_MetalSilver", "Mat_PBR_StoneFlint", "Mat_PBR_ObsidianGlass", 0.36, 0.072, 0.038, 0.068, snout_len=0.048, stripe_count=5),
    "SunsetAngelfish": lambda o, bm: build_fish(o, bm, "Mat_PBR_ProduceOrange", "Mat_PBR_PetalGold", "Mat_PBR_PetalViolet", 0.24, 0.128, 0.032, 0.062, stripe_count=2),
    # 3. Deep Sea & Night (10)
    "BluefinTuna": lambda o, bm: build_fish(o, bm, "Mat_PBR_MetalSteel", "Mat_PBR_MetalGold", "Mat_PBR_FishScale", 0.35, 0.112, 0.060, 0.074),
    "IslandSalmon": lambda o, bm: build_fish(o, bm, "Mat_PBR_ProducePeach", "Mat_PBR_FishScale", "Mat_PBR_MetalSilver", 0.33, 0.094, 0.048, 0.062),
    "SilverSwordfish": lambda o, bm: build_fish(o, bm, "Mat_PBR_MetalSilver", "Mat_PBR_FishScale", "Mat_PBR_MetalSteel", 0.34, 0.092, 0.046, 0.074, snout_len=0.115),
    "MahiMahi": lambda o, bm: build_fish(o, bm, "Mat_PBR_ProduceGreen", "Mat_PBR_ProduceYellow", "Mat_PBR_CrystalConduit", 0.33, 0.104, 0.044, 0.068),
    "DeepCod": lambda o, bm: build_fish(o, bm, "Mat_PBR_StoneFlint", "Mat_PBR_ProduceCream", "Mat_PBR_LeafSage", 0.32, 0.104, 0.056, 0.058),
    "MoonlightLanternfish": lambda o, bm: build_fish(o, bm, "Mat_PBR_ObsidianGlass", "Mat_PBR_CrystalConduit", "Mat_PBR_CrystalConduit", 0.25, 0.088, 0.042, 0.054, lantern=True),
    "ObsidianSquid": lambda o, bm: build_octopus_squid(o, bm, "Mat_PBR_ObsidianGlass", "Mat_PBR_PetalViolet", squid=True),
    "KingHalibut": lambda o, bm: build_fish(o, bm, "Mat_PBR_BarkPine", "Mat_PBR_ProduceCream", "Mat_PBR_StoneFlint", 0.32, 0.142, 0.036, 0.056, flat=True),
    "AbyssalAngler": lambda o, bm: build_fish(o, bm, "Mat_PBR_MeatBurnt", "Mat_PBR_ObsidianGlass", "Mat_PBR_CrystalConduit", 0.26, 0.118, 0.068, 0.050, spiky=True, lantern=True),
    "CrimsonOarfish": lambda o, bm: build_eel(o, bm, "Mat_PBR_MetalSilver", "Mat_PBR_ProduceRed", "Mat_PBR_ProduceRed", 0.42, 0.026),
    # 4. Crustaceans & Mollusks (10)
    "TigerPrawn": lambda o, bm: build_prawn_lobster(o, bm, "Mat_PBR_ProduceOrange", "Mat_PBR_ProduceRed", 0.26, lobster=False),
    "KingCrab": lambda o, bm: build_crab(o, bm, "Mat_PBR_ProduceRed", "Mat_PBR_ProduceOrange"),
    "SpinyLobster": lambda o, bm: build_prawn_lobster(o, bm, "Mat_PBR_ProduceRed", "Mat_PBR_ProduceCopper", 0.31, lobster=True),
    "RockOyster": lambda o, bm: build_shell_bivalve(o, bm, "Mat_PBR_StoneFlint", "Mat_PBR_ProduceCream"),
    "BlueMussel": lambda o, bm: build_shell_bivalve(o, bm, "Mat_PBR_ObsidianGlass", "Mat_PBR_ProduceOrange", elongated=True),
    "GiantClam": lambda o, bm: build_shell_bivalve(o, bm, "Mat_PBR_ProduceCream", "Mat_PBR_CrystalConduit", fan=True),
    "CoastalScallop": lambda o, bm: build_shell_bivalve(o, bm, "Mat_PBR_ProducePeach", "Mat_PBR_PetalWhite", fan=True),
    "ReefOctopus": lambda o, bm: build_octopus_squid(o, bm, "Mat_PBR_ProducePurple", "Mat_PBR_PetalPink", squid=False),
    "SeaUrchin": lambda o, bm: build_puffer_or_urchin(o, bm, "Mat_PBR_ProducePurple", "Mat_PBR_ObsidianGlass", is_urchin=True),
    "SpottedAbalone": lambda o, bm: build_shell_bivalve(o, bm, "Mat_PBR_LeafSage", "Mat_PBR_CrystalConduit", spiral=True),
    # 5. Seaweed & Delicacies (10)
    "GreenKelp": lambda o, bm: build_seaweed(o, bm, "Mat_PBR_LeafFresh", "Mat_PBR_LeafDeep", "kelp"),
    "NoriSheet": lambda o, bm: build_seaweed(o, bm, "Mat_PBR_LeafDeep", "Mat_PBR_FoliagePine", "nori"),
    "RedDulse": lambda o, bm: build_seaweed(o, bm, "Mat_PBR_BerryOrganic", "Mat_PBR_ProduceRed", "kelp"),
    "SeaGrapes": lambda o, bm: build_seaweed(o, bm, "Mat_PBR_ProduceGreen", "Mat_PBR_LeafFresh", "grapes"),
    "WakameFrond": lambda o, bm: build_seaweed(o, bm, "Mat_PBR_LeafSage", "Mat_PBR_LeafFresh", "kelp"),
    "SeaCucumber": build_sea_cucumber,
    "SandDollarClam": lambda o, bm: build_shell_bivalve(o, bm, "Mat_PBR_PaperParchment", "Mat_PBR_ProduceCream"),
    "RazorClam": lambda o, bm: build_shell_bivalve(o, bm, "Mat_PBR_ProduceCopper", "Mat_PBR_PaperParchment", elongated=True),
    "MantisShrimp": lambda o, bm: build_prawn_lobster(o, bm, "Mat_PBR_CrystalConduit", "Mat_PBR_ProduceGreen", 0.27, lobster=True),
    "GoldenCaviar": build_caviar_tin,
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
        print(f"[Batch3A] {item_id:22s} | tris={tris:4d} | mats={mats}")
        objs.append((item_id, obj))

    save_and_render_sheet(objs, "PROPS_Batch3A_Seafood.blend", "blender_props_batch3a_seafood_sheet.png", cols=10, cell_x=0.44, cell_y=0.32, res_x=2400, res_y=1400, cam_dist=5.4, lens=44.0, rot_deg=(18.0, -8.0, 12.0))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
