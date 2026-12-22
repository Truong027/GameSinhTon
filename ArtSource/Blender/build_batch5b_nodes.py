#!/usr/bin/env python3
"""EmberIsle V29 — Batch 5B: 10 sculpted real-world PBR ResourceNodes -> NODE_<Name>.fbx.

Pivot & Grounding Law:
  - NO automatic re-centering.
  - Every node extends -0.14..-0.48 m below Z=0 for rock-solid slope grounding.
  - Alpha-cutout foliage cards (Mat_PBR_FoliageCard / Mat_PBR_BushLeafCard) write explicit
    [0,1]x[0,1] UVs and export with preserve_existing_uvs=True so Smart UV Project never scrambles them.
"""

from __future__ import annotations

import math
import os
import random
import sys
import bpy
import bmesh
from mathutils import Euler, Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from batch3_common import (  # noqa: E402
    add_curved_leaf,
    add_cylinder,
    add_ellipsoid,
    add_lathed_organic,
    add_swept_tube,
    export_custom_fbx,
    mat_slot,
    reset_scene,
    save_and_render_sheet,
)

NODES_OUT = r"E:\GameNew\EmberIsle_Unity\Assets\_Project\Art\Meshes\Nodes"


def make_obj(name: str) -> tuple[bpy.types.Object, bmesh.types.BMesh]:
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj, bmesh.new()


def add_craggy_rock(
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
            + 0.19 * math.sin(d.x * 3.0 + p1) * math.cos(d.y * 2.7 + p2)
            + 0.13 * math.cos(d.z * 3.6 + p3)
            + rng.uniform(-0.05, 0.05)
        )
        local = Vector((d.x * radii.x * n, d.y * radii.y * n, d.z * radii.z * n))
        if flatten_bottom and local.z < -radii.z * 0.55:
            local.z = -radii.z * 0.55
        v.co = center + rm @ local
    for f in bm.faces:
        if f not in prev:
            f.material_index = mat_idx
            f.smooth = False


def add_foliage_card(
    bm: bmesh.types.BMesh,
    uv_layer,
    origin: Vector,
    rot: Euler,
    width: float,
    length: float,
    droop: float,
    mat_idx: int,
) -> None:
    """Create a curved 2x2 double-arch foliage card with explicit [0,1]x[0,1] UVs for alpha cutout."""
    rm = rot.to_matrix()
    # Grid of 3 (U: -0.5, 0, +0.5) x 3 (V: 0, 0.5, 1.0)
    verts_grid: list[list[bmesh.types.BMVert]] = []
    uvs_grid: list[list[tuple[float, float]]] = []
    for vi, v in enumerate((0.0, 0.5, 1.0)):
        row_v = []
        row_uv = []
        for ui, u in enumerate((0.0, 0.5, 1.0)):
            lx = (u - 0.5) * width
            ly = -v * length  # extends along Blender -Y (Unity +Z)
            cup = -abs(u - 0.5) * width * 0.14
            lz = -v * v * droop + math.sin(v * math.pi) * droop * 0.28 + cup
            row_v.append(bm.verts.new(origin + rm @ Vector((lx, ly, lz))))
            row_uv.append((u, v))
        verts_grid.append(row_v)
        uvs_grid.append(row_uv)

    for r in range(2):
        for c in range(2):
            f = bm.faces.new((
                verts_grid[r][c],
                verts_grid[r][c + 1],
                verts_grid[r + 1][c + 1],
                verts_grid[r + 1][c],
            ))
            f.material_index = mat_idx
            f.smooth = True
            uvs = (
                uvs_grid[r][c],
                uvs_grid[r][c + 1],
                uvs_grid[r + 1][c + 1],
                uvs_grid[r + 1][c],
            )
            for loop, uv in zip(f.loops, uvs):
                loop[uv_layer].uv = uv


def ensure_card_uvs(bm: bmesh.types.BMesh):
    uv_layer = bm.loops.layers.uv.verify()
    return uv_layer


def auto_box_uv_non_card(bm: bmesh.types.BMesh, uv_layer, card_mat_indices: set[int], scale: float = 0.7) -> None:
    """Assign clean box-projected UVs only to solid (non-card) faces, preserving explicit foliage card UVs."""
    for f in bm.faces:
        if f.material_index in card_mat_indices:
            continue
        n = f.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for loop in f.loops:
            co = loop.vert.co
            if az >= ax and az >= ay:
                loop[uv_layer].uv = (co.x * scale, co.y * scale)
            elif ax >= ay:
                loop[uv_layer].uv = (co.y * scale, co.z * scale)
            else:
                loop[uv_layer].uv = (co.x * scale, co.z * scale)


