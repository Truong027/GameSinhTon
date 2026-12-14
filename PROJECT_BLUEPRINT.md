# PROJECT_BLUEPRINT.md — EmberIsle Technical Map

## 1. Folder Layout (`EmberIsle_Unity/Assets/_Project/`)
```text
Assets/_Project/
├── Art/
│   ├── Materials/           # URP Lit PBR multi-material sets, Triplanar Terrain, Realistic Water, Skybox
│   ├── Meshes/              # Smooth UV-mapped multi-submesh .asset meshes (24 items, 11 build pieces, 5 nodes, articulated creature parts, FP arms, island terrain)
│   └── Textures/PBR/        # 18 seamless 512x512 Albedo + Normal + Metallic/Smoothness triplets (54 PNGs)
├── Config/
│   ├── Modes/               # SurvivalModeConfigSO (Survival, BloodMoonHardcore, CozySandbox)
│   ├── Items/               # 24 ItemDataSO assets
│   ├── Recipes/             # 18 CraftingRecipeSO assets
│   ├── BuildPieces/         # 11 BuildPieceDataSO assets
│   ├── Events/              # Event Channel SOs
│   └── GameFeelConfig.asset # GameFeelConfigSO
├── Narrative/
│   └── emberisle_story.ink  # 3-Act branching Ink story
├── Prefabs/
│   ├── Items_World/         # 24 physical 3D pickup prefabs
│   ├── Items_Viewmodel/     # 24 first-person held 3D prefabs
│   ├── BuildPieces/         # 11 snap-grid / station prefabs
│   ├── Nodes/               # 5 resource node prefabs
│   └── Creatures/           # WildBoar & ShadowStalker prefabs
├── Scenes/
│   └── EmberIsle_Main.unity # Full vertical slice island scene
├── Scripts/
│   ├── Core/                # EmberIsle.Core.asmdef
│   ├── Narrative/           # EmberIsle.Narrative.asmdef
│   ├── Gameplay/            # EmberIsle.Gameplay.asmdef
│   ├── UI/                  # EmberIsle.UI.asmdef
│   └── Editor/              # EmberIsle.Editor.asmdef
├── Shaders/
│   ├── EmberIsle_StylizedLit.shader
│   └── EmberIsle_Water.shader
└── Tests/
    └── EditMode/            # EmberIsle.Tests.EditMode.asmdef
```

## 2. Core Managers & Data Flow
- `GameSessionManager`: Selects active `SurvivalModeConfigSO`, manages pause/cursor lock/restart, notifies `DayNightController` and `WorldSpawnerDirector`.
- `PlayerSurvivalController` -> raises `VitalsEventChannelSO` (`VitalsSnapshot`) & `ItemEventChannelSO` -> consumed by `SurvivalHudController` & `CraftingInventoryPanel`.
- `PlayerInteractionController` -> raises `InteractionPromptEventChannelSO` -> consumed by `SurvivalHudController`.
- `DayNightController` -> raises `TimeEventChannelSO` (`TimeSnapshot`) -> consumed by `SurvivalHudController`, `WorldSpawnerDirector`, `NightCreatureAI`.
- `NarrativeManager` -> parses `emberisle_story.ink` via `InkStoryRunner`, raises `NarrativeEventChannelSO` -> consumed by `NarrativeDialoguePanel`, awards items via `PlayerSurvivalController`.
- `AudioManager` -> implements `ISfxService` using `ProceduralAudioBank` and `ComponentPool<AudioSource>`.

## 3. 4-Stage Hard Gate Tracker
| Stage | Goal | Hard Gate Status |
| :--- | :--- | :--- |
| **1. Greybox Prototype** | FPS locomotion, gather-thunk, inventory, campfire warmth | Included in Vertical Slice architecture |
| **2. Vertical Slice** | 24 bespoke 3D items, URP stylized shaders, 3 modes, base building, Blood Moon AI, Ink story, Glassmorphic HUD + 3D inspect preview | **Verified (CLI Build Exit 0, 9/9 EditMode Tests Passed)** |
| **3. Content Production** | Additional island biomes, bosses, expanded Ink acts | Planned |
| **4. Polish & Profiling** | Unity Profiler draw-call / GC pass, soak test | Planned |
