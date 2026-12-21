#!/usr/bin/env python3
"""Build 30 sculpted realistic Spice & Culinary Ingredient FBX props for EmberIsle Batch 3B (#184-#213)."""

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
    add_cylinder,
    add_ellipsoid,
    add_gathered_pouch,
    add_swept_tube,
    finalize_and_export,
    mat_slot,
    reset_scene,
    save_and_render_sheet,
)


def build_spice_bowl(obj: bpy.types.Object, bm: bmesh.types.BMesh, powder_mat: str, bowl_mat: str = "Mat_PBR_WoodTimber", spoon: bool = True) -> None:
    m_b = mat_slot(obj, bowl_mat)
    m_p = mat_slot(obj, powder_mat)
    add_bowl_shell(bm, Vector((0, 0, -0.042)), 0.048, 0.078, 0.056, 0.010, m_b, segs=16)
    add_ellipsoid(bm, Vector((0, 0, 0.012)), Vector((0.066, 0.066, 0.030)), Euler((0, 0, 0)), m_p, subdiv=2)
    if spoon:
        m_s = mat_slot(obj, "Mat_PBR_BarkPine")
        add_swept_tube(bm, [Vector((-0.01, -0.01, 0.022)), Vector((0.072, 0.022, 0.068))], [0.006, 0.005], [0.004, 0.003], m_s, segs=6)
        add_ellipsoid(bm, Vector((-0.014, -0.012, 0.022)), Vector((0.018, 0.013, 0.007)), Euler((0.2, 0.3, 0.2)), m_s, subdiv=1)


def build_bottle(obj: bpy.types.Object, bm: bmesh.types.BMesh, liquid_mat: str, neck_tall: bool = True) -> None:
    m_g = mat_slot(obj, "Mat_PBR_CrystalGem")
    m_l = mat_slot(obj, liquid_mat)
    m_c = mat_slot(obj, "Mat_PBR_BarkPine")
    # Rich colored opaque glazed/filled bottle body (clearly distinguishable on opaque URP/Lit!)
    add_cylinder(bm, Vector((0, 0, -0.028)), 0.050, 0.047, 0.114, Euler((0, 0, 0)), m_l, segs=14)
    # Glossy glass shoulder collar & neck + wax-sealed cork
    h_neck = 0.054 if neck_tall else 0.032
    add_cylinder(bm, Vector((0, 0, 0.044)), 0.048, 0.021, 0.034, Euler((0, 0, 0)), m_l, segs=14)
    add_cylinder(bm, Vector((0, 0, 0.044 + h_neck * 0.5 + 0.01)), 0.019, 0.020, h_neck, Euler((0, 0, 0)), m_g, segs=12)
    add_cylinder(bm, Vector((0, 0, 0.044 + h_neck + 0.008)), 0.024, 0.024, 0.010, Euler((0, 0, 0)), m_l, segs=12)
    add_cylinder(bm, Vector((0, 0, 0.044 + h_neck + 0.020)), 0.016, 0.019, 0.026, Euler((0, 0, 0)), m_c, segs=10)
    # Parchment label wrap
    m_lbl = mat_slot(obj, "Mat_PBR_PaperParchment")
    add_cylinder(bm, Vector((0, 0, -0.026)), 0.0518, 0.0508, 0.042, Euler((0, 0, 0)), m_lbl, segs=14)


def build_crock_pot(obj: bpy.types.Object, bm: bmesh.types.BMesh, body_mat: str, fill_mat: str, ladle: bool = True) -> None:
    m_b = mat_slot(obj, body_mat)
    m_f = mat_slot(obj, fill_mat)
    m_r = mat_slot(obj, "Mat_PBR_WoodTimber")
    add_bowl_shell(bm, Vector((0, 0, -0.056)), 0.058, 0.088, 0.098, 0.012, m_b, segs=16, rim_mat=m_r)
    add_cylinder(bm, Vector((0, 0, 0.024)), 0.072, 0.072, 0.012, Euler((0, 0, 0)), m_f, segs=14)
    # Twin side handles
    for sy in (-1.0, 1.0):
        add_beveled_box(bm, Vector((0, sy * 0.092, 0.014)), Vector((0.036, 0.022, 0.014)), Euler((0, 0, 0)), 0.003, m_r, segs=1)
    if ladle:
        add_swept_tube(bm, [Vector((0.0, 0.0, 0.026)), Vector((0.068, 0.0, 0.118))], [0.006, 0.005], [0.005, 0.004], m_r, segs=6)