def build_pine_tree() -> bpy.types.Object:
    obj, bm = make_obj("NODE_PineTree")
    uv_layer = ensure_card_uvs(bm)
    m_bark = mat_slot(obj, "Mat_PBR_BarkPine")
    m_card = mat_slot(obj, "Mat_PBR_FoliageCard")

    # 5 flared buttress roots anchored -0.52 m below ground
    for r in range(5):
        ang = r * math.tau / 5.0 + 0.3
        rd = Vector((math.cos(ang), math.sin(ang), 0.0))
        add_swept_tube(
            bm,
            [rd * 0.80 + Vector((0, 0, -0.52)), rd * 0.32 + Vector((0, 0, 0.28)), Vector((0, 0, 1.05))],
            [0.15, 0.22, 0.27],
            [0.13, 0.20, 0.27],
            m_bark,
            segs=8,
        )

    # Gently curved tapered pine trunk (Z=-0.45..7.25)
    add_swept_tube(
        bm,
        [
            Vector((0.0, 0.0, -0.45)),
            Vector((0.07, -0.04, 2.0)),
            Vector((0.03, 0.04, 4.4)),
            Vector((-0.02, 0.0, 7.25)),
        ],
        [0.40, 0.26, 0.16, 0.042],
        [0.40, 0.26, 0.16, 0.042],
        m_bark,
        segs=12,
    )

    # 4 deadwood lower branch snags
    for d in range(4):
        yaw = d * 1.65 + 0.4
        dd = Vector((math.cos(yaw), math.sin(yaw), 0.0))
        hz = 1.40 + d * 0.24
        add_swept_tube(bm, [Vector((0, 0, hz)), dd * 0.56 + Vector((0, 0, hz - 0.10))], [0.050, 0.014], [0.050, 0.014], m_bark, segs=6)

    # 6 layered whorls of branches + lush alpha-clipped pine bough cards
    tier_counts = (9, 8, 7, 6, 5, 4)
    tier_heights = (2.30, 3.25, 4.20, 5.08, 5.85, 6.50)
    tier_radii = (2.38, 2.05, 1.70, 1.32, 0.92, 0.56)
    for t, (branches, ty, tr) in enumerate(zip(tier_counts, tier_heights, tier_radii)):
        for b in range(branches):
            yaw = (b / branches) * math.tau + t * 0.51
            # dir extends along rotated -Y so card local -Y matches
            rot_yaw = Euler((0.0, 0.0, yaw)).to_matrix()
            dir_v = rot_yaw @ Vector((0.0, -1.0, 0.0))
            b_start = Vector((0.0, 0.0, ty))
            b_mid = b_start + dir_v * (tr * 0.52) + Vector((0, 0, -0.08))
            b_end = b_start + dir_v * (tr * 0.94) + Vector((0, 0, -0.30))
            if t < 4:
                add_swept_tube(bm, [b_start, b_mid, b_end], [0.074, 0.044, 0.016], [0.074, 0.044, 0.016], m_bark, segs=6)
            add_foliage_card(bm, uv_layer, b_start + dir_v * 0.20, Euler((-0.30, 0.15, yaw)), tr * 1.00, tr * 1.08, tr * 0.24, m_card)
            add_foliage_card(bm, uv_layer, b_mid, Euler((-0.42, -0.24, yaw + 0.28)), tr * 0.88, tr * 0.88, tr * 0.20, m_card)

    # Crown spire plumes
    for c in range(5):
        add_foliage_card(bm, uv_layer, Vector((0, 0, 6.72)), Euler((0.92, 0.0, c * math.tau / 5.0)), 0.72, 0.96, 0.10, m_card)

    auto_box_uv_non_card(bm, uv_layer, {m_card}, scale=0.55)
    export_custom_fbx(obj, bm, NODES_OUT, "NODE_PineTree.fbx", preserve_existing_uvs=True)
    return obj


def build_flint_boulder() -> bpy.types.Object:
    obj, bm = make_obj("NODE_FlintBoulder")
    m_stone = mat_slot(obj, "Mat_PBR_StoneFlint")
    m_stone_n = mat_slot(obj, "Mat_PBR_StoneNeutral")

    add_craggy_rock(bm, Vector((0.0, 0.0, 0.22)), Vector((1.22, 1.08, 0.84)), Euler((0.07, -0.05, 0.30)), 501, m_stone, subdiv=3, flatten_bottom=True)
    add_craggy_rock(bm, Vector((0.64, -0.44, 0.08)), Vector((0.68, 0.60, 0.50)), Euler((-0.10, 0.24, 0.95)), 502, m_stone_n, subdiv=2, flatten_bottom=True)
    add_craggy_rock(bm, Vector((-0.58, 0.36, 0.06)), Vector((0.56, 0.52, 0.44)), Euler((0.14, 0.10, -0.55)), 503, m_stone, subdiv=2, flatten_bottom=True)
    add_craggy_rock(bm, Vector((-0.24, -0.68, -0.02)), Vector((0.36, 0.32, 0.26)), Euler((0.2, 0.1, 1.2)), 504, m_stone_n, subdiv=2, flatten_bottom=True)

    export_custom_fbx(obj, bm, NODES_OUT, "NODE_FlintBoulder.fbx")
    return obj


