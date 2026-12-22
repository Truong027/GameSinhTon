#!/usr/bin/env python3
"""Build 26 realistic Lô 1 tools, weapons, bows, arrows & survival gear in Blender 5.3.

Pivot & Grip Convention (Blender Z-up -> Unity Y-up via axis_forward='-Z', axis_up='Y', bake_space_transform=True):
  - Origin (0,0,0): exact center of right-hand palm grip (matches ViewmodelHandSocket)
  - Blender +Z -> Unity +Y (haft/shaft upward)
  - Blender -Y -> Unity +Z (blade/axe/pick/bow belly/rod curve forward)
  - Handle diameter around origin: ~0.030-0.036m for realistic 5-finger grip without clipping.
"""

from __future__ import annotations

import math
import os
import bpy
import bmesh
from mathutils import Euler, Matrix, Quaternion, Vector


TEX_DIR = r"E:\GameNew\EmberIsle_Unity\Assets\_Project\Art\Textures\PBR"
ART_OUT = r"E:\GameNew\EmberIsle_Unity\Assets\_Project\Art\Meshes\Items"
BLEND_OUT = r"E:\GameNew\ArtSource\Blender"
PREVIEW_DIR = os.environ.get(
    "EMBERISLE_BLENDER_PREVIEW_DIR",
    r"E:\GameNew\.local_scratch\blender_previews",
)


