#!/usr/bin/env python3
"""Shared Blender 5.3 utilities and realistic multi-submesh PBR material specs for EmberIsle Batch 3 (131 FBXs)."""

from __future__ import annotations

import math
import os
import random
import bpy
import bmesh
from mathutils import Euler, Matrix, Vector


TEX_DIR = r"E:\GameNew\EmberIsle_Unity\Assets\_Project\Art\Textures\PBR"
ART_OUT = r"E:\GameNew\EmberIsle_Unity\Assets\_Project\Art\Meshes\Items"
BLEND_OUT = r"E:\GameNew\ArtSource\Blender"
PREVIEW_DIR = os.environ.get(
    "EMBERISLE_BLENDER_PREVIEW_DIR",
    r"E:\GameNew\.local_scratch\blender_previews",
)

# Exact Unity PbrMatId URP/Lit materials (all have _BumpMap & _MetallicGlossMap in Unity)
MAT_SPECS: dict[str, tuple[str, tuple[float, float, float, float], float, float]] = {
    "Mat_PBR_BarkPine": ("Bark_Pine", (0.58, 0.44, 0.32, 1.0), 0.82, 0.0),
    "Mat_PBR_WoodTimber": ("Wood_Timber", (0.86, 0.70, 0.52, 1.0), 0.72, 0.0),
    "Mat_PBR_StoneFlint": ("Stone_Flint", (0.46, 0.48, 0.52, 1.0), 0.64, 0.02),
    "Mat_PBR_IronForged": ("Iron_Forged", (0.52, 0.55, 0.60, 1.0), 0.34, 0.90),
    "Mat_PBR_IronOre": ("Iron_Ore", (0.62, 0.42, 0.30, 1.0), 0.48, 0.52),
    "Mat_PBR_FoliagePine": ("Foliage_Pine", (0.20, 0.46, 0.22, 1.0), 0.70, 0.0),
    "Mat_PBR_LeatherFabric": ("Leather_Fabric", (0.42, 0.27, 0.17, 1.0), 0.68, 0.0),
    "Mat_PBR_PaperParchment": ("Leather_Fabric", (0.94, 0.88, 0.74, 1.0), 0.78, 0.0),
    "Mat_PBR_MeatRaw": ("Meat_Raw", (0.86, 0.30, 0.28, 1.0), 0.38, 0.0),
    "Mat_PBR_MeatCooked": ("Meat_Cooked", (0.76, 0.42, 0.22, 1.0), 0.48, 0.0),
    "Mat_PBR_MeatBurnt": ("Meat_Burnt", (0.24, 0.22, 0.23, 1.0), 0.74, 0.05),
    "Mat_PBR_BerryOrganic": ("Berry_Organic", (0.82, 0.18, 0.26, 1.0), 0.45, 0.0),
    "Mat_PBR_SoilWet": ("Soil_Wet", (0.36, 0.26, 0.20, 1.0), 0.36, 0.0),
    "Mat_PBR_FishScale": ("Fish_Scale", (0.46, 0.74, 0.86, 1.0), 0.28, 0.32),
    "Mat_PBR_MetalCopper": ("Metal_Copper", (0.90, 0.50, 0.30, 1.0), 0.28, 0.94),
    "Mat_PBR_MetalBronze": ("Metal_Gold", (0.78, 0.56, 0.26, 1.0), 0.30, 0.94),
    "Mat_PBR_MetalSteel": ("Iron_Forged", (0.80, 0.84, 0.90, 1.0), 0.24, 0.96),
    "Mat_PBR_MetalSilver": ("Iron_Forged", (0.90, 0.93, 0.98, 1.0), 0.18, 0.97),
    "Mat_PBR_MetalGold": ("Metal_Gold", (0.98, 0.80, 0.26, 1.0), 0.20, 0.96),
    "Mat_PBR_CrystalGem": ("Crystal_Gem", (0.90, 0.94, 0.98, 1.0), 0.14, 0.15),
    "Mat_PBR_CrystalConduit": ("Crystal_Conduit", (0.22, 0.94, 0.88, 1.0), 0.18, 0.12),
    "Mat_PBR_ObsidianGlass": ("Crystal_Gem", (0.20, 0.14, 0.32, 1.0), 0.14, 0.22),
    "Mat_PBR_ProduceRed": ("Fruit_Skin", (0.86, 0.18, 0.16, 1.0), 0.42, 0.0),
    "Mat_PBR_ProduceOrange": ("Fruit_Skin", (0.94, 0.46, 0.12, 1.0), 0.46, 0.0),
    "Mat_PBR_ProduceYellow": ("Fruit_Skin", (0.96, 0.80, 0.18, 1.0), 0.44, 0.0),
    "Mat_PBR_ProduceGreen": ("Fruit_Skin", (0.44, 0.74, 0.24, 1.0), 0.48, 0.0),
    "Mat_PBR_ProducePurple": ("Fruit_Skin", (0.58, 0.26, 0.68, 1.0), 0.46, 0.0),
    "Mat_PBR_ProduceCream": ("Fruit_Skin", (0.94, 0.90, 0.78, 1.0), 0.56, 0.0),
    "Mat_PBR_ProducePeach": ("Fruit_Skin", (0.96, 0.58, 0.42, 1.0), 0.48, 0.0),
    "Mat_PBR_ProduceBrown": ("Fruit_Skin", (0.58, 0.38, 0.22, 1.0), 0.62, 0.0),
    "Mat_PBR_ProduceCopper": ("Fruit_Skin", (0.78, 0.44, 0.22, 1.0), 0.52, 0.0),
    "Mat_PBR_LeafFresh": ("Plant_Organic", (0.26, 0.60, 0.22, 1.0), 0.60, 0.0),
    "Mat_PBR_LeafDeep": ("Plant_Organic", (0.16, 0.42, 0.18, 1.0), 0.62, 0.0),
    "Mat_PBR_LeafSage": ("Plant_Organic", (0.50, 0.72, 0.60, 1.0), 0.64, 0.0),
    "Mat_PBR_LeafWheat": ("Plant_Organic", (0.88, 0.72, 0.30, 1.0), 0.66, 0.0),
    "Mat_PBR_PetalRed": ("Petal_Floral", (0.88, 0.16, 0.24, 1.0), 0.56, 0.0),
    "Mat_PBR_PetalGold": ("Petal_Floral", (0.98, 0.76, 0.16, 1.0), 0.54, 0.0),
    "Mat_PBR_PetalViolet": ("Petal_Floral", (0.58, 0.36, 0.86, 1.0), 0.56, 0.0),
    "Mat_PBR_PetalWhite": ("Petal_Floral", (0.96, 0.95, 0.90, 1.0), 0.60, 0.0),
    "Mat_PBR_PetalPink": ("Petal_Floral", (0.95, 0.58, 0.72, 1.0), 0.56, 0.0),
}