def build_iron_vein() -> bpy.types.Object:
    obj, bm = make_obj("NODE_IronVein")
    m_ore = mat_slot(obj, "Mat_PBR_IronOre")
    m_iron = mat_slot(obj, "Mat_PBR_IronForged")
    m_stone = mat_slot(obj, "Mat_PBR_StoneFlint")

    add_craggy_rock(bm, Vector((0.0, 0.0, 0.26)), Vector((1.26, 1.14, 0.92)), Euler((0.10, 0.0, 0.21)), 511, m_ore, subdiv=3, flatten_bottom=True)
    add_craggy_rock(bm, Vector((0.54, 0.34, 0.08)), Vector((0.60, 0.54, 0.50)), Euler((-0.14, 0.09, 1.22)), 512, m_stone, subdiv=2, flatten_bottom=True)
    # Metallic iron seams erupting prominently from rock
    for i, (pos, rad, rot) in enumerate((
        (Vector((-0.62, -0.56, 0.42)), Vector((0.52, 0.46, 0.54)), Euler((0.24, -0.17, 0.72))),
        (Vector((0.42, -0.62, 0.56)), Vector((0.44, 0.36, 0.46)), Euler((-0.20, 0.28, 0.45))),
        (Vector((-0.14, 0.34, 0.78)), Vector((0.40, 0.34, 0.38)), Euler((0.16, 0.14, -0.60))),
        (Vector((0.68, -0.16, 0.30)), Vector((0.38, 0.34, 0.38)), Euler((0.08, -0.22, 1.10))),
    )):
        add_craggy_rock(bm, pos, rad, rot, 520 + i, m_iron, subdiv=2)

    export_custom_fbx(obj, bm, NODES_OUT, "NODE_IronVein.fbx")
    return obj


def build_copper_vein() -> bpy.types.Object:
    obj, bm = make_obj("NODE_CopperVein")
    m_stone = mat_slot(obj, "Mat_PBR_StoneFlint")
    m_copper = mat_slot(obj, "Mat_PBR_MetalCopper")
    m_patina = mat_slot(obj, "Mat_PBR_LeafSage")

    add_craggy_rock(bm, Vector((0.0, 0.0, 0.22)), Vector((1.20, 1.08, 0.86)), Euler((0.06, -0.04, 0.38)), 531, m_stone, subdiv=3, flatten_bottom=True)
    add_craggy_rock(bm, Vector((-0.56, -0.26, 0.06)), Vector((0.54, 0.50, 0.44)), Euler((0.12, 0.20, -0.5)), 532, m_stone, subdiv=2, flatten_bottom=True)
    for i, (pos, rad, rot) in enumerate((
        (Vector((0.52, -0.64, 0.42)), Vector((0.46, 0.42, 0.48)), Euler((0.22, -0.15, 0.8))),
        (Vector((-0.44, -0.66, 0.38)), Vector((0.40, 0.38, 0.42)), Euler((-0.18, 0.26, 0.2))),
        (Vector((0.08, 0.12, 0.82)), Vector((0.42, 0.36, 0.36)), Euler((0.14, 0.10, -0.4))),
        (Vector((0.76, 0.18, 0.30)), Vector((0.38, 0.34, 0.36)), Euler((0.1, -0.18, 1.3))),
    )):
        add_craggy_rock(bm, pos, rad, rot, 540 + i, m_copper, subdiv=2)
    # Visible oxidized verdigris pockets
    for i, pos in enumerate((Vector((0.16, -0.78, 0.50)), Vector((-0.58, -0.32, 0.56)))):
        add_craggy_rock(bm, pos, Vector((0.28, 0.24, 0.20)), Euler((0.1, 0.2, i)), 548 + i, m_patina, subdiv=1)

    export_custom_fbx(obj, bm, NODES_OUT, "NODE_CopperVein.fbx")
    return obj


