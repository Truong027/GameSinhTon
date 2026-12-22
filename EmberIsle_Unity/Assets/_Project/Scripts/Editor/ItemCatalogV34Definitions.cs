using System;
using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Editor
{
    /// <summary>
    /// Wave 3 (v34c) catalog extension: 55 new tools, upgraded fishing rods, and baits (280 -> 335 total items)
    /// plus 58 crafting recipes including high-yield Saw plank milling.
    /// </summary>
    public static class ItemCatalogV34Definitions
    {
        public static void BuildWave3Items(
            Dictionary<string, ItemDataSO> dict,
            Func<string, string, string, ItemCategory, ItemMeshShape, Color, int, ItemDataSO> def)
        {
            void SpecTool(
                string id,
                string name,
                string desc,
                ItemMeshShape shape,
                ItemTier tier,
                Color accent,
                ToolSpecialtyKind spec,
                float dur,
                float dmg,
                float treeMult = 1f,
                float rockMult = 1f,
                float foliageMult = 1f,
                float aoeRadius = 0f,
                float cd = 0.38f)
            {
                var so = def(id, name, desc, ItemCategory.Tool, shape, accent, 1);
                so.tier = tier;
                so.toolSpecialty = spec;
                so.hasDurability = true;
                so.maxDurability = dur;
                so.attackDamage = dmg;
                so.treeDamageMultiplier = treeMult;
                so.rockDamageMultiplier = rockMult;
                so.foliageHarvestMultiplier = foliageMult;
                so.harvestAreaRadius = aoeRadius;
                so.useCooldown = cd;
            }

            // 5 Shears (x2-x3 fiber/herbs/fresh grass)
            SpecTool("CopperShears", "Copper Shears", "Forged copper blades cutting Fresh Grass & x2 Dry Grass fiber.", ItemMeshShape.CopperShears, ItemTier.Copper, new Color(0.84f, 0.48f, 0.28f), ToolSpecialtyKind.Shears, 140f, 12f, 1f, 1f, 2.4f, 0f, 0.32f);
            SpecTool("BronzeShears", "Bronze Shears", "Sturdy bronze-riveted grass & herb shears.", ItemMeshShape.BronzeShears, ItemTier.Copper, new Color(0.76f, 0.58f, 0.30f), ToolSpecialtyKind.Shears, 175f, 14f, 1f, 1f, 2.6f, 0f, 0.31f);
            SpecTool("IronShears", "Iron Shears", "Crisp iron shearing blades for swift gathering.", ItemMeshShape.IronShears, ItemTier.Iron, new Color(0.68f, 0.72f, 0.78f), ToolSpecialtyKind.Shears, 230f, 16f, 1f, 1f, 2.8f, 0f, 0.30f);
            SpecTool("SteelShears", "Steel Shears", "Razor steel garden shears lasting through heavy harvests.", ItemMeshShape.SteelShears, ItemTier.Steel, new Color(0.78f, 0.84f, 0.90f), ToolSpecialtyKind.Shears, 340f, 20f, 1f, 1f, 3.2f, 0f, 0.28f);
            SpecTool("ObsidianShears", "Obsidian Shears", "Volcanic-edge precision shears yielding effortless fiber cuts.", ItemMeshShape.ObsidianShears, ItemTier.Obsidian, new Color(0.32f, 0.20f, 0.46f), ToolSpecialtyKind.Shears, 420f, 26f, 1f, 1f, 3.8f, 0f, 0.26f);

            // 6 Sickles (AoE swath grass & crop harvesting)
            SpecTool("FlintSickle", "Flint Sickle", "Curved flint sickle sweeping grass in a 2.4m arc.", ItemMeshShape.FlintSickle, ItemTier.Stone, new Color(0.48f, 0.52f, 0.58f), ToolSpecialtyKind.Sickle, 115f, 15f, 1.4f, 1f, 2.2f, 2.4f, 0.38f);
            SpecTool("CopperSickle", "Copper Sickle", "Bronze-age sickle clearing 2.6m grass swaths cleanly.", ItemMeshShape.CopperSickle, ItemTier.Copper, new Color(0.84f, 0.48f, 0.28f), ToolSpecialtyKind.Sickle, 160f, 18f, 1.6f, 1f, 2.5f, 2.6f, 0.36f);
            SpecTool("BronzeSickle", "Bronze Sickle", "Hardened bronze crescent blade (2.8m AoE).", ItemMeshShape.BronzeSickle, ItemTier.Copper, new Color(0.76f, 0.58f, 0.30f), ToolSpecialtyKind.Sickle, 190f, 21f, 1.8f, 1f, 2.7f, 2.8f, 0.35f);
            SpecTool("IronSickle", "Iron Sickle", "Forged iron harvesting sickle (3.0m AoE).", ItemMeshShape.IronSickle, ItemTier.Iron, new Color(0.68f, 0.72f, 0.78f), ToolSpecialtyKind.Sickle, 250f, 25f, 2.0f, 1f, 3.0f, 3.0f, 0.34f);
            SpecTool("SteelSickle", "Steel Sickle", "Razor steel reaper sweeping 3.2m of grass & reeds.", ItemMeshShape.SteelSickle, ItemTier.Steel, new Color(0.78f, 0.84f, 0.90f), ToolSpecialtyKind.Sickle, 360f, 30f, 2.2f, 1f, 3.4f, 3.2f, 0.32f);
            SpecTool("ObsidianSickle", "Obsidian Sickle", "Volcanic reaper clearing massive 3.6m grass swaths.", ItemMeshShape.ObsidianSickle, ItemTier.Obsidian, new Color(0.32f, 0.20f, 0.46f), ToolSpecialtyKind.Sickle, 440f, 38f, 2.6f, 1f, 4.0f, 3.6f, 0.30f);

            // 6 Hoes (soil tilling & crop plot tending)
            SpecTool("WoodHoe", "Wooden Hoe", "Simple carved hoe for tending starter crop plots.", ItemMeshShape.WoodHoe, ItemTier.Wood, new Color(0.64f, 0.46f, 0.28f), ToolSpecialtyKind.Hoe, 75f, 9f);
            SpecTool("FlintHoe", "Flint Hoe", "Knapped flint hoe for breaking root-bound soil.", ItemMeshShape.FlintHoe, ItemTier.Stone, new Color(0.48f, 0.52f, 0.58f), ToolSpecialtyKind.Hoe, 110f, 12f);
            SpecTool("BronzeHoe", "Bronze Hoe", "Resilient bronze garden hoe.", ItemMeshShape.BronzeHoe, ItemTier.Copper, new Color(0.76f, 0.58f, 0.30f), ToolSpecialtyKind.Hoe, 175f, 15f);
            SpecTool("IronHoe", "Iron Hoe", "Heavy forged iron farming hoe.", ItemMeshShape.IronHoe, ItemTier.Iron, new Color(0.68f, 0.72f, 0.78f), ToolSpecialtyKind.Hoe, 240f, 18f);
            SpecTool("SteelHoe", "Steel Hoe", "Tempered steel farm hoe built to endure seasons.", ItemMeshShape.SteelHoe, ItemTier.Steel, new Color(0.78f, 0.84f, 0.90f), ToolSpecialtyKind.Hoe, 350f, 22f);
            SpecTool("ObsidianHoe", "Obsidian Hoe", "Master volcanic hoe cultivating soil effortlessly.", ItemMeshShape.ObsidianHoe, ItemTier.Obsidian, new Color(0.32f, 0.20f, 0.46f), ToolSpecialtyKind.Hoe, 420f, 26f);

            // 6 Hammers (building repair & heavy forging)
            SpecTool("WoodMallet", "Wooden Mallet", "Hardwood carpenter mallet for basic building repairs.", ItemMeshShape.WoodMallet, ItemTier.Wood, new Color(0.64f, 0.46f, 0.28f), ToolSpecialtyKind.Hammer, 85f, 11f);
            SpecTool("FlintHammer", "Flint Hammer", "Lashed stone hammer for knocking stakes & repairs.", ItemMeshShape.FlintHammer, ItemTier.Stone, new Color(0.48f, 0.52f, 0.58f), ToolSpecialtyKind.Hammer, 120f, 15f);
            SpecTool("CopperHammer", "Copper Hammer", "Balanced copper smithing & base repair hammer.", ItemMeshShape.CopperHammer, ItemTier.Copper, new Color(0.84f, 0.48f, 0.28f), ToolSpecialtyKind.Hammer, 170f, 18f);
            SpecTool("BronzeHammer", "Bronze Hammer", "Dense bronze construction mallet.", ItemMeshShape.BronzeHammer, ItemTier.Copper, new Color(0.76f, 0.58f, 0.30f), ToolSpecialtyKind.Hammer, 210f, 20f);
            SpecTool("SteelHammer", "Steel Forging Hammer", "Master forged steel hammer for armor & ship repairs.", ItemMeshShape.SteelHammer, ItemTier.Steel, new Color(0.78f, 0.84f, 0.90f), ToolSpecialtyKind.Hammer, 360f, 28f);
            SpecTool("ObsidianHammer", "Obsidian Warhammer", "Dense volcanic hammer striking brutal blows & instant repairs.", ItemMeshShape.ObsidianHammer, ItemTier.Obsidian, new Color(0.32f, 0.20f, 0.46f), ToolSpecialtyKind.Hammer, 440f, 36f);

            // 6 Saws (fast woodcutting & high-yield plank milling)
            SpecTool("FlintSaw", "Flint Saw", "Toothed flint hand saw for clean lumber cuts.", ItemMeshShape.FlintSaw, ItemTier.Stone, new Color(0.48f, 0.52f, 0.58f), ToolSpecialtyKind.Saw, 110f, 12f, 2.2f);
            SpecTool("CopperSaw", "Copper Saw", "Hammered copper carpentry saw (+2.7x timber).", ItemMeshShape.CopperSaw, ItemTier.Copper, new Color(0.84f, 0.48f, 0.28f), ToolSpecialtyKind.Saw, 165f, 14f, 2.7f);
            SpecTool("BronzeSaw", "Bronze Saw", "Serrated bronze crosscut saw (+3.1x timber).", ItemMeshShape.BronzeSaw, ItemTier.Copper, new Color(0.76f, 0.58f, 0.30f), ToolSpecialtyKind.Saw, 195f, 16f, 3.1f);
            SpecTool("IronSaw", "Iron Saw", "Forged iron lumber saw (+3.6x timber).", ItemMeshShape.IronSaw, ItemTier.Iron, new Color(0.68f, 0.72f, 0.78f), ToolSpecialtyKind.Saw, 260f, 19f, 3.6f);
            SpecTool("SteelSaw", "Steel Saw", "Razor steel rip saw milling planks swiftly (+4.4x timber).", ItemMeshShape.SteelSaw, ItemTier.Steel, new Color(0.78f, 0.84f, 0.90f), ToolSpecialtyKind.Saw, 380f, 24f, 4.4f);
            SpecTool("ObsidianSaw", "Obsidian Saw", "Volcanic-tooth saw slicing hardwood effortlessly (+5.2x timber).", ItemMeshShape.ObsidianSaw, ItemTier.Obsidian, new Color(0.32f, 0.20f, 0.46f), ToolSpecialtyKind.Saw, 450f, 30f, 5.2f);

            // 6 Chisels (precision stone/gem quarrying)
            SpecTool("FlintChisel", "Flint Chisel", "Sharp stoneworking chisel (+2.0x rock).", ItemMeshShape.FlintChisel, ItemTier.Stone, new Color(0.48f, 0.52f, 0.58f), ToolSpecialtyKind.Chisel, 105f, 11f, 1f, 2.0f);
            SpecTool("CopperChisel", "Copper Chisel", "Masonry copper chisel (+2.5x rock/ore).", ItemMeshShape.CopperChisel, ItemTier.Copper, new Color(0.84f, 0.48f, 0.28f), ToolSpecialtyKind.Chisel, 155f, 14f, 1f, 2.5f);
            SpecTool("BronzeChisel", "Bronze Chisel", "Hardened bronze gem chisel (+2.9x rock/ore).", ItemMeshShape.BronzeChisel, ItemTier.Copper, new Color(0.76f, 0.58f, 0.30f), ToolSpecialtyKind.Chisel, 190f, 16f, 1f, 2.9f);
            SpecTool("IronChisel", "Iron Chisel", "Forged quarry chisel (+3.4x stone/ore).", ItemMeshShape.IronChisel, ItemTier.Iron, new Color(0.68f, 0.72f, 0.78f), ToolSpecialtyKind.Chisel, 250f, 19f, 1f, 3.4f);
            SpecTool("SteelChisel", "Steel Chisel", "Precision steel lapidary chisel (+4.2x stone/gems).", ItemMeshShape.SteelChisel, ItemTier.Steel, new Color(0.78f, 0.84f, 0.90f), ToolSpecialtyKind.Chisel, 360f, 23f, 1f, 4.2f);
            SpecTool("ObsidianChisel", "Obsidian Chisel", "Volcanic crystal chisel carving rare veins (+5.0x rock).", ItemMeshShape.ObsidianChisel, ItemTier.Obsidian, new Color(0.32f, 0.20f, 0.46f), ToolSpecialtyKind.Chisel, 430f, 28f, 1f, 5.0f);

            // 5 Extended Axes (Bronze, Silver, Gold, Obsidian, Crystal -> 9-tier full suite)
            SpecTool("BronzeAxe", "Bronze Axe", "Alloy felling axe (+3.4x trees, 27 dmg).", ItemMeshShape.BronzeAxe, ItemTier.Copper, new Color(0.76f, 0.58f, 0.30f), ToolSpecialtyKind.Axe, 200f, 27f, 3.4f, 1.0f, 1f, 0f, 0.39f);
            SpecTool("SilverAxe", "Silver Axe", "Gleaming silver woodaxe warding off darkness (+4.2x trees).", ItemMeshShape.SilverAxe, ItemTier.Steel, new Color(0.86f, 0.90f, 0.96f), ToolSpecialtyKind.Axe, 310f, 36f, 4.2f, 1.1f, 1f, 0f, 0.37f);
            SpecTool("GoldAxe", "Golden Axe", "Swift gilded timber axe (+4.6x trees, rapid swing).", ItemMeshShape.GoldAxe, ItemTier.Steel, new Color(0.98f, 0.80f, 0.26f), ToolSpecialtyKind.Axe, 240f, 34f, 4.6f, 1.1f, 1f, 0f, 0.33f);
            SpecTool("ObsidianAxe", "Obsidian Axe", "Volcanic felling axe biting deep into hardwood (+5.6x trees).", ItemMeshShape.ObsidianAxe, ItemTier.Obsidian, new Color(0.32f, 0.20f, 0.46f), ToolSpecialtyKind.Axe, 460f, 46f, 5.6f, 1.2f, 1f, 0f, 0.35f);
            SpecTool("CrystalAxe", "Conduit Crystal Axe", "Resonant island crystal axe (+6.5x trees, 54 dmg).", ItemMeshShape.CrystalAxe, ItemTier.Obsidian, new Color(0.24f, 0.92f, 0.88f), ToolSpecialtyKind.Axe, 560f, 54f, 6.5f, 1.4f, 1f, 0f, 0.33f);

            // 5 Extended Pickaxes (Bronze, Silver, Gold, Obsidian, Crystal -> 9-tier full suite)
            SpecTool("BronzePickaxe", "Bronze Pickaxe", "Alloy mining pick (+3.4x stone/ore).", ItemMeshShape.BronzePickaxe, ItemTier.Copper, new Color(0.76f, 0.58f, 0.30f), ToolSpecialtyKind.Pickaxe, 200f, 23f, 1f, 3.4f, 1f, 0f, 0.42f);
            SpecTool("SilverPickaxe", "Silver Pickaxe", "Purified silver pickaxe (+4.4x stone/ore).", ItemMeshShape.SilverPickaxe, ItemTier.Steel, new Color(0.86f, 0.90f, 0.96f), ToolSpecialtyKind.Pickaxe, 310f, 32f, 1f, 4.4f, 1f, 0f, 0.40f);
            SpecTool("GoldPickaxe", "Golden Pickaxe", "Fast gilded ore pickaxe (+4.8x ore).", ItemMeshShape.GoldPickaxe, ItemTier.Steel, new Color(0.98f, 0.80f, 0.26f), ToolSpecialtyKind.Pickaxe, 240f, 30f, 1f, 4.8f, 1f, 0f, 0.36f);
            SpecTool("ObsidianPickaxe", "Obsidian Pickaxe", "Volcanic deep-cave pickaxe shattering Basalt (+5.8x rock).", ItemMeshShape.ObsidianPickaxe, ItemTier.Obsidian, new Color(0.32f, 0.20f, 0.46f), ToolSpecialtyKind.Pickaxe, 460f, 42f, 1f, 5.8f, 1f, 0f, 0.38f);
            SpecTool("CrystalPickaxe", "Conduit Crystal Pickaxe", "Master crystal pickaxe carving deep strata effortlessly (+6.8x rock).", ItemMeshShape.CrystalPickaxe, ItemTier.Obsidian, new Color(0.24f, 0.92f, 0.88f), ToolSpecialtyKind.Pickaxe, 560f, 48f, 1f, 6.8f, 1f, 0f, 0.36f);

            // 4 Upgraded Fishing Rods (faster bites + higher rare fish luck)
            void Rod(string id, string name, string desc, ItemMeshShape shape, ItemTier tier, Color accent, float dur, float speedBonus, float luckBonus)
            {
                var r = def(id, name, desc, ItemCategory.Tool, shape, accent, 1);
                r.tier = tier;
                r.toolSpecialty = ToolSpecialtyKind.FishingRod;
                r.isFishingRod = true;
                r.hasDurability = true;
                r.maxDurability = dur;
                r.fishingBiteSpeedBonus = speedBonus;
                r.fishingRareLuckBonus = luckBonus;
            }
            Rod("BambooFishingRod", "Flexible Bamboo Rod", "Light seasoned bamboo rod (+12% bite speed, +0.08 luck).", ItemMeshShape.BambooFishingRod, ItemTier.Stone, new Color(0.84f, 0.72f, 0.34f), 110f, 0.12f, 0.08f);
            Rod("ReinforcedFishingRod", "Steel-Core Fishing Rod", "Iron-ringed boat rod built for deep ocean fights (+24% speed, +0.16 luck).", ItemMeshShape.ReinforcedFishingRod, ItemTier.Iron, new Color(0.68f, 0.72f, 0.78f), 185f, 0.24f, 0.16f);
            Rod("CarbonFishingRod", "Obsidian-Fiber Rod", "Featherlight high-tension rod (+36% speed, +0.26 luck).", ItemMeshShape.CarbonFishingRod, ItemTier.Obsidian, new Color(0.32f, 0.22f, 0.44f), 260f, 0.36f, 0.26f);
            Rod("CrystalFishingRod", "Abyssal Crystal Rod", "Glowing conduit rod calling rare deep-sea legends (+48% speed, +0.38 luck).", ItemMeshShape.CrystalFishingRod, ItemTier.Obsidian, new Color(0.24f, 0.92f, 0.88f), 360f, 0.48f, 0.38f);

            // 6 Fishing Baits & Lures (auto-consumed on catch for higher rare chance)
            void Bait(string id, string name, string desc, ItemMeshShape shape, ItemTier tier, Color accent, float luckBonus)
            {
                var b = def(id, name, desc, ItemCategory.Consumable, shape, accent, 30);
                b.tier = tier;
                b.toolSpecialty = ToolSpecialtyKind.Bait;
                b.isFishingBait = true;
                b.baitLuckBonus = luckBonus;
            }
            Bait("EarthwormBait", "Earthworm Bait", "Wriggling soil bait auto-used when landing a fish (+0.10 luck).", ItemMeshShape.EarthwormBait, ItemTier.Wood, new Color(0.82f, 0.56f, 0.48f), 0.10f);
            Bait("BerryLure", "Sweet Berry Lure", "Bright coastal berry bobber lure (+0.14 luck).", ItemMeshShape.BerryLure, ItemTier.Wood, new Color(0.86f, 0.22f, 0.28f), 0.14f);
            Bait("ShrimpBait", "Salted Shrimp Bait", "Savory reef shrimp attracting bigger sea fish (+0.20 luck).", ItemMeshShape.ShrimpBait, ItemTier.Stone, new Color(0.96f, 0.54f, 0.34f), 0.20f);
            Bait("GlowWormLure", "Bioluminescent Lure", "Glowing cave-spore lure prized for night fishing (+0.26 luck).", ItemMeshShape.GlowWormLure, ItemTier.Copper, new Color(0.24f, 0.92f, 0.86f), 0.26f);
            Bait("SpinnerLure", "Gilded Spinner Lure", "Flashing gold-and-silver spoon lure (+0.32 luck).", ItemMeshShape.SpinnerLure, ItemTier.Steel, new Color(0.96f, 0.80f, 0.26f), 0.32f);
            Bait("AbyssalCrystalLure", "Abyssal Crystal Lure", "Radiant conduit lure drawing legendary ocean beasts (+0.42 luck).", ItemMeshShape.AbyssalCrystalLure, ItemTier.Obsidian, new Color(0.28f, 0.94f, 0.90f), 0.42f);
        }

        public static void BuildWave3Recipes(
            Dictionary<string, ItemDataSO> items,
            Action<string, string, int, CraftingStationType, (string item, int count)[]> rec)
        {
            // Shears
            rec("205_CopperShears", "CopperShears", 1, CraftingStationType.Workbench, new[] { ("StickBundle", 2), ("CopperIngot", 2), ("PlantString", 1) });
            rec("206_BronzeShears", "BronzeShears", 1, CraftingStationType.Workbench, new[] { ("StickBundle", 2), ("BronzeIngot", 2), ("Twine", 1) });
            rec("207_IronShears", "IronShears", 1, CraftingStationType.Workbench, new[] { ("WoodPlank", 1), ("IronIngot", 2), ("IronNails", 2) });
            rec("208_SteelShears", "SteelShears", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 1), ("SteelIngot", 2), ("IronNails", 2) });
            rec("209_ObsidianShears", "ObsidianShears", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 1), ("Obsidian", 2), ("SteelIngot", 1) });

            // Sickles
            rec("210_FlintSickle", "FlintSickle", 1, CraftingStationType.Hand, new[] { ("StickBundle", 2), ("FlintStone", 3), ("PlantString", 2) });
            rec("211_CopperSickle", "CopperSickle", 1, CraftingStationType.Workbench, new[] { ("WoodPlank", 1), ("CopperIngot", 2), ("Twine", 1) });
            rec("212_BronzeSickle", "BronzeSickle", 1, CraftingStationType.Workbench, new[] { ("WoodPlank", 1), ("BronzeIngot", 2), ("Twine", 1) });
            rec("213_IronSickle", "IronSickle", 1, CraftingStationType.Workbench, new[] { ("WoodPlank", 1), ("IronIngot", 3), ("IronNails", 2) });
            rec("214_SteelSickle", "SteelSickle", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 1), ("SteelIngot", 3), ("IronNails", 2) });
            rec("215_ObsidianSickle", "ObsidianSickle", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 1), ("Obsidian", 2), ("SteelIngot", 2) });

            // Hoes
            rec("216_WoodHoe", "WoodHoe", 1, CraftingStationType.Hand, new[] { ("WoodLog", 1), ("StickBundle", 2) });
            rec("217_FlintHoe", "FlintHoe", 1, CraftingStationType.Hand, new[] { ("StickBundle", 2), ("FlintStone", 2), ("PlantString", 1) });
            rec("218_BronzeHoe", "BronzeHoe", 1, CraftingStationType.Workbench, new[] { ("WoodPlank", 1), ("BronzeIngot", 2), ("Twine", 1) });
            rec("219_IronHoe", "IronHoe", 1, CraftingStationType.Workbench, new[] { ("WoodPlank", 1), ("IronIngot", 2), ("IronNails", 2) });
            rec("220_SteelHoe", "SteelHoe", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 1), ("SteelIngot", 2), ("IronNails", 2) });
            rec("221_ObsidianHoe", "ObsidianHoe", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 1), ("Obsidian", 2), ("SteelIngot", 1) });

            // Hammers
            rec("222_WoodMallet", "WoodMallet", 1, CraftingStationType.Hand, new[] { ("WoodLog", 2), ("StickBundle", 1) });
            rec("223_FlintHammer", "FlintHammer", 1, CraftingStationType.Hand, new[] { ("StickBundle", 2), ("FlintStone", 3), ("PlantString", 2) });
            rec("224_CopperHammer", "CopperHammer", 1, CraftingStationType.Workbench, new[] { ("WoodPlank", 1), ("CopperIngot", 3) });
            rec("225_BronzeHammer", "BronzeHammer", 1, CraftingStationType.Workbench, new[] { ("WoodPlank", 1), ("BronzeIngot", 3) });
            rec("226_SteelHammer", "SteelHammer", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 1), ("SteelIngot", 3), ("IronNails", 2) });
            rec("227_ObsidianHammer", "ObsidianHammer", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 1), ("Obsidian", 3), ("SteelIngot", 1) });

            // Saws
            rec("228_FlintSaw", "FlintSaw", 1, CraftingStationType.Hand, new[] { ("StickBundle", 2), ("FlintStone", 3), ("PlantString", 2) });
            rec("229_CopperSaw", "CopperSaw", 1, CraftingStationType.Workbench, new[] { ("WoodPlank", 1), ("CopperIngot", 2), ("IronNails", 2) });
            rec("230_BronzeSaw", "BronzeSaw", 1, CraftingStationType.Workbench, new[] { ("WoodPlank", 1), ("BronzeIngot", 2), ("IronNails", 2) });
            rec("231_IronSaw", "IronSaw", 1, CraftingStationType.Workbench, new[] { ("WoodPlank", 1), ("IronIngot", 2), ("IronNails", 3) });
            rec("232_SteelSaw", "SteelSaw", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 1), ("SteelIngot", 2), ("IronNails", 4) });
            rec("233_ObsidianSaw", "ObsidianSaw", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 1), ("Obsidian", 2), ("SteelIngot", 2) });

            // Chisels
            rec("234_FlintChisel", "FlintChisel", 1, CraftingStationType.Hand, new[] { ("StickBundle", 1), ("FlintStone", 2), ("PlantString", 1) });
            rec("235_CopperChisel", "CopperChisel", 1, CraftingStationType.Workbench, new[] { ("StickBundle", 1), ("CopperIngot", 2) });
            rec("236_BronzeChisel", "BronzeChisel", 1, CraftingStationType.Workbench, new[] { ("StickBundle", 1), ("BronzeIngot", 2) });
            rec("237_IronChisel", "IronChisel", 1, CraftingStationType.Workbench, new[] { ("WoodPlank", 1), ("IronIngot", 2) });
            rec("238_SteelChisel", "SteelChisel", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 1), ("SteelIngot", 2) });
            rec("239_ObsidianChisel", "ObsidianChisel", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 1), ("Obsidian", 2), ("SteelIngot", 1) });

            // Extended Axes
            rec("240_BronzeAxe", "BronzeAxe", 1, CraftingStationType.Workbench, new[] { ("WoodPlank", 2), ("BronzeIngot", 3), ("Twine", 1) });
            rec("241_SilverAxe", "SilverAxe", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 2), ("SilverIngot", 3), ("IronNails", 2) });
            rec("242_GoldAxe", "GoldAxe", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 2), ("GoldIngot", 3), ("ReinforcedRope", 1) });
            rec("243_ObsidianAxe", "ObsidianAxe", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 2), ("Obsidian", 3), ("SteelIngot", 2) });
            rec("244_CrystalAxe", "CrystalAxe", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 2), ("AncientShard", 2), ("SilverIngot", 2) });

            // Extended Pickaxes
            rec("245_BronzePickaxe", "BronzePickaxe", 1, CraftingStationType.Workbench, new[] { ("WoodPlank", 2), ("BronzeIngot", 3), ("Twine", 1) });
            rec("246_SilverPickaxe", "SilverPickaxe", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 2), ("SilverIngot", 3), ("IronNails", 2) });
            rec("247_GoldPickaxe", "GoldPickaxe", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 2), ("GoldIngot", 3), ("ReinforcedRope", 1) });
            rec("248_ObsidianPickaxe", "ObsidianPickaxe", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 2), ("Obsidian", 3), ("SteelIngot", 2) });
            rec("249_CrystalPickaxe", "CrystalPickaxe", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 2), ("AncientShard", 2), ("SilverIngot", 2) });

            // Upgraded Fishing Rods
            rec("250_BambooFishingRod", "BambooFishingRod", 1, CraftingStationType.Workbench, new[] { ("StickBundle", 4), ("PlantString", 4), ("BronzeIngot", 1) });
            rec("251_ReinforcedFishingRod", "ReinforcedFishingRod", 1, CraftingStationType.Workbench, new[] { ("WoodPlank", 2), ("IronIngot", 2), ("Twine", 3) });
            rec("252_CarbonFishingRod", "CarbonFishingRod", 1, CraftingStationType.Workbench, new[] { ("Obsidian", 2), ("SteelIngot", 2), ("ReinforcedRope", 2) });
            rec("253_CrystalFishingRod", "CrystalFishingRod", 1, CraftingStationType.Workbench, new[] { ("AncientShard", 2), ("GoldIngot", 2), ("ReinforcedRope", 2) });

            // Fishing Baits & Lures
            rec("254_EarthwormBait", "EarthwormBait", 4, CraftingStationType.Hand, new[] { ("SoilClod", 2), ("FreshGrassBlade", 1) });
            rec("255_BerryLure", "BerryLure", 4, CraftingStationType.Hand, new[] { ("WildBerry", 2), ("PlantString", 1) });
            rec("256_ShrimpBait", "ShrimpBait", 4, CraftingStationType.Hand, new[] { ("TigerPrawn", 1), ("SaltCrystal", 1) });
            rec("257_GlowWormLure", "GlowWormLure", 4, CraftingStationType.Workbench, new[] { ("GlowMushroom", 1), ("Twine", 1) });
            rec("258_SpinnerLure", "SpinnerLure", 4, CraftingStationType.Workbench, new[] { ("GoldIngot", 1), ("SilverIngot", 1) });
            rec("259_AbyssalCrystalLure", "AbyssalCrystalLure", 4, CraftingStationType.Workbench, new[] { ("AncientShard", 1), ("EmeraldGem", 1), ("ReinforcedRope", 1) });

            // High-yield plank milling bonus
            rec("260_MilledWoodPlanks", "WoodPlank", 6, CraftingStationType.Workbench, new[] { ("WoodLog", 1), ("PlantString", 1) });
            rec("261_MilledHardwoodPlanks", "HardwoodPlank", 6, CraftingStationType.Workbench, new[] { ("OakLog", 1), ("TreeResin", 1), ("IronNails", 1) });
            rec("262_FiberFromSoilRoots", "PlantFiber", 2, CraftingStationType.Hand, new[] { ("SoilClod", 2), ("FreshGrassBlade", 1) });
        }
    }
}
