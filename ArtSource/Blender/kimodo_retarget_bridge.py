#!/usr/bin/env python3
"""Kimodo-SOMA-RP -> EmberIsle CHAR_Survivor_Master.blend Retarget Bridge (Blender 5.3).

Accepts either:
  - Kimodo 30-joint SOMA skeleton FBX/BVH exports (Kimodo Blender Bridge)
  - Mixamo Humanoid FBX exports (e.g., from ComfyUI-Kimodo-Bridge)

Forces animate_in_place (zeroes horizontal root drift, preserves vertical pelvis bob),
strictly preserves all 14 HairSpringBone bones, 30 finger bones, and 3 grip/palm sockets,
saves the Action onto CHAR_Survivor_Master.blend, and exports Y-up CHAR_Survivor_Master.fbx.

Usage:
  blender.exe --background --python kimodo_retarget_bridge.py -- \
    --input path/to/kimodo_walk.fbx --clip-name Anim_Walk --in-place --export-unity
"""

from __future__ import annotations

import argparse
import os
import sys
import bpy
from mathutils import Vector

MASTER_BLEND = r"E:\GameNew\ArtSource\Blender\CHAR_Survivor_Master.blend"
MASTER_FBX = r"E:\GameNew\EmberIsle_Unity\Assets\_Project\Art\Meshes\Character\CHAR_Survivor_Master.fbx"

