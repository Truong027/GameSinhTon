#!/usr/bin/env python3
"""Build 50 Culinary Dish FBXs + PROP_Station_CookingPot.fbx for EmberIsle Batch 3C (#214-#263)."""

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
    add_swept_tube,
    finalize_and_export,
    mat_slot,
    reset_scene,
    save_and_render_sheet,
)


def build_skewer(obj: bpy.types.Object, bm: bmesh.types.BMesh, meat_mat: str, glaze_mat: str, chunks: int = 3) -> None:
    m_st = mat_slot(obj, "Mat_PBR_WoodTimber")
    m_m = mat_slot(obj, meat_mat)
    m_g = mat_slot(obj, glaze_mat)
    m_h = mat_slot(obj, "Mat_PBR_LeafFresh")
    add_cylinder(bm, Vector((0, 0, 0)), 0.006, 0.005, 0.30, Euler((0, math.pi * 0.5, 0)), m_st, segs=6)
    for i in range(chunks):
        x = -0.075 + i * (0.15 / max(1, chunks - 1))
        add_ellipsoid(bm, Vector((x, 0, 0.004)), Vector((0.036, 0.028, 0.022)), Euler((0.2 * i, 0, 0.3 * i)), m_m if i % 2 == 0 else m_g, subdiv=1)
        if i < chunks - 1:
            add_ellipsoid(bm, Vector((x + 0.036, 0, 0.004)), Vector((0.014, 0.022, 0.018)), Euler((0, 0, 0)), m_h, subdiv=1)


def build_soup_bowl(obj: bpy.types.Object, bm: bmesh.types.BMesh, broth_mat: str, top_mat: str, bowl_mat: str = "Mat_PBR_WoodTimber", garnish_mat: str = "Mat_PBR_LeafFresh", chopsticks: bool = False) -> None:
    m_b = mat_slot(obj, bowl_mat)
    m_br = mat_slot(obj, broth_mat)
    m_t = mat_slot(obj, top_mat)
    m_g = mat_slot(obj, garnish_mat)
    add_bowl_shell(bm, Vector((0, 0, -0.044)), 0.062, 0.106, 0.076, 0.011, m_b, segs=18)
    add_cylinder(bm, Vector((0, 0, 0.018)), 0.088, 0.088, 0.010, Euler((0, 0, 0)), m_br, segs=16)
    # Floating savory chunks & herbs
    for i in range(4):
        a = i * 1.6
        add_ellipsoid(bm, Vector((math.cos(a) * 0.036, math.sin(a) * 0.034, 0.028)), Vector((0.024, 0.018, 0.014)), Euler((0, 0, a)), m_t, subdiv=1)
    add_ellipsoid(bm, Vector((0, 0, 0.032)), Vector((0.022, 0.014, 0.008)), Euler((0, 0, 0.5)), m_g, subdiv=1)
    if chopsticks:
        m_c = mat_slot(obj, "Mat_PBR_BarkPine")
        add_cylinder(bm, Vector((0.02, -0.04, 0.048)), 0.004, 0.003, 0.22, Euler((0.25, math.pi * 0.44, 0.3)), m_c, segs=6)
        add_cylinder(bm, Vector((0.02, -0.026, 0.052)), 0.004, 0.003, 0.22, Euler((0.22, math.pi * 0.44, 0.36)), m_c, segs=6)
    else:
        m_sp = mat_slot(obj, "Mat_PBR_MetalSilver")
        add_swept_tube(bm, [Vector((-0.02, 0, 0.026)), Vector((0.095, 0.018, 0.072))], [0.006, 0.005], [0.004, 0.003], m_sp, segs=6)


