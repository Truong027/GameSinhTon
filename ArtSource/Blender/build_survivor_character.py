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
    r"C:\Users\ongth\.gemini\antigravity\brain\af2dbdbd-4806-455a-8ed4-5edebb56fb04\scratch\blender_previews",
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
    bm.to_mesh(obj.data)
    bm.free()

    set_active(obj)
    mod = obj.modifiers.new("Solidify", "SOLIDIFY")
    mod.thickness = solidify_thickness
    mod.offset = 1.0
    mod.use_rim = True
    bpy.ops.object.modifier_apply(modifier=mod.name)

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
    """Create natural sculpted eyebrows anchored on brow ridge using Mat_PBR_HairMat."""
    mesh = bpy.data.meshes.new("Eyebrows_Tmp")
    obj = bpy.data.objects.new("Eyebrows_Tmp", mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mats["hair"])
    bm = bmesh.new()
    for sign, eye in ((1.0, eye_l), (-1.0, eye_r)):
        pts = [
            eye + Vector((-sign * 0.014, -0.028, 0.019)),
            eye + Vector((0.0, -0.027, 0.023)),
            eye + Vector((sign * 0.018, -0.018, 0.020)),
        ]
        proj = []
        for p in pts:
            ok, loc, nrm, _ = ref_body.closest_point_on_mesh(p)
            proj.append(loc + nrm.normalized() * 0.0036 if ok else p)
        add_strand_curve_to_bmesh(bm, proj, [0.0046, 0.0052, 0.0026], 0, 0.48)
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
            is_vneck = (c.y < -0.04 and abs(c.x) < 0.068 and c.z > collar_z - 0.14)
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


