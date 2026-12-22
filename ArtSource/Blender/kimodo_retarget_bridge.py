#!/usr/bin/env python3
"""Kimodo-SOMA-RP -> EmberIsle CHAR_Survivor_Master.blend Retarget Bridge (Blender 5.3).

Accepts either:
  - Kimodo 30-joint SOMA skeleton FBX/BVH exports (Kimodo Blender Bridge / NVIDIA Kimodo Space)
  - Mixamo Humanoid FBX exports (e.g., from ComfyUI-Kimodo-Bridge)

Uses Rest-Pose Compensated World-Delta Quaternion Retargeting (hierarchical parent->child):
    R_tgt_world(f) = (R_src_pose_world(f) @ R_src_rest_world^-1) @ R_tgt_rest_world
so MPFB2 normalized Bone Rolls never suffer 90-180 deg axis twists during retargeting.

Forces animate_in_place (zeroes horizontal root drift, preserves vertical pelvis bob),
strictly preserves all 14 HairSpringBone bones, 30 finger bones, and 3 grip/palm sockets,
saves the Action onto CHAR_Survivor_Master.blend, and can export standalone In-Place clips
to Assets/_Project/Art/Animations/Kimodo/ via --export-kimodo-dir.

Usage (batch retarget external Kimodo clips):
  blender.exe --background --python kimodo_retarget_bridge.py -- \
    --batch-dir path/to/kimodo_exports --in-place \
    --export-kimodo-dir E:/GameNew/EmberIsle_Unity/Assets/_Project/Art/Animations/Kimodo \
    --export-unity

Usage (re-export the 11 locomotion clips already baked in CHAR_Survivor_Master.blend):
  blender.exe --background --python kimodo_retarget_bridge.py -- \
    --export-existing-locomotion \
    --export-kimodo-dir E:/GameNew/EmberIsle_Unity/Assets/_Project/Art/Animations/Kimodo
"""

from __future__ import annotations

import argparse
import os
import sys
import bpy
from mathutils import Quaternion, Vector

MASTER_BLEND = r"E:\GameNew\ArtSource\Blender\CHAR_Survivor_Master.blend"
MASTER_FBX = r"E:\GameNew\EmberIsle_Unity\Assets\_Project\Art\Meshes\Character\CHAR_Survivor_Master.fbx"
DEFAULT_KIMODO_DIR = r"E:\GameNew\EmberIsle_Unity\Assets\_Project\Art\Animations\Kimodo"

LOCOMOTION_CLIPS: tuple[str, ...] = (
    "Anim_Idle",
    "Anim_Walk",
    "Anim_Sprint",
    "Anim_WalkBack",
    "Anim_StrafeLeft",
    "Anim_StrafeRight",
    "Anim_Jump",
    "Anim_Fall",
    "Anim_Land",
    "Anim_CrouchIdle",
    "Anim_CrouchWalk",
)

STANDARD_SURVIVAL_CLIPS: tuple[str, ...] = LOCOMOTION_CLIPS + (
    "Anim_SitIdle",
    "Anim_GatherPickup",
    "Anim_AttackSwing",
    "Anim_AttackMelee",
    "Anim_ChopTree",
    "Anim_MineOre",
    "Anim_BowDraw",
    "Anim_FishCast",
    "Anim_FishWait",
    "Anim_FishReel",
)

# Hierarchical parent-to-child order so parent rotations update before child conversion
HIERARCHY_ORDER: tuple[str, ...] = (
    "Hips",
    "Spine",
    "Chest",
    "UpperChest",
    "Neck",
    "Head",
    "LeftShoulder",
    "LeftUpperArm",
    "LeftLowerArm",
    "LeftHand",
    "RightShoulder",
    "RightUpperArm",
    "RightLowerArm",
    "RightHand",
    "LeftUpperLeg",
    "LeftLowerLeg",
    "LeftFoot",
    "LeftToes",
    "RightUpperLeg",
    "RightLowerLeg",
    "RightFoot",
    "RightToes",
)

