# Memory Snapshot — EmberIsle (1-Page Brain)

> Synced with `GEMINI.md`, `PROJECT_BLUEPRINT.md`, `design.md`, and `emberisle_story.ink`.

## 1. Core Specs & Engine Target
- **Genre**: Realistic Indie PBR 3D First-Person Survival (*The Forest* / *Valheim* / *Don't Starve* loop).
- **Engine / Pipeline**: Unity `6000.6.8f1`, URP `17.6.0`, `InputSystem 1.20.1`, `Cinemachine 6.6.0`, `Test Framework 1.8.0`, `uGUI 2.6.0`.
- **Game Modes (`SurvivalModeConfigSO`)**: `Survival`, `BloodMoonHardcore`, `CozySandbox`.
- **6 Island Regions (`IslandWorldModel` / `RegionId`)**: `CastawayCove`, `WhisperingPines`, `SignalCliffs`, `AshenCaldera`, `EmeraldLagoon`, `ShipwreckReef`.
- **Catalog**: 24 bespoke sculpted PBR 3D items (`ItemDataSO`), 18 recipes (`CraftingRecipeSO`), 11 build pieces (`BuildPieceDataSO`).

## 2. Locked EmberIsle Invariants (Never Break!)
1. **1:1 Bespoke 3D Item Mesh**: Every one of the 24 `ItemDataSO` entries maps to a sculpted UV-mapped multi-submesh PBR mesh (`WorldItemPickup` + first-person `Viewmodel` + 3D inspect preview).
2. **Valheim 3-Slot Nutrition**: Up to 3 distinct food slots (`NutritionModel`); duplicates cannot overwrite unless remaining duration `< 25%`; nutrition raises Max HP & Stamina ceilings.
3. **Fire Repels Stalkers**: Active `IWarmthSource` campfires and held `Torch` repel `ShadowStalker` creatures outside safe radius unless Blood Moon rage partially overrides at close range.
4. **Drop-and-Return Death & Modes**: `Survival` drops items into `DeathPouchInteractable` and respawns at `RespawnBedStation` (or beach); `BloodMoonHardcore` is single-life; `CozySandbox` disables drain & night hostiles.
5. **Zero Dead-End Ink Story**: `emberisle_story.ink` must pass `InkStoryRunner.ValidateNoDeadEnds()` with all 3 endings reachable (`ending_flare_rescue`, `ending_conduit_awakening`, `ending_island_sovereign`).

## 3. Coding & Assembly Boundaries
- **Unity 6 API**: `Rigidbody.linearVelocity`, `Object.FindAnyObjectByType<T>()`, `UnityEngine.InputSystem`, `LegacyRuntime.ttf` for runtime `UnityEngine.UI.Text`.
- **Assemblies**: `EmberIsle.Core` (0 deps) <- `EmberIsle.Narrative` <- `EmberIsle.Gameplay` <- `EmberIsle.UI` <- `EmberIsle.Editor` / `Tests.EditMode` / `Tests.PlayMode`.
- **Zero Raw YAML Edits**: Never hand-edit `.unity`, `.prefab`, or `.asset`; regenerate via `EmberIsle.Editor.EmberIsleProjectBuilder`.

## 4. Lookup Map (Read On-Demand Only)
- Engineering & API Law: `GEMINI.md`
- Folder Layout & Managers: `PROJECT_BLUEPRINT.md`
- 24-Item Catalog & Mode Specs: `design.md`
- Branching Narrative Script: `EmberIsle_Unity/Assets/_Project/Narrative/emberisle_story.ink`