def build_coal_vein() -> bpy.types.Object:
    obj, bm = make_obj("NODE_CoalVein")
    m_coal = mat_slot(obj, "Mat_PBR_MeatBurnt")
    m_gloss = mat_slot(obj, "Mat_PBR_ObsidianGlass")
    m_stone = mat_slot(obj, "Mat_PBR_StoneFlint")
    m_sulfur = mat_slot(obj, "Mat_PBR_PetalGold")

    add_craggy_rock(bm, Vector((0.0, 0.0, 0.20)), Vector((1.22, 1.10, 0.80)), Euler((0.04, 0.08, 0.18)), 551, m_coal, subdiv=3, flatten_bottom=True)
    add_craggy_rock(bm, Vector((0.58, -0.30, 0.06)), Vector((0.56, 0.52, 0.44)), Euler((-0.08, 0.16, 0.8)), 552, m_stone, subdiv=2, flatten_bottom=True)
    # Prominent glossy anthracite seams + golden sulfur crystals
    for i, (pos, rad, rot) in enumerate((
        (Vector((-0.56, -0.60, 0.40)), Vector((0.46, 0.42, 0.44)), Euler((0.2, -0.1, 0.5))),
        (Vector((0.32, -0.58, 0.56)), Vector((0.40, 0.34, 0.36)), Euler((-0.1, 0.2, 1.1))),
    )):
        add_craggy_rock(bm, pos, rad, rot, 555 + i, m_gloss, subdiv=2)
    add_craggy_rock(bm, Vector((0.14, -0.82, 0.28)), Vector((0.28, 0.24, 0.26)), Euler((0.15, 0.12, 0.4)), 559, m_sulfur, subdiv=1)
    add_craggy_rock(bm, Vector((-0.62, 0.08, 0.46)), Vector((0.26, 0.22, 0.24)), Euler((0.2, -0.1, 0.9)), 560, m_sulfur, subdiv=1)

    export_custom_fbx(obj, bm, NODES_OUT, "NODE_CoalVein.fbx")
    return obj


def build_berry_bush() -> bpy.types.Object:
    obj, bm = make_obj("NODE_BerryBush")
    uv_layer = ensure_card_uvs(bm)
    m_bark = mat_slot(obj, "Mat_PBR_BarkPine")
    m_card = mat_slot(obj, "Mat_PBR_BushLeafCard")
    m_berry = mat_slot(obj, "Mat_PBR_BerryOrganic")
    rng = random.Random(565)

    for s in range(7):
        yaw = s * math.tau / 7.0 + rng.uniform(-0.1, 0.1)
        rot_yaw = Euler((0, 0, yaw)).to_matrix()
        d = rot_yaw @ Vector((0, -1, 0))
        add_swept_tube(
            bm,
            [Vector((0, 0, -0.26)), d * 0.34 + Vector((0, 0, 0.36)), d * 0.60 + Vector((0, 0, 0.64))],
            [0.045, 0.028, 0.014],
            [0.045, 0.028, 0.014],
            m_bark,
            segs=6,
        )
        add_foliage_card(bm, uv_layer, Vector((0, 0, 0.22)), Euler((-0.40, 0.22, yaw)), 0.86, 0.94, 0.18, m_card)
        add_foliage_card(bm, uv_layer, Vector((0, 0, 0.34)), Euler((-0.18, -0.28, yaw + 0.44)), 0.78, 0.86, 0.16, m_card)

    # 16 clustered ripe berries nestled cleanly inside the broadleaf canopy
    for b in range(16):
        a = b * math.tau / 16.0 + rng.uniform(-0.12, 0.12)
        rad = rng.uniform(0.24, 0.44)
        hz = rng.uniform(0.30, 0.50)
        add_ellipsoid(
            bm,
            Vector((math.cos(a) * rad, math.sin(a) * rad, hz)),
            Vector((0.060, 0.058, 0.056)),
            Euler((0, 0, a)),
            m_berry,
            subdiv=2,
            smooth=True,
        )

    auto_box_uv_non_card(bm, uv_layer, {m_card}, scale=1.1)
    export_custom_fbx(obj, bm, NODES_OUT, "NODE_BerryBush.fbx", preserve_existing_uvs=True)
    return obj