def reset_scene() -> None:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.scene.unit_settings.scale_length = 1.0


def get_mat(name: str) -> bpy.types.Material:
    existing = bpy.data.materials.get(name)
    if existing is not None:
        return existing
    tex_prefix, tint, rough, metal = MAT_SPECS[name]
    mat = bpy.data.materials.new(name=name)
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Metallic"].default_value = metal
    bsdf.inputs["Roughness"].default_value = rough
    if name == "Mat_PBR_CrystalConduit":
        bsdf.inputs["Emission Color"].default_value = tint
        bsdf.inputs["Emission Strength"].default_value = 1.2
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    alb_path = os.path.join(TEX_DIR, f"{tex_prefix}_Albedo.png")
    if os.path.exists(alb_path):
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(alb_path, check_existing=True)
        tex.image.colorspace_settings.name = "sRGB"
        mix = nt.nodes.new("ShaderNodeMix")
        mix.data_type = "RGBA"
        mix.blend_type = "MULTIPLY"
        mix.inputs["Factor"].default_value = 1.0
        mix.inputs[7].default_value = tint
        nt.links.new(tex.outputs["Color"], mix.inputs[6])
        nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])
    else:
        bsdf.inputs["Base Color"].default_value = tint
    return mat


def mat_slot(obj: bpy.types.Object, mat_name: str) -> int:
    mat = get_mat(mat_name)
    for i, m in enumerate(obj.data.materials):
        if m == mat:
            return i
    obj.data.materials.append(mat)
    return len(obj.data.materials) - 1


def add_ellipsoid(
    bm: bmesh.types.BMesh,
    center: Vector,
    radii: Vector,
    rot: Euler,
    mat_idx: int,
    subdiv: int = 2,
    smooth: bool = True,
) -> None:
    prev = set(bm.faces)
    res = bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)
    rm = rot.to_matrix()
    for v in res["verts"]:
        v.co = center + rm @ Vector((v.co.x * radii.x, v.co.y * radii.y, v.co.z * radii.z))
    for f in bm.faces:
        if f not in prev:
            f.material_index = mat_idx
            f.smooth = smooth


