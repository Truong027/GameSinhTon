# Memory Snapshot — EmberIsle (1-Page Brain)

> Synced with `GEMINI.md`, `PROJECT_BLUEPRINT.md`, `design.md`, and `emberisle_story.ink`.

## 1. Core Specs & Engine Target
- **Genre**: Realistic Indie PBR 3D First-Person Survival (*The Forest* / *Valheim* / *Stardew Valley* loop).
- **Engine / Pipeline**: Unity `6000.6.8f1`, URP `17.6.0`, `InputSystem 1.20.0`, `Cinemachine 6.6.0`, `Test Framework 1.8.0`, `uGUI 2.6.0`.
- **Game Modes (`SurvivalModeConfigSO`)**: `Survival`, `BloodMoonHardcore`, `CozySandbox` (`buildCostMultiplier` + `freeBuildCost`).
- **6 Island Regions (`IslandWorldModel` / `RegionId`)**: `CastawayCove`, `WhisperingPines`, `SignalCliffs`, `AshenCaldera`, `EmeraldLagoon`, `ShipwreckReef`.
- **Catalog**: `133` bespoke sculpted PBR 3D items (`ItemDataSO`: `33` base/Stage 3 + `50` Batch 1 + `50` Batch 2 botanical/farming), `88` recipes (`CraftingRecipeSO`), `13` build pieces (`BuildPieceDataSO`, `15`-crop `CropPlotStation`), `27` PBR texture triplets, `29` UI icons/frames. *(Gói 2 Đợt 3–6 cataloged for follow-up)*

## 2. Locked EmberIsle Invariants (Never Break!)
1. **1:1 Bespoke 3D Item Mesh**: Every `ItemDataSO` (`133/133`) maps to a sculpted UV-mapped multi-submesh PBR mesh (`WorldItemPickup` + first-person `Viewmodel` synced to player skin/sleeve + 3D inspect preview).
2. **Valheim 3-Slot Nutrition**: Up to 3 distinct food slots (`NutritionModel`); duplicates cannot overwrite unless remaining duration `< 25%`; nutrition raises Max HP & Stamina ceilings.
3. **Fire Repels Stalkers**: Active `IWarmthSource` campfires, `BrazierPalisadeStation`, and held `Torch` repel `ShadowStalker` creatures outside safe radius unless Blood Moon rage partially overrides at close range.
4. **Drop-and-Return Death & Modes**: `Survival` drops items into `DeathPouchInteractable` and respawns at `RespawnBedStation` (or beach); `BloodMoonHardcore` is single-life; `CozySandbox` disables drain & night hostiles.
5. **Zero Dead-End Ink Story**: `emberisle_story.ink` must pass `InkStoryRunner.ValidateNoDeadEnds()` with all 3 endings reachable (`ending_flare_rescue`, `ending_conduit_awakening`, `ending_island_sovereign`).

## 3. Coding & Assembly Boundaries
- **Unity 6 API**: `Rigidbody.linearVelocity`, `Object.FindAnyObjectByType<T>()`, `UnityEngine.InputSystem`, `LegacyRuntime.ttf` for runtime `UnityEngine.UI.Text`. `F5` toggles 1P/3P-Back/3P-Front camera (`F6` QuickSave).
- **Assemblies**: `EmberIsle.Core` (0 deps) <- `EmberIsle.Narrative` <- `EmberIsle.Gameplay` <- `EmberIsle.UI` <- `EmberIsle.Editor` / `Tests.EditMode` / `Tests.PlayMode`. New/redesigned `EmberIsle.UI` scripts use Event Channels only (`0` Gameplay refs; legacy `CompassAndMapHud` & `GameModeMenuPanel` retain pre-existing refs).
- **Zero Raw YAML Edits**: Never hand-edit `.unity`, `.prefab`, or `.asset`; regenerate via `EmberIsle.Editor.EmberIsleProjectBuilder`.

## 4. Lookup Map (Read On-Demand Only)
- Engineering & API Law: `GEMINI.md`
- Folder Layout & Managers: `PROJECT_BLUEPRINT.md`
- 133-Item Catalog & Mode Specs: `design.md`
- Branching Narrative Script: `EmberIsle_Unity/Assets/_Project/Narrative/emberisle_story.ink`