# Maps EmberIsle Humanoid bone -> candidate source names (Kimodo SOMA 30-joint + Mixamo + generic)
BONE_MAP: dict[str, tuple[str, ...]] = {
    "Hips": ("Hips", "Pelvis", "hips", "pelvis", "mixamorig:Hips", "root_pelvis", "pelvis_root"),
    "Spine": ("Spine", "Spine1", "spine", "spine1", "mixamorig:Spine"),
    "Chest": ("Chest", "Spine2", "spine2", "chest", "mixamorig:Spine1"),
    "UpperChest": ("UpperChest", "Spine3", "spine3", "upper_chest", "mixamorig:Spine2"),
    "Neck": ("Neck", "neck", "mixamorig:Neck"),
    "Head": ("Head", "head", "mixamorig:Head"),
    "LeftShoulder": ("LeftShoulder", "L_Clavicle", "left_shoulder", "LeftClavicle", "mixamorig:LeftShoulder"),
    "LeftUpperArm": ("LeftUpperArm", "L_UpperArm", "LeftArm", "left_upper_arm", "left_arm", "mixamorig:LeftArm"),
    "LeftLowerArm": ("LeftLowerArm", "L_Forearm", "LeftForeArm", "left_lower_arm", "left_forearm", "mixamorig:LeftForeArm"),
    "LeftHand": ("LeftHand", "L_Hand", "left_hand", "mixamorig:LeftHand"),
    "RightShoulder": ("RightShoulder", "R_Clavicle", "right_shoulder", "RightClavicle", "mixamorig:RightShoulder"),
    "RightUpperArm": ("RightUpperArm", "R_UpperArm", "RightArm", "right_upper_arm", "right_arm", "mixamorig:RightArm"),
    "RightLowerArm": ("RightLowerArm", "R_Forearm", "RightForeArm", "right_lower_arm", "right_forearm", "mixamorig:RightForeArm"),
    "RightHand": ("RightHand", "R_Hand", "right_hand", "mixamorig:RightHand"),
    "LeftUpperLeg": ("LeftUpperLeg", "L_Thigh", "LeftUpLeg", "left_thigh", "left_upper_leg", "mixamorig:LeftUpLeg"),
    "LeftLowerLeg": ("LeftLowerLeg", "L_Calf", "LeftLeg", "left_shin", "left_calf", "left_lower_leg", "mixamorig:LeftLeg"),
    "LeftFoot": ("LeftFoot", "L_Foot", "left_foot", "mixamorig:LeftFoot"),
    "LeftToes": ("LeftToes", "LeftToeBase", "L_Toe", "LeftToe", "left_toe", "left_toes", "mixamorig:LeftToeBase"),
    "RightUpperLeg": ("RightUpperLeg", "R_Thigh", "RightUpLeg", "right_thigh", "right_upper_leg", "mixamorig:RightUpLeg"),
    "RightLowerLeg": ("RightLowerLeg", "R_Calf", "RightLeg", "right_shin", "right_calf", "right_lower_leg", "mixamorig:RightLeg"),
    "RightFoot": ("RightFoot", "R_Foot", "right_foot", "mixamorig:RightFoot"),
    "RightToes": ("RightToes", "RightToeBase", "R_Toe", "RightToe", "right_toe", "right_toes", "mixamorig:RightToeBase"),
}


def parse_args() -> argparse.Namespace:
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    else:
        argv = []
    parser = argparse.ArgumentParser(
        description="Rest-Pose Delta Quaternion Retargeter for Kimodo-SOMA-RP -> CHAR_Survivor_Master.blend"
    )
    parser.add_argument("--input", default="", help="Single source .fbx or .bvh motion file")
    parser.add_argument("--clip-name", default="", help="Target Unity clip name (e.g., Anim_Walk)")
    parser.add_argument("--batch-dir", default="", help="Folder of FBX/BVH clips matching STANDARD_SURVIVAL_CLIPS stems")
    parser.add_argument("--in-place", action="store_true", default=True, help="Lock horizontal pelvis XY drift")
    parser.add_argument("--export-kimodo-dir", default="", help="Export individual In-Place clip FBXs into this folder")
    parser.add_argument("--export-existing-locomotion", action="store_true", default=False, help="Re-export the 11 locomotion Actions already baked in master blend")
    parser.add_argument("--export-unity", action="store_true", default=False, help="Export updated CHAR_Survivor_Master.fbx")
    return parser.parse_args(argv)


def find_target_armature() -> bpy.types.Object:
    for candidate in ("SurvivorArmature", "Armature_Survivor"):
        obj = bpy.data.objects.get(candidate)
        if obj is not None and obj.type == "ARMATURE":
            return obj
    arm = next((o for o in bpy.data.objects if o.type == "ARMATURE"), None)
    if arm is None:
        raise RuntimeError("No target armature found in CHAR_Survivor_Master.blend")
    return arm


def import_source_armature(path: str) -> bpy.types.Object:
    before = set(bpy.data.objects)
    ext = os.path.splitext(path)[1].lower()
    if ext == ".bvh":
        bpy.ops.import_anim.bvh(filepath=path)
    elif ext == ".fbx":
        bpy.ops.import_scene.fbx(filepath=path)
    else:
        raise RuntimeError(f"Unsupported motion format: {ext} ({path})")
    added = [o for o in bpy.data.objects if o not in before and o.type == "ARMATURE"]
    if not added:
        raise RuntimeError(f"No armature imported from {path}")
    return added[0]


def world_rest_quat(arm: bpy.types.Object, bone_name: str) -> Quaternion:
    return (arm.matrix_world.to_3x3() @ arm.data.bones[bone_name].matrix_local.to_3x3()).normalized().to_quaternion()


