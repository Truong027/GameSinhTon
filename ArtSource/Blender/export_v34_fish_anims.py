#!/usr/bin/env python3
"""Update & export the 3 fishing animation clips (In-Place, Humanoid, straight spine)
directly from CHAR_Survivor_Master.blend into Assets/_Project/Art/Animations/Kimodo/:
- Anim_FishCast.fbx
- Anim_FishIdleWait.fbx
- Anim_FishPullBite.fbx
"""

from __future__ import annotations

import math
import os
import bpy
from mathutils import Quaternion, Vector


BLEND_PATH = r"E:\GameNew\ArtSource\Blender\CHAR_Survivor_Master.blend"
KIMODO_OUT = r"E:\GameNew\EmberIsle_Unity\Assets\_Project\Art\Animations\Kimodo"


def aim_bone_world_y(arm, bone_name: str, target_dir: Vector, update: bool = True) -> None:
    pb = arm.pose.bones.get(bone_name)
    if pb is None:
        return
    if update:
        bpy.context.view_layer.update()
    mw = arm.matrix_world @ pb.matrix
    cur_dir = (mw.to_3x3() @ Vector((0.0, 1.0, 0.0))).normalized()
    tgt = target_dir.normalized()
    dot = max(-1.0, min(1.0, cur_dir.dot(tgt)))
    if dot > 0.9999:
        return
    rot_world = cur_dir.rotation_difference(tgt)
    mw_rot = rot_world.to_matrix().to_4x4() @ mw
    arm_inv = arm.matrix_world.inverted()
    m_pose = arm_inv @ mw_rot
    if pb.parent is not None:
        # Compute relative rotation from parent + rest local matrix
        p_rest = pb.parent.bone.matrix_local
        c_rest = pb.bone.matrix_local
        rest_local = p_rest.inverted() @ c_rest
        local_pose = pb.parent.matrix.inverted() @ m_pose
        basis = rest_local.inverted() @ local_pose
    else:
        basis = pb.bone.matrix_local.inverted() @ m_pose
    pb.rotation_mode = "QUATERNION"
    pb.rotation_quaternion = basis.to_quaternion().normalized()
    if update:
        bpy.context.view_layer.update()


def set_grip_fingers(arm, side: str) -> None:
    # Comfortable cylindrical wrap around the fishing rod grip (straight proximal-to-distal curl)
    curl_angles = {
        "Thumb": (0.28, 0.35, 0.25),
        "Index": (0.68, 0.85, 0.55),
        "Middle": (0.76, 0.92, 0.62),
        "Ring": (0.82, 0.96, 0.65),
        "Little": (0.86, 1.00, 0.68),
    }
    for finger, segs in curl_angles.items():
        for idx, ang in enumerate(segs, start=1):
            bname = f"{side}{finger}{idx}"
            pb = arm.pose.bones.get(bname)
            if pb is not None:
                pb.rotation_mode = "QUATERNION"
                axis = Vector((0.0, 0.0, 1.0)) if finger == "Thumb" else Vector((1.0, 0.0, 0.0))
                pb.rotation_quaternion = Quaternion(axis, ang * (1.0 if side == "Right" else 1.0))


def clear_pose(arm) -> None:
    for pb in arm.pose.bones:
        pb.location = (0.0, 0.0, 0.0)
        pb.rotation_mode = "QUATERNION"
        pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        pb.scale = (1.0, 1.0, 1.0)


def key_all(arm, frame: int) -> None:
    for pb in arm.pose.bones:
        pb.keyframe_insert(data_path="rotation_quaternion", frame=frame)
        if pb.name == "Hips":
            pb.keyframe_insert(data_path="location", frame=frame)


