#!/usr/bin/env python3
"""Build 36 realistic Lô 2 resource, stone, ore, mineral, gem, ingot & fastener props in Blender 5.3.

Orientation & Pivot Convention (Blender Z-up -> Unity Y-up via axis_forward='-Z', axis_up='Y', bake_space_transform=True):
  - Origin (0,0,0): clean visual/bounding-box center (resting bottom around -height/2, top around +height/2)
  - Logs, bundles, planks, and ingots align their long axis along Blender +X (Unity X)
  - Resting base faces Blender -Z -> Unity -Y; top faces Blender +Z -> Unity +Y
  - Exact Mat_PBR_<PbrMatId> names exported into every FBX so EmberIsleAssetImporter remaps to URP/Lit materials
  - Per-item visual tints (for the 14 useVisualTint=true items) are applied ONLY after FBX export for the showcase blend & contact sheet.
"""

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


# Maps exact Unity PbrMatId names -> (texture prefix, base RGBA preview color, roughness, metallic)
MAT_SPECS = {
    "Mat_PBR_BarkPine": ("Bark_Pine", (0.58, 0.44, 0.32, 1.0), 0.82, 0.0),
    "Mat_PBR_WoodTimber": ("Wood_Timber", (0.86, 0.70, 0.52, 1.0), 0.72, 0.0),
    "Mat_PBR_WoodNeutral": ("Iron_Forged", (0.94, 0.94, 0.94, 1.0), 0.70, 0.0),
    "Mat_PBR_LeatherFabric": ("Leather_Fabric", (0.42, 0.27, 0.17, 1.0), 0.68, 0.0),
    "Mat_PBR_PaperParchment": ("Leather_Fabric", (0.92, 0.86, 0.72, 1.0), 0.78, 0.0),
    "Mat_PBR_LeafWheat": ("Plant_Organic", (0.86, 0.70, 0.30, 1.0), 0.72, 0.0),
    "Mat_PBR_LeafFresh": ("Plant_Organic", (0.28, 0.60, 0.22, 1.0), 0.65, 0.0),
    "Mat_PBR_LeafSage": ("Plant_Organic", (0.42, 0.74, 0.60, 1.0), 0.62, 0.0),
    "Mat_PBR_FoliagePine": ("Foliage_Pine", (0.22, 0.44, 0.20, 1.0), 0.70, 0.0),
    "Mat_PBR_MeatBurnt": ("Meat_Burnt", (0.22, 0.21, 0.22, 1.0), 0.76, 0.05),
    "Mat_PBR_StoneFlint": ("Stone_Flint", (0.46, 0.48, 0.52, 1.0), 0.64, 0.02),
    "Mat_PBR_StoneNeutral": ("Iron_Forged", (0.90, 0.90, 0.90, 1.0), 0.66, 0.02),
    "Mat_PBR_IronOre": ("Iron_Ore", (0.62, 0.42, 0.30, 1.0), 0.46, 0.55),
    "Mat_PBR_IronForged": ("Iron_Forged", (0.58, 0.62, 0.68, 1.0), 0.34, 0.90),
    "Mat_PBR_MetalCopper": ("Metal_Copper", (0.90, 0.50, 0.30, 1.0), 0.28, 0.95),
    "Mat_PBR_MetalBronze": ("Metal_Gold", (0.78, 0.56, 0.26, 1.0), 0.30, 0.94),
    "Mat_PBR_MetalSteel": ("Iron_Forged", (0.80, 0.84, 0.90, 1.0), 0.22, 0.96),
    "Mat_PBR_MetalSilver": ("Iron_Forged", (0.90, 0.93, 0.98, 1.0), 0.18, 0.97),
    "Mat_PBR_MetalGold": ("Metal_Gold", (0.98, 0.80, 0.26, 1.0), 0.20, 0.96),
    "Mat_PBR_ObsidianGlass": ("Crystal_Gem", (0.18, 0.13, 0.28, 1.0), 0.14, 0.20),
    "Mat_PBR_CrystalGem": ("Crystal_Gem", (0.96, 0.96, 0.98, 1.0), 0.14, 0.15),
}

# Runtime Unity MaterialPropertyBlock visual tints (previewed ONLY in Blender showcase blend/render)
ITEM_PREVIEW_TINTS = {
    "BirchLog": (0.86, 0.83, 0.76, 1.0),
    "CedarLog": (0.72, 0.35, 0.24, 1.0),
    "Driftwood": (0.70, 0.66, 0.60, 1.0),
    "TreeResin": (0.94, 0.64, 0.16, 1.0),
    "HardwoodPlank": (0.56, 0.36, 0.24, 1.0),
    "Limestone": (0.84, 0.82, 0.74, 1.0),
    "Granite": (0.70, 0.64, 0.62, 1.0),
    "Clay": (0.70, 0.46, 0.34, 1.0),
    "SandPile": (0.85, 0.78, 0.62, 1.0),
    "Sulfur": (0.95, 0.88, 0.22, 1.0),
    "SaltCrystal": (0.95, 0.97, 1.00, 1.0),
    "Quartz": (0.92, 0.93, 0.98, 1.0),
    "EmeraldGem": (0.18, 0.86, 0.48, 1.0),
    "RubyGem": (0.94, 0.20, 0.28, 1.0),
}


def reset_scene() -> None:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.scene.unit_settings.scale_length = 1.0


def build_blender_mat(name: str, tex_prefix: str, tint: tuple[float, float, float, float], rough: float, metal: float) -> bpy.types.Material:
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Metallic"].default_value = metal
    bsdf.inputs["Roughness"].default_value = rough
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


def get_mat(name: str) -> bpy.types.Material:
    existing = bpy.data.materials.get(name)
    if existing is not None:
        return existing
    tex_prefix, tint, rough, metal = MAT_SPECS[name]
    return build_blender_mat(name, tex_prefix, tint, rough, metal)


def mat_slot(obj: bpy.types.Object, mat_name: str) -> int:
    mat = get_mat(mat_name)
    for i, m in enumerate(obj.data.materials):
        if m == mat:
            return i
    obj.data.materials.append(mat)
    return len(obj.data.materials) - 1


def add_swept_tube(
    bm: bmesh.types.BMesh,
    pts: list[Vector],
    radii: list[float],
    side_mat: int,
    cap_mat: int | None = None,
    segs: int = 12,
    ridge_amp: float = 0.0,
    ridge_freq: int = 6,
    squash_z: float = 1.0,
    smooth: bool = True,
    cap_ends: bool = True,
    seed: int = 0,
) -> None:
    rng = random.Random(seed)
    rings = []
    n = len(pts)
    for i, p in enumerate(pts):
        tang = (pts[min(n - 1, i + 1)] - pts[max(0, i - 1)]).normalized()
        ref = Vector((0.0, 0.0, 1.0)) if abs(tang.z) < 0.85 else Vector((0.0, 1.0, 0.0))
        side = tang.cross(ref).normalized()
        binorm = side.cross(tang).normalized()
        r_base = radii[i]
        ring = []
        for s in range(segs):
            a = (s / segs) * math.tau
            ridge = 1.0
            if ridge_amp > 0.0:
                ridge += ridge_amp * math.sin(a * ridge_freq + i * 0.9) + ridge_amp * 0.45 * rng.uniform(-1.0, 1.0)
            rx = r_base * ridge
            rz = r_base * ridge * squash_z
            ring.append(bm.verts.new(p + side * (math.cos(a) * rx) + binorm * (math.sin(a) * rz)))
        rings.append(ring)

    for i in range(n - 1):
        for s in range(segs):
            sn = (s + 1) % segs
            f = bm.faces.new((rings[i][s], rings[i][sn], rings[i + 1][sn], rings[i + 1][s]))
            f.material_index = side_mat
            f.smooth = smooth

    if cap_ends and len(rings) >= 2:
        cm = side_mat if cap_mat is None else cap_mat
        f0 = bm.faces.new(list(reversed(rings[0])))
        f0.material_index = cm
        f0.smooth = False
        f1 = bm.faces.new(rings[-1])
        f1.material_index = cm
        f1.smooth = False


def add_ring_band(
    bm: bmesh.types.BMesh,
    center: Vector,
    axis: Vector,
    radius: float,
    width: float,
    thickness: float,
    mat_idx: int,
    segs: int = 12,
    tilt: float = 0.0,
) -> None:
    ax = axis.normalized()
    ref = Vector((0.0, 0.0, 1.0)) if abs(ax.z) < 0.85 else Vector((0.0, 1.0, 0.0))
    u = ax.cross(ref).normalized()
    v = ax.cross(u).normalized()
    p0 = center - ax * (width * 0.5)
    p1 = center + ax * (width * 0.5)
    pts = []
    for s in range(segs + 1):
        a = (s / segs) * math.tau
        off = math.sin(a) * tilt
        c = p0 * 0.5 + p1 * 0.5 + ax * off
        pts.append(c + u * (math.cos(a) * radius) + v * (math.sin(a) * radius))
    add_swept_tube(bm, pts, [thickness] * len(pts), mat_idx, None, segs=6, cap_ends=True)