def build_skillet_dish(obj: bpy.types.Object, bm: bmesh.types.BMesh, food_mat: str, sauce_mat: str, garnish_mat: str = "Mat_PBR_ProduceYellow") -> None:
    m_pan = mat_slot(obj, "Mat_PBR_IronForged")
    m_f = mat_slot(obj, food_mat)
    m_s = mat_slot(obj, sauce_mat)
    m_g = mat_slot(obj, garnish_mat)
    add_bowl_shell(bm, Vector((0, 0, -0.030)), 0.094, 0.108, 0.034, 0.009, m_pan, segs=18)
    # Skillet handle
    add_beveled_box(bm, Vector((0.145, 0, -0.006)), Vector((0.095, 0.024, 0.012)), Euler((0, -0.12, 0)), 0.003, m_pan, segs=1)
    add_ellipsoid(bm, Vector((-0.018, 0.008, 0.004)), Vector((0.062, 0.044, 0.020)), Euler((0, 0, 0.25)), m_f, subdiv=2)
    add_ellipsoid(bm, Vector((0.038, -0.028, 0.002)), Vector((0.034, 0.028, 0.016)), Euler((0, 0, -0.3)), m_s, subdiv=1)
    add_ellipsoid(bm, Vector((-0.048, -0.034, 0.004)), Vector((0.022, 0.018, 0.012)), Euler((0, 0, 0.4)), m_g, subdiv=1)


def build_sushi_board(obj: bpy.types.Object, bm: bmesh.types.BMesh, top_mat: str, wrap_mat: str = "Mat_PBR_LeafDeep", count: int = 4) -> None:
    m_w = mat_slot(obj, "Mat_PBR_WoodTimber")
    m_r = mat_slot(obj, "Mat_PBR_PetalWhite")
    m_t = mat_slot(obj, top_mat)
    m_n = mat_slot(obj, wrap_mat)
    add_beveled_box(bm, Vector((0, 0, -0.022)), Vector((0.23, 0.125, 0.018)), Euler((0, 0, 0)), 0.004, m_w, segs=1)
    for sy in (-1.0, 1.0):
        add_beveled_box(bm, Vector((sy * 0.088, 0, -0.036)), Vector((0.020, 0.118, 0.016)), Euler((0, 0, 0)), 0.002, m_w, segs=1)
    for i in range(count):
        ox = -0.072 + i * (0.144 / max(1, count - 1))
        add_cylinder(bm, Vector((ox, 0, 0.004)), 0.022, 0.022, 0.034, Euler((0, 0, 0)), m_n, segs=12)
        add_cylinder(bm, Vector((ox, 0, 0.022)), 0.019, 0.019, 0.008, Euler((0, 0, 0)), m_r, segs=12)
        add_ellipsoid(bm, Vector((ox, 0, 0.028)), Vector((0.016, 0.014, 0.010)), Euler((0, 0, 0)), m_t, subdiv=1)


def build_pie_or_parcel(obj: bpy.types.Object, bm: bmesh.types.BMesh, crust_mat: str, fill_mat: str, pan_mat: str = "Mat_PBR_MetalCopper") -> None:
    m_p = mat_slot(obj, pan_mat)
    m_c = mat_slot(obj, crust_mat)
    m_f = mat_slot(obj, fill_mat)
    add_bowl_shell(bm, Vector((0, 0, -0.032)), 0.082, 0.102, 0.042, 0.009, m_p, segs=16)
    add_ellipsoid(bm, Vector((0, 0, 0.010)), Vector((0.092, 0.092, 0.028)), Euler((0, 0, 0)), m_c, subdiv=2)
    add_beveled_box(bm, Vector((0, 0, 0.032)), Vector((0.095, 0.018, 0.008)), Euler((0, 0, 0.45)), 0.002, m_f, segs=1)
    add_beveled_box(bm, Vector((0, 0, 0.032)), Vector((0.095, 0.018, 0.008)), Euler((0, 0, -0.45)), 0.002, m_f, segs=1)