def build_body_preset(
    preset_idx: int,
    macro_overrides: dict,
    ref_rigged_body: bpy.types.Object | None,
    arm: bpy.types.Object | None,
    mats: dict[str, bpy.types.Material],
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

    if ref_rigged_body is not None:
        valid_bones = set(BONE_RENAME.values())
        copy_weights_by_vertex_index(ref_rigged_body, human, valid_bones)
        for mod in list(human.modifiers):
            if mod.type == "ARMATURE":
                human.modifiers.remove(mod)

    untrimmed_copy = None
    if preset_idx == 0:
        untrimmed_copy = human.copy()
        untrimmed_copy.data = human.data.copy()
        untrimmed_copy.name = "_RefUntrimmedBody0"
        bpy.context.collection.objects.link(untrimmed_copy)

    pelvis_z = arm.data.bones["Hips"].head_local.z
    neck_z = arm.data.bones["Neck"].head_local.z
    head_z = arm.data.bones["Head"].head_local.z
    elbow_x = abs(arm.data.bones["LeftLowerArm"].head_local.x)
    sleeve_cut_x = elbow_x + 0.015

    landmarks = {
        "pelvis_z": pelvis_z,
        "neck_z": neck_z,
        "head_z": head_z,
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

    human.data.calc_loop_triangles()
    tri_count = len(human.data.loop_triangles)
    if tri_count > 19500:
        ratio = 18500.0 / tri_count
        set_active(human)
        dec = human.modifiers.new("DecimateBudget", "DECIMATE")
        dec.ratio = ratio
        bpy.ops.object.modifier_apply(modifier=dec.name)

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


def build_hair_variants(ref_body: bpy.types.Object, arm: bpy.types.Object, head_z: float, mats: dict[str, bpy.types.Material]) -> list[bpy.types.Object]:
    scalp_verts = vg_indices(ref_body, "scalp")
    scalp_pts = [ref_body.data.vertices[i].co for i in scalp_verts] if scalp_verts else [Vector((0, 0, head_z + 0.09))]
    sc = sum(scalp_pts, Vector((0, 0, 0))) / len(scalp_pts)
    top_z = max(p.z for p in scalp_pts)
    back_y = max(p.y for p in scalp_pts)
    front_y = min(p.y for p in scalp_pts)

    hair_objs = []
    for style in range(8):
        if style == 6:
            mesh = bpy.data.meshes.new(f"Mesh_Hair_{style}")
            hobj = bpy.data.objects.new(f"Hair_{style}", mesh)
            bpy.context.collection.objects.link(hobj)
            hobj.data.materials.append(mats["hair"])
            bm = bmesh.new()
        else:
            hobj = extract_region_shell(
                ref_body,
                f"Hair_{style}",
                mats["hair"],
                lambda f: any(v.index in scalp_verts for v in f.verts) if scalp_verts else f.calc_center_median().z > head_z + 0.04,
                solidify_thickness=0.0032 if style in (3, 4) else 0.006,
                fold_fn=lambda co, st=style: (0.0005 if st == 4 else 0.001) + (0.003 if st == 2 else 0.0),
                uv_scale=1.6,
                smooth_borders=10,
            )
            bm = bmesh.new()
            bm.from_mesh(hobj.data)

        if len(hobj.data.materials) < 2:
            hobj.data.materials.append(mats["leather"])

        if style in (0, 2, 7):  # Short crop / Tousled / Swept fringe
            locks = 18 if style != 2 else 24
            for k in range(locks):
                frac = (k / max(1, locks - 1)) * 2.0 - 1.0
                yaw = frac * 1.45
                rx = math.sin(yaw) * 0.076
                ry = -math.cos(yaw) * 0.078 + sc.y
                p0 = Vector((rx * 0.4, sc.y + 0.01, top_z - 0.006))
                p1 = Vector((rx * 0.96, ry - 0.022, top_z - 0.028))
                drop = 0.052 if style == 0 else (0.082 if style == 2 else (0.095 if k < 7 else 0.058))
                p2 = Vector((rx * 1.12, ry - 0.030, top_z - 0.028 - drop))
                add_strand_curve_to_bmesh(bm, [p0, p1, p2], [0.025, 0.023, 0.007], 0, 0.40)
        elif style == 1:  # Tied Bun
            for k in range(12):
                ang = k * (math.tau / 12.0)
                bx = math.cos(ang) * 0.030
                bz = math.sin(ang) * 0.030 + sc.z + 0.02
                add_strand_curve_to_bmesh(
                    bm,
                    [Vector((bx * 0.4, back_y - 0.01, bz)), Vector((bx, back_y + 0.036, bz)), Vector((bx * 0.2, back_y + 0.056, bz))],
                    [0.022, 0.024, 0.011], 0, 0.62,
                )
            add_strand_curve_to_bmesh(bm, [Vector((-0.028, back_y + 0.008, sc.z + 0.02)), Vector((0.0, back_y + 0.016, sc.z + 0.045)), Vector((0.028, back_y + 0.008, sc.z + 0.02))], [0.008, 0.008, 0.008], 1, 0.9)
        elif style == 4:  # Long Flowing sitting flush on skull & draped cleanly behind shoulders
            for k in range(24):
                frac = (k / 23.0) * 2.0 - 1.0
                yaw = frac * 2.55
                sx = math.sin(yaw) * 0.078
                sy = math.cos(yaw) * 0.084 + sc.y
                side_push = (0.022 if frac >= 0 else -0.022) if sy < sc.y else 0.0
                raw_p0 = Vector((sx * 0.24, sc.y - 0.022, top_z - 0.016))
                raw_p1 = Vector((sx + side_push * 0.50, sy, head_z + 0.020))
                ok0, loc0, nrm0, _ = ref_body.closest_point_on_mesh(raw_p0)
                ok1, loc1, nrm1, _ = ref_body.closest_point_on_mesh(raw_p1)
                p0 = (loc0 + nrm0.normalized() * 0.002) if ok0 else raw_p0
                p1 = (loc1 + nrm1.normalized() * 0.006) if ok1 else raw_p1
                p2 = Vector((p1.x * 1.09, max(p1.y, sc.y + 0.012), head_z - 0.14))
                p3 = Vector((p1.x * 1.05, max(p1.y, sc.y + 0.018), head_z - 0.27))
                add_strand_curve_to_bmesh(bm, [p0, p1, p2, p3], [0.015, 0.019, 0.016, 0.006], 0, 0.34)
            # Soft side-swept forehead fringe strands framing the temples
            for fk in range(6):
                ffrac = (fk / 5.0) * 2.0 - 1.0
                side_s = 1.0 if ffrac >= 0 else -1.0
                f_p0 = Vector((ffrac * 0.018, sc.y - 0.048, top_z - 0.020))
                f_p1 = Vector((side_s * 0.052 + ffrac * 0.022, front_y + 0.016, head_z + 0.052))
                f_p2 = Vector((side_s * 0.075, front_y + 0.036, head_z + 0.008))
                add_strand_curve_to_bmesh(bm, [f_p0, f_p1, f_p2], [0.012, 0.012, 0.005], 0, 0.42)
        elif style == 5:  # High Ponytail
            tail_root = Vector((0.0, back_y + 0.012, top_z - 0.045))
            add_strand_curve_to_bmesh(bm, [Vector((-0.022, back_y + 0.005, top_z - 0.045)), Vector((0.0, back_y + 0.025, top_z - 0.035)), Vector((0.022, back_y + 0.005, top_z - 0.045))], [0.008, 0.008, 0.008], 1, 0.9)
            for k in range(10):
                ox = (k - 4.5) * 0.008
                add_strand_curve_to_bmesh(
                    bm,
                    [tail_root + Vector((ox * 0.4, 0.0, 0.0)), tail_root + Vector((ox, 0.048, -0.05)), tail_root + Vector((ox * 1.2, 0.038, -0.18))],
                    [0.018, 0.022, 0.007], 0, 0.48,
                )
        elif style == 6:  # Mohawk Ridge
            for k in range(12):
                t = k / 11.0
                y = front_y + 0.02 + t * ((back_y - front_y) - 0.02)
                z = top_z - 0.025 * (t - 0.4) ** 2
                add_strand_curve_to_bmesh(
                    bm,
                    [Vector((0.0, y, z - 0.015)), Vector((0.0, y + 0.008, z + 0.035)), Vector((0.0, y + 0.018, z + 0.072))],
                    [0.020, 0.016, 0.005], 0, 0.55,
                )

        bm.normal_update()
        bm.to_mesh(hobj.data)
        bm.free()
        if not hobj.data.uv_layers:
            hobj.data.uv_layers.new(name="UVMap")
        if style == 6:
            smart_uv_unwrap(hobj)
        for p in hobj.data.polygons:
            p.use_smooth = True
        add_single_bone_weight(hobj, "Head", 1.0)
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
    add_strand_curve_to_bmesh(bm, [Vector((-0.024, front_y, neck_z - 0.028)), Vector((-0.030, front_y - 0.016, neck_z - 0.10)), Vector((-0.034, front_y - 0.012, neck_z - 0.20))], [0.024, 0.028, 0.018], 0, 0.28)
    bm.normal_update()
    bm.to_mesh(a3.data)
    bm.free()
    smart_uv_unwrap(a3)
    transfer_weights_nearest(ref_body, a3)
    a3.modifiers.new("Armature", "ARMATURE").object = arm
    a3.parent = arm
    accessories.append(a3)

    return facial, accessories


def add_grip_socket_bone(arm: bpy.types.Object) -> None:
    set_active(arm)
    bpy.ops.object.mode_set(mode="EDIT")
    rhand = arm.data.edit_bones["RightHand"]
    rmid = arm.data.edit_bones.get("RightMiddleProximal")
    ridx = arm.data.edit_bones.get("RightIndexProximal")
    rpky = arm.data.edit_bones.get("RightLittleProximal")
    palm_center = (rhand.head + rmid.head) * 0.52 if rmid else rhand.tail
    palm_center.z -= 0.014
    sock = arm.data.edit_bones.new("RightHand_GripSocket")
    sock.parent = rhand
    sock.head = palm_center
    if ridx and rpky:
        sock.tail = palm_center + (ridx.head - rpky.head).normalized() * 0.08
    else:
        sock.tail = palm_center + Vector((0.0, -0.08, 0.02))
    if rmid:
        sock.align_roll((rmid.head - rhand.head).normalized())
    bpy.ops.object.mode_set(mode="OBJECT")


def aim_bone_world_y(arm: bpy.types.Object, pb_name: str, target_dir: Vector, twist_rad: float = 0.0) -> None:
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
    bpy.context.view_layer.update()


def curl_fingers(arm: bpy.types.Object, side: str, curl_rad: float, thumb_rad: float) -> None:
    """Curl fingers inward toward the palm along the hand's true inward palm normal."""
    hand_pb = arm.pose.bones[f"{side}Hand"]
    # For MPFB2 game_engine: RightHand +Z points inward toward palm; LeftHand -Z points inward toward palm
    palm_in = (hand_pb.matrix.col[2].to_3d()).normalized() if side == "Right" else -(hand_pb.matrix.col[2].to_3d()).normalized()
    hand_fwd = (hand_pb.matrix.col[1].to_3d()).normalized()
    for finger in ("Index", "Middle", "Ring", "Little"):
        for seg, frac in (("Proximal", 0.50), ("Intermediate", 0.95), ("Distal", 1.35)):
            name = f"{side}{finger}{seg}"
            if name not in arm.pose.bones:
                continue
            target = (hand_fwd * math.cos(curl_rad * frac) + palm_in * math.sin(curl_rad * frac)).normalized()
            aim_bone_world_y(arm, name, target)
    thumb_across = (hand_fwd * 0.25 + palm_in * 0.85 + Vector((0.0, 0.0, -0.35))).normalized()
    for seg, frac in (("Proximal", 0.35), ("Intermediate", 0.78), ("Distal", 1.10)):
        name = f"{side}Thumb{seg}"
        if name not in arm.pose.bones:
            continue
        target = (hand_fwd * math.cos(thumb_rad * frac) + thumb_across * math.sin(thumb_rad * frac)).normalized()
        aim_bone_world_y(arm, name, target)


def create_3p_animations(arm: bpy.types.Object) -> None:
    bpy.context.scene.render.fps = 24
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

    def pose_arms_down(l_fwd: float, r_fwd: float, elbow_bend: float):
        # Upper arms hang naturally down along sides with slight outward clearance from hips/pouches
        aim_bone_world_y(arm, "LeftUpperArm", Vector((0.20, -0.04 - l_fwd, -0.96)))
        aim_bone_world_y(arm, "RightUpperArm", Vector((-0.20, -0.04 - r_fwd, -0.96)))
        # Forearms point down + slightly forward (-Y)
        aim_bone_world_y(arm, "LeftLowerArm", Vector((0.10, -0.18 - elbow_bend - l_fwd * 0.7, -0.95)))
        aim_bone_world_y(arm, "RightLowerArm", Vector((-0.10, -0.18 - elbow_bend - r_fwd * 0.7, -0.95)))
        # Hands aligned smoothly with forearms, palms inward toward thighs
        aim_bone_world_y(arm, "LeftHand", Vector((-0.02, -0.22 - l_fwd * 0.5, -0.97)))
        aim_bone_world_y(arm, "RightHand", Vector((0.02, -0.22 - r_fwd * 0.5, -0.97)))
        curl_fingers(arm, "Left", 0.45, 0.30)
        curl_fingers(arm, "Right", 0.45, 0.30)

    # 1. Anim_Idle (0..48)
    act_idle = bpy.data.actions.new("Anim_Idle")
    act_idle.use_fake_user = True
    arm.animation_data_create()
    arm.animation_data.action = act_idle
    for f in (0, 24, 48):
        clear_pose()
        breath = 0.025 if f == 24 else 0.0
        arm.pose.bones["Chest"].rotation_quaternion = Quaternion((1, 0, 0), -breath)
        arm.pose.bones["Hips"].location = (0.0, 0.0, -0.010 if f == 24 else 0.0)
        bpy.context.view_layer.update()
        pose_arms_down(0.0, 0.0, 0.04 + breath * 0.3)
        key_all(f)

    # 2. Anim_Walk (0..24)
    act_walk = bpy.data.actions.new("Anim_Walk")
    act_walk.use_fake_user = True
    arm.animation_data.action = act_walk
    for f, phase in ((0, 0.0), (6, 0.25), (12, 0.5), (18, 0.75), (24, 1.0)):
        clear_pose()
        s = math.sin(phase * math.tau)
        c = math.cos(phase * math.tau)
        arm.pose.bones["Hips"].location = (0.0, 0.0, -0.025 * abs(c))
        arm.pose.bones["Hips"].rotation_quaternion = Quaternion((0, 0, 1), s * 0.06)
        arm.pose.bones["Spine"].rotation_quaternion = Quaternion((0, 0, 1), -s * 0.04)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "LeftUpperLeg", Vector((0.06, -s * 0.42, -0.92)))
        aim_bone_world_y(arm, "RightUpperLeg", Vector((-0.06, s * 0.42, -0.92)))
        aim_bone_world_y(arm, "LeftLowerLeg", Vector((0.04, max(0.06, -c * 0.45) - s * 0.2, -0.92)))
        aim_bone_world_y(arm, "RightLowerLeg", Vector((-0.04, max(0.06, c * 0.45) + s * 0.2, -0.92)))
        pose_arms_down(-s * 0.32, s * 0.32, 0.14)
        key_all(f)

    # 3. Anim_Sprint (0..18)
    act_sprint = bpy.data.actions.new("Anim_Sprint")
    act_sprint.use_fake_user = True
    arm.animation_data.action = act_sprint
    for f, phase in ((0, 0.0), (5, 0.25), (9, 0.5), (14, 0.75), (18, 1.0)):
        clear_pose()
        s = math.sin(phase * math.tau)
        c = math.cos(phase * math.tau)
        arm.pose.bones["Hips"].location = (0.0, 0.0, -0.045 * abs(c))
        arm.pose.bones["Spine"].rotation_quaternion = Quaternion((1, 0, 0), 0.16)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "LeftUpperLeg", Vector((0.06, -s * 0.65, -0.78)))
        aim_bone_world_y(arm, "RightUpperLeg", Vector((-0.06, s * 0.65, -0.78)))
        aim_bone_world_y(arm, "LeftLowerLeg", Vector((0.04, max(0.15, -c * 0.75), -0.70)))
        aim_bone_world_y(arm, "RightLowerLeg", Vector((-0.04, max(0.15, c * 0.75), -0.70)))
        pose_arms_down(-s * 0.55, s * 0.55, 0.55)
        key_all(f)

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
    bicep_min_x = abs(arm.data.bones["LeftUpperArm"].head_local.x) + 0.06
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
        solidify_thickness=0.005, fold_fn=lambda co: 0.003, uv_scale=2.2, smooth_borders=14,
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
    rhand = arm.data.edit_bones["RightHand"]
    rmid = arm.data.edit_bones.get("RightMiddleProximal")
    ridx = arm.data.edit_bones.get("RightIndexProximal")
    rpky = arm.data.edit_bones.get("RightLittleProximal")
    palm_center = (rhand.head + (rmid.head if rmid else rhand.tail)) * 0.50
    # Compute exact palm-inward normal from hand -> index x hand -> pinky
    if ridx and rpky:
        v_idx = ridx.head - rhand.head
        v_pky = rpky.head - rhand.head
        palm_in_rest = v_idx.cross(v_pky).normalized()
        # Ensure it points inward (+X/+Z toward chest in rest pose)
        if palm_in_rest.x < 0:
            palm_in_rest = -palm_in_rest
        shaft_dir = (ridx.head - rpky.head).normalized()
    else:
        palm_in_rest = Vector((0.6, 0.0, 0.8)).normalized()
        shaft_dir = Vector((0.0, -0.4, 0.9)).normalized()
    sock = arm.data.edit_bones.new("ViewmodelHandSocket")
    sock.parent = rhand
    sock.head = palm_center + palm_in_rest * 0.022
    sock.tail = sock.head + shaft_dir * 0.08
    if rmid:
        sock.align_roll((rmid.head - rhand.head).normalized())
    bpy.ops.object.mode_set(mode="OBJECT")

    for mod in list(h.modifiers):
        if mod.type == "ARMATURE":
            h.modifiers.remove(mod)
    h.modifiers.new("Armature", "ARMATURE").object = arm
    h.parent = arm

    # Compute exact world-space shift so UpperChest sits right behind & below FPCam at (0,0,0) looking -Y
    chest_rest = arm.data.bones["UpperChest"].head_local.copy()
    target_chest = Vector((0.0, 0.08, -0.29))
    world_delta = target_chest - chest_rest

    bpy.context.scene.render.fps = 24
    set_active(arm)
    bpy.ops.object.mode_set(mode="POSE")
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"

    def set_fp_pose(r_el_dir, r_fa_dir, r_hd_dir, l_el_dir, l_fa_dir, l_hd_dir, f_curl, t_curl):
        for pb in arm.pose.bones:
            pb.location = (0.0, 0.0, 0.0)
            pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        bpy.context.view_layer.update()
        # Translate Hips in world space via pose matrix!
        hips_pb = arm.pose.bones["Hips"]
        hm = hips_pb.matrix.copy()
        hm.translation += world_delta
        hips_pb.matrix = hm
        bpy.context.view_layer.update()

        aim_bone_world_y(arm, "RightUpperArm", r_el_dir)
        aim_bone_world_y(arm, "RightLowerArm", r_fa_dir)
        aim_bone_world_y(arm, "RightHand", r_hd_dir)
        aim_bone_world_y(arm, "LeftUpperArm", l_el_dir)
        aim_bone_world_y(arm, "LeftLowerArm", l_fa_dir)
        aim_bone_world_y(arm, "LeftHand", l_hd_dir)
        curl_fingers(arm, "Right", f_curl, t_curl)
        curl_fingers(arm, "Left", 0.35, 0.25)

    arm.animation_data_create()

    # FP_Grip_Open (0)
    act_open = bpy.data.actions.new("FP_Grip_Open")
    act_open.use_fake_user = True
    arm.animation_data.action = act_open
    set_fp_pose(
        Vector((0.12, -0.55, -0.82)), Vector((-0.05, -0.94, 0.32)), Vector((-0.10, -0.92, 0.36)),
        Vector((-0.14, -0.50, -0.85)), Vector((0.08, -0.92, 0.28)), Vector((0.12, -0.90, 0.30)),
        0.42, 0.30,
    )
    for pb in arm.pose.bones:
        pb.keyframe_insert("location", frame=0)
        pb.keyframe_insert("rotation_quaternion", frame=0)
        pb.keyframe_insert("location", frame=24)
        pb.keyframe_insert("rotation_quaternion", frame=24)

    # FP_Grip_Tool (1) — right hand brought into lower-right foreground gripping tool upright (+Z Blender / +Y Unity)
    act_tool = bpy.data.actions.new("FP_Grip_Tool")
    act_tool.use_fake_user = True
    arm.animation_data.action = act_tool
    set_fp_pose(
        Vector((0.12, -0.68, -0.72)), Vector((-0.14, -0.88, 0.44)), Vector((-0.08, -0.86, 0.48)),
        Vector((-0.14, -0.45, -0.88)), Vector((0.10, -0.88, 0.22)), Vector((0.12, -0.85, 0.25)),
        1.48, 1.05,
    )
    for pb in arm.pose.bones:
        pb.keyframe_insert("location", frame=0)
        pb.keyframe_insert("rotation_quaternion", frame=0)
        pb.keyframe_insert("location", frame=24)
        pb.keyframe_insert("rotation_quaternion", frame=24)

    # FP_Grip_Bow (2)
    act_bow = bpy.data.actions.new("FP_Grip_Bow")
    act_bow.use_fake_user = True
    arm.animation_data.action = act_bow
    set_fp_pose(
        Vector((0.15, -0.65, -0.74)), Vector((-0.16, -0.88, 0.42)), Vector((-0.15, -0.86, 0.46)),
        Vector((-0.05, -0.86, -0.48)), Vector((0.25, -0.92, 0.32)), Vector((0.20, -0.92, 0.36)),
        0.95, 0.78,
    )
    for pb in arm.pose.bones:
        pb.keyframe_insert("location", frame=0)
        pb.keyframe_insert("rotation_quaternion", frame=0)
        pb.keyframe_insert("location", frame=24)
        pb.keyframe_insert("rotation_quaternion", frame=24)

    arm.animation_data.action = act_tool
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

    aim_cam((1.25, 2.15, 1.12), (0.0, 0.0, 0.92))
    scene.render.filepath = os.path.join(PREVIEW_DIR, "blender_char_male_back.png")
    bpy.ops.render.render(write_still=True)

    set_visibility(2, 4, 0, 3, 0)
    aim_cam((0.75, -2.40, 1.08), (0.0, 0.0, 0.92))
    scene.render.filepath = os.path.join(PREVIEW_DIR, "blender_char_female_34.png")
    bpy.ops.render.render(write_still=True)

    set_visibility(0, 2, 2, 2, 2)
    aim_cam((-0.26, -0.72, 1.62), (0.0, -0.05, 1.56))
    scene.render.filepath = os.path.join(PREVIEW_DIR, "blender_char_face_closeup.png")
    bpy.ops.render.render(write_still=True)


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

    # Temporary grip dowel inside ViewmodelHandSocket to inspect finger wrap
    bpy.context.view_layer.update()
    sock_pb = arm.pose.bones.get("ViewmodelHandSocket")
    if sock_pb:
        bpy.ops.mesh.primitive_cylinder_add(radius=0.017, depth=0.42, location=(0, 0, 0))
        dowel = bpy.context.active_object
        # Orient cylinder Z along ViewmodelHandSocket Y (shaft axis)
        rot_y_to_z = Quaternion((1, 0, 0), math.radians(90.0)).to_matrix().to_4x4()
        dowel.matrix_world = arm.matrix_world @ sock_pb.matrix @ rot_y_to_z

    cam_data = bpy.data.cameras.new("FPCam")
    cam_data.lens = 20.0
    cam_data.clip_start = 0.05
    cam = bpy.data.objects.new("FPCam", cam_data)
    bpy.context.collection.objects.link(cam)
    cam.location = (0.0, 0.0, 0.0)
    # Camera local -Z points toward -Y (world forward), local +Y points +Z (world up)
    cam.rotation_euler = Vector((0.0, -1.0, 0.0)).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam

    scene.render.filepath = os.path.join(PREVIEW_DIR, "blender_fp_arms.png")
    bpy.ops.render.render(write_still=True)


