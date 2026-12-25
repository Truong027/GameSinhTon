# design.md — EMBERISLE Game Design Document

## 1. High Concept & Realistic PBR Art Direction
**EMBERISLE** is a **Realistic Indie PBR 3D** First-Person Survival game (*The Forest* / *Green Hell* / *Stranded Deep* aesthetic) set on a mysterious island blending:
- **Realistic Tactile 3D Items & Diegetic Cooking:** Every single item is a sculpted, smooth-shaded, UV-mapped multi-material PBR 3D mesh (real wood grain, leather wraps, forged steel, fractured flint, marbled meat) following the **Real-World 3D Prop & Calibrated PBR Standard** (matte dielectrics `<= 0.34`, `R=0` non-metals, natural asymmetry/bevels, `Ø 0.030–0.036 m` grip shafts, `enableInstancing = true`) in the world, gripped by animated **first-person arms/hands**, on the campfire grill, and inside the live 3D inspection preview. *(Planned follow-up after `v26` 263/263 item FBXs: migrate the remaining 13 `BuildPieces` and 10 `ResourceNodes` from procedural `.asset` meshes to Blender FBXs.)*
- **Expressive Articulated Motion & VFX:** 3-phase melee/chop strike animations, articulated creature rigs (`WildBoar` & `ShadowStalker` with independent legs, head, and torso strides), tree wind-sway & physics-arc felling, pooled wood-chip/spark/dust impact bursts, physical `Skybox/Procedural`, and ACES Filmic URP post-processing.
- **3-Slot Nutrition & Rested Shelter (*Valheim*):** Food raises Max HP and Max Stamina ceilings across 3 unique slots; enclosed bases with a fire grant the `Rested` buff.
- **Fire-Against-Darkness & Blood Moon (*Don't Starve*):** Night spawns Shadow Stalkers that recoil from firelight; every 3rd night triggers a crimson Blood Moon siege.
- **Branching Island Mystery (`inkle/ink`):** Castaway journals and an Ancient Conduit shrine lead to 3 distinct endings.

## 2. Core Loop
1. **Day:** Scavenge sticks, flint, berries, mushrooms; chop pines and mine iron ore; hunt wild boars with spear/axe/bow.
2. **Dusk:** Build snap-grid shelter (`Floor`, `Wall`, `Doorway`, `Roof`), light `Campfire`, stack fuel logs, place `RawMeat` onto 3D grill slots (pull off when `CookedMeat` before it turns to `BurntMeat`).
3. **Night / Blood Moon:** Hold `Torch` or defend perimeter with `SpikeTrap` against `ShadowStalker` waves.
4. **Progression:** Smelt `IronIngot`, farm `BerrySeed` in `CropPlot`, decode `CastawayJournal` & `CoastalRadioLog`, and choose an ending at the `AncientConduit` with `AncientShard` or `RadioBattery`.

## 3. Item 3D Catalog (`ItemMeshShape` 1:1 — 335 Active Assets)
### A. Core & Stage 3 Set (`#1–#33`)
| # | ID | Category | Key Stats / Use | 3D Silhouette |
|---|---|---|---|---|
| 1 | `WoodLog` | Resource | Fuel (+35s campfire), build material | Bark-textured split log with rings |
| 2 | `StickBundle` | Resource | Basic tool handle & fuel (+15s) | 3 lashed twigs with cord |
| 3 | `FlintStone` | Resource | Tool head, campfire spark | Faceted dark slate flint |
| 4 | `IronOre` | Resource | Smelted into Iron Ingot | Rough rock embedded with metallic veins |
| 5 | `IronIngot` | Resource | Advanced crafting & trap metal | Tapered beveled metallic bar |
| 6 | `PlantFiber` | Resource | Cordage, bowstring, bandages | Braided green-tan grass sheaf |
| 7 | `StoneAxe` | Tool/Weapon | +2.5x Tree damage, melee 18 dmg | Lashed wooden haft + wedge flint blade |
| 8 | `StonePickaxe` | Tool/Weapon | +2.5x Ore/Rock damage, melee 15 dmg | Double-pointed stone head on haft |
| 9 | `Torch` | Tool/Light | Repels Stalkers, +warmth, 120s burn | Charred handle + cloth wrap + glowing ember tip |
| 10 | `HuntingBow` | Weapon | Ranged 32 dmg, uses `WoodArrow` | Curved recurve stave + taut string |
| 11 | `WoodArrow` | Ammo | Stackable 30, fired by Bow | Shaft + fletching + flint arrowhead |
| 12 | `CampfireKit` | Consumable/Deploy | Quick-places or sparks Campfire | Crossed kindling + stone ring kit |
| 13 | `RawMeat` | Food | Boar drop; cook on Campfire grill | Marbled crimson raw cut with bone |
| 14 | `CookedMeat` | Food | +35 MaxHP, +20 MaxStam (180s) | Seared golden-brown steak on bone |
| 15 | `BurntMeat` | Food | +5 MaxHP, -5 Thirst (penalty overcook) | Charred black slab |
| 16 | `WildBerry` | Food | +10 MaxHP, +25 MaxStam, +8 Thirst (120s) | Cluster of bright berries + leaf |
| 17 | `GlowMushroom` | Food | +15 MaxHP, +30 MaxStam (150s), night glow | Cyan-capped stylized mushroom |
| 18 | `MushroomSoup` | Food | +45 MaxHP, +40 MaxStam, +25 Thirst (240s) | Wooden bowl with steaming broth & spoon |
| 19 | `WaterFlask` | Consumable/Tool | +45 Thirst, +10 Warmth; waters `CropPlot` (`2x` growth) | Corked leather/bamboo canteen |
| 20 | `HerbBandage` | Consumable | Instant +35 HP heal | Rolled linen wrap + green herb leaf |
| 21 | `BerrySeed` | Farming | Plant in `CropPlot` -> Wild Berries | Winged seed pod |
| 22 | `AncientShard` | Relic | Required for Conduit Awakening ending | Floating glowing teal crystal prism |
| 23 | `RadioBattery` | Relic | Required for Flare/Radio Rescue ending | Industrial yellow-steel power cell |
| 24 | `CastawayJournal` | Narrative | Opens survivor lore knots | Leather-bound weathered notebook |
| 25 | `EmberHerbSeed` | Farming | Plant in `CropPlot` -> Ember Herb | Warm-tinted herbal seed pod |
| 26 | `EmberHerb` | Food/Ingredient | +12 MaxHP, +15 Warmth buff / Hearty Stew spice | Serrated glowing-vein herb sprig |
| 27 | `SunRootSeed` | Farming | Plant in `CropPlot` -> Sun Root | Earthy golden tuber bulb seed |
| 28 | `SunRoot` | Food/Ingredient | +20 MaxHP, +20 MaxStam, +10 Thirst (150s) | Golden taproot vegetable |
| 29 | `FishingRod` | Tool | Coastal shoreline fishing (`LMB`/`E`) | Curved lashed bamboo rod + float line |
| 30 | `CoastalTrout` | Fish/Cookable | Caught near beach; cook at Campfire | Speckled blue-silver coastal trout |
| 31 | `LagoonPerch` | Fish/Cookable | Caught near Emerald Lagoon reefs | Deep-emerald coastal perch |
| 32 | `GrilledFish` | Food | +38 MaxHP, +30 MaxStam (210s) | Skewered golden-seared fish fillet |
| 33 | `HeartyStew` | Food | +60 MaxHP, +50 MaxStam, +30 Thirst (300s) | Rich carved bowl stew w/ root & herb |

### D. Wave 2 Ocean Exploration Boats (`#264–#265`, `+2` Deployables & `+2` Recipes)
| # | ID | Category | Key Stats / Use | 3D Silhouette |
|---|---|---|---|---|
| 264 | `WoodenRaft` | Deployable | `WoodLog x8, PlantFiber x6, StickBundle x4` (Hand); 4-slot crate, bow torch `IWarmthSource` | Lashed pine log raft w/ deck planks, oar & stern crate |
| 265 | `ExplorerSailboat` | Deployable | `WoodPlank x14, PlantFiber x10, IronNails x8, WoodLog x4` (Workbench); 12-slot hold, unfurlable `SailMesh` `[Shift]`, bow brazier `IWarmthSource` | Curved planked hull, rudder, mast, double-sided canvas sail & bow brazier |

### B. Gói 2 — Đợt 1 Expansion (`#34–#83`, `+50` Items & `+32` Recipes)
- **Woods & Millwork (`#34–#41`):** `OakLog`, `BirchLog`, `CedarLog`, `Driftwood`, `Charcoal`, `TreeResin`, `WoodPlank`, `HardwoodPlank`.
- **Minerals, Ores & Gems (`#42–#57`):** `Cobblestone`, `Limestone`, `Granite`, `Basalt`, `Obsidian`, `Clay`, `SandPile`, `Coal`, `CopperOre`, `SilverOre`, `GoldOre`, `Sulfur`, `SaltCrystal`, `Quartz`, `EmeraldGem`, `RubyGem` (`CopperVein` & `CoalVein` nodes spawn in highlands).
- **Ingots & Fasteners (`#58–#63`):** `CopperIngot`, `BronzeIngot`, `SteelIngot`, `SilverIngot`, `GoldIngot`, `IronNails`.
- **Tiered Tools, Weapons & Ammo (`#64–#83`):** `CopperAxe`, `IronAxe`, `SteelAxe`, `CopperPickaxe`, `IronPickaxe`, `SteelPickaxe`, `FlintKnife`, `CopperSword`, `IronSword`, `SteelMachete`, `WoodSpear`, `IronSpear`, `ObsidianSpear`, `CopperHoe`, `IronShovel`, `RepairHammer`, `CompositeBow`, `IronArrow`, `SteelArrow`, `FireArrow`.
### C. Gói 2 — Đợt 2 Expansion (`#84–#133`, `+50` Items & `+34` Recipes)
- **Seeds (`#84–#95`):** `TurnipSeed`, `CarrotSeed`, `PotatoSeed`, `TomatoSeed`, `CornSeed`, `WheatSeed`, `CabbageSeed`, `PumpkinSeed`, `StrawberrySeed`, `OnionSeed`, `GarlicSeed`, `ChiliPepperSeed`.
- **Farmable Crops (`#96–#107`):** `Turnip`, `Carrot`, `Potato` (cookable -> `BakedPotato`), `Tomato`, `Corn` (cookable -> `RoastedCorn`), `Wheat`, `Cabbage`, `Pumpkin`, `Strawberry`, `Onion`, `Garlic`, `ChiliPepper` (all 12 plantable alongside the original 3 in `CropPlotStation`).
- **Fruits & Nuts (`#108–#115`):** `RedApple`, `GreenPear`, `IslandPeach`, `GoldenLemon`, `WildOrange`, `Coconut`, `IslandBanana`, `WildAcorn`.
- **Flowers (`#116–#121`):** `Sunflower`, `WildLavender`, `CrimsonRose`, `CoastalDaisy`, `GoldenMarigold`, `NightLotus` (`WildFlowerPatch` nodes).
- **Herbs & Honeycomb (`#122–#127`):** `WildMint`, `Chamomile`, `AloeVera`, `SilverSage`, `GingerRoot`, `WildHoneycomb` (`WildHerbPatch` & `AloeCluster` nodes).
- **Processed Produce, Tea & Salve (`#128–#133`):** `WheatFlour`, `BakedPotato`, `RoastedCorn`, `PumpkinSoup`, `ChamomileTea`, `AloeSalve`.

### D. Gói 2 — Đợt 3 Expansion (`#134–#263`, `+130` Items, `+100` Recipes & `CookingPot`)
- **Seafood & Marine Life (`#134–#183`, +50):** Coastal, reef, deep-ocean, and abyssal fish, crustaceans, mollusks, squid/octopus, and seaweeds (`SilverSardine` .. `CrimsonOarfish`, `TigerPrawn`, `SpinyLobster`, `KingCrab`, `ReefOctopus`, `AbyssalAngler`, `MantisShrimp`, etc.), integrated into the **52-species weighted fishing table** (`FishingRegionResolver.ResolveWeightedCatchId`: Region × Depth × Day/Night × `AnglerLuck`).
- **Spices, Broths & Culinary Bases (`#184–#213`, +30, `isCookingSpice = true`):** Refined sea salt, island pepper, smoked paprika, chili/turmeric/garlic powders, herb butter, coconut cream, honey glaze, tamarind paste, kelp dashi, rich fish stock, bisque base, bone broth, miso, seasoned batter, flatbread dough, ember spice rub, golden caviar, etc.
- **Buffed Culinary Dishes (`#214–#263`, +50):** Soups, stews, curries, skewers, roasts, stir-fries, sushi/nigiri, salads, pies, and feasts covering all **12 `FoodBuffType`** effects (`SwiftStride`, `IronLungs`, `VitalityRegen`, `EmberWarmth`, `OceanHydration`, `LumberjackMight`, `MinerFocus`, `HunterStrike`, `AnglerLuck`, `ShadowWard`, `BloodMoonFury`, `SovereignFeast`) inside the 3-slot `NutritionModel` with an active buffs readout on `SurvivalHudController`.
- **Interactive `CookingPot` Station (`BuildPieceType.CookingPot = 13`):** Fuel + 3 main ingredients + 2 spices/broths + dish output, pre-placed beside the Castaway Cove starter campfire (`(1.4, y, -89.8)`), driven by `CookingPotModel`, `CookingPotStation`, and pure Event-Channel `CookingPotPanel` (recipe list strictly filtered to `CookingPot` dishes and edible/spice `Campfire` items).
- **Blender 5.3 PBR Assets:** Full catalog migrated to sculpted mid-poly Y-up `.fbx` props (**`263/263` item FBXs + `PROP_Station_CookingPot.fbx` = `264` total `PROP_*.fbx`**, `14` `BUILD_*.fbx`, `11` `NODE_*.fbx` incl. **`NODE_DryGrass.fbx`**, `0` legacy `Mesh_Item_*/Mesh_Build_*/Mesh_Node_*.asset`, **45** calibrated non-plastic PBR triplets + `Foliage_DryGrass` cutout pair), with **`263/263`** transparent 256×256 3D PBR icons re-baked top-down (`-X` pitch). **3D Dry Grass Gathering (`v30`):** 40 wind-swaying `Node_DryGrass` clumps (8 `CastawayCove` near spawn, 18 `WhisperingPines`, 14 `EmeraldLagoon`, `25 HP`, axe/machete-only `treeDamageMultiplier`) drop **2–4 `PlantFiber`** (+25% `StickBundle`, +15% `WheatSeed`) to craft `Torch`, `HuntingBow`, `FishingRod`, `HerbBandage`, and `RespawnBed`. **Zero-Twist Locomotion (`v30`):** Normalized survivor Bone Rolls + 2-Bone Analytical Leg IK + 11 standalone In-Place `Assets/_Project/Art/Animations/Kimodo/Anim_*.fbx` clips + Rest-Pose Delta `kimodo_retarget_bridge.py`.
- **Roadmap Follow-up (Not Yet Generated):** Đợt 4–6 (tiered build pieces, heavy craft stations & furniture, armor & charms).

## 4. Stage 3 & Polish Systems (`Gói 1` + `Gói 2 Đợt 1–3`)
- **Farming & Fishing (Stardew Branch):** Multi-crop `CropPlotStation` supports **15 crop species** (`BerrySeed`, `EmberHerbSeed`, `SunRootSeed`, plus 12 Batch 2 seeds), swaps to `Soil_Wet` and doubles growth speed (`2x`) when watered with `WaterFlask` or rain. `CoastalFishingController` runs the **52-species weighted fishing table** (Region × Depth × Day/Night × `AnglerLuck`) with `FishingRod`.
- **Perimeter Defense & Incremental Building (The Forest Branch):** `DeadfallTrapStation` (`4` charges, rearm/repair), `BrazierPalisadeStation` (defensive wall + `IWarmthSource`), `CookingPotStation` (fuel + 3 ingredients + 2 spices), and `BlueprintSiteInteractable` incremental material delivery (`CozySandbox` `0.5x` or free toggle).
- **Obsidian Slate & Warm Ember UI (`EmberIsle.UI`):** Unclipped bottom-left `SurvivalHudController` (with active `FoodBuffType` summary line below 3 `Radial360` food rings) + 29 supersampled UI frames/icons, 3-column `CraftingInventoryPanel` (`188` recipes w/ live `SearchInput` filter incl. `foodBuffSummary`, 4 tabs incl. `isCookingSpice` under Food, 3D turntable preview, green/red `[Have/Need]` breakdown, `0.35s` craft bar, plus drag-drop/split/merge), pure Event-Channel `CookingPotPanel`, `BuildModeHud` (`14` pieces w/ `[Have/Need]` or `FREE`), `ContextualHudController`, spinning 3D `ItemToast3DPanel`, `BloodMoonAlertBanner`, and `DiegeticWorldBadgeController`.
- **3D PBR Character Creation & `F5` Camera (`CharacterCreationPanel`):** Once-per-run studio with `4` body presets, `8` hair styles, `8` hair colors, `8` skin tones, `5` eye colors, `4` facial hair styles, `4` accessories, `6` matte outfits, `Randomize` button, survivor naming, 360° turntable, synced FP/3P limbs (`CharacterAppearanceSync`), `AnimationCurve` weapon/hand motion + 6-surface footsteps, `EmberIsleSaveData` persistence, and `F5` First-Person / Third-Person Back / Third-Person Front cycling.

## 5. Game Modes (`SurvivalModeConfigSO`)
- **Survival (Default):** Hunger/Thirst/Warmth 1.0x drain, Blood Moon every 3 nights, Drop-and-Return death pouch at death site + Bed respawn.
- **BloodMoonHardcore:** 1.35x drain, 1.4x enemy damage, Blood Moon every 2 nights, Permadeath (run reset on death).
- **CozySandbox:** 0.0x thirst/warmth drain, no hostile night stalkers, 0.5x building material costs (min 1) or free creative building toggle.

## 6. Controls
- `WASD` Move | `Shift` Sprint | `Space` Jump | `Mouse` Look
- `LMB` Use/Chop/Attack/Fish/Water/Place Build | `RMB` Alt Action / Cancel Build
- `E` Interact / Pickup / Cook / Harvest / Rearm Trap / Feed Blueprint | `F` Quick-Eat / Drink
- `1-8` or `Scroll` Hotbar | `Q` Drop Held 3D Item
- `Tab` Inventory, Drag-Drop & 3-Col Crafting (`SearchInput`) | `B` Build Mode | `R` Rotate Build 90° | `F5` Camera View (1P/3P-Back/3P-Front) | `F6` Quick Save | `F9` Quick Load | `M` Map (`Z` toggle 8km Atlas) | `Esc` Menu

## 7. 8km × 8km Open World, 7 Biomes, Voxel Excavation & Smart Torch (`v32`)
- **World Scale & Verticality:** Seeded `8000m × 8000m` (`[-4000..+4000]`) open world powered by `WorldChunkManager` + `FloatingOriginManager` (`-128m..+392m`).

## 8. Free Procedural 8km World, 9+ Biomes, Anti-Lag Job Engine & AAA Title Screen (`v33a`)
- **AAA Cinematic Survival Title Screen (`TitleScreenCameraDirector` + `GameModeMenuPanel`):** Launches into an asymmetric obsidian smoked-glass left rail (`490px`, glowing Warm Ember edge) leaving ~74% of the viewport open for a live 3D golden-hour campfire/pine/ocean orbit with player arms/HUD hidden (`GameplayHudGroup`). Includes stacked survival mode cards, **World Seed** input + `RANDOM`, hardware auto-detected **Graphics Preset** cycler (`Low/Medium/High/Ultra`), and prominent Warm Ember CTA.
- **100% Free Procedural World (Zero Fixed Starter Island):** New games default to `FreeProceduralWorld = true` (`WorldDensitySampler.FindSafeProceduralSpawnPoint(seed)` chooses a dry coastal meadow spawn; `EmberIsle_StoryLandmarks` relocates the 3 Ink landmarks & starter camp dynamically while hiding `EmberIsle_StarterWorld`).
- **Job-System Anti-Lag Chunk Engine (`MarchingCubesJobs.cs` + `WorldChunkManager.cs`):** Off-thread `SampleSubChunkDensityJob` + `BakeMeshColliderJob` (`EntityId` / `Physics.BakeMesh`), camera-frustum priority queue, `<= 2.2 ms/frame` Main Thread budget, hardware-aware default Render Distance (`Low 3/7`, `Medium 4/10`, `High 5/12`, `Ultra 7/16`), yielding **`S1 = 533 FPS (1.88 ms)`** and **`MaxFrameMs = 4.9 ms`** on GTX 1650!
- **9+ Distinct Biomes on 10-Layer `Texture2DArray` + `_BiomeMapTex`:** Adds `Desert` (golden dunes, `+10°C` day heat, extra thirst drain), `AncientTemple` (carved sandstone pavers, relics/ores), `DarkCursedLand` (`r >= 600m`, obsidian violet, dark fog, dusk/night `ShadowStalker` spawns, rare `Obsidian`/`AncientShard`), and `SacredHeavenLand` (`r >= 600m`, luminous ivory-gold marble, warm calm light, **0 night monsters**, `+Stamina`/`+Warmth` sanctuary comfort). Exact pixel-for-pixel match with the **8km World Atlas** via global 128×128 `_BiomeMapTex`.
- **Procedural Structure Scattering (`ChunkStructureStreamer.cs`):** Pools and scatters 7 biome-themed structures (`Watchtower`, `HunterCamp`, `Shipwreck`, `TempleRuins`, `MineOutpost`, `DarkAltar`, `SacredShrine`) at max 1 structure/frame.
- **World Scale & Verticality:** Seeded `8000m × 8000m` (`[-4000..+4000]`) open world powered by `WorldChunkManager` (3D Marching Cubes `32×32×32m` sub-chunks + skirted outer LOD ring) and `FloatingOriginManager` (`±512m` snapped to `32m` + global `_WorldOriginOffset`, `EmberIsle_StarterWorld` O(1) root). Elevations span from unbreakable Bedrock (`Y <= -127m`) through subterranean caves and `Y = 0` oceans up to alpine peaks (`+320m..+391m`).
- **7 Open-World Biomes (`BiomeFieldSampler`):** `Ocean`, `TropicalCoast`, `BeachMeadow`, `Swamp`, `DenseForest`, `HighlandPeaks` (granite + patchy snow dusting above `+225m`), and `AshenCaldera` (basalt ashlands). Rendered via 7-layer `Texture2DArray` `EmberIsle_PBRTerrain.shader` (height-based splatting + dual-octave 37°/71° anti-tiling + `_WorldSeedOffset`).
- **Chunk Vegetation & Zero-GC GPU Instancing:** `ChunkVegetationStreamer` streams biome-weighted pooled `ResourceNode`s outside the starter island (`r > 170m`, harvested node hashes persisted in `EmberIsleSaveData.harvestedNodeHashes`) and draws thousands of wind-swaying `Grass`, `Fern`, and `DryGrass` tufts via `Graphics.RenderMeshInstanced` (`EmberIsle_FoliageWind.shader`, **`SteadyGC/f = 0.0B`**).
- **Minecraft-Style 3D Excavation & Ore Stratification:** Pickaxes and `IronShovel` carve smooth TSDF tunnels/chambers down to `-127m` (`VoxelExcavationController`, saved as `SavedVoxelEditOp` deltas). Deep excavation spawns grounded underground ore/mushroom veins (`Force`/`TrySpawnUndergroundAccent`) with rarer higher-tier drops deeper underground (`OreStratificationTable`: `28% → 16% → 9% → 4.5%`).
- **Seeded Landmarks, World Seed UI & 8km Atlas Map:** `GameModeMenuPanel` offers a **World Seed** `InputField` + `RANDOM` button. `CanonicalSeed (133742)` preserves exact starter coordinates; custom seeds scatter `RadioTower`, `AncientConduit`, `ShipwreckHull`, and `EmeraldLagoon` deterministically across valid biomes while keeping all 3 `emberisle_story.ink` endings intact. `CompassAndMapHud` adds `[Z]` toggling between the local topographic map and the full **8km × 8km World Atlas** with clean `Starter Isle` + 4 outer exploration POIs (`Alpine Spire`, `Misty Bayou`, `Timber Frontier`, `Basalt Caldera`).
- **Smart Day/Night/Cave Torch (`TorchLightFlicker`):** Outdoor daytime forces `LightShadows.None` (`1.8–2.8`, `7m`) so torches never cast giant midday shadows; night or underground/sheltered caves (`y < -2.5m` or 3-ray non-alloc roof sensor) smoothly enable `LightShadows.Soft` (`10.6–12.8`, `14m`, `shadowStrength 0.70`, `bias 0.05`, `normalBias 0.45`, `nearPlane 0.30`).


## 9. Underground Stratified Ore Mining & AAA 44.1 kHz Audio (`v35`)
- **Minecraft-Style Deep Ore Veins:** `OreStratificationTable` pairs triangular depth weights with continuous 3D noise clusters (`Coal`/`Copper` shallow, `Iron`/`SilverQuartz` mid, `Gold`/`GemCluster`/`ObsidianShard` deep). Seven faceted glistening `Node_Deep*Vein` prefabs attach to cave walls/floors via local `slot.col.Raycast` inside negative-Y sub-chunks (`ActiveVeins=85`).
- **Multi-Hit Hardness & Diegetic `WorldBadge`:** `VoxelStrataClassifier.GetStratumHardness` scales swing hits (`Soil/Sand/SwampMud 1.4`, `Gravel 2.0`, `Stone 4.0`, `Granite 6.5`, `Basalt/DeepRock 9.5`, `Bedrock 9999`), camera impulse, and material-aware SFX with a zero-GC cached excavation progress badge.
- **44.1 kHz Layered Audio, Studio Music & Cave Acoustics:** `ProceduralAudioBank` synthesizes 41 `SfxKind` entries (3–4 Round-Robin variants on repetitive foley) and 8 seamless ambient beds at `44100 Hz`. Four stereo `Streaming` multi-instrument `.wav` tracks (`DayExploration`, `NightMystery`, `CaveDepths`, `BloodMoonCombat`) crossfade via `DynamicSoundscapeManager` while `AudioLowPassFilter` (`22000 -> 720 Hz`) and `AudioReverbFilter` (32-voice `AudioManager`) engage dynamically underground alongside 3D `CaveDrip` echoes.
- **5-Bus Audio Mixer UI:** `GraphicsSettingsPanel` (`960×760`, pure SO Event Channels) exposes live `MASTER / MUSIC / SFX / AMBIENCE / UI` sliders persisted with backward-compatible `hasAudioVolumes` migration.