def build_feast_platter(obj: bpy.types.Object, bm: bmesh.types.BMesh, hero_mat: str, side_mat: str, rim_mat: str = "Mat_PBR_MetalGold") -> None:
    m_pl = mat_slot(obj, rim_mat)
    m_h = mat_slot(obj, hero_mat)
    m_s = mat_slot(obj, side_mat)
    m_g = mat_slot(obj, "Mat_PBR_LeafFresh")
    add_cylinder(bm, Vector((0, 0, -0.024)), 0.118, 0.132, 0.022, Euler((0, 0, 0)), m_pl, segs=20)
    add_ellipsoid(bm, Vector((0, 0, 0.014)), Vector((0.094, 0.056, 0.036)), Euler((0, 0, 0.12)), m_h, subdiv=2)
    for ox, oy in [(-0.072, -0.052), (0.074, -0.048), (-0.068, 0.054), (0.072, 0.052)]:
        add_ellipsoid(bm, Vector((ox, oy, 0.004)), Vector((0.030, 0.024, 0.018)), Euler((0, 0, 0.3)), m_s, subdiv=1)
    add_ellipsoid(bm, Vector((0.0, 0.0, 0.048)), Vector((0.026, 0.018, 0.012)), Euler((0, 0, 0)), m_g, subdiv=1)