MAT_SPECS = {
    "Mat_PBR_WoodTimber": ("Wood_Timber", (0.88, 0.72, 0.56, 1.0), 0.72, 0.0),
    "Mat_PBR_BarkPine": ("Bark_Pine", (0.62, 0.48, 0.36, 1.0), 0.82, 0.0),
    "Mat_PBR_LeatherFabric": ("Leather_Fabric", (0.34, 0.22, 0.14, 1.0), 0.68, 0.0),
    "Mat_PBR_StoneFlint": ("Stone_Flint", (0.42, 0.44, 0.48, 1.0), 0.64, 0.0),
    "Mat_PBR_IronForged": ("Iron_Forged", (0.62, 0.65, 0.70, 1.0), 0.34, 0.92),
    "Mat_PBR_MetalCopper": ("Metal_Copper", (0.88, 0.50, 0.30, 1.0), 0.30, 0.95),
    "Mat_PBR_MetalBronze": ("Metal_Gold", (0.76, 0.56, 0.28, 1.0), 0.32, 0.94),
    "Mat_PBR_MetalSteel": ("Iron_Forged", (0.78, 0.82, 0.88, 1.0), 0.24, 0.96),
    "Mat_PBR_MetalGold": ("Metal_Gold", (0.98, 0.80, 0.28, 1.0), 0.22, 0.96),
    "Mat_PBR_ObsidianGlass": ("Crystal_Gem", (0.14, 0.09, 0.22, 1.0), 0.16, 0.15),
    "Mat_PBR_CrystalConduit": ("Crystal_Conduit", (0.18, 0.92, 0.86, 1.0), 0.18, 0.10),
    "Mat_PBR_EmberGlow": ("Stone_Flint", (1.0, 0.44, 0.10, 1.0), 0.65, 0.0),
    "Mat_PBR_PaperParchment": ("Leather_Fabric", (0.90, 0.84, 0.72, 1.0), 0.78, 0.0),
    "Mat_PBR_BerryOrganic": ("Berry_Organic", (0.80, 0.18, 0.24, 1.0), 0.48, 0.0),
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
    if name in ("Mat_PBR_EmberGlow", "Mat_PBR_CrystalConduit"):
        bsdf.inputs["Emission Color"].default_value = tint
        bsdf.inputs["Emission Strength"].default_value = 1.8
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


def add_swept_profile(
    bm: bmesh.types.BMesh,
    pts: list[Vector],
    radii_x: list[float],
    radii_y: list[float],
    mat_idx: int,
    segs: int = 14,
    cap_ends: bool = True,
) -> None:
    rings = []
    n = len(pts)
    for i, p in enumerate(pts):
        tang = (pts[min(n - 1, i + 1)] - pts[max(0, i - 1)]).normalized()
        ref = Vector((1.0, 0.0, 0.0)) if abs(tang.x) < 0.85 else Vector((0.0, 1.0, 0.0))
        side = tang.cross(ref).normalized()
        binorm = side.cross(tang).normalized()
        rx = radii_x[i]
        ry = radii_y[i]
        ring = []
        for s in range(segs):
            a = (s / segs) * math.tau
            ring.append(bm.verts.new(p + side * (math.cos(a) * rx) + binorm * (math.sin(a) * ry)))
        rings.append(ring)

    for i in range(n - 1):
        for s in range(segs):
            sn = (s + 1) % segs
            f = bm.faces.new((rings[i][s], rings[i][sn], rings[i + 1][sn], rings[i + 1][s]))
            f.smooth = True
            f.material_index = mat_idx

    if cap_ends and len(rings) >= 2:
        f0 = bm.faces.new(list(reversed(rings[0])))
        f0.material_index = mat_idx
        f0.smooth = True
        f1 = bm.faces.new(rings[-1])
        f1.material_index = mat_idx
        f1.smooth = True


def add_helical_wrap(bm: bmesh.types.BMesh, z_start: float, z_end: float, radius: float, turns: float, mat_idx: int, center_xy=(0.0, 0.0)) -> None:
    steps = int(turns * 16)
    pts = []
    rxs = []
    rys = []
    for i in range(steps + 1):
        t = i / steps
        ang = t * turns * math.tau
        z = z_start + (z_end - z_start) * t
        pts.append(Vector((center_xy[0] + math.cos(ang) * radius, center_xy[1] + math.sin(ang) * radius, z)))
        rxs.append(0.0022)
        rys.append(0.0032)
    add_swept_profile(bm, pts, rxs, rys, mat_idx, segs=6, cap_ends=True)


def add_beveled_box(bm: bmesh.types.BMesh, center: Vector, size: Vector, rot: Euler, bevel: float, mat_idx: int, segs: int = 2) -> None:
    prev = set(bm.faces)
    res = bmesh.ops.create_cube(bm, size=1.0)
    rm = rot.to_matrix()
    for v in res["verts"]:
        v.co = center + rm @ Vector((v.co.x * size.x, v.co.y * size.y, v.co.z * size.z))
    if bevel > 1e-5:
        edges = list({e for v in res["verts"] for e in v.link_edges})
        bmesh.ops.bevel(bm, geom=edges, offset=bevel, segments=segs, affect="EDGES")
    for f in bm.faces:
        if f not in prev:
            f.material_index = mat_idx
            f.smooth = True


def add_lofted_sections(bm: bmesh.types.BMesh, sections: list[list[Vector]], mat_idx: int, cap_ends: bool = True) -> None:
    """Connect ordered cross-section vertex rings (equal count) into a sharp beveled blade/head."""
    rings = [[bm.verts.new(p) for p in sec] for sec in sections]
    m = len(sections[0])
    for i in range(len(rings) - 1):
        for s in range(m):
            sn = (s + 1) % m
            f = bm.faces.new((rings[i][s], rings[i][sn], rings[i + 1][sn], rings[i + 1][s]))
            f.material_index = mat_idx
            f.smooth = False  # Crisp faceted bevel planes on blades & flint!
    if cap_ends:
        f0 = bm.faces.new(list(reversed(rings[0])))
        f0.material_index = mat_idx
        f1 = bm.faces.new(rings[-1])
        f1.material_index = mat_idx


def add_ergo_haft(bm: bmesh.types.BMesh, z_bot: float, z_top: float, wood_idx: int, leather_idx: int,
                  base_r: float = 0.0155, sway_y: float = 0.018, has_grip: bool = True) -> Vector:
    """Build realistic S-curved hardwood haft centered strictly at origin grip zone (0,0,0)."""
    pts = [
        Vector((0.0, 0.014, z_bot)),
        Vector((0.0, 0.004, z_bot + 0.05)),
        Vector((0.0, 0.0, 0.0)),
        Vector((0.0, -sway_y * 0.45, z_top * 0.50)),
        Vector((0.0, sway_y * 0.30, z_top - 0.04)),
        Vector((0.0, sway_y * 0.16, z_top)),
    ]
    rxs = [base_r * 1.24, base_r * 0.96, base_r, base_r * 0.95, base_r * 1.12, base_r * 1.18]
    rys = [r * 1.12 for r in rxs]
    add_swept_profile(bm, pts, rxs, rys, wood_idx, segs=14)
    if has_grip:
        add_helical_wrap(bm, -0.070, 0.065, base_r * 1.07, 5.5, leather_idx)
    return pts[-1]


def finalize_and_export(obj: bpy.types.Object, bm: bmesh.types.BMesh, item_id: str) -> None:
    # Measure handle grip cross-section diameter around Z=0 before export
    grip_radii = [
        math.hypot(v.co.x, v.co.y)
        for v in bm.verts
        if -0.045 <= v.co.z <= 0.045 and math.hypot(v.co.x, v.co.y) < 0.045
    ]
    grip_diam = (2.0 * (sum(grip_radii) / len(grip_radii))) if grip_radii else 0.0

    # Rotate 180 deg around Z so Blender -Y blades/bow-belly export to Unity +Z forward (with bakeAxisConversion=True)
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0.0, 0.0, 0.0), matrix=Matrix.Rotation(math.pi, 3, "Z"))
    # Enforce 100% outward-facing normals across all lofted blades, wedges, spades & ferrules
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.normal_update()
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
    z_min = min((v.co.z for v in obj.data.vertices), default=0.0)
    z_max = max((v.co.z for v in obj.data.vertices), default=0.0)
    print(f"[PropsBuild] {item_id:14s}: tris={len(obj.data.loop_triangles):4d}  gripD={grip_diam:.3f}m  Z=[{z_min:+.3f},{z_max:+.3f}]")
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


