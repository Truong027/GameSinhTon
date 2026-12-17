# Unity Production Rules — EmberIsle Studio Standards

1. **ARCHITECTURE:** Use Event-driven architecture via `ScriptableObject` Event Channels (`EmberIsle.Core`). Decouple UI, Audio, and Narrative (`.ink`) from core Gameplay logic. Enforce strict `.asmdef` boundaries:
   - `EmberIsle.Core` (zero dependencies)
   - `EmberIsle.Narrative` -> `EmberIsle.Core`
   - `EmberIsle.Gameplay` -> `EmberIsle.Core`, `EmberIsle.Narrative`, `Unity.InputSystem`, `Unity.Cinemachine`
   - `EmberIsle.UI` -> `EmberIsle.Core`, `EmberIsle.Gameplay`, `EmberIsle.Narrative`, `Unity.InputSystem`
   - `EmberIsle.Editor` (Editor-only) -> all runtime assemblies + `Unity.Cinemachine`
   - `EmberIsle.Tests.EditMode` (Editor-only) -> `EmberIsle.Core`, `EmberIsle.Narrative`
   - `EmberIsle.Tests.PlayMode` (Runtime test assembly) -> `EmberIsle.Core`, `EmberIsle.Gameplay`, `EmberIsle.UI`, `EmberIsle.Narrative`
2. **PERFORMANCE:** Avoid memory allocations in `Update()`. Use `ComponentPool<T>` Object Pooling for projectiles, VFX bursts, and `AudioSource` playback. Cache all component references in `Awake()`. Never call `GameObject.Find()` or `FindObjectOfType()` in hot loops; use `Object.FindAnyObjectByType<T>()` only during initialization when needed.
3. **SAFETY:** Never hand-edit `.unity`, `.prefab`, or `.asset` YAML files directly. Write C# Editor scripts in `Assets/_Project/Scripts/Editor/` (`EmberIsleProjectBuilder.cs`) to automate mesh generation, SO asset creation, prefab construction, and scene assembly.
4. **GAME FEEL:** Every player action must trigger multi-sensory feedback: `AnimationCurve` ease/bob, particle burst, ±10% pitch-varied procedural SFX, `MaterialPropertyBlock` highlight pulse, and subtle `CinemachineImpulseSource` impulse.
5. **WORKFLOW:** Keep changes modular, follow the 4-stage Hard Gate pipeline (Greybox -> Vertical Slice -> Content Production -> Polish & Profiling), verify with Unity `-batchmode` CLI compile/build and NUnit EditMode tests, and keep `PROJECT_BLUEPRINT.md` updated.