def build_action_cast(arm) -> bpy.types.Action:
    act = bpy.data.actions.get("Anim_FishCast")
    if act is not None:
        bpy.data.actions.remove(act)
    act = bpy.data.actions.new("Anim_FishCast")
    act.use_fake_user = True
    arm.animation_data.action = act
    for f in range(0, 23, 2):
        clear_pose(arm)
        t = f / 22.0
        # Pure pitch-only spine motion (zero roll/twist -> perfectly straight back!)
        if t < 0.38:
            w = t / 0.38
            ch_p = -0.14 * w
            r_up = Vector((-0.14, 0.28 * w - 0.14, -0.45 + 1.38 * w))
            r_lo = Vector((-0.06, 0.24 * w - 0.22, -0.16 + 1.12 * w))
            l_up = Vector((0.14, -0.22, -0.46 + 1.18 * w))
            l_lo = Vector((-0.10, -0.22, -0.18 + 0.96 * w))
        elif t < 0.66:
            s = (t - 0.38) / 0.28
            ch_p = -0.14 + 0.28 * s
            r_up = Vector((-0.14, 0.14 - 0.78 * s, 0.93 - 1.66 * s))
            r_lo = Vector((-0.06, 0.02 - 0.88 * s, 0.96 - 0.44 * s))
            l_up = Vector((0.14, -0.22 - 0.42 * s, 0.72 - 1.46 * s))
            l_lo = Vector((-0.10, -0.22 - 0.66 * s, 0.78 - 0.46 * s))
        else:
            r = (t - 0.66) / 0.34
            ch_p = 0.14 * (1.0 - r)
            r_up = Vector((-0.14, -0.64 * (1.0 - r) - 0.50 * r, -0.73 * (1.0 - r) - 0.80 * r))
            r_lo = Vector((-0.06, -0.86 * (1.0 - r) - 0.90 * r, 0.52 * (1.0 - r) + 0.34 * r))
            l_up = Vector((0.14, -0.64 * (1.0 - r) - 0.56 * r, -0.74 * (1.0 - r) - 0.78 * r))
            l_lo = Vector((-0.12, -0.88, 0.32))
        arm.pose.bones["Spine"].rotation_quaternion = Quaternion((1, 0, 0), ch_p * 0.45)
        arm.pose.bones["Chest"].rotation_quaternion = Quaternion((1, 0, 0), ch_p * 0.55)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightUpperArm", r_up, False)
        aim_bone_world_y(arm, "LeftUpperArm", l_up, False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightLowerArm", r_lo, False)
        aim_bone_world_y(arm, "LeftLowerArm", l_lo, False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightHand", r_lo, False)
        aim_bone_world_y(arm, "LeftHand", l_lo, False)
        bpy.context.view_layer.update()
        set_grip_fingers(arm, "Right")
        set_grip_fingers(arm, "Left")
        key_all(arm, f)
    return act


def build_action_idle_wait(arm) -> bpy.types.Action:
    act = bpy.data.actions.get("Anim_FishIdleWait")
    if act is not None:
        bpy.data.actions.remove(act)
    act = bpy.data.actions.new("Anim_FishIdleWait")
    act.use_fake_user = True
    arm.animation_data.action = act
    for f in range(0, 41, 4):
        clear_pose(arm)
        ph = (f / 40.0) * math.tau
        br = 0.5 - 0.5 * math.cos(ph)
        sw = math.sin(ph) * 0.04
        # Calm upright breathing hold (zero torso twist)
        arm.pose.bones["Spine"].rotation_quaternion = Quaternion((1, 0, 0), 0.02 + br * 0.014)
        arm.pose.bones["Chest"].rotation_quaternion = Quaternion((1, 0, 0), -br * 0.026)
        uch = arm.pose.bones.get("UpperChest")
        if uch is not None:
            uch.rotation_quaternion = Quaternion((1, 0, 0), -br * 0.018)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightUpperArm", Vector((-0.14, -0.50, -0.80 + sw)), False)
        aim_bone_world_y(arm, "LeftUpperArm", Vector((0.14, -0.56, -0.78 + sw)), False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightLowerArm", Vector((-0.05, -0.90, 0.34 + sw)), False)
        aim_bone_world_y(arm, "LeftLowerArm", Vector((-0.16, -0.88, 0.32 + sw)), False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightHand", Vector((-0.05, -0.90, 0.36 + sw)), False)
        aim_bone_world_y(arm, "LeftHand", Vector((-0.16, -0.88, 0.34 + sw)), False)
        bpy.context.view_layer.update()
        set_grip_fingers(arm, "Right")
        set_grip_fingers(arm, "Left")
        key_all(arm, f)
    return act


def build_action_pull_bite(arm) -> bpy.types.Action:
    act = bpy.data.actions.get("Anim_FishPullBite")
    if act is not None:
        bpy.data.actions.remove(act)
    act = bpy.data.actions.new("Anim_FishPullBite")
    act.use_fake_user = True
    arm.animation_data.action = act
    # Looping tense struggle (0..24): rod pulled high/back against fish tugs, pure pitch lean (straight spine)
    for f in range(0, 25, 2):
        clear_pose(arm)
        ph = (f / 24.0) * math.tau
        tug = math.sin(ph) * 0.5 + math.sin(ph * 2.0) * 0.35
        lean = -0.18 - tug * 0.05
        arm.pose.bones["Spine"].rotation_quaternion = Quaternion((1, 0, 0), lean * 0.52)
        arm.pose.bones["Chest"].rotation_quaternion = Quaternion((1, 0, 0), lean * 0.48)
        bpy.context.view_layer.update()
        r_up = Vector((-0.16, -0.34 + tug * 0.08, -0.46 + tug * 0.14))
        l_up = Vector((0.16, -0.52 + tug * 0.04, -0.74))
        r_lo = Vector((-0.05, -0.72 + tug * 0.09, 0.68 + tug * 0.10))
        l_lo = Vector((-0.14, -0.82 + math.cos(ph * 2.0) * 0.16, 0.36 + math.sin(ph * 2.0) * 0.16))
        aim_bone_world_y(arm, "RightUpperArm", r_up, False)
        aim_bone_world_y(arm, "LeftUpperArm", l_up, False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightLowerArm", r_lo, False)
        aim_bone_world_y(arm, "LeftLowerArm", l_lo, False)
        bpy.context.view_layer.update()
        aim_bone_world_y(arm, "RightHand", r_lo, False)
        aim_bone_world_y(arm, "LeftHand", l_lo, False)
        bpy.context.view_layer.update()
        set_grip_fingers(arm, "Right")
        set_grip_fingers(arm, "Left")
        key_all(arm, f)
    return act


def export_action(arm, act: bpy.types.Action, out_name: str) -> None:
    os.makedirs(KIMODO_OUT, exist_ok=True)
    arm.animation_data.action = act
    bpy.context.scene.frame_start = int(round(act.frame_range[0]))
    bpy.context.scene.frame_end = int(round(act.frame_range[1]))
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    out_fbx = os.path.join(KIMODO_OUT, f"{out_name}.fbx")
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
    print(f"[export_fish_anims] Exported {out_name}.fbx ({bpy.context.scene.frame_start}..{bpy.context.scene.frame_end}) -> {out_fbx}")


def main() -> int:
    bpy.ops.wm.open_mainfile(filepath=BLEND_PATH)
    arm = next((o for o in bpy.data.objects if o.type == "ARMATURE"), None)
    if arm is None:
        raise RuntimeError("No armature found in CHAR_Survivor_Master.blend")
    if arm.animation_data is None:
        arm.animation_data_create()

    act_cast = build_action_cast(arm)
    act_wait = build_action_idle_wait(arm)
    act_bite = build_action_pull_bite(arm)

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    export_action(arm, act_cast, "Anim_FishCast")
    export_action(arm, act_wait, "Anim_FishIdleWait")
    export_action(arm, act_bite, "Anim_FishPullBite")
    print("[export_fish_anims] DONE — 3 Humanoid fishing clips exported.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
