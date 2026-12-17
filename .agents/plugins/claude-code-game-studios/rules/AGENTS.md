# Claude Code Game Studios — Studio Plugin Rules (EmberIsle)

- Full studio pipeline docs, templates, and engine rules live in `.claude/docs/` and `.claude/rules/`.
- Project configuration is pinned in `project.yaml` (`engine: unity 6000.6.8f1`, `URP 17.6.0`, code root `EmberIsle_Unity/Assets/_Project`).
- **Workspace Priority**: Always follow `GEMINI.md` and `.agents/skills/project-memory/` first. Never break locked **EmberIsle** invariants:
  1. 1:1 bespoke sculpted PBR 3D mesh for all 24 `ItemDataSO` entries (world pickup + viewmodel + 3D inspect preview).
  2. Valheim 3-slot nutrition (`NutritionModel`, `< 25%` duplicate refresh rule, food raises Max HP/Stamina ceilings).
  3. Fire repels `ShadowStalker` creatures (`IWarmthSource` campfires/torches vs Blood Moon rage).
  4. Drop-and-Return `DeathPouch` + `RespawnBedStation` in `Survival` mode (`BloodMoonHardcore` single-life, `CozySandbox` chill).
  5. `emberisle_story.ink` zero dead-ends (`InkStoryRunner.ValidateNoDeadEnds()`), all 3 endings reachable.
- For Unity C# / shader / UI edits, keep gameplay values data-driven (`ScriptableObject` / `GameFeelConfigSO`), communicate across assemblies via SO Event Channels (`EmberIsle.Core`), use `Rigidbody.linearVelocity` and `Object.FindAnyObjectByType<T>()`, never hand-edit `.unity`/`.prefab`/`.asset` YAML, and accompany changes with NUnit EditMode/PlayMode tests under `EmberIsle_Unity/Assets/_Project/Tests/`.