def build_axe(obj: bpy.types.Object, bm: bmesh.types.BMesh, tier: str) -> None:
    wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    leather = mat_slot(obj, "Mat_PBR_LeatherFabric")
    head_mat = mat_slot(obj, {
        "stone": "Mat_PBR_StoneFlint",
        "copper": "Mat_PBR_MetalCopper",
        "iron": "Mat_PBR_IronForged",
        "steel": "Mat_PBR_MetalSteel",
    }[tier])

    top = add_ergo_haft(bm, -0.18, 0.42, wood, leather, base_r=0.0155, sway_y=0.018)
    head_z = top.z - 0.055
    head_y = top.y

    if tier == "stone":
        # Knapped flint wedge + crossed rawhide lashing
        add_beveled_box(bm, Vector((0, head_y, head_z)), Vector((0.038, 0.044, 0.072)), Euler((0, 0, 0)), 0.006, leather)
        secs = [
            [Vector((-0.020, head_y + 0.03, head_z - 0.030)), Vector((0.020, head_y + 0.03, head_z - 0.030)),
             Vector((0.020, head_y + 0.03, head_z + 0.030)), Vector((-0.020, head_y + 0.03, head_z + 0.030))],
            [Vector((-0.014, head_y - 0.05, head_z - 0.045)), Vector((0.014, head_y - 0.05, head_z - 0.045)),
             Vector((0.014, head_y - 0.05, head_z + 0.042)), Vector((-0.014, head_y - 0.05, head_z + 0.042))],
            [Vector((-0.0015, head_y - 0.145, head_z - 0.062)), Vector((0.0015, head_y - 0.145, head_z - 0.062)),
             Vector((0.0015, head_y - 0.145, head_z + 0.056)), Vector((-0.0015, head_y - 0.145, head_z + 0.056))],
        ]
        add_lofted_sections(bm, secs, head_mat)
    else:
        # Forged socket eye + flared / bearded metal axe bit
        add_beveled_box(bm, Vector((0, head_y + 0.012, head_z)), Vector((0.042, 0.056, 0.068)), Euler((0, 0, 0)), 0.005, head_mat)
        beard_drop = 0.088 if tier in ("iron", "steel") else 0.062
        top_flare = 0.068 if tier == "steel" else 0.052
        reach = -0.175 if tier == "steel" else (-0.160 if tier == "iron" else -0.145)
        secs = [
            [Vector((-0.018, head_y - 0.012, head_z - 0.030)), Vector((0.018, head_y - 0.012, head_z - 0.030)),
             Vector((0.018, head_y - 0.012, head_z + 0.030)), Vector((-0.018, head_y - 0.012, head_z + 0.030))],
            [Vector((-0.012, head_y + reach * 0.55, head_z - beard_drop * 0.72)), Vector((0.012, head_y + reach * 0.55, head_z - beard_drop * 0.72)),
             Vector((0.012, head_y + reach * 0.55, head_z + top_flare * 0.75)), Vector((-0.012, head_y + reach * 0.55, head_z + top_flare * 0.75))],
            [Vector((-0.0012, head_y + reach, head_z - beard_drop)), Vector((0.0012, head_y + reach, head_z - beard_drop)),
             Vector((0.0012, head_y + reach + 0.008, head_z + top_flare)), Vector((-0.0012, head_y + reach + 0.008, head_z + top_flare))],
        ]
        add_lofted_sections(bm, secs, head_mat)


def build_pickaxe(obj: bpy.types.Object, bm: bmesh.types.BMesh, tier: str) -> None:
    wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    leather = mat_slot(obj, "Mat_PBR_LeatherFabric")
    head_mat = mat_slot(obj, {
        "stone": "Mat_PBR_StoneFlint",
        "copper": "Mat_PBR_MetalCopper",
        "iron": "Mat_PBR_IronForged",
        "steel": "Mat_PBR_MetalSteel",
    }[tier])

    top = add_ergo_haft(bm, -0.18, 0.44, wood, leather, base_r=0.0155, sway_y=0.012)
    hz = top.z - 0.045
    hy = top.y
    add_beveled_box(bm, Vector((0, hy, hz)), Vector((0.048, 0.064, 0.056)), Euler((0, 0, 0)), 0.006, leather if tier == "stone" else head_mat)
    span = 0.24 if tier in ("iron", "steel") else 0.21
    pts = [
        Vector((0.0, hy - span, hz - 0.052)),
        Vector((0.0, hy - span * 0.5, hz - 0.008)),
        Vector((0.0, hy, hz + 0.008)),
        Vector((0.0, hy + span * 0.5, hz - 0.008)),
        Vector((0.0, hy + span * 0.9, hz - 0.042)),
    ]
    rxs = [0.0025, 0.015, 0.022, 0.016, 0.004]
    rys = [0.0035, 0.019, 0.025, 0.020, 0.012]  # Back adze chisel on +Y side
    add_swept_profile(bm, pts, rxs, rys, head_mat, segs=8)


