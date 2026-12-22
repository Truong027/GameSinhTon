#!/usr/bin/env python3
"""Build realistic human 3P & FP Arms FBX assets for EmberIsle using MPFB2 (CC0) in Blender 5.3.

Outputs:
  - e:/GameNew/ArtSource/Blender/CHAR_Survivor_Master.blend
  - e:/GameNew/ArtSource/Blender/CHAR_Survivor_FPArms.blend
  - e:/GameNew/EmberIsle_Unity/Assets/_Project/Art/Meshes/Character/CHAR_Survivor_Master.fbx
  - e:/GameNew/EmberIsle_Unity/Assets/_Project/Art/Meshes/Character/CHAR_Survivor_FPArms.fbx
  - Preview renders into EMBERISLE_BLENDER_PREVIEW_DIR
"""

from __future__ import annotations

import math
import os
import bpy
import bmesh
from mathutils import Euler, Matrix, Quaternion, Vector

from bl_ext.blender_org.mpfb.services.humanservice import HumanService
from bl_ext.blender_org.mpfb.services.targetservice import TargetService


TEX_DIR = r"E:\GameNew\EmberIsle_Unity\Assets\_Project\Art\Textures\PBR"
ART_OUT = r"E:\GameNew\EmberIsle_Unity\Assets\_Project\Art\Meshes\Character"
BLEND_OUT = r"E:\GameNew\ArtSource\Blender"
PREVIEW_DIR = os.environ.get(
    "EMBERISLE_BLENDER_PREVIEW_DIR",
    r"E:\GameNew\.local_scratch\blender_previews",
)

BONE_RENAME = {
    "Root": "Root",
    "pelvis": "Hips",
    "spine_01": "Spine",
    "spine_02": "Chest",
    "spine_03": "UpperChest",
    "neck_01": "Neck",
    "head": "Head",
    "clavicle_l": "LeftShoulder",
    "upperarm_l": "LeftUpperArm",
    "lowerarm_l": "LeftLowerArm",
    "hand_l": "LeftHand",
    "thumb_01_l": "LeftThumbProximal",
    "thumb_02_l": "LeftThumbIntermediate",
    "thumb_03_l": "LeftThumbDistal",
    "index_01_l": "LeftIndexProximal",
    "index_02_l": "LeftIndexIntermediate",
    "index_03_l": "LeftIndexDistal",
    "middle_01_l": "LeftMiddleProximal",
    "middle_02_l": "LeftMiddleIntermediate",
    "middle_03_l": "LeftMiddleDistal",
    "ring_01_l": "LeftRingProximal",
    "ring_02_l": "LeftRingIntermediate",
    "ring_03_l": "LeftRingDistal",
    "pinky_01_l": "LeftLittleProximal",
    "pinky_02_l": "LeftLittleIntermediate",
    "pinky_03_l": "LeftLittleDistal",
    "clavicle_r": "RightShoulder",
    "upperarm_r": "RightUpperArm",
    "lowerarm_r": "RightLowerArm",
    "hand_r": "RightHand",
    "thumb_01_r": "RightThumbProximal",
    "thumb_02_r": "RightThumbIntermediate",
    "thumb_03_r": "RightThumbDistal",
    "index_01_r": "RightIndexProximal",
    "index_02_r": "RightIndexIntermediate",
    "index_03_r": "RightIndexDistal",
    "middle_01_r": "RightMiddleProximal",
    "middle_02_r": "RightMiddleIntermediate",
    "middle_03_r": "RightMiddleDistal",
    "ring_01_r": "RightRingProximal",
    "ring_02_r": "RightRingIntermediate",
    "ring_03_r": "RightRingDistal",
    "pinky_01_r": "RightLittleProximal",
    "pinky_02_r": "RightLittleIntermediate",
    "pinky_03_r": "RightLittleDistal",
    "thigh_l": "LeftUpperLeg",
    "calf_l": "LeftLowerLeg",
    "foot_l": "LeftFoot",
    "ball_l": "LeftToes",
    "thigh_r": "RightUpperLeg",
    "calf_r": "RightLowerLeg",
    "foot_r": "RightFoot",
    "ball_r": "RightToes",
}


def reset_scene() -> None:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0


def set_active(obj: bpy.types.Object) -> None:
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def create_pbr_material(name: str, tex_prefix: str, tint=(1.0, 1.0, 1.0, 1.0), roughness=0.72, metallic=0.0) -> bpy.types.Material:
    existing = bpy.data.materials.get(name)
    if existing is not None:
        return existing
    mat = bpy.data.materials.new(name=name)
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    alb_path = os.path.join(TEX_DIR, f"{tex_prefix}_Albedo.png")
    nrm_path = os.path.join(TEX_DIR, f"{tex_prefix}_Normal.png")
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

    if os.path.exists(nrm_path):
        ntex = nt.nodes.new("ShaderNodeTexImage")
        ntex.image = bpy.data.images.load(nrm_path, check_existing=True)
        ntex.image.colorspace_settings.name = "Non-Color"
        nmap = nt.nodes.new("ShaderNodeNormalMap")
        nmap.inputs["Strength"].default_value = 0.65
        nt.links.new(ntex.outputs["Color"], nmap.inputs["Color"])
        nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])

    return mat


def build_material_palette() -> dict[str, bpy.types.Material]:
    return {
        "skin": create_pbr_material("Mat_PBR_SkinHuman", "Skin_Human", (0.76, 0.56, 0.44, 1.0), roughness=0.74),
        "hair": create_pbr_material("Mat_PBR_HairMat", "Hair_Strand", (0.20, 0.13, 0.09, 1.0), roughness=0.78),
        "sclera": create_pbr_material("Mat_PBR_EyeSclera", "Eye_Sclera", (0.96, 0.95, 0.93, 1.0), roughness=0.14),
        "iris": create_pbr_material("Mat_PBR_EyeIris", "Eye_Iris", (0.30, 0.48, 0.68, 1.0), roughness=0.12),
        "tunic": create_pbr_material("Mat_PBR_ClothTunic", "Cloth_Woven", (0.24, 0.36, 0.22, 1.0), roughness=0.86),
        "trousers": create_pbr_material("Mat_PBR_ClothTrousers", "Cloth_Woven", (0.22, 0.19, 0.16, 1.0), roughness=0.88),
        "leather": create_pbr_material("Mat_PBR_LeatherFabric", "Leather_Fabric", (0.28, 0.18, 0.12, 1.0), roughness=0.68),
        "iron": create_pbr_material("Mat_PBR_IronForged", "Iron_Forged", (0.58, 0.61, 0.66, 1.0), roughness=0.32, metallic=0.92),
    }


def vg_center(obj: bpy.types.Object, vg_name: str) -> Vector:
    vg = obj.vertex_groups.get(vg_name)
    if vg is None:
        return Vector((0.0, 0.0, 0.0))
    pts = [v.co.copy() for v in obj.data.vertices if any(g.group == vg.index for g in v.groups)]
    if not pts:
        return Vector((0.0, 0.0, 0.0))
    return sum(pts, Vector((0.0, 0.0, 0.0))) / len(pts)


def vg_indices(obj: bpy.types.Object, vg_name: str) -> set[int]:
    vg = obj.vertex_groups.get(vg_name)
    if vg is None:
        return set()
    return {v.index for v in obj.data.vertices if any(g.group == vg.index for g in v.groups)}


def rename_rig_and_vgroups(arm: bpy.types.Object, meshes: list[bpy.types.Object]) -> None:
    for b in arm.data.bones:
        if b.name in BONE_RENAME:
            b.name = BONE_RENAME[b.name]
    for m in meshes:
        for vg in m.vertex_groups:
            if vg.name in BONE_RENAME:
                vg.name = BONE_RENAME[vg.name]


def strip_mpfb_helpers_and_bake(human: bpy.types.Object) -> tuple[Vector, Vector]:
    set_active(human)
    if human.data.shape_keys and len(human.data.shape_keys.key_blocks) > 0:
        bpy.ops.object.shape_key_remove(all=True, apply_mix=True)

    eye_l = vg_center(human, "helper-l-eye")
    eye_r = vg_center(human, "helper-r-eye")
    if eye_l.length < 0.01:
        eye_l = vg_center(human, "joint-l-eye")
        eye_r = vg_center(human, "joint-r-eye")

    for mod in list(human.modifiers):
        if mod.type == "MASK":
            human.modifiers.remove(mod)

    body_verts = vg_indices(human, "body")
    bm = bmesh.new()
    bm.from_mesh(human.data)
    bm.verts.ensure_lookup_table()
    to_del = [v for v in bm.verts if v.index not in body_verts]
    if to_del:
        bmesh.ops.delete(bm, geom=to_del, context="VERTS")
    bm.normal_update()
    bm.to_mesh(human.data)
    bm.free()

    keep_groups = set(BONE_RENAME.keys()) | set(BONE_RENAME.values()) | {"scalp", "ears", "lips", "fingernails"}
    for vg in list(human.vertex_groups):
        if vg.name not in keep_groups:
            human.vertex_groups.remove(vg)

    for p in human.data.polygons:
        p.use_smooth = True
    return eye_l, eye_r


def copy_weights_by_vertex_index(src: bpy.types.Object, dst: bpy.types.Object, valid_names: set[str]) -> None:
    src_vgs = {vg.index: vg.name for vg in src.vertex_groups if vg.name in valid_names}
    dst_vgs = {}
    for name in set(src_vgs.values()):
        vg = dst.vertex_groups.get(name) or dst.vertex_groups.new(name=name)
        dst_vgs[name] = vg
    for v in src.data.vertices:
        idx = v.index
        if idx >= len(dst.data.vertices):
            continue
        for g in v.groups:
            name = src_vgs.get(g.group)
            if name and g.weight > 1e-5:
                dst_vgs[name].add([idx], g.weight, "REPLACE")


def transfer_weights_nearest(src: bpy.types.Object, dst: bpy.types.Object) -> None:
    set_active(dst)
    mod = dst.modifiers.new("WTransfer", "DATA_TRANSFER")
    mod.object = src
    mod.use_vert_data = True
    mod.data_types_verts = {"VGROUP_WEIGHTS"}
    mod.vert_mapping = "POLYINTERP_NEAREST"
    bpy.ops.object.datalayout_transfer(modifier=mod.name)
    bpy.ops.object.modifier_apply(modifier=mod.name)


def add_single_bone_weight(obj: bpy.types.Object, bone_name: str, weight: float = 1.0) -> None:
    vg = obj.vertex_groups.get(bone_name) or obj.vertex_groups.new(name=bone_name)
    vg.add(list(range(len(obj.data.vertices))), weight, "REPLACE")


def smart_uv_unwrap(obj: bpy.types.Object, angle_deg: float = 62.0) -> None:
    set_active(obj)
    if not obj.data.uv_layers:
        obj.data.uv_layers.new(name="UVMap")
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(angle_deg), island_margin=0.015, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode="OBJECT")


def build_eyeballs(name: str, eye_l: Vector, eye_r: Vector, mats: dict[str, bpy.types.Material]) -> bpy.types.Object:
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mats["sclera"])  # 0
    obj.data.materials.append(mats["iris"])    # 1

    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    radius = 0.0124

    for center in (eye_l, eye_r):
        c_pos = center + Vector((0.0, -0.0005, 0.0))
        ret = bmesh.ops.create_uvsphere(bm, u_segments=18, v_segments=12, radius=radius)
        verts = ret["verts"]
        for v in verts:
            v.co += c_pos

        iris_limit_y = c_pos.y - radius * 0.72
        for f in list({f for v in verts for f in v.link_faces}):
            f.smooth = True
            fc = f.calc_center_median()
            if fc.y < iris_limit_y:
                f.material_index = 1
                for loop in f.loops:
                    rel = loop.vert.co - c_pos
                    u = 0.5 + (rel.x / (radius * 0.76)) * 0.5
                    vc = 0.5 + (rel.z / (radius * 0.76)) * 0.5
                    loop[uv_layer].uv = (max(0.0, min(1.0, u)), max(0.0, min(1.0, vc)))
            else:
                f.material_index = 0
                for loop in f.loops:
                    rel = loop.vert.co - c_pos
                    loop[uv_layer].uv = (0.5 + rel.x * 20.0, 0.5 + rel.z * 20.0)

    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    add_single_bone_weight(obj, "Head", 1.0)
    return obj


def smooth_shell_boundaries(bm: bmesh.types.BMesh, iterations: int = 8) -> None:
    """Relax jagged sawtooth borders of extracted cloth/hair shells into clean hems & collars."""
    bverts = [v for v in bm.verts if v.is_boundary]
    if not bverts:
        return
    # Include 1-ring neighbors for gentle taper
    ring1 = list({ov for v in bverts for e in v.link_edges for ov in e.verts})
    for _ in range(iterations):
        bmesh.ops.smooth_vert(bm, verts=bverts, factor=0.65, use_axis_x=True, use_axis_y=True, use_axis_z=True)
        bmesh.ops.smooth_vert(bm, verts=ring1, factor=0.25, use_axis_x=True, use_axis_y=True, use_axis_z=True)