def build_station_cooking_pot(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    """Real-scale ~1.35m tall cast-iron cauldron suspended on a lashed 3-pole wooden tripod over stone hearth."""
    m_stone = mat_slot(obj, "Mat_PBR_StoneFlint")
    m_wood = mat_slot(obj, "Mat_PBR_BarkPine")
    m_iron = mat_slot(obj, "Mat_PBR_IronForged")
    m_broth = mat_slot(obj, "Mat_PBR_ProduceOrange")
    m_rope = mat_slot(obj, "Mat_PBR_LeatherFabric")

    # 8 cobblestone hearth ring stones at base
    for i in range(8):
        a = (i / 8.0) * math.tau
        add_ellipsoid(bm, Vector((math.cos(a) * 0.42, math.sin(a) * 0.42, 0.09)), Vector((0.16, 0.13, 0.10)), Euler((0.1, 0.05, a)), m_stone, subdiv=1, smooth=False)

    # Crossed campfire wood logs inside hearth
    for k in range(3):
        a = (k / 3.0) * math.tau
        add_cylinder(bm, Vector((0, 0, 0.10)), 0.055, 0.050, 0.56, Euler((math.pi * 0.5, 0, a)), m_wood, segs=8)

    # 3 lashed wooden tripod poles meeting at apex (0, 0, 1.32)
    apex = Vector((0, 0, 1.30))
    for i in range(3):
        a = (i / 3.0) * math.tau + 0.3
        foot = Vector((math.cos(a) * 0.66, math.sin(a) * 0.66, 0.0))
        add_swept_tube(bm, [foot, apex + Vector((-math.cos(a) * 0.06, -math.sin(a) * 0.06, 0.06))], [0.036, 0.026], [0.036, 0.026], m_wood, segs=8)
    # Rope lashing knot near apex
    add_cylinder(bm, Vector((0, 0, 1.24)), 0.072, 0.072, 0.068, Euler((0, 0, 0)), m_rope, segs=10)
    # Hanging iron chain rod
    add_cylinder(bm, Vector((0, 0, 0.94)), 0.016, 0.016, 0.58, Euler((0, 0, 0)), m_iron, segs=8)
    # Cast-iron cauldron bowl suspended above fire (base z = 0.38)
    add_bowl_shell(bm, Vector((0, 0, 0.36)), 0.24, 0.34, 0.38, 0.028, m_iron, segs=18)
    add_cylinder(bm, Vector((0, 0, 0.66)), 0.295, 0.295, 0.024, Euler((0, 0, 0)), m_broth, segs=16)
    # Bail handle arch
    bail = [Vector((-0.34, 0, 0.72)), Vector((-0.24, 0, 0.90)), Vector((0, 0, 0.96)), Vector((0.24, 0, 0.90)), Vector((0.34, 0, 0.72))]
    add_swept_tube(bm, bail, [0.016] * 5, [0.016] * 5, m_iron, segs=6)


BUILDERS = {
    # Grilled & Skewered (10)
    "CharredSardineSkewer": lambda o, bm: build_skewer(o, bm, "Mat_PBR_FishScale", "Mat_PBR_MeatCooked", 4),
    "MackerelSaltGrill": lambda o, bm: build_skillet_dish(o, bm, "Mat_PBR_FishScale", "Mat_PBR_PetalWhite", "Mat_PBR_ProduceYellow"),
    "SnapperHerbRoast": lambda o, bm: build_skillet_dish(o, bm, "Mat_PBR_ProducePeach", "Mat_PBR_LeafFresh", "Mat_PBR_LeafWheat"),
    "EmberSpicedTunaSteak": lambda o, bm: build_skillet_dish(o, bm, "Mat_PBR_MeatCooked", "Mat_PBR_ProduceOrange", "Mat_PBR_ProduceRed"),
    "GarlicButterLobster": lambda o, bm: build_feast_platter(o, bm, "Mat_PBR_ProduceRed", "Mat_PBR_LeafWheat", "Mat_PBR_MetalSilver"),
    "ChargrilledOctopus": lambda o, bm: build_skewer(o, bm, "Mat_PBR_ProducePurple", "Mat_PBR_MeatCooked", 3),
    "SmokedEelSkewers": lambda o, bm: build_skewer(o, bm, "Mat_PBR_ProduceCopper", "Mat_PBR_MeatCooked", 4),
    "OysterRockefeller": lambda o, bm: build_feast_platter(o, bm, "Mat_PBR_LeafFresh", "Mat_PBR_StoneFlint", "Mat_PBR_MetalSilver"),
    "SpicyMantisGrill": lambda o, bm: build_skewer(o, bm, "Mat_PBR_ProduceOrange", "Mat_PBR_ProduceRed", 3),
    "GrilledSwordfishFillet": lambda o, bm: build_skillet_dish(o, bm, "Mat_PBR_ProduceCream", "Mat_PBR_MeatCooked", "Mat_PBR_ProduceYellow"),
    # Soups, Stews & Hotpots (10)
    "IslandBouillabaisse": lambda o, bm: build_soup_bowl(o, bm, "Mat_PBR_ProduceOrange", "Mat_PBR_ProduceRed", "Mat_PBR_ProduceCream"),
    "KelpDashiMisoSoup": lambda o, bm: build_soup_bowl(o, bm, "Mat_PBR_ProduceCopper", "Mat_PBR_LeafDeep", "Mat_PBR_BarkPine", chopsticks=True),
    "CreamyClamChowder": lambda o, bm: build_soup_bowl(o, bm, "Mat_PBR_ProduceCream", "Mat_PBR_ProducePeach", "Mat_PBR_WoodTimber"),
    "SpicyTomYumPrawn": lambda o, bm: build_soup_bowl(o, bm, "Mat_PBR_ProduceRed", "Mat_PBR_ProduceOrange", "Mat_PBR_ProduceCream"),
    "CoconutCrabCurry": lambda o, bm: build_soup_bowl(o, bm, "Mat_PBR_ProduceYellow", "Mat_PBR_ProduceRed", "Mat_PBR_ProduceBrown"),
    "GrouperGingerBroth": lambda o, bm: build_soup_bowl(o, bm, "Mat_PBR_LeafWheat", "Mat_PBR_ProducePeach", "Mat_PBR_StoneFlint"),
    "AbyssalLanternConsomme": lambda o, bm: build_soup_bowl(o, bm, "Mat_PBR_CrystalConduit", "Mat_PBR_ObsidianGlass", "Mat_PBR_IronForged"),
    "AbaloneGinsengStew": lambda o, bm: build_soup_bowl(o, bm, "Mat_PBR_ProduceCopper", "Mat_PBR_LeafSage", "Mat_PBR_MetalBronze"),
    "CaviarVelvetBisque": lambda o, bm: build_soup_bowl(o, bm, "Mat_PBR_ProducePeach", "Mat_PBR_ProduceYellow", "Mat_PBR_MetalGold"),
    "FishermanHotpot": lambda o, bm: build_soup_bowl(o, bm, "Mat_PBR_ProduceRed", "Mat_PBR_FishScale", "Mat_PBR_IronForged", chopsticks=True),
    # Stir-Fries, Skillets & Glazes (10)
    "BlackPepperKingCrab": lambda o, bm: build_skillet_dish(o, bm, "Mat_PBR_ProduceRed", "Mat_PBR_MeatBurnt", "Mat_PBR_LeafFresh"),
    "ChiliGarlicSquid": lambda o, bm: build_skillet_dish(o, bm, "Mat_PBR_ProduceRed", "Mat_PBR_ObsidianGlass", "Mat_PBR_ProduceCream"),
    "TamarindMahiGlaze": lambda o, bm: build_skillet_dish(o, bm, "Mat_PBR_ProduceCopper", "Mat_PBR_ProduceGreen", "Mat_PBR_ProduceYellow"),
    "HoneyGlazedSalmon": lambda o, bm: build_skillet_dish(o, bm, "Mat_PBR_ProducePeach", "Mat_PBR_PetalGold", "Mat_PBR_LeafFresh"),
    "ButterSearedScallops": lambda o, bm: build_skillet_dish(o, bm, "Mat_PBR_ProduceCream", "Mat_PBR_MetalGold", "Mat_PBR_LeafSage"),
    "OysterSauceKelpStirFry": lambda o, bm: build_skillet_dish(o, bm, "Mat_PBR_LeafDeep", "Mat_PBR_ProduceBrown", "Mat_PBR_ProduceOrange"),
    "CrispyBatteredCod": lambda o, bm: build_skillet_dish(o, bm, "Mat_PBR_LeafWheat", "Mat_PBR_ProduceCream", "Mat_PBR_ProduceYellow"),
    "CitrusPanFlounder": lambda o, bm: build_skillet_dish(o, bm, "Mat_PBR_ProduceCream", "Mat_PBR_ProduceOrange", "Mat_PBR_ProduceGreen"),
    "CuminSearedBarracuda": lambda o, bm: build_skillet_dish(o, bm, "Mat_PBR_MeatCooked", "Mat_PBR_ProduceBrown", "Mat_PBR_LeafFresh"),
    "TurmericCatfishSkillet": lambda o, bm: build_skillet_dish(o, bm, "Mat_PBR_ProduceYellow", "Mat_PBR_LeafFresh", "Mat_PBR_ProduceRed"),
    # Sushi, Salads & Cold Plates (10)
    "LagoonCeviche": lambda o, bm: build_soup_bowl(o, bm, "Mat_PBR_CrystalConduit", "Mat_PBR_ProduceOrange", "Mat_PBR_PetalWhite"),
    "NoriTunaRoll": lambda o, bm: build_sushi_board(o, bm, "Mat_PBR_MeatRaw", "Mat_PBR_LeafDeep", 4),
    "SeaUrchinNigiri": lambda o, bm: build_sushi_board(o, bm, "Mat_PBR_ProduceOrange", "Mat_PBR_PetalWhite", 4),
    "SeaGrapeCitrusSalad": lambda o, bm: build_soup_bowl(o, bm, "Mat_PBR_ProduceGreen", "Mat_PBR_ProduceOrange", "Mat_PBR_WoodTimber"),
    "PickledHerringMullet": lambda o, bm: build_sushi_board(o, bm, "Mat_PBR_FishScale", "Mat_PBR_ProduceCream", 3),
    "CoconutRedDulseWrap": lambda o, bm: build_sushi_board(o, bm, "Mat_PBR_BerryOrganic", "Mat_PBR_PaperParchment", 3),
    "ChilledMusselVinaigrette": lambda o, bm: build_feast_platter(o, bm, "Mat_PBR_ObsidianGlass", "Mat_PBR_ProduceOrange", "Mat_PBR_MetalSilver"),
    "GoldenCaviarCanape": lambda o, bm: build_sushi_board(o, bm, "Mat_PBR_ProduceYellow", "Mat_PBR_PaperParchment", 4),
    "WakameCucumberSalad": lambda o, bm: build_soup_bowl(o, bm, "Mat_PBR_LeafSage", "Mat_PBR_ProduceGreen", "Mat_PBR_BarkPine", chopsticks=True),
    "SmokedParrotfishTartare": lambda o, bm: build_sushi_board(o, bm, "Mat_PBR_PetalPink", "Mat_PBR_LeafSage", 3),
    # Bakes, Banquets & Master Feasts (10)
    "SailorFishPie": lambda o, bm: build_pie_or_parcel(o, bm, "Mat_PBR_LeafWheat", "Mat_PBR_ProduceBrown"),
    "BakedHalibutEnPapillote": lambda o, bm: build_pie_or_parcel(o, bm, "Mat_PBR_PaperParchment", "Mat_PBR_LeafFresh", "Mat_PBR_WoodTimber"),
    "StuffedGiantClamBake": lambda o, bm: build_pie_or_parcel(o, bm, "Mat_PBR_ProduceOrange", "Mat_PBR_ProduceCream", "Mat_PBR_StoneFlint"),
    "SeaCucumberBraise": lambda o, bm: build_soup_bowl(o, bm, "Mat_PBR_BarkPine", "Mat_PBR_ProduceCopper", "Mat_PBR_MetalBronze"),
    "CrimsonOarfishBanquet": lambda o, bm: build_feast_platter(o, bm, "Mat_PBR_ProduceRed", "Mat_PBR_ProduceYellow", "Mat_PBR_MetalGold"),
    "EmberCalderaSeafoodPaella": lambda o, bm: build_skillet_dish(o, bm, "Mat_PBR_ProduceYellow", "Mat_PBR_ProduceRed", "Mat_PBR_ProduceOrange"),
    "CoastalSmokedPlatter": lambda o, bm: build_feast_platter(o, bm, "Mat_PBR_MeatCooked", "Mat_PBR_FishScale", "Mat_PBR_WoodTimber"),
    "ReefKingSurfAndTurf": lambda o, bm: build_feast_platter(o, bm, "Mat_PBR_ProduceRed", "Mat_PBR_MeatCooked", "Mat_PBR_MetalSilver"),
    "RoyalTidepoolRamen": lambda o, bm: build_soup_bowl(o, bm, "Mat_PBR_ProduceCopper", "Mat_PBR_ProduceYellow", "Mat_PBR_ProduceRed", chopsticks=True),
    "SovereignOceanFeast": lambda o, bm: build_feast_platter(o, bm, "Mat_PBR_PetalGold", "Mat_PBR_ProduceRed", "Mat_PBR_MetalGold"),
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
        print(f"[Batch3C] {item_id:26s} | tris={tris:4d} | mats={mats}")
        objs.append((item_id, obj))

    # Hero build station: CookingPot (ground base at z=0)
    pot_mesh = bpy.data.meshes.new("Mesh_PROP_Station_CookingPot")
    pot_obj = bpy.data.objects.new("PROP_Station_CookingPot", pot_mesh)
    bpy.context.collection.objects.link(pot_obj)
    pot_bm = bmesh.new()
    build_station_cooking_pot(pot_obj, pot_bm)
    p_tris, p_mats, p_dims = finalize_and_export(pot_obj, pot_bm, "Station_CookingPot", center_origin=False, ground_base_zero=True)
    print(f"[Batch3C] {'Station_CookingPot':26s} | tris={p_tris:4d} | mats={p_mats} | size=({p_dims[0]:.2f},{p_dims[1]:.2f},{p_dims[2]:.2f})m")
    pot_obj.scale = (0.34, 0.34, 0.34)
    objs.append(("Station_CookingPot", pot_obj))

    save_and_render_sheet(objs, "PROPS_Batch3C_Culinary.blend", "blender_props_batch3c_culinary_sheet.png", cols=10, cell_x=0.38, cell_y=0.34, res_x=2400, res_y=1600, cam_dist=5.4, lens=44.0, rot_deg=(36.0, -8.0, 22.0))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