def build_blade(obj: bpy.types.Object, bm: bmesh.types.BMesh, kind: str) -> None:
    leather = mat_slot(obj, "Mat_PBR_LeatherFabric")
    wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    guard_mat = mat_slot(obj, "Mat_PBR_MetalBronze" if kind == "copper" else "Mat_PBR_IronForged")
    blade_mat = mat_slot(obj, {
        "flint": "Mat_PBR_StoneFlint",
        "copper": "Mat_PBR_MetalCopper",
        "iron": "Mat_PBR_IronForged",
        "machete": "Mat_PBR_MetalSteel",
    }[kind])

    # Ergonomic handle centered at (0,0,0) with pommel at -Z (grip Ø ~0.032m)
    add_swept_profile(
        bm,
        [Vector((0, 0, -0.095)), Vector((0, 0, -0.06)), Vector((0, 0, 0.0)), Vector((0, 0, 0.065))],
        [0.017, 0.0145, 0.0155, 0.015],
        [0.019, 0.0165, 0.0172, 0.0165],
        leather if kind != "machete" else wood,
        segs=12,
    )
    add_helical_wrap(bm, -0.06, 0.055, 0.0168, 4.5, leather)
    add_beveled_box(bm, Vector((0, 0, -0.108)), Vector((0.038, 0.044, 0.030)), Euler((0, 0, 0)), 0.008, guard_mat)

    if kind in ("copper", "iron"):
        # Double-edged beveled sword crossguard & vertical diamond-section blade along +Z (Unity +Y)
        guard_w = 0.155 if kind == "iron" else 0.135
        add_beveled_box(bm, Vector((0, 0, 0.072)), Vector((0.030, guard_w, 0.022)), Euler((0, 0, 0)), 0.005, guard_mat)
        # Solid ricasso transition collar into blade base (eliminates hairline seam)
        add_beveled_box(bm, Vector((0, 0, 0.090)), Vector((0.020, 0.058, 0.028)), Euler((0, 0, 0)), 0.004, blade_mat)
        blen = 0.58 if kind == "iron" else 0.46
        hw = 0.030 if kind == "iron" else 0.027
        ht = 0.0085
        secs = [
            [Vector((0, -hw, 0.080)), Vector((ht, 0, 0.080)), Vector((0, hw, 0.080)), Vector((-ht, 0, 0.080))],
            [Vector((0, -hw * 0.88, 0.080 + blen * 0.62)), Vector((ht * 0.86, 0, 0.080 + blen * 0.62)), Vector((0, hw * 0.88, 0.080 + blen * 0.62)), Vector((-ht * 0.86, 0, 0.080 + blen * 0.62))],
            [Vector((0, -hw * 0.48, 0.080 + blen * 0.88)), Vector((ht * 0.48, 0, 0.080 + blen * 0.88)), Vector((0, hw * 0.48, 0.080 + blen * 0.88)), Vector((-ht * 0.48, 0, 0.080 + blen * 0.88))],
            [Vector((0, -0.001, 0.080 + blen)), Vector((0.001, 0, 0.080 + blen)), Vector((0, 0.001, 0.080 + blen)), Vector((-0.001, 0, 0.080 + blen))],
        ]
        add_lofted_sections(bm, secs, blade_mat)
    elif kind == "machete":
        # Swept single-edge heavy bush machete (curved cutting belly forward -Y, thick forged spine +Y)
        add_beveled_box(bm, Vector((0, -0.010, 0.072)), Vector((0.026, 0.072, 0.020)), Euler((0, 0, 0)), 0.004, guard_mat)
        secs = [
            [Vector((0, -0.022, 0.076)), Vector((0.006, 0.018, 0.076)), Vector((-0.006, 0.018, 0.076))],
            [Vector((0, -0.036, 0.24)), Vector((0.007, 0.020, 0.24)), Vector((-0.007, 0.020, 0.24))],
            [Vector((0, -0.052, 0.40)), Vector((0.006, 0.022, 0.40)), Vector((-0.006, 0.022, 0.40))],
            [Vector((0, -0.046, 0.47)), Vector((0.0045, 0.020, 0.46)), Vector((-0.0045, 0.020, 0.46))],
            [Vector((0, -0.006, 0.54)), Vector((0.0015, 0.012, 0.51)), Vector((-0.0015, 0.012, 0.51))],
        ]
        add_lofted_sections(bm, secs, blade_mat)
    else:
        # Flint Knife
        add_beveled_box(bm, Vector((0, 0, 0.070)), Vector((0.032, 0.044, 0.026)), Euler((0, 0, 0)), 0.005, leather)
        secs = [
            [Vector((0, -0.020, 0.076)), Vector((0.008, 0.016, 0.076)), Vector((-0.008, 0.016, 0.076))],
            [Vector((0, -0.026, 0.17)), Vector((0.006, 0.013, 0.17)), Vector((-0.006, 0.013, 0.17))],
            [Vector((0, -0.002, 0.26)), Vector((0.0015, 0.004, 0.26)), Vector((-0.0015, 0.004, 0.26))],
        ]
        add_lofted_sections(bm, secs, blade_mat)