def extract_region_shell(
    src_body: bpy.types.Object,
    name: str,
    mat: bpy.types.Material,
    keep_face_fn,
    solidify_thickness: float,
    fold_fn=None,
    uv_scale: float = 2.2,
    smooth_borders: int = 8,
    smooth_interior: int = 0,
) -> bpy.types.Object:
    mesh = src_body.data.copy()
    mesh.name = f"{name}_Mesh"
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.clear()
    obj.data.materials.append(mat)

    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.faces.ensure_lookup_table()
    del_faces = [f for f in bm.faces if not keep_face_fn(f)]
    if del_faces:
        bmesh.ops.delete(bm, geom=del_faces, context="FACES")
    bm.verts.ensure_lookup_table()
    loose = [v for v in bm.verts if not v.link_faces]
    if loose:
        bmesh.ops.delete(bm, geom=loose, context="VERTS")

    if smooth_interior > 0 and bm.verts:
        for _ in range(smooth_interior):
            bmesh.ops.smooth_vert(bm, verts=list(bm.verts), factor=0.55, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    if smooth_borders > 0:
        smooth_shell_boundaries(bm, smooth_borders)

    bm.normal_update()
    if fold_fn is not None:
        for v in bm.verts:
            v.co += v.normal * fold_fn(v.co)

    for f in bm.faces:
        f.smooth = True
        f.material_index = 0
    bm.normal_update()

    if solidify_thickness > 0.0005:
        for v in bm.verts:
            v.co += v.normal * solidify_thickness
        bm.normal_update()
        b_edges = [e for e in bm.edges if e.is_boundary]
        if b_edges:
            orig_normals = {v: v.normal.copy() for v in bm.verts}
            res = bmesh.ops.extrude_edge_only(bm, edges=b_edges)
            ext_verts = [g for g in res["geom"] if isinstance(g, bmesh.types.BMVert)]
            for v in ext_verts:
                orig_v = next((e.other_vert(v) for e in v.link_edges if e.other_vert(v) in orig_normals), None)
                if orig_v is not None:
                    v.co = orig_v.co - orig_normals[orig_v] * solidify_thickness
            for g in res["geom"]:
                if isinstance(g, bmesh.types.BMFace):
                    g.smooth = True
                    g.material_index = 0
            bm.normal_update()

    bm.to_mesh(obj.data)
    bm.free()

    for p in obj.data.polygons:
        p.use_smooth = True

    smart_uv_unwrap(obj, angle_deg=60.0)
    if obj.data.uv_layers:
        uv_data = obj.data.uv_layers.active.data
        for l in uv_data:
            l.uv *= uv_scale

    transfer_weights_nearest(src_body, obj)
    return obj


def build_eyebrows(ref_body: bpy.types.Object, eye_l: Vector, eye_r: Vector, mats: dict[str, bpy.types.Material]) -> bpy.types.Object:
    """Create natural sculpted eyebrows & subtle upper-lash rims using Mat_PBR_HairMat."""
    mesh = bpy.data.meshes.new("Eyebrows_Tmp")
    obj = bpy.data.objects.new("Eyebrows_Tmp", mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mats["hair"])
    bm = bmesh.new()
    for sign, eye in ((1.0, eye_l), (-1.0, eye_r)):
        # Smooth 7-point brow ridge projected tightly to forehead
        brow_start = eye + Vector((-sign * 0.016, -0.026, 0.0175))
        brow_arch = eye + Vector((sign * 0.002, -0.025, 0.0225))
        brow_end = eye + Vector((sign * 0.020, -0.016, 0.0185))
        proj = []
        for i in range(7):
            t = i / 6.0
            inv = 1.0 - t
            p = brow_start * (inv * inv) + brow_arch * (2.0 * inv * t) + brow_end * (t * t)
            ok, loc, nrm, _ = ref_body.closest_point_on_mesh(p)
            proj.append(loc + nrm.normalized() * 0.0012 if ok else p)
        add_strand_curve_to_bmesh(bm, proj, [0.0022, 0.0034, 0.0038, 0.0036, 0.0030, 0.0022, 0.0011], 0, 0.32)

        # Subtle upper-eyelash definition arc so eyes read crisp in portrait close-up
        lash_pts = [
            eye + Vector((-sign * 0.011, -0.010, 0.0045)),
            eye + Vector((0.0, -0.013, 0.0068)),
            eye + Vector((sign * 0.012, -0.009, 0.0040)),
        ]
        add_strand_curve_to_bmesh(bm, lash_pts, [0.0014, 0.0018, 0.0011], 0, 0.50)
    bm.normal_update()
    bm.to_mesh(obj.data)
    bm.free()
    add_single_bone_weight(obj, "Head", 1.0)
    return obj


def build_boots_with_soles(src_body: bpy.types.Object, mats: dict[str, bpy.types.Material]) -> bpy.types.Object:
    """Create rugged survival boots (smooth upper hiding toes + rounded contoured soles)."""
    boots = extract_region_shell(
        src_body,
        "Boots_Tmp",
        mats["leather"],
        lambda f: f.calc_center_median().z <= 0.24,
        solidify_thickness=0.0085,
        fold_fn=lambda co: 0.0065 + (0.005 if co.z > 0.21 else 0.0),
        uv_scale=2.2,
        smooth_borders=8,
        smooth_interior=5,
    )
    bm = bmesh.new()
    bm.from_mesh(boots.data)
    toe_verts = [v for v in bm.verts if v.co.z < 0.068]
    if toe_verts:
        for _ in range(8):
            bmesh.ops.smooth_vert(bm, verts=toe_verts, factor=0.85, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    for side_sign in (-1, 1):
        side_pts = [v.co for v in bm.verts if v.co.x * side_sign > 0.02 and v.co.z < 0.062]
        if side_pts:
            cx_f = (min(p.x for p in side_pts) + max(p.x for p in side_pts)) * 0.5
            cy_f = (min(p.y for p in side_pts) + max(p.y for p in side_pts)) * 0.5
            rx_f = max(0.036, (max(p.x for p in side_pts) - min(p.x for p in side_pts)) * 0.54)
            ry_f = max(0.075, (max(p.y for p in side_pts) - min(p.y for p in side_pts)) * 0.53)
            for v in bm.verts:
                if v.co.x * side_sign > 0.02 and v.co.z < 0.062:
                    dx = (v.co.x - cx_f) / rx_f
                    dy = (v.co.y - cy_f) / ry_f
                    rad = math.sqrt(dx * dx + dy * dy)
                    if rad > 0.15 and v.co.y < cy_f:
                        # Blend toward clean rounded leather toe-box cap so individual toes don't protrude
                        cap_z = 0.024 + max(0.0, 1.0 - min(1.0, rad * rad)) * 0.036
                        v.co.z = v.co.z * 0.25 + max(v.co.z, cap_z) * 0.75
                        if rad < 1.0:
                            push = 0.88 + 0.12 / max(0.35, rad)
                            v.co.x = cx_f + (v.co.x - cx_f) * push
                            v.co.y = cy_f + (v.co.y - cy_f) * push
        ankle_pts = [v.co for v in bm.verts if v.co.x * side_sign > 0.02 and 0.20 <= v.co.z <= 0.25]
        if ankle_pts:
            cy_ankle = sum(p.y for p in ankle_pts) / len(ankle_pts)
            for v in bm.verts:
                if v.co.x * side_sign > 0.02 and 0.215 <= v.co.z <= 0.255:
                    target_z = 0.236 - (v.co.y - cy_ankle) * 0.04
                    v.co.z = v.co.z * 0.20 + target_z * 0.80
    for side_sign in (-1, 1):
        side_pts = [v.co for v in boots.data.vertices if v.co.x * side_sign > 0.02 and v.co.z < 0.05]
        if not side_pts:
            continue
        cx = (min(p.x for p in side_pts) + max(p.x for p in side_pts)) * 0.5
        cy = (min(p.y for p in side_pts) + max(p.y for p in side_pts)) * 0.5
        rx = (max(p.x for p in side_pts) - min(p.x for p in side_pts)) * 0.55
        ry = (max(p.y for p in side_pts) - min(p.y for p in side_pts)) * 0.53
        # Build smooth rounded oval sole
        segs = 20
        bot_ring = []
        top_ring = []
        for s in range(segs):
            ang = (s / segs) * math.tau
            # Narrower heel (+Y), broader forefoot (-Y)
            taper = 1.0 - 0.14 * math.sin(ang)
            px = cx + math.cos(ang) * rx * taper
            py = cy + math.sin(ang) * ry
            bot_ring.append(bm.verts.new(Vector((px, py, 0.0))))
            top_ring.append(bm.verts.new(Vector((px * 0.96 + cx * 0.04, py * 0.98 + cy * 0.02, 0.024))))
        for s in range(segs):
            sn = (s + 1) % segs
            f = bm.faces.new((bot_ring[s], bot_ring[sn], top_ring[sn], top_ring[s]))
            f.smooth = True
            f.material_index = 0
        f_top = bm.faces.new(top_ring)
        f_top.smooth = True
        f_bot = bm.faces.new(list(reversed(bot_ring)))
        f_bot.smooth = True
    for v in bm.verts:
        if v.co.z < 0.0:
            v.co.z = 0.0
    bm.normal_update()
    bm.to_mesh(boots.data)
    bm.free()
    smart_uv_unwrap(boots)
    if boots.data.uv_layers:
        for l in boots.data.uv_layers.active.data:
            l.uv *= 2.2
    transfer_weights_nearest(src_body, boots)
    return boots


def add_hollow_buckle(bm: bmesh.types.BMesh, center: Vector, rot: Euler, width: float, height: float, mat_idx: int) -> None:
    """Add a 4-bar beveled hollow rectangular buckle frame + tongue pin."""
    bar_t = 0.005
    bars = [
        (Vector((0.0, 0.0, height * 0.5)), Vector((width, bar_t * 1.4, bar_t))),
        (Vector((0.0, 0.0, -height * 0.5)), Vector((width, bar_t * 1.4, bar_t))),
        (Vector((-width * 0.45, 0.0, 0.0)), Vector((bar_t, bar_t * 1.4, height))),
        (Vector((width * 0.45, 0.0, 0.0)), Vector((bar_t, bar_t * 1.4, height))),
        (Vector((0.0, -bar_t * 0.3, 0.0)), Vector((width * 0.45, bar_t * 0.8, bar_t * 0.7))),
    ]
    rot_m = rot.to_matrix()
    for offset, sz in bars:
        prev_faces = set(bm.faces)
        res = bmesh.ops.create_cube(bm, size=1.0)
        for v in res["verts"]:
            local = Vector((v.co.x * sz.x, v.co.y * sz.y, v.co.z * sz.z)) + offset
            v.co = center + rot_m @ local
        edges = list({e for v in res["verts"] for e in v.link_edges})
        bmesh.ops.bevel(bm, geom=edges, offset=0.0012, segments=1, affect="EDGES")
        for f in bm.faces:
            if f not in prev_faces:
                f.material_index = mat_idx
                f.smooth = True


def build_surface_strap(ref_body: bpy.types.Object, name: str, pts_approx: list[Vector],
                        width: float, thick: float, out_offset: float, mat_a: bpy.types.Material,
                        mat_b: bpy.types.Material | None = None, buckle_at_idx: int | None = None) -> bpy.types.Object:
    """Project smooth spline points onto body surface and sweep a tailored beveled leather strap."""
    mesh = bpy.data.meshes.new(f"Mesh_{name}")
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat_a)
    if mat_b is not None:
        obj.data.materials.append(mat_b)

    # Project spline onto actual body surface
    surf_pts = []
    for p in pts_approx:
        ok, loc, nrm, _ = ref_body.closest_point_on_mesh(p)
        if ok:
            surf_pts.append(loc + nrm.normalized() * out_offset)
        else:
            surf_pts.append(p)

    # Subdivide spline smoothly via Catmull-like midpoint averaging
    for _ in range(2):
        refined = [surf_pts[0]]
        for i in range(len(surf_pts) - 1):
            mid = (surf_pts[i] + surf_pts[i + 1]) * 0.5
            ok, loc, nrm, _ = ref_body.closest_point_on_mesh(mid)
            refined.append(loc + nrm.normalized() * out_offset if ok else mid)
            refined.append(surf_pts[i + 1])
        surf_pts = refined

    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    # Build rectangular beveled strap along surface normals
    rings = []
    n = len(surf_pts)
    closed = (surf_pts[0] - surf_pts[-1]).length < 0.04
    for i, p in enumerate(surf_pts):
        nxt = surf_pts[(i + 1) % n] if closed else surf_pts[min(n - 1, i + 1)]
        prv = surf_pts[(i - 1) % n] if closed else surf_pts[max(0, i - 1)]
        tang = (nxt - prv).normalized()
        ok, _, nrm, _ = ref_body.closest_point_on_mesh(p)
        out_n = nrm.normalized() if ok else Vector((0.0, -1.0, 0.0))
        side = tang.cross(out_n).normalized()
        hw = width * 0.5
        ht = thick * 0.5
        corners = [
            p - side * hw - out_n * ht,
            p + side * hw - out_n * ht,
            p + side * hw + out_n * ht,
            p - side * hw + out_n * ht,
        ]
        rings.append([bm.verts.new(c) for c in corners])

    end_i = n if closed else n - 1
    for i in range(end_i):
        ni = (i + 1) % n
        for s in range(4):
            sn = (s + 1) % 4
            f = bm.faces.new((rings[i][s], rings[i][sn], rings[ni][sn], rings[ni][s]))
            f.smooth = True
            f.material_index = 0
            for loop, uv in zip(f.loops, [(s * 0.25, i * 0.2), ((s + 1) * 0.25, i * 0.2), ((s + 1) * 0.25, (i + 1) * 0.2), (s * 0.25, (i + 1) * 0.2)]):
                loop[uv_layer].uv = uv

    if buckle_at_idx is not None and mat_b is not None:
        bp = surf_pts[min(len(surf_pts) - 1, buckle_at_idx)]
        ok, _, nrm, _ = ref_body.closest_point_on_mesh(bp)
        out_n = nrm.normalized() if ok else Vector((0.0, -1.0, 0.0))
        rot = out_n.to_track_quat("-Y", "Z").to_euler()
        add_hollow_buckle(bm, bp + out_n * (thick * 0.6), rot, width * 1.15, width * 1.15, 1)

    bm.normal_update()
    bm.to_mesh(obj.data)
    bm.free()
    transfer_weights_nearest(ref_body, obj)
    return obj


def build_belt_and_buckle(src_body: bpy.types.Object, pelvis_z: float, mats: dict[str, bpy.types.Material]) -> bpy.types.Object:
    belt_z = pelvis_z + 0.045
    pts = []
    segs = 20
    for s in range(segs + 1):
        ang = (s / segs) * math.tau - math.pi * 0.5  # Start at front -Y
        pts.append(Vector((math.cos(ang) * 0.22, math.sin(ang) * 0.18, belt_z)))
    return build_surface_strap(src_body, "Belt_Tmp", pts, width=0.046, thick=0.014, out_offset=0.028, mat_a=mats["leather"], mat_b=mats["iron"], buckle_at_idx=0)


def trim_covered_skin(body_obj: bpy.types.Object, pelvis_z: float, collar_z: float, sleeve_max_x: float, hip_max_x: float = 0.34) -> None:
    bm = bmesh.new()
    bm.from_mesh(body_obj.data)
    bm.faces.ensure_lookup_table()
    to_del = []
    for f in bm.faces:
        c = f.calc_center_median()
        if c.z < 0.20:
            to_del.append(f)
            continue
        if 0.20 <= c.z <= pelvis_z + 0.04 and abs(c.x) <= hip_max_x:
            to_del.append(f)
            continue
        if pelvis_z + 0.04 < c.z < collar_z - 0.03:
            is_vneck = (c.y < -0.02 and abs(c.x) < 0.105 and c.z > collar_z - 0.19)
            is_forearm_or_hand = abs(c.x) > sleeve_max_x
            if not is_vneck and not is_forearm_or_hand:
                to_del.append(f)
    if to_del:
        bmesh.ops.delete(bm, geom=to_del, context="FACES")
    loose = [v for v in bm.verts if not v.link_faces]
    if loose:
        bmesh.ops.delete(bm, geom=loose, context="VERTS")
    bm.normal_update()
    bm.to_mesh(body_obj.data)
    bm.free()


def align_body_limbs_to_reference_rig(
    ref_body: bpy.types.Object,
    target_body: bpy.types.Object,
    valid_bones: set[str],
) -> None:
    """Translate variant body limb/hand/finger/foot vertices onto the shared reference rig rest pose while preserving torso/head shape."""
    def compute_centroids(obj: bpy.types.Object) -> dict[str, Vector]:
        vgs = {vg.index: vg.name for vg in obj.vertex_groups}
        sums: dict[str, Vector] = {}
        wsums: dict[str, float] = {}
        for v in obj.data.vertices:
            for g in v.groups:
                if g.weight < 0.25:
                    continue
                bn = vgs.get(g.group)
                if bn not in valid_bones:
                    continue
                if bn not in sums:
                    sums[bn] = Vector((0.0, 0.0, 0.0))
                    wsums[bn] = 0.0
                sums[bn] += v.co * g.weight
                wsums[bn] += g.weight
        return {bn: sums[bn] / wsums[bn] for bn in sums if wsums[bn] > 1e-4}

    def align_alpha(bn: str) -> float:
        if bn in ("Hips", "Spine", "Chest", "UpperChest", "Neck", "Head"):
            return 0.0
        if bn in ("LeftShoulder", "RightShoulder"):
            return 0.55
        if bn in ("LeftUpperArm", "RightUpperArm", "LeftUpperLeg", "RightUpperLeg"):
            return 0.90
        return 1.0

    c_ref = compute_centroids(ref_body)
    c_cur = compute_centroids(target_body)
    deltas: dict[str, Vector] = {}
    for bn, p_ref in c_ref.items():
        if bn in c_cur:
            a = align_alpha(bn)
            if a > 0.0:
                deltas[bn] = (p_ref - c_cur[bn]) * a

    vgs_t = {vg.index: vg.name for vg in target_body.vertex_groups}
    for v in target_body.data.vertices:
        disp = Vector((0.0, 0.0, 0.0))
        wsum = 0.0
        for g in v.groups:
            bn = vgs_t.get(g.group)
            if bn in c_ref:
                wsum += g.weight
                if bn in deltas:
                    disp += deltas[bn] * g.weight
        if wsum > 1e-4:
            v.co += disp / wsum
    target_body.data.update()


def build_body_preset(
    preset_idx: int,
    macro_overrides: dict,
    ref_rigged_body: bpy.types.Object | None,
    arm: bpy.types.Object | None,
    mats: dict[str, bpy.types.Material],
    ref_crown_z: float | None = None,
    ref_forehead_y: float | None = None,
) -> tuple[bpy.types.Object, bpy.types.Object | None, bpy.types.Object, dict]:
    md = TargetService.get_default_macro_info_dict()
    md.update(macro_overrides)
    human = HumanService.create_human(
        mask_helpers=True,
        detailed_helpers=True,
        extra_vertex_groups=True,
        feet_on_ground=True,
        scale=0.1,
        macro_detail_dict=md,
    )
    human.name = f"Body_{preset_idx}_Skin"

    if arm is None:
        arm = HumanService.add_builtin_rig(human, "game_engine")
        arm.name = "SurvivorArmature"
        rename_rig_and_vgroups(arm, [human])

    eye_l, eye_r = strip_mpfb_helpers_and_bake(human)

    min_z = min(v.co.z for v in human.data.vertices)
    if abs(min_z) > 1e-4:
        for v in human.data.vertices:
            v.co.z -= min_z
        eye_l.z -= min_z
        eye_r.z -= min_z

    pelvis_z = arm.data.bones["Hips"].head_local.z
    neck_z = arm.data.bones["Neck"].head_local.z
    head_z = arm.data.bones["Head"].head_local.z
    elbow_x = abs(arm.data.bones["LeftLowerArm"].head_local.x)
    sleeve_cut_x = elbow_x + 0.015

    # Align skull crown Z & forehead hairline Y across all 4 presets so Hair_0..7 fit flush (< 1 mm gap)
    cur_crown_z = max(v.co.z for v in human.data.vertices)
    if ref_crown_z is not None and cur_crown_z > 0.5:
        s_z = ref_crown_z / cur_crown_z
        for v in human.data.vertices:
            v.co.z *= s_z
        eye_l.z *= s_z
        eye_r.z *= s_z
        cur_crown_z = max(v.co.z for v in human.data.vertices)

    fhead_pts = [v.co.y for v in human.data.vertices if v.co.z > head_z + 0.045 and abs(v.co.x) < 0.035]
    forehead_y = min(fhead_pts) if fhead_pts else -0.10
    if ref_forehead_y is not None:
        dy = max(-0.008, min(0.008, ref_forehead_y - forehead_y))
        if abs(dy) > 1e-4:
            span = max(0.05, head_z - neck_z)
            for v in human.data.vertices:
                if v.co.z > neck_z:
                    t = min(1.0, (v.co.z - neck_z) / span)
                    w = t * t * (3.0 - 2.0 * t)
                    v.co.y += dy * w
            eye_l.y += dy
            eye_r.y += dy
            fhead_pts = [v.co.y for v in human.data.vertices if v.co.z > head_z + 0.045 and abs(v.co.x) < 0.035]
            forehead_y = min(fhead_pts) if fhead_pts else forehead_y

    if ref_rigged_body is not None:
        valid_bones = set(BONE_RENAME.values())
        copy_weights_by_vertex_index(ref_rigged_body, human, valid_bones)
        align_body_limbs_to_reference_rig(ref_rigged_body, human, valid_bones)
        for mod in list(human.modifiers):
            if mod.type == "ARMATURE":
                human.modifiers.remove(mod)

    untrimmed_copy = None
    if preset_idx == 0:
        untrimmed_copy = human.copy()
        untrimmed_copy.data = human.data.copy()
        untrimmed_copy.name = "_RefUntrimmedBody0"
        bpy.context.collection.objects.link(untrimmed_copy)

    landmarks = {
        "pelvis_z": pelvis_z,
        "neck_z": neck_z,
        "head_z": head_z,
        "crown_z": cur_crown_z,
        "forehead_y": forehead_y,
        "eye_l": eye_l,
        "eye_r": eye_r,
        "scalp_center": vg_center(human, "scalp"),
        "lips_center": vg_center(human, "lips"),
    }

    # Tunic: overlaps ABOVE trousers near pelvis_z so trousers stay tucked cleanly underneath
    tunic = extract_region_shell(
        human,
        f"Body_{preset_idx}_Tunic",
        mats["tunic"],
        lambda f: (
            (pelvis_z - 0.045 <= f.calc_center_median().z <= neck_z + 0.008)
            and abs(f.calc_center_median().x) <= sleeve_cut_x
            and not (
                f.calc_center_median().y < -0.045
                and f.calc_center_median().z > neck_z - 0.12
                and abs(f.calc_center_median().x) < max(0.012, (f.calc_center_median().z - (neck_z - 0.12)) * 0.52)
            )
        ),
        solidify_thickness=0.007,
        fold_fn=lambda co: 0.008 + 0.0025 * math.sin(co.z * 36.0 + co.x * 16.0) + (0.003 if co.z < pelvis_z + 0.05 else 0.0),
        uv_scale=2.4,
        smooth_borders=10,
    )

    # Trousers: strictly bounded to legs/hips X (never catch hanging A-pose fingertips!)
    hip_cut_x = abs(arm.data.bones["LeftUpperLeg"].head_local.x) + 0.22
    trousers = extract_region_shell(
        human,
        f"Body_{preset_idx}_Trousers",
        mats["trousers"],
        lambda f: (0.11 <= f.calc_center_median().z <= pelvis_z + 0.04) and abs(f.calc_center_median().x) <= hip_cut_x,
        solidify_thickness=0.007,
        fold_fn=lambda co: (0.0015 if co.z > pelvis_z - 0.05 or co.z < 0.25 else 0.0055 + 0.0025 * math.sin(co.z * 30.0 + co.y * 20.0)),
        uv_scale=2.2,
        smooth_borders=10,
    )

    boots = build_boots_with_soles(human, mats)
    belt = build_belt_and_buckle(human, pelvis_z, mats)
    eyes = build_eyeballs(f"Body_{preset_idx}_Eyes", eye_l, eye_r, mats)
    brows = build_eyebrows(human, eye_l, eye_r, mats)

    trim_covered_skin(human, pelvis_z, neck_z, sleeve_cut_x - 0.018, hip_cut_x)

    human.data.materials.clear()
    human.data.materials.append(mats["skin"])
    for p in human.data.polygons:
        p.material_index = 0
        p.use_smooth = True

    bpy.ops.object.select_all(action="DESELECT")
    for part in (human, eyes, brows, tunic, trousers, boots, belt):
        part.select_set(True)
    bpy.context.view_layer.objects.active = human
    bpy.ops.object.join()
    human.name = f"Body_{preset_idx}"
    human.data.name = f"Mesh_Body_{preset_idx}"

    # Keep MPFB2 anatomical joint edge loops 100% intact (do not decimate shoulders/elbows/wrists/fingers/knees)
    human.data.calc_loop_triangles()
    tri_count = len(human.data.loop_triangles)
    print(f"[CharBuild] Body_{preset_idx} crown_z={cur_crown_z:.4f} forehead_y={forehead_y:.4f} tris={tri_count}")

    for mod in list(human.modifiers):
        if mod.type == "ARMATURE":
            human.modifiers.remove(mod)
    amod = human.modifiers.new("Armature", "ARMATURE")
    amod.object = arm
    human.parent = arm

    return human, untrimmed_copy, arm, landmarks


def build_outfit_details(ref_body: bpy.types.Object, arm: bpy.types.Object, pelvis_z: float, neck_z: float, mats: dict[str, bpy.types.Material]) -> list[bpy.types.Object]:
    details = []

    # OutfitDetail_0: Castaway rope waist cord + beveled hip pouch
    pts0 = [Vector((math.cos(a) * 0.22, math.sin(a) * 0.18, pelvis_z + 0.018 - math.sin(a) * 0.015)) for a in [i * math.tau / 20 for i in range(21)]]
    d0 = build_surface_strap(ref_body, "OutfitDetail_0", pts0, width=0.022, thick=0.012, out_offset=0.024, mat_a=mats["leather"])
    bm = bmesh.new()
    bm.from_mesh(d0.data)
    prev_faces = set(bm.faces)
    res = bmesh.ops.create_cube(bm, size=1.0)
    for v in res["verts"]:
        v.co = Vector((v.co.x * 0.042 + 0.185, v.co.y * 0.088 - 0.015, v.co.z * 0.110 + pelvis_z - 0.04))
    bmesh.ops.bevel(bm, geom=list({e for v in res["verts"] for e in v.link_edges}), offset=0.009, segments=2, affect="EDGES")
    for f in bm.faces:
        if f not in prev_faces:
            f.smooth = True
            f.material_index = 0
    bm.normal_update()
    bm.to_mesh(d0.data)
    bm.free()
    smart_uv_unwrap(d0)
    transfer_weights_nearest(ref_body, d0)
    d0.modifiers.new("Armature", "ARMATURE").object = arm
    d0.parent = arm
    details.append(d0)

    # OutfitDetail_1: Smooth diagonal chest bandolier strap + hollow iron buckle
    pts1 = [
        Vector((-0.12, -0.11, neck_z - 0.04)),
        Vector((-0.05, -0.14, (neck_z + pelvis_z) * 0.52)),
        Vector((0.06, -0.14, pelvis_z + 0.12)),
        Vector((0.15, -0.05, pelvis_z + 0.04)),
        Vector((0.13, 0.12, pelvis_z + 0.08)),
        Vector((0.02, 0.14, (neck_z + pelvis_z) * 0.55)),
        Vector((-0.10, 0.11, neck_z - 0.03)),
        Vector((-0.12, -0.11, neck_z - 0.04)),
    ]
    d1 = build_surface_strap(ref_body, "OutfitDetail_1", pts1, width=0.044, thick=0.011, out_offset=0.024, mat_a=mats["leather"], mat_b=mats["iron"], buckle_at_idx=4)
    d1.modifiers.new("Armature", "ARMATURE").object = arm
    d1.parent = arm
    details.append(d1)

    # OutfitDetail_2: Caldera/Nomad sleeveless leather survival vest with smooth edges & open front
    d2 = extract_region_shell(
        ref_body,
        "OutfitDetail_2",
        mats["leather"],
        lambda f: (
            (pelvis_z + 0.01 <= f.calc_center_median().z <= neck_z + 0.02)
            and abs(f.calc_center_median().x) <= 0.165
            and not (f.calc_center_median().y < -0.04 and abs(f.calc_center_median().x) < 0.048)
        ),
        solidify_thickness=0.009,
        fold_fn=lambda co: 0.015 + (0.005 if co.z > neck_z - 0.03 else 0.0),
        uv_scale=2.1,
        smooth_borders=12,
    )
    d2.modifiers.new("Armature", "ARMATURE").object = arm
    d2.parent = arm
    details.append(d2)

    return details


def add_strand_curve_to_bmesh(bm: bmesh.types.BMesh, points: list[Vector], radii: list[float], mat_idx: int = 0, aspect: float = 0.45) -> None:
    uv_layer = bm.loops.layers.uv.verify()
    segs = 8
    rings = []
    n = len(points)
    for i, p in enumerate(points):
        tangent = (points[min(n - 1, i + 1)] - points[max(0, i - 1)]).normalized()
        up = Vector((0.0, 0.0, 1.0)) if abs(tangent.z) < 0.92 else Vector((1.0, 0.0, 0.0))
        side = tangent.cross(up).normalized()
        binorm = side.cross(tangent).normalized()
        r = radii[i]
        ring = []
        for s in range(segs):
            ang = (s / segs) * math.tau
            offset = side * (math.cos(ang) * r) + binorm * (math.sin(ang) * r * aspect)
            ring.append(bm.verts.new(p + offset))
        rings.append(ring)

    for i in range(n - 1):
        v0_frac = i / max(1, n - 1)
        v1_frac = (i + 1) / max(1, n - 1)
        for s in range(segs):
            sn = (s + 1) % segs
            f = bm.faces.new((rings[i][s], rings[i][sn], rings[i + 1][sn], rings[i + 1][s]))
            f.smooth = True
            f.material_index = mat_idx
            u0 = s / segs
            u1 = (s + 1) / segs
            for loop, uv in zip(f.loops, [(u0, v0_frac), (u1, v0_frac), (u1, v1_frac), (u0, v1_frac)]):
                loop[uv_layer].uv = uv


def ensure_vg(obj: bpy.types.Object, name: str) -> int:
    vg = obj.vertex_groups.get(name) or obj.vertex_groups.new(name=name)
    return vg.index


def eval_catmull_rom(pts: list[Vector], total_samples: int) -> list[tuple[Vector, float]]:
    """Sample smooth Catmull-Rom curve returning (position, t in [0..1])."""
    n = len(pts)
    if n < 2:
        return [(pts[0], 0.0)]
    ext = [pts[0] + (pts[0] - pts[1])] + list(pts) + [pts[-1] + (pts[-1] - pts[-2])]
    spans = n - 1
    out: list[tuple[Vector, float]] = []
    steps = max(2, total_samples)
    for i in range(steps + 1):
        u_global = (i / steps) * spans
        seg = min(spans - 1, int(u_global))
        t = u_global - seg
        p0, p1, p2, p3 = ext[seg], ext[seg + 1], ext[seg + 2], ext[seg + 3]
        t2 = t * t
        t3 = t2 * t
        pos = 0.5 * (
            (2.0 * p1)
            + (-p0 + p2) * t
            + (2.0 * p0 - 5.0 * p1 + 4.0 * p2 - p3) * t2
            + (-p0 + 3.0 * p1 - 3.0 * p2 + p3) * t3
        )
        out.append((pos, i / steps))
    return out


def add_hair_ribbon(
    bm: bmesh.types.BMesh,
    uv_layer,
    deform_layer,
    points: list[Vector],
    widths: list[float],
    thicks: list[float],
    mat_idx: int,
    head_vg_idx: int,
    chain_vg_indices: list[int] | None = None,
    camber: float = 0.24,
    samples: int = 12,
    head_ref: bpy.types.Object | None = None,
) -> None:
    """Sweep a smooth cambered hair-card ribbon with root->tip UVs and weighted deform bone chain."""
    sampled = eval_catmull_rom(points, samples)
    m = len(sampled)
    if m < 2:
        return

    def interp_scalar(vals: list[float], t: float) -> float:
        if len(vals) == 1:
            return vals[0]
        f = t * (len(vals) - 1)
        idx = min(len(vals) - 2, int(f))
        frac = f - idx
        return vals[idx] * (1.0 - frac) + vals[idx + 1] * frac

    head_center = head_ref.data.vertices[0].co if False else Vector((0.0, 0.0, points[0].z - 0.08))
    if head_ref is not None:
        scalp_v = vg_indices(head_ref, "scalp")
        if scalp_v:
            pts_s = [head_ref.data.vertices[idx].co for idx in scalp_v]
            head_center = sum(pts_s, Vector()) / len(pts_s) - Vector((0.0, 0.0, 0.06))

    rings = []
    ring_ts = []
    ring_out_ns = []
    for i, (pos, t) in enumerate(sampled):
        tan = (sampled[min(m - 1, i + 1)][0] - sampled[max(0, i - 1)][0]).normalized()
        out_n = (pos - head_center)
        out_n = (out_n - tan * out_n.dot(tan))
        if out_n.length < 1e-4:
            out_n = Vector((0.0, -1.0, 0.0)).cross(tan)
            if out_n.length < 1e-4:
                out_n = Vector((1.0, 0.0, 0.0))
        out_n.normalize()
        side = tan.cross(out_n).normalized()
        out_n = side.cross(tan).normalized()

        w = interp_scalar(widths, t) * 0.5
        th = max(0.0008, interp_scalar(thicks, t) * 0.5)
        arch = w * camber

        # Split-edge 5-point smooth convex arch top surface + separate underside strip
        # (prevents dark edge shading from bleeding onto lit outer hair surface!)
        p_l = pos - side * w - out_n * (arch * 0.25)
        p_ml = pos - side * (w * 0.52) + out_n * (th * 0.55 + arch * 0.42)
        p_top = pos + out_n * (th + arch * 0.58)
        p_mr = pos + side * (w * 0.52) + out_n * (th * 0.55 + arch * 0.42)
        p_r = pos + side * w - out_n * (arch * 0.25)

        p_r2 = pos + side * w - out_n * (arch * 0.28 + th * 0.25)
        p_bot = pos - out_n * (th * 0.90)
        p_l2 = pos - side * w - out_n * (arch * 0.28 + th * 0.25)

        top_ring = [bm.verts.new(p) for p in (p_l, p_ml, p_top, p_mr, p_r)]
        bot_ring = [bm.verts.new(p) for p in (p_r2, p_bot, p_l2)]
        for v in top_ring + bot_ring:
            dvert = v[deform_layer]
            if not chain_vg_indices or t <= 0.18:
                dvert[head_vg_idx] = 1.0
            else:
                u = (t - 0.18) / 0.82
                w_head = max(0.0, 1.0 - u * 2.2)
                w_chain_total = 1.0 - w_head
                if w_head > 1e-4:
                    dvert[head_vg_idx] = w_head
                nc = len(chain_vg_indices)
                if nc == 1:
                    dvert[chain_vg_indices[0]] = w_chain_total
                else:
                    pos_c = u * (nc - 1)
                    i0 = min(nc - 2, int(pos_c))
                    frac_c = pos_c - i0
                    dvert[chain_vg_indices[i0]] = w_chain_total * (1.0 - frac_c)
                    dvert[chain_vg_indices[i0 + 1]] = w_chain_total * frac_c
        rings.append((top_ring, bot_ring))
        ring_ts.append(t)
        ring_out_ns.append(out_n.copy())

    u_top = (0.0, 0.25, 0.50, 0.75, 1.0)
    u_bot = (1.0, 0.50, 0.0)
    for i in range(m - 1):
        t0, t1 = ring_ts[i], ring_ts[i + 1]
        tr0, br0 = rings[i]
        tr1, br1 = rings[i + 1]
        avg_out_n = (ring_out_ns[i] + ring_out_ns[i + 1]).normalized()
        for s in range(4):
            f = bm.faces.new((tr0[s], tr0[s + 1], tr1[s + 1], tr1[s]))
            f.smooth = True
            f.material_index = mat_idx
            f.normal_update()
            if f.normal.dot(avg_out_n) < 0.0:
                f.normal_flip()
            for loop, uv in zip(f.loops, [(u_top[s], t0), (u_top[s + 1], t0), (u_top[s + 1], t1), (u_top[s], t1)]):
                loop[uv_layer].uv = uv
        for s in range(2):
            f = bm.faces.new((br0[s], br0[s + 1], br1[s + 1], br1[s]))
            f.smooth = True
            f.material_index = mat_idx
            f.normal_update()
            if f.normal.dot(avg_out_n) > 0.0:
                f.normal_flip()
            for loop, uv in zip(f.loops, [(u_bot[s], t0), (u_bot[s + 1], t0), (u_bot[s + 1], t1), (u_bot[s], t1)]):
                loop[uv_layer].uv = uv

    # Cap tip/root cleanly
    f_root = bm.faces.new(list(reversed(rings[0][0])) + [rings[0][1][1]])
    f_root.smooth = False
    f_root.material_index = mat_idx
    f_tip = bm.faces.new(rings[-1][0] + [rings[-1][1][1]])
    f_tip.smooth = False
    f_tip.material_index = mat_idx


def add_sculpted_hair_shell(
    bm: bmesh.types.BMesh,
    uv_layer,
    deform_layer,
    ref_body: bpy.types.Object,
    sc: Vector,
    top_z: float,
    head_z: float,
    front_y: float,
    back_y: float,
    drop_back: float,
    drop_side: float,
    drop_front: float,
    crown_vol: float,
    side_vol: float,
    back_vol: float,
    wave_amp: float,
    part_x: float,
    mat_idx: int,
    vg_head: int,
    vgs_back: list[int] | None,
    vgs_left: list[int] | None,
    vgs_right: list[int] | None,
    az_segs: int = 36,
    v_segs: int = 12,
    shoulder_clear_y: float = 0.0,
    shoulder_clear_x: float = 0.0,
    scallop_amp: float = 0.012,
    open_face_arc: float = 0.0,
) -> None:
    """Build a continuous, gap-free lofted volumetric hair shell with organic grooves, scalloped hem & clean inner lining."""
    def proj(pt: Vector, out_off: float) -> Vector:
        ok, loc, nrm, _ = ref_body.closest_point_on_mesh(pt)
        if not ok:
            return pt
        return loc + nrm.normalized() * out_off

    # Build rings from crown apex pole down to scalloped hem (t = 0..1)
    # Note: Blender -Y = front (face), +Y = back (nape), +X = left
    outer_rings = []
    inner_rings = []
    ring_ts = []

    for iv in range(v_segs + 1):
        t = iv / float(v_segs)
        o_ring = []
        i_ring = []
        for ia in range(az_segs):
            ang = (ia / float(az_segs)) * math.tau
            dx = math.sin(ang)
            dy = -math.cos(ang)  # -1 at front (ang=0), +1 at back (ang=pi)
            front_w = max(0.0, -dy)
            back_w = max(0.0, dy)
            side_w = abs(dx)

            # Smooth blend of target hem drop around head (forehead hairline stays high above brow!)
            hem_z = (head_z - drop_side) * (side_w ** 1.3) + (head_z - drop_back) * (back_w ** 1.3)
            norm_w = (side_w ** 1.3) + (back_w ** 1.3)
            if norm_w > 1e-4:
                hem_z /= norm_w
            else:
                hem_z = head_z - drop_side

            if front_w > 0.0:
                # Raise front hairline cleanly above eyebrows so hair NEVER covers eyes or nose
                f_blend = front_w ** (1.6 if open_face_arc > 0.5 else 2.2)
                front_hem = head_z - drop_front
                hem_z = hem_z * (1.0 - f_blend) + front_hem * f_blend

            # Subtle natural scalloped wave along bottom edge (stronger on back/sides, gentle at front)
            scallop = math.sin(ang * 7.0 + 0.4) * 0.55 + math.cos(ang * 13.0 - 0.8) * 0.45
            hem_z += scallop * scallop_amp * (1.0 - front_w * 0.85) * (t ** 2)

            # Slight natural organic part indentation near crown top
            part_dist = abs(dx * 0.075 - part_x)
            part_dip = -0.0035 * math.exp(-(part_dist / 0.018) ** 2) * (1.0 - t) * max(0.0, 0.35 + front_w * 0.65)

            # Upper dome (t = 0..0.46) hugs skull with rich volume; lower drape (t = 0.46..1.0) hangs outside neck/shoulders
            vol = (crown_vol * (1.0 - min(1.0, t / 0.5)) + (side_vol * side_w + back_vol * back_w + crown_vol * 0.55 * front_w) * min(1.0, t / 0.5))
            groove = (math.sin(ang * 14.0 + t * 2.2) * 0.58 + math.sin(ang * 23.0 - t * 3.1) * 0.42) * wave_amp * math.sin(t * math.pi) * (1.0 - front_w * 0.55)
            # Taper bottom edge slightly inward/thinned so ends feather naturally
            end_taper = 1.0 - 0.35 * (max(0.0, (t - 0.80) / 0.20) ** 2)

            if t <= 0.48:
                u = t / 0.48
                # Polar angle from crown zenith toward equator/hairline
                z_cur = (top_z + 0.002) * (1.0 - u) + max(head_z + 0.006, hem_z) * u
                rad_base = 0.008 + 0.095 * math.sin(u * math.pi * 0.52)
                sample_pt = Vector((sc.x + dx * rad_base, sc.y + dy * rad_base * 1.08, z_cur))
                out_p = proj(sample_pt, max(0.002, vol * end_taper + groove + part_dip))
                in_p = proj(sample_pt, max(0.0005, (vol - 0.006) * 0.35))
            else:
                u = (t - 0.48) / 0.52
                z_eq = max(head_z + 0.006, hem_z)
                sample_eq = Vector((sc.x + dx * 0.102, sc.y + dy * 0.112, z_eq))
                eq_p = proj(sample_eq, max(0.004, vol + groove * 0.85))
                z_cur = z_eq * (1.0 - u) + hem_z * u
                # Flare smoothly over neck/shoulders so tips never stab shoulder blades
                flare_back = shoulder_clear_y * (u ** 1.35) * back_w
                flare_side = shoulder_clear_x * (u ** 1.25) * side_w
                wave_sway = math.sin(u * math.pi * 1.15) * 0.006 * (back_w + side_w * 0.5)
                out_p = Vector((
                    eq_p.x + dx * (flare_side + groove * 1.35),
                    eq_p.y + dy * (flare_back + wave_sway + groove * 0.90),
                    z_cur,
                ))
                # Soft feather inward near tips
                thick_loc = max(0.0025, 0.0075 * (1.0 - u * 0.72))
                radial_2d = Vector((dx, dy, 0.0))
                in_p = out_p - radial_2d * thick_loc

            vo = bm.verts.new(out_p)
            vi = bm.verts.new(in_p)

            # Smooth cosine-blended bone weights across hair spring chains (zero seam tearing!)
            for v in (vo, vi):
                dvert = v[deform_layer]
                if t <= 0.24 or (not vgs_back and not vgs_left and not vgs_right) or front_w > 0.72:
                    dvert[vg_head] = 1.0
                else:
                    u_ch = min(1.0, max(0.0, (t - 0.24) / 0.76))
                    w_head = max(0.0, 1.0 - u_ch * 2.1)
                    w_ch = 1.0 - w_head
                    if w_head > 1e-4:
                        dvert[vg_head] = w_head
                    # Azimuthal blend between Back (+Y), Left (+X), Right (-X)
                    w_l = max(0.0, dx) ** 1.6 if vgs_left else 0.0
                    w_r = max(0.0, -dx) ** 1.6 if vgs_right else 0.0
                    w_b = max(0.0, dy) ** 1.2 if vgs_back else 0.0
                    w_tot = w_l + w_r + w_b
                    if w_tot < 1e-4:
                        dvert[vg_head] = dvert.get(vg_head, 0.0) + w_ch
                    else:
                        for vg_chain, cw in ((vgs_left, w_l / w_tot), (vgs_right, w_r / w_tot), (vgs_back, w_b / w_tot)):
                            if not vg_chain or cw < 1e-4:
                                continue
                            nc = len(vg_chain)
                            pos_c = u_ch * (nc - 1)
                            i0 = min(nc - 2, int(pos_c))
                            fc = pos_c - i0
                            dvert[vg_chain[i0]] = dvert.get(vg_chain[i0], 0.0) + w_ch * cw * (1.0 - fc)
                            dvert[vg_chain[i0 + 1]] = dvert.get(vg_chain[i0 + 1], 0.0) + w_ch * cw * fc

            o_ring.append(vo)
            i_ring.append(vi)
        outer_rings.append(o_ring)
        inner_rings.append(i_ring)
        ring_ts.append(t)

    # Cap top crown apex pole cleanly (eliminates dark hole at crown center!)
    v_pole_o = bm.verts.new(proj(Vector((sc.x, sc.y, top_z + 0.004)), crown_vol))
    v_pole_o[deform_layer][vg_head] = 1.0
    for ia in range(az_segs):
        ian = (ia + 1) % az_segs
        f_cap = bm.faces.new((v_pole_o, outer_rings[0][ian], outer_rings[0][ia]))
        f_cap.smooth = True
        f_cap.material_index = mat_idx
        f_cap.normal_update()
        if f_cap.normal.z < 0.0:
            f_cap.normal_flip()
        for loop in f_cap.loops:
            loop[uv_layer].uv = (0.5, 0.0)

    head_norm_center = Vector((sc.x, sc.y, head_z + 0.05))
    inner_start = v_segs // 2  # Only build inner lining on lower hanging drape (eliminates upper-skull dark seams!)
    for iv in range(v_segs):
        t0, t1 = ring_ts[iv], ring_ts[iv + 1]
        for ia in range(az_segs):
            ian = (ia + 1) % az_segs
            u0 = (ia / float(az_segs)) * 4.0
            u1 = ((ia + 1) / float(az_segs)) * 4.0
            fo = bm.faces.new((outer_rings[iv][ia], outer_rings[iv][ian], outer_rings[iv + 1][ian], outer_rings[iv + 1][ia]))
            fo.smooth = True
            fo.material_index = mat_idx
            fo.normal_update()
            radial = fo.calc_center_median() - head_norm_center
            if fo.normal.dot(radial) < 0.0:
                fo.normal_flip()
            for loop, uv in zip(fo.loops, [(u0, t0), (u1, t0), (u1, t1), (u0, t1)]):
                loop[uv_layer].uv = uv

            if iv >= inner_start:
                fi = bm.faces.new((inner_rings[iv][ian], inner_rings[iv][ia], inner_rings[iv + 1][ia], inner_rings[iv + 1][ian]))
                fi.smooth = True
                fi.material_index = mat_idx
                fi.normal_update()
                if fi.normal.dot(radial) > 0.0:
                    fi.normal_flip()
                for loop, uv in zip(fi.loops, [(u1, t0), (u0, t0), (u0, t1), (u1, t1)]):
                    loop[uv_layer].uv = uv

    # Seal bottom hem rim cleanly (non-smooth edge so outer surface never darkens!)
    for ia in range(az_segs):
        ian = (ia + 1) % az_segs
        f_rim = bm.faces.new((outer_rings[-1][ia], outer_rings[-1][ian], inner_rings[-1][ian], inner_rings[-1][ia]))
        f_rim.smooth = False
        f_rim.material_index = mat_idx


def add_hair_bone_chains(arm: bpy.types.Object, landmarks: dict, scalp_pts: list[Vector]) -> None:
    """Create 5 symmetric spring-physics hair bone chains (14 bones total) with radial Bone Roll."""
    sc = sum(scalp_pts, Vector()) / max(1, len(scalp_pts))
    top_z = max(p.z for p in scalp_pts)
    back_y = max(p.y for p in scalp_pts)
    front_y = min(p.y for p in scalp_pts)
    head_z = landmarks["head_z"]
    head_center = Vector((0.0, sc.y, head_z))

    chains = {
        "Hair_Back": [
            Vector((0.0, back_y - 0.004, head_z + 0.025)),
            Vector((0.0, back_y + 0.018, head_z - 0.075)),
            Vector((0.0, back_y + 0.028, head_z - 0.175)),
            Vector((0.0, back_y + 0.032, head_z - 0.275)),
        ],
        "Hair_Left": [
            Vector((0.078, sc.y + 0.006, head_z + 0.032)),
            Vector((0.092, sc.y + 0.012, head_z - 0.058)),
            Vector((0.098, sc.y + 0.016, head_z - 0.148)),
            Vector((0.100, sc.y + 0.020, head_z - 0.245)),
        ],
        "Hair_Right": [
            Vector((-0.078, sc.y + 0.006, head_z + 0.032)),
            Vector((-0.092, sc.y + 0.012, head_z - 0.058)),
            Vector((-0.098, sc.y + 0.016, head_z - 0.148)),
            Vector((-0.100, sc.y + 0.020, head_z - 0.245)),
        ],
        "Hair_Bangs": [
            Vector((0.0, front_y + 0.016, top_z - 0.022)),
            Vector((0.0, front_y + 0.006, head_z + 0.058)),
            Vector((0.0, front_y + 0.006, head_z + 0.014)),
        ],
        "Hair_Tail": [
            Vector((0.0, back_y + 0.018, top_z - 0.048)),
            Vector((0.0, back_y + 0.070, head_z + 0.012)),
            Vector((0.0, back_y + 0.086, head_z - 0.105)),
            Vector((0.0, back_y + 0.082, head_z - 0.220)),
        ],
    }

    set_active(arm)
    bpy.ops.object.mode_set(mode="EDIT")
    head_eb = arm.data.edit_bones["Head"]
    for prefix, pts in chains.items():
        parent_eb = head_eb
        for idx in range(len(pts) - 1):
            eb = arm.data.edit_bones.new(f"{prefix}_{idx + 1:02d}")
            eb.head = pts[idx]
            eb.tail = pts[idx + 1]
            eb.parent = parent_eb
            radial = pts[idx] - head_center
            if radial.length < 1e-4:
                radial = Vector((0.0, -1.0, 0.0)) if prefix == "Hair_Bangs" else Vector((0.0, 1.0, 0.0))
            eb.align_roll(radial.normalized())
            parent_eb = eb
    bpy.ops.object.mode_set(mode="OBJECT")


def fit_mesh_outside_bodies(
    bm: bmesh.types.BMesh,
    all_bodies: list[bpy.types.Object] | None,
    head_center: Vector,
    min_clearance: float,
    min_z: float,
) -> None:
    """Push any hair vertex above min_z strictly outside the union skull envelope of Body_0..3."""
    if not all_bodies:
        return
    for v in bm.verts:
        if v.co.z < min_z:
            continue
        out_dir = v.co - head_center
        if out_dir.length < 1e-4:
            continue
        out_dir.normalize()
        push_needed = 0.0
        for b in all_bodies:
            ok, loc, nrm, _ = b.closest_point_on_mesh(v.co)
            if not ok:
                continue
            signed = (v.co - loc).dot(out_dir)
            if signed < min_clearance:
                need = min_clearance - signed
                if need > push_needed:
                    push_needed = need
        if push_needed > 0.0:
            v.co += out_dir * push_needed


def build_hair_variants(
    ref_body: bpy.types.Object,
    arm: bpy.types.Object,
    head_z: float,
    mats: dict[str, bpy.types.Material],
    all_bodies: list[bpy.types.Object] | None = None,
) -> list[bpy.types.Object]:
    scalp_verts = vg_indices(ref_body, "scalp")
    scalp_pts = [ref_body.data.vertices[i].co for i in scalp_verts] if scalp_verts else [Vector((0, 0, head_z + 0.09))]
    sc = sum(scalp_pts, Vector((0, 0, 0))) / len(scalp_pts)
    top_z = max(p.z for p in scalp_pts)
    back_y = max(p.y for p in scalp_pts)
    front_y = min(p.y for p in scalp_pts)
    head_center = Vector((sc.x, sc.y, head_z + 0.045))

    hair_objs = []
    for style in range(8):
        # Solid hair-colored scalp under-cap on ALL 8 styles (incl. Hair_3 buzzcut & Hair_6 mohawk!)
        # Guarantees zero exposed pale scalp across Body_0..3 from any angle or sprint animation.
        cap_thick = 0.0050
        hobj = extract_region_shell(
            ref_body,
            f"Hair_{style}",
            mats["hair"],
            lambda f: any(v.index in scalp_verts for v in f.verts) if scalp_verts else f.calc_center_median().z > head_z + 0.04,
            solidify_thickness=cap_thick,
            fold_fn=lambda co: 0.0036,
            uv_scale=1.6,
            smooth_borders=4,
        )
        # Lock skull cap 100% to Head so hairline never lifts away from scalp!
        for vg in list(hobj.vertex_groups):
            if vg.name != "Head":
                hobj.vertex_groups.remove(vg)
        add_single_bone_weight(hobj, "Head", 1.0)
        bm = bmesh.new()
        bm.from_mesh(hobj.data)
        fit_mesh_outside_bodies(bm, all_bodies, head_center, 0.0058, head_z + 0.035)
        bm.normal_update()
        # Keep separate reference of outer cap clearance before adding ribbons/shells
        cap_vert_set = set(bm.verts)

        if len(hobj.data.materials) < 2:
            hobj.data.materials.append(mats["leather"])

        uv_layer = bm.loops.layers.uv.verify()
        deform_layer = bm.verts.layers.deform.verify()

        vg_head = ensure_vg(hobj, "Head")
        vgs_back = [ensure_vg(hobj, f"Hair_Back_{k:02d}") for k in (1, 2, 3)]
        vgs_left = [ensure_vg(hobj, f"Hair_Left_{k:02d}") for k in (1, 2, 3)]
        vgs_right = [ensure_vg(hobj, f"Hair_Right_{k:02d}") for k in (1, 2, 3)]
        vgs_bangs = [ensure_vg(hobj, f"Hair_Bangs_{k:02d}") for k in (1, 2)]
        vgs_tail = [ensure_vg(hobj, f"Hair_Tail_{k:02d}") for k in (1, 2, 3)]

        def proj_skull(p: Vector, out_off: float = 0.0025) -> Vector:
            ok, loc, nrm, _ = ref_body.closest_point_on_mesh(p)
            return (loc + nrm.normalized() * out_off) if ok else p

        if style == 0:  # Short Crop (continuous 360° sculpted cap + broad overlapping crown locks)
            add_sculpted_hair_shell(
                bm, uv_layer, deform_layer, ref_body, sc, top_z, head_z, front_y, back_y,
                drop_back=0.056, drop_side=0.008, drop_front=-0.106,
                crown_vol=0.014, side_vol=0.012, back_vol=0.012, wave_amp=0.0022,
                part_x=0.014, mat_idx=0, vg_head=vg_head, vgs_back=None, vgs_left=None, vgs_right=None,
                az_segs=32, v_segs=9, scallop_amp=0.004,
            )
            for k in range(12):
                frac = (k / 11.0) * 2.0 - 1.0
                yaw = frac * 1.45
                rx = math.sin(yaw) * 0.068
                ry = -math.cos(yaw) * 0.072 + sc.y
                p0 = proj_skull(Vector((rx * 0.30, sc.y - 0.005, top_z - 0.006)), 0.011)
                p1 = proj_skull(Vector((rx * 0.72, (sc.y + ry) * 0.5, top_z - 0.016)), 0.013)
                p2 = proj_skull(Vector((rx * 0.94, ry, head_z + 0.066)), 0.010)
                add_hair_ribbon(bm, uv_layer, deform_layer, [p0, p1, p2], [0.036, 0.044, 0.018], [0.004, 0.005, 0.002], 0, vg_head, None, 0.22, 8, ref_body)

        elif style == 1:  # Tied Bun (continuous 360° combed-back dome + sculpted bun + leather tie + soft temple wisps)
            add_sculpted_hair_shell(
                bm, uv_layer, deform_layer, ref_body, sc, top_z, head_z, front_y, back_y,
                drop_back=0.048, drop_side=0.006, drop_front=-0.106,
                crown_vol=0.011, side_vol=0.010, back_vol=0.011, wave_amp=0.0014,
                part_x=0.0, mat_idx=0, vg_head=vg_head, vgs_back=None, vgs_left=None, vgs_right=None,
                az_segs=32, v_segs=9, scallop_amp=0.002, open_face_arc=1.0,
            )
            bun_c = Vector((0.0, back_y + 0.032, sc.z + 0.014))
            for k in range(12):
                ang = k * (math.tau / 12.0)
                bx = math.cos(ang) * 0.030
                bz = math.sin(ang) * 0.028
                add_hair_ribbon(
                    bm, uv_layer, deform_layer,
                    [proj_skull(Vector((bx * 0.45, back_y - 0.006, sc.z + bz * 0.45)), 0.008), bun_c + Vector((bx, 0.014, bz)), bun_c + Vector((bx * 0.14, 0.036, bz * 0.16))],
                    [0.034, 0.042, 0.016], [0.009, 0.011, 0.005], 0, vg_head, None, 0.28, 8, ref_body,
                )
            add_hair_ribbon(
                bm, uv_layer, deform_layer,
                [Vector((-0.028, back_y + 0.009, sc.z + 0.012)), Vector((0.0, back_y + 0.018, sc.z + 0.040)), Vector((0.028, back_y + 0.009, sc.z + 0.012))],
                [0.010, 0.010, 0.010], [0.006, 0.006, 0.006], 1, vg_head, None, 0.3, 6, ref_body,
            )
            for s in (-1.0, 1.0):
                side_vg = vgs_left if s > 0 else vgs_right
                b0 = proj_skull(Vector((s * 0.028, sc.y - 0.026, top_z - 0.012)), 0.009)
                b1 = proj_skull(Vector((s * 0.074, front_y + 0.056, head_z + 0.048)), 0.009)
                b2 = Vector((s * 0.088, front_y + 0.068, head_z - 0.006))
                add_hair_ribbon(bm, uv_layer, deform_layer, [b0, b1, b2], [0.018, 0.020, 0.005], [0.003, 0.003, 0.001], 0, vg_head, None, 0.18, 10, ref_body)
                add_hair_ribbon(
                    bm, uv_layer, deform_layer,
                    [bun_c + Vector((s * 0.010, 0.008, -0.012)), bun_c + Vector((s * 0.016, 0.024, -0.072)), bun_c + Vector((s * 0.020, 0.020, -0.140))],
                    [0.024, 0.026, 0.006], [0.005, 0.004, 0.0015], 0, vg_head, vgs_tail, 0.22, 10, ref_body,
                )

        elif style == 2:  # Tousled Medium (full 360° volumetric shell down to nape + side-swept tousled locks, ZERO bald back, ZERO bars over eyes!)
            add_sculpted_hair_shell(
                bm, uv_layer, deform_layer, ref_body, sc, top_z, head_z, front_y, back_y,
                drop_back=0.115, drop_side=0.062, drop_front=-0.098,
                crown_vol=0.018, side_vol=0.020, back_vol=0.018, wave_amp=0.0042,
                part_x=0.018, mat_idx=0, vg_head=vg_head, vgs_back=vgs_back, vgs_left=vgs_left, vgs_right=vgs_right,
                az_segs=36, v_segs=12, shoulder_clear_y=0.018, shoulder_clear_x=0.010, scallop_amp=0.012,
            )
            # Swept upper crown/side textured wave locks (staying cleanly above eyebrow line!)
            for k in range(16):
                frac = (k / 15.0) * 2.0 - 1.0
                yaw = frac * 2.55
                sx = math.sin(yaw) * 0.084
                sy = math.cos(yaw) * 0.088 + sc.y
                # Keep front fringe strictly sweeping to sides above brow
                if sy < sc.y - 0.04:
                    p0 = proj_skull(Vector((-0.018 + sx * 0.25, sc.y - 0.022, top_z - 0.006)), 0.016)
                    p1 = proj_skull(Vector((sx * 0.85 + 0.024 * (1.0 if sx >= 0 else -1.0), sy + 0.018, head_z + 0.072)), 0.016)
                    p2 = proj_skull(Vector((sx * 1.06 + (0.018 if sx >= 0 else -0.018), sy + 0.046, head_z + 0.036)), 0.014)
                    chain = vgs_left if sx >= 0 else vgs_right
                else:
                    p0 = proj_skull(Vector((sx * 0.35, sc.y + 0.006, top_z - 0.008)), 0.015)
                    p1 = proj_skull(Vector((sx * 0.90, sy, head_z + 0.032)), 0.020)
                    p2 = Vector((p1.x * 1.06, max(p1.y, sc.y + 0.022) + 0.016, head_z - 0.095 - 0.012 * math.sin(k * 1.7)))
                    chain = vgs_left if sx > 0.028 else (vgs_right if sx < -0.028 else vgs_back)
                add_hair_ribbon(bm, uv_layer, deform_layer, [p0, p1, p2], [0.038, 0.046, 0.014], [0.005, 0.006, 0.002], 0, vg_head, chain, 0.22, 10, ref_body)

        elif style == 4:  # Long Flowing Layered Volumetric Hair (seamless dome + full shoulder drape + soft curtain bangs, ZERO helmet seam!)
            add_sculpted_hair_shell(
                bm, uv_layer, deform_layer, ref_body, sc, top_z, head_z, front_y, back_y,
                drop_back=0.255, drop_side=0.175, drop_front=-0.106,
                crown_vol=0.016, side_vol=0.022, back_vol=0.022, wave_amp=0.0048,
                part_x=0.0, mat_idx=0, vg_head=vg_head, vgs_back=vgs_back, vgs_left=vgs_left, vgs_right=vgs_right,
                az_segs=36, v_segs=14, shoulder_clear_y=0.056, shoulder_clear_x=0.026, scallop_amp=0.016, open_face_arc=1.0,
            )
            # 16 broad overlapping outer flowing wave locks blended into the shell
            for k in range(16):
                frac = (k / 15.0) * 2.0 - 1.0
                yaw = frac * 2.05
                sx = math.sin(yaw) * 0.088
                sy = math.cos(yaw) * 0.092 + sc.y
                p0 = proj_skull(Vector((sx * 0.22, sc.y - 0.006 + math.cos(yaw) * 0.024, top_z - 0.006)), 0.013)
                p1 = proj_skull(Vector((sx * 0.80, (sc.y + sy) * 0.52, top_z - 0.028)), 0.021)
                p2 = proj_skull(Vector((sx * 1.04, sy + 0.006, head_z + 0.014)), 0.024)
                p3 = Vector((p2.x * 1.12, max(p2.y, sc.y + 0.044) + 0.026, head_z - 0.118))
                p4 = Vector((p2.x * 1.10, max(p2.y, sc.y + 0.044) + 0.056, head_z - 0.242 - (k % 3) * 0.016))
                chain = vgs_left if sx > 0.028 else (vgs_right if sx < -0.028 else vgs_back)
                add_hair_ribbon(bm, uv_layer, deform_layer, [p0, p1, p2, p3, p4], [0.036, 0.050, 0.054, 0.048, 0.010], [0.004, 0.006, 0.007, 0.005, 0.002], 0, vg_head, chain, 0.22, 14, ref_body)

            # Soft symmetric curtain bangs framing temples/cheekbones (starting cleanly at true hairline, clearing eyes completely!)
            for s in (-1.0, 1.0):
                side_vg = vgs_left if s > 0 else vgs_right
                for fk in range(2):
                    t = float(fk)
                    f0 = proj_skull(Vector((s * (0.014 + t * 0.014), sc.y - 0.032, head_z + 0.106)), 0.012)
                    f1 = proj_skull(Vector((s * (0.068 + t * 0.010), front_y + 0.038 + t * 0.014, head_z + 0.072)), 0.014)
                    f2 = Vector((s * (0.094 + t * 0.006), front_y + 0.062 + t * 0.014, head_z + 0.014))
                    f3 = Vector((s * (0.102 + t * 0.006), front_y + 0.076 + t * 0.016, head_z - 0.088 - t * 0.024))
                    add_hair_ribbon(bm, uv_layer, deform_layer, [f0, f1, f2, f3], [0.024, 0.030, 0.028, 0.007], [0.0035, 0.0045, 0.004, 0.0015], 0, vg_head, side_vg, 0.22, 12, ref_body)

        elif style == 5:  # High Ponytail (continuous volumetric dome + cohesive tapered sculpted tail + leather tie + soft wisps)
            add_sculpted_hair_shell(
                bm, uv_layer, deform_layer, ref_body, sc, top_z, head_z, front_y, back_y,
                drop_back=0.052, drop_side=0.008, drop_front=-0.106,
                crown_vol=0.012, side_vol=0.011, back_vol=0.012, wave_amp=0.0016,
                part_x=0.0, mat_idx=0, vg_head=vg_head, vgs_back=None, vgs_left=None, vgs_right=None,
                az_segs=32, v_segs=9, scallop_amp=0.003, open_face_arc=1.0,
            )
            tail_root = proj_skull(Vector((0.0, back_y + 0.008, top_z - 0.048)), 0.008)
            add_hair_ribbon(
                bm, uv_layer, deform_layer,
                [Vector((-0.020, back_y + 0.004, top_z - 0.048)), Vector((0.0, back_y + 0.024, top_z - 0.042)), Vector((0.020, back_y + 0.004, top_z - 0.048))],
                [0.010, 0.011, 0.010], [0.007, 0.007, 0.007], 1, vg_head, None, 0.28, 6, ref_body,
            )
            # Cohesive thick central ponytail core + 12 broad overlapping outer strands
            add_hair_ribbon(
                bm, uv_layer, deform_layer,
                [tail_root, tail_root + Vector((0.0, 0.056, -0.028)), tail_root + Vector((0.0, 0.072, -0.125)), tail_root + Vector((0.0, 0.058, -0.235))],
                [0.036, 0.068, 0.056, 0.014], [0.026, 0.042, 0.032, 0.008], 0, vg_head, vgs_tail, 0.35, 14, ref_body,
            )
            for k in range(12):
                ang = (k / 11.0 - 0.5) * 1.9
                ox = math.sin(ang) * 0.028
                oz = math.cos(ang) * 0.014 - 0.006
                p0 = tail_root + Vector((ox * 0.4, 0.002, oz * 0.4))
                p1 = tail_root + Vector((ox * 1.15, 0.062 + oz * 0.4, -0.030 + oz))
                p2 = tail_root + Vector((ox * 1.38, 0.078 + oz * 0.3, -0.122))
                p3 = tail_root + Vector((ox * 1.05, 0.062, -0.242 - (k % 2) * 0.018))
                add_hair_ribbon(bm, uv_layer, deform_layer, [p0, p1, p2, p3], [0.024, 0.034, 0.028, 0.007], [0.006, 0.007, 0.005, 0.002], 0, vg_head, vgs_tail, 0.25, 12, ref_body)
            for s in (-1.0, 1.0):
                side_vg = vgs_left if s > 0 else vgs_right
                add_hair_ribbon(
                    bm, uv_layer, deform_layer,
                    [proj_skull(Vector((s * 0.024, sc.y - 0.030, top_z - 0.012)), 0.008), proj_skull(Vector((s * 0.076, front_y + 0.058, head_z + 0.046)), 0.008), Vector((s * 0.088, front_y + 0.070, head_z - 0.006))],
                    [0.014, 0.016, 0.004], [0.0025, 0.0022, 0.001], 0, vg_head, None, 0.18, 10, ref_body,
                )

        elif style == 6:  # Mohawk Ridge (cohesive sculpted central crest)
            add_hair_ribbon(
                bm, uv_layer, deform_layer,
                [proj_skull(Vector((0.0, front_y + 0.028, top_z - 0.018)), 0.009), Vector((0.0, sc.y, top_z + 0.046)), proj_skull(Vector((0.0, back_y - 0.008, head_z + 0.018)), 0.022)],
                [0.032, 0.046, 0.028], [0.034, 0.056, 0.036], 0, vg_head, None, 0.35, 14, ref_body,
            )
            for k in range(10):
                t = k / 9.0
                y = front_y + 0.030 + t * ((back_y - front_y) - 0.038)
                z = top_z - 0.024 * (t - 0.4) ** 2
                add_hair_ribbon(
                    bm, uv_layer, deform_layer,
                    [proj_skull(Vector((0.0, y, z - 0.010)), 0.004), Vector((0.0, y + 0.008, z + 0.044)), Vector((0.0, y + 0.018, z + 0.078))],
                    [0.030, 0.026, 0.008], [0.010, 0.008, 0.0025], 0, vg_head, None, 0.28, 8, ref_body,
                )

        elif style == 7:  # Side-Swept Bob / Fringe (full 360° chin-length bob + diagonal brow-clearing fringe, ZERO bald back, ZERO sticks over eyes!)
            add_sculpted_hair_shell(
                bm, uv_layer, deform_layer, ref_body, sc, top_z, head_z, front_y, back_y,
                drop_back=0.105, drop_side=0.072, drop_front=-0.098,
                crown_vol=0.016, side_vol=0.020, back_vol=0.018, wave_amp=0.0032,
                part_x=-0.024, mat_idx=0, vg_head=vg_head, vgs_back=vgs_back, vgs_left=vgs_left, vgs_right=vgs_right,
                az_segs=36, v_segs=12, shoulder_clear_y=0.016, shoulder_clear_x=0.012, scallop_amp=0.008, open_face_arc=1.0,
            )
            # Smooth diagonal side-swept fringe curving ABOVE the eyes toward the right temple (-X)
            for fk in range(3):
                ft = fk / 2.0
                p0 = proj_skull(Vector((0.026 - ft * 0.010, sc.y - 0.034, top_z - 0.008)), 0.014)
                p1 = proj_skull(Vector((0.004 - ft * 0.022, front_y + 0.006 + ft * 0.008, head_z + 0.088 - ft * 0.006)), 0.014)
                p2 = proj_skull(Vector((-0.056 - ft * 0.018, front_y + 0.028 + ft * 0.012, head_z + 0.068 - ft * 0.010)), 0.015)
                p3 = Vector((-0.086 - ft * 0.008, front_y + 0.056 + ft * 0.014, head_z + 0.012 - ft * 0.022))
                add_hair_ribbon(bm, uv_layer, deform_layer, [p0, p1, p2, p3], [0.024, 0.030, 0.028, 0.010], [0.0035, 0.0045, 0.004, 0.0015], 0, vg_head, vgs_right, 0.22, 12, ref_body)
            # Soft left-side temple bob framing (behind left eye)
            add_hair_ribbon(
                bm, uv_layer, deform_layer,
                [proj_skull(Vector((0.034, sc.y - 0.026, top_z - 0.010)), 0.013), proj_skull(Vector((0.082, front_y + 0.048, head_z + 0.040)), 0.016), Vector((0.092, front_y + 0.062, head_z - 0.068))],
                [0.026, 0.034, 0.012], [0.004, 0.005, 0.002], 0, vg_head, vgs_left, 0.22, 10, ref_body,
            )

        # Union-envelope clearance on added outer shell/ribbon vertices so Body_0..3 never poke through!
        outer_extra_verts = [v for v in bm.verts if v not in cap_vert_set and v.co.z >= head_z + 0.055]
        if all_bodies and outer_extra_verts:
            for v in outer_extra_verts:
                out_dir = v.co - head_center
                if out_dir.length < 1e-4:
                    continue
                out_dir.normalize()
                push_needed = 0.0
                for b in all_bodies:
                    ok, loc, _, _ = b.closest_point_on_mesh(v.co)
                    if not ok:
                        continue
                    signed = (v.co - loc).dot(out_dir)
                    if signed < 0.0075:
                        need = 0.0075 - signed
                        if need > push_needed:
                            push_needed = need
                if push_needed > 0.0:
                    v.co += out_dir * push_needed

        # Hard Crown Weight Lock (v19): strictly lock entire crown/part/upper temples to 100% Head
        # so HairSpringBone ONLY sways mid-shaft and ends below ear/nape level (zero exposed scalp mid-sprint!).
        crown_lock_z = head_z + 0.045
        ramp_low_z = head_z + 0.005
        for v in bm.verts:
            dvert = v[deform_layer]
            if v in cap_vert_set or v.co.z >= crown_lock_z:
                for k in list(dvert.keys()):
                    del dvert[k]
                dvert[vg_head] = 1.0
            elif v.co.z >= ramp_low_z:
                ramp = (crown_lock_z - v.co.z) / max(1e-4, crown_lock_z - ramp_low_z)
                spring_keys = [k for k in dvert.keys() if k != vg_head]
                if spring_keys:
                    head_w = dvert.get(vg_head, 0.0)
                    spring_sum = 0.0
                    for k in spring_keys:
                        scaled = dvert[k] * ramp
                        dvert[k] = scaled
                        spring_sum += scaled
                    target_head = max(0.0, 1.0 - spring_sum)
                    if target_head > 1e-4 or head_w > 1e-4:
                        dvert[vg_head] = target_head
                    total_w = sum(dvert.values())
                    if total_w > 1e-5:
                        for k in list(dvert.keys()):
                            dvert[k] /= total_w

        bm.normal_update()
        bm.to_mesh(hobj.data)
        bm.free()
        if not hobj.data.uv_layers:
            hobj.data.uv_layers.new(name="UVMap")
        for p in hobj.data.polygons:
            p.use_smooth = True
        hobj.modifiers.new("Armature", "ARMATURE").object = arm
        hobj.parent = arm
        hair_objs.append(hobj)

    return hair_objs


def build_facial_hair_and_accessories(ref_body: bpy.types.Object, arm: bpy.types.Object, landmarks: dict, mats: dict[str, bpy.types.Material]) -> tuple[list[bpy.types.Object], list[bpy.types.Object]]:
    head_z = landmarks["head_z"]
    neck_z = landmarks["neck_z"]
    lips = landmarks["lips_center"]
    scalp_pts = [ref_body.data.vertices[i].co for i in vg_indices(ref_body, "scalp")]
    sc = sum(scalp_pts, Vector()) / max(1, len(scalp_pts))
    top_z = max(p.z for p in scalp_pts)

    facial = []
    # Leave mouth gap cleanly visible around lips_center and blend perimeter softly into skin!
    for idx in (1, 2, 3):
        def beard_pred(f, mode=idx):
            c = f.calc_center_median()
            if c.y > lips.y + 0.045:
                return False
            # Keep lips opening clear
            if abs(c.x) < 0.026 and (lips.z - 0.010) <= c.z <= (lips.z + 0.006):
                return False
            if mode == 3:
                return abs(c.x) < 0.034 and (lips.z - 0.064) <= c.z <= (lips.z + 0.015)
            return abs(c.x) < (0.062 if mode == 1 else 0.068) and (lips.z - 0.072) <= c.z <= (lips.z + 0.016)

        thick = 0.0012 if idx == 1 else (0.0048 if idx == 2 else 0.0036)
        fb = extract_region_shell(
            ref_body, f"FacialHair_{idx}", mats["hair"], beard_pred, solidify_thickness=thick,
            fold_fn=(lambda co, m=idx: (0.0003 if m == 1 else 0.0006) + (0.0022 if m == 2 and co.z < lips.z - 0.02 else 0.0)),
            uv_scale=1.8, smooth_borders=14,
        )
        bm_f = bmesh.new()
        bm_f.from_mesh(fb.data)
        x_lim = 0.028 if idx == 3 else (0.054 if idx == 1 else 0.060)
        perim = [v for v in bm_f.verts if abs(v.co.x) > x_lim or v.co.z > lips.z + 0.010]
        if perim:
            for v in perim:
                ok_c, loc_c, nrm_c, _ = ref_body.closest_point_on_mesh(v.co)
                if ok_c:
                    v.co = v.co * 0.45 + (loc_c + nrm_c.normalized() * 0.0006) * 0.55
            for _ in range(4):
                bmesh.ops.smooth_vert(bm_f, verts=perim, factor=0.55, use_axis_x=True, use_axis_y=True, use_axis_z=True)
        bm_f.normal_update()
        bm_f.to_mesh(fb.data)
        bm_f.free()
        add_single_bone_weight(fb, "Head", 1.0)
        fb.modifiers.new("Armature", "ARMATURE").object = arm
        fb.parent = arm
        facial.append(fb)

    accessories = []
    # Accessory_1: Survivor Forehead Bandana + Back Tails (smooth ribbon)
    band_z = head_z + 0.055
    pts_b = [Vector((math.cos(a) * 0.11, math.sin(a) * 0.12 + sc.y, band_z)) for a in [i * math.tau / 18 for i in range(19)]]
    a1 = build_surface_strap(ref_body, "Accessory_1", pts_b, width=0.044, thick=0.006, out_offset=0.007, mat_a=mats["tunic"])
    bm = bmesh.new()
    bm.from_mesh(a1.data)
    back_y = max(v.co.y for v in a1.data.vertices)
    add_strand_curve_to_bmesh(bm, [Vector((0.01, back_y, band_z)), Vector((0.028, back_y + 0.03, band_z - 0.03)), Vector((0.042, back_y + 0.045, band_z - 0.10))], [0.018, 0.016, 0.009], 0, 0.35)
    add_strand_curve_to_bmesh(bm, [Vector((-0.01, back_y, band_z)), Vector((-0.025, back_y + 0.032, band_z - 0.035)), Vector((-0.035, back_y + 0.042, band_z - 0.09))], [0.016, 0.014, 0.008], 0, 0.35)
    bm.normal_update()
    bm.to_mesh(a1.data)
    bm.free()
    add_single_bone_weight(a1, "Head", 1.0)
    a1.modifiers.new("Armature", "ARMATURE").object = arm
    a1.parent = arm
    accessories.append(a1)

    # Accessory_2: Explorer Wide-Brim Leather Hat
    m2 = bpy.data.meshes.new("Mesh_Accessory_2")
    a2 = bpy.data.objects.new("Accessory_2", m2)
    bpy.context.collection.objects.link(a2)
    a2.data.materials.append(mats["leather"])
    a2.data.materials.append(mats["tunic"])
    bm = bmesh.new()
    hat_center = Vector((0.0, sc.y + 0.004, top_z - 0.038))
    b_in, b_out, segs = 0.095, 0.195, 32
    v_in, v_out = [], []
    for s in range(segs):
        ang = (s / segs) * math.tau
        wave = math.sin(ang * 2.0) * 0.008 - math.cos(ang) * 0.006
        v_in.append(bm.verts.new(hat_center + Vector((math.cos(ang) * b_in, math.sin(ang) * b_in * 1.12, 0.0))))
        v_out.append(bm.verts.new(hat_center + Vector((math.cos(ang) * b_out, math.sin(ang) * b_out * 1.10, wave))))
    for s in range(segs):
        sn = (s + 1) % segs
        f = bm.faces.new((v_in[s], v_out[s], v_out[sn], v_in[sn]))
        f.smooth = True
        f.material_index = 0
    c_rings = []
    for row, (rz, rx, ry) in enumerate([(0.0, 0.095, 0.106), (0.04, 0.092, 0.102), (0.09, 0.082, 0.092), (0.102, 0.045, 0.055)]):
        ring = []
        for s in range(segs):
            ang = (s / segs) * math.tau
            pinch = 1.0 - (0.16 if row >= 2 and abs(math.cos(ang)) > 0.45 and math.sin(ang) < 0.2 else 0.0)
            ring.append(bm.verts.new(hat_center + Vector((math.cos(ang) * rx * pinch, math.sin(ang) * ry, rz))))
        c_rings.append(ring)
    for r in range(len(c_rings) - 1):
        mat_i = 1 if r == 0 else 0
        for s in range(segs):
            sn = (s + 1) % segs
            f = bm.faces.new((c_rings[r][s], c_rings[r][sn], c_rings[r + 1][sn], c_rings[r + 1][s]))
            f.smooth = True
            f.material_index = mat_i
    top_f = bm.faces.new(c_rings[-1])
    top_f.smooth = True
    bm.normal_update()
    bm.to_mesh(a2.data)
    bm.free()
    set_active(a2)
    sol = a2.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = 0.005
    bpy.ops.object.modifier_apply(modifier=sol.name)
    smart_uv_unwrap(a2)
    add_single_bone_weight(a2, "Head", 1.0)
    a2.modifiers.new("Armature", "ARMATURE").object = arm
    a2.parent = arm
    accessories.append(a2)

    # Accessory_3: Closed smooth snug wrapped travel neck scarf + soft draped front tail
    m3 = bpy.data.meshes.new("Mesh_Accessory_3")
    a3 = bpy.data.objects.new("Accessory_3", m3)
    bpy.context.collection.objects.link(a3)
    a3.data.materials.append(mats["tunic"])
    bm = bmesh.new()
    segs_u, segs_v = 24, 10
    rx_s, ry_s, r_tube = 0.066, 0.072, 0.018
    loop_rings = []
    for iu in range(segs_u):
        ang_u = (iu / segs_u) * math.tau
        cu = Vector((math.cos(ang_u) * rx_s, math.sin(ang_u) * ry_s - 0.018, neck_z - 0.022 + math.sin(ang_u) * 0.006))
        rad_dir = Vector((math.cos(ang_u), math.sin(ang_u), 0.0)).normalized()
        ring = []
        for iv in range(segs_v):
            ang_v = (iv / segs_v) * math.tau
            off = rad_dir * (math.cos(ang_v) * r_tube * 0.80) + Vector((0.0, 0.0, math.sin(ang_v) * r_tube * 1.10))
            ring.append(bm.verts.new(cu + off))
        loop_rings.append(ring)
    for iu in range(segs_u):
        iun = (iu + 1) % segs_u
        for iv in range(segs_v):
            ivn = (iv + 1) % segs_v
            f = bm.faces.new((loop_rings[iu][iv], loop_rings[iun][iv], loop_rings[iun][ivn], loop_rings[iu][ivn]))
            f.smooth = True
            f.material_index = 0
    front_y = -ry_s - 0.018
    tail_raw = [
        Vector((-0.022, front_y - 0.004, neck_z - 0.028)),
        Vector((-0.026, front_y - 0.018, neck_z - 0.085)),
        Vector((-0.030, front_y - 0.022, neck_z - 0.145)),
        Vector((-0.032, front_y - 0.020, neck_z - 0.195)),
    ]
    tail_proj = []
    for p in tail_raw:
        ok, loc, nrm, _ = ref_body.closest_point_on_mesh(p)
        tail_proj.append(loc + nrm.normalized() * 0.014 if ok else p)
    add_strand_curve_to_bmesh(bm, tail_proj, [0.022, 0.026, 0.024, 0.016], 0, 0.28)
    bm.normal_update()
    bm.to_mesh(a3.data)
    bm.free()
    smart_uv_unwrap(a3)
    transfer_weights_nearest(ref_body, a3)
    a3.modifiers.new("Armature", "ARMATURE").object = arm
    a3.parent = arm
    accessories.append(a3)

    return facial, accessories


def _bone_head(b) -> Vector:
    return b.head_local.copy() if hasattr(b, "head_local") else b.head.copy()


def _bone_tail(b) -> Vector:
    return b.tail_local.copy() if hasattr(b, "tail_local") else b.tail.copy()


def compute_rest_palm_frame(bones, side: str) -> tuple[Vector, Vector, Vector, Vector]:
    """Compute exact (palm_center, palm_in, hand_fwd, knuckle_axis) in armature rest space."""
    hand = bones[f"{side}Hand"]
    mid = bones.get(f"{side}MiddleProximal")
    idx = bones.get(f"{side}IndexProximal")
    pky = bones.get(f"{side}LittleProximal")

    h_head = _bone_head(hand)
    m_head = _bone_head(mid) if mid else _bone_tail(hand)
    palm_center = h_head * 0.48 + m_head * 0.52

    if idx and pky:
        knuckle_axis = (_bone_head(idx) - _bone_head(pky)).normalized()
        raw_fwd = m_head - h_head
        hand_fwd = (raw_fwd - knuckle_axis * raw_fwd.dot(knuckle_axis)).normalized()
        palm_in = hand_fwd.cross(knuckle_axis).normalized()
        inward_hint = Vector((1.0 if side == "Right" else -1.0, -0.25, -1.0)).normalized()
        if palm_in.dot(inward_hint) < 0.0:
            palm_in = -palm_in
    else:
        hand_fwd = (_bone_tail(hand) - h_head).normalized()
        knuckle_axis = Vector((0.0, 0.0, 1.0))
        palm_in = Vector((1.0 if side == "Right" else -1.0, 0.0, 0.0))

    return palm_center, palm_in, hand_fwd, knuckle_axis


def normalize_body_bone_rolls(arm: bpy.types.Object) -> None:
    """Align spine, leg, foot, toe, and arm Bone Rolls to canonical sagittal/anatomical hinge planes.

    Character frame in CHAR_Survivor_Master.blend: Facing -Y, Left +X, Up +Z.
    Does NOT touch LeftHand/RightHand, the 30 finger bones, or the 14 HairSpringBone chains.
    """
    set_active(arm)
    bpy.ops.object.mode_set(mode="EDIT")
    eb = arm.data.edit_bones

    # Spine chain: local +Z faces forward (-Y), so local +X == (+1, 0, 0)
    for name in ("Hips", "Spine", "Chest", "UpperChest", "Neck", "Head"):
        b = eb.get(name)
        if b is not None:
            b.align_roll(Vector((0.0, -1.0, 0.0)))

    # Thighs & shins: local +Z points back (+Y), bone points down (-Z) -> co-planar local +X == (+1, 0, 0)
    for name in ("LeftUpperLeg", "RightUpperLeg", "LeftLowerLeg", "RightLowerLeg"):
        b = eb.get(name)
        if b is not None:
            b.align_roll(Vector((0.0, 1.0, 0.0)))

    # Feet & toes: local +Z points down (-Z), bone points forward (-Y) -> pure sagittal local +X == (+1, 0, 0)
    for name in ("LeftFoot", "RightFoot", "LeftToes", "RightToes"):
        b = eb.get(name)
        if b is not None:
            b.align_roll(Vector((0.0, 0.0, -1.0)))

    # Upper arms & forearms: canonical forward +Z roll (hands & 30 fingers stay untouched for FingerAlign/Grip)
    for name in ("LeftUpperArm", "RightUpperArm", "LeftLowerArm", "RightLowerArm"):
        b = eb.get(name)
        if b is not None:
            b.align_roll(Vector((0.0, -1.0, 0.0)))

    # Log verified rolls
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.ops.object.mode_set(mode="EDIT")
    eb = arm.data.edit_bones
    for n in ("Hips", "Spine", "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "LeftToes", "RightUpperLeg", "RightLowerLeg", "RightFoot", "RightToes"):
        b = eb.get(n)
        if b is not None:
            print(
                f"[CharBuild] NormRoll {n:14s} roll={math.degrees(b.roll):6.1f}deg "
                f"x={tuple(round(c, 2) for c in b.x_axis)} y={tuple(round(c, 2) for c in b.y_axis)} z={tuple(round(c, 2) for c in b.z_axis)}"
            )
    bpy.ops.object.mode_set(mode="OBJECT")


def normalize_finger_bone_rolls(arm: bpy.types.Object) -> None:
    """Align all 30 finger bones so local +X is the exact single anatomical flexion hinge axis."""
    set_active(arm)
    bpy.ops.object.mode_set(mode="EDIT")
    eb = arm.data.edit_bones
    for side in ("Left", "Right"):
        _, palm_in, _, knuckle_axis = compute_rest_palm_frame(eb, side)
        # Solver-verified: -knuckle_axis wraps Thumb cleanly across dowel front (rad ~0.022m, axial ~-0.027m)
        thumb_flex = (-knuckle_axis).normalized()
        for finger in ("Index", "Middle", "Ring", "Little"):
            for seg in ("Proximal", "Intermediate", "Distal"):
                b = eb.get(f"{side}{finger}{seg}")
                if b is not None:
                    b.align_roll(palm_in)
        for seg in ("Proximal", "Intermediate", "Distal"):
            tb = eb.get(f"{side}Thumb{seg}")
            if tb is not None:
                tb.align_roll(thumb_flex)
    bpy.ops.object.mode_set(mode="OBJECT")


def calibrate_grip_socket_to_finger_hole(arm: bpy.types.Object, side: str, sock_name: str, rest_frames: dict) -> None:
    """Measure the exact geometric center of the 5-finger circular grip hole at grip pose and place the socket bone there."""
    set_active(arm)
    bpy.ops.object.mode_set(mode="POSE")
    for pb in arm.pose.bones:
        pb.location = (0.0, 0.0, 0.0)
        pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
    bpy.context.view_layer.update()

    # Apply the exact canonical tool-grip finger wrap (Ø ~0.034 m circular hole)
    curl_fingers_anatomical(arm, side, rest_frames, "grip")
    bpy.context.view_layer.update()

    hand_pb = arm.pose.bones[f"{side}Hand"]
    hand_rest_m = arm.data.bones[f"{side}Hand"].matrix_local.copy()
    hand_pose_inv = hand_pb.matrix.inverted()
    palm_center_r, palm_in_r, hand_fwd_r, knuckle_axis_r = rest_frames[side]

    # Convert rest palm basis into Hand-local space
    hand_rest_inv3 = hand_rest_m.to_3x3().inverted()
    palm_center_l = hand_rest_m.inverted() @ palm_center_r
    palm_in_l = (hand_rest_inv3 @ palm_in_r).normalized()
    hand_fwd_l = (hand_rest_inv3 @ hand_fwd_r).normalized()
    knuckle_l = (hand_rest_inv3 @ knuckle_axis_r).normalized()

    # Gather inner curled finger-arch points in Hand-local space (pose-time)
    arch_pts_l: list[Vector] = []
    for finger in ("Index", "Middle", "Ring", "Little"):
        pb_int = arm.pose.bones.get(f"{side}{finger}Intermediate")
        pb_dst = arm.pose.bones.get(f"{side}{finger}Distal")
        if pb_int is not None:
            p_mid = (pb_int.head + pb_int.tail) * 0.5
            arch_pts_l.append(hand_pose_inv @ p_mid)
        if pb_dst is not None:
            arch_pts_l.append(hand_pose_inv @ pb_dst.head)

    tb_int = arm.pose.bones.get(f"{side}ThumbIntermediate")
    tb_dst = arm.pose.bones.get(f"{side}ThumbDistal")
    thumb_pts_l: list[Vector] = []
    if tb_int is not None:
        thumb_pts_l.append(hand_pose_inv @ ((tb_int.head + tb_int.tail) * 0.5))
    if tb_dst is not None:
        thumb_pts_l.append(hand_pose_inv @ tb_dst.head)

    if arch_pts_l:
        avg_arch = sum(arch_pts_l, Vector((0.0, 0.0, 0.0))) / len(arch_pts_l)
        wall_palm_in = (avg_arch - palm_center_l).dot(palm_in_l)
        wall_fwd = (avg_arch - palm_center_l).dot(hand_fwd_l)
        # Inner palm skin pad sits ~+0.008m along palm_in; inner finger pad sits ~-0.007m from bone centerline
        est_diam = max(0.024, wall_palm_in - 0.015)
        hole_palm_in = max(0.020, min(0.036, 0.008 + est_diam * 0.5))
        hole_fwd = max(0.002, min(0.024, wall_fwd * 0.42))
    else:
        hole_palm_in = 0.026
        hole_fwd = 0.008
        est_diam = 0.034

    if thumb_pts_l:
        avg_thumb = sum(thumb_pts_l, Vector((0.0, 0.0, 0.0))) / len(thumb_pts_l)
        thumb_in = (avg_thumb - palm_center_l).dot(palm_in_l)
        # Bias gently toward thumb opposition plane without leaving palm cavity
        hole_palm_in = max(0.020, min(0.036, hole_palm_in * 0.78 + thumb_in * 0.22))

    # Align shaft axis precisely along the curled knuckles (Index -> Little)
    idx_p = arm.pose.bones.get(f"{side}IndexIntermediate")
    lit_p = arm.pose.bones.get(f"{side}LittleIntermediate")
    axis_l = knuckle_l.copy()
    if idx_p is not None and lit_p is not None:
        raw_axis = ((hand_pose_inv @ idx_p.head) - (hand_pose_inv @ lit_p.head)).normalized()
        if raw_axis.dot(knuckle_l) < 0.0:
            raw_axis = -raw_axis
        axis_l = (knuckle_l * 0.65 + raw_axis * 0.35).normalized()

    hole_center_l = palm_center_l + palm_in_l * hole_palm_in + hand_fwd_l * hole_fwd
    hole_center_arm = hand_rest_m @ hole_center_l
    hole_axis_arm = (hand_rest_m.to_3x3() @ axis_l).normalized()
    roll_arm = (hand_rest_m.to_3x3() @ hand_fwd_l).normalized()

    # Reset pose before entering EDIT mode
    for pb in arm.pose.bones:
        pb.location = (0.0, 0.0, 0.0)
        pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
    bpy.ops.object.mode_set(mode="EDIT")
    sock = arm.data.edit_bones.get(sock_name)
    if sock is not None:
        sock.head = hole_center_arm
        sock.tail = hole_center_arm + hole_axis_arm * 0.08
        sock.align_roll(roll_arm)
    bpy.ops.object.mode_set(mode="OBJECT")
    print(f"[CharBuild] CalibratedHole {sock_name} ({side}): offset_palm_in={hole_palm_in:.4f}m, offset_hand_fwd={hole_fwd:.4f}m, est_hole_diam={est_diam:.4f}m")


def add_dual_grip_socket_bones(arm: bpy.types.Object, right_name: str, left_name: str, right_palm_name: str | None = None) -> None:
    normalize_finger_bone_rolls(arm)
    set_active(arm)
    bpy.ops.object.mode_set(mode="EDIT")
    eb = arm.data.edit_bones
    for side, sock_name in (("Right", right_name), ("Left", left_name)):
        hand = eb[f"{side}Hand"]
        palm_center, palm_in, hand_fwd, knuckle_axis = compute_rest_palm_frame(eb, side)
        print(f"[CharBuild] RestPalm {sock_name} ({side}): palm_in={tuple(round(v, 3) for v in palm_in)}, shaft={tuple(round(v, 3) for v in knuckle_axis)}")
        sock = eb.new(sock_name)
        sock.parent = hand
        sock.head = palm_center + palm_in * 0.026
        sock.tail = sock.head + knuckle_axis * 0.08
        sock.align_roll(hand_fwd)
        if side == "Right" and right_palm_name:
            # +Y local points strictly out of palm skin (palm_in); center shifted distally toward middle knuckles so items sit flush on palm pad
            h_head = _bone_head(hand)
            mid_b = eb.get(f"{side}MiddleProximal")
            m_head = _bone_head(mid_b) if mid_b else _bone_tail(hand)
            carry_center = h_head * 0.14 + m_head * 0.86
            psock = eb.new(right_palm_name)
            psock.parent = hand
            psock.head = carry_center + palm_in * 0.024
            psock.tail = psock.head + palm_in * 0.08
            psock.align_roll(knuckle_axis)
            print(f"[CharBuild] RestPalm {right_palm_name} (Right): up={tuple(round(v, 3) for v in palm_in)}, roll={tuple(round(v, 3) for v in knuckle_axis)}")
    bpy.ops.object.mode_set(mode="OBJECT")

    # Calibrate both grip sockets strictly to the measured geometric center of the 5-finger hole
    rest_frames_cal = {
        "Right": compute_rest_palm_frame(arm.data.bones, "Right"),
        "Left": compute_rest_palm_frame(arm.data.bones, "Left"),
    }
    calibrate_grip_socket_to_finger_hole(arm, "Right", right_name, rest_frames_cal)
    calibrate_grip_socket_to_finger_hole(arm, "Left", left_name, rest_frames_cal)


def align_palm_up(arm: bpy.types.Object, lower_arm_name: str, hand_name: str, palm_sock_name: str, desired_palm_up: Vector) -> None:
    """Distribute supination twist anatomically (60% LowerArm, 40% Hand) so palm socket +Y points toward desired_palm_up."""
    bpy.context.view_layer.update()
    la_pb = arm.pose.bones[lower_arm_name]
    h_pb = arm.pose.bones[hand_name]
    p_pb = arm.pose.bones[palm_sock_name]
    axis = la_pb.matrix.col[1].to_3d().normalized()
    cur_up = p_pb.matrix.col[1].to_3d()
    cur_p = cur_up - axis * cur_up.dot(axis)
    des_p = desired_palm_up - axis * desired_palm_up.dot(axis)
    if cur_p.length < 1e-4 or des_p.length < 1e-4:
        return
    cur_p.normalize()
    des_p.normalize()
    total_angle = math.atan2(axis.dot(cur_p.cross(des_p)), max(-1.0, min(1.0, cur_p.dot(des_p))))
    # 60% forearm supination
    la_head = la_pb.matrix.translation.copy()
    la_m = Quaternion(axis, total_angle * 0.60).to_matrix().to_4x4() @ la_pb.matrix
    la_m.translation = la_head
    la_pb.matrix = la_m
    bpy.context.view_layer.update()
    # Remaining angle onto Hand (clamped via fresh projection so palm hits desired_palm_up cleanly)
    h_axis = h_pb.matrix.col[1].to_3d().normalized()
    cur_up2 = p_pb.matrix.col[1].to_3d()
    cur_p2 = cur_up2 - h_axis * cur_up2.dot(h_axis)
    des_p2 = desired_palm_up - h_axis * desired_palm_up.dot(h_axis)
    if cur_p2.length > 1e-4 and des_p2.length > 1e-4:
        cur_p2.normalize()
        des_p2.normalize()
        rem_angle = math.atan2(h_axis.dot(cur_p2.cross(des_p2)), max(-1.0, min(1.0, cur_p2.dot(des_p2))))
        h_head = h_pb.matrix.translation.copy()
        h_m = Quaternion(h_axis, rem_angle).to_matrix().to_4x4() @ h_pb.matrix
        h_m.translation = h_head
        h_pb.matrix = h_m
        bpy.context.view_layer.update()


def align_socket_upright(arm: bpy.types.Object, hand_name: str, sock_name: str, desired_up: Vector) -> None:
    """Twist hand around its forward Y-axis so the child grip socket's +Y axis aligns with desired_up."""
    bpy.context.view_layer.update()
    h_pb = arm.pose.bones[hand_name]
    s_pb = arm.pose.bones[sock_name]
    fwd = h_pb.matrix.col[1].to_3d().normalized()
    cur_up = s_pb.matrix.col[1].to_3d()
    cur_p = cur_up - fwd * cur_up.dot(fwd)
    des_p = desired_up - fwd * desired_up.dot(fwd)
    if cur_p.length < 1e-4 or des_p.length < 1e-4:
        return
    cur_p.normalize()
    des_p.normalize()
    angle = math.atan2(fwd.dot(cur_p.cross(des_p)), max(-1.0, min(1.0, cur_p.dot(des_p))))
    rot_q = Quaternion(fwd, angle)
    head_pos = h_pb.matrix.translation.copy()
    new_m = rot_q.to_matrix().to_4x4() @ h_pb.matrix
    new_m.translation = head_pos
    h_pb.matrix = new_m
    bpy.context.view_layer.update()


def aim_bone_world_y(arm: bpy.types.Object, pb_name: str, target_dir: Vector, twist_rad: float = 0.0, update: bool = True) -> None:
    """Rotate pose bone so its world Y-axis (head->tail) aligns exactly with target_dir."""
    pb = arm.pose.bones[pb_name]
    cur_y = (pb.matrix.col[1].to_3d()).normalized()
    tgt = target_dir.normalized()
    rot_q = cur_y.rotation_difference(tgt)
    if abs(twist_rad) > 1e-5:
        rot_q = Quaternion(tgt, twist_rad) @ rot_q
    head_pos = pb.matrix.translation.copy()
    new_m = rot_q.to_matrix().to_4x4() @ pb.matrix
    new_m.translation = head_pos
    pb.matrix = new_m
    if update:
        bpy.context.view_layer.update()


def solve_two_bone_ik_arm(arm: bpy.types.Object, side: str, target_hand_pos: Vector, pole_hint: Vector) -> None:
    """Exact analytical law-of-cosines 2-bone IK positioning UpperArm + LowerArm toward target_hand_pos."""
    u_name = f"{side}UpperArm"
    l_name = f"{side}LowerArm"
    u_pb = arm.pose.bones[u_name]
    l_pb = arm.pose.bones[l_name]
    h_pb = arm.pose.bones[f"{side}Hand"]

    len1 = (arm.data.bones[l_name].head_local - arm.data.bones[u_name].head_local).length
    len2 = (arm.data.bones[f"{side}Hand"].head_local - arm.data.bones[l_name].head_local).length

    shoulder_pos = (arm.matrix_world @ u_pb.matrix).translation.copy()
    to_tgt = target_hand_pos - shoulder_pos
    dist = max(0.08, min(len1 + len2 - 0.004, to_tgt.length))
    dir_st = to_tgt.normalized()

    pole_dir = pole_hint - shoulder_pos
    pole_perp = pole_dir - dir_st * pole_dir.dot(dir_st)
    if pole_perp.length < 1e-4:
        pole_perp = Vector((-1.0 if side == "Left" else 1.0, 0.0, -1.0)).normalized()
    else:
        pole_perp.normalize()

    cos_a = max(-1.0, min(1.0, (len1 * len1 + dist * dist - len2 * len2) / (2.0 * len1 * dist)))
    sin_a = math.sqrt(max(0.0, 1.0 - cos_a * cos_a))
    elbow_pos = shoulder_pos + dir_st * (len1 * cos_a) + pole_perp * (len1 * sin_a)

    aim_bone_world_y(arm, u_name, elbow_pos - shoulder_pos)
    elbow_actual = l_pb.matrix.translation.copy()
    aim_bone_world_y(arm, l_name, target_hand_pos - elbow_actual)
    bpy.context.view_layer.update()


def curl_fingers_anatomical(arm: bpy.types.Object, side: str, rest_frames: dict, mode: str) -> None:
    """Single-axis local X anatomical flexion across normalized 15-bone hand rig (with 2-axis thumb opposition for ToolGrip)."""
    thumb_opp_z = 0.0
    if mode == "open":
        finger_angles = {
            "Index": (12.0, 18.0, 12.0),
            "Middle": (14.0, 20.0, 14.0),
            "Ring": (16.0, 22.0, 15.0),
            "Little": (18.0, 24.0, 16.0),
        }
        thumb_angles = (8.0, 10.0, 6.0)
    elif mode == "palm_carry":
        # Relaxed supinated cradle (HND_CARRY_PALM_R): gentle cupped support under carried ingot/food/prop, thumb abducted outward
        finger_angles = {
            "Index": (12.0, 16.0, 10.0),
            "Middle": (14.0, 18.0, 12.0),
            "Ring": (16.0, 20.0, 13.0),
            "Little": (18.0, 22.0, 14.0),
        }
        thumb_angles = (6.0, 8.0, 4.0)
        thumb_opp_z = -12.0 if side == "Right" else 12.0
    elif mode == "pinch":
        finger_angles = {
            "Index": (46.0, 56.0, 30.0),
            "Middle": (72.0, 78.0, 46.0),
            "Ring": (74.0, 80.0, 48.0),
            "Little": (76.0, 82.0, 50.0),
        }
        thumb_angles = (30.0, 42.0, 30.0)
    elif mode == "bow_draw":
        finger_angles = {
            "Index": (34.0, 68.0, 42.0),
            "Middle": (34.0, 68.0, 42.0),
            "Ring": (34.0, 68.0, 42.0),
            "Little": (76.0, 82.0, 48.0),
        }
        thumb_angles = (12.0, 16.0, 10.0)
    else:  # "grip" (HND_GRIP_TOOL_R) — tight circular 5-finger wrap around ~0.034m haft; runtime SurfaceAwareFingerSolver stops at 1.5mm
        finger_angles = {
            "Index": (68.0, 76.0, 46.0),
            "Middle": (70.0, 78.0, 48.0),
            "Ring": (72.0, 80.0, 48.0),
            "Little": (74.0, 82.0, 50.0),
        }
        thumb_angles = (46.0, 54.0, 36.0)
        thumb_opp_z = 24.0 if side == "Right" else -24.0

    for seg, seg_idx in (("Proximal", 0), ("Intermediate", 1), ("Distal", 2)):
        for finger in ("Index", "Middle", "Ring", "Little"):
            pb = arm.pose.bones.get(f"{side}{finger}{seg}")
            if pb is not None:
                pb.rotation_quaternion = Quaternion((1.0, 0.0, 0.0), math.radians(finger_angles[finger][seg_idx]))
        tb = arm.pose.bones.get(f"{side}Thumb{seg}")
        if tb is not None:
            q_flex = Quaternion((1.0, 0.0, 0.0), math.radians(thumb_angles[seg_idx]))
            if seg_idx == 0 and abs(thumb_opp_z) > 1e-3:
                tb.rotation_quaternion = q_flex @ Quaternion((0.0, 0.0, 1.0), math.radians(thumb_opp_z))
            else:
                tb.rotation_quaternion = q_flex
    bpy.context.view_layer.update()


def aim_bone_locked(arm: bpy.types.Object, pb_name: str, target_y: Vector, hint_z: Vector, update: bool = True) -> None:
    """Set pose bone orientation to an exact right-handed orthonormal frame (zero twist drift).

    Bone +Y aligns to target_y; bone +Z aligns as close as possible to hint_z.
    """
    pb = arm.pose.bones[pb_name]
    y_ax = target_y.normalized()
    z_proj = hint_z - y_ax * hint_z.dot(y_ax)
    if z_proj.length < 1e-5:
        fallback = Vector((0.0, 1.0, 0.0)) if abs(y_ax.y) < 0.9 else Vector((0.0, 0.0, 1.0))
        z_proj = fallback - y_ax * fallback.dot(y_ax)
    z_ax = z_proj.normalized()
    x_ax = y_ax.cross(z_ax).normalized()
    z_ax = x_ax.cross(y_ax).normalized()

    rot3 = Matrix((
        (x_ax.x, y_ax.x, z_ax.x),
        (x_ax.y, y_ax.y, z_ax.y),
        (x_ax.z, y_ax.z, z_ax.z),
    ))
    new_m = rot3.to_4x4()
    new_m.translation = pb.matrix.translation.copy()
    pb.matrix = new_m
    if update:
        bpy.context.view_layer.update()


def solve_two_bone_ik_leg(
    arm: bpy.types.Object,
    side: str,
    ankle_target: Vector,
    knee_pole_dir: Vector,
    foot_fwd_dir: Vector,
    toe_pitch_rad: float = 0.0,
) -> None:
    """Analytical law-of-cosines 2-bone IK for leg keeping thigh, knee, shin & foot co-planar and twist-free."""
    u_name = f"{side}UpperLeg"
    l_name = f"{side}LowerLeg"
    f_name = f"{side}Foot"
    t_name = f"{side}Toes"

    len1 = (arm.data.bones[l_name].head_local - arm.data.bones[u_name].head_local).length
    len2 = (arm.data.bones[f_name].head_local - arm.data.bones[l_name].head_local).length

    hip_pos = arm.pose.bones[u_name].matrix.translation.copy()
    to_ankle = ankle_target - hip_pos
    raw_dist = to_ankle.length
    if raw_dist < 1e-4:
        to_ankle = Vector((0.0, 0.0, -(len1 + len2) * 0.9))
        raw_dist = to_ankle.length
    dist = max(0.14, min(len1 + len2 - 0.006, raw_dist))
    dir_ha = to_ankle / raw_dist

    pole_perp = knee_pole_dir - dir_ha * knee_pole_dir.dot(dir_ha)
    if pole_perp.length < 1e-4:
        pole_perp = Vector((0.0, -1.0, 0.0))
        pole_perp = pole_perp - dir_ha * pole_perp.dot(dir_ha)
    pole_perp.normalize()

    cos_a = max(-1.0, min(1.0, (len1 * len1 + dist * dist - len2 * len2) / (2.0 * len1 * dist)))
    sin_a = math.sqrt(max(0.0, 1.0 - cos_a * cos_a))
    knee_pos = hip_pos + dir_ha * (len1 * cos_a) + pole_perp * (len1 * sin_a)

    # Normalized leg bone +Z points backward (+Y), opposite to forward knee pole
    aim_bone_locked(arm, u_name, knee_pos - hip_pos, -pole_perp, update=True)
    knee_actual = arm.pose.bones[l_name].matrix.translation.copy()
    clamped_ankle = hip_pos + dir_ha * dist
    aim_bone_locked(arm, l_name, clamped_ankle - knee_actual, -pole_perp, update=True)

    # Normalized foot bone +Z points down (-Z), +Y points forward-down along sole slope
    aim_bone_locked(arm, f_name, foot_fwd_dir, Vector((0.0, 0.0, -1.0)), update=True)

    tb = arm.pose.bones.get(t_name)
    if tb is not None:
        tb.rotation_quaternion = Quaternion((1.0, 0.0, 0.0), toe_pitch_rad)


def create_3p_animations(arm: bpy.types.Object) -> None:
    bpy.context.scene.render.fps = 24
    rest_frames = {
        "Right": compute_rest_palm_frame(arm.data.bones, "Right"),
        "Left": compute_rest_palm_frame(arm.data.bones, "Left"),
    }

    set_active(arm)
    bpy.ops.object.mode_set(mode="POSE")
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"

    def clear_pose():
        for pb in arm.pose.bones:
            pb.location = (0.0, 0.0, 0.0)
            pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        bpy.context.view_layer.update()

    def key_all(frame: int):
        for pb in arm.pose.bones:
            if pb.name in ("Hips", "Root"):
                pb.keyframe_insert("location", frame=frame)
            pb.keyframe_insert("rotation_quaternion", frame=frame)

    def smooth_action_fcurves(act: bpy.types.Action) -> None:
        if act is None:
            return
        # Blender 4.x/5.x safe fcurve lookup (supports legacy & layered actions)
        fcs = getattr(act, "fcurves", None)
        if fcs is not None:
            for fc in fcs:
                for kp in fc.keyframe_points:
                    kp.interpolation = "BEZIER"
                    kp.handle_left_type = "AUTO_CLAMPED"
                    kp.handle_right_type = "AUTO_CLAMPED"
        layers = getattr(act, "layers", None)
        if layers is not None:
            for lyr in layers:
                for strip in getattr(lyr, "strips", ()):
                    for cb in getattr(strip, "channelbags", ()):
                        for fc in getattr(cb, "fcurves", ()):
                            for kp in fc.keyframe_points:
                                kp.interpolation = "BEZIER"
                                kp.handle_left_type = "AUTO_CLAMPED"
                                kp.handle_right_type = "AUTO_CLAMPED"

    def pose_arms_swing(l_fwd: float, r_fwd: float, base_bend: float, clavicle_yaw: float = 0.0, l_out: float = 0.11, r_out: float = 0.11):
        # Athletic natural swing w/ clavicle counter-rotation, elbows tucked closer to torso, dynamic elbow pump & soft wrist lag
        l_sh = arm.pose.bones.get("LeftShoulder")
        r_sh = arm.pose.bones.get("RightShoulder")
        if l_sh is not None:
            l_sh.rotation_quaternion = Quaternion((0.0, 0.0, 1.0), -clavicle_yaw)
        if r_sh is not None:
            r_sh.rotation_quaternion = Quaternion((0.0, 0.0, 1.0), -clavicle_yaw)
        bpy.context.view_layer.update()

        aim_bone_world_y(arm, "LeftUpperArm", Vector((l_out, -0.06 - l_fwd * 1.15, -0.94 + abs(l_fwd) * 0.22)), update=False)
        aim_bone_world_y(arm, "RightUpperArm", Vector((-r_out, -0.06 - r_fwd * 1.15, -0.94 + abs(r_fwd) * 0.22)), update=False)
        bpy.context.view_layer.update()

        # Dynamic elbow bend: bends tightly (~85-105 deg) on forward sprint drive, opens slightly on backswing
        l_pump = max(0.0, l_fwd) * 0.95 - max(0.0, -l_fwd) * 0.35
        r_pump = max(0.0, r_fwd) * 0.95 - max(0.0, -r_fwd) * 0.35
        l_fore_z = max(-0.88, -0.88 + base_bend * 0.85 + l_pump * 0.48)
        r_fore_z = max(-0.88, -0.88 + base_bend * 0.85 + r_pump * 0.48)
        aim_bone_world_y(arm, "LeftLowerArm", Vector((-0.06 - max(0.0, l_fwd) * 0.16, -0.22 - base_bend * 0.92 - l_fwd * 0.95, l_fore_z)), update=False)
        aim_bone_world_y(arm, "RightLowerArm", Vector((0.06 + max(0.0, r_fwd) * 0.16, -0.22 - base_bend * 0.92 - r_fwd * 0.95, r_fore_z)), update=False)
        bpy.context.view_layer.update()

        aim_bone_world_y(arm, "LeftHand", Vector((-0.06, -0.28 - base_bend * 0.65 - l_fwd * 0.62, min(-0.20, l_fore_z + 0.08))), update=False)
        aim_bone_world_y(arm, "RightHand", Vector((0.06, -0.28 - base_bend * 0.65 - r_fwd * 0.62, min(-0.20, r_fore_z + 0.08))), update=False)
        bpy.context.view_layer.update()
        curl_fingers_anatomical(arm, "Left", rest_frames, "open")
        curl_fingers_anatomical(arm, "Right", rest_frames, "open")

    arm.animation_data_create()

    def set_hips_world_offset(world_offset: Vector) -> None:
        hips_pb = arm.pose.bones["Hips"]
        hips_rest_inv = arm.data.bones["Hips"].matrix_local.to_3x3().inverted()
        hips_pb.location = hips_rest_inv @ world_offset

    # Precompute balanced hip-width rest ankle coordinates for grounded In-Place IK
    left_foot_rest = arm.data.bones["LeftFoot"].head_local.copy()
    right_foot_rest = arm.data.bones["RightFoot"].head_local.copy()
    left_toe_rest = arm.data.bones["LeftToes"].head_local.copy()
    ankle_z = left_foot_rest.z
    stance_x = max(0.115, min(0.145, abs(left_foot_rest.x) * 0.72))
    foot_rest_dir = (left_toe_rest - left_foot_rest).normalized()
    foot_slope_z = foot_rest_dir.z  # ~ -0.44 matches flat sole on ground

    def make_foot_fwd(toe_out_x: float, pitch_delta_z: float = 0.0) -> Vector:
        return Vector((toe_out_x, -0.90, max(-0.85, min(0.20, foot_slope_z + pitch_delta_z)))).normalized()

    def pose_arms_locked(
        l_upper_dir: Vector,
        r_upper_dir: Vector,
        l_fore_dir: Vector,
        r_fore_dir: Vector,
        clavicle_yaw: float = 0.0,
        l_hand_dir: Vector | None = None,
        r_hand_dir: Vector | None = None,
    ) -> None:
        l_sh = arm.pose.bones.get("LeftShoulder")
        r_sh = arm.pose.bones.get("RightShoulder")
        if l_sh is not None:
            l_sh.rotation_quaternion = Quaternion((0.0, 0.0, 1.0), -clavicle_yaw)
        if r_sh is not None:
            r_sh.rotation_quaternion = Quaternion((0.0, 0.0, 1.0), -clavicle_yaw)
        bpy.context.view_layer.update()

        aim_bone_locked(arm, "LeftUpperArm", l_upper_dir, Vector((0.0, -1.0, 0.0)), update=False)
        aim_bone_locked(arm, "RightUpperArm", r_upper_dir, Vector((0.0, -1.0, 0.0)), update=False)
        bpy.context.view_layer.update()

        # Keep forearms & hands in neutral anatomical plane: local +Z points inward (-X for Left, +X for Right) so palms face torso & thumbs point forward/up
        aim_bone_locked(arm, "LeftLowerArm", l_fore_dir, Vector((-0.82, -0.50, 0.25)), update=False)
        aim_bone_locked(arm, "RightLowerArm", r_fore_dir, Vector((0.82, -0.50, 0.25)), update=False)
        bpy.context.view_layer.update()

        aim_bone_locked(arm, "LeftHand", l_hand_dir if l_hand_dir is not None else l_fore_dir, Vector((-0.82, -0.50, 0.25)), update=False)
        aim_bone_locked(arm, "RightHand", r_hand_dir if r_hand_dir is not None else r_fore_dir, Vector((0.82, -0.50, 0.25)), update=False)
        bpy.context.view_layer.update()
        curl_fingers_anatomical(arm, "Left", rest_frames, "open")
        curl_fingers_anatomical(arm, "Right", rest_frames, "open")

    def pose_arms_swing_locked(l_fwd: float, r_fwd: float, base_bend: float, clavicle_yaw: float = 0.0, out_x: float = 0.14) -> None:
        l_u = Vector((out_x, -0.05 - l_fwd * 0.85, -0.96 + abs(l_fwd) * 0.18))
        r_u = Vector((-out_x, -0.05 - r_fwd * 0.85, -0.96 + abs(r_fwd) * 0.18))
        l_bend = max(0.18, base_bend + max(0.0, l_fwd) * 0.65)
        r_bend = max(0.18, base_bend + max(0.0, r_fwd) * 0.65)
        l_f = Vector((-0.04, -0.22 - l_bend * 0.92 - l_fwd * 0.55, max(-0.92, -0.92 + l_bend * 0.82)))
        r_f = Vector((0.04, -0.22 - r_bend * 0.92 - r_fwd * 0.55, max(-0.92, -0.92 + r_bend * 0.82)))
        pose_arms_locked(l_u, r_u, l_f, r_f, clavicle_yaw)

    def apply_spine_chain(pitch_total: float, yaw_total: float, roll_total: float, counter_head_pitch: float = 0.0) -> None:
        arm.pose.bones["Spine"].rotation_quaternion = (
            Quaternion((1, 0, 0), pitch_total * 0.42)
            @ Quaternion((0, 0, 1), yaw_total * 0.38)
            @ Quaternion((0, 1, 0), roll_total * 0.40)
        )
        arm.pose.bones["Chest"].rotation_quaternion = (
            Quaternion((1, 0, 0), pitch_total * 0.36)
            @ Quaternion((0, 0, 1), yaw_total * 0.38)
            @ Quaternion((0, 1, 0), roll_total * 0.38)
        )
        uch = arm.pose.bones.get("UpperChest")
        if uch is not None:
            uch.rotation_quaternion = (
                Quaternion((1, 0, 0), pitch_total * 0.22)
                @ Quaternion((0, 0, 1), yaw_total * 0.24)
                @ Quaternion((0, 1, 0), roll_total * 0.22)
            )
        nk = arm.pose.bones.get("Neck")
        if nk is not None:
            nk.rotation_quaternion = (
                Quaternion((1, 0, 0), counter_head_pitch * 0.45)
                @ Quaternion((0, 0, 1), -yaw_total * 0.38)
                @ Quaternion((0, 1, 0), -roll_total * 0.42)
            )
        arm.pose.bones["Head"].rotation_quaternion = (
            Quaternion((1, 0, 0), counter_head_pitch * 0.55)
            @ Quaternion((0, 0, 1), -yaw_total * 0.48)
            @ Quaternion((0, 1, 0), -roll_total * 0.48)
        )

    # 1. Anim_Idle (0..48, 24fps, balanced hip-width stance, flat soles, soft breathing wave)
    act_idle = bpy.data.actions.new("Anim_Idle")
    act_idle.use_fake_user = True
    arm.animation_data.action = act_idle
    for f in range(0, 49, 4):
        clear_pose()
        ph = (f / 48.0) * math.tau
        breath = 0.5 - 0.5 * math.cos(ph)
        shift = math.sin(ph * 0.5)
        set_hips_world_offset(Vector((shift * 0.010, 0.0, -0.018 - breath * 0.008)))
        arm.pose.bones["Hips"].rotation_quaternion = Quaternion((0, 0, 1), shift * 0.014) @ Quaternion((0, 1, 0), shift * 0.010)
        apply_spine_chain(0.018 - breath * 0.022, -shift * 0.012, -shift * 0.010, counter_head_pitch=breath * 0.018)
        bpy.context.view_layer.update()

        solve_two_bone_ik_leg(arm, "Left", Vector((stance_x, -0.01, ankle_z)), Vector((0.06, -1.0, 0.0)), make_foot_fwd(0.06), 0.0)
        solve_two_bone_ik_leg(arm, "Right", Vector((-stance_x, -0.01, ankle_z)), Vector((-0.06, -1.0, 0.0)), make_foot_fwd(-0.06), 0.0)
        pose_arms_swing_locked(0.02 * shift, -0.02 * shift, 0.16 + breath * 0.03, 0.0, out_x=0.15)
        key_all(f)
    smooth_action_fcurves(act_idle)

    # 2. Zero-Twist Analytical 2-Bone IK Locomotion (animate_in_place = true, co-planar sagittal knees & flat soles)
    def eval_gait_foot(phase01: float, stride_y: float, lift_z: float, lat_x_base: float, side_sign: float, lat_step: float, is_backward: bool = False):
        """Returns (ankle_target_y, ankle_target_z, ankle_target_x, foot_pitch_delta, toe_pitch)."""
        u = phase01 % 1.0
        # 50% stance (foot grounded moving +Y in-place), 50% swing (parabolic lift moving -Y forward)
        if u < 0.50:
            st = u / 0.50  # 0=contact, 0.5=midstance, 1.0=toe-off
            if is_backward:
                y = -stride_y * 0.5 + stride_y * (1.0 - st)
            else:
                y = -stride_y * 0.5 + stride_y * st
            z = ankle_z
            if st < 0.18:
                # Heel-strike -> flat
                fp = (1.0 - st / 0.18) * (0.20 if not is_backward else -0.14)
                tp = 0.0
            elif st > 0.78:
                # Heel lift -> toe-off
                toe_u = (st - 0.78) / 0.22
                fp = -toe_u * (0.26 if not is_backward else -0.20)
                tp = toe_u * (0.34 if not is_backward else -0.18)
                z += toe_u * 0.022
            else:
                fp = 0.0
                tp = 0.0
        else:
            sw = (u - 0.50) / 0.50  # 0=liftoff, 0.5=midswing, 1.0=contact
            s_sw = sw * sw * (3.0 - 2.0 * sw)
            if is_backward:
                y = -stride_y * 0.5 + stride_y * s_sw
            else:
                y = stride_y * 0.5 - stride_y * s_sw
            z = ankle_z + math.sin(sw * math.pi) * lift_z
            # Slight dorsiflexion clearing the ground during swing
            fp = -0.18 * (1.0 - sw) + 0.18 * sw
            if is_backward:
                fp *= -0.7
            tp = 0.12 * math.sin(sw * math.pi)

        x = side_sign * (lat_x_base + lat_step * math.sin(u * math.tau))
        return x, y, z, fp, tp

    def build_ik_gait(
        act_name: str,
        frames: int,
        stride_y: float,
        lift_z: float,
        base_hip_drop: float,
        bob_amp: float,
        spine_pitch: float,
        pelvis_yaw: float,
        pelvis_roll: float,
        arm_amp: float,
        arm_bend: float,
        lat_base: float = 0.125,
        is_backward: bool = False,
        crouch_mode: bool = False,
    ) -> None:
        act = bpy.data.actions.new(act_name)
        act.use_fake_user = True
        arm.animation_data.action = act
        dir_sign = -1.0 if is_backward else 1.0
        knee_out = 0.12 if crouch_mode else 0.05
        toe_out = 0.08 if crouch_mode else 0.05

        for f in range(0, frames + 1):
            clear_pose()
            p01 = f / float(frames)
            ph = p01 * math.tau
            s = math.sin(ph)
            c2 = math.cos(ph * 2.0)

            # Double-frequency vertical bob (lowest at weight acceptance, highest at midstance/flight)
            bob = base_hip_drop - bob_amp * (0.5 + 0.5 * c2)
            sway_x = math.cos(ph) * (0.016 if not crouch_mode else 0.010)
            set_hips_world_offset(Vector((sway_x, 0.0, bob)))

            arm.pose.bones["Hips"].rotation_quaternion = (
                Quaternion((0, 0, 1), -s * pelvis_yaw * dir_sign)
                @ Quaternion((0, 1, 0), math.cos(ph) * pelvis_roll)
            )
            apply_spine_chain(
                spine_pitch + 0.015 * (0.5 - 0.5 * c2),
                s * pelvis_yaw * 1.15 * dir_sign,
                -math.cos(ph) * pelvis_roll * 0.90,
                counter_head_pitch=-spine_pitch * 0.85,
            )
            bpy.context.view_layer.update()

            lx, ly, lz, lfp, ltp = eval_gait_foot(p01, stride_y, lift_z, lat_base, 1.0, 0.0, is_backward)
            rx, ry, rz, rfp, rtp = eval_gait_foot(p01 + 0.5, stride_y, lift_z, lat_base, -1.0, 0.0, is_backward)

            solve_two_bone_ik_leg(arm, "Left", Vector((lx, ly, lz)), Vector((knee_out, -1.0, 0.0)), make_foot_fwd(toe_out, lfp), ltp)
            solve_two_bone_ik_leg(arm, "Right", Vector((rx, ry, rz)), Vector((-knee_out, -1.0, 0.0)), make_foot_fwd(-toe_out, rfp), rtp)

            # Opposite arm swing: left foot forward (p01=0 -> -s) => right arm forward
            arm_l = -math.cos(ph) * arm_amp * dir_sign
            arm_r = math.cos(ph) * arm_amp * dir_sign
            pose_arms_swing_locked(arm_l, arm_r, arm_bend, clavicle_yaw=math.cos(ph) * 0.06 * dir_sign, out_x=0.14 if not crouch_mode else 0.17)
            key_all(f)
        smooth_action_fcurves(act)

    def build_ik_strafe(act_name: str, frames: int, move_left: bool) -> None:
        """Athletic non-crossing side-shuffle: feet never cross x=0, knees strictly track forward, upright spine."""
        act = bpy.data.actions.new(act_name)
        act.use_fake_user = True
        arm.animation_data.action = act
        s_dir = 1.0 if move_left else -1.0

        for f in range(0, frames + 1):
            clear_pose()
            p01 = f / float(frames)
            ph = p01 * math.tau
            c = math.cos(ph)
            c2 = math.cos(ph * 2.0)

            bob = -0.058 - 0.018 * (0.5 + 0.5 * c2)
            set_hips_world_offset(Vector((0.0, 0.0, bob)))
            arm.pose.bones["Hips"].rotation_quaternion = Quaternion((0, 0, 1), s_dir * 0.04)
            apply_spine_chain(0.06, -s_dir * 0.03, -s_dir * 0.025, counter_head_pitch=-0.05)
            bpy.context.view_layer.update()

            # Both feet stay on their own side (abs(x) in [0.095, 0.275]), zero crossover!
            l_u = p01 % 1.0
            r_u = (p01 + 0.5) % 1.0
            if l_u < 0.5:
                st = l_u / 0.5
                l_x = stance_x + 0.065 + s_dir * (0.09 - 0.18 * st)
                l_z = ankle_z
            else:
                sw = (l_u - 0.5) / 0.5
                l_x = stance_x + 0.065 + s_dir * (-0.09 + 0.18 * (sw * sw * (3.0 - 2.0 * sw)))
                l_z = ankle_z + math.sin(sw * math.pi) * 0.075

            if r_u < 0.5:
                st = r_u / 0.5
                r_x = -(stance_x + 0.065) + s_dir * (0.09 - 0.18 * st)
                r_z = ankle_z
            else:
                sw = (r_u - 0.5) / 0.5
                r_x = -(stance_x + 0.065) + s_dir * (-0.09 + 0.18 * (sw * sw * (3.0 - 2.0 * sw)))
                r_z = ankle_z + math.sin(sw * math.pi) * 0.075

            l_x = max(0.095, l_x)
            r_x = min(-0.095, r_x)

            solve_two_bone_ik_leg(arm, "Left", Vector((l_x, -0.01, l_z)), Vector((0.08, -1.0, 0.0)), make_foot_fwd(0.06), 0.0)
            solve_two_bone_ik_leg(arm, "Right", Vector((r_x, -0.01, r_z)), Vector((-0.08, -1.0, 0.0)), make_foot_fwd(-0.06), 0.0)

            pose_arms_swing_locked(0.08 + c * 0.08, 0.08 - c * 0.08, 0.30, clavicle_yaw=0.0, out_x=0.18)
            key_all(f)
        smooth_action_fcurves(act)

    # Generate core directional locomotion set (all In-Place, zero knee/foot/spine twist)
    build_ik_gait("Anim_Walk", 24, stride_y=0.46, lift_z=0.105, base_hip_drop=-0.025, bob_amp=0.026, spine_pitch=0.07, pelvis_yaw=0.085, pelvis_roll=0.032, arm_amp=0.38, arm_bend=0.22, lat_base=stance_x)
    build_ik_gait("Anim_Sprint", 16, stride_y=0.72, lift_z=0.225, base_hip_drop=-0.048, bob_amp=0.048, spine_pitch=0.24, pelvis_yaw=0.125, pelvis_roll=0.042, arm_amp=0.68, arm_bend=0.82, lat_base=stance_x)
    build_ik_gait("Anim_WalkBack", 24, stride_y=0.36, lift_z=0.085, base_hip_drop=-0.025, bob_amp=0.020, spine_pitch=-0.03, pelvis_yaw=0.065, pelvis_roll=0.024, arm_amp=0.28, arm_bend=0.22, lat_base=stance_x, is_backward=True)
    build_ik_strafe("Anim_StrafeLeft", 20, move_left=True)
    build_ik_strafe("Anim_StrafeRight", 20, move_left=False)

    # Anim_Jump (0..14, symmetrical anticipation coil -> athletic upward drive -> clean mid-air tuck matching Anim_Fall f0)
    act_jump = bpy.data.actions.new("Anim_Jump")
    act_jump.use_fake_user = True
    arm.animation_data.action = act_jump
    for f in range(0, 15):
        clear_pose()
        if f <= 2:
            coil = math.sin((f / 2.0) * math.pi * 0.5)
            hips_z = -0.10 * coil
            sp_p = 0.20 * coil
            l_ank = Vector((stance_x, -0.02, ankle_z))
            r_ank = Vector((-stance_x, -0.02, ankle_z))
            l_fp, r_fp = 0.0, 0.0
            l_tp, r_tp = 0.0, 0.0
            l_arm, r_arm = -0.22 * coil, -0.22 * coil
            arm_b = 0.30 + 0.16 * coil
        elif f <= 7:
            u = (f - 2.0) / 5.0
            s_u = u * u * (3.0 - 2.0 * u)
            hips_z = -0.10 + 0.16 * s_u
            sp_p = 0.20 * (1.0 - s_u) + 0.05 * s_u
            l_ank = Vector((stance_x + 0.01, -0.16 * s_u, ankle_z + 0.28 * s_u))
            r_ank = Vector((-stance_x - 0.01, 0.10 * s_u, ankle_z + 0.14 * s_u))
            l_fp, r_fp = -0.18 * s_u, -0.32 * s_u
            l_tp, r_tp = 0.08 * s_u, 0.22 * s_u
            l_arm, r_arm = 0.55 * s_u, 0.45 * s_u
            arm_b = 0.50 + 0.20 * s_u
        else:
            u = (f - 7.0) / 7.0
            s_u = u * u * (3.0 - 2.0 * u)
            hips_z = 0.06 * (1.0 - s_u)
            sp_p = 0.05 + 0.07 * s_u
            l_ank = Vector((stance_x + 0.01, -0.16 + 0.04 * s_u, ankle_z + 0.28 - 0.06 * s_u))
            r_ank = Vector((-stance_x - 0.01, 0.10 - 0.02 * s_u, ankle_z + 0.14 + 0.02 * s_u))
            l_fp, r_fp = -0.18, -0.26
            l_tp, r_tp = 0.08, 0.16
            l_arm, r_arm = 0.55 - 0.20 * s_u, 0.45 - 0.12 * s_u
            arm_b = 0.70 - 0.10 * s_u

        set_hips_world_offset(Vector((0.0, 0.0, hips_z)))
        apply_spine_chain(sp_p, 0.0, 0.0, counter_head_pitch=-sp_p * 0.70)
        bpy.context.view_layer.update()
        solve_two_bone_ik_leg(arm, "Left", l_ank, Vector((0.06, -1.0, 0.0)), make_foot_fwd(0.05, l_fp), l_tp)
        solve_two_bone_ik_leg(arm, "Right", r_ank, Vector((-0.06, -1.0, 0.0)), make_foot_fwd(-0.05, r_fp), r_tp)
        pose_arms_swing_locked(l_arm, r_arm, arm_b, clavicle_yaw=0.0, out_x=0.22 if f > 2 else 0.16)
        key_all(f)
    smooth_action_fcurves(act_jump)

    # Anim_Fall (0..20, looping airborne balance w/ aligned forward knees)
    act_fall = bpy.data.actions.new("Anim_Fall")
    act_fall.use_fake_user = True
    arm.animation_data.action = act_fall
    for f in range(0, 21):
        clear_pose()
        ph = (f / 20.0) * math.tau
        sway = math.sin(ph)
        set_hips_world_offset(Vector((0.0, 0.0, 0.0)))
        apply_spine_chain(0.12 + sway * 0.02, sway * 0.02, sway * 0.015, counter_head_pitch=-0.10)
        bpy.context.view_layer.update()
        solve_two_bone_ik_leg(
            arm, "Left",
            Vector((stance_x + 0.01, -0.12 + sway * 0.03, ankle_z + 0.22 + sway * 0.02)),
            Vector((0.06, -1.0, 0.0)), make_foot_fwd(0.05, -0.18), 0.08
        )
        solve_two_bone_ik_leg(
            arm, "Right",
            Vector((-stance_x - 0.01, 0.08 - sway * 0.03, ankle_z + 0.16 - sway * 0.02)),
            Vector((-0.06, -1.0, 0.0)), make_foot_fwd(-0.05, -0.26), 0.16
        )
        pose_arms_locked(
            Vector((0.62, -0.40 + sway * 0.06, 0.22)),
            Vector((-0.62, -0.40 - sway * 0.06, 0.22)),
            Vector((0.36, -0.72, 0.42)),
            Vector((-0.36, -0.72, 0.42)),
        )
        key_all(f)
    smooth_action_fcurves(act_fall)

    # Anim_Land (0..12, symmetrical shock-absorbing knee flex -> elastic rebound)
    act_land = bpy.data.actions.new("Anim_Land")
    act_land.use_fake_user = True
    arm.animation_data.action = act_land

    def eval_land_squash(t_val: float) -> float:
        if t_val <= 0.30:
            return math.sin((t_val / 0.30) * math.pi * 0.5)
        u_rec = min(1.0, (t_val - 0.30) / 0.70)
        return 0.5 * (1.0 + math.cos(u_rec * math.pi))

    for f in range(0, 13):
        clear_pose()
        squash = eval_land_squash(f / 12.0)
        set_hips_world_offset(Vector((0.0, 0.0, -0.22 * squash)))
        apply_spine_chain(0.24 * squash, 0.0, 0.0, counter_head_pitch=-0.20 * squash)
        bpy.context.view_layer.update()
        solve_two_bone_ik_leg(arm, "Left", Vector((stance_x + 0.015, -0.02, ankle_z)), Vector((0.10, -1.0, 0.0)), make_foot_fwd(0.08), 0.0)
        solve_two_bone_ik_leg(arm, "Right", Vector((-stance_x - 0.015, -0.02, ankle_z)), Vector((-0.10, -1.0, 0.0)), make_foot_fwd(-0.08), 0.0)
        pose_arms_swing_locked(-0.14 * squash, -0.14 * squash, 0.28 * squash, 0.0, out_x=0.18 + 0.10 * squash)
        key_all(f)
    smooth_action_fcurves(act_land)

    # Anim_AttackSwing (0..18, straight-back upright slash — 0 deg sideways Spine roll!)
    act_atk = bpy.data.actions.new("Anim_AttackSwing")
    act_atk.use_fake_user = True
    arm.animation_data.action = act_atk
    for f in range(0, 19, 2):
        clear_pose()
        t = f / 18.0
        if t < 0.32:
            w = t / 0.32
            sp_pitch = -0.05 * w
            r_up = Vector((-0.34, 0.12 * w - 0.10, -0.58 + 0.72 * w))
            r_lo = Vector((-0.14, -0.58, 0.46 * w))
        elif t < 0.58:
            s = (t - 0.32) / 0.26
            sp_pitch = -0.05 + 0.19 * s  # max ~8 deg forward pitch, 0 deg roll!
            r_up = Vector((-0.34 + 0.42 * s, -0.78 * s, 0.14 - 0.64 * s))
            r_lo = Vector((-0.14 + 0.28 * s, -0.86, 0.46 - 0.76 * s))
        else:
            r = (t - 0.58) / 0.42
            sp_pitch = 0.14 * (1.0 - r)
            r_up = Vector((0.08 - 0.26 * r, -0.78 * (1.0 - r) - 0.22 * r, -0.50 - 0.46 * r))
            r_lo = Vector((0.14 - 0.22 * r, -0.86 + 0.08 * r, -0.30 - 0.32 * r))
        arm.pose.bones["Spine"].rotation_quaternion = Quaternion((1, 0, 0), sp_pitch * 0.55)
        arm.pose.bones["Chest"].rotation_quaternion = Quaternion((1, 0, 0), sp_pitch * 0.45)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightUpperArm", r_up, update=False)
        aim_bone_world_y(arm, "RightLowerArm", r_lo, update=False)
        aim_bone_world_y(arm, "RightHand", Vector((-0.06, -0.88, -0.32)), update=False)
        bpy.context.view_layer.update()
        curl_fingers_anatomical(arm, "Right", rest_frames, "grip")
        key_all(f)
    smooth_action_fcurves(act_atk)

    # Anim_CrouchIdle (0..36, looping low stealth stance w/ 2-bone IK planted feet & zero knee twist)
    act_crouch_idle = bpy.data.actions.new("Anim_CrouchIdle")
    act_crouch_idle.use_fake_user = True
    arm.animation_data.action = act_crouch_idle
    for f in range(0, 37, 4):
        clear_pose()
        ph = (f / 36.0) * math.tau
        br = 0.5 - 0.5 * math.cos(ph)
        set_hips_world_offset(Vector((0.0, 0.0, -0.28 - br * 0.010)))
        apply_spine_chain(0.24 + br * 0.02, 0.0, 0.0, counter_head_pitch=-0.20 + br * 0.015)
        bpy.context.view_layer.update()
        solve_two_bone_ik_leg(arm, "Left", Vector((stance_x + 0.025, -0.02, ankle_z)), Vector((0.14, -1.0, 0.0)), make_foot_fwd(0.08), 0.0)
        solve_two_bone_ik_leg(arm, "Right", Vector((-stance_x - 0.025, -0.02, ankle_z)), Vector((-0.14, -1.0, 0.0)), make_foot_fwd(-0.08), 0.0)
        pose_arms_swing_locked(0.10, 0.08, 0.36, 0.0, out_x=0.18)
        key_all(f)
    smooth_action_fcurves(act_crouch_idle)

    build_ik_gait("Anim_CrouchWalk", 24, stride_y=0.34, lift_z=0.075, base_hip_drop=-0.27, bob_amp=0.018, spine_pitch=0.25, pelvis_yaw=0.065, pelvis_roll=0.025, arm_amp=0.26, arm_bend=0.38, lat_base=stance_x + 0.02, crouch_mode=True)

    # 3b. v28b Full In-Place Survival Action Suite (9 Bezier actions, XY root = 0, curled fingers on every Layer 3 frame)
    hips_rest_z = arm.data.bones["Hips"].head_local.z
    sit_drop = -(hips_rest_z - 0.16)

    # Anim_SitIdle (0..48, looping calm ground sit w/ relaxed C-curve breathing spine)
    act_sit = bpy.data.actions.new("Anim_SitIdle")
    act_sit.use_fake_user = True
    arm.animation_data.action = act_sit
    for f in range(0, 49, 4):
        clear_pose()
        ph = (f / 48.0) * math.tau
        br = 0.5 - 0.5 * math.cos(ph)
        br_u = 0.5 - 0.5 * math.cos(ph - 0.35)
        yaw_s = math.sin(ph) * 0.04
        set_hips_world_offset(Vector((0.0, 0.0, sit_drop - br * 0.008)))
        arm.pose.bones["Spine"].rotation_quaternion = Quaternion((1, 0, 0), 0.10 + br * 0.015)
        arm.pose.bones["Chest"].rotation_quaternion = Quaternion((1, 0, 0), 0.06 + br * 0.024)
        uch = arm.pose.bones.get("UpperChest")
        if uch is not None:
            uch.rotation_quaternion = Quaternion((1, 0, 0), 0.03 - br_u * 0.016)
        nk = arm.pose.bones.get("Neck")
        if nk is not None:
            nk.rotation_quaternion = Quaternion((1, 0, 0), -0.08) @ Quaternion((0, 1, 0), yaw_s * 0.45)
        arm.pose.bones["Head"].rotation_quaternion = Quaternion((1, 0, 0), -0.06) @ Quaternion((0, 1, 0), yaw_s)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "LeftUpperLeg", Vector((0.52, -0.84, -0.06)), update=False)
        aim_bone_world_y(arm, "RightUpperLeg", Vector((-0.52, -0.84, -0.06)), update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "LeftLowerLeg", Vector((-0.78, 0.56, -0.10)), update=False)
        aim_bone_world_y(arm, "RightLowerLeg", Vector((0.78, 0.56, -0.10)), update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "LeftFoot", Vector((-0.45, -0.85, -0.12)), update=False)
        aim_bone_world_y(arm, "RightFoot", Vector((0.45, -0.85, -0.12)), update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "LeftUpperArm", Vector((0.18, -0.26, -0.94)), update=False)
        aim_bone_world_y(arm, "RightUpperArm", Vector((-0.18, -0.26, -0.94)), update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "LeftLowerArm", Vector((0.06, -0.78, -0.60)), update=False)
        aim_bone_world_y(arm, "RightLowerArm", Vector((-0.06, -0.78, -0.60)), update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "LeftHand", Vector((0.04, -0.82, -0.54)), update=False)
        aim_bone_world_y(arm, "RightHand", Vector((-0.04, -0.82, -0.54)), update=False)
        bpy.context.view_layer.update()
        curl_fingers_anatomical(arm, "Left", rest_frames, "open")
        curl_fingers_anatomical(arm, "Right", rest_frames, "open")
        key_all(f)
    smooth_action_fcurves(act_sit)

    # Anim_GatherPickup (0..22, non-looping full-body stoop to grab items/herbs)
    act_gather = bpy.data.actions.new("Anim_GatherPickup")
    act_gather.use_fake_user = True
    arm.animation_data.action = act_gather
    for f in range(0, 23, 2):
        clear_pose()
        t = f / 22.0
        if 0.42 <= t <= 0.58:
            d = 1.0
        elif t < 0.42:
            d = max(0.0, math.sin((t / 0.42) * math.pi * 0.5)) ** 1.15
        else:
            d = max(0.0, math.cos(((t - 0.58) / 0.42) * math.pi * 0.5)) ** 1.15
        set_hips_world_offset(Vector((0.0, 0.0, -0.32 * d)))
        arm.pose.bones["Spine"].rotation_quaternion = Quaternion((1, 0, 0), 0.28 * d)
        arm.pose.bones["Chest"].rotation_quaternion = Quaternion((1, 0, 0), 0.22 * d)
        nk = arm.pose.bones.get("Neck")
        if nk is not None:
            nk.rotation_quaternion = Quaternion((1, 0, 0), -0.12 * d)
        arm.pose.bones["Head"].rotation_quaternion = Quaternion((1, 0, 0), -0.22 * d)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "LeftUpperLeg", Vector((0.06, -0.58 * d - 0.04, -0.88 + 0.20 * d)), update=False)
        aim_bone_world_y(arm, "RightUpperLeg", Vector((-0.06, -0.58 * d - 0.04, -0.88 + 0.20 * d)), update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "LeftLowerLeg", Vector((0.02, 0.62 * d + 0.06, -0.86 + 0.16 * d)), update=False)
        aim_bone_world_y(arm, "RightLowerLeg", Vector((-0.02, 0.62 * d + 0.06, -0.86 + 0.16 * d)), update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "LeftFoot", Vector((0.0, -0.94, -0.18)), update=False)
        aim_bone_world_y(arm, "RightFoot", Vector((0.0, -0.94, -0.18)), update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightUpperArm", Vector((-0.10, -0.52 * d - 0.08, -0.84)), update=False)
        aim_bone_world_y(arm, "LeftUpperArm", Vector((0.18, 0.20 * d - 0.08, -0.94)), update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightLowerArm", Vector((0.02, -0.35 * d - 0.16, -0.92)), update=False)
        aim_bone_world_y(arm, "LeftLowerArm", Vector((0.06, -0.25, -0.94)), update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightHand", Vector((0.04, -0.60 * d - 0.25, -0.78)), update=False)
        aim_bone_world_y(arm, "LeftHand", Vector((0.04, -0.25, -0.94)), update=False)
        bpy.context.view_layer.update()
        curl_fingers_anatomical(arm, "Right", rest_frames, "pinch" if 0.42 <= t <= 0.72 else "open")
        curl_fingers_anatomical(arm, "Left", rest_frames, "open")
        key_all(f)
    smooth_action_fcurves(act_gather)

    # Anim_ChopTree (0..22, straight-back woodchop — 0 deg sideways roll on Hips/Spine/Chest/UpperChest, <= 10 deg forward pitch!)
    act_chop = bpy.data.actions.new("Anim_ChopTree")
    act_chop.use_fake_user = True
    arm.animation_data.action = act_chop
    for f in range(0, 23, 2):
        clear_pose()
        t = f / 22.0
        if t < 0.34:
            w = t / 0.34
            sp_pitch = -0.06 * w
            r_up = Vector((-0.52, 0.14 * w, -0.38 + 0.86 * w))
            r_lo = Vector((-0.22, -0.32 + 0.12 * w, -0.18 + 0.84 * w))
            l_up = Vector((-0.12 * w, -0.52, -0.38 + 0.56 * w))
            l_lo = Vector((-0.20 * w, -0.62, 0.18 + 0.48 * w))
        elif t < 0.60:
            s = (t - 0.34) / 0.26
            sp_pitch = -0.06 + 0.23 * s  # peaks at +0.17 rad (~9.7 deg forward), 0 deg sideways roll!
            r_up = Vector((-0.52 + 0.84 * s, -0.82 * s, 0.48 - 0.96 * s))
            r_lo = Vector((-0.22 + 0.62 * s, -0.20 - 0.68 * s, 0.66 - 0.94 * s))
            l_up = Vector((-0.12 + 0.44 * s, -0.52 - 0.24 * s, 0.18 - 0.66 * s))
            l_lo = Vector((-0.20 + 0.54 * s, -0.62 - 0.18 * s, 0.66 - 0.96 * s))
        else:
            r = (t - 0.60) / 0.40
            sp_pitch = 0.17 * (1.0 - r)
            r_up = Vector((0.32 * (1.0 - r) - 0.20 * r, -0.82 * (1.0 - r) - 0.26 * r, -0.48 - 0.42 * r))
            r_lo = Vector((0.40 * (1.0 - r) - 0.12 * r, -0.88, -0.28))
            l_up = Vector((0.32 * (1.0 - r) + 0.16 * r, -0.76 * (1.0 - r) - 0.24 * r, -0.48 - 0.42 * r))
            l_lo = Vector((0.34 * (1.0 - r) + 0.08 * r, -0.80, -0.30))
        arm.pose.bones["Spine"].rotation_quaternion = Quaternion((1, 0, 0), sp_pitch * 0.45)
        arm.pose.bones["Chest"].rotation_quaternion = Quaternion((1, 0, 0), sp_pitch * 0.35)
        uch = arm.pose.bones.get("UpperChest")
        if uch is not None:
            uch.rotation_quaternion = Quaternion((1, 0, 0), sp_pitch * 0.20)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightUpperArm", r_up, update=False)
        aim_bone_world_y(arm, "LeftUpperArm", l_up, update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightLowerArm", r_lo, update=False)
        aim_bone_world_y(arm, "LeftLowerArm", l_lo, update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightHand", r_lo, update=False)
        aim_bone_world_y(arm, "LeftHand", l_lo, update=False)
        bpy.context.view_layer.update()
        curl_fingers_anatomical(arm, "Right", rest_frames, "grip")
        curl_fingers_anatomical(arm, "Left", rest_frames, "grip")
        key_all(f)
    smooth_action_fcurves(act_chop)

    # Anim_MineOre (0..24, straight-back overhead pickaxe slam — <= 10 deg forward pitch, 0 deg roll)
    act_mine = bpy.data.actions.new("Anim_MineOre")
    act_mine.use_fake_user = True
    arm.animation_data.action = act_mine
    for f in range(0, 25, 2):
        clear_pose()
        t = f / 24.0
        if t < 0.38:
            w = t / 0.38
            sp_p, ch_p = -0.05 * w, -0.03 * w
            r_up = Vector((-0.14, -0.12, -0.60 + 1.54 * w))
            r_lo = Vector((-0.08, 0.36 * w - 0.22, -0.35 + 1.24 * w))
            l_up = Vector((0.14, -0.18, -0.60 + 1.44 * w))
            l_lo = Vector((0.06, 0.30 * w - 0.24, -0.35 + 1.18 * w))
        elif t < 0.64:
            s = (t - 0.38) / 0.26
            sp_p = -0.05 + 0.16 * s
            ch_p = -0.03 + 0.10 * s
            r_up = Vector((-0.14, -0.12 - 0.66 * s, 0.94 - 1.46 * s))
            r_lo = Vector((-0.06, 0.14 - 0.98 * s, 0.89 - 1.44 * s))
            l_up = Vector((0.14, -0.18 - 0.58 * s, 0.84 - 1.38 * s))
            l_lo = Vector((0.06, 0.06 - 0.88 * s, 0.83 - 1.38 * s))
        else:
            r = (t - 0.64) / 0.36
            sp_p = 0.11 * (1.0 - r)
            ch_p = 0.07 * (1.0 - r)
            r_up = Vector((-0.14 - 0.08 * r, -0.78 * (1.0 - r) - 0.28 * r, -0.52 - 0.38 * r))
            r_lo = Vector((-0.06, -0.84, -0.55 + 0.25 * r))
            l_up = Vector((0.14 + 0.04 * r, -0.76 * (1.0 - r) - 0.22 * r, -0.54 - 0.36 * r))
            l_lo = Vector((0.06, -0.82, -0.55 + 0.25 * r))
        arm.pose.bones["Spine"].rotation_quaternion = Quaternion((1, 0, 0), sp_p)
        arm.pose.bones["Chest"].rotation_quaternion = Quaternion((1, 0, 0), ch_p)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightUpperArm", r_up, update=False)
        aim_bone_world_y(arm, "LeftUpperArm", l_up, update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightLowerArm", r_lo, update=False)
        aim_bone_world_y(arm, "LeftLowerArm", l_lo, update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightHand", r_lo, update=False)
        aim_bone_world_y(arm, "LeftHand", l_lo, update=False)
        bpy.context.view_layer.update()
        curl_fingers_anatomical(arm, "Right", rest_frames, "grip")
        curl_fingers_anatomical(arm, "Left", rest_frames, "grip")
        key_all(f)
    smooth_action_fcurves(act_mine)

    # Anim_AttackMelee (0..18, straight-back thrust & slash — 0 deg sideways roll!)
    act_melee = bpy.data.actions.new("Anim_AttackMelee")
    act_melee.use_fake_user = True
    arm.animation_data.action = act_melee
    for f in range(0, 19, 2):
        clear_pose()
        t = f / 18.0
        if t < 0.30:
            w = t / 0.30
            sp_pitch = -0.04 * w
            r_up = Vector((-0.34, 0.14 * w - 0.18, -0.68 + 0.42 * w))
            r_lo = Vector((-0.10, -0.58, 0.36 * w))
        elif t < 0.56:
            s = (t - 0.30) / 0.26
            sp_pitch = -0.04 + 0.16 * s
            r_up = Vector((-0.34 + 0.22 * s, -0.04 - 0.90 * s, -0.26 + 0.40 * s))
            r_lo = Vector((-0.10 + 0.18 * s, -0.58 - 0.36 * s, 0.36 - 0.26 * s))
        else:
            r = (t - 0.56) / 0.44
            sp_pitch = 0.12 * (1.0 - r)
            r_up = Vector((-0.12 - 0.12 * r, -0.94 * (1.0 - r) - 0.26 * r, 0.14 - 0.98 * r))
            r_lo = Vector((0.08 - 0.18 * r, -0.94 + 0.08 * r, 0.10 - 0.36 * r))
        arm.pose.bones["Spine"].rotation_quaternion = Quaternion((1, 0, 0), sp_pitch * 0.55)
        arm.pose.bones["Chest"].rotation_quaternion = Quaternion((1, 0, 0), sp_pitch * 0.45)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightUpperArm", r_up, update=False)
        aim_bone_world_y(arm, "LeftUpperArm", Vector((0.20, 0.08, -0.96)), update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightLowerArm", r_lo, update=False)
        aim_bone_world_y(arm, "LeftLowerArm", Vector((0.08, -0.34, -0.92)), update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightHand", r_lo, update=False)
        aim_bone_world_y(arm, "LeftHand", Vector((0.04, -0.38, -0.92)), update=False)
        bpy.context.view_layer.update()
        curl_fingers_anatomical(arm, "Right", rest_frames, "grip")
        curl_fingers_anatomical(arm, "Left", rest_frames, "open")
        key_all(f)
    smooth_action_fcurves(act_melee)

    # Anim_BowDraw (0..20, straight upright archer stance — 0 deg sideways roll!)
    act_bow_draw = bpy.data.actions.new("Anim_BowDraw")
    act_bow_draw.use_fake_user = True
    arm.animation_data.action = act_bow_draw
    for f in range(0, 21, 2):
        clear_pose()
        t = f / 20.0
        if t < 0.42:
            w = t / 0.42
            r_up = Vector((-0.52 - 0.14 * w, -0.45 + 0.72 * w, -0.15 + 0.38 * w))
            r_lo = Vector((0.42 + 0.16 * w, -0.62, 0.34 + 0.18 * w))
        elif t < 0.68:
            hold = math.sin((t - 0.42) / 0.26 * math.pi) * 0.02
            r_up = Vector((-0.66 - hold, 0.27 + hold, 0.23))
            r_lo = Vector((0.58, -0.62, 0.52))
        else:
            r = (t - 0.68) / 0.32
            recoil = math.sin(min(1.0, r * 2.5) * math.pi) * 0.16
            r_up = Vector((-0.66 + 0.18 * r - recoil, 0.27 + recoil - 0.52 * r, 0.23 - 0.36 * r))
            r_lo = Vector((0.58 - 0.16 * r, -0.62 + 0.08 * r, 0.52 - 0.18 * r))
        arm.pose.bones["Spine"].rotation_quaternion = Quaternion((1, 0, 0), 0.02)
        arm.pose.bones["Chest"].rotation_quaternion = Quaternion((1, 0, 0), 0.01)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "LeftUpperArm", Vector((0.06, -0.95, 0.14)), update=False)
        aim_bone_world_y(arm, "RightUpperArm", r_up, update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "LeftLowerArm", Vector((0.04, -0.97, 0.16)), update=False)
        aim_bone_world_y(arm, "RightLowerArm", r_lo, update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "LeftHand", Vector((0.04, -0.96, 0.20)), update=False)
        aim_bone_world_y(arm, "RightHand", Vector((-0.06, -0.92, 0.26)), update=False)
        bpy.context.view_layer.update()
        curl_fingers_anatomical(arm, "Left", rest_frames, "grip")
        curl_fingers_anatomical(arm, "Right", rest_frames, "bow_draw")
        key_all(f)
    smooth_action_fcurves(act_bow_draw)

    # Anim_FishCast (0..22, non-looping overhead whip cast settling into Anim_FishWait)
    act_fish_cast = bpy.data.actions.new("Anim_FishCast")
    act_fish_cast.use_fake_user = True
    arm.animation_data.action = act_fish_cast
    for f in range(0, 23, 2):
        clear_pose()
        t = f / 22.0
        if t < 0.38:
            w = t / 0.38
            ch_p = -0.14 * w
            r_up = Vector((-0.18, 0.24 * w - 0.16, -0.50 + 1.40 * w))
            r_lo = Vector((-0.08, 0.20 * w - 0.28, -0.20 + 1.10 * w))
            l_up = Vector((0.14, -0.22, -0.50 + 1.20 * w))
            l_lo = Vector((-0.10, -0.24, -0.20 + 1.00 * w))
        elif t < 0.66:
            s = (t - 0.38) / 0.28
            ch_p = -0.14 + 0.30 * s
            r_up = Vector((-0.18 + 0.02 * s, 0.08 - 0.72 * s, 0.90 - 1.64 * s))
            r_lo = Vector((-0.08, -0.08 - 0.78 * s, 0.90 - 0.48 * s))
            l_up = Vector((0.14 + 0.02 * s, -0.22 - 0.40 * s, 0.70 - 1.44 * s))
            l_lo = Vector((-0.10 - 0.06 * s, -0.24 - 0.64 * s, 0.80 - 0.48 * s))
        else:
            r = (t - 0.66) / 0.34
            ch_p = 0.16 * (1.0 - r)
            r_up = Vector((-0.16, -0.64 * (1.0 - r) - 0.52 * r, -0.74 * (1.0 - r) - 0.82 * r))
            r_lo = Vector((-0.08 + 0.02 * r, -0.86 * (1.0 - r) - 0.90 * r, 0.42 * (1.0 - r) + 0.26 * r))
            l_up = Vector((0.16, -0.62 * (1.0 - r) - 0.56 * r, -0.74 * (1.0 - r) - 0.78 * r))
            l_lo = Vector((-0.16 - 0.02 * r, -0.88, 0.32 * (1.0 - r) + 0.28 * r))
        arm.pose.bones["Spine"].rotation_quaternion = Quaternion((1, 0, 0), ch_p * 0.45)
        arm.pose.bones["Chest"].rotation_quaternion = Quaternion((1, 0, 0), ch_p * 0.55)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightUpperArm", r_up, update=False)
        aim_bone_world_y(arm, "LeftUpperArm", l_up, update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightLowerArm", r_lo, update=False)
        aim_bone_world_y(arm, "LeftLowerArm", l_lo, update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightHand", r_lo, update=False)
        aim_bone_world_y(arm, "LeftHand", l_lo, update=False)
        bpy.context.view_layer.update()
        curl_fingers_anatomical(arm, "Right", rest_frames, "grip")
        curl_fingers_anatomical(arm, "Left", rest_frames, "grip")
        key_all(f)
    smooth_action_fcurves(act_fish_cast)

    # Anim_FishWait (0..40, looping calm breathing rod hold)
    act_fish_wait = bpy.data.actions.new("Anim_FishWait")
    act_fish_wait.use_fake_user = True
    arm.animation_data.action = act_fish_wait
    for f in range(0, 41, 4):
        clear_pose()
        ph = (f / 40.0) * math.tau
        br = 0.5 - 0.5 * math.cos(ph)
        sw = math.sin(ph) * 0.035
        arm.pose.bones["Spine"].rotation_quaternion = Quaternion((1, 0, 0), 0.02 + br * 0.015)
        arm.pose.bones["Chest"].rotation_quaternion = Quaternion((1, 0, 0), -br * 0.028)
        uch = arm.pose.bones.get("UpperChest")
        if uch is not None:
            uch.rotation_quaternion = Quaternion((1, 0, 0), -br * 0.018)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightUpperArm", Vector((-0.16, -0.52, -0.82 + sw)), update=False)
        aim_bone_world_y(arm, "LeftUpperArm", Vector((0.16, -0.56, -0.78 + sw)), update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightLowerArm", Vector((-0.06, -0.90, 0.26 + sw)), update=False)
        aim_bone_world_y(arm, "LeftLowerArm", Vector((-0.18, -0.88, 0.28 + sw)), update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightHand", Vector((-0.06, -0.90, 0.28 + sw)), update=False)
        aim_bone_world_y(arm, "LeftHand", Vector((-0.18, -0.88, 0.30 + sw)), update=False)
        bpy.context.view_layer.update()
        curl_fingers_anatomical(arm, "Right", rest_frames, "grip")
        curl_fingers_anatomical(arm, "Left", rest_frames, "grip")
        key_all(f)
    smooth_action_fcurves(act_fish_wait)

    # Anim_FishReel (0..22, non-looping hook-set yank & 2 crisp crank rotations)
    act_fish_reel = bpy.data.actions.new("Anim_FishReel")
    act_fish_reel.use_fake_user = True
    arm.animation_data.action = act_fish_reel
    for f in range(0, 23, 2):
        clear_pose()
        t = f / 22.0
        if t < 0.34:
            w = t / 0.34
            lean = -0.20 * w
            r_up = Vector((-0.22, 0.08 * w - 0.36, -0.70 + 0.30 * w))
            r_lo = Vector((-0.08, -0.72, 0.64))
            l_up = Vector((0.16, -0.54, -0.78))
            l_lo = Vector((-0.18, -0.86, 0.30))
        elif t < 0.78:
            lean = -0.20
            ang = ((t - 0.34) / 0.44) * 2.0 * math.tau
            r_up = Vector((-0.22, -0.28, -0.40))
            r_lo = Vector((-0.08, -0.72, 0.64))
            l_up = Vector((0.16, -0.52, -0.78))
            l_lo = Vector((-0.18, -0.82 + math.cos(ang) * 0.18, 0.32 + math.sin(ang) * 0.18))
        else:
            r = (t - 0.78) / 0.22
            lean = -0.20 * (1.0 - r)
            r_up = Vector((-0.22 + 0.06 * r, -0.28 - 0.24 * r, -0.40 - 0.42 * r))
            r_lo = Vector((-0.08 + 0.02 * r, -0.72 - 0.18 * r, 0.64 - 0.38 * r))
            l_up = Vector((0.16, -0.52 - 0.04 * r, -0.78))
            l_lo = Vector((-0.18, -0.82 - 0.06 * r, 0.32 - 0.04 * r))
        arm.pose.bones["Spine"].rotation_quaternion = Quaternion((1, 0, 0), lean * 0.55)
        arm.pose.bones["Chest"].rotation_quaternion = Quaternion((1, 0, 0), lean * 0.45)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightUpperArm", r_up, update=False)
        aim_bone_world_y(arm, "LeftUpperArm", l_up, update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightLowerArm", r_lo, update=False)
        aim_bone_world_y(arm, "LeftLowerArm", l_lo, update=False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightHand", r_lo, update=False)
        aim_bone_world_y(arm, "LeftHand", l_lo, update=False)
        bpy.context.view_layer.update()
        curl_fingers_anatomical(arm, "Right", rest_frames, "grip")
        curl_fingers_anatomical(arm, "Left", rest_frames, "grip")
        key_all(f)
    smooth_action_fcurves(act_fish_reel)

    # 4. Five 3P Grip Clips (keyed on arm/finger bones for RightHandGrip / LeftHandGrip override AvatarMask layers)
    arm_bone_names = [
        pb.name for pb in arm.pose.bones
        if pb.name.startswith(("LeftShoulder", "LeftUpperArm", "LeftLowerArm", "LeftHand", "LeftThumb", "LeftIndex", "LeftMiddle", "LeftRing", "LeftLittle",
                              "RightShoulder", "RightUpperArm", "RightLowerArm", "RightHand", "RightThumb", "RightIndex", "RightMiddle", "RightRing", "RightLittle"))
    ]

    def build_3p_grip_action(act_name: str, pose_fn) -> None:
        act = bpy.data.actions.new(act_name)
        act.use_fake_user = True
        arm.animation_data.action = act
        clear_pose()
        pose_fn()
        for f in (0, 24):
            for bname in arm_bone_names:
                arm.pose.bones[bname].keyframe_insert("rotation_quaternion", frame=f)

    def pose_3p_open():
        pose_arms_swing(0.0, 0.0, 0.08)

    def pose_3p_carry(r_mode: str):
        # Right forearm horizontal forward, angled slightly outward (+15 deg) so axes/blades never slice across chest
        aim_bone_world_y(arm, "RightUpperArm", Vector((-0.26, -0.26, -0.92)))
        aim_bone_world_y(arm, "RightLowerArm", Vector((-0.22, -0.91, -0.32)))
        aim_bone_world_y(arm, "RightHand", Vector((-0.18, -0.96, -0.04)))
        align_socket_upright(arm, "RightHand", "RightHand_GripSocket", Vector((0.18, 0.0, 0.98)).normalized())
        curl_fingers_anatomical(arm, "Right", rest_frames, r_mode)
        aim_bone_world_y(arm, "LeftUpperArm", Vector((0.18, -0.05, -0.97)))
        aim_bone_world_y(arm, "LeftLowerArm", Vector((0.06, -0.22, -0.96)))
        aim_bone_world_y(arm, "LeftHand", Vector((-0.02, -0.24, -0.97)))
        curl_fingers_anatomical(arm, "Left", rest_frames, "open")

    def pose_3p_palm_carry():
        # Supinated right forearm presenting palm upward (HND_CARRY_PALM_R)
        aim_bone_world_y(arm, "RightUpperArm", Vector((-0.14, -0.28, -0.95)))
        aim_bone_world_y(arm, "RightLowerArm", Vector((-0.08, -0.96, -0.22)))
        aim_bone_world_y(arm, "RightHand", Vector((-0.04, -0.99, 0.06)))
        align_palm_up(arm, "RightLowerArm", "RightHand", "RightHand_PalmSocket", Vector((0.0, 0.0, 1.0)))
        curl_fingers_anatomical(arm, "Right", rest_frames, "palm_carry")
        aim_bone_world_y(arm, "LeftUpperArm", Vector((0.18, -0.05, -0.97)))
        aim_bone_world_y(arm, "LeftLowerArm", Vector((0.06, -0.22, -0.96)))
        aim_bone_world_y(arm, "LeftHand", Vector((-0.02, -0.24, -0.97)))
        curl_fingers_anatomical(arm, "Left", rest_frames, "open")

    def pose_3p_bow():
        # Left arm (+X) extended holding bow nearly upright (~12 deg right cant); Right arm (-X) draws string
        aim_bone_world_y(arm, "LeftUpperArm", Vector((0.06, -0.95, 0.14)))
        aim_bone_world_y(arm, "LeftLowerArm", Vector((0.04, -0.97, 0.16)))
        aim_bone_world_y(arm, "LeftHand", Vector((0.04, -0.96, 0.20)))
        align_socket_upright(arm, "LeftHand", "LeftHand_GripSocket", Vector((-0.20, 0.0, 0.98)))
        curl_fingers_anatomical(arm, "Left", rest_frames, "grip")
        aim_bone_world_y(arm, "RightUpperArm", Vector((-0.50, -0.62, -0.25)))
        aim_bone_world_y(arm, "RightLowerArm", Vector((0.46, -0.50, 0.56)))
        aim_bone_world_y(arm, "RightHand", Vector((-0.06, -0.92, 0.26)))
        curl_fingers_anatomical(arm, "Right", rest_frames, "bow_draw")

    def pose_3p_twohanded():
        aim_bone_world_y(arm, "RightUpperArm", Vector((-0.18, -0.30, -0.93)))
        aim_bone_world_y(arm, "RightLowerArm", Vector((-0.08, -0.84, -0.45)))
        aim_bone_world_y(arm, "RightHand", Vector((0.02, -0.88, -0.40)))
        curl_fingers_anatomical(arm, "Right", rest_frames, "grip")
        rs_pb = arm.pose.bones["RightHand_GripSocket"]
        ls_tgt = rs_pb.matrix.translation + rs_pb.matrix.col[1].to_3d().normalized() * 0.24
        solve_two_bone_ik_arm(arm, "Left", ls_tgt, Vector((0.42, -0.15, -0.55)))
        aim_bone_world_y(arm, "LeftHand", Vector((-0.02, -0.92, -0.30)))
        curl_fingers_anatomical(arm, "Left", rest_frames, "grip")

    build_3p_grip_action("3P_Grip_Open", pose_3p_open)
    build_3p_grip_action("3P_Grip_Grip", lambda: pose_3p_carry("grip"))
    build_3p_grip_action("3P_Grip_Pinch", pose_3p_palm_carry)
    build_3p_grip_action("3P_Grip_BowHold", pose_3p_bow)
    build_3p_grip_action("3P_Grip_TwoHanded", pose_3p_twohanded)

    arm.animation_data.action = act_idle
    bpy.context.scene.frame_set(0)
    bpy.ops.object.mode_set(mode="OBJECT")


def build_fp_arms_asset(pelvis_z: float) -> bpy.types.Object:
    reset_scene()
    mats = build_material_palette()

    md = TargetService.get_default_macro_info_dict()
    md.update({"gender": 1.0, "muscle": 0.58, "weight": 0.45, "height": 0.50, "age": 0.55})
    h = HumanService.create_human(mask_helpers=True, detailed_helpers=True, extra_vertex_groups=True, feet_on_ground=True, scale=0.1, macro_detail_dict=md)
    arm = HumanService.add_builtin_rig(h, "game_engine")
    arm.name = "FPArmature"
    rename_rig_and_vgroups(arm, [h])
    strip_mpfb_helpers_and_bake(h)

    elbow_x = abs(arm.data.bones["LeftLowerArm"].head_local.x)
    bicep_min_x = abs(arm.data.bones["LeftUpperArm"].head_local.x) + 0.02
    sleeve_max_x = elbow_x + 0.02

    sleeves = extract_region_shell(
        h, "FP_Sleeves", mats["tunic"],
        lambda f: bicep_min_x <= abs(f.calc_center_median().x) <= sleeve_max_x and f.calc_center_median().z > pelvis_z - 0.1,
        solidify_thickness=0.007,
        fold_fn=lambda co: 0.006 + (0.004 if abs(co.x) > sleeve_max_x - 0.025 else 0.0),
        uv_scale=2.4, smooth_borders=8,
    )
    l_elbow_h = arm.data.bones["LeftLowerArm"].head_local.copy()
    l_hand_h = arm.data.bones["LeftHand"].head_local.copy()
    l_fa_dir = (l_hand_h - l_elbow_h).normalized()
    l_fa_len = (l_hand_h - l_elbow_h).length
    r_elbow_h = arm.data.bones["RightLowerArm"].head_local.copy()
    r_hand_h = arm.data.bones["RightHand"].head_local.copy()
    r_fa_dir = (r_hand_h - r_elbow_h).normalized()
    r_fa_len = (r_hand_h - r_elbow_h).length

    def is_wrist_wrap_face(f) -> bool:
        c = f.calc_center_median()
        if c.x >= 0.0:
            proj = (c - l_elbow_h).dot(l_fa_dir)
            perp = ((c - l_elbow_h) - l_fa_dir * proj).length
            return (l_fa_len - 0.085) <= proj <= (l_fa_len - 0.022) and perp < 0.08
        proj = (c - r_elbow_h).dot(r_fa_dir)
        perp = ((c - r_elbow_h) - r_fa_dir * proj).length
        return (r_fa_len - 0.085) <= proj <= (r_fa_len - 0.022) and perp < 0.08

    wraps = extract_region_shell(
        h, "FP_WristWraps", mats["leather"],
        is_wrist_wrap_face,
        solidify_thickness=0.0045, fold_fn=lambda co: 0.003, uv_scale=2.2, smooth_borders=14,
    )

    bm = bmesh.new()
    bm.from_mesh(h.data)
    bm.faces.ensure_lookup_table()
    to_del = [f for f in bm.faces if abs(f.calc_center_median().x) < bicep_min_x or f.calc_center_median().z < pelvis_z - 0.15]
    if to_del:
        bmesh.ops.delete(bm, geom=to_del, context="FACES")
    loose = [v for v in bm.verts if not v.link_faces]
    if loose:
        bmesh.ops.delete(bm, geom=loose, context="VERTS")
    bm.normal_update()
    bm.to_mesh(h.data)
    bm.free()

    h.data.materials.clear()
    h.data.materials.append(mats["skin"])
    for p in h.data.polygons:
        p.material_index = 0
        p.use_smooth = True

    bpy.ops.object.select_all(action="DESELECT")
    for o in (h, sleeves, wraps):
        o.select_set(True)
    bpy.context.view_layer.objects.active = h
    bpy.ops.object.join()
    h.name = "ArmsMesh"
    h.data.name = "Mesh_FP_Arms"

    keep_arm_bones = {"Root", "Hips", "Spine", "Chest", "UpperChest"}
    for b in arm.data.bones:
        if b.name.startswith(("LeftShoulder", "LeftUpperArm", "LeftLowerArm", "LeftHand", "LeftThumb", "LeftIndex", "LeftMiddle", "LeftRing", "LeftLittle",
                              "RightShoulder", "RightUpperArm", "RightLowerArm", "RightHand", "RightThumb", "RightIndex", "RightMiddle", "RightRing", "RightLittle")):
            keep_arm_bones.add(b.name)

    set_active(arm)
    bpy.ops.object.mode_set(mode="EDIT")
    for eb in list(arm.data.edit_bones):
        if eb.name not in keep_arm_bones:
            arm.data.edit_bones.remove(eb)
    bpy.ops.object.mode_set(mode="OBJECT")

    add_dual_grip_socket_bones(arm, "ViewmodelHandSocket", "ViewmodelLeftHandSocket", "ViewmodelPalmSocket")
    rest_frames = {
        "Right": compute_rest_palm_frame(arm.data.bones, "Right"),
        "Left": compute_rest_palm_frame(arm.data.bones, "Left"),
    }

    for mod in list(h.modifiers):
        if mod.type == "ARMATURE":
            h.modifiers.remove(mod)
    h.modifiers.new("Armature", "ARMATURE").object = arm
    h.parent = arm

    chest_rest = arm.data.bones["UpperChest"].head_local.copy()
    target_chest = Vector((0.0, 0.15, -0.34))
    world_delta = target_chest - chest_rest

    bpy.context.scene.render.fps = 24
    set_active(arm)
    bpy.ops.object.mode_set(mode="POSE")
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"

    def reset_fp_base():
        for pb in arm.pose.bones:
            pb.location = (0.0, 0.0, 0.0)
            pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        bpy.context.view_layer.update()
        hips_pb = arm.pose.bones["Hips"]
        hm = hips_pb.matrix.copy()
        hm.translation += world_delta
        hips_pb.matrix = hm
        bpy.context.view_layer.update()

    def set_fp_dirs(r_el, r_fa, r_hd, l_el, l_fa, l_hd, r_mode, l_mode):
        reset_fp_base()
        aim_bone_world_y(arm, "RightUpperArm", r_el)
        aim_bone_world_y(arm, "RightLowerArm", r_fa)
        aim_bone_world_y(arm, "RightHand", r_hd)
        aim_bone_world_y(arm, "LeftUpperArm", l_el)
        aim_bone_world_y(arm, "LeftLowerArm", l_fa)
        aim_bone_world_y(arm, "LeftHand", l_hd)
        curl_fingers_anatomical(arm, "Right", rest_frames, r_mode)
        curl_fingers_anatomical(arm, "Left", rest_frames, l_mode)

    arm.animation_data_create()

    def make_fp_action(name: str, builder_fn):
        act = bpy.data.actions.new(name)
        act.use_fake_user = True
        arm.animation_data.action = act
        builder_fn()
        for f in (0, 24):
            for pb in arm.pose.bones:
                pb.keyframe_insert("location", frame=f)
                pb.keyframe_insert("rotation_quaternion", frame=f)
        return act

    # 0: FP_Grip_Open
    make_fp_action(
        "FP_Grip_Open",
        lambda: set_fp_dirs(
            Vector((0.12, -0.55, -0.82)), Vector((-0.05, -0.94, 0.32)), Vector((-0.10, -0.92, 0.36)),
            Vector((-0.14, -0.50, -0.85)), Vector((0.08, -0.92, 0.28)), Vector((0.12, -0.90, 0.30)),
            "open", "open",
        ),
    )

    # 1: FP_Grip_Grip (HND_GRIP_TOOL_R — lifted slightly into view so palm & fingers wrapping haft are clearly framed)
    def build_fp_tool_grip():
        set_fp_dirs(
            Vector((0.08, -0.74, -0.66)), Vector((-0.16, -0.82, 0.54)), Vector((-0.10, -0.82, 0.56)),
            Vector((-0.14, -0.45, -0.88)), Vector((0.10, -0.88, 0.22)), Vector((0.12, -0.85, 0.25)),
            "open", "open",
        )
        align_socket_upright(arm, "RightHand", "ViewmodelHandSocket", Vector((0.20, -0.10, 0.97)).normalized())
        curl_fingers_anatomical(arm, "Right", rest_frames, "grip")

    act_grip = make_fp_action("FP_Grip_Grip", build_fp_tool_grip)

    # 2: FP_Grip_Pinch (HND_CARRY_PALM_R — lifted supinated open-cupped palm carrying ingots/food/resources clearly)
    def build_fp_palm_carry():
        set_fp_dirs(
            Vector((0.06, -0.76, -0.64)), Vector((-0.18, -0.84, 0.48)), Vector((-0.12, -0.90, 0.36)),
            Vector((-0.14, -0.45, -0.88)), Vector((0.10, -0.88, 0.22)), Vector((0.12, -0.85, 0.25)),
            "open", "open",
        )
        align_palm_up(arm, "RightLowerArm", "RightHand", "ViewmodelPalmSocket", Vector((0.06, 0.14, 0.99)).normalized())
        curl_fingers_anatomical(arm, "Right", rest_frames, "palm_carry")

    make_fp_action("FP_Grip_Pinch", build_fp_palm_carry)

    # 3: FP_Grip_BowHold (Left arm +X holds Bow riser cleanly on screen-left; Right arm -X draws string down-right)
    def build_fp_bowhold():
        reset_fp_base()
        solve_two_bone_ik_arm(arm, "Left", Vector((0.18, -0.54, -0.10)), Vector((0.46, -0.22, -0.66)))
        aim_bone_world_y(arm, "LeftHand", Vector((-0.04, -0.94, 0.30)))
        align_socket_upright(arm, "LeftHand", "ViewmodelLeftHandSocket", Vector((-0.16, 0.0, 0.99)).normalized())
        curl_fingers_anatomical(arm, "Left", rest_frames, "grip")
        solve_two_bone_ik_arm(arm, "Right", Vector((-0.17, -0.32, -0.14)), Vector((-0.48, -0.20, -0.66)))
        aim_bone_world_y(arm, "RightHand", Vector((0.10, -0.90, 0.28)))
        curl_fingers_anatomical(arm, "Right", rest_frames, "bow_draw")

    make_fp_action("FP_Grip_BowHold", build_fp_bowhold)

    # 4: FP_Grip_TwoHanded (Right holds base shaft right/low; Left IK reaches +16cm up shaft with elbow tucked low-left)
    def build_fp_twohanded():
        reset_fp_base()
        solve_two_bone_ik_arm(arm, "Right", Vector((-0.20, -0.34, -0.25)), Vector((-0.48, -0.14, -0.82)))
        aim_bone_world_y(arm, "RightHand", Vector((0.08, -0.94, 0.30)))
        align_socket_upright(arm, "RightHand", "ViewmodelHandSocket", Vector((0.30, -0.68, 0.67)).normalized())
        curl_fingers_anatomical(arm, "Right", rest_frames, "grip")
        rs_pb = arm.pose.bones["ViewmodelHandSocket"]
        ls_target = rs_pb.matrix.translation + rs_pb.matrix.col[1].to_3d().normalized() * 0.16
        solve_two_bone_ik_arm(arm, "Left", ls_target, Vector((0.40, -0.14, -0.96)))
        aim_bone_world_y(arm, "LeftHand", Vector((-0.24, -0.92, 0.30)))
        curl_fingers_anatomical(arm, "Left", rest_frames, "grip")

    make_fp_action("FP_Grip_TwoHanded", build_fp_twohanded)

    arm.animation_data.action = act_grip
    bpy.context.scene.frame_set(0)
    bpy.ops.object.mode_set(mode="OBJECT")

    os.makedirs(BLEND_OUT, exist_ok=True)
    os.makedirs(ART_OUT, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_OUT, "CHAR_Survivor_FPArms.blend"))

    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    h.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(ART_OUT, "CHAR_Survivor_FPArms.fbx"),
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False,
        bake_anim_simplify_factor=0.1,
        mesh_smooth_type="FACE",
    )
    return arm


def render_previews(arm: bpy.types.Object, bodies: list[bpy.types.Object], hairs: list[bpy.types.Object],
                    facials: list[bpy.types.Object], accs: list[bpy.types.Object], details: list[bpy.types.Object]) -> None:
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 768
    scene.render.resolution_y = 896
    scene.render.image_settings.file_format = "PNG"

    world = bpy.data.worlds.new("PreviewWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.045, 0.068, 0.105, 1.0)
        bg.inputs["Strength"].default_value = 0.85

    def add_light(name, pos, energy, color):
        ldata = bpy.data.lights.new(name, type="AREA")
        ldata.energy = energy
        ldata.color = color
        ldata.size = 1.4
        lobj = bpy.data.objects.new(name, ldata)
        bpy.context.collection.objects.link(lobj)
        lobj.location = pos
        lobj.rotation_euler = (Vector((0.0, 0.0, 1.05)) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()

    add_light("KeyLight", (-1.5, -2.0, 2.0), 175.0, (1.0, 0.92, 0.84))
    add_light("FillLight", (1.6, -1.8, 1.5), 95.0, (0.76, 0.86, 1.0))
    add_light("RimLight", (0.2, 1.8, 2.1), 150.0, (0.65, 0.84, 1.0))

    cam_data = bpy.data.cameras.new("PreviewCam")
    cam_data.lens = 45.0
    cam = bpy.data.objects.new("PreviewCam", cam_data)
    bpy.context.collection.objects.link(cam)
    scene.camera = cam

    def set_visibility(b_idx, h_idx, f_idx, a_idx, d_idx):
        for i, o in enumerate(bodies):
            o.hide_render = (i != b_idx)
        for i, o in enumerate(hairs):
            o.hide_render = (i != h_idx)
        for i, o in enumerate(facials):
            o.hide_render = ((i + 1) != f_idx)
        for i, o in enumerate(accs):
            o.hide_render = ((i + 1) != a_idx)
        for i, o in enumerate(details):
            o.hide_render = (i != d_idx)

    def aim_cam(pos, target):
        cam.location = pos
        cam.rotation_euler = (Vector(target) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()

    set_visibility(0, 0, 1, 0, 1)
    aim_cam((-0.85, -2.45, 1.08), (0.0, 0.0, 0.92))
    scene.render.filepath = os.path.join(PREVIEW_DIR, "blender_char_male_34.png")
    bpy.ops.render.render(write_still=True)

    set_visibility(2, 4, 0, 0, 0)
    aim_cam((0.75, -2.45, 1.06), (0.0, 0.0, 0.90))
    scene.render.filepath = os.path.join(PREVIEW_DIR, "blender_char_female_34.png")
    bpy.ops.render.render(write_still=True)

    # Female Head & Hair Close-ups (Front & Side on Hair_4, Side on Hair_5)
    aim_cam((0.0, -0.68, 1.59), (0.0, -0.02, 1.55))
    scene.render.filepath = os.path.join(PREVIEW_DIR, "blender_female_head_front.png")
    bpy.ops.render.render(write_still=True)

    aim_cam((0.68, -0.08, 1.59), (0.0, 0.02, 1.55))
    scene.render.filepath = os.path.join(PREVIEW_DIR, "blender_female_head_side.png")
    bpy.ops.render.render(write_still=True)

    set_visibility(2, 5, 0, 0, 0)
    aim_cam((0.72, 0.06, 1.59), (0.0, 0.04, 1.55))
    scene.render.filepath = os.path.join(PREVIEW_DIR, "blender_female_ponytail_side.png")
    bpy.ops.render.render(write_still=True)

    # v19 Elevated Crown & Nape Inspection Renders on Female Body_2
    for h_idx in (3, 4, 5, 7):
        set_visibility(2, h_idx, 0, 0, 0)
        aim_cam((0.32, 0.46, 1.98), (0.0, -0.02, 1.62))
        scene.render.filepath = os.path.join(PREVIEW_DIR, f"blender_v19_crown_hair{h_idx}.png")
        bpy.ops.render.render(write_still=True)

    # v31 Straight-Back Chop Front Render & 3P Grip-Hole Close-up (Ø 0.032m haft through RightHand_GripSocket)
    set_visibility(0, 0, 1, 0, 1)
    bpy.ops.mesh.primitive_cylinder_add(radius=0.016, depth=0.46, location=(0, 0, 0))
    grip_dowel = bpy.context.active_object
    rot_y_to_z = Quaternion((1, 0, 0), math.radians(90.0)).to_matrix().to_4x4()

    arm.animation_data.action = bpy.data.actions["Anim_ChopTree"]
    scene.frame_set(12)
    bpy.context.view_layer.update()
    spb_r = arm.pose.bones.get("RightHand_GripSocket")
    if spb_r:
        grip_dowel.matrix_world = arm.matrix_world @ spb_r.matrix @ rot_y_to_z
    aim_cam((0.0, -2.55, 1.15), (0.0, 0.0, 0.95))
    scene.render.filepath = os.path.join(PREVIEW_DIR, "blender_v31_3p_chop_front.png")
    bpy.ops.render.render(write_still=True)

    arm.animation_data.action = bpy.data.actions["3P_Grip_Grip"]
    scene.frame_set(0)
    bpy.context.view_layer.update()
    if spb_r:
        grip_dowel.matrix_world = arm.matrix_world @ spb_r.matrix @ rot_y_to_z
        r_pos = (arm.matrix_world @ spb_r.matrix).translation
        aim_cam((r_pos.x - 0.16, r_pos.y - 0.18, r_pos.z + 0.08), r_pos)
    scene.render.filepath = os.path.join(PREVIEW_DIR, "blender_v31_3p_grip_closeup.png")
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(grip_dowel, do_unlink=True)


def render_fp_preview(arm: bpy.types.Object) -> None:
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 960
    scene.render.resolution_y = 600
    scene.render.image_settings.file_format = "PNG"

    world = bpy.data.worlds.new("FPWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.09, 0.14, 0.20, 1.0)
        bg.inputs["Strength"].default_value = 0.9

    ldata = bpy.data.lights.new("FPKey", type="AREA")
    ldata.energy = 28.0
    lobj = bpy.data.objects.new("FPKey", ldata)
    bpy.context.collection.objects.link(lobj)
    lobj.location = (0.2, 0.2, 0.4)
    lobj.rotation_euler = (Vector((0.2, -0.45, -0.2)) - lobj.location).to_track_quat("-Z", "Y").to_euler()

    bpy.ops.mesh.primitive_cylinder_add(radius=0.017, depth=0.46, location=(0, 0, 0))
    dowel = bpy.context.active_object
    rot_y_to_z = Quaternion((1, 0, 0), math.radians(90.0)).to_matrix().to_4x4()

    def attach_dowel(sock_name: str):
        bpy.context.view_layer.update()
        spb = arm.pose.bones.get(sock_name)
        if spb:
            dowel.matrix_world = arm.matrix_world @ spb.matrix @ rot_y_to_z

    cam_data = bpy.data.cameras.new("FPCam")
    cam_data.lens = 22.0
    cam_data.clip_start = 0.04
    cam = bpy.data.objects.new("FPCam", cam_data)
    bpy.context.collection.objects.link(cam)
    scene.camera = cam

    # 1. FP_Grip_Grip camera view + close-up on fist wrapping cylinder
    arm.animation_data.action = bpy.data.actions["FP_Grip_Grip"]
    scene.frame_set(0)
    attach_dowel("ViewmodelHandSocket")
    cam.location = (0.0, 0.0, 0.0)
    cam.rotation_euler = Vector((0.0, -1.0, 0.0)).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(PREVIEW_DIR, "blender_fp_arms.png")
    bpy.ops.render.render(write_still=True)

    spb_r = arm.pose.bones["ViewmodelHandSocket"]
    r_pos = (arm.matrix_world @ spb_r.matrix).translation
    cam.location = r_pos + Vector((-0.18, -0.18, 0.06))
    cam.rotation_euler = (r_pos - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(PREVIEW_DIR, "blender_v31_fp_grip_closeup.png")
    bpy.ops.render.render(write_still=True)

    # 1b. FP_Grip_Pinch (PalmCarry) close-up with beveled gold ingot resting on ViewmodelPalmSocket
    dowel.hide_render = True
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 0))
    ingot = bpy.context.active_object
    ingot.scale = (0.075, 0.15, 0.055)
    bpy.ops.object.transform_apply(scale=True)
    for v in ingot.data.vertices:
        if v.co.z > 0.0:
            v.co.x *= 0.78
            v.co.y *= 0.86
        v.co.z += 0.0275  # bottom at local z = 0
    ingot.data.update()
    gold_mat = bpy.data.materials.new("PreviewGold")
    gold_mat.use_nodes = True
    bsdf = gold_mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (0.86, 0.64, 0.18, 1.0)
        bsdf.inputs["Metallic"].default_value = 0.92
        bsdf.inputs["Roughness"].default_value = 0.28
    ingot.data.materials.append(gold_mat)

    arm.animation_data.action = bpy.data.actions["FP_Grip_Pinch"]
    scene.frame_set(0)
    bpy.context.view_layer.update()
    spb_p = arm.pose.bones["ViewmodelPalmSocket"]
    # Map socket +Y (palm_in up) to ingot +Z (up)
    ingot_rot = Quaternion((1, 0, 0), math.radians(-90.0)).to_matrix().to_4x4()
    ingot.matrix_world = arm.matrix_world @ spb_p.matrix @ ingot_rot
    p_pos = (arm.matrix_world @ spb_p.matrix).translation
    cam.location = p_pos + Vector((-0.20, -0.22, 0.14))
    cam.rotation_euler = (p_pos + Vector((0.0, 0.0, 0.02)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(PREVIEW_DIR, "blender_fp_palm_closeup.png")
    bpy.ops.render.render(write_still=True)

    # Also render 1P camera view of PalmCarry
    cam.location = (0.0, 0.0, 0.0)
    cam.rotation_euler = Vector((0.0, -1.0, 0.0)).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(PREVIEW_DIR, "blender_fp_palm_cam.png")
    bpy.ops.render.render(write_still=True)
    ingot.hide_render = True
    dowel.hide_render = False

    # 2. FP_Grip_TwoHanded
    arm.animation_data.action = bpy.data.actions["FP_Grip_TwoHanded"]
    scene.frame_set(0)
    attach_dowel("ViewmodelHandSocket")
    cam.location = (0.0, 0.0, 0.0)
    cam.rotation_euler = Vector((0.0, -1.0, 0.0)).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(PREVIEW_DIR, "blender_fp_twohanded.png")
    bpy.ops.render.render(write_still=True)

    # 3. FP_Grip_BowHold
    arm.animation_data.action = bpy.data.actions["FP_Grip_BowHold"]
    scene.frame_set(0)
    attach_dowel("ViewmodelLeftHandSocket")
    scene.render.filepath = os.path.join(PREVIEW_DIR, "blender_fp_bowhold.png")
    bpy.ops.render.render(write_still=True)


def main() -> int:
    reset_scene()
    mats = build_material_palette()

    presets = [
        {"gender": 1.0, "muscle": 0.58, "weight": 0.45, "height": 0.50, "age": 0.55},
        {"gender": 1.0, "muscle": 0.94, "weight": 0.68, "height": 0.51, "age": 0.58},
        {"gender": 0.0, "muscle": 0.40, "weight": 0.38, "height": 0.58, "age": 0.38, "cupsize": 0.48},
        {"gender": 0.0, "muscle": 0.72, "weight": 0.50, "height": 0.58, "age": 0.42, "cupsize": 0.54},
    ]

    bodies: list[bpy.types.Object] = []
    untrimmed_body0 = None
    arm = None
    landmarks = {}
    ref_crown_z = None
    ref_forehead_y = None

    for idx, macro in enumerate(presets):
        body, ref0, arm, lm = build_body_preset(idx, macro, untrimmed_body0, arm, mats, ref_crown_z, ref_forehead_y)
        bodies.append(body)
        if idx == 0:
            untrimmed_body0 = ref0
            landmarks = lm
            ref_crown_z = lm["crown_z"]
            ref_forehead_y = lm["forehead_y"]

    # Sanity-check finger rest-pose alignment across all 4 bodies (< 0.025m from shared rig bones)
    check_bones = ("RightIndexProximal", "RightIndexDistal", "RightThumbDistal", "LeftIndexProximal", "LeftIndexDistal")
    for b_obj in bodies:
        vgs_b = {vg.index: vg.name for vg in b_obj.vertex_groups}
        for bn in check_bones:
            pts = [v.co for v in b_obj.data.vertices for g in v.groups if vgs_b.get(g.group) == bn and g.weight > 0.5]
            if not pts:
                continue
            rc = sum(pts, Vector((0.0, 0.0, 0.0))) / len(pts)
            dist = (rc - arm.data.bones[bn].head_local).length
            print(f"[CharBuild] FingerAlign {b_obj.name} {bn}: {dist:.4f}m")
            if dist >= 0.025:
                raise RuntimeError(f"Finger alignment failed on {b_obj.name} {bn}: {dist:.4f}m >= 0.025m")

    scalp_pts = [untrimmed_body0.data.vertices[i].co for i in vg_indices(untrimmed_body0, "scalp")]
    add_hair_bone_chains(arm, landmarks, scalp_pts)
    normalize_body_bone_rolls(arm)
    add_dual_grip_socket_bones(arm, "RightHand_GripSocket", "LeftHand_GripSocket", "RightHand_PalmSocket")

    details = build_outfit_details(untrimmed_body0, arm, landmarks["pelvis_z"], landmarks["neck_z"], mats)
    hairs = build_hair_variants(untrimmed_body0, arm, landmarks["head_z"], mats, bodies)
    facials, accs = build_facial_hair_and_accessories(untrimmed_body0, arm, landmarks, mats)

    # v19 Build-Time Zero Scalp Exposure & Crown Weight Lock Assertions across ALL Body_0..3 x Hair_0..7
    h_z = landmarks["head_z"]
    h_ctr = Vector((0.0, -0.04, h_z + 0.05))
    scalp_set = set(vg_indices(untrimmed_body0, "scalp"))
    audit_errors = []
    for ho in hairs:
        vgs_h = {vg.index: vg.name for vg in ho.vertex_groups}
        non_head = 0
        for v in ho.data.vertices:
            if v.co.z >= h_z + 0.048:
                for g in v.groups:
                    if vgs_h.get(g.group) != "Head" and g.weight > 0.001:
                        non_head += 1
                        break
        max_poke = 0.0
        pokes = 0
        worst_pt = None
        for b_obj in bodies:
            for v in b_obj.data.vertices:
                if v.co.z <= h_z + 0.110 or v.co.y <= -0.085:
                    continue
                ok, loc, _, _ = ho.closest_point_on_mesh(v.co)
                if not ok:
                    continue
                od = (v.co - h_ctr).normalized()
                diff = (v.co - loc).dot(od)
                if diff > 0.0012:
                    pokes += 1
                    if diff > max_poke:
                        max_poke = diff
                        worst_pt = (b_obj.name, tuple(round(c, 4) for c in v.co), tuple(round(c, 4) for c in loc))
        print(f"[CharBuild] CrownAudit {ho.name}: non_head_crown={non_head}, scalp_pokes={pokes}, max_poke={max_poke:.4f}m worst={worst_pt}")
        if non_head > 0:
            audit_errors.append(f"{ho.name} has {non_head} non-Head weighted vertices above crown lock!")
        if pokes > 0:
            audit_errors.append(f"{ho.name} exposes {pokes} scalp vertices (max_poke={max_poke:.4f}m) across Body_0..3: {worst_pt}")
    if audit_errors:
        raise RuntimeError("\n".join(audit_errors))

    bpy.data.objects.remove(untrimmed_body0, do_unlink=True)

    create_3p_animations(arm)

    all_meshes = bodies + details + hairs + facials + accs
    for obj in all_meshes:
        obj.hide_viewport = False
        obj.hide_render = False
        obj.data.calc_loop_triangles()

    os.makedirs(BLEND_OUT, exist_ok=True)
    os.makedirs(ART_OUT, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_OUT, "CHAR_Survivor_Master.blend"))

    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    for obj in all_meshes:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(ART_OUT, "CHAR_Survivor_Master.fbx"),
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False,
        bake_anim_simplify_factor=0.1,
        mesh_smooth_type="FACE",
    )

    print(f"[CharBuild] Exported CHAR_Survivor_Master.fbx with {len(bodies)} bodies ({len(bodies[0].data.loop_triangles)} tris on Body_0), {len(hairs)} hairs, {len(facials)} facials, {len(accs)} accs, {len(details)} details, {len(arm.data.bones)} bones.")

    # Export all 11 standalone In-Place locomotion clips into Assets/_Project/Art/Animations/Kimodo/
    kimodo_out = r"E:\GameNew\EmberIsle_Unity\Assets\_Project\Art\Animations\Kimodo"
    os.makedirs(kimodo_out, exist_ok=True)
    loco_clips = (
        "Anim_Idle", "Anim_Walk", "Anim_Sprint", "Anim_WalkBack",
        "Anim_StrafeLeft", "Anim_StrafeRight", "Anim_Jump", "Anim_Fall",
        "Anim_Land", "Anim_CrouchIdle", "Anim_CrouchWalk",
    )
    prev_action = arm.animation_data.action
    prev_end = bpy.context.scene.frame_end
    for clip_name in loco_clips:
        act = bpy.data.actions.get(clip_name)
        if act is None:
            print(f"[CharBuild] WARNING: Missing locomotion action '{clip_name}'")
            continue
        arm.animation_data.action = act
        bpy.context.scene.frame_start = int(round(act.frame_range[0]))
        bpy.context.scene.frame_end = int(round(act.frame_range[1]))
        bpy.ops.object.select_all(action="DESELECT")
        arm.select_set(True)
        bpy.context.view_layer.objects.active = arm
        out_fbx = os.path.join(kimodo_out, f"{clip_name}.fbx")
        bpy.ops.export_scene.fbx(
            filepath=out_fbx,
            use_selection=True,
            object_types={"ARMATURE"},
            apply_scale_options="FBX_SCALE_UNITS",
            axis_forward="-Z",
            axis_up="Y",
            bake_space_transform=False,
            primary_bone_axis="Y",
            secondary_bone_axis="X",
            add_leaf_bones=False,
            bake_anim=True,
            bake_anim_use_all_actions=False,
            bake_anim_use_nla_strips=False,
            bake_anim_simplify_factor=0.05,
        )
        print(f"[CharBuild] Exported Kimodo In-Place clip -> {out_fbx} ({bpy.context.scene.frame_start}..{bpy.context.scene.frame_end})")
    arm.animation_data.action = prev_action
    bpy.context.scene.frame_start = 0
    bpy.context.scene.frame_end = prev_end

    render_previews(arm, bodies, hairs, facials, accs, details)

    fp_arm = build_fp_arms_asset(landmarks["pelvis_z"])
    render_fp_preview(fp_arm)
    print("[CharBuild] Completed CHAR_Survivor_Master & CHAR_Survivor_FPArms + preview renders.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