def build_mushroom_cluster() -> bpy.types.Object:
    obj, bm = make_obj("NODE_MushroomCluster")
    m_soil = mat_slot(obj, "Mat_PBR_ForestFloor")
    m_stem = mat_slot(obj, "Mat_PBR_PaperParchment")
    m_cap = mat_slot(obj, "Mat_PBR_CrystalConduit")
    m_bark = mat_slot(obj, "Mat_PBR_BarkPine")

    # Mossy nurse-root tuft anchored at Z=-0.16
    add_craggy_rock(bm, Vector((0.0, 0.0, -0.02)), Vector((0.48, 0.42, 0.16)), Euler((0, 0, 0.2)), 571, m_soil, subdiv=2, flatten_bottom=True)
    add_swept_tube(bm, [Vector((-0.42, 0.12, -0.02)), Vector((0.08, -0.06, 0.08)), Vector((0.44, -0.14, -0.04))], [0.09, 0.11, 0.07], [0.08, 0.09, 0.06], m_bark, segs=8)

    specs = [
        (Vector((0.0, 0.0, 0.02)), 0.36, 0.28, 0.062, Euler((0.04, -0.06, 0.0))),
        (Vector((0.26, -0.18, 0.0)), 0.24, 0.19, 0.045, Euler((-0.12, 0.18, 0.6))),
        (Vector((-0.24, -0.14, 0.0)), 0.20, 0.16, 0.038, Euler((0.15, -0.14, -0.4))),
        (Vector((-0.12, 0.22, 0.0)), 0.28, 0.21, 0.048, Euler((-0.08, -0.12, 1.0))),
        (Vector((0.18, 0.18, -0.02)), 0.15, 0.12, 0.030, Euler((0.18, 0.10, -0.8))),
    ]
    for base, h, cap_r, stem_r, rot in specs:
        rm = rot.to_matrix()
        p_mid = base + rm @ Vector((0.015, 0.0, h * 0.52))
        p_top = base + rm @ Vector((0.0, 0.0, h))
        add_swept_tube(bm, [base + Vector((0, 0, -0.04)), p_mid, p_top], [stem_r * 1.25, stem_r * 0.96, stem_r * 0.80], [stem_r * 1.25, stem_r * 0.96, stem_r * 0.80], m_stem, segs=10)
        cap_prof = [
            (0.0, -cap_r * 0.08),
            (cap_r * 0.88, -cap_r * 0.04),
            (cap_r * 1.02, cap_r * 0.12),
            (cap_r * 0.78, cap_r * 0.34),
            (cap_r * 0.36, cap_r * 0.46),
            (0.0, cap_r * 0.49),
        ]
        add_lathed_organic(bm, p_top, cap_prof, m_cap, segs=14, rot=rot, lobe_count=9, lobe_amp=0.04, smooth=True)

    export_custom_fbx(obj, bm, NODES_OUT, "NODE_MushroomCluster.fbx")
    return obj


def build_wild_herb_patch() -> bpy.types.Object:
    obj, bm = make_obj("NODE_WildHerbPatch")
    uv_layer = ensure_card_uvs(bm)
    m_soil = mat_slot(obj, "Mat_PBR_ForestFloor")
    m_card = mat_slot(obj, "Mat_PBR_BushLeafCard")
    m_leaf = mat_slot(obj, "Mat_PBR_LeafFresh")
    m_petal = mat_slot(obj, "Mat_PBR_PetalWhite")
    m_gold = mat_slot(obj, "Mat_PBR_PetalGold")
    rng = random.Random(581)

    add_craggy_rock(bm, Vector((0, 0, -0.02)), Vector((0.56, 0.50, 0.16)), Euler((0, 0, 0)), 582, m_soil, subdiv=2, flatten_bottom=True)

    for k in range(6):
        yaw = k * math.tau / 6.0
        add_foliage_card(bm, uv_layer, Vector((0, 0, 0.10)), Euler((-0.36, 0.15, yaw)), 0.62, 0.66, 0.14, m_card)

    # Tall chamomile stems + white daisy blooms
    for f in range(9):
        a = f * math.tau / 9.0 + rng.uniform(-0.18, 0.18)
        r = rng.uniform(0.08, 0.42)
        h = rng.uniform(0.38, 0.68)
        bx, by = math.cos(a) * r, math.sin(a) * r
        tx, ty = bx * 1.18, by * 1.18
        add_swept_tube(bm, [Vector((bx, by, -0.03)), Vector(((bx + tx) * 0.5, (by + ty) * 0.5, h * 0.55)), Vector((tx, ty, h))], [0.016, 0.012, 0.009], [0.016, 0.012, 0.009], m_leaf, segs=6)
        head = Vector((tx, ty, h))
        add_ellipsoid(bm, head, Vector((0.036, 0.036, 0.022)), Euler((0, 0, 0)), m_gold, subdiv=1)
        for p in range(7):
            pa = p * math.tau / 7.0
            add_curved_leaf(bm, head + Vector((math.cos(pa) * 0.025, math.sin(pa) * 0.025, 0.0)), 0.068, 0.026, 0.008, -0.004, Euler((0.0, 0.18, pa)), m_petal, steps=3, thickness=0.003)

    auto_box_uv_non_card(bm, uv_layer, {m_card}, scale=1.2)
    export_custom_fbx(obj, bm, NODES_OUT, "NODE_WildHerbPatch.fbx", preserve_existing_uvs=True)
    return obj