def build_spear(obj: bpy.types.Object, bm: bmesh.types.BMesh, tier: str) -> None:
    wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    leather = mat_slot(obj, "Mat_PBR_LeatherFabric")
    ferrule_mat = mat_slot(obj, "Mat_PBR_IronForged" if tier != "wood" else "Mat_PBR_LeatherFabric")
    tip_mat = mat_slot(obj, {
        "wood": "Mat_PBR_WoodTimber",
        "iron": "Mat_PBR_IronForged",
        "obsidian": "Mat_PBR_ObsidianGlass",
    }[tier])

    # Solid continuous hardwood shaft (no thin neck gap!) centered at Origin (Ø 0.032m)
    add_swept_profile(
        bm,
        [Vector((0, 0, -0.54)), Vector((0, 0, -0.15)), Vector((0, 0, 0.0)), Vector((0, 0, 0.35)), Vector((0, 0, 0.62))],
        [0.0135, 0.0155, 0.0160, 0.0155, 0.0165],
        [0.0135, 0.0155, 0.0160, 0.0155, 0.0165],
        wood, segs=12,
    )
    add_helical_wrap(bm, -0.075, 0.075, 0.0166, 5.5, leather)

    # Tapered forged socket ferrule + lashing collar smoothly joining shaft -> spearhead
    add_swept_profile(
        bm,
        [Vector((0, 0, 0.55)), Vector((0, 0, 0.60)), Vector((0, 0, 0.65))],
        [0.0175, 0.0205, 0.0160],
        [0.0175, 0.0215, 0.0200],
        ferrule_mat, segs=12,
    )
    add_helical_wrap(bm, 0.56, 0.615, 0.0212, 3.5, leather)

    # Full leaf-shaped diamond-section spearhead
    secs = [
        [Vector((0, -0.019, 0.63)), Vector((0.010, 0, 0.63)), Vector((0, 0.019, 0.63)), Vector((-0.010, 0, 0.63))],
        [Vector((0, -0.034, 0.71)), Vector((0.011, 0, 0.71)), Vector((0, 0.034, 0.71)), Vector((-0.011, 0, 0.71))],
        [Vector((0, -0.024, 0.80)), Vector((0.007, 0, 0.80)), Vector((0, 0.024, 0.80)), Vector((-0.007, 0, 0.80))],
        [Vector((0, -0.001, 0.91)), Vector((0.001, 0, 0.91)), Vector((0, 0.001, 0.91)), Vector((-0.001, 0, 0.91))],
    ]
    add_lofted_sections(bm, secs, tip_mat)
    if tier == "obsidian":
        conduit = mat_slot(obj, "Mat_PBR_CrystalConduit")
        add_beveled_box(bm, Vector((0, 0, 0.66)), Vector((0.016, 0.044, 0.048)), Euler((0, 0, 0)), 0.004, conduit)


def build_bow(obj: bpy.types.Object, bm: bmesh.types.BMesh, composite: bool) -> None:
    stave_mat = mat_slot(obj, "Mat_PBR_MetalSteel" if composite else "Mat_PBR_WoodTimber")
    leather = mat_slot(obj, "Mat_PBR_LeatherFabric")
    string_mat = mat_slot(obj, "Mat_PBR_PaperParchment")

    # Recurve bow centered at riser grip (0,0,0), belly curving forward (-Y)
    pts = [
        Vector((0, 0.14, -0.48)),
        Vector((0, 0.06, -0.36)),
        Vector((0, -0.04, -0.18)),
        Vector((0, 0.0, 0.0)),
        Vector((0, -0.04, 0.18)),
        Vector((0, 0.06, 0.36)),
        Vector((0, 0.14, 0.48)),
    ]
    rxs = [0.007, 0.010, 0.013, 0.015, 0.013, 0.010, 0.007]
    rys = [0.009, 0.014, 0.017, 0.020, 0.017, 0.014, 0.009]
    add_swept_profile(bm, pts, rxs, rys, stave_mat, segs=10)
    add_helical_wrap(bm, -0.065, 0.065, 0.0185, 5.0, leather)

    if composite:
        gold = mat_slot(obj, "Mat_PBR_MetalGold")
        add_beveled_box(bm, Vector((0, -0.02, 0.22)), Vector((0.028, 0.036, 0.024)), Euler((0, 0, 0)), 0.003, gold)
        add_beveled_box(bm, Vector((0, -0.02, -0.22)), Vector((0.028, 0.036, 0.024)), Euler((0, 0, 0)), 0.003, gold)

    # Taut bowstring connecting tips
    add_swept_profile(bm, [pts[0], (pts[0] + pts[-1]) * 0.5, pts[-1]], [0.0025, 0.0025, 0.0025], [0.0025, 0.0025, 0.0025], string_mat, segs=6)


def build_arrow(obj: bpy.types.Object, bm: bmesh.types.BMesh, kind: str) -> None:
    wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    fletch = mat_slot(obj, "Mat_PBR_EmberGlow" if kind == "fire" else "Mat_PBR_BerryOrganic")
    tip_mat = mat_slot(obj, {
        "wood": "Mat_PBR_StoneFlint",
        "iron": "Mat_PBR_IronForged",
        "steel": "Mat_PBR_MetalSteel",
        "fire": "Mat_PBR_EmberGlow",
    }[kind])

    add_swept_profile(bm, [Vector((0, 0, -0.24)), Vector((0, 0, 0.0)), Vector((0, 0, 0.26))], [0.006, 0.006, 0.006], [0.006, 0.006, 0.006], wood, segs=8)
    for k in range(3):
        ang = k * (math.tau / 3.0)
        add_beveled_box(bm, Vector((math.cos(ang) * 0.012, math.sin(ang) * 0.012, -0.19)), Vector((0.002, 0.022, 0.075)), Euler((0, 0, ang)), 0.0005, fletch, 1)

    if kind == "fire":
        leather = mat_slot(obj, "Mat_PBR_LeatherFabric")
        add_beveled_box(bm, Vector((0, 0, 0.24)), Vector((0.024, 0.024, 0.045)), Euler((0, 0, 0)), 0.006, leather)
    secs = [
        [Vector((0, -0.015, 0.25)), Vector((0.007, 0, 0.25)), Vector((0, 0.015, 0.25)), Vector((-0.007, 0, 0.25))],
        [Vector((0, -0.001, 0.34)), Vector((0.001, 0, 0.34)), Vector((0, 0.001, 0.34)), Vector((-0.001, 0, 0.34))],
    ]
    add_lofted_sections(bm, secs, tip_mat)