def main() -> int:
    reset_scene()
    mats = build_material_palette()

    presets = [
        {"gender": 1.0, "muscle": 0.58, "weight": 0.45, "height": 0.50, "age": 0.55},
        {"gender": 1.0, "muscle": 0.94, "weight": 0.68, "height": 0.51, "age": 0.58},
        {"gender": 0.0, "muscle": 0.38, "weight": 0.36, "height": 0.62, "age": 0.45, "cupsize": 0.46},
        {"gender": 0.0, "muscle": 0.78, "weight": 0.52, "height": 0.62, "age": 0.48, "cupsize": 0.52},
    ]

    bodies: list[bpy.types.Object] = []
    untrimmed_body0 = None
    arm = None
    landmarks = {}

    for idx, macro in enumerate(presets):
        body, ref0, arm, lm = build_body_preset(idx, macro, untrimmed_body0, arm, mats)
        bodies.append(body)
        if idx == 0:
            untrimmed_body0 = ref0
            landmarks = lm

    details = build_outfit_details(untrimmed_body0, arm, landmarks["pelvis_z"], landmarks["neck_z"], mats)
    hairs = build_hair_variants(untrimmed_body0, arm, landmarks["head_z"], mats)
    facials, accs = build_facial_hair_and_accessories(untrimmed_body0, arm, landmarks, mats)

    bpy.data.objects.remove(untrimmed_body0, do_unlink=True)

    add_grip_socket_bone(arm)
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
        bake_anim_simplify_factor=0.2,
        mesh_smooth_type="FACE",
    )

    print(f"[CharBuild] Exported CHAR_Survivor_Master.fbx with {len(bodies)} bodies ({len(bodies[0].data.loop_triangles)} tris on Body_0), {len(hairs)} hairs, {len(facials)} facials, {len(accs)} accs, {len(details)} details.")
    render_previews(arm, bodies, hairs, facials, accs, details)

    fp_arm = build_fp_arms_asset(landmarks["pelvis_z"])
    render_fp_preview(fp_arm)
    print("[CharBuild] Completed CHAR_Survivor_Master & CHAR_Survivor_FPArms + preview renders.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