def add_beveled_box(
    bm: bmesh.types.BMesh,
    center: Vector,
    size: Vector,
    rot: Euler,
    bevel: float,
    mat_idx: int,
    segs: int = 1,
    smooth: bool = False,
) -> None:
    prev = set(bm.faces)
    res = bmesh.ops.create_cube(bm, size=1.0)
    verts = res["verts"]
    rm = rot.to_matrix()
    for v in verts:
        v.co = center + rm @ Vector((v.co.x * size.x, v.co.y * size.y, v.co.z * size.z))
    if bevel > 1e-5:
        edges = list({e for v in verts for e in v.link_edges})
        bmesh.ops.bevel(bm, geom=edges, offset=bevel, segments=segs, affect="EDGES")
    for f in bm.faces:
        if f not in prev:
            f.material_index = mat_idx
            f.smooth = smooth


def add_cylinder(
    bm: bmesh.types.BMesh,
    center: Vector,
    r1: float,
    r2: float,
    depth: float,
    rot: Euler,
    mat_idx: int,
    segs: int = 14,
    smooth: bool = True,
    cap_mat: int | None = None,
) -> None:
    prev = set(bm.faces)
    res = bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs, radius1=r1, radius2=r2, depth=depth)
    rm = rot.to_matrix()
    for v in res["verts"]:
        v.co = center + rm @ v.co
    for f in bm.faces:
        if f not in prev:
            is_cap = len(f.verts) > 4
            f.material_index = cap_mat if (is_cap and cap_mat is not None) else mat_idx
            f.smooth = smooth and not is_cap


def add_swept_tube(
    bm: bmesh.types.BMesh,
    pts: list[Vector],
    rxs: list[float],
    rzs: list[float],
    mat_idx: int,
    segs: int = 8,
    smooth: bool = True,
    cap_ends: bool = True,
) -> None:
    rings = []
    n = len(pts)
    for i, p in enumerate(pts):
        tang = (pts[min(n - 1, i + 1)] - pts[max(0, i - 1)]).normalized()
        if tang.length < 1e-6:
            tang = Vector((1.0, 0.0, 0.0))
        ref = Vector((0.0, 0.0, 1.0)) if abs(tang.z) < 0.85 else Vector((0.0, 1.0, 0.0))
        side = tang.cross(ref).normalized()
        up = side.cross(tang).normalized()
        ring = []
        for s in range(segs):
            a = (s / segs) * math.tau
            ring.append(bm.verts.new(p + side * (math.cos(a) * rxs[i]) + up * (math.sin(a) * rzs[i])))
        rings.append(ring)
    for i in range(n - 1):
        for s in range(segs):
            sn = (s + 1) % segs
            f = bm.faces.new((rings[i][s], rings[i][sn], rings[i + 1][sn], rings[i + 1][s]))
            f.material_index = mat_idx
            f.smooth = smooth
    if cap_ends and len(rings) >= 2:
        f0 = bm.faces.new(list(reversed(rings[0])))
        f0.material_index = mat_idx
        f0.smooth = False
        f1 = bm.faces.new(rings[-1])
        f1.material_index = mat_idx
        f1.smooth = False


def add_bowl_shell(
    bm: bmesh.types.BMesh,
    center: Vector,
    r_bot: float,
    r_top: float,
    height: float,
    wall: float,
    mat_idx: int,
    segs: int = 16,
    rim_mat: int | None = None,
) -> None:
    """Create a hollow open-topped beveled bowl/skillet/pot with thick walls."""
    rings = []
    profile = [
        (0.0, 0.0),
        (r_bot, 0.0),
        (r_bot * 1.12, height * 0.25),
        (r_top, height),
        (r_top - wall, height),
        (r_bot - wall * 0.7, wall * 1.1),
        (0.0, wall * 1.1),
    ]
    for ri, (rad, zz) in enumerate(profile):
        if rad <= 1e-4:
            rings.append([bm.verts.new(center + Vector((0.0, 0.0, zz)))])
        else:
            ring = []
            for s in range(segs):
                a = (s / segs) * math.tau
                ring.append(bm.verts.new(center + Vector((math.cos(a) * rad, math.sin(a) * rad, zz))))
            rings.append(ring)

    for ri in range(len(rings) - 1):
        r0 = rings[ri]
        r1 = rings[ri + 1]
        fm = rim_mat if (ri == 3 and rim_mat is not None) else mat_idx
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


def add_fin_blade(
    bm: bmesh.types.BMesh,
    root_a: Vector,
    root_b: Vector,
    tip_a: Vector,
    tip_b: Vector,
    thickness: float,
    mat_idx: int,
) -> None:
    normal = (root_b - root_a).cross(tip_a - root_a)
    if normal.length < 1e-6:
        normal = Vector((0.0, 1.0, 0.0))
    else:
        normal.normalize()
    off = normal * (thickness * 0.5)
    va = [bm.verts.new(p + off) for p in (root_a, root_b, tip_b, tip_a)]
    vb = [bm.verts.new(p - off) for p in (root_a, root_b, tip_b, tip_a)]
    for face_verts in (
        va,
        list(reversed(vb)),
        (va[0], va[1], vb[1], vb[0]),
        (va[1], va[2], vb[2], vb[1]),
        (va[2], va[3], vb[3], vb[2]),
        (va[3], va[0], vb[0], vb[3]),
    ):
        f = bm.faces.new(face_verts)
        f.material_index = mat_idx
        f.smooth = False