def build_torch(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    """Realistic survival torch: wood shaft (Ø 0.031m grip), iron fire-cup, layered oil-rag wrap & ember crown peaking at Z=0.375m (tip center Z=0.365m)."""
    wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    leather = mat_slot(obj, "Mat_PBR_LeatherFabric")
    iron = mat_slot(obj, "Mat_PBR_IronForged")
    charcoal = mat_slot(obj, "Mat_PBR_StoneFlint")
    ember = mat_slot(obj, "Mat_PBR_EmberGlow")

    # Tapered hardwood handle with rawhide grip centered at (0,0,0)
    add_swept_profile(
        bm,
        [Vector((0, 0, -0.17)), Vector((0, 0, -0.08)), Vector((0, 0, 0.0)), Vector((0, 0, 0.14)), Vector((0, 0, 0.215))],
        [0.0145, 0.0155, 0.0155, 0.0195, 0.0255],
        [0.0145, 0.0155, 0.0155, 0.0195, 0.0255],
        wood, segs=14,
    )
    add_helical_wrap(bm, -0.072, 0.065, 0.0164, 5.0, leather)

    # Flanged forged iron fire-cup / ember collar
    add_swept_profile(
        bm,
        [Vector((0, 0, 0.200)), Vector((0, 0, 0.220)), Vector((0, 0, 0.242)), Vector((0, 0, 0.252))],
        [0.024, 0.031, 0.035, 0.032],
        [0.024, 0.031, 0.035, 0.032],
        iron, segs=14,
    )

    # Multi-layered cinched oil-soaked cloth rag wrapping (natural organic bulges + binding cords)
    add_swept_profile(
        bm,
        [Vector((0, 0, 0.238)), Vector((0, 0, 0.268)), Vector((0, 0, 0.298)), Vector((0, 0, 0.328))],
        [0.030, 0.039, 0.037, 0.031],
        [0.030, 0.038, 0.039, 0.030],
        leather, segs=16,
    )
    add_helical_wrap(bm, 0.242, 0.312, 0.0385, 3.0, leather)

    # Jagged charred outer crown petals framing the glowing ember core
    for k in range(6):
        ang = k * (math.tau / 6.0)
        cx, cy = math.cos(ang) * 0.026, math.sin(ang) * 0.026
        h_tip = 0.352 + (0.010 if k % 2 == 0 else -0.004)
        add_swept_profile(
            bm,
            [Vector((cx * 0.9, cy * 0.9, 0.312)), Vector((cx * 1.05, cy * 1.05, 0.336)), Vector((cx * 0.65, cy * 0.65, h_tip))],
            [0.011, 0.009, 0.004],
            [0.008, 0.007, 0.003],
            charcoal, segs=6,
        )

    # Faceted incandescent glowing ember core (exact tip center (0, 0, 0.365), peak 0.375m -> matches Unity VFX & TorchTipAnchor!)
    add_swept_profile(
        bm,
        [Vector((0, 0, 0.315)), Vector((0, 0, 0.340)), Vector((0, 0, 0.362)), Vector((0, 0, 0.375))],
        [0.027, 0.031, 0.022, 0.008],
        [0.027, 0.031, 0.022, 0.008],
        ember, segs=10,
    )


def build_fishing_rod(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    leather = mat_slot(obj, "Mat_PBR_LeatherFabric")
    iron = mat_slot(obj, "Mat_PBR_IronForged")
    bobber = mat_slot(obj, "Mat_PBR_BerryOrganic")
    line = mat_slot(obj, "Mat_PBR_PaperParchment")

    pts = [
        Vector((0, 0.0, -0.14)),
        Vector((0, 0.0, 0.0)),
        Vector((0, -0.04, 0.30)),
        Vector((0, -0.14, 0.62)),
        Vector((0, -0.32, 0.88)),
    ]
    rxs = [0.0150, 0.0155, 0.0135, 0.0105, 0.0075]
    add_swept_profile(bm, pts, rxs, rxs, wood, segs=10)
    add_helical_wrap(bm, -0.10, 0.06, 0.0160, 5.5, leather)
    # Spinning reel & handle below grip
    add_beveled_box(bm, Vector((0, -0.044, 0.12)), Vector((0.040, 0.054, 0.058)), Euler((0, 0, 0)), 0.008, iron)
    for p in pts[2:]:
        add_beveled_box(bm, p + Vector((0, -0.015, 0)), Vector((0.016, 0.016, 0.010)), Euler((0, 0, 0)), 0.0025, iron, 1)
    tip = pts[-1]
    bob_pos = tip + Vector((0, -0.04, -0.34))
    add_swept_profile(bm, [tip, bob_pos], [0.0030, 0.0030], [0.0030, 0.0030], line, segs=6)
    add_swept_profile(bm, [bob_pos + Vector((0, 0, 0.042)), bob_pos, bob_pos - Vector((0, 0, 0.042))], [0.010, 0.028, 0.008], [0.010, 0.028, 0.008], bobber, segs=12)


def build_hoe(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    leather = mat_slot(obj, "Mat_PBR_LeatherFabric")
    copper = mat_slot(obj, "Mat_PBR_MetalCopper")
    iron = mat_slot(obj, "Mat_PBR_IronForged")
    top = add_ergo_haft(bm, -0.20, 0.44, wood, leather, base_r=0.0155, sway_y=0.010)
    # Tapered ferrule collar + curved swan-neck forged tang
    add_swept_profile(
        bm,
        [top + Vector((0, 0, -0.055)), top + Vector((0, 0, -0.015)), top + Vector((0, 0, 0.012))],
        [0.019, 0.022, 0.019], [0.019, 0.022, 0.019], iron, segs=12,
    )
    add_swept_profile(
        bm,
        [top + Vector((0, -0.012, -0.018)), top + Vector((0, -0.052, -0.008)), top + Vector((0, -0.088, -0.038))],
        [0.011, 0.009, 0.011], [0.011, 0.010, 0.008], copper, segs=8,
    )
    # Beveled trapezoidal curved digging blade angled down-forward (-Y)
    secs = [
        [top + Vector((-0.038, -0.080, -0.028)), top + Vector((0.038, -0.080, -0.028)),
         top + Vector((0.038, -0.092, -0.038)), top + Vector((-0.038, -0.092, -0.038))],
        [top + Vector((-0.054, -0.105, -0.082)), top + Vector((0.054, -0.105, -0.082)),
         top + Vector((0.054, -0.116, -0.090)), top + Vector((-0.054, -0.116, -0.090))],
        [top + Vector((-0.062, -0.120, -0.152)), top + Vector((0.062, -0.120, -0.152)),
         top + Vector((0.062, -0.125, -0.156)), top + Vector((-0.062, -0.125, -0.156))],
    ]
    add_lofted_sections(bm, secs, copper)


def build_shovel(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    leather = mat_slot(obj, "Mat_PBR_LeatherFabric")
    iron = mat_slot(obj, "Mat_PBR_IronForged")
    # Held upright with concave spade scoop along +Z and ergonomic D-handle at pommel
    add_ergo_haft(bm, -0.17, 0.34, wood, leather, base_r=0.0155, sway_y=0.006)
    # D-handle yoke at pommel
    add_swept_profile(
        bm,
        [Vector((-0.048, 0, -0.235)), Vector((-0.048, 0, -0.185)), Vector((0.0, 0, -0.160)), Vector((0.048, 0, -0.185)), Vector((0.048, 0, -0.235))],
        [0.011, 0.011, 0.014, 0.011, 0.011], [0.011, 0.011, 0.014, 0.011, 0.011], iron, segs=8,
    )
    add_swept_profile(bm, [Vector((-0.052, 0, -0.235)), Vector((0.052, 0, -0.235))], [0.0135, 0.0135], [0.0135, 0.0135], wood, segs=10)
    # Riveted tapered socket ferrule
    add_swept_profile(
        bm,
        [Vector((0, 0, 0.32)), Vector((0, 0, 0.37)), Vector((0, 0, 0.43))],
        [0.0185, 0.022, 0.016], [0.0185, 0.022, 0.011], iron, segs=12,
    )
    # Concave scooped spade pan with folded top treads & pointed tip (recalc_face_normals fixes winding!)
    def scoop_ring(z: float, half_w: float, depth: float, thick: float, y_off: float) -> list[Vector]:
        pts_x = (-half_w, -half_w * 0.5, 0.0, half_w * 0.5, half_w)
        front = [Vector((px, y_off + depth * (1.0 - (px / max(0.001, half_w)) ** 2), z)) for px in pts_x]
        back = [Vector((px, y_off + depth * (1.0 - (px / max(0.001, half_w)) ** 2) - thick, z)) for px in reversed(pts_x)]
        return front + back

    secs = [
        scoop_ring(0.40, 0.088, 0.018, 0.007, -0.004),
        scoop_ring(0.50, 0.084, 0.024, 0.006, -0.012),
        scoop_ring(0.58, 0.062, 0.018, 0.005, -0.018),
        scoop_ring(0.65, 0.014, 0.004, 0.003, -0.020),
    ]
    add_lofted_sections(bm, secs, iron)
    # Top foot-step flanges
    add_beveled_box(bm, Vector((-0.056, 0.006, 0.402)), Vector((0.064, 0.024, 0.010)), Euler((0, 0, 0)), 0.002, iron)
    add_beveled_box(bm, Vector((0.056, 0.006, 0.402)), Vector((0.064, 0.024, 0.010)), Euler((0, 0, 0)), 0.002, iron)


def build_hammer(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    leather = mat_slot(obj, "Mat_PBR_LeatherFabric")
    steel = mat_slot(obj, "Mat_PBR_MetalSteel")
    top = add_ergo_haft(bm, -0.16, 0.32, wood, leather, base_r=0.0155, sway_y=0.010)
    add_beveled_box(bm, top + Vector((0, -0.01, -0.032)), Vector((0.078, 0.175, 0.076)), Euler((0, 0, 0)), 0.008, steel)
    add_beveled_box(bm, top + Vector((0, -0.095, -0.032)), Vector((0.086, 0.025, 0.084)), Euler((0, 0, 0)), 0.005, steel)


BUILDERS = {
    "StoneAxe": lambda o, bm: build_axe(o, bm, "stone"),
    "CopperAxe": lambda o, bm: build_axe(o, bm, "copper"),
    "IronAxe": lambda o, bm: build_axe(o, bm, "iron"),
    "SteelAxe": lambda o, bm: build_axe(o, bm, "steel"),
    "StonePickaxe": lambda o, bm: build_pickaxe(o, bm, "stone"),
    "CopperPickaxe": lambda o, bm: build_pickaxe(o, bm, "copper"),
    "IronPickaxe": lambda o, bm: build_pickaxe(o, bm, "iron"),
    "SteelPickaxe": lambda o, bm: build_pickaxe(o, bm, "steel"),
    "FlintKnife": lambda o, bm: build_blade(o, bm, "flint"),
    "CopperSword": lambda o, bm: build_blade(o, bm, "copper"),
    "IronSword": lambda o, bm: build_blade(o, bm, "iron"),
    "SteelMachete": lambda o, bm: build_blade(o, bm, "machete"),
    "WoodSpear": lambda o, bm: build_spear(o, bm, "wood"),
    "IronSpear": lambda o, bm: build_spear(o, bm, "iron"),
    "ObsidianSpear": lambda o, bm: build_spear(o, bm, "obsidian"),
    "HuntingBow": lambda o, bm: build_bow(o, bm, False),
    "CompositeBow": lambda o, bm: build_bow(o, bm, True),
    "WoodArrow": lambda o, bm: build_arrow(o, bm, "wood"),
    "IronArrow": lambda o, bm: build_arrow(o, bm, "iron"),
    "SteelArrow": lambda o, bm: build_arrow(o, bm, "steel"),
    "FireArrow": lambda o, bm: build_arrow(o, bm, "fire"),
    "Torch": build_torch,
    "FishingRod": build_fishing_rod,
    "CopperHoe": build_hoe,
    "IronShovel": build_shovel,
    "RepairHammer": build_hammer,
}


def main() -> int:
    reset_scene()
    objs = []
    cols = 6
    for idx, (item_id, fn) in enumerate(BUILDERS.items()):
        mesh = bpy.data.meshes.new(f"Mesh_PROP_{item_id}")
        obj = bpy.data.objects.new(f"PROP_{item_id}", mesh)
        bpy.context.collection.objects.link(obj)
        bm = bmesh.new()
        fn(obj, bm)
        finalize_and_export(obj, bm, item_id)
        objs.append(obj)

    # Save master .blend with generous spacing & side-profile view (ONLY after FBX export!)
    for idx, obj in enumerate(objs):
        r = idx // cols
        c = idx % cols
        obj.location = ((c - 2.5) * 0.78, 0.0, (2.0 - r) * 1.48)
        obj.rotation_euler = Euler((0.0, 0.0, math.radians(90.0)))

    os.makedirs(BLEND_OUT, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_OUT, "PROPS_Batch1_Tools.blend"))

    # Render showcase contact sheet
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1600
    scene.render.resolution_y = 1280
    scene.render.image_settings.file_format = "PNG"

    world = bpy.data.worlds.new("PropWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.055, 0.080, 0.120, 1.0)
        bg.inputs["Strength"].default_value = 0.9

    ldata = bpy.data.lights.new("PropKey", type="AREA")
    ldata.energy = 1150.0
    ldata.size = 5.0
    lobj = bpy.data.objects.new("PropKey", ldata)
    bpy.context.collection.objects.link(lobj)
    lobj.location = (-2.0, -5.5, 3.5)
    lobj.rotation_euler = (Vector((0, 0, 0)) - lobj.location).to_track_quat("-Z", "Y").to_euler()

    cam_data = bpy.data.cameras.new("PropCam")
    cam_data.lens = 35.0
    cam = bpy.data.objects.new("PropCam", cam_data)
    bpy.context.collection.objects.link(cam)
    cam.location = (0.0, -9.8, 0.15)
    cam.rotation_euler = (Vector((0.0, 0.0, 0.05)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam

    scene.render.filepath = os.path.join(PREVIEW_DIR, "blender_v31_tools_sheet.png")
    bpy.ops.render.render(write_still=True)

    print(f"[PropsBuild] Exported {len(objs)} Batch 1 tool/weapon FBX files to {ART_OUT}.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