def build_wild_flower_patch() -> bpy.types.Object:
    obj, bm = make_obj("NODE_WildFlowerPatch")
    uv_layer = ensure_card_uvs(bm)
    m_soil = mat_slot(obj, "Mat_PBR_ForestFloor")
    m_card = mat_slot(obj, "Mat_PBR_BushLeafCard")
    m_leaf = mat_slot(obj, "Mat_PBR_LeafFresh")
    m_violet = mat_slot(obj, "Mat_PBR_PetalViolet")
    m_gold = mat_slot(obj, "Mat_PBR_PetalGold")
    rng = random.Random(591)

    add_craggy_rock(bm, Vector((0, 0, -0.02)), Vector((0.58, 0.52, 0.16)), Euler((0, 0, 0.4)), 592, m_soil, subdiv=2, flatten_bottom=True)

    for k in range(6):
        yaw = k * math.tau / 6.0 + 0.25
        add_foliage_card(bm, uv_layer, Vector((0, 0, 0.08)), Euler((-0.34, -0.14, yaw)), 0.64, 0.68, 0.15, m_card)

    # Tall lavender flower spikes
    for s in range(7):
        a = s * math.tau / 7.0 + rng.uniform(-0.15, 0.15)
        r = rng.uniform(0.10, 0.40)
        h = rng.uniform(0.46, 0.78)
        bx, by = math.cos(a) * r, math.sin(a) * r
        top = Vector((bx * 1.15, by * 1.15, h))
        add_swept_tube(bm, [Vector((bx, by, -0.03)), Vector((bx * 1.05, by * 1.05, h * 0.52)), top], [0.015, 0.011, 0.008], [0.015, 0.011, 0.008], m_leaf, segs=6)
        for k in range(4):
            zz = -k * 0.042
            add_ellipsoid(bm, top + Vector((0, 0, zz)), Vector((0.036 - k * 0.003, 0.036 - k * 0.003, 0.026)), Euler((0, 0, k * 0.8)), m_violet, subdiv=1)

    # 4 sculpted golden marigold rosettes
    for m in range(4):
        a = m * math.tau / 4.0 + 0.5
        pos = Vector((math.cos(a) * 0.28, math.sin(a) * 0.28, 0.36 + (m % 2) * 0.08))
        add_swept_tube(bm, [Vector((pos.x * 0.8, pos.y * 0.8, -0.03)), pos], [0.018, 0.012], [0.018, 0.012], m_leaf, segs=6)
        add_ellipsoid(bm, pos, Vector((0.048, 0.048, 0.030)), Euler((0, 0, 0)), m_gold, subdiv=1)
        for p in range(8):
            pa = p * math.tau / 8.0
            add_curved_leaf(bm, pos + Vector((math.cos(pa) * 0.02, math.sin(pa) * 0.02, 0.0)), 0.082, 0.038, 0.018, 0.006, Euler((0.0, -0.22, pa)), m_gold, steps=3, thickness=0.004)

    auto_box_uv_non_card(bm, uv_layer, {m_card}, scale=1.2)
    export_custom_fbx(obj, bm, NODES_OUT, "NODE_WildFlowerPatch.fbx", preserve_existing_uvs=True)
    return obj


def build_aloe_cluster() -> bpy.types.Object:
    obj, bm = make_obj("NODE_AloeCluster")
    m_soil = mat_slot(obj, "Mat_PBR_ForestFloor")
    m_sage = mat_slot(obj, "Mat_PBR_LeafSage")
    m_fresh = mat_slot(obj, "Mat_PBR_LeafFresh")
    m_ginger = mat_slot(obj, "Mat_PBR_ProduceBrown")

    add_craggy_rock(bm, Vector((0, 0, -0.04)), Vector((0.52, 0.48, 0.18)), Euler((0, 0, 0)), 601, m_soil, subdiv=2, flatten_bottom=True)

    # Rosette of 14 fleshy curved aloe blades (outer spreading, inner upright)
    rings = ((8, 0.62, 0.11, -0.58, m_sage), (6, 0.46, 0.09, -0.92, m_fresh))
    for count, length, width, pitch, mat_i in rings:
        for i in range(count):
            yaw = i * math.tau / count + (0.35 if count == 6 else 0.0)
            add_curved_leaf(
                bm,
                Vector((math.cos(yaw) * 0.05, math.sin(yaw) * 0.05, 0.04)),
                length,
                width,
                arch=0.08,
                cup=0.022,
                rot=Euler((0.0, pitch, yaw)),
                mat_idx=mat_i,
                steps=5,
                thickness=0.024,
            )

    # Flanking knotted ginger root rhizome mounds nested on top of the soil base
    for i, pos in enumerate((Vector((0.30, -0.18, 0.07)), Vector((0.38, -0.08, 0.06)), Vector((-0.28, -0.18, 0.07)))):
        add_ellipsoid(bm, pos, Vector((0.11, 0.072, 0.060)), Euler((0.1, 0.2, i * 0.8)), m_ginger, subdiv=2, smooth=True)

    export_custom_fbx(obj, bm, NODES_OUT, "NODE_AloeCluster.fbx")
    return obj