def build_cinnamon_bark(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_b = mat_slot(obj, "Mat_PBR_ProduceCopper")
    m_t = mat_slot(obj, "Mat_PBR_LeatherFabric")
    for ox, oz, rz in [(-0.024, 0.0, 0.12), (0.024, 0.006, -0.08), (0.0, 0.032, 0.04)]:
        add_cylinder(bm, Vector((ox, 0, oz)), 0.018, 0.016, 0.185, Euler((math.pi * 0.5, 0, rz)), m_b, segs=10)
    add_cylinder(bm, Vector((0, 0, 0.010)), 0.048, 0.048, 0.018, Euler((math.pi * 0.5, 0, 0)), m_t, segs=12)


def build_star_anise(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_pod = mat_slot(obj, "Mat_PBR_BarkPine")
    m_seed = mat_slot(obj, "Mat_PBR_ProduceCopper")
    for k in range(8):
        a = (k / 8.0) * math.tau
        add_ellipsoid(bm, Vector((math.cos(a) * 0.046, math.sin(a) * 0.046, 0.0)), Vector((0.034, 0.015, 0.014)), Euler((0, 0, a)), m_pod, subdiv=1)
        add_ellipsoid(bm, Vector((math.cos(a) * 0.032, math.sin(a) * 0.032, 0.010)), Vector((0.011, 0.008, 0.008)), Euler((0, 0, a)), m_seed, subdiv=1)
    add_ellipsoid(bm, Vector((0, 0, 0.0)), Vector((0.022, 0.022, 0.016)), Euler((0, 0, 0)), m_pod, subdiv=1)


def build_dough_ball(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    m_board = mat_slot(obj, "Mat_PBR_WoodTimber")
    m_d = mat_slot(obj, "Mat_PBR_ProduceCream")
    m_pin = mat_slot(obj, "Mat_PBR_BarkPine")
    add_beveled_box(bm, Vector((0, 0, -0.028)), Vector((0.20, 0.145, 0.016)), Euler((0, 0, 0.05)), 0.004, m_board, segs=1)
    add_ellipsoid(bm, Vector((-0.022, 0.0, 0.006)), Vector((0.068, 0.056, 0.036)), Euler((0, 0, 0.2)), m_d, subdiv=2)
    add_cylinder(bm, Vector((0.062, 0.0, 0.0)), 0.014, 0.014, 0.175, Euler((math.pi * 0.5, 0, 0.12)), m_pin, segs=10)


def build_herb_packet(obj: bpy.types.Object, bm: bmesh.types.BMesh, herb_mat: str) -> None:
    m_p = mat_slot(obj, "Mat_PBR_PaperParchment")
    m_t = mat_slot(obj, "Mat_PBR_LeatherFabric")
    m_h = mat_slot(obj, herb_mat)
    m_seal = mat_slot(obj, "Mat_PBR_ProduceRed")
    add_gathered_pouch(
        bm,
        center=Vector((0.0, 0.0, -0.08)),
        radius=0.068,
        height=0.165,
        mat_pouch=m_p,
        mat_tie=m_t,
        mat_label=m_h,
        mat_contents=m_h,
        seed_count=4,
        seal_mat=m_seal,
        seed_r=0.011,
    )


BUILDERS = {
    # 1. Dry Spices (10)
    "RefinedSeaSalt": lambda o, bm: build_spice_bowl(o, bm, "Mat_PBR_PetalWhite"),
    "IslandBlackPepper": lambda o, bm: build_spice_bowl(o, bm, "Mat_PBR_MeatBurnt"),
    "SmokedPaprika": lambda o, bm: build_spice_bowl(o, bm, "Mat_PBR_ProduceRed"),
    "CrushedChiliFlakes": lambda o, bm: build_spice_bowl(o, bm, "Mat_PBR_BerryOrganic"),
    "TurmericPowder": lambda o, bm: build_spice_bowl(o, bm, "Mat_PBR_ProduceYellow"),
    "CinnamonBark": build_cinnamon_bark,
    "StarAnise": build_star_anise,
    "CuminSeed": lambda o, bm: build_herb_packet(o, bm, "Mat_PBR_ProduceBrown"),
    "DriedHerbMix": lambda o, bm: build_herb_packet(o, bm, "Mat_PBR_LeafSage"),
    "RoastedGarlicPowder": lambda o, bm: build_spice_bowl(o, bm, "Mat_PBR_ProduceCream"),
    # 2. Oils, Sauces & Condiments (10)
    "SunflowerCookingOil": lambda o, bm: build_bottle(o, bm, "Mat_PBR_ProduceYellow", neck_tall=True),
    "CoconutCream": lambda o, bm: build_crock_pot(o, bm, "Mat_PBR_ProduceBrown", "Mat_PBR_PetalWhite", ladle=True),
    "FishSauce": lambda o, bm: build_bottle(o, bm, "Mat_PBR_ProduceCopper", neck_tall=True),
    "FermentedSoySauce": lambda o, bm: build_bottle(o, bm, "Mat_PBR_BarkPine", neck_tall=False),
    "OysterGlaze": lambda o, bm: build_bottle(o, bm, "Mat_PBR_ObsidianGlass", neck_tall=False),
    "CitrusVinegar": lambda o, bm: build_bottle(o, bm, "Mat_PBR_ProduceOrange", neck_tall=True),
    "HoneyGlaze": lambda o, bm: build_crock_pot(o, bm, "Mat_PBR_MetalBronze", "Mat_PBR_PetalGold", ladle=True),
    "SpicyChiliOil": lambda o, bm: build_bottle(o, bm, "Mat_PBR_ProduceRed", neck_tall=True),
    "HerbButter": lambda o, bm: build_spice_bowl(o, bm, "Mat_PBR_LeafWheat", "Mat_PBR_ProduceCream", spoon=False),
    "TamarindPaste": lambda o, bm: build_crock_pot(o, bm, "Mat_PBR_StoneFlint", "Mat_PBR_ProduceBrown", ladle=True),
    # 3. Stocks, Broths & Bases (10)
    "DashiKelpBroth": lambda o, bm: build_crock_pot(o, bm, "Mat_PBR_LeafDeep", "Mat_PBR_LeafSage", ladle=True),
    "RichFishStock": lambda o, bm: build_crock_pot(o, bm, "Mat_PBR_StoneFlint", "Mat_PBR_ProducePeach", ladle=True),
    "ShellfishBisqueBase": lambda o, bm: build_crock_pot(o, bm, "Mat_PBR_ProduceCopper", "Mat_PBR_ProduceOrange", ladle=True),
    "BoneBroth": lambda o, bm: build_crock_pot(o, bm, "Mat_PBR_IronForged", "Mat_PBR_LeafWheat", ladle=True),
    "FermentedMiso": lambda o, bm: build_spice_bowl(o, bm, "Mat_PBR_ProduceCopper", "Mat_PBR_BarkPine", spoon=True),
    "SeasonedBatter": lambda o, bm: build_spice_bowl(o, bm, "Mat_PBR_ProduceCream", "Mat_PBR_StoneFlint", spoon=True),
    "FlatbreadDough": build_dough_ball,
    "PicklingBrine": lambda o, bm: build_bottle(o, bm, "Mat_PBR_CrystalConduit", neck_tall=False),
    "SmokedSeaweedFlakes": lambda o, bm: build_herb_packet(o, bm, "Mat_PBR_LeafDeep"),
    "EmberSpiceRub": lambda o, bm: build_spice_bowl(o, bm, "Mat_PBR_ProduceOrange", "Mat_PBR_IronForged", spoon=True),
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
        print(f"[Batch3B] {item_id:22s} | tris={tris:4d} | mats={mats}")
        objs.append((item_id, obj))

    save_and_render_sheet(objs, "PROPS_Batch3B_Spices.blend", "blender_props_batch3b_spices_sheet.png", cols=6, cell_x=0.38, cell_y=0.32, res_x=1920, res_y=1280, cam_dist=3.9, lens=44.0, rot_deg=(28.0, -8.0, 22.0))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
