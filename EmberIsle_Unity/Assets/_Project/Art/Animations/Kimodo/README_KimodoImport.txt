EmberIsle — Kimodo-SOMA-RP / ComfyUI-Kimodo-Bridge Import Guide (v30)
========================================================================

Current Status (v30):
- All 11 core locomotion clips are exported into this folder as In-Place Humanoid FBXs
  (built on normalized Bone Rolls in CHAR_Survivor_Master.blend with 2-Bone Analytical Leg IK,
  co-planar knees, flat soles, and upright spine):
    Anim_Idle.fbx, Anim_Walk.fbx, Anim_Sprint.fbx, Anim_WalkBack.fbx,
    Anim_StrafeLeft.fbx, Anim_StrafeRight.fbx, Anim_Jump.fbx, Anim_Fall.fbx,
    Anim_Land.fbx, Anim_CrouchIdle.fbx, Anim_CrouchWalk.fbx
- Local hardware note: GTX 1650 (4 GB VRAM) cannot run native nv-tlabs/kimodo inference locally
  (requires 16 GB+ CUDA VRAM). Use the free cloud NVIDIA Kimodo Space below to generate raw
  SOMA-30 FBX/BVH clips and retarget in one command!

1. Generate External Clips on NVIDIA Kimodo Hugging Face Space:
   URL: https://huggingface.co/spaces/nvidia/Kimodo
   Recommended 11 Prompts (enable In-Place / root lock where available, export .fbx or .bvh):
     - Anim_Idle:        "A person stands relaxed in place breathing gently, feet shoulder-width apart, hands down naturally."
     - Anim_Walk:        "A person walks forward in place at a steady natural pace with straight knees and relaxed arm swing."
     - Anim_Sprint:      "A person sprints fast in place leaning slightly forward with strong arm pump and high knees."
     - Anim_WalkBack:    "A person walks backward carefully in place keeping torso upright and knees straight."
     - Anim_StrafeLeft:  "A person sidesteps athletically to the left in place without crossing feet, facing forward."
     - Anim_StrafeRight: "A person sidesteps athletically to the right in place without crossing feet, facing forward."
     - Anim_Jump:        "A person bends knees quickly to jump straight up in place, driving arms upward."
     - Anim_Fall:        "A person balances mid-air while falling with arms slightly out and knees staggered and bent."
     - Anim_Land:        "A person lands squarely on both feet in place, bending knees to absorb shock and standing back up."
     - Anim_CrouchIdle:  "A person stays crouched low in place breathing quietly, knees bent forward and feet flat."
     - Anim_CrouchWalk:  "A person walks stealthily forward in place while crouched low, feet flat and torso steady."

2. Batch Retarget via Upgraded Rest-Pose Delta Bridge (preserves 14 HairSpringBone + 30 fingers + 3 sockets):
   blender.exe --background --python ArtSource/Blender/kimodo_retarget_bridge.py -- \
     --batch-dir path/to/kimodo_exports --in-place \
     --export-kimodo-dir E:/GameNew/EmberIsle_Unity/Assets/_Project/Art/Animations/Kimodo \
     --export-unity

   (Or re-export the 11 normalized locomotion clips directly from CHAR_Survivor_Master.blend:)
   blender.exe --background --python ArtSource/Blender/kimodo_retarget_bridge.py -- \
     --export-existing-locomotion \
     --export-kimodo-dir E:/GameNew/EmberIsle_Unity/Assets/_Project/Art/Animations/Kimodo

3. Unity Auto-Import:
   - DO NOT drop ComfyUI's standalone KimodoHumanoidImporter.cs into Assets/.
   - EmberIsleAssetImporter.KimodoImportIsolationPostprocessor automatically configures every .fbx
     in this folder as Humanoid (CopyFromOther -> CHAR_Survivor_Master.fbx Avatar), locks XZ root drift
     In-Place (animate_in_place = true for Rigidbody.linearVelocity), and sets loop flags.
   - Run EmberIsle -> Rebuild All Assets & Main Scene to merge clips into EmberIsle_Survivor3P.controller.