def add_beveled_box(
    bm: bmesh.types.BMesh,
    center: Vector,
    size: Vector,
    rot: Euler,
    bevel: float,
    mat_idx: int,
    segs: int = 1,
    smooth: bool = True,
) -> list[bmesh.types.BMVert]:
    prev = set(bm.faces)
    res = bmesh.ops.create_cube(bm, size=1.0)
    verts = res["verts"]
    rm = rot.to_matrix()
    for v in verts:
        v.co = center + rm @ Vector((v.co.x * size.x, v.co.y * size.y, v.co.z * size.z))
    if bevel > 1e-5:
        edges = list({e for v in verts for e in v.link_edges})
        b_res = bmesh.ops.bevel(bm, geom=edges, offset=bevel, segments=segs, affect="EDGES")
        verts = list({v for g in b_res["faces"] for v in g.verts} | set(verts))
    for f in bm.faces:
        if f not in prev:
            f.material_index = mat_idx
            f.smooth = smooth
    return [v for v in verts if v.is_valid]


def add_sculpted_rock(
    bm: bmesh.types.BMesh,
    center: Vector,
    scale: Vector,
    mat_idx: int,
    subdivisions: int = 2,
    seed: int = 1,
    jitter: float = 0.24,
    flatten_bottom: bool = True,
    smooth: bool = False,
    rot: Euler | None = None,
) -> None:
    rng = random.Random(seed)
    prev = set(bm.faces)
    res = bmesh.ops.create_icosphere(bm, subdivisions=subdivisions, radius=1.0)
    verts = res["verts"]
    rm = rot.to_matrix() if rot is not None else Matrix.Identity(3)
    planes = [
        (Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1))).normalized(), rng.uniform(0.68, 0.90))
        for _ in range(4)
    ]
    for v in verts:
        d = v.co.normalized()
        r = 1.0
        r += jitter * 0.55 * math.sin(d.x * 4.3 + seed) * math.cos(d.y * 3.7 - seed * 0.5)
        r += jitter * 0.45 * math.sin(d.z * 5.1 + d.x * 2.2)
        for pn, pd in planes:
            proj = d.dot(pn)
            if proj > pd:
                r *= (pd + (proj - pd) * 0.35) / proj
        p = Vector((d.x * scale.x * r, d.y * scale.y * r, d.z * scale.z * r))
        if flatten_bottom and p.z < -scale.z * 0.62:
            p.z = -scale.z * 0.62 + (p.z + scale.z * 0.62) * 0.22
        v.co = center + rm @ p
    for f in bm.faces:
        if f not in prev:
            f.material_index = mat_idx
            f.smooth = smooth


def add_prism_crystal(
    bm: bmesh.types.BMesh,
    base: Vector,
    direction: Vector,
    length: float,
    radius: float,
    sides: int,
    mat_idx: int,
    tip_ratio: float = 0.28,
    taper: float = 0.88,
    twist: float = 0.0,
) -> None:
    d = direction.normalized()
    ref = Vector((1.0, 0.0, 0.0)) if abs(d.x) < 0.8 else Vector((0.0, 1.0, 0.0))
    u = d.cross(ref).normalized()
    v = d.cross(u).normalized()

    shaft_len = length * (1.0 - tip_ratio)
    r0 = radius
    r1 = radius * taper
    ring0 = []
    ring1 = []
    for i in range(sides):
        a0 = (i / sides) * math.tau + twist
        a1 = a0 + 0.03
        ring0.append(bm.verts.new(base + u * (math.cos(a0) * r0) + v * (math.sin(a0) * r0)))
        ring1.append(bm.verts.new(base + d * shaft_len + u * (math.cos(a1) * r1) + v * (math.sin(a1) * r1)))
    apex = bm.verts.new(base + d * length)

    for i in range(sides):
        inext = (i + 1) % sides
        fs = bm.faces.new((ring0[i], ring0[inext], ring1[inext], ring1[i]))
        fs.material_index = mat_idx
        fs.smooth = False
        ft = bm.faces.new((ring1[i], ring1[inext], apex))
        ft.material_index = mat_idx
        ft.smooth = False
    fb = bm.faces.new(list(reversed(ring0)))
    fb.material_index = mat_idx
    fb.smooth = False


def add_trapezoid_ingot(
    bm: bmesh.types.BMesh,
    center: Vector,
    rot: Euler,
    bot_x: float,
    bot_y: float,
    top_x: float,
    top_y: float,
    height: float,
    body_mat: int,
    inset_mat: int,
    bevel: float = 0.005,
    inset_depth: float = 0.008,
) -> None:
    hx0, hy0 = bot_x * 0.5, bot_y * 0.5
    hx1, hy1 = top_x * 0.5, top_y * 0.5
    hz = height * 0.5
    rm = rot.to_matrix()

    def v(x, y, z):
        return bm.verts.new(center + rm @ Vector((x, y, z)))

    b = [v(-hx0, -hy0, -hz), v(hx0, -hy0, -hz), v(hx0, hy0, -hz), v(-hx0, hy0, -hz)]
    t = [v(-hx1, -hy1, hz), v(hx1, -hy1, hz), v(hx1, hy1, hz), v(-hx1, hy1, hz)]

    faces_created = []
    faces_created.append(bm.faces.new((b[3], b[2], b[1], b[0])))
    for i in range(4):
        inext = (i + 1) % 4
        faces_created.append(bm.faces.new((b[i], b[inext], t[inext], t[i])))
    top_f = bm.faces.new((t[0], t[1], t[2], t[3]))
    faces_created.append(top_f)

    for f in faces_created:
        f.material_index = body_mat
        f.smooth = False

    # Recessed top stamp tray
    in_res = bmesh.ops.inset_individual(bm, faces=[top_f], thickness=min(top_x, top_y) * 0.16, depth=-inset_depth)
    top_f.material_index = inset_mat
    for f in in_res["faces"]:
        f.material_index = body_mat
        f.smooth = False

    outer_edges = [e for e in bm.edges if e.verts[0] in (b + t) and e.verts[1] in (b + t)]
    if bevel > 1e-5 and outer_edges:
        b_res = bmesh.ops.bevel(bm, geom=outer_edges, offset=bevel, segments=2, affect="EDGES")
        for f in b_res["faces"]:
            f.material_index = body_mat
            f.smooth = True


# ==============================================================================
# GROUP A: WOODS & FOREST BYPRODUCTS (11)
# ==============================================================================