STANDARD_SURVIVAL_CLIPS: tuple[str, ...] = (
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

# Maps EmberIsle Humanoid bone -> candidate source names (SOMA 30-joint + Mixamo)
BONE_MAP: dict[str, tuple[str, ...]] = {
    "Hips": ("Hips", "Pelvis", "mixamorig:Hips", "root_pelvis"),
    "Spine": ("Spine", "Spine1", "mixamorig:Spine"),
    "Chest": ("Chest", "Spine2", "mixamorig:Spine1"),
    "UpperChest": ("UpperChest", "Spine3", "mixamorig:Spine2"),
    "Neck": ("Neck", "mixamorig:Neck"),
    "Head": ("Head", "mixamorig:Head"),
    "LeftShoulder": ("LeftShoulder", "L_Clavicle", "mixamorig:LeftShoulder"),
    "LeftUpperArm": ("LeftUpperArm", "L_UpperArm", "LeftArm", "mixamorig:LeftArm"),
    "LeftLowerArm": ("LeftLowerArm", "L_Forearm", "LeftForeArm", "mixamorig:LeftForeArm"),
    "LeftHand": ("LeftHand", "L_Hand", "mixamorig:LeftHand"),
    "RightShoulder": ("RightShoulder", "R_Clavicle", "mixamorig:RightShoulder"),
    "RightUpperArm": ("RightUpperArm", "R_UpperArm", "RightArm", "mixamorig:RightArm"),
    "RightLowerArm": ("RightLowerArm", "R_Forearm", "RightForeArm", "mixamorig:RightForeArm"),
    "RightHand": ("RightHand", "R_Hand", "mixamorig:RightHand"),
    "LeftUpperLeg": ("LeftUpperLeg", "L_Thigh", "LeftUpLeg", "mixamorig:LeftUpLeg"),
    "LeftLowerLeg": ("LeftLowerLeg", "L_Calf", "LeftLeg", "mixamorig:LeftLeg"),
    "LeftFoot": ("LeftFoot", "L_Foot", "mixamorig:LeftFoot"),
    "RightUpperLeg": ("RightUpperLeg", "R_Thigh", "RightUpLeg", "mixamorig:RightUpLeg"),
    "RightLowerLeg": ("RightLowerLeg", "R_Calf", "RightLeg", "mixamorig:RightLeg"),
    "RightFoot": ("RightFoot", "R_Foot", "mixamorig:RightFoot"),
}


def parse_args() -> argparse.Namespace:
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    else:
        argv = []
    parser = argparse.ArgumentParser(description="Retarget Kimodo-SOMA-RP clip(s) onto CHAR_Survivor_Master.blend")
    parser.add_argument("--input", default="", help="Single source .fbx or .bvh motion file")
    parser.add_argument("--clip-name", default="", help="Target Unity clip name (e.g., Anim_Walk)")
    parser.add_argument("--batch-dir", default="", help="Optional folder of FBX/BVH clips matching STANDARD_SURVIVAL_CLIPS stems")
    parser.add_argument("--in-place", action="store_true", default=True, help="Lock horizontal pelvis XZ drift")
    parser.add_argument("--export-unity", action="store_true", default=False, help="Export updated CHAR_Survivor_Master.fbx")
    return parser.parse_args(argv)


def import_source_armature(path: str) -> bpy.types.Object:
    before = set(bpy.data.objects)
    ext = os.path.splitext(path)[1].lower()
    if ext == ".bvh":
        bpy.ops.import_anim.bvh(filepath=path)
    else:
        bpy.ops.import_scene.fbx(filepath=path)
    added = [o for o in bpy.data.objects if o not in before and o.type == "ARMATURE"]
    if not added:
        raise RuntimeError(f"No armature imported from {path}")
    return added[0]


def retarget_single_clip(target_arm: bpy.types.Object, src_path: str, clip_name: str, in_place: bool) -> None:
    src_arm = import_source_armature(src_path)
    src_action = src_arm.animation_data.action if src_arm.animation_data else None
    frame_start, frame_end = (1, 30)
    if src_action is not None:
        frame_start = int(round(src_action.frame_range[0]))
        frame_end = int(round(src_action.frame_range[1]))

    bpy.context.scene.frame_set(frame_start)

    # Attach temporary COPY_ROTATION constraints ONLY on mapped Humanoid bones
    # (14 HairSpringBone, 30 finger bones & 3 grip/palm sockets stay completely untouched!)
    added_constraints: list[tuple[bpy.types.PoseBone, bpy.types.Constraint]] = []
    mapped = 0
    for tgt_name, candidates in BONE_MAP.items():
        tgt_pb = target_arm.pose.bones.get(tgt_name)
        if tgt_pb is None:
            continue
        src_bone_name = next((c for c in candidates if c in src_arm.pose.bones), None)
        if src_bone_name is None:
            continue
        con = tgt_pb.constraints.new("COPY_ROTATION")
        con.target = src_arm
        con.subtarget = src_bone_name
        con.target_space = "WORLD"
        con.owner_space = "WORLD"
        added_constraints.append((tgt_pb, con))
        mapped += 1

    print(f"[KimodoBridge] Mapped {mapped}/{len(BONE_MAP)} Humanoid bones for '{clip_name}' ({frame_start}..{frame_end}).")

    target_arm.animation_data_create()
    old_act = bpy.data.actions.get(clip_name)
    if old_act is not None:
        bpy.data.actions.remove(old_act)
    new_act = bpy.data.actions.new(name=clip_name)
    new_act.use_fake_user = True
    target_arm.animation_data.action = new_act

    src_hips_name = next((c for c in BONE_MAP["Hips"] if c in src_arm.pose.bones), None)
    src_hips_start = (src_arm.matrix_world @ src_arm.pose.bones[src_hips_name].matrix).translation.copy() if src_hips_name else Vector((0, 0, 0))

    # Bake every frame onto target rig with in-place XY lock (Z-up in Blender -> XZ in Unity!)
    for f in range(frame_start, frame_end + 1):
        bpy.context.scene.frame_set(f)
        if src_hips_name:
            cur_hips = (src_arm.matrix_world @ src_arm.pose.bones[src_hips_name].matrix).translation
            hips_pb = target_arm.pose.bones["Hips"]
            dz = cur_hips.z - src_hips_start.z
            if in_place:
                hips_pb.location = Vector((0.0, dz, 0.0))
            else:
                hips_pb.location = Vector((cur_hips.x - src_hips_start.x, dz, cur_hips.y - src_hips_start.y))
            hips_pb.keyframe_insert("location", frame=f - frame_start)

        for tgt_pb, _ in added_constraints:
            tgt_pb.keyframe_insert("rotation_quaternion", frame=f - frame_start)

    # Clean up temporary constraints & imported source rig
    for tgt_pb, con in added_constraints:
        tgt_pb.constraints.remove(con)
    bpy.data.objects.remove(src_arm, do_unlink=True)
    print(f"[KimodoBridge] Baked Action '{clip_name}'.")


def main() -> int:
    args = parse_args()
    if not os.path.exists(MASTER_BLEND):
        raise FileNotFoundError(f"Missing {MASTER_BLEND}")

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
        raise ValueError("Provide either --batch-dir <folder> OR both --input <file> and --clip-name <name>.")

    bpy.ops.wm.open_mainfile(filepath=MASTER_BLEND)
    target_arm = bpy.data.objects.get("Armature_Survivor") or next(
        (o for o in bpy.data.objects if o.type == "ARMATURE"), None
    )
    if target_arm is None:
        raise RuntimeError("No target armature found in CHAR_Survivor_Master.blend")

    for src_path, clip_name in jobs:
        retarget_single_clip(target_arm, src_path, clip_name, args.in_place)

    bpy.ops.wm.save_as_mainfile(filepath=MASTER_BLEND)
    print(f"[KimodoBridge] Saved {len(jobs)} baked Action(s) to {MASTER_BLEND}")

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
            bake_anim=True,
            bake_anim_use_all_actions=True,
            bake_anim_use_nla_strips=False,
            add_leaf_bones=False,
        )
        print(f"[KimodoBridge] Exported Y-up FBX to {MASTER_FBX}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