def world_pose_quat(arm: bpy.types.Object, bone_name: str) -> Quaternion:
    return (arm.matrix_world.to_3x3() @ arm.pose.bones[bone_name].matrix.to_3x3()).normalized().to_quaternion()


def retarget_single_clip(target_arm: bpy.types.Object, src_path: str, clip_name: str, in_place: bool) -> None:
    """Rest-Pose Compensated World-Delta Quaternion Retargeting (zero axis twist across mismatched rigs)."""
    src_arm = import_source_armature(src_path)
    src_action = src_arm.animation_data.action if src_arm.animation_data else None
    frame_start, frame_end = (0, 30)
    if src_action is not None:
        frame_start = int(round(src_action.frame_range[0]))
        frame_end = int(round(src_action.frame_range[1]))

    bpy.context.view_layer.update()

    # Resolve bone mapping in strict parent->child hierarchy order
    mapping: list[tuple[str, str]] = []
    src_rest: dict[str, Quaternion] = {}
    tgt_rest: dict[str, Quaternion] = {}
    for tgt_name in HIERARCHY_ORDER:
        if tgt_name not in target_arm.data.bones or tgt_name not in target_arm.pose.bones:
            continue
        candidates = BONE_MAP.get(tgt_name, ())
        src_name = next((c for c in candidates if c in src_arm.data.bones and c in src_arm.pose.bones), None)
        if src_name is None:
            continue
        mapping.append((tgt_name, src_name))
        src_rest[src_name] = world_rest_quat(src_arm, src_name)
        tgt_rest[tgt_name] = world_rest_quat(target_arm, tgt_name)

    print(
        f"[KimodoBridge] Rest-Pose Delta mapped {len(mapping)}/{len(HIERARCHY_ORDER)} bones "
        f"for '{clip_name}' ({frame_start}..{frame_end})."
    )

    if target_arm.animation_data is None:
        target_arm.animation_data_create()
    old_act = bpy.data.actions.get(clip_name)
    if old_act is not None:
        bpy.data.actions.remove(old_act)
    new_act = bpy.data.actions.new(name=clip_name)
    new_act.use_fake_user = True
    target_arm.animation_data.action = new_act

    for pb in target_arm.pose.bones:
        pb.rotation_mode = "QUATERNION"

    src_hips_name = next((s for t, s in mapping if t == "Hips"), None)
    tgt_hips_rest_z = (target_arm.matrix_world @ target_arm.data.bones["Hips"].head_local).z
    src_hips_rest_z = (src_arm.matrix_world @ src_arm.data.bones[src_hips_name].head_local).z if src_hips_name else tgt_hips_rest_z
    height_scale = tgt_hips_rest_z / max(0.25, src_hips_rest_z)

    bpy.context.scene.frame_set(frame_start)
    bpy.context.view_layer.update()
    src_hips_start = (src_arm.matrix_world @ src_arm.pose.bones[src_hips_name].matrix).translation.copy() if src_hips_name else Vector((0, 0, 0))
    tgt_hips_rest_inv = target_arm.data.bones["Hips"].matrix_local.to_3x3().inverted()
    tgt_world_inv3 = target_arm.matrix_world.to_3x3().inverted()

    for f in range(frame_start, frame_end + 1):
        bpy.context.scene.frame_set(f)
        bpy.context.view_layer.update()
        out_frame = f - frame_start

        # Clear pose to rest before hierarchical solve (preserves untouched fingers, hair & sockets!)
        for pb in target_arm.pose.bones:
            pb.location = (0.0, 0.0, 0.0)
            pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        bpy.context.view_layer.update()

        if src_hips_name:
            cur_hips = (src_arm.matrix_world @ src_arm.pose.bones[src_hips_name].matrix).translation
            dz = (cur_hips.z - src_hips_start.z) * height_scale
            if in_place:
                world_delta = Vector((0.0, 0.0, dz))
            else:
                world_delta = Vector(((cur_hips.x - src_hips_start.x) * height_scale, (cur_hips.y - src_hips_start.y) * height_scale, dz))
            hips_pb = target_arm.pose.bones["Hips"]
            hips_pb.location = tgt_hips_rest_inv @ (tgt_world_inv3 @ world_delta)
            hips_pb.keyframe_insert("location", frame=out_frame)

        for tgt_name, src_name in mapping:
            s_cur_q = world_pose_quat(src_arm, src_name)
            delta_w = s_cur_q @ src_rest[src_name].inverted()
            desired_w_q = (delta_w @ tgt_rest[tgt_name]).normalized()

            tgt_pb = target_arm.pose.bones[tgt_name]
            desired_arm_rot = (tgt_world_inv3 @ desired_w_q.to_matrix()).normalized()
            new_m = desired_arm_rot.to_4x4()
            new_m.translation = tgt_pb.matrix.translation.copy()
            tgt_pb.matrix = new_m
            bpy.context.view_layer.update()
            tgt_pb.keyframe_insert("rotation_quaternion", frame=out_frame)

    bpy.data.objects.remove(src_arm, do_unlink=True)
    print(f"[KimodoBridge] Baked Rest-Pose Delta Action '{clip_name}'.")