def add_upright_grass_card(
    bm: bmesh.types.BMesh,
    uv_layer,
    origin: Vector,
    yaw: float,
    tilt_out: float,
    width: float,
    height: float,
    arch: float,
    mat_idx: int,
) -> None:
    """Create a curved upright grass frond card where V=0 is pinned at root and V=1 rises to tip."""
    rm = Euler((0.0, 0.0, yaw)).to_matrix()
    verts_grid: list[list[bmesh.types.BMVert]] = []
    uvs_grid: list[list[tuple[float, float]]] = []
    for vi, v in enumerate((0.0, 0.5, 1.0)):
        row_v = []
        row_uv = []
        for ui, u in enumerate((0.0, 0.5, 1.0)):
            lx = (u - 0.5) * width
            # Extends upward along +Z and arches gracefully outward along -Y
            ly = -(v * math.sin(tilt_out) * height + v * v * arch) - abs(u - 0.5) * width * 0.08
            lz = v * math.cos(tilt_out) * height - v * v * arch * 0.25
            row_v.append(bm.verts.new(origin + rm @ Vector((lx, ly, lz))))
            row_uv.append((u, v))
        verts_grid.append(row_v)
        uvs_grid.append(row_uv)

    for r in range(2):
        for c in range(2):
            f = bm.faces.new((
                verts_grid[r][c],
                verts_grid[r][c + 1],
                verts_grid[r + 1][c + 1],
                verts_grid[r + 1][c],
            ))
            f.material_index = mat_idx
            f.smooth = True
            for loop, uv in zip(
                f.loops,
                (uvs_grid[r][c], uvs_grid[r][c + 1], uvs_grid[r + 1][c + 1], uvs_grid[r + 1][c]),
            ):
                loop[uv_layer].uv = uv


