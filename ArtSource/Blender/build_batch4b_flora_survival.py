#!/usr/bin/env python3
"""Build 36 sculpted mid-poly real-world Flora, Core Food & Survival/Relic FBX props for EmberIsle v26 Batch 4B.

Completes 263/263 Item Blender FBXs (+ PROP_Station_CookingPot.fbx = 264 total PROP_*.fbx):
  -  6 Flowers: Sunflower, WildLavender, CrimsonRose, CoastalDaisy, GoldenMarigold, NightLotus
  - 10 Herbs/Mushrooms/Honey/Berries: WildMint, Chamomile, AloeVera, SilverSage, GingerRoot, WildHoneycomb, WildBerry, GlowMushroom, EmberHerb, SunRoot
  - 14 Core & Processed Foods: RawMeat, CookedMeat, BurntMeat, CoastalTrout, LagoonPerch, GrilledFish, MushroomSoup, HeartyStew, PumpkinSoup, WheatFlour, BakedPotato, RoastedCorn, ChamomileTea, AloeSalve
  -  6 Survival/Medical/Narrative/Relic: CampfireKit, WaterFlask, HerbBandage, CastawayJournal, AncientShard, RadioBattery

Target: ~250–1,050 tris each, Y-up, clean UV unwrap, calibrated non-plastic PBR slots.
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
    add_beveled_box,
    add_bowl_shell,
    add_curved_leaf,
    add_cylinder,
    add_ellipsoid,
    add_fin_blade,
    add_lathed_organic,
    add_swept_tube,
    finalize_and_export,
    mat_slot,
    reset_scene,
    save_and_render_sheet,
)


# ──────────────────────────────────────────────────────────────────────
# 1. FLOWERS (6)
# ──────────────────────────────────────────────────────────────────────

def build_sunflower(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_stem = mat_slot(obj, "Mat_PBR_LeafDeep")
    m_leaf = mat_slot(obj, "Mat_PBR_LeafFresh")
    m_disk = mat_slot(obj, "Mat_PBR_BarkPine")
    m_petal = mat_slot(obj, "Mat_PBR_PetalGold")

    add_swept_tube(bm, [Vector((0, 0, -0.145)), Vector((-0.008, 0.004, -0.04)), Vector((0.0, 0.0, 0.068))], [0.008, 0.007, 0.0065], [0.008, 0.007, 0.0065], m_stem, segs=7)
    add_curved_leaf(bm, Vector((-0.004, 0.002, -0.072)), 0.082, 0.050, 0.018, 0.008, Euler((0.0, -0.35, 0.6)), m_leaf, steps=4, thickness=0.0025)
    add_curved_leaf(bm, Vector((-0.004, 0.002, -0.045)), 0.076, 0.046, 0.016, 0.008, Euler((0.0, -0.30, 3.6)), m_leaf, steps=4, thickness=0.0025)

    head_pos = Vector((0.0, -0.010, 0.088))
    head_rot = Euler((0.88, 0.0, 0.0))
    rm = head_rot.to_matrix()
    add_ellipsoid(bm, head_pos, Vector((0.042, 0.042, 0.016)), head_rot, m_disk, subdiv=2)
    add_cylinder(bm, head_pos + rm @ Vector((0, 0, -0.012)), 0.042, 0.022, 0.016, head_rot, m_stem, segs=12)
    for k in range(14):
        a = (k / 14.0) * math.tau
        origin = head_pos + rm @ Vector((math.cos(a) * 0.036, math.sin(a) * 0.036, 0.002))
        rot = (rm @ Euler((0.0, 0.14 if (k % 2 == 0) else 0.02, a)).to_matrix()).to_euler()
        add_curved_leaf(bm, origin, 0.048, 0.020, 0.008, 0.003, rot, m_petal, steps=3, thickness=0.0018)


def build_wild_lavender(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_stem = mat_slot(obj, "Mat_PBR_LeafSage")
    m_tie = mat_slot(obj, "Mat_PBR_LeatherFabric")
    m_bloom = mat_slot(obj, "Mat_PBR_PetalViolet")

    for k in range(6):
        a = (k / 6.0) * math.tau
        spread = 0.012 if k == 0 else 0.046
        dx = math.cos(a) * spread
        dy = math.sin(a) * spread * 0.85
        p0 = Vector((-dx * 0.3, -dy * 0.3, -0.115))
        p1 = Vector((0.0, 0.0, -0.028))
        p2 = Vector((dx * 0.72, dy * 0.72, 0.068))
        p3 = Vector((dx * 1.05, dy * 1.05, 0.125))
        add_swept_tube(bm, [p0, p1, p2, p3], [0.0035, 0.0035, 0.003, 0.0022], [0.0035, 0.0035, 0.003, 0.0022], m_stem, segs=5)
        for bi in range(4):
            t = 0.25 + bi * 0.24
            bp = p2.lerp(p3, t)
            for s in range(3):
                ba = a + (s / 3.0) * math.tau + bi * 0.9
                add_ellipsoid(bm, bp + Vector((math.cos(ba) * 0.009, math.sin(ba) * 0.009, 0.0)), Vector((0.0085, 0.007, 0.0125)), Euler((0.2, 0.1, ba)), m_bloom, subdiv=0)
    add_cylinder(bm, Vector((0, 0, -0.030)), 0.018, 0.020, 0.018, Euler((0, 0, 0)), m_tie, segs=10)


def build_crimson_rose(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_stem = mat_slot(obj, "Mat_PBR_LeafDeep")
    m_leaf = mat_slot(obj, "Mat_PBR_LeafFresh")
    m_petal = mat_slot(obj, "Mat_PBR_PetalRed")

    add_swept_tube(bm, [Vector((0, 0, -0.120)), Vector((0.008, -0.004, -0.030)), Vector((0.0, 0.0, 0.056))], [0.0055, 0.005, 0.005], [0.0055, 0.005, 0.005], m_stem, segs=6)
    # Rose thorns
    for tz, ta in [(-0.072, 0.4), (-0.032, 3.6), (0.006, 1.8)]:
        add_cylinder(bm, Vector((math.cos(ta) * 0.008, math.sin(ta) * 0.008, tz)), 0.004, 0.001, 0.012, Euler((math.sin(ta) * 1.1, -math.cos(ta) * 1.1, 0)), m_stem, segs=4)
    add_curved_leaf(bm, Vector((0.004, -0.002, -0.038)), 0.058, 0.032, 0.014, 0.006, Euler((0, -0.35, 0.4)), m_leaf, steps=3, thickness=0.002)
    add_curved_leaf(bm, Vector((0.004, -0.002, -0.012)), 0.052, 0.028, 0.012, 0.005, Euler((0, -0.25, 3.4)), m_leaf, steps=3, thickness=0.002)

    # Layered cupped spiral rose bloom
    center = Vector((0.0, 0.0, 0.072))
    add_ellipsoid(bm, center + Vector((0, 0, -0.012)), Vector((0.018, 0.018, 0.016)), Euler((0, 0, 0)), m_stem, subdiv=1)
    for ring_i, (cnt, rad, pitch, length, width, dz) in enumerate([
        (4, 0.007, -1.28, 0.038, 0.030, 0.004),
        (5, 0.012, -1.04, 0.046, 0.038, 0.000),
        (6, 0.017, -0.76, 0.050, 0.042, -0.006),
    ]):
        for k in range(cnt):
            a = (k / cnt) * math.tau + ring_i * 0.72
            add_curved_leaf(
                bm,
                center + Vector((math.cos(a) * rad, math.sin(a) * rad, dz)),
                length=length,
                width=width,
                arch=-0.016,
                cup=-0.014,
                rot=Euler((0.0, pitch, a)),
                mat_idx=m_petal,
                steps=3,
                thickness=0.0022,
            )


def build_coastal_daisy(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_stem = mat_slot(obj, "Mat_PBR_LeafFresh")
    m_disk = mat_slot(obj, "Mat_PBR_PetalGold")
    m_petal = mat_slot(obj, "Mat_PBR_PetalWhite")

    def single_daisy(base: Vector, top: Vector, sc: float, head_euler: Euler) -> None:
        mid = (base + top) * 0.5 + Vector((0.010 * sc, -0.006 * sc, 0.0))
        add_swept_tube(bm, [base, mid, top], [0.004 * sc, 0.0036 * sc, 0.0034 * sc], [0.004 * sc, 0.0036 * sc, 0.0034 * sc], m_stem, segs=5)
        rm = head_euler.to_matrix()
        add_ellipsoid(bm, top, Vector((0.018 * sc, 0.018 * sc, 0.009 * sc)), head_euler, m_disk, subdiv=1)
        for k in range(10):
            a = (k / 10.0) * math.tau
            p_org = top + rm @ Vector((math.cos(a) * 0.014 * sc, math.sin(a) * 0.014 * sc, 0.0))
            rot = (rm @ Euler((0.0, 0.08, a)).to_matrix()).to_euler()
            add_curved_leaf(bm, p_org, 0.036 * sc, 0.013 * sc, 0.004 * sc, 0.002, rot, m_petal, steps=2, thickness=0.0018)

    single_daisy(Vector((0.0, 0.0, -0.110)), Vector((-0.018, -0.010, 0.072)), 1.0, Euler((0.55, -0.18, 0.2)))
    single_daisy(Vector((0.006, 0.0, -0.106)), Vector((0.034, 0.020, 0.048)), 0.84, Euler((0.35, 0.26, -0.3)))
    add_curved_leaf(bm, Vector((0.0, 0.0, -0.068)), 0.058, 0.022, 0.012, 0.005, Euler((0, -0.35, -0.8)), m_stem, steps=3, thickness=0.002)


def build_golden_marigold(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_stem = mat_slot(obj, "Mat_PBR_LeafDeep")
    m_leaf = mat_slot(obj, "Mat_PBR_LeafFresh")
    m_org = mat_slot(obj, "Mat_PBR_ProduceOrange")
    m_gold = mat_slot(obj, "Mat_PBR_PetalGold")

    add_swept_tube(bm, [Vector((0, 0, -0.115)), Vector((-0.005, 0.005, -0.025)), Vector((0, 0, 0.055))], [0.0055, 0.005, 0.005], [0.0055, 0.005, 0.005], m_stem, segs=6)
    add_curved_leaf(bm, Vector((-0.002, 0.002, -0.050)), 0.062, 0.026, 0.014, 0.005, Euler((0, -0.35, 0.5)), m_leaf, steps=3, thickness=0.002)
    add_curved_leaf(bm, Vector((-0.002, 0.002, -0.028)), 0.056, 0.024, 0.012, 0.005, Euler((0, -0.30, 3.6)), m_leaf, steps=3, thickness=0.002)

    center = Vector((0, 0, 0.066))
    add_ellipsoid(bm, center + Vector((0, 0, -0.010)), Vector((0.022, 0.022, 0.015)), Euler((0, 0, 0)), m_stem, subdiv=1)
    # Ruffled pom-pom marigold layers
    for ring_i, (cnt, rad, pitch, length, width, dz, mat) in enumerate([
        (8, 0.016, -0.34, 0.044, 0.028, -0.004, m_org),
        (7, 0.012, -0.74, 0.040, 0.026, 0.006, m_gold),
        (5, 0.006, -1.12, 0.032, 0.022, 0.012, m_org),
    ]):
        for k in range(cnt):
            a = (k / cnt) * math.tau + ring_i * 0.45
            add_curved_leaf(bm, center + Vector((math.cos(a) * rad, math.sin(a) * rad, dz)), length, width, -0.014, -0.010, Euler((0, pitch, a)), mat, steps=3, thickness=0.002)


def build_night_lotus(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_pad = mat_slot(obj, "Mat_PBR_LeafDeep")
    m_pink = mat_slot(obj, "Mat_PBR_PetalPink")
    m_violet = mat_slot(obj, "Mat_PBR_PetalViolet")
    m_glow = mat_slot(obj, "Mat_PBR_CrystalConduit")

    # Notched floating lily pad base
    segs = 14
    center = Vector((0, 0, -0.026))
    v_top = bm.verts.new(center + Vector((0, 0, 0.004)))
    v_bot = bm.verts.new(center + Vector((0, 0, -0.004)))
    ring_t = []
    ring_b = []
    for s in range(segs):
        a = 0.25 + (s / (segs - 1)) * (math.tau - 0.50)
        rad = 0.098 * (0.94 + 0.06 * math.cos(a * 3.0))
        ring_t.append(bm.verts.new(center + Vector((math.cos(a) * rad, math.sin(a) * rad, 0.005))))
        ring_b.append(bm.verts.new(center + Vector((math.cos(a) * rad, math.sin(a) * rad, -0.005))))
    for s in range(segs - 1):
        f1 = bm.faces.new((v_top, ring_t[s], ring_t[s + 1]))
        f1.material_index = m_pad
        f1.smooth = True
        f2 = bm.faces.new((v_bot, ring_b[s + 1], ring_b[s]))
        f2.material_index = m_pad
        f2.smooth = True
        f3 = bm.faces.new((ring_t[s], ring_b[s], ring_b[s + 1], ring_t[s + 1]))
        f3.material_index = m_pad
        f3.smooth = False
    for s_end in (0, segs - 1):
        vs = (v_top, v_bot, ring_b[s_end], ring_t[s_end]) if s_end == 0 else (v_top, ring_t[s_end], ring_b[s_end], v_bot)
        f = bm.faces.new(vs)
        f.material_index = m_pad
        f.smooth = False

    # Outer violet + inner pink lotus petals around luminous conduit heart
    bloom_c = Vector((0, 0, -0.014))
    for k in range(8):
        a = (k / 8.0) * math.tau
        add_curved_leaf(bm, bloom_c + Vector((math.cos(a) * 0.018, math.sin(a) * 0.018, 0.0)), 0.068, 0.030, -0.014, -0.008, Euler((0, -0.35, a)), m_violet, steps=3, thickness=0.0022)
    for k in range(6):
        a = (k / 6.0) * math.tau + 0.52
        add_curved_leaf(bm, bloom_c + Vector((math.cos(a) * 0.014, math.sin(a) * 0.014, 0.006)), 0.054, 0.026, -0.012, -0.008, Euler((0, -0.82, a)), m_pink, steps=3, thickness=0.0022)
    add_ellipsoid(bm, bloom_c + Vector((0, 0, 0.022)), Vector((0.022, 0.022, 0.022)), Euler((0, 0, 0)), m_glow, subdiv=1)


# ──────────────────────────────────────────────────────────────────────
# 2. HERBS, MUSHROOMS, HONEY & BERRIES (10)
# ──────────────────────────────────────────────────────────────────────

def build_wild_mint(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_stem = mat_slot(obj, "Mat_PBR_LeafDeep")
    m_leaf = mat_slot(obj, "Mat_PBR_LeafFresh")

    for k, (yaw, tilt, h) in enumerate([(0.0, 0.14, 0.175), (2.2, 0.22, 0.145), (-2.1, 0.18, 0.132)]):
        rm = Euler((0, 0, yaw)).to_matrix()
        pts = [Vector((0, 0, -0.085)), rm @ Vector((tilt * 0.14, 0, -0.01)), rm @ Vector((tilt * 0.30, 0, h - 0.085))]
        add_swept_tube(bm, pts, [0.004, 0.0036, 0.0028], [0.004, 0.0036, 0.0028], m_stem, segs=4)
        for pair in range(3):
            t = 0.28 + pair * 0.30
            p = pts[1].lerp(pts[2], t) if t > 0.5 else pts[0].lerp(pts[1], t * 1.8)
            sz = 1.0 - pair * 0.16
            for side in (-1.0, 1.0):
                la = yaw + pair * 1.57 + (0.0 if side > 0 else math.pi)
                add_curved_leaf(bm, p, 0.048 * sz, 0.028 * sz, 0.010 * sz, 0.005, Euler((0, -0.18, la)), m_leaf, steps=3, thickness=0.002)


def build_chamomile(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_stem = mat_slot(obj, "Mat_PBR_LeafFresh")
    m_gold = mat_slot(obj, "Mat_PBR_PetalGold")
    m_white = mat_slot(obj, "Mat_PBR_PetalWhite")

    for pos, tilt, sc in [
        (Vector((-0.022, -0.012, 0.056)), Euler((0.4, -0.2, 0.0)), 1.0),
        (Vector((0.032, 0.008, 0.040)), Euler((0.25, 0.35, 0.4)), 0.85),
        (Vector((-0.004, 0.034, 0.068)), Euler((-0.3, 0.15, -0.2)), 0.88),
    ]:
        add_swept_tube(bm, [Vector((0, 0, -0.095)), Vector((pos.x * 0.4, pos.y * 0.4, -0.02)), pos], [0.0038, 0.0034, 0.003], [0.0038, 0.0034, 0.003], m_stem, segs=5)
        rm = tilt.to_matrix()
        add_ellipsoid(bm, pos, Vector((0.015 * sc, 0.015 * sc, 0.014 * sc)), tilt, m_gold, subdiv=1)
        for k in range(8):
            a = (k / 8.0) * math.tau
            p_org = pos + rm @ Vector((math.cos(a) * 0.012 * sc, math.sin(a) * 0.012 * sc, -0.003 * sc))
            rot = (rm @ Euler((0, 0.42, a)).to_matrix()).to_euler()
            add_curved_leaf(bm, p_org, 0.028 * sc, 0.011 * sc, -0.004 * sc, 0.002, rot, m_white, steps=2, thickness=0.0018)


def build_aloe_vera(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_aloe = mat_slot(obj, "Mat_PBR_LeafSage")
    m_base = mat_slot(obj, "Mat_PBR_LeafDeep")

    add_cylinder(bm, Vector((0, 0, -0.062)), 0.022, 0.030, 0.026, Euler((0, 0, 0)), m_base, segs=10)
    # Two rings of thick succulent upward-curving fleshy blades
    for ring_i, (cnt, length, width, pitch, thick) in enumerate([
        (6, 0.145, 0.038, -1.04, 0.014),
        (5, 0.112, 0.032, -1.28, 0.012),
    ]):
        for k in range(cnt):
            a = (k / cnt) * math.tau + ring_i * 0.55
            add_curved_leaf(
                bm,
                Vector((math.cos(a) * 0.016, math.sin(a) * 0.016, -0.056)),
                length=length,
                width=width,
                arch=0.018,
                cup=0.008,
                rot=Euler((0, pitch, a)),
                mat_idx=m_aloe,
                steps=4,
                thickness=thick,
            )


def build_silver_sage(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_sage = mat_slot(obj, "Mat_PBR_LeafSage")
    m_tie = mat_slot(obj, "Mat_PBR_LeatherFabric")
    m_stem = mat_slot(obj, "Mat_PBR_BarkPine")

    # Tightly bound smudge bundle of silvery sage stems & overlapping elongated leaves
    for k in range(7):
        a = (k / 7.0) * math.tau
        dx, dy = math.cos(a) * 0.012, math.sin(a) * 0.012
        add_swept_tube(bm, [Vector((-dx * 0.3, -dy * 0.3, -0.098)), Vector((0, 0, -0.02)), Vector((dx * 1.1, dy * 1.1, 0.088))], [0.004, 0.004, 0.003], [0.004, 0.004, 0.003], m_stem, segs=5)
        add_curved_leaf(bm, Vector((dx * 0.45, dy * 0.45, -0.038)), 0.118, 0.040, 0.010, 0.008, Euler((0, -1.36, a)), m_sage, steps=4, thickness=0.0032)
        if k % 2 == 0:
            add_curved_leaf(bm, Vector((dx * 0.55, dy * 0.55, -0.012)), 0.098, 0.038, 0.014, 0.007, Euler((0, -1.16, a + 0.35)), m_sage, steps=3, thickness=0.0028)
    for wz, wr in [(-0.056, 0.017), (-0.020, 0.019), (0.018, 0.021)]:
        add_cylinder(bm, Vector((0, 0, wz)), wr, wr, 0.007, Euler((0, 0, 0)), m_tie, segs=12)


def build_ginger_root(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_ging = mat_slot(obj, "Mat_PBR_ProduceCopper")
    m_cut = mat_slot(obj, "Mat_PBR_ProduceCream")

    # Knobby branching golden-tan rhizome
    add_swept_tube(
        bm,
        [Vector((-0.075, -0.012, -0.012)), Vector((-0.022, 0.004, 0.0)), Vector((0.036, 0.010, 0.008)), Vector((0.082, -0.008, -0.004))],
        [0.018, 0.028, 0.026, 0.016],
        [0.016, 0.024, 0.022, 0.015],
        m_ging,
        segs=9,
    )
    for base, tip, r in [
        (Vector((-0.034, 0.006, 0.0)), Vector((-0.052, 0.046, 0.024)), 0.018),
        (Vector((0.018, 0.008, 0.006)), Vector((0.040, 0.050, 0.030)), 0.016),
        (Vector((0.012, -0.008, 0.0)), Vector((0.024, -0.050, -0.008)), 0.017),
    ]:
        add_swept_tube(bm, [base, (base + tip) * 0.5 + Vector((0, 0, 0.008)), tip], [r, r * 0.92, r * 0.65], [r * 0.88, r * 0.82, r * 0.60], m_ging, segs=8)
    # Sliced pale face showing fibrous yellow ginger interior
    add_cylinder(bm, Vector((0.085, -0.009, -0.005)), 0.015, 0.015, 0.006, Euler((0.2, 1.48, -0.3)), m_cut, segs=9)


def build_wild_honeycomb(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_wax = mat_slot(obj, "Mat_PBR_PetalGold")
    m_honey = mat_slot(obj, "Mat_PBR_ProduceOrange")
    m_rim = mat_slot(obj, "Mat_PBR_LeafWheat")

    # Organic broken golden beeswax slab with sculpted hexagonal comb cells
    add_beveled_box(bm, Vector((0, 0, -0.006)), Vector((0.150, 0.120, 0.032)), Euler((0.08, -0.04, 0.18)), 0.008, m_wax, segs=2, smooth=True)
    # Raised hexagonal cells across top surface
    for row in range(3):
        for col in range(4):
            ox = (col - 1.5) * 0.030 + (0.015 if row % 2 == 1 else 0.0)
            oy = (row - 1.0) * 0.027
            cell_p = Vector((ox, oy, 0.013))
            add_cylinder(bm, cell_p, 0.014, 0.014, 0.010, Euler((0.08, -0.04, 0.52)), m_rim, segs=6)
            add_cylinder(bm, cell_p + Vector((0, 0, 0.002)), 0.010, 0.010, 0.008, Euler((0.08, -0.04, 0.52)), m_honey, segs=6)


def build_wild_berry(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_berry = mat_slot(obj, "Mat_PBR_BerryOrganic")
    m_twig = mat_slot(obj, "Mat_PBR_BarkPine")
    m_leaf = mat_slot(obj, "Mat_PBR_LeafFresh")

    # Curved woody twig + 9 plump clustered wild berries + 3 serrated leaves
    add_swept_tube(bm, [Vector((-0.072, -0.014, -0.020)), Vector((0.0, 0.0, 0.018)), Vector((0.068, 0.018, 0.042))], [0.0055, 0.0045, 0.0035], [0.0055, 0.0045, 0.0035], m_twig, segs=5)
    offsets = [
        (-0.024, -0.022, -0.010, 0.021), (0.008, -0.026, -0.004, 0.022), (0.034, -0.014, 0.006, 0.019),
        (-0.018, 0.014, 0.004, 0.020), (0.012, 0.010, 0.010, 0.023), (0.042, 0.018, 0.016, 0.018),
        (-0.002, -0.006, 0.022, 0.020), (0.022, -0.004, -0.018, 0.019), (-0.034, -0.004, 0.008, 0.018),
    ]
    for ox, oy, oz, rr in offsets:
        add_ellipsoid(bm, Vector((ox, oy, oz)), Vector((rr, rr * 0.96, rr * 0.92)), Euler((0.2 * ox * 10, 0.2, 0)), m_berry, subdiv=1)
    add_curved_leaf(bm, Vector((-0.038, -0.004, 0.008)), 0.068, 0.036, 0.014, 0.006, Euler((0, -0.25, 2.3)), m_leaf, steps=3, thickness=0.0022)
    add_curved_leaf(bm, Vector((0.038, 0.010, 0.030)), 0.062, 0.032, 0.012, 0.005, Euler((0, -0.18, 0.7)), m_leaf, steps=3, thickness=0.0022)
    add_curved_leaf(bm, Vector((-0.012, 0.012, 0.020)), 0.056, 0.030, 0.012, 0.005, Euler((0, -0.30, 1.3)), m_leaf, steps=3, thickness=0.0022)


def build_glow_mushroom(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_stem = mat_slot(obj, "Mat_PBR_ProduceCream")
    m_cap = mat_slot(obj, "Mat_PBR_CrystalConduit")
    m_base = mat_slot(obj, "Mat_PBR_BarkPine")

    def one_shroom(base: Vector, h: float, cap_r: float, tilt: Euler) -> None:
        rm = tilt.to_matrix()
        add_swept_tube(
            bm,
            [base, base + rm @ Vector((0, 0, h * 0.5)), base + rm @ Vector((0, 0, h * 0.92))],
            [cap_r * 0.34, cap_r * 0.24, cap_r * 0.22],
            [cap_r * 0.34, cap_r * 0.24, cap_r * 0.22],
            m_stem,
            segs=8,
        )
        # Domed glowing cap w/ subtle under-gill recess
        cap_c = base + rm @ Vector((0, 0, h * 0.88))
        add_lathed_organic(
            bm,
            cap_c,
            [
                (cap_r * 0.22, -cap_r * 0.14),
                (cap_r * 0.98, -cap_r * 0.04),
                (cap_r * 1.04, cap_r * 0.14),
                (cap_r * 0.80, cap_r * 0.42),
                (cap_r * 0.40, cap_r * 0.62),
                (0.0, cap_r * 0.68),
            ],
            m_cap,
            segs=12,
            rot=tilt,
            lobe_count=6,
            lobe_amp=0.03,
        )

    add_ellipsoid(bm, Vector((0, 0, -0.056)), Vector((0.056, 0.044, 0.018)), Euler((0, 0, 0.2)), m_base, subdiv=1)
    one_shroom(Vector((-0.014, 0.0, -0.052)), 0.125, 0.054, Euler((0.08, -0.14, 0.0)))
    one_shroom(Vector((0.034, -0.014, -0.052)), 0.088, 0.038, Euler((0.18, 0.26, 0.3)))
    one_shroom(Vector((-0.032, 0.024, -0.054)), 0.068, 0.028, Euler((-0.16, -0.28, -0.2)))


def build_ember_herb(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_stem = mat_slot(obj, "Mat_PBR_BarkPine")
    m_leaf = mat_slot(obj, "Mat_PBR_LeafDeep")
    m_ember = mat_slot(obj, "Mat_PBR_EmberGlow")

    add_swept_tube(bm, [Vector((0, 0, -0.095)), Vector((0.004, 0, -0.01)), Vector((0, 0, 0.068))], [0.006, 0.005, 0.004], [0.006, 0.005, 0.004], m_stem, segs=6)
    for k in range(6):
        a = (k / 6.0) * math.tau + 0.2
        z_l = -0.048 + (k % 3) * 0.032
        add_curved_leaf(bm, Vector((0, 0, z_l)), 0.072, 0.032, 0.018, 0.006, Euler((0, -0.45 - (k % 2) * 0.2, a)), m_leaf, steps=4, thickness=0.0024)
        # Glowing ember bud at axil
        add_ellipsoid(bm, Vector((math.cos(a) * 0.020, math.sin(a) * 0.020, z_l + 0.014)), Vector((0.010, 0.009, 0.012)), Euler((0, 0, a)), m_ember, subdiv=1)
    add_ellipsoid(bm, Vector((0, 0, 0.078)), Vector((0.014, 0.014, 0.018)), Euler((0, 0, 0)), m_ember, subdiv=1)


def build_sun_root(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_root = mat_slot(obj, "Mat_PBR_ProduceYellow")
    m_tip = mat_slot(obj, "Mat_PBR_ProduceCopper")
    m_leaf = mat_slot(obj, "Mat_PBR_LeafFresh")

    # Forked golden taproot
    add_lathed_organic(
        bm,
        Vector((0, 0, 0)),
        [(0.0, -0.088), (0.012, -0.062), (0.028, -0.024), (0.042, 0.018), (0.040, 0.046), (0.022, 0.062), (0.0, 0.064)],
        m_root,
        segs=12,
        lobe_count=5,
        lobe_amp=0.06,
        asym_x=0.008,
    )
    add_swept_tube(bm, [Vector((0.014, -0.006, -0.016)), Vector((0.036, -0.016, -0.062)), Vector((0.046, -0.018, -0.098))], [0.016, 0.010, 0.004], [0.016, 0.010, 0.004], m_tip, segs=7)
    add_swept_tube(bm, [Vector((-0.016, 0.008, -0.008)), Vector((-0.040, 0.016, -0.052)), Vector((-0.048, 0.022, -0.086))], [0.014, 0.009, 0.003], [0.014, 0.009, 0.003], m_tip, segs=7)
    for k in range(5):
        a = (k / 5.0) * math.tau
        add_curved_leaf(bm, Vector((math.cos(a) * 0.012, math.sin(a) * 0.012, 0.056)), 0.078, 0.030, 0.022, 0.006, Euler((0, -0.92, a)), m_leaf, steps=4, thickness=0.0022)


# ──────────────────────────────────────────────────────────────────────
# 3. CORE & PROCESSED FOODS (14)
# ──────────────────────────────────────────────────────────────────────

def build_bone_in_steak(obj: bpy.types.Object, bm: bmesh.types.BMesh, meat_mat: str, burnt: bool = False) -> None:
    m_meat = mat_slot(obj, meat_mat)
    m_bone = mat_slot(obj, "Mat_PBR_MeatBurnt" if burnt else "Mat_PBR_ProduceCream")

    # Contoured T-bone / chop silhouette lying flat
    scale = 0.88 if burnt else 1.0
    add_lathed_organic(
        bm,
        Vector((0, 0, 0)),
        [
            (0.0, -0.018 * scale),
            (0.068 * scale, -0.018 * scale),
            (0.076 * scale, 0.0),
            (0.068 * scale, 0.018 * scale),
            (0.0, 0.020 * scale),
        ],
        m_meat,
        segs=16,
        lobe_count=3,
        lobe_amp=0.14,
        asym_x=0.014,
    )
    # Marrow bone protrusion on side
    add_cylinder(bm, Vector((-0.022, -0.006, 0.002)), 0.016 * scale, 0.016 * scale, 0.044 * scale, Euler((0, 0, 0)), m_bone, segs=10)
    if not burnt and meat_mat == "Mat_PBR_MeatCooked":
        # Fresh herb garnish sprig on cooked steak
        m_herb = mat_slot(obj, "Mat_PBR_LeafFresh")
        add_curved_leaf(bm, Vector((0.010, 0.006, 0.021)), 0.052, 0.022, 0.008, 0.004, Euler((0, 0.12, 0.5)), m_herb, steps=3, thickness=0.002)
        add_curved_leaf(bm, Vector((0.014, -0.006, 0.021)), 0.044, 0.018, 0.006, 0.003, Euler((0, 0.16, -0.7)), m_herb, steps=3, thickness=0.002)
    elif burnt:
        # Blistered char ridges
        for bx, by in [(0.024, 0.018), (-0.018, 0.026), (0.032, -0.022)]:
            add_ellipsoid(bm, Vector((bx, by, 0.016)), Vector((0.018, 0.014, 0.010)), Euler((0.2, 0.1, 0.3)), m_meat, subdiv=1)


def build_fish_x(obj: bpy.types.Object, bm: bmesh.types.BMesh, body_mat: str, fin_mat: str, stripe_mat: str, height_sc: float = 1.0) -> None:
    """Build sleek fish oriented along +X (head +X, tail -X, matching Batch 3A fish & ItemIconBaker)."""
    m_body = mat_slot(obj, body_mat)
    m_fin = mat_slot(obj, fin_mat)
    m_str = mat_slot(obj, stripe_mat)
    m_eye = mat_slot(obj, "Mat_PBR_MeatBurnt")

    pts = [
        Vector((-0.118, 0, 0)), Vector((-0.078, 0, 0.002)), Vector((-0.028, 0, 0.004)),
        Vector((0.030, 0, 0.003)), Vector((0.082, 0, 0.000)), Vector((0.118, 0, -0.004)),
    ]
    rxs = [0.006, 0.013, 0.021, 0.023, 0.018, 0.007]
    rzs = [0.010 * height_sc, 0.024 * height_sc, 0.042 * height_sc, 0.044 * height_sc, 0.032 * height_sc, 0.012 * height_sc]
    add_swept_tube(bm, pts, rxs, rzs, m_body, segs=12)
    # Tail fork
    add_fin_blade(bm, Vector((-0.112, 0, 0.008)), Vector((-0.112, 0, -0.008)), Vector((-0.168, 0, 0.042 * height_sc)), Vector((-0.162, 0, 0.004)), 0.004, m_fin)
    add_fin_blade(bm, Vector((-0.112, 0, -0.008)), Vector((-0.112, 0, 0.008)), Vector((-0.162, 0, -0.004)), Vector((-0.168, 0, -0.042 * height_sc)), 0.004, m_fin)
    # Dorsal & pectoral fins
    add_fin_blade(bm, Vector((-0.028, 0, 0.036 * height_sc)), Vector((0.034, 0, 0.038 * height_sc)), Vector((-0.046, 0, 0.068 * height_sc)), Vector((0.018, 0, 0.062 * height_sc)), 0.004, m_fin)
    for sy in (-1.0, 1.0):
        add_fin_blade(bm, Vector((0.056, sy * 0.016, -0.008)), Vector((0.040, sy * 0.018, -0.020)), Vector((0.018, sy * 0.038, -0.022)), Vector((0.024, sy * 0.034, -0.032)), 0.003, m_str)
        add_ellipsoid(bm, Vector((0.088, sy * 0.015, 0.010 * height_sc)), Vector((0.007, 0.005, 0.007)), Euler((0, 0, 0)), m_eye, subdiv=0)


def build_grilled_fish(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_stick = mat_slot(obj, "Mat_PBR_BarkPine")
    m_fish = mat_slot(obj, "Mat_PBR_MeatCooked")
    m_lemon = mat_slot(obj, "Mat_PBR_ProduceYellow")
    m_herb = mat_slot(obj, "Mat_PBR_LeafFresh")

    # Bamboo skewer along +X piercing golden-seared fillet w/ lemon wedge & herbs
    add_cylinder(bm, Vector((0, 0, 0)), 0.005, 0.004, 0.255, Euler((0, math.pi * 0.5, 0)), m_stick, segs=7)
    add_swept_tube(
        bm,
        [Vector((-0.072, 0, 0)), Vector((-0.028, 0, 0.002)), Vector((0.028, 0, 0.002)), Vector((0.076, 0, -0.002))],
        [0.014, 0.026, 0.024, 0.012],
        [0.022, 0.038, 0.036, 0.018],
        m_fish,
        segs=10,
    )
    add_ellipsoid(bm, Vector((0.008, -0.022, 0.018)), Vector((0.026, 0.014, 0.016)), Euler((0.2, 0.2, 0.4)), m_lemon, subdiv=1)
    add_curved_leaf(bm, Vector((-0.016, 0.020, 0.016)), 0.046, 0.020, 0.006, 0.003, Euler((0, 0.12, 0.6)), m_herb, steps=2, thickness=0.002)


def build_soup_bowl(obj: bpy.types.Object, bm: bmesh.types.BMesh, bowl_mat: str, broth_mat: str, garnish_a: str, garnish_b: str) -> None:
    m_b = mat_slot(obj, bowl_mat)
    m_br = mat_slot(obj, broth_mat)
    m_ga = mat_slot(obj, garnish_a)
    m_gb = mat_slot(obj, garnish_b)
    m_sp = mat_slot(obj, "Mat_PBR_BarkPine")

    add_bowl_shell(bm, Vector((0, 0, -0.046)), 0.056, 0.092, 0.074, 0.011, m_b, segs=18)
    add_cylinder(bm, Vector((0, 0, 0.012)), 0.080, 0.080, 0.010, Euler((0, 0, 0)), m_br, segs=16)
    for k, (gx, gy, r) in enumerate([(-0.028, 0.012, 0.017), (0.022, -0.020, 0.016), (0.006, 0.032, 0.015)]):
        add_ellipsoid(bm, Vector((gx, gy, 0.020)), Vector((r, r * 0.85, 0.010)), Euler((0.1, 0.2, k * 0.8)), m_ga, subdiv=1)
    for gx, gy in [(-0.014, -0.024), (0.032, 0.014)]:
        add_curved_leaf(bm, Vector((gx, gy, 0.019)), 0.034, 0.018, 0.005, 0.002, Euler((0, 0.12, gx * 20)), m_gb, steps=2, thickness=0.002)
    add_swept_tube(bm, [Vector((-0.016, -0.012, 0.016)), Vector((0.088, 0.026, 0.072))], [0.006, 0.005], [0.005, 0.004], m_sp, segs=6)
    add_ellipsoid(bm, Vector((-0.020, -0.014, 0.018)), Vector((0.020, 0.015, 0.007)), Euler((0.2, 0.3, 0.2)), m_sp, subdiv=1)


def build_wheat_flour(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_sack = mat_slot(obj, "Mat_PBR_PaperParchment")
    m_flour = mat_slot(obj, "Mat_PBR_PetalWhite")
    m_tie = mat_slot(obj, "Mat_PBR_LeatherFabric")
    m_scoop = mat_slot(obj, "Mat_PBR_WoodTimber")

    # Open rolled-down burlap/linen grain sack overflowing with white flour
    add_bowl_shell(bm, Vector((0, 0, -0.068)), 0.066, 0.076, 0.132, 0.012, m_sack, segs=14, rim_mat=m_tie)
    add_ellipsoid(bm, Vector((0, 0, 0.062)), Vector((0.062, 0.058, 0.030)), Euler((0, 0, 0)), m_flour, subdiv=2)
    add_cylinder(bm, Vector((0, 0, -0.016)), 0.077, 0.078, 0.015, Euler((0, 0, 0)), m_tie, segs=14)
    # Wooden flour scoop tucked diagonally in pile
    add_swept_tube(bm, [Vector((-0.012, -0.010, 0.070)), Vector((0.068, 0.024, 0.118))], [0.006, 0.005], [0.005, 0.004], m_scoop, segs=6)
    add_ellipsoid(bm, Vector((-0.018, -0.014, 0.070)), Vector((0.024, 0.018, 0.012)), Euler((0.2, 0.4, 0.3)), m_scoop, subdiv=1)


def build_baked_potato(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_skin = mat_slot(obj, "Mat_PBR_ProduceBrown")
    m_flesh = mat_slot(obj, "Mat_PBR_ProduceCream")
    m_butter = mat_slot(obj, "Mat_PBR_ProduceYellow")
    m_chive = mat_slot(obj, "Mat_PBR_LeafFresh")

    # Split russet half-cradle w/ fluffy pale interior, melting butter pat & chives
    add_lathed_organic(bm, Vector((0, 0, -0.006)), [(0.0, -0.040), (0.050, -0.032), (0.068, 0.0), (0.058, 0.024), (0.0, 0.026)], m_skin, segs=14, lobe_count=3, lobe_amp=0.09, rot=Euler((0, 0.15, 0.1)))
    add_ellipsoid(bm, Vector((0, 0, 0.018)), Vector((0.058, 0.038, 0.018)), Euler((0, 0, 0.1)), m_flesh, subdiv=2)
    add_beveled_box(bm, Vector((0.002, 0.0, 0.034)), Vector((0.030, 0.026, 0.014)), Euler((0.08, -0.06, 0.3)), 0.003, m_butter, segs=1, smooth=True)
    for cx, cy in [(-0.022, 0.008), (0.024, -0.010), (0.004, 0.020)]:
        add_ellipsoid(bm, Vector((cx, cy, 0.036)), Vector((0.008, 0.005, 0.004)), Euler((0, 0, cx * 30)), m_chive, subdiv=0)


def build_roasted_corn(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_cob = mat_slot(obj, "Mat_PBR_ProduceOrange")
    m_char = mat_slot(obj, "Mat_PBR_MeatBurnt")
    m_stick = mat_slot(obj, "Mat_PBR_BarkPine")

    add_cylinder(bm, Vector((0, 0, -0.010)), 0.007, 0.006, 0.245, Euler((0, 0, 0)), m_stick, segs=7)
    cob_prof = [(0.0, -0.062), (0.028, -0.050), (0.034, -0.012), (0.032, 0.032), (0.024, 0.068), (0.0, 0.082)]
    add_lathed_organic(bm, Vector((0, 0, 0.020)), cob_prof, m_cob, segs=12, lobe_count=6, lobe_amp=0.07)
    # Blistered fire-charred patches along kernels
    for a, z in [(0.4, 0.018), (2.2, 0.054), (4.1, -0.010), (5.5, 0.036)]:
        add_ellipsoid(bm, Vector((math.cos(a) * 0.031, math.sin(a) * 0.031, z)), Vector((0.010, 0.010, 0.014)), Euler((0, 0, a)), m_char, subdiv=0)


def build_chamomile_tea(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_mug = mat_slot(obj, "Mat_PBR_WoodTimber")
    m_tea = mat_slot(obj, "Mat_PBR_PetalGold")
    m_white = mat_slot(obj, "Mat_PBR_PetalWhite")

    add_bowl_shell(bm, Vector((0, 0, -0.054)), 0.044, 0.056, 0.106, 0.009, m_mug, segs=16)
    add_cylinder(bm, Vector((0, 0, 0.036)), 0.046, 0.046, 0.008, Euler((0, 0, 0)), m_tea, segs=14)
    # Curved mug handle
    add_swept_tube(
        bm,
        [Vector((0.050, 0, 0.030)), Vector((0.082, 0, 0.018)), Vector((0.082, 0, -0.018)), Vector((0.046, 0, -0.032))],
        [0.008, 0.008, 0.008, 0.008],
        [0.007, 0.007, 0.007, 0.007],
        m_mug,
        segs=7,
    )
    add_ellipsoid(bm, Vector((-0.010, 0.008, 0.041)), Vector((0.014, 0.014, 0.006)), Euler((0, 0, 0)), m_white, subdiv=1)


def build_aloe_salve(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_jar = mat_slot(obj, "Mat_PBR_StoneNeutral")
    m_balm = mat_slot(obj, "Mat_PBR_LeafSage")
    m_cork = mat_slot(obj, "Mat_PBR_BarkPine")
    m_lbl = mat_slot(obj, "Mat_PBR_PaperParchment")

    add_bowl_shell(bm, Vector((0, 0, -0.048)), 0.052, 0.058, 0.084, 0.010, m_jar, segs=16)
    add_cylinder(bm, Vector((0, 0, 0.024)), 0.047, 0.047, 0.010, Euler((0, 0, 0)), m_balm, segs=14)
    add_cylinder(bm, Vector((0, 0, -0.010)), 0.0595, 0.0595, 0.032, Euler((0, 0, 0)), m_lbl, segs=16)
    # Resting wooden cork lid beside jar
    add_cylinder(bm, Vector((0.072, -0.018, -0.036)), 0.038, 0.032, 0.022, Euler((0.1, -0.15, 0)), m_cork, segs=12)


# ──────────────────────────────────────────────────────────────────────
# 4. SURVIVAL, MEDICAL, NARRATIVE & RELIC ITEMS (6)
# ──────────────────────────────────────────────────────────────────────

def build_campfire_kit(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_stone = mat_slot(obj, "Mat_PBR_StoneFlint")
    m_log = mat_slot(obj, "Mat_PBR_BarkPine")
    m_tinder = mat_slot(obj, "Mat_PBR_LeafWheat")
    m_tie = mat_slot(obj, "Mat_PBR_LeatherFabric")

    # Ring of 7 rounded cobbles + crossed split kindling teepee + dry tinder nest
    for k in range(7):
        a = (k / 7.0) * math.tau
        add_ellipsoid(bm, Vector((math.cos(a) * 0.086, math.sin(a) * 0.086, -0.042)), Vector((0.032, 0.024, 0.020)), Euler((0.1, 0.2, a + 0.3)), m_stone, subdiv=1)
    add_ellipsoid(bm, Vector((0, 0, -0.040)), Vector((0.050, 0.048, 0.018)), Euler((0, 0, 0)), m_tinder, subdiv=1)
    for k in range(5):
        a = (k / 5.0) * math.tau
        p0 = Vector((math.cos(a) * 0.068, math.sin(a) * 0.068, -0.042))
        p1 = Vector((-math.cos(a) * 0.018, -math.sin(a) * 0.018, 0.072))
        add_swept_tube(bm, [p0, p1], [0.012, 0.009], [0.011, 0.008], m_log, segs=7)
    add_cylinder(bm, Vector((0, 0, 0.046)), 0.024, 0.024, 0.012, Euler((0, 0, 0)), m_tie, segs=10)


def build_water_flask(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_leather = mat_slot(obj, "Mat_PBR_LeatherFabric")
    m_metal = mat_slot(obj, "Mat_PBR_IronForged")
    m_cork = mat_slot(obj, "Mat_PBR_BarkPine")
    m_strap = mat_slot(obj, "Mat_PBR_WoodTimber")

    # Classic stitched round canteen wrapped in leather w/ iron collar & cork
    add_ellipsoid(bm, Vector((0, 0, -0.008)), Vector((0.076, 0.044, 0.078)), Euler((0, 0, 0)), m_leather, subdiv=2)
    add_cylinder(bm, Vector((0, 0, -0.008)), 0.078, 0.078, 0.024, Euler((math.pi * 0.5, 0, 0)), m_strap, segs=16)
    # Iron neck ring + tapered spout + cork stopper
    add_cylinder(bm, Vector((0, 0, 0.076)), 0.020, 0.018, 0.028, Euler((0, 0, 0)), m_metal, segs=12)
    add_cylinder(bm, Vector((0, 0, 0.098)), 0.015, 0.018, 0.024, Euler((0, 0, 0)), m_cork, segs=10)
    # Twin shoulder D-ring lugs
    for sx in (-1.0, 1.0):
        add_beveled_box(bm, Vector((sx * 0.076, 0, 0.022)), Vector((0.014, 0.014, 0.020)), Euler((0, 0, 0)), 0.003, m_metal, segs=1)


def build_herb_bandage(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_cloth = mat_slot(obj, "Mat_PBR_PaperParchment")
    m_herb = mat_slot(obj, "Mat_PBR_LeafFresh")
    m_tie = mat_slot(obj, "Mat_PBR_ProduceRed")

    # Thick rolled linen bandage w/ tucked green medicinal herb leaves & crimson cross-tie
    add_cylinder(bm, Vector((0, 0, 0)), 0.048, 0.048, 0.088, Euler((0, math.pi * 0.5, 0.25)), m_cloth, segs=16)
    add_cylinder(bm, Vector((0, 0, 0)), 0.020, 0.020, 0.092, Euler((0, math.pi * 0.5, 0.25)), m_tie, segs=10)
    # Unrolled linen tail
    add_beveled_box(bm, Vector((0.0, -0.042, -0.040)), Vector((0.084, 0.056, 0.008)), Euler((0, 0, 0.25)), 0.002, m_cloth, segs=1)
    add_cylinder(bm, Vector((0, 0, 0)), 0.050, 0.050, 0.014, Euler((0, math.pi * 0.5, 0.25)), m_tie, segs=16)
    add_curved_leaf(bm, Vector((-0.022, -0.042, 0.024)), 0.064, 0.032, 0.014, 0.006, Euler((0.4, 0.2, -0.8)), m_herb, steps=3, thickness=0.0024)
    add_curved_leaf(bm, Vector((0.016, -0.040, 0.018)), 0.052, 0.026, 0.012, 0.005, Euler((0.3, -0.2, -2.0)), m_herb, steps=3, thickness=0.0024)


def build_castaway_journal(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_cover = mat_slot(obj, "Mat_PBR_LeatherFabric")
    m_pages = mat_slot(obj, "Mat_PBR_PaperParchment")
    m_brass = mat_slot(obj, "Mat_PBR_MetalBronze")

    # Beveled cream page block + thicker front/back leather boards + rounded spine w/ 3 ribs
    add_beveled_box(bm, Vector((0.006, 0, 0)), Vector((0.148, 0.194, 0.034)), Euler((0, 0, 0)), 0.003, m_pages, segs=1)
    add_beveled_box(bm, Vector((0, 0, 0.021)), Vector((0.162, 0.208, 0.010)), Euler((0, 0, 0)), 0.004, m_cover, segs=1, smooth=True)
    add_beveled_box(bm, Vector((0, 0, -0.021)), Vector((0.162, 0.208, 0.010)), Euler((0, 0, 0)), 0.004, m_cover, segs=1, smooth=True)
    add_cylinder(bm, Vector((-0.078, 0, 0)), 0.026, 0.026, 0.208, Euler((math.pi * 0.5, 0, 0)), m_cover, segs=12)
    for ry in (-0.068, 0.0, 0.068):
        add_cylinder(bm, Vector((-0.078, ry, 0)), 0.029, 0.029, 0.010, Euler((math.pi * 0.5, 0, 0)), m_brass, segs=10)
    # Leather wrap strap & brass clasp on right edge
    add_beveled_box(bm, Vector((0.076, 0, 0)), Vector((0.028, 0.026, 0.056)), Euler((0, 0, 0)), 0.004, m_cover, segs=1)
    add_beveled_box(bm, Vector((0.068, 0, 0.029)), Vector((0.024, 0.032, 0.008)), Euler((0, 0, 0)), 0.002, m_brass, segs=1)


def build_ancient_shard(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_stone = mat_slot(obj, "Mat_PBR_StoneFlint")
    m_glow = mat_slot(obj, "Mat_PBR_CrystalConduit")
    m_bronze = mat_slot(obj, "Mat_PBR_MetalBronze")

    # Dark carved flint plinth w/ bronze collar & 3 faceted glowing crystal spires
    add_cylinder(bm, Vector((0, 0, -0.068)), 0.062, 0.050, 0.044, Euler((0, 0, 0)), m_stone, segs=6, smooth=False)
    add_cylinder(bm, Vector((0, 0, -0.044)), 0.054, 0.052, 0.014, Euler((0, 0, 0)), m_bronze, segs=6, smooth=False)
    for pos, r_bot, h, rot in [
        (Vector((0.0, 0.0, 0.028)), 0.034, 0.165, Euler((0.05, -0.06, 0.2))),
        (Vector((-0.036, 0.018, -0.002)), 0.020, 0.102, Euler((0.28, -0.32, 0.6))),
        (Vector((0.034, -0.016, -0.010)), 0.018, 0.088, Euler((-0.24, 0.34, -0.4))),
    ]:
        add_cylinder(bm, pos, r_bot, r_bot * 0.68, h * 0.62, rot, m_glow, segs=6, smooth=False)
        rm = rot.to_matrix()
        add_cylinder(bm, pos + rm @ Vector((0, 0, h * 0.48)), r_bot * 0.68, 0.0, h * 0.36, rot, m_glow, segs=6, smooth=False)


def build_radio_battery(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_body = mat_slot(obj, "Mat_PBR_ProduceYellow")
    m_steel = mat_slot(obj, "Mat_PBR_IronForged")
    m_pos = mat_slot(obj, "Mat_PBR_ProduceRed")
    m_cop = mat_slot(obj, "Mat_PBR_MetalCopper")

    # Industrial marine yellow-steel power cell w/ forged bumper rails, vent ribs & twin terminals
    add_beveled_box(bm, Vector((0, 0, -0.006)), Vector((0.156, 0.108, 0.128)), Euler((0, 0, 0)), 0.010, m_body, segs=1, smooth=False)
    add_beveled_box(bm, Vector((0, 0, -0.068)), Vector((0.166, 0.118, 0.020)), Euler((0, 0, 0)), 0.004, m_steel, segs=1)
    add_beveled_box(bm, Vector((0, 0, 0.058)), Vector((0.164, 0.116, 0.018)), Euler((0, 0, 0)), 0.004, m_steel, segs=1)
    for vz in (-0.028, 0.0, 0.028):
        add_beveled_box(bm, Vector((0, -0.056, vz)), Vector((0.112, 0.008, 0.010)), Euler((0, 0, 0)), 0.002, m_steel, segs=1)
    # Top copper/red (+) and steel (-) terminals + carrying bail
    add_cylinder(bm, Vector((-0.044, 0, 0.080)), 0.015, 0.015, 0.032, Euler((0, 0, 0)), m_pos, segs=10)
    add_cylinder(bm, Vector((-0.044, 0, 0.098)), 0.009, 0.009, 0.014, Euler((0, 0, 0)), m_cop, segs=10)
    add_cylinder(bm, Vector((0.044, 0, 0.080)), 0.014, 0.014, 0.032, Euler((0, 0, 0)), m_steel, segs=10)
    add_swept_tube(bm, [Vector((-0.072, 0, 0.064)), Vector((-0.048, 0, 0.106)), Vector((0.048, 0, 0.106)), Vector((0.072, 0, 0.064))], [0.006] * 4, [0.006] * 4, m_steel, segs=6)


BUILDERS = {
    # 1. Flowers (6)
    "Sunflower": build_sunflower,
    "WildLavender": build_wild_lavender,
    "CrimsonRose": build_crimson_rose,
    "CoastalDaisy": build_coastal_daisy,
    "GoldenMarigold": build_golden_marigold,
    "NightLotus": build_night_lotus,
    # 2. Herbs, Mushrooms, Honey & Berries (10)
    "WildMint": build_wild_mint,
    "Chamomile": build_chamomile,
    "AloeVera": build_aloe_vera,
    "SilverSage": build_silver_sage,
    "GingerRoot": build_ginger_root,
    "WildHoneycomb": build_wild_honeycomb,
    "WildBerry": build_wild_berry,
    "GlowMushroom": build_glow_mushroom,
    "EmberHerb": build_ember_herb,
    "SunRoot": build_sun_root,
    # 3. Core & Processed Foods (14)
    "RawMeat": lambda o, bm: build_bone_in_steak(o, bm, "Mat_PBR_MeatRaw", burnt=False),
    "CookedMeat": lambda o, bm: build_bone_in_steak(o, bm, "Mat_PBR_MeatCooked", burnt=False),
    "BurntMeat": lambda o, bm: build_bone_in_steak(o, bm, "Mat_PBR_MeatBurnt", burnt=True),
    "CoastalTrout": lambda o, bm: __import__("build_batch3a_seafood").build_anatomical_fish(o, bm, "Mat_PBR_FishSpottedSkin", "Mat_PBR_FishSilverScale", "Mat_PBR_ProducePeach", 0.28, 0.088, 0.042, 0.058, tail_fork=0.58),
    "LagoonPerch": lambda o, bm: __import__("build_batch3a_seafood").build_anatomical_fish(o, bm, "Mat_PBR_FishReefStripe", "Mat_PBR_FishSilverScale", "Mat_PBR_LeafFresh", 0.27, 0.106, 0.046, 0.056, tail_fork=0.46, dorsal_height=0.50),
    "GrilledFish": build_grilled_fish,
    "MushroomSoup": lambda o, bm: build_soup_bowl(o, bm, "Mat_PBR_WoodTimber", "Mat_PBR_ProduceCream", "Mat_PBR_CrystalConduit", "Mat_PBR_LeafFresh"),
    "HeartyStew": lambda o, bm: build_soup_bowl(o, bm, "Mat_PBR_StoneFlint", "Mat_PBR_MeatCooked", "Mat_PBR_ProduceOrange", "Mat_PBR_LeafFresh"),
    "PumpkinSoup": lambda o, bm: build_soup_bowl(o, bm, "Mat_PBR_BarkPine", "Mat_PBR_ProduceOrange", "Mat_PBR_ProduceCream", "Mat_PBR_LeafSage"),
    "WheatFlour": build_wheat_flour,
    "BakedPotato": build_baked_potato,
    "RoastedCorn": build_roasted_corn,
    "ChamomileTea": build_chamomile_tea,
    "AloeSalve": build_aloe_salve,
    # 4. Survival, Medical, Narrative & Relics (6)
    "CampfireKit": build_campfire_kit,
    "WaterFlask": build_water_flask,
    "HerbBandage": build_herb_bandage,
    "CastawayJournal": build_castaway_journal,
    "AncientShard": build_ancient_shard,
    "RadioBattery": build_radio_battery,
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
        tris, mats, dims = finalize_and_export(obj, bm, item_id, preserve_existing_uvs=(item_id in ("CoastalTrout", "LagoonPerch")))
        print(f"[Batch4B] {item_id:18s} | tris={tris:4d} | mats={mats} | dims=({dims[0]:.2f},{dims[1]:.2f},{dims[2]:.2f})")
        objs.append((item_id, obj))

    save_and_render_sheet(
        objs,
        "PROPS_Batch4B_FloraSurvival.blend",
        "blender_props_batch4b_sheet.png",
        cols=6,
        cell_x=0.38,
        cell_y=0.34,
        res_x=2040,
        res_y=1360,
        cam_dist=4.2,
        lens=44.0,
        rot_deg=(28.0, -8.0, 22.0),
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
