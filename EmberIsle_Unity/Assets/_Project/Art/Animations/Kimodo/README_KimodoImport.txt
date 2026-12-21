EmberIsle — Kimodo-SOMA-RP / ComfyUI-Kimodo-Bridge Import Guide (v27)
========================================================================

1. Recommended Blender Bridge (Best fidelity, keeps 14 HairSpringBone + 30 fingers + 3 sockets):
   Run ArtSource/Blender/kimodo_retarget_bridge.py:
     blender.exe --background --python ArtSource/Blender/kimodo_retarget_bridge.py -- \
       --input path/to/kimodo_walk.fbx --clip-name Anim_Walk --in-place --export-unity

2. ComfyUI-Kimodo-Bridge ("Kimodo Export Unity Humanoid Bundle"):
   - Export clips with animate_in_place = TRUE (FirstPersonController uses Rigidbody.linearVelocity & applyRootMotion = false).
   - Drop ONLY the .fbx animation clips into this folder (Assets/_Project/Art/Animations/Kimodo/):
       Anim_Idle.fbx
       Anim_Walk.fbx
       Anim_Sprint.fbx
       Anim_WalkBack.fbx
       Anim_StrafeLeft.fbx
       Anim_StrafeRight.fbx
       Anim_Jump.fbx
       Anim_Fall.fbx
       Anim_Land.fbx
       Anim_CrouchIdle.fbx
       Anim_CrouchWalk.fbx
       Anim_SitIdle.fbx
       Anim_GatherPickup.fbx
       Anim_AttackSwing.fbx
       Anim_AttackMelee.fbx
       Anim_ChopTree.fbx
       Anim_MineOre.fbx
       Anim_BowDraw.fbx
       Anim_FishCast.fbx
       Anim_FishWait.fbx
       Anim_FishReel.fbx
   - DO NOT drop ComfyUI's standalone KimodoHumanoidImporter.cs into Assets/ outside isolation:
     EmberIsleAssetImporter.KimodoImportIsolationPostprocessor automatically configures every FBX in this folder
     as Humanoid (copying CHAR_Survivor_Master.fbx Avatar), locks XZ root drift In-Place, and sets locomotion loop flags.
   - Then run EmberIsle -> Rebuild All Assets & Main Scene to bind clips into EmberIsle_Survivor3P.controller
     (preserving all 4 layers, iKPass = true, HumanoidFootIkDriver, and HairSpringBone).