def build_dry_grass() -> bpy.types.Object:
    """Real-world tropical dry reed/grass clump (~950 tris), anchored -0.18 m below Z=0 for slopes."""
    obj, bm = make_obj("NODE_DryGrass")
    uv_layer = ensure_card_uvs(bm)
    m_soil = mat_slot(obj, "Mat_PBR_ForestFloor")
    m_straw = mat_slot(obj, "Mat_PBR_DryGrassStraw")
    m_brown = mat_slot(obj, "Mat_PBR_ProduceBrown")
    m_card = mat_slot(obj, "Mat_PBR_DryGrassCard")
    rng = random.Random(613)

    # Dry soil & fibrous root crown mound extending below Z=0 (-0.18 m)
    add_craggy_rock(bm, Vector((0.0, 0.0, -0.05)), Vector((0.46, 0.42, 0.14)), Euler((0.0, 0.0, 0.25)), 614, m_soil, subdiv=2, flatten_bottom=True)
    add_craggy_rock(bm, Vector((0.20, -0.14, -0.06)), Vector((0.24, 0.22, 0.12)), Euler((0.1, -0.05, 0.8)), 615, m_soil, subdiv=1, flatten_bottom=True)
    add_craggy_rock(bm, Vector((-0.18, 0.14, -0.06)), Vector((0.22, 0.20, 0.12)), Euler((-0.1, 0.08, 1.4)), 616, m_soil, subdiv=1, flatten_bottom=True)

    # Outer ring: 12 drooping / weathered dry grass blades
    for i in range(12):
        yaw = (i / 12.0) * math.tau + rng.uniform(-0.18, 0.18)
        rad = rng.uniform(0.14, 0.28)
        length = rng.uniform(0.58, 0.80)
        width = rng.uniform(0.055, 0.082)
        pitch = rng.uniform(-0.82, -0.50)
        mat_i = m_brown if (i % 3 == 0) else m_straw
        add_curved_leaf(
            bm,
            Vector((math.cos(yaw) * rad, math.sin(yaw) * rad, 0.01)),
            length,
            width,
            arch=rng.uniform(0.14, 0.26),
            cup=0.012,
            rot=Euler((rng.uniform(-0.08, 0.08), pitch, yaw)),
            mat_idx=mat_i,
            steps=4,
            thickness=0.008,
        )

    # Mid ring: 12 tall arching golden-straw blades
    for i in range(12):
        yaw = (i / 12.0) * math.tau + 0.26 + rng.uniform(-0.16, 0.16)
        rad = rng.uniform(0.06, 0.18)
        length = rng.uniform(0.82, 1.12)
        width = rng.uniform(0.048, 0.072)
        pitch = rng.uniform(-1.26, -0.96)
        add_curved_leaf(
            bm,
            Vector((math.cos(yaw) * rad, math.sin(yaw) * rad, 0.02)),
            length,
            width,
            arch=rng.uniform(0.16, 0.28),
            cup=0.010,
            rot=Euler((rng.uniform(-0.06, 0.06), pitch, yaw)),
            mat_idx=m_straw,
            steps=5,
            thickness=0.007,
        )

    # Inner core: 8 tall dry reed stalks with slender tapered seed panicles
    for i in range(8):
        yaw = (i / 8.0) * math.tau + rng.uniform(-0.22, 0.22)
        r0 = rng.uniform(0.02, 0.11)
        h = rng.uniform(0.92, 1.28)
        lean = rng.uniform(0.14, 0.34)
        dx, dy = math.cos(yaw), math.sin(yaw)
        p0 = Vector((dx * r0, dy * r0, -0.06))
        p1 = Vector((dx * (r0 + lean * 0.25), dy * (r0 + lean * 0.25), h * 0.45))
        p2 = Vector((dx * (r0 + lean * 0.65), dy * (r0 + lean * 0.65), h * 0.80))
        p3 = Vector((dx * (r0 + lean * 1.15), dy * (r0 + lean * 1.15), h))
        add_swept_tube(bm, [p0, p1, p2, p3], [0.018, 0.014, 0.010, 0.007], [0.018, 0.014, 0.010, 0.007], m_straw, segs=6)
        # Slender feathery nodding reed plume (tapered wheat/pampas spike, no chunky cone)
        plume_mid = p3 + Vector((dx * 0.05, dy * 0.05, 0.07))
        plume_end = p3 + Vector((dx * 0.11, dy * 0.11, 0.12))
        add_swept_tube(bm, [p3, plume_mid, plume_end], [0.011, 0.016, 0.004], [0.010, 0.015, 0.004], m_brown, segs=6)

    # 10 layered upright alpha-cutout dry grass frond cards (roots pinned at V=0, wind sways tips V=1)
    for k in range(10):
        yaw = (k / 10.0) * math.tau + rng.uniform(-0.14, 0.14)
        rad = rng.uniform(0.03, 0.14)
        add_upright_grass_card(
            bm,
            uv_layer,
            Vector((math.cos(yaw) * rad, math.sin(yaw) * rad, 0.01)),
            yaw=yaw + math.pi * 0.5,
            tilt_out=rng.uniform(0.24, 0.58),
            width=rng.uniform(0.74, 0.96),
            height=rng.uniform(0.78, 1.12),
            arch=rng.uniform(0.18, 0.34),
            mat_idx=m_card,
        )

    auto_box_uv_non_card(bm, uv_layer, {m_card}, scale=0.45)
    export_custom_fbx(obj, bm, NODES_OUT, "NODE_DryGrass.fbx", preserve_existing_uvs=True)
    return obj


def main() -> None:
    reset_scene()
    builders = [
        ("PineTree", build_pine_tree),
        ("FlintBoulder", build_flint_boulder),
        ("IronVein", build_iron_vein),
        ("CopperVein", build_copper_vein),
        ("CoalVein", build_coal_vein),
        ("BerryBush", build_berry_bush),
        ("MushroomCluster", build_mushroom_cluster),
        ("WildHerbPatch", build_wild_herb_patch),
        ("WildFlowerPatch", build_wild_flower_patch),
        ("AloeCluster", build_aloe_cluster),
        ("DryGrass", build_dry_grass),
    ]
    objs: list[tuple[str, bpy.types.Object]] = []
    for name, fn in builders:
        o = fn()
        o.data.calc_loop_triangles()
        print(f"[Build5B] {name}: tris={len(o.data.loop_triangles)}, mats={len(o.data.materials)}")
        objs.append((name, o))

    # Scale PineTree down slightly ONLY for preview sheet layout (FBX already exported at 1:1!)
    for name, o in objs:
        s = 0.26 if name == "PineTree" else (0.58 if "Vein" in name or "Boulder" in name else 0.90)
        o.scale = (s, s, s)

    save_and_render_sheet(
        objs,
        blend_filename="PROPS_Batch5B_Nodes.blend",
        sheet_filename="blender_v30_nodes_sheet.png",
        cols=6,
        cell_x=1.80,
        cell_y=1.75,
        res_x=1920,
        res_y=900,
        cam_dist=12.4,
        lens=36.0,
        rot_deg=(16.0, 0.0, -24.0),
    )


if __name__ == "__main__":
    main()