def export_standalone_clips(target_arm: bpy.types.Object, clip_names: list[str], out_dir: str) -> None:
    os.makedirs(out_dir, exist_ok=True)
    if target_arm.animation_data is None:
        target_arm.animation_data_create()
    prev_action = target_arm.animation_data.action
    prev_start = bpy.context.scene.frame_start
    prev_end = bpy.context.scene.frame_end

    exported = 0
    for clip_name in clip_names:
        act = bpy.data.actions.get(clip_name)
        if act is None:
            print(f"[KimodoBridge] Skipping missing Action '{clip_name}'.")
            continue
        target_arm.animation_data.action = act
        bpy.context.scene.frame_start = int(round(act.frame_range[0]))
        bpy.context.scene.frame_end = int(round(act.frame_range[1]))
        bpy.ops.object.select_all(action="DESELECT")
        target_arm.select_set(True)
        bpy.context.view_layer.objects.active = target_arm
        out_fbx = os.path.join(out_dir, f"{clip_name}.fbx")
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
        print(f"[KimodoBridge] Exported standalone clip -> {out_fbx}")
        exported += 1

    target_arm.animation_data.action = prev_action
    bpy.context.scene.frame_start = prev_start
    bpy.context.scene.frame_end = prev_end
    print(f"[KimodoBridge] Exported {exported} standalone In-Place clip(s) to {out_dir}")


def main() -> int:
    args = parse_args()
    if not os.path.exists(MASTER_BLEND):
        raise FileNotFoundError(f"Missing {MASTER_BLEND}")

    bpy.ops.wm.open_mainfile(filepath=MASTER_BLEND)
    target_arm = find_target_armature()
    print(f"[KimodoBridge] Target armature: '{target_arm.name}' ({len(target_arm.data.bones)} bones)")

    baked_names: list[str] = []
    if args.export_existing_locomotion:
        out_dir = args.export_kimodo_dir or DEFAULT_KIMODO_DIR
        export_standalone_clips(target_arm, list(LOCOMOTION_CLIPS), out_dir)
        return 0

    jobs: list[tuple[str, str]] = []
    if args.batch_dir:
        if not os.path.isdir(args.batch_dir):
            raise FileNotFoundError(f"Missing batch dir: {args.batch_dir}")
        for fname in sorted(os.listdir(args.batch_dir)):
            stem, ext = os.path.splitext(fname)
            if ext.lower() not in (".fbx", ".bvh"):
                continue
            if stem in STANDARD_SURVIVAL_CLIPS:
                jobs.append((os.path.join(args.batch_dir, fname), stem))
        if not jobs:
            raise RuntimeError(f"No matching clips from STANDARD_SURVIVAL_CLIPS found in {args.batch_dir}")
    elif args.input and args.clip_name:
        if not os.path.exists(args.input):
            raise FileNotFoundError(f"Missing input motion: {args.input}")
        jobs.append((args.input, args.clip_name))
    else:
        raise ValueError("Provide --export-existing-locomotion, --batch-dir <folder>, OR both --input <file> and --clip-name <name>.")

    for src_path, clip_name in jobs:
        retarget_single_clip(target_arm, src_path, clip_name, args.in_place)
        baked_names.append(clip_name)

    bpy.ops.wm.save_as_mainfile(filepath=MASTER_BLEND)
    print(f"[KimodoBridge] Saved {len(baked_names)} baked Action(s) to {MASTER_BLEND}")

    if args.export_kimodo_dir:
        export_standalone_clips(target_arm, baked_names, args.export_kimodo_dir)

    if args.export_unity:
        bpy.ops.object.select_all(action="DESELECT")
        target_arm.select_set(True)
        for child in target_arm.children:
            child.select_set(True)
        bpy.context.view_layer.objects.active = target_arm
        bpy.ops.export_scene.fbx(
            filepath=MASTER_FBX,
            use_selection=True,
            object_types={"ARMATURE", "MESH"},
            apply_scale_options="FBX_SCALE_UNITS",
            axis_forward="-Z",
            axis_up="Y",
            bake_space_transform=False,
            primary_bone_axis="Y",
            secondary_bone_axis="X",
            add_leaf_bones=False,
            mesh_smooth_type="FACE",
            bake_anim=True,
            bake_anim_use_all_actions=True,
            bake_anim_use_nla_strips=False,
        )
        print(f"[KimodoBridge] Exported Y-up FBX to {MASTER_FBX}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
