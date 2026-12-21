# GEMINI.md — EmberIsle Immutable Engineering & Design Law

## 1. Engine & Toolchain Pin
- **Engine:** Unity `6000.6.8f1` (`URP 17.6.0`, `InputSystem 1.20.0`, `Cinemachine 6.6.0`, `Test Framework 1.8.0`, `uGUI 2.6.0`).
- **Project Root:** `EmberIsle_Unity/`
- **Code Root:** `EmberIsle_Unity/Assets/_Project/`

## 2. Unity 6 API & Realistic PBR Rules
- Always use `Rigidbody.linearVelocity` (never `Rigidbody.velocity`).
- Always use `Object.FindAnyObjectByType<T>()` (never `FindObjectOfType` or deprecated `FindFirstObjectByType`).
- Always use `UnityEngine.InputSystem` (`Keyboard.current`, `Mouse.current`, `Gamepad.current`) rather than legacy `UnityEngine.Input`.
- For runtime uGUI text that must render cleanly out-of-the-box without TMP Essentials prompts, use `UnityEngine.UI.Text` with `Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")`.
- **Realistic Indie PBR Standard & Real-World 3D Prop Law:** All 3D models must use smooth UV-mapped multi-submesh geometry with real Tangent-Space Normal maps (`_BumpMap`) and Metallic/Smoothness masks (`_MetallicGlossMap` R=Metallic, A=Smoothness) on `Universal Render Pipeline/Lit`, or custom URP `17.6.0` HLSL shaders (`Core.hlsl` + `Lighting.hlsl` + `CBUFFER_START(UnityPerMaterial)` + `UniversalForward`, `ShadowCaster`, `DepthOnly`). Flat plastic untextured blocks are strictly forbidden. Every new or reworked 3D prop MUST satisfy:
  1. **Real-World Silhouette & Proportions:** Sculpt in Blender 5.3 from real-world reference geometry (never crude bare cubes/spheres/cylinders). Include natural asymmetry, ribs, knots, bevels, cinched folds, stems/calyces, and layered anatomy.
  2. **Clean UVs & True Grain Direction:** Unwrap UVs without stretching; align wood grain, fabric weave, stone fracture, leaf veins, and fish scales with natural physical orientation.
  3. **Calibrated Non-Plastic PBR & Cavity AO:** Supply varied Albedo (no flat solid tints), clear Tangent-Space Normal (`_BumpMap`), and `_MetallicGlossMap` (`R=0` for dielectrics, `G=Cavity AO`, `A=Smoothness` locked to real-world materials: wood/cloth/paper/soil/stone/dry flora `_Smoothness <= 0.34`; produce/meat split between dry stems/crust and fresh skin; forged metals `0.48–0.76` with hammer/grind variation).
  4. **Grip & Stage 4 Performance Compliance:** Place origin at palm/grip center, export Y-up (`axis_forward='-Z'`, `axis_up='Y'`), keep tool shafts `Ø 0.030–0.036 m`, preserve `enableInstancing = true` on all `Mat_PBR_*` materials, and add `0 B/frame` new runtime GC allocation.

## 3. Coding Standards & Assembly Graph
- **Event-Driven Data Separation:** Gameplay tuning lives in `ScriptableObject` assets (`ItemDataSO`, `CraftingRecipeSO`, `BuildPieceDataSO`, `SurvivalModeConfigSO`, `GameFeelConfigSO`). Systems communicate across assembly boundaries via SO Event Channels (`VoidEventChannelSO`, `VitalsEventChannelSO`, `TimeEventChannelSO`, `InteractionPromptEventChannelSO`, `NarrativeEventChannelSO`, `ItemEventChannelSO`).
- **Naming Conventions:** `PascalCase` public types/methods/properties; `_camelCase` private serialized/backing fields; `I` prefix for interfaces; `SO` suffix for ScriptableObject classes.
- **Zero Raw YAML Edits:** Never hand-edit `.unity`, `.prefab`, or `.asset` YAML. Regenerate through `EmberIsle.Editor.EmberIsleProjectBuilder`.

## 4. Locked EmberIsle Gameplay Invariants
1. **1:1 Bespoke Realistic 3D Item Mesh Rule:** Every one of the 24 `ItemDataSO` entries maps to a distinct sculpted, UV-mapped, multi-material PBR 3D mesh (`ItemMeshShape`), with both a physical `WorldItemPickup` prefab and a first-person `Viewmodel` prefab held by animated first-person arms/hands + live 3D UI inspection preview.
2. **Valheim 3-Slot Nutrition Invariant:** Eating food fills up to 3 distinct food slots (`NutritionModel`). Duplicate food types cannot overwrite an active slot unless its remaining duration is `< 25%`. Starvation never directly drains HP to zero; instead, nutrition raises Max HP & Max Stamina ceilings.
3. **Fire-Repels-Stalkers Invariant:** Active `IWarmthSource` campfires and held `Torch` items project a light/warmth radius that forces `ShadowStalker` creatures to recoil or flee outside the safe perimeter unless Blood Moon rage overrides partial fear at close range.
4. **Drop-and-Return Death Invariant:** In `Survival` mode, dying extracts inventory items into a physical `DeathPouch` at the death point and respawns the player at their bound `RespawnBedStation` (or beach origin). `BloodMoonHardcore` enforces single-life high stakes; `CozySandbox` disables starvation/cold drain and hostile night spawns.
5. **Zero Dead-End Narrative Invariant:** `emberisle_story.ink` must have zero unreachable or dead-end knots (`InkStoryRunner.ValidateNoDeadEnds()` passes in EditMode tests), and all 3 endings (`ending_flare_rescue`, `ending_conduit_awakening`, `ending_island_sovereign`) must remain reachable.