def finalize_and_export(obj: bpy.types.Object, bm: bmesh.types.BMesh, item_id: str, center_origin: bool = True, ground_base_zero: bool = False) -> tuple[int, int, tuple[float, float, float]]:
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.normal_update()

    xs = [v.co.x for v in bm.verts]
    ys = [v.co.y for v in bm.verts]
    zs = [v.co.z for v in bm.verts]
    cx = (min(xs) + max(xs)) * 0.5
    cy = (min(ys) + max(ys)) * 0.5
    cz = min(zs) if ground_base_zero else (min(zs) + max(zs)) * 0.5
    if center_origin or ground_base_zero:
        bmesh.ops.translate(bm, verts=bm.verts, vec=(-cx, -cy, -cz))
    dims = (max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs))

    bm.to_mesh(obj.data)
    bm.free()

    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj

    if not obj.data.uv_layers:
        obj.data.uv_layers.new(name="UVMap")
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(60.0), island_margin=0.02, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode="OBJECT")

    obj.data.calc_loop_triangles()
    tris = len(obj.data.loop_triangles)
    mats = len(obj.data.materials)

    os.makedirs(ART_OUT, exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(ART_OUT, f"PROP_{item_id}.fbx"),
        use_selection=True,
        object_types={"MESH"},
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        mesh_smooth_type="FACE",
    )
    return tris, mats, dims


def save_and_render_sheet(
    objs: list[tuple[str, bpy.types.Object]],
    blend_filename: str,
    sheet_filename: str,
    cols: int,
    cell_x: float,
    cell_y: float,
    res_x: int,
    res_y: int,
    cam_dist: float,
    lens: float = 42.0,
    rot_deg: tuple[float, float, float] = (26.0, -8.0, 22.0),
) -> None:
    rows = math.ceil(len(objs) / cols)
    rx, ry, rz = (math.radians(v) for v in rot_deg)
    for idx, (_, obj) in enumerate(objs):
        r = idx // cols
        c = idx % cols
        obj.location = ((c - (cols - 1) * 0.5) * cell_x, 0.0, ((rows - 1) * 0.5 - r) * cell_y)
        obj.rotation_euler = Euler((rx, ry, rz))

    os.makedirs(BLEND_OUT, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_OUT, blend_filename))

    os.makedirs(PREVIEW_DIR, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = res_x
    scene.render.resolution_y = res_y
    scene.render.image_settings.file_format = "PNG"

    world = bpy.data.worlds.new("Batch3World")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.11, 0.14, 0.19, 1.0)
        bg.inputs["Strength"].default_value = 0.90

    def add_light(name: str, loc: tuple[float, float, float], energy: float, size: float, color: tuple[float, float, float]) -> None:
        ld = bpy.data.lights.new(name, type="AREA")
        ld.energy = energy
        ld.size = size
        ld.color = color
        lo = bpy.data.objects.new(name, ld)
        bpy.context.collection.objects.link(lo)
        lo.location = loc
        lo.rotation_euler = (Vector((0, 0, 0)) - lo.location).to_track_quat("-Z", "Y").to_euler()

    add_light("Key", (-2.6, -cam_dist * 0.95, 3.2), 980.0, 4.0, (1.0, 0.96, 0.90))
    add_light("Fill", (3.2, -cam_dist * 0.85, 1.4), 420.0, 4.5, (0.78, 0.88, 1.0))
    add_light("Rim", (0.0, 3.2, 3.0), 560.0, 4.6, (0.80, 0.92, 1.0))

    cam_data = bpy.data.cameras.new("SheetCam")
    cam_data.lens = lens
    cam = bpy.data.objects.new("SheetCam", cam_data)
    bpy.context.collection.objects.link(cam)
    cam.location = (0.0, -cam_dist, 0.42)
    cam.rotation_euler = (Vector((0.0, 0.0, 0.0)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam

    out_path = os.path.join(PREVIEW_DIR, sheet_filename)
    scene.render.filepath = out_path
    bpy.ops.render.render(write_still=True)
    print(f"[Batch3Sheet] Saved {blend_filename} and rendered {out_path} ({len(objs)} props).")