def build_wood_log(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    bark = mat_slot(obj, "Mat_PBR_BarkPine")
    wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    pts = [
        Vector((-0.17, 0.004, 0.0)),
        Vector((-0.09, -0.006, 0.004)),
        Vector((0.0, 0.002, 0.006)),
        Vector((0.09, 0.008, 0.002)),
        Vector((0.17, -0.002, -0.003)),
    ]
    radii = [0.068, 0.064, 0.062, 0.061, 0.058]
    add_swept_tube(bm, pts, radii, bark, wood, segs=14, ridge_amp=0.065, ridge_freq=7, seed=11)
    # Two sheared branch knot stubs
    add_swept_tube(bm, [Vector((-0.05, 0.03, 0.025)), Vector((-0.03, 0.072, 0.062))], [0.022, 0.015], bark, wood, segs=8)
    add_swept_tube(bm, [Vector((0.07, -0.025, 0.02)), Vector((0.09, -0.065, 0.048))], [0.019, 0.013], bark, wood, segs=8)
    # Split notch wedge carved near right-front
    add_beveled_box(bm, Vector((0.06, 0.042, 0.032)), Vector((0.055, 0.028, 0.020)), Euler((0.2, 0.1, -0.3)), 0.003, wood, segs=1, smooth=False)


def build_stick_bundle(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    bark = mat_slot(obj, "Mat_PBR_BarkPine")
    wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    leather = mat_slot(obj, "Mat_PBR_LeatherFabric")
    offsets = [
        (0.0, 0.0, 0.016, 0.004),
        (0.024, 0.012, 0.014, -0.006),
        (-0.024, 0.014, 0.014, 0.007),
        (0.022, -0.016, 0.013, 0.005),
        (-0.022, -0.016, 0.013, -0.005),
        (0.0, 0.026, 0.013, -0.004),
        (0.0, -0.026, 0.013, 0.003),
    ]
    for i, (oy, oz, r, bend) in enumerate(offsets):
        length = 0.175 + (i % 3) * 0.014
        pts = [
            Vector((-length, oy * 1.15, oz * 1.12)),
            Vector((-length * 0.35, oy * 0.85 + bend, oz * 0.85 - bend)),
            Vector((length * 0.35, oy * 0.85 - bend, oz * 0.85 + bend)),
            Vector((length, oy * 1.18, oz * 1.10)),
        ]
        add_swept_tube(bm, pts, [r, r * 0.96, r * 0.90, r * 0.82], bark, wood, segs=7, ridge_amp=0.05, ridge_freq=4, seed=20 + i)
    # Twin diagonal lashed cordage straps
    add_ring_band(bm, Vector((-0.068, 0.0, 0.0)), Vector((1.0, 0.0, 0.0)), 0.043, 0.014, 0.0055, leather, segs=12, tilt=0.006)
    add_ring_band(bm, Vector((0.068, 0.0, 0.0)), Vector((1.0, 0.0, 0.0)), 0.042, 0.014, 0.0055, leather, segs=12, tilt=-0.006)


def build_plant_fiber(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    wheat = mat_slot(obj, "Mat_PBR_LeafWheat")
    fresh = mat_slot(obj, "Mat_PBR_LeafFresh")
    pine = mat_slot(obj, "Mat_PBR_FoliagePine")
    tie = mat_slot(obj, "Mat_PBR_PaperParchment")
    rng = random.Random(31)
    mats = [wheat, fresh, pine]
    # 12 braided reed/grass strands cinched tightly at waist
    for i in range(12):
        ang = (i / 12.0) * math.tau
        rad = 0.022 + (i % 2) * 0.012
        twist = 0.25 if i % 2 == 0 else -0.25
        pts = [
            Vector((-0.155, math.cos(ang) * rad * 2.1, math.sin(ang) * rad * 1.45)),
            Vector((-0.06, math.cos(ang + twist) * rad * 1.05, math.sin(ang + twist) * rad * 0.90)),
            Vector((0.0, math.cos(ang) * rad * 0.72, math.sin(ang) * rad * 0.65)),
            Vector((0.07, math.cos(ang - twist) * rad * 1.15, math.sin(ang - twist) * rad * 0.95)),
            Vector((0.155 + rng.uniform(-0.01, 0.018), math.cos(ang) * rad * 2.35, math.sin(ang) * rad * 1.65)),
        ]
        add_swept_tube(bm, pts, [0.010, 0.009, 0.0085, 0.0085, 0.0055], mats[i % 3], None, segs=6, squash_z=0.52, seed=30 + i)
    add_ring_band(bm, Vector((0.0, 0.0, 0.0)), Vector((1.0, 0.0, 0.0)), 0.030, 0.020, 0.006, tie, segs=12, tilt=0.004)
    add_ring_band(bm, Vector((0.012, 0.0, 0.0)), Vector((1.0, 0.0, 0.0)), 0.032, 0.010, 0.005, tie, segs=12, tilt=-0.004)


def build_oak_log(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    bark = mat_slot(obj, "Mat_PBR_BarkPine")
    fissure = mat_slot(obj, "Mat_PBR_MeatBurnt")
    wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    pts = [
        Vector((-0.155, 0.0, 0.0)),
        Vector((-0.075, 0.004, 0.002)),
        Vector((0.01, -0.003, 0.004)),
        Vector((0.09, 0.002, 0.001)),
        Vector((0.155, 0.0, -0.002)),
    ]
    # Thick flared oak trunk buttress at -X
    radii = [0.096, 0.082, 0.076, 0.075, 0.078]
    add_swept_tube(bm, pts, radii, bark, wood, segs=16, ridge_amp=0.085, ridge_freq=8, seed=41)
    # Recessed bark fissure ribs
    for k in range(4):
        a = (k / 4.0) * math.tau + 0.35
        f_pts = [Vector((-0.13 + t * 0.26, math.cos(a) * 0.073, math.sin(a) * 0.073)) for t in (0.0, 0.5, 1.0)]
        add_swept_tube(bm, f_pts, [0.009, 0.011, 0.009], fissure, None, segs=5)
    # Inner heartwood ring bevel
    add_swept_tube(bm, [Vector((-0.160, 0, 0)), Vector((-0.148, 0, 0))], [0.056, 0.058], wood, wood, segs=12)
    add_swept_tube(bm, [Vector((0.148, 0, 0)), Vector((0.160, 0, 0))], [0.052, 0.050], wood, wood, segs=12)


def build_birch_log(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    wood_n = mat_slot(obj, "Mat_PBR_WoodNeutral")
    bark = mat_slot(obj, "Mat_PBR_BarkPine")
    cap = mat_slot(obj, "Mat_PBR_PaperParchment")
    pts = [
        Vector((-0.175, 0.0, 0.0)),
        Vector((-0.06, 0.005, 0.003)),
        Vector((0.06, -0.004, 0.002)),
        Vector((0.175, 0.002, -0.002)),
    ]
    add_swept_tube(bm, pts, [0.052, 0.050, 0.048, 0.046], wood_n, cap, segs=16, ridge_amp=0.022, ridge_freq=6, seed=51)
    # Authentic horizontal birch lenticel dash patches hugging the cylinder surface
    dashes = [
        (-0.125, 0.25, 0.018, 0.036),
        (-0.085, 1.65, 0.016, 0.042),
        (-0.045, 3.10, 0.020, 0.038),
        (0.005, 0.85, 0.015, 0.046),
        (0.045, 2.35, 0.018, 0.034),
        (0.088, 4.20, 0.020, 0.040),
        (0.122, 5.10, 0.016, 0.032),
        (-0.010, -0.75, 0.014, 0.044),
        (0.062, -1.35, 0.016, 0.036),
    ]
    for x, ang, w_x, h_arc in dashes:
        r = 0.0485
        ny = math.cos(ang)
        nz = math.sin(ang)
        pos = Vector((x, ny * r, nz * r))
        rot = Euler((ang, 0.0, 0.0))
        add_beveled_box(bm, pos, Vector((w_x, 0.006, h_arc)), rot, 0.0018, bark, segs=1, smooth=False)


def build_cedar_log(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    wood_n = mat_slot(obj, "Mat_PBR_WoodNeutral")
    bark = mat_slot(obj, "Mat_PBR_BarkPine")
    # Paired cedar round log + split half-log resting beside it
    pts1 = [Vector((-0.17, -0.032, 0.0)), Vector((0.0, -0.030, 0.004)), Vector((0.17, -0.034, -0.002))]
    add_swept_tube(bm, pts1, [0.048, 0.046, 0.044], wood_n, wood_n, segs=12, ridge_amp=0.045, ridge_freq=9, seed=61)
    pts2 = [Vector((-0.16, 0.038, -0.012)), Vector((0.0, 0.040, -0.010)), Vector((0.16, 0.036, -0.012))]
    add_swept_tube(bm, pts2, [0.042, 0.040, 0.038], bark, wood_n, segs=10, squash_z=0.68, seed=62)
    # Bark ridge rib strip
    add_beveled_box(bm, Vector((0.0, -0.032, 0.044)), Vector((0.30, 0.022, 0.010)), Euler((0.0, 0.0, 0.02)), 0.003, bark, segs=1)


def build_driftwood(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    wood_n = mat_slot(obj, "Mat_PBR_WoodNeutral")
    stone_n = mat_slot(obj, "Mat_PBR_StoneNeutral")
    pts = [
        Vector((-0.18, -0.028, -0.014)),
        Vector((-0.09, 0.018, 0.012)),
        Vector((0.01, -0.016, 0.024)),
        Vector((0.10, 0.022, 0.004)),
        Vector((0.17, 0.042, -0.016)),
    ]
    add_swept_tube(bm, pts, [0.040, 0.034, 0.028, 0.021, 0.012], wood_n, stone_n, segs=10, ridge_amp=0.11, ridge_freq=6, squash_z=0.80, seed=71)
    # Weathered forked branch spur
    fork = [Vector((0.01, -0.016, 0.024)), Vector((0.075, -0.056, 0.040)), Vector((0.13, -0.078, 0.024))]
    add_swept_tube(bm, fork, [0.024, 0.016, 0.009], wood_n, stone_n, segs=8, ridge_amp=0.08, seed=72)
    # Small sea-worn barnacle/mineral patch
    add_sculpted_rock(bm, Vector((-0.05, 0.016, -0.012)), Vector((0.030, 0.024, 0.016)), stone_n, subdivisions=1, seed=73, smooth=True)


def build_charcoal(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    burnt = mat_slot(obj, "Mat_PBR_MeatBurnt")
    ash = mat_slot(obj, "Mat_PBR_StoneFlint")
    chunks = [
        (Vector((-0.055, -0.018, -0.010)), Vector((0.115, 0.056, 0.052)), Euler((0.15, 0.08, 0.25))),
        (Vector((0.042, 0.024, -0.014)), Vector((0.105, 0.050, 0.046)), Euler((-0.18, 0.20, -0.45))),
        (Vector((0.005, -0.024, 0.036)), Vector((0.095, 0.048, 0.042)), Euler((0.28, -0.14, 0.72))),
        (Vector((0.072, -0.038, -0.024)), Vector((0.058, 0.042, 0.034)), Euler((0.12, 0.42, 0.15))),
    ]
    for i, (c, sz, rot) in enumerate(chunks):
        add_beveled_box(bm, c, sz, rot, 0.007, burnt if i != 3 else ash, segs=1, smooth=False)
        # Crisp lighter ashy fracture plane edge to keep icon luma >= 0.07
        add_beveled_box(bm, c + Vector((0.0, 0.0, sz.z * 0.40)), Vector((sz.x * 0.62, sz.y * 0.24, 0.010)), rot, 0.003, ash, segs=1, smooth=False)


def build_tree_resin(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    sap = mat_slot(obj, "Mat_PBR_CrystalGem")
    bark = mat_slot(obj, "Mat_PBR_WoodNeutral")
    # Small curved peeled bark chip base
    add_beveled_box(bm, Vector((0.0, 0.0, -0.042)), Vector((0.180, 0.118, 0.022)), Euler((0.04, -0.05, 0.14)), 0.005, bark, segs=1, smooth=False)
    # 3 sculpted drooping teardrop amber sap globules clinging to chip
    drops = [
        (Vector((-0.028, -0.006, 0.020)), Vector((0.044, 0.040, 0.066)), 91),
        (Vector((0.044, 0.016, 0.006)), Vector((0.034, 0.032, 0.052)), 92),
        (Vector((0.016, -0.030, -0.004)), Vector((0.028, 0.026, 0.042)), 93),
    ]
    for c, sc, sd in drops:
        prev = set(bm.faces)
        add_sculpted_rock(bm, c, sc, sap, subdivisions=2, seed=sd, jitter=0.10, flatten_bottom=False, smooth=True)
        for f in bm.faces:
            if f in prev:
                continue
            for v in f.verts:
                t = max(0.0, (v.co.z - c.z) / max(0.001, sc.z))
                if t > 0.0:
                    shrink = 1.0 - 0.52 * (t ** 1.35)
                    v.co.x = c.x + (v.co.x - c.x) * shrink
                    v.co.y = c.y + (v.co.y - c.y) * shrink


def build_wood_plank(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    bark = mat_slot(obj, "Mat_PBR_BarkPine")
    iron = mat_slot(obj, "Mat_PBR_IronForged")
    # 3 staggered milled lumber boards with beveled edges
    add_beveled_box(bm, Vector((0.0, -0.026, -0.032)), Vector((0.35, 0.088, 0.026)), Euler((0.0, 0.0, 0.03)), 0.004, wood, segs=2, smooth=False)
    add_beveled_box(bm, Vector((0.012, 0.034, -0.032)), Vector((0.34, 0.072, 0.024)), Euler((0.0, 0.0, -0.04)), 0.004, wood, segs=2, smooth=False)
    add_beveled_box(bm, Vector((-0.010, 0.004, 0.002)), Vector((0.33, 0.095, 0.026)), Euler((0.02, -0.02, 0.14)), 0.004, wood, segs=2, smooth=False)
    # Waney bark strip edge
    add_beveled_box(bm, Vector((0.0, -0.070, -0.032)), Vector((0.34, 0.012, 0.022)), Euler((0.0, 0.0, 0.03)), 0.003, bark, segs=1)
    # Subtle iron dowel pegs on top plank
    for x in (-0.115, 0.095):
        add_beveled_box(bm, Vector((x, 0.004, 0.017)), Vector((0.012, 0.012, 0.008)), Euler((0, 0, 0.14)), 0.002, iron, segs=1)


def build_hardwood_plank(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    wood_n = mat_slot(obj, "Mat_PBR_WoodNeutral")
    metal_n = mat_slot(obj, "Mat_PBR_StoneNeutral")
    # 2 thick interlocked tongue-and-groove heavy beams
    add_beveled_box(bm, Vector((0.0, -0.022, -0.024)), Vector((0.36, 0.096, 0.042)), Euler((0, 0, 0.0)), 0.006, wood_n, segs=2, smooth=False)
    add_beveled_box(bm, Vector((0.018, 0.024, 0.024)), Vector((0.34, 0.092, 0.042)), Euler((0, 0, 0.06)), 0.006, wood_n, segs=2, smooth=False)
    # Beveled strapped collar bands
    for x in (-0.105, 0.105):
        add_beveled_box(bm, Vector((x, 0.002, 0.0)), Vector((0.022, 0.150, 0.098)), Euler((0, 0, 0.03)), 0.004, metal_n, segs=1, smooth=False)


# ==============================================================================
# GROUP B: STONES, ORES, MINERALS & GEMS (18)
# ==============================================================================

def build_flint_stone(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    flint = mat_slot(obj, "Mat_PBR_StoneFlint")
    edge = mat_slot(obj, "Mat_PBR_ObsidianGlass")
    add_sculpted_rock(bm, Vector((0.0, 0.0, 0.0)), Vector((0.104, 0.074, 0.048)), flint, subdivisions=2, seed=121, jitter=0.22, smooth=False)
    # Knapped glossy conchoidal flake steps along blade edges
    add_sculpted_rock(bm, Vector((0.052, 0.020, 0.008)), Vector((0.058, 0.036, 0.022)), edge, subdivisions=2, seed=122, jitter=0.25, flatten_bottom=False, smooth=False, rot=Euler((0.2, 0.3, -0.4)))
    add_sculpted_rock(bm, Vector((-0.052, -0.024, -0.006)), Vector((0.048, 0.034, 0.024)), edge, subdivisions=2, seed=123, jitter=0.22, flatten_bottom=False, smooth=False)
    add_beveled_box(bm, Vector((0.006, 0.050, 0.002)), Vector((0.064, 0.022, 0.018)), Euler((0.22, -0.18, 0.14)), 0.004, flint, segs=1, smooth=False)


def build_iron_ore(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    rock = mat_slot(obj, "Mat_PBR_StoneFlint")
    ore = mat_slot(obj, "Mat_PBR_IronOre")
    iron = mat_slot(obj, "Mat_PBR_IronForged")
    add_sculpted_rock(bm, Vector((0.0, 0.0, -0.006)), Vector((0.104, 0.088, 0.080)), rock, subdivisions=2, seed=131, jitter=0.26, smooth=False)
    # Bold angular protruding rust-metallic ore veins (clear silhouette distinct from CopperOre)
    add_beveled_box(bm, Vector((0.046, -0.034, 0.040)), Vector((0.082, 0.052, 0.054)), Euler((0.45, 0.25, 0.62)), 0.008, ore, segs=1, smooth=False)
    add_beveled_box(bm, Vector((-0.048, 0.030, 0.028)), Vector((0.076, 0.054, 0.048)), Euler((-0.3, 0.55, -0.4)), 0.008, ore, segs=1, smooth=False)
    add_beveled_box(bm, Vector((0.002, 0.022, 0.062)), Vector((0.054, 0.036, 0.032)), Euler((0.35, -0.25, 0.4)), 0.006, ore, segs=1, smooth=False)
    add_beveled_box(bm, Vector((0.012, -0.050, -0.006)), Vector((0.048, 0.034, 0.038)), Euler((0.2, -0.4, 0.8)), 0.005, iron, segs=1, smooth=False)


def build_cobblestone(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    st = mat_slot(obj, "Mat_PBR_StoneFlint")
    st_n = mat_slot(obj, "Mat_PBR_StoneNeutral")
    add_sculpted_rock(bm, Vector((-0.042, -0.022, -0.018)), Vector((0.066, 0.056, 0.042)), st, subdivisions=2, seed=141, jitter=0.20, smooth=False)
    add_sculpted_rock(bm, Vector((0.048, -0.014, -0.022)), Vector((0.058, 0.052, 0.040)), st_n, subdivisions=2, seed=142, jitter=0.20, smooth=False)
    add_sculpted_rock(bm, Vector((-0.004, 0.046, -0.020)), Vector((0.060, 0.048, 0.038)), st, subdivisions=2, seed=143, jitter=0.22, smooth=False)
    add_sculpted_rock(bm, Vector((0.006, 0.002, 0.032)), Vector((0.056, 0.048, 0.036)), st_n, subdivisions=1, seed=144, jitter=0.24, smooth=False)


def build_limestone(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    st_n = mat_slot(obj, "Mat_PBR_StoneNeutral")
    seam = mat_slot(obj, "Mat_PBR_StoneFlint")
    # Stepped sedimentary horizontal strata slabs with crisp mineral seams
    layers = [
        (Vector((0.0, 0.0, -0.048)), Vector((0.204, 0.148, 0.034)), Euler((0, 0, 0.05)), st_n),
        (Vector((0.006, -0.004, -0.030)), Vector((0.184, 0.132, 0.010)), Euler((0, 0, 0.01)), seam),
        (Vector((0.012, -0.008, -0.014)), Vector((0.176, 0.128, 0.028)), Euler((0.02, -0.01, -0.04)), st_n),
        (Vector((-0.002, 0.002, 0.003)), Vector((0.158, 0.116, 0.010)), Euler((0, 0, 0.05)), seam),
        (Vector((-0.010, 0.008, 0.018)), Vector((0.152, 0.112, 0.026)), Euler((-0.01, 0.02, 0.09)), st_n),
        (Vector((0.004, -0.004, 0.042)), Vector((0.118, 0.088, 0.024)), Euler((0.02, 0.02, -0.06)), st_n),
    ]
    for c, sz, rot, m in layers:
        add_beveled_box(bm, c, sz, rot, 0.006, m, segs=1, smooth=False)


def build_granite(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    st_n = mat_slot(obj, "Mat_PBR_StoneNeutral")
    st_d = mat_slot(obj, "Mat_PBR_StoneFlint")
    mica = mat_slot(obj, "Mat_PBR_CrystalGem")
    add_sculpted_rock(bm, Vector((0.0, 0.0, 0.0)), Vector((0.105, 0.088, 0.078)), st_n, subdivisions=2, seed=161, jitter=0.22, smooth=False)
    add_beveled_box(bm, Vector((0.048, -0.038, 0.024)), Vector((0.044, 0.034, 0.038)), Euler((0.4, 0.2, 0.5)), 0.005, st_d, segs=1, smooth=False)
    add_beveled_box(bm, Vector((-0.046, 0.034, 0.028)), Vector((0.040, 0.030, 0.034)), Euler((-0.2, 0.5, -0.3)), 0.005, st_d, segs=1, smooth=False)
    # Mica crystal glints
    for c in [Vector((0.020, 0.052, 0.038)), Vector((-0.028, -0.048, 0.034))]:
        add_beveled_box(bm, c, Vector((0.026, 0.020, 0.018)), Euler((0.5, 0.6, 0.3)), 0.003, mica, segs=1, smooth=False)


def build_basalt(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    flint = mat_slot(obj, "Mat_PBR_StoneFlint")
    dark = mat_slot(obj, "Mat_PBR_MeatBurnt")
    # 7 interlocking hexagonal volcanic columns with beveled caps (Giant's Causeway silhouette)
    cols = [
        (0.0, 0.0, 0.168, 0.038, flint),
        (0.054, -0.026, 0.132, 0.034, dark),
        (-0.052, -0.022, 0.144, 0.035, flint),
        (0.030, 0.050, 0.114, 0.032, flint),
        (-0.036, 0.046, 0.098, 0.030, dark),
        (0.068, 0.024, 0.078, 0.026, flint),
        (-0.014, -0.058, 0.086, 0.028, dark),
    ]
    for i, (x, y, h, r, m) in enumerate(cols):
        add_prism_crystal(bm, Vector((x, y, -0.080)), Vector((x * 0.12, y * 0.12, 1.0)), h, r, 6, m, tip_ratio=0.10, taper=0.96, twist=0.25 * i)
        # Beveled fractured cap collar for crisp specular rims
        add_prism_crystal(bm, Vector((x, y, -0.080 + h * 0.80)), Vector((x * 0.12, y * 0.12, 1.0)), h * 0.16, r * 1.04, 6, flint, tip_ratio=0.22, taper=0.88, twist=0.25 * i)


def build_obsidian(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    obs = mat_slot(obj, "Mat_PBR_ObsidianGlass")
    crust = mat_slot(obj, "Mat_PBR_StoneFlint")
    add_sculpted_rock(bm, Vector((0.0, 0.0, -0.048)), Vector((0.102, 0.086, 0.038)), crust, subdivisions=2, seed=181, jitter=0.26, smooth=False)
    shards = [
        (Vector((0.0, 0.0, -0.036)), Vector((0.05, 0.08, 1.0)), 0.172, 0.038),
        (Vector((-0.042, -0.018, -0.034)), Vector((-0.38, -0.14, 0.91)), 0.138, 0.028),
        (Vector((0.044, -0.022, -0.034)), Vector((0.40, -0.18, 0.90)), 0.130, 0.026),
        (Vector((-0.024, 0.038, -0.036)), Vector((-0.24, 0.36, 0.90)), 0.114, 0.023),
        (Vector((0.028, 0.034, -0.036)), Vector((0.30, 0.28, 0.91)), 0.104, 0.021),
        (Vector((0.008, -0.044, -0.038)), Vector((0.08, -0.52, 0.85)), 0.094, 0.020),
        (Vector((-0.056, 0.014, -0.038)), Vector((-0.55, 0.20, 0.81)), 0.088, 0.018),
    ]
    for i, (bp, d, ln, r) in enumerate(shards):
        add_prism_crystal(bm, bp, d, ln, r, 6 if i == 0 else 4, obs, tip_ratio=0.45, taper=0.78, twist=0.4 * i)


def build_clay(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    st_n = mat_slot(obj, "Mat_PBR_StoneNeutral")
    seam = mat_slot(obj, "Mat_PBR_StoneFlint")
    add_sculpted_rock(bm, Vector((-0.034, -0.016, -0.024)), Vector((0.072, 0.064, 0.042)), st_n, subdivisions=2, seed=191, jitter=0.18, smooth=True)
    add_sculpted_rock(bm, Vector((0.044, 0.014, -0.026)), Vector((0.062, 0.056, 0.038)), st_n, subdivisions=2, seed=192, jitter=0.18, smooth=True)
    add_sculpted_rock(bm, Vector((0.002, 0.004, 0.026)), Vector((0.058, 0.052, 0.038)), st_n, subdivisions=2, seed=193, jitter=0.20, flatten_bottom=False, smooth=True)
    add_sculpted_rock(bm, Vector((-0.004, -0.036, -0.036)), Vector((0.032, 0.026, 0.018)), seam, subdivisions=1, seed=194, jitter=0.20, smooth=True)


def build_sand_pile(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    st_n = mat_slot(obj, "Mat_PBR_StoneNeutral")
    peb = mat_slot(obj, "Mat_PBR_CrystalGem")
    # Wind-rippled asymmetrical mound
    prev = set(bm.faces)
    res = bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=22, radius1=0.118, radius2=0.012, depth=0.108)
    for v in res["verts"]:
        t = (v.co.z + 0.054) / 0.108
        bulge = 1.0 + 0.22 * math.sin(t * math.pi)
        ang = math.atan2(v.co.y, v.co.x)
        ripple = 1.0 + 0.09 * math.sin(ang * 3.0 + t * 6.0)
        v.co.x = v.co.x * bulge * ripple + t * 0.014
        v.co.y = v.co.y * 0.90 * bulge * ripple - t * 0.006
        if v.co.z > 0.044:
            v.co.z -= 0.008
    for f in bm.faces:
        if f not in prev:
            f.material_index = st_n
            f.smooth = True
    # Clustered quartz sand pebbles at base (no stray floating dot)
    pebbles = [
        (Vector((-0.068, -0.042, -0.040)), Vector((0.022, 0.018, 0.014)), 201),
        (Vector((0.062, -0.036, -0.042)), Vector((0.020, 0.016, 0.013)), 202),
        (Vector((0.020, 0.062, -0.038)), Vector((0.018, 0.016, 0.012)), 203),
        (Vector((-0.028, 0.058, -0.042)), Vector((0.016, 0.014, 0.011)), 204),
    ]
    for c, sc, sd in pebbles:
        add_sculpted_rock(bm, c, sc, peb, subdivisions=1, seed=sd, smooth=False)


def build_coal(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    burnt = mat_slot(obj, "Mat_PBR_MeatBurnt")
    sheen = mat_slot(obj, "Mat_PBR_IronForged")
    slate = mat_slot(obj, "Mat_PBR_StoneFlint")
    add_sculpted_rock(bm, Vector((-0.036, -0.018, -0.016)), Vector((0.072, 0.062, 0.048)), burnt, subdivisions=1, seed=211, jitter=0.28, smooth=False)
    add_sculpted_rock(bm, Vector((0.044, 0.010, -0.018)), Vector((0.066, 0.056, 0.044)), sheen, subdivisions=1, seed=212, jitter=0.26, smooth=False)
    add_sculpted_rock(bm, Vector((0.002, 0.008, 0.030)), Vector((0.058, 0.052, 0.040)), slate, subdivisions=1, seed=213, jitter=0.26, smooth=False)
    # Crisp lighter slate bevel cleavage edges so icon stays well above luma 0.07
    add_beveled_box(bm, Vector((-0.030, -0.014, 0.020)), Vector((0.048, 0.028, 0.014)), Euler((0.3, 0.2, 0.6)), 0.003, slate, segs=1, smooth=False)
    add_beveled_box(bm, Vector((0.038, 0.014, 0.016)), Vector((0.042, 0.026, 0.014)), Euler((-0.25, 0.35, -0.4)), 0.003, slate, segs=1, smooth=False)


def build_copper_ore(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    rock = mat_slot(obj, "Mat_PBR_StoneFlint")
    copper = mat_slot(obj, "Mat_PBR_MetalCopper")
    patina = mat_slot(obj, "Mat_PBR_LeafSage")
    add_sculpted_rock(bm, Vector((0.0, 0.0, -0.006)), Vector((0.102, 0.088, 0.078)), rock, subdivisions=2, seed=221, jitter=0.24, smooth=False)
    add_beveled_box(bm, Vector((0.044, -0.034, 0.032)), Vector((0.068, 0.048, 0.044)), Euler((0.4, 0.3, 0.5)), 0.006, copper, segs=1, smooth=False)
    add_beveled_box(bm, Vector((-0.048, 0.026, 0.022)), Vector((0.062, 0.046, 0.042)), Euler((-0.3, 0.5, -0.2)), 0.006, copper, segs=1, smooth=False)
    # Oxidized malachite patches
    add_sculpted_rock(bm, Vector((0.008, 0.046, 0.038)), Vector((0.040, 0.030, 0.024)), patina, subdivisions=1, seed=222, smooth=False)
    add_sculpted_rock(bm, Vector((-0.018, -0.046, -0.014)), Vector((0.032, 0.026, 0.022)), patina, subdivisions=1, seed=223, smooth=False)


def build_silver_ore(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    rock = mat_slot(obj, "Mat_PBR_StoneFlint")
    silver = mat_slot(obj, "Mat_PBR_MetalSilver")
    steel = mat_slot(obj, "Mat_PBR_MetalSteel")
    add_sculpted_rock(bm, Vector((0.0, 0.0, -0.008)), Vector((0.100, 0.084, 0.078)), rock, subdivisions=2, seed=231, jitter=0.25, smooth=False)
    add_prism_crystal(bm, Vector((0.022, -0.028, 0.014)), Vector((0.48, -0.42, 0.77)), 0.086, 0.026, 5, silver, tip_ratio=0.35)
    add_prism_crystal(bm, Vector((-0.032, 0.016, 0.010)), Vector((-0.55, 0.28, 0.78)), 0.082, 0.024, 5, silver, tip_ratio=0.32)
    add_beveled_box(bm, Vector((0.004, 0.036, 0.024)), Vector((0.046, 0.030, 0.034)), Euler((0.3, -0.4, 0.7)), 0.005, steel, segs=1, smooth=False)


def build_gold_ore(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    rock = mat_slot(obj, "Mat_PBR_StoneFlint")
    gold = mat_slot(obj, "Mat_PBR_MetalGold")
    bronze = mat_slot(obj, "Mat_PBR_MetalBronze")
    add_sculpted_rock(bm, Vector((0.0, 0.0, -0.006)), Vector((0.102, 0.086, 0.078)), rock, subdivisions=2, seed=241, jitter=0.25, smooth=False)
    # Bright raw gold nuggets & angular veins
    add_sculpted_rock(bm, Vector((0.042, -0.034, 0.036)), Vector((0.042, 0.034, 0.032)), gold, subdivisions=1, seed=242, jitter=0.28, smooth=False)
    add_sculpted_rock(bm, Vector((-0.044, 0.022, 0.030)), Vector((0.040, 0.032, 0.030)), gold, subdivisions=1, seed=243, jitter=0.26, smooth=False)
    add_beveled_box(bm, Vector((0.002, 0.016, 0.058)), Vector((0.046, 0.030, 0.028)), Euler((0.45, 0.25, -0.4)), 0.005, gold, segs=1, smooth=False)
    add_beveled_box(bm, Vector((-0.008, -0.052, -0.008)), Vector((0.038, 0.028, 0.028)), Euler((0.2, 0.4, 0.5)), 0.005, bronze, segs=1, smooth=False)


def build_sulfur(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    crys = mat_slot(obj, "Mat_PBR_CrystalGem")
    crust = mat_slot(obj, "Mat_PBR_StoneNeutral")
    add_sculpted_rock(bm, Vector((0.0, 0.0, -0.042)), Vector((0.098, 0.082, 0.038)), crust, subdivisions=1, seed=251, jitter=0.24, smooth=False)
    plates = [
        (Vector((0.0, 0.0, -0.028)), Euler((0.1, -0.08, 0.2)), Vector((0.068, 0.046, 0.112))),
        (Vector((-0.042, -0.014, -0.024)), Euler((-0.25, -0.35, 0.6)), Vector((0.052, 0.036, 0.086))),
        (Vector((0.040, 0.016, -0.024)), Euler((0.22, 0.36, -0.5)), Vector((0.048, 0.034, 0.078))),
        (Vector((0.012, -0.040, -0.026)), Euler((0.35, 0.05, 0.15)), Vector((0.042, 0.030, 0.068))),
    ]
    for c, rot, sz in plates:
        add_beveled_box(bm, c + Vector((0, 0, sz.z * 0.45)), sz, rot, 0.008, crys, segs=1, smooth=False)


def build_salt_crystal(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    crys = mat_slot(obj, "Mat_PBR_CrystalGem")
    pan = mat_slot(obj, "Mat_PBR_StoneNeutral")
    add_beveled_box(bm, Vector((0.0, 0.0, -0.046)), Vector((0.165, 0.135, 0.028)), Euler((0, 0, 0.15)), 0.006, pan, segs=1, smooth=False)
    # Interlocking stepped cubic halite crystal cluster
    cubes = [
        (Vector((-0.012, -0.006, 0.010)), Vector((0.082, 0.082, 0.082)), Euler((0.08, 0.10, 0.35))),
        (Vector((0.048, 0.026, -0.004)), Vector((0.058, 0.058, 0.058)), Euler((-0.14, 0.18, -0.45))),
        (Vector((-0.048, 0.032, -0.010)), Vector((0.048, 0.048, 0.048)), Euler((0.20, -0.15, 0.72))),
        (Vector((0.028, -0.042, -0.012)), Vector((0.046, 0.046, 0.046)), Euler((0.15, 0.22, 0.12))),
    ]
    for c, sz, rot in cubes:
        add_beveled_box(bm, c, sz, rot, 0.005, crys, segs=1, smooth=False)


def build_quartz(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    crys = mat_slot(obj, "Mat_PBR_CrystalGem")
    matrix = mat_slot(obj, "Mat_PBR_StoneFlint")
    add_sculpted_rock(bm, Vector((0.0, 0.0, -0.050)), Vector((0.095, 0.080, 0.034)), matrix, subdivisions=1, seed=271, jitter=0.25, smooth=False)
    spires = [
        (Vector((0.0, 0.0, -0.038)), Vector((0.04, 0.04, 1.0)), 0.155, 0.028),
        (Vector((-0.032, -0.012, -0.036)), Vector((-0.42, -0.16, 0.89)), 0.124, 0.022),
        (Vector((0.036, -0.016, -0.036)), Vector((0.44, -0.20, 0.88)), 0.118, 0.021),
        (Vector((-0.018, 0.032, -0.036)), Vector((-0.24, 0.44, 0.86)), 0.105, 0.019),
        (Vector((0.022, 0.028, -0.036)), Vector((0.30, 0.38, 0.87)), 0.098, 0.018),
        (Vector((0.0, -0.036, -0.036)), Vector((0.02, -0.52, 0.85)), 0.088, 0.017),
    ]
    for i, (bp, d, ln, r) in enumerate(spires):
        add_prism_crystal(bm, bp, d, ln, r, 6, crys, tip_ratio=0.30, taper=0.90, twist=0.2 * i)


def build_emerald_gem(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    gem = mat_slot(obj, "Mat_PBR_CrystalGem")
    dark = mat_slot(obj, "Mat_PBR_ObsidianGlass")
    # Hero multi-step octagonal emerald cut gemstone
    rot = Euler((0.28, -0.18, 0.35)).to_matrix()
    rings = [
        (-0.058, 0.016, 0.012, dark),
        (-0.040, 0.044, 0.032, gem),
        (-0.018, 0.066, 0.048, gem),
        (0.008, 0.072, 0.052, gem),
        (0.028, 0.060, 0.044, gem),
        (0.046, 0.044, 0.030, gem),
    ]
    vrings = []
    for z, rx, ry, _ in rings:
        ring = []
        for s in range(10):
            a = (s / 10.0) * math.tau + math.pi / 10.0
            p = rot @ Vector((math.cos(a) * rx, math.sin(a) * ry, z))
            ring.append(bm.verts.new(p))
        vrings.append(ring)
    for i in range(len(vrings) - 1):
        for s in range(10):
            sn = (s + 1) % 10
            f = bm.faces.new((vrings[i][s], vrings[i][sn], vrings[i + 1][sn], vrings[i + 1][s]))
            f.material_index = gem if (i != 0 or s % 2 == 0) else dark
            f.smooth = False
    f_bot = bm.faces.new(list(reversed(vrings[0])))
    f_bot.material_index = dark
    f_top = bm.faces.new(vrings[-1])
    f_top.material_index = gem
    # Two secondary crystal shards anchored snugly into the emerald base
    add_prism_crystal(bm, Vector((0.042, -0.018, -0.042)), Vector((0.46, -0.14, 0.87)), 0.072, 0.018, 6, dark, tip_ratio=0.36)
    add_prism_crystal(bm, Vector((-0.040, 0.016, -0.044)), Vector((-0.46, 0.16, 0.87)), 0.062, 0.016, 6, gem, tip_ratio=0.36)


def build_ruby_gem(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    gem = mat_slot(obj, "Mat_PBR_CrystalGem")
    dark = mat_slot(obj, "Mat_PBR_ObsidianGlass")
    # Brilliant-cut multi-tier faceted ruby (crisp pavilion + girdle + double crown + table)
    rot = Euler((0.24, 0.20, -0.24)).to_matrix()
    rings = [
        (-0.070, 0.010, 0.009),
        (-0.044, 0.044, 0.038),
        (-0.012, 0.068, 0.058),
        (0.008, 0.072, 0.062),
        (0.028, 0.058, 0.050),
        (0.048, 0.040, 0.034),
    ]
    vrings = []
    for z, rx, ry in rings:
        ring = []
        for s in range(12):
            a = (s / 12.0) * math.tau + (0.08 if len(vrings) % 2 == 1 else 0.0)
            ring.append(bm.verts.new(rot @ Vector((math.cos(a) * rx, math.sin(a) * ry, z))))
        vrings.append(ring)
    for i in range(len(vrings) - 1):
        for s in range(12):
            sn = (s + 1) % 12
            f = bm.faces.new((vrings[i][s], vrings[i][sn], vrings[i + 1][sn], vrings[i + 1][s]))
            f.material_index = gem if (i >= 2 or s % 2 == 0) else dark
            f.smooth = False
    f_bot = bm.faces.new(list(reversed(vrings[0])))
    f_bot.material_index = dark
    f_tbl = bm.faces.new(vrings[-1])
    f_tbl.material_index = gem
    # Small secondary corundum shard tucked cleanly into base (no floating!)
    add_prism_crystal(bm, Vector((-0.038, -0.020, -0.038)), Vector((-0.44, -0.24, 0.86)), 0.064, 0.018, 6, dark, tip_ratio=0.38)


# ==============================================================================
# GROUP C: SMELTED INGOTS & FASTENERS (7)
# ==============================================================================

def build_iron_ingot(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    iron = mat_slot(obj, "Mat_PBR_IronForged")
    steel = mat_slot(obj, "Mat_PBR_MetalSteel")
    add_trapezoid_ingot(bm, Vector((0.0, 0.0, 0.0)), Euler((0, 0, 0)), 0.228, 0.106, 0.190, 0.080, 0.064, iron, steel, bevel=0.006, inset_depth=0.010)
    # Forged end-lug notches & raised center stamp plate
    add_beveled_box(bm, Vector((0.0, 0.0, 0.024)), Vector((0.092, 0.036, 0.012)), Euler((0, 0, 0)), 0.003, steel, segs=1, smooth=False)
    for x in (-0.098, 0.098):
        add_beveled_box(bm, Vector((x, 0.0, -0.004)), Vector((0.022, 0.056, 0.034)), Euler((0, 0, 0)), 0.003, iron, segs=1, smooth=False)


def build_copper_ingot(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    cop = mat_slot(obj, "Mat_PBR_MetalCopper")
    brz = mat_slot(obj, "Mat_PBR_MetalBronze")
    add_trapezoid_ingot(bm, Vector((-0.010, -0.014, -0.022)), Euler((0, 0, -0.08)), 0.215, 0.092, 0.180, 0.070, 0.046, cop, brz, bevel=0.005, inset_depth=0.007)
    add_trapezoid_ingot(bm, Vector((0.014, 0.014, 0.022)), Euler((0, 0, 0.22)), 0.205, 0.086, 0.172, 0.066, 0.044, cop, brz, bevel=0.005, inset_depth=0.007)


def build_bronze_ingot(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    brz = mat_slot(obj, "Mat_PBR_MetalBronze")
    cop = mat_slot(obj, "Mat_PBR_MetalCopper")
    add_trapezoid_ingot(bm, Vector((0.0, 0.0, -0.004)), Euler((0, 0, 0)), 0.232, 0.114, 0.194, 0.086, 0.058, brz, cop, bevel=0.006, inset_depth=0.008)
    # Notched side ribs & inlaid top ridge
    for x in (-0.060, 0.060):
        add_beveled_box(bm, Vector((x, 0.0, -0.004)), Vector((0.014, 0.112, 0.050)), Euler((0, 0, 0)), 0.003, cop, segs=1, smooth=False)
    add_beveled_box(bm, Vector((0.0, 0.0, 0.024)), Vector((0.125, 0.016, 0.010)), Euler((0, 0, 0)), 0.002, cop, segs=1, smooth=False)


def build_steel_ingot(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    steel = mat_slot(obj, "Mat_PBR_MetalSteel")
    iron = mat_slot(obj, "Mat_PBR_IronForged")
    add_trapezoid_ingot(bm, Vector((0.0, 0.0, 0.0)), Euler((0, 0, 0)), 0.230, 0.098, 0.200, 0.078, 0.058, steel, iron, bevel=0.005, inset_depth=0.006)
    # Twin parallel forged fuller ribs on top + dark recessed side channels
    add_beveled_box(bm, Vector((0.0, -0.016, 0.029)), Vector((0.160, 0.012, 0.009)), Euler((0, 0, 0)), 0.002, steel, segs=1, smooth=False)
    add_beveled_box(bm, Vector((0.0, 0.016, 0.029)), Vector((0.160, 0.012, 0.009)), Euler((0, 0, 0)), 0.002, steel, segs=1, smooth=False)
    add_beveled_box(bm, Vector((0.0, -0.047, 0.0)), Vector((0.165, 0.010, 0.018)), Euler((0, 0, 0)), 0.002, iron, segs=1, smooth=False)
    add_beveled_box(bm, Vector((0.0, 0.047, 0.0)), Vector((0.165, 0.010, 0.018)), Euler((0, 0, 0)), 0.002, iron, segs=1, smooth=False)


def build_silver_ingot(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    sil = mat_slot(obj, "Mat_PBR_MetalSilver")
    steel = mat_slot(obj, "Mat_PBR_MetalSteel")
    add_trapezoid_ingot(bm, Vector((-0.020, -0.024, -0.018)), Euler((0, 0, -0.06)), 0.215, 0.078, 0.186, 0.058, 0.044, sil, steel, bevel=0.005, inset_depth=0.006)
    add_trapezoid_ingot(bm, Vector((0.020, 0.024, 0.018)), Euler((0, 0, 0.16)), 0.205, 0.074, 0.178, 0.054, 0.042, sil, steel, bevel=0.005, inset_depth=0.006)


def build_gold_ingot(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    gold = mat_slot(obj, "Mat_PBR_MetalGold")
    brz = mat_slot(obj, "Mat_PBR_MetalBronze")
    add_trapezoid_ingot(bm, Vector((0.0, 0.0, -0.006)), Euler((0, 0, 0)), 0.232, 0.108, 0.194, 0.082, 0.058, gold, brz, bevel=0.006, inset_depth=0.009)
    # Ornate stepped upper bullion tier
    add_trapezoid_ingot(bm, Vector((0.0, 0.0, 0.028)), Euler((0, 0, 0)), 0.155, 0.064, 0.132, 0.050, 0.020, gold, brz, bevel=0.004, inset_depth=0.005)


def build_iron_nails(obj: bpy.types.Object, bm: bmesh.types.BMesh) -> None:
    wood = mat_slot(obj, "Mat_PBR_WoodTimber")
    bark = mat_slot(obj, "Mat_PBR_BarkPine")
    iron = mat_slot(obj, "Mat_PBR_IronForged")
    steel = mat_slot(obj, "Mat_PBR_MetalSteel")
    # Open shallow wooden carpentry tray box
    add_beveled_box(bm, Vector((0.0, 0.0, -0.036)), Vector((0.200, 0.150, 0.014)), Euler((0, 0, 0)), 0.003, wood, segs=1, smooth=False)
    add_beveled_box(bm, Vector((0.0, -0.068, -0.006)), Vector((0.200, 0.014, 0.052)), Euler((0, 0, 0)), 0.003, wood, segs=1, smooth=False)
    add_beveled_box(bm, Vector((0.0, 0.068, -0.006)), Vector((0.200, 0.014, 0.052)), Euler((0, 0, 0)), 0.003, wood, segs=1, smooth=False)
    add_beveled_box(bm, Vector((-0.093, 0.0, -0.006)), Vector((0.014, 0.136, 0.052)), Euler((0, 0, 0)), 0.003, bark, segs=1, smooth=False)
    add_beveled_box(bm, Vector((0.093, 0.0, -0.006)), Vector((0.014, 0.136, 0.052)), Euler((0, 0, 0)), 0.003, bark, segs=1, smooth=False)

    # 12 distinct tapered square-head forged iron nails inside (a couple angled over the rim)
    nail_poses = [
        (Vector((-0.055, -0.028, -0.012)), Euler((0.08, 1.48, 0.25))),
        (Vector((-0.035, 0.018, -0.010)), Euler((-0.12, 1.52, -0.35))),
        (Vector((-0.010, -0.036, -0.008)), Euler((0.18, 1.45, 0.62))),
        (Vector((0.018, 0.028, -0.012)), Euler((-0.08, 1.50, -0.18))),
        (Vector((0.042, -0.014, -0.008)), Euler((0.15, 1.44, 0.42))),
        (Vector((-0.060, 0.034, -0.006)), Euler((-0.20, 1.40, 0.85))),
        (Vector((0.002, 0.002, 0.006)), Euler((0.28, 1.38, -0.58))),
        (Vector((-0.024, -0.008, 0.010)), Euler((-0.34, 1.42, 0.18))),
        (Vector((0.034, 0.006, 0.008)), Euler((0.24, 1.35, -0.78))),
        (Vector((0.062, -0.032, 0.014)), Euler((-0.42, 1.25, 0.32))),
        (Vector((-0.016, 0.048, 0.026)), Euler((0.55, 1.05, 0.48))),  # Leaning against back rim
        (Vector((0.052, -0.048, 0.028)), Euler((-0.48, 0.98, -0.42))),  # Leaning against front-right rim
    ]
    for pos, rot in nail_poses:
        rm = rot.to_matrix()
        add_prism_crystal(bm, pos - rm @ Vector((0, 0, 0.042)), rm @ Vector((0, 0, 1)), 0.084, 0.0062, 4, iron, tip_ratio=0.22, taper=0.72)
        add_beveled_box(bm, pos + rm @ Vector((0, 0, 0.043)), Vector((0.018, 0.018, 0.006)), rot, 0.0015, steel, segs=1, smooth=False)


BUILDERS = {
    # Group A — Woods & Forest Byproducts (11)
    "WoodLog": build_wood_log,
    "StickBundle": build_stick_bundle,
    "PlantFiber": build_plant_fiber,
    "OakLog": build_oak_log,
    "BirchLog": build_birch_log,
    "CedarLog": build_cedar_log,
    "Driftwood": build_driftwood,
    "Charcoal": build_charcoal,
    "TreeResin": build_tree_resin,
    "WoodPlank": build_wood_plank,
    "HardwoodPlank": build_hardwood_plank,
    # Group B — Stones, Ores, Minerals & Gems (18)
    "FlintStone": build_flint_stone,
    "IronOre": build_iron_ore,
    "Cobblestone": build_cobblestone,
    "Limestone": build_limestone,
    "Granite": build_granite,
    "Basalt": build_basalt,
    "Obsidian": build_obsidian,
    "Clay": build_clay,
    "SandPile": build_sand_pile,
    "Coal": build_coal,
    "CopperOre": build_copper_ore,
    "SilverOre": build_silver_ore,
    "GoldOre": build_gold_ore,
    "Sulfur": build_sulfur,
    "SaltCrystal": build_salt_crystal,
    "Quartz": build_quartz,
    "EmeraldGem": build_emerald_gem,
    "RubyGem": build_ruby_gem,
    # Group C — Smelted Ingots & Fasteners (7)
    "IronIngot": build_iron_ingot,
    "CopperIngot": build_copper_ingot,
    "BronzeIngot": build_bronze_ingot,
    "SteelIngot": build_steel_ingot,
    "SilverIngot": build_silver_ingot,
    "GoldIngot": build_gold_ingot,
    "IronNails": build_iron_nails,
}


def finalize_and_export(obj: bpy.types.Object, bm: bmesh.types.BMesh, item_id: str) -> tuple[int, int, tuple[float, float, float]]:
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.normal_update()

    # Center bounding box cleanly at origin (0, 0, 0)
    xs = [v.co.x for v in bm.verts]
    ys = [v.co.y for v in bm.verts]
    zs = [v.co.z for v in bm.verts]
    cx = (min(xs) + max(xs)) * 0.5
    cy = (min(ys) + max(ys)) * 0.5
    cz = (min(zs) + max(zs)) * 0.5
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


def apply_preview_tints_for_showcase(objs: list[tuple[str, bpy.types.Object]]) -> None:
    """Apply runtime Unity visualTint copies ONLY after FBX export so the contact sheet matches in-game colors."""
    for item_id, obj in objs:
        tint = ITEM_PREVIEW_TINTS.get(item_id)
        if tint is None:
            continue
        for i, src_mat in enumerate(obj.data.materials):
            if src_mat is None or src_mat.name not in MAT_SPECS:
                continue
            tex_prefix, base_tint, rough, metal = MAT_SPECS[src_mat.name]
            mul_tint = (
                base_tint[0] * tint[0],
                base_tint[1] * tint[1],
                base_tint[2] * tint[2],
                1.0,
            )
            preview_name = f"Preview_{item_id}_{src_mat.name}"
            pmat = bpy.data.materials.get(preview_name)
            if pmat is None:
                pmat = build_blender_mat(preview_name, tex_prefix, mul_tint, rough, metal)
            obj.data.materials[i] = pmat


def main() -> int:
    reset_scene()
    objs: list[tuple[str, bpy.types.Object]] = []
    cols = 6

    for item_id, fn in BUILDERS.items():
        mesh = bpy.data.meshes.new(f"Mesh_PROP_{item_id}")
        obj = bpy.data.objects.new(f"PROP_{item_id}", mesh)
        bpy.context.collection.objects.link(obj)
        bm = bmesh.new()
        fn(obj, bm)
        tris, mats, dims = finalize_and_export(obj, bm, item_id)
        print(f"[Batch2] {item_id:15s} | tris={tris:4d} | mats={mats} | size=({dims[0]:.3f}, {dims[1]:.3f}, {dims[2]:.3f})m")
        objs.append((item_id, obj))

    # Arrange 6x6 showcase grid rotated slightly toward camera so top & front facets read cleanly
    for idx, (item_id, obj) in enumerate(objs):
        r = idx // cols
        c = idx % cols
        obj.location = ((c - 2.5) * 0.44, 0.0, (2.5 - r) * 0.34)
        obj.rotation_euler = Euler((math.radians(32.0), math.radians(-10.0), math.radians(24.0)))

    apply_preview_tints_for_showcase(objs)

    os.makedirs(BLEND_OUT, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_OUT, "PROPS_Batch2_Resources.blend"))

    # Render 1920x1440 EEVEE showcase contact sheet with 3-point lighting
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1920
    scene.render.resolution_y = 1440
    scene.render.image_settings.file_format = "PNG"

    world = bpy.data.worlds.new("Batch2World")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.11, 0.14, 0.19, 1.0)
        bg.inputs["Strength"].default_value = 0.85

    def add_area_light(name: str, loc: tuple[float, float, float], energy: float, size: float, color: tuple[float, float, float]) -> None:
        ld = bpy.data.lights.new(name, type="AREA")
        ld.energy = energy
        ld.size = size
        ld.color = color
        lo = bpy.data.objects.new(name, ld)
        bpy.context.collection.objects.link(lo)
        lo.location = loc
        lo.rotation_euler = (Vector((0, 0, 0)) - lo.location).to_track_quat("-Z", "Y").to_euler()

    add_area_light("KeyLight", (-2.2, -3.6, 2.8), 680.0, 3.2, (1.0, 0.96, 0.90))
    add_area_light("FillLight", (2.8, -3.0, 1.2), 260.0, 3.8, (0.76, 0.86, 1.0))
    add_area_light("RimLight", (0.2, 2.8, 2.6), 420.0, 4.0, (0.78, 0.90, 1.0))

    cam_data = bpy.data.cameras.new("Batch2Cam")
    cam_data.lens = 45.0
    cam = bpy.data.objects.new("Batch2Cam", cam_data)
    bpy.context.collection.objects.link(cam)
    cam.location = (0.0, -3.85, 0.35)
    cam.rotation_euler = (Vector((0.0, 0.0, 0.0)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam

    sheet_path = os.path.join(PREVIEW_DIR, "blender_props_batch2_sheet.png")
    scene.render.filepath = sheet_path
    bpy.ops.render.render(write_still=True)

    print(f"[PropsBatch2Build] Exported {len(objs)} Batch 2 FBX files to {ART_OUT} and rendered {sheet_path}.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
