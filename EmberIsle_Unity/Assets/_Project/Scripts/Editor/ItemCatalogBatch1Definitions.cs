using System;
using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Editor
{
    public static class ItemCatalogBatch1Definitions
    {
        public static void BuildBatch1Items(
            Dictionary<string, ItemDataSO> dict,
            Func<string, string, string, ItemCategory, ItemMeshShape, Color, int, ItemDataSO> def)
        {
            ItemDataSO TintItem(ItemDataSO so, Color tint, ItemTier tier = ItemTier.Wood, int harvestReq = 0)
            {
                so.tier = tier;
                so.harvestTierRequired = harvestReq;
                so.useVisualTint = true;
                so.visualTint = tint;
                return so;
            }

            // 1. Woods & Forest Byproducts (#34-#41)
            var oak = def("OakLog", "Oak Log", "Dense hardwood oak trunk prized for heavy beams and steel-grade fuel.", ItemCategory.Resource, ItemMeshShape.OakLog, new Color(0.48f, 0.31f, 0.18f), 20);
            oak.isCampfireFuel = true; oak.fuelBurnSeconds = 45f; oak.tier = ItemTier.Stone;

            var birch = TintItem(def("BirchLog", "Birch Log", "Pale silver-barked timber that planes into smooth furniture planks.", ItemCategory.Resource, ItemMeshShape.BirchLog, new Color(0.84f, 0.80f, 0.72f), 20), new Color(0.86f, 0.83f, 0.76f), ItemTier.Stone);
            birch.isCampfireFuel = true; birch.fuelBurnSeconds = 30f;

            var cedar = TintItem(def("CedarLog", "Cedar Log", "Aromatic red cedar naturally resistant to coastal rot.", ItemCategory.Resource, ItemMeshShape.CedarLog, new Color(0.68f, 0.32f, 0.22f), 20), new Color(0.72f, 0.35f, 0.24f), ItemTier.Stone);
            cedar.isCampfireFuel = true; cedar.fuelBurnSeconds = 40f;

            var drift = TintItem(def("Driftwood", "Driftwood", "Salt-bleached coastal timber washed ashore around Shipwreck Reef.", ItemCategory.Resource, ItemMeshShape.Driftwood, new Color(0.64f, 0.60f, 0.54f), 25), new Color(0.70f, 0.66f, 0.60f));
            drift.isCampfireFuel = true; drift.fuelBurnSeconds = 20f;

            var charcoal = def("Charcoal", "Charcoal", "High-heat kiln carbon required to smelt copper, bronze, and steel.", ItemCategory.Resource, ItemMeshShape.Charcoal, new Color(0.18f, 0.18f, 0.20f), 30);
            charcoal.isCampfireFuel = true; charcoal.fuelBurnSeconds = 75f;

            var resin = TintItem(def("TreeResin", "Pine Resin", "Sticky golden sap used in torches, composite bows, and waterproofing.", ItemCategory.Resource, ItemMeshShape.TreeResin, new Color(0.92f, 0.64f, 0.18f), 25), new Color(0.94f, 0.64f, 0.16f));

            def("WoodPlank", "Wood Plank", "Milled timber board for tidy walls, chests, and workbenches.", ItemCategory.Resource, ItemMeshShape.WoodPlank, new Color(0.68f, 0.48f, 0.28f), 30);
            TintItem(def("HardwoodPlank", "Hardwood Plank", "Reinforced oak-cedar joinery board for heavy defenses.", ItemCategory.Resource, ItemMeshShape.HardwoodPlank, new Color(0.48f, 0.28f, 0.18f), 30), new Color(0.56f, 0.36f, 0.24f), ItemTier.Copper);

            // 2. Stones, Ores, Minerals & Gems (#42-#57)
            def("Cobblestone", "Cobblestone", "Fractured quarry stone for foundations and smelters.", ItemCategory.Resource, ItemMeshShape.Cobblestone, new Color(0.52f, 0.54f, 0.58f), 30);
            TintItem(def("Limestone", "Limestone", "Pale sedimentary stone rich in lime for mortar and stone brick.", ItemCategory.Resource, ItemMeshShape.Limestone, new Color(0.78f, 0.76f, 0.68f), 30), new Color(0.84f, 0.82f, 0.74f));
            TintItem(def("Granite", "Granite", "Dense speckled highland granite resistant to heavy impacts.", ItemCategory.Resource, ItemMeshShape.Granite, new Color(0.62f, 0.58f, 0.56f), 25), new Color(0.70f, 0.64f, 0.62f), ItemTier.Copper);
            def("Basalt", "Basalt", "Hexagonal dark volcanic stone from Ashen Caldera.", ItemCategory.Resource, ItemMeshShape.Basalt, new Color(0.24f, 0.25f, 0.28f), 25).tier = ItemTier.Copper;
            def("Obsidian", "Obsidian", "Razor-sharp volcanic glass mined at the edge of caldera magma.", ItemCategory.Resource, ItemMeshShape.Obsidian, new Color(0.18f, 0.12f, 0.26f), 20).tier = ItemTier.Obsidian;
            TintItem(def("Clay", "Wet Clay", "Moldable riverbank clay fired into bricks, tiles, and jars.", ItemCategory.Resource, ItemMeshShape.Clay, new Color(0.66f, 0.44f, 0.34f), 30), new Color(0.70f, 0.46f, 0.34f));
            TintItem(def("SandPile", "Silica Sand", "Fine coastal quartz sand smelted into clear glass panes and bottles.", ItemCategory.Resource, ItemMeshShape.SandPile, new Color(0.82f, 0.76f, 0.60f), 30), new Color(0.85f, 0.78f, 0.62f));

            var coal = def("Coal", "Coal", "Fossil carbon vein yielding intense furnace heat (+90s burn).", ItemCategory.Resource, ItemMeshShape.Coal, new Color(0.15f, 0.15f, 0.17f), 30);
            coal.isCampfireFuel = true; coal.fuelBurnSeconds = 90f; coal.tier = ItemTier.Stone;

            def("CopperOre", "Copper Ore", "Green-flecked raw copper mineral node for bronze-age tools.", ItemCategory.Resource, ItemMeshShape.CopperOre, new Color(0.78f, 0.45f, 0.28f), 25).tier = ItemTier.Stone;
            def("SilverOre", "Silver Ore", "Precious silver ore veins hidden inside Signal Cliffs rock.", ItemCategory.Resource, ItemMeshShape.SilverOre, new Color(0.74f, 0.78f, 0.84f), 20).tier = ItemTier.Iron;
            def("GoldOre", "Gold Ore", "Rare glinting gold ore embedded in highland granite.", ItemCategory.Resource, ItemMeshShape.GoldOre, new Color(0.95f, 0.76f, 0.22f), 20).tier = ItemTier.Iron;
            TintItem(def("Sulfur", "Sulfur", "Brimstone crystal from caldera vents used in fire arrows and powder.", ItemCategory.Resource, ItemMeshShape.Sulfur, new Color(0.92f, 0.84f, 0.22f), 25), new Color(0.95f, 0.88f, 0.22f), ItemTier.Copper);
            TintItem(def("SaltCrystal", "Sea Salt Crystal", "Crystallized coastal salt for seasoning dishes and curing hides.", ItemCategory.Resource, ItemMeshShape.SaltCrystal, new Color(0.92f, 0.94f, 0.98f), 30), new Color(0.95f, 0.97f, 1.0f));
            TintItem(def("Quartz", "Raw Quartz", "Translucent hexagonal prism used in relays and talismans.", ItemCategory.Resource, ItemMeshShape.Quartz, new Color(0.88f, 0.90f, 0.95f), 20), new Color(0.92f, 0.93f, 0.98f), ItemTier.Copper);
            TintItem(def("EmeraldGem", "Emerald Gem", "Deep lagoon-green gemstone prized for high-tier charms.", ItemCategory.Resource, ItemMeshShape.EmeraldGem, new Color(0.16f, 0.82f, 0.46f), 10), new Color(0.18f, 0.86f, 0.48f), ItemTier.Iron);
            TintItem(def("RubyGem", "Ruby Gem", "Fiery crimson caldera jewel radiating Ember resonance.", ItemCategory.Resource, ItemMeshShape.RubyGem, new Color(0.90f, 0.18f, 0.26f), 10), new Color(0.94f, 0.20f, 0.28f), ItemTier.Steel);

            // 3. Smelted Ingots & Fasteners (#58-#63)
            def("CopperIngot", "Copper Ingot", "Refined copper bar for early metal axes, pickaxes, and hoes.", ItemCategory.Resource, ItemMeshShape.CopperIngot, new Color(0.84f, 0.48f, 0.28f), 25).tier = ItemTier.Copper;
            def("BronzeIngot", "Bronze Ingot", "Hardened copper-iron alloy resisting edge chips.", ItemCategory.Resource, ItemMeshShape.BronzeIngot, new Color(0.76f, 0.58f, 0.30f), 25).tier = ItemTier.Copper;
            def("SteelIngot", "Steel Ingot", "Coal-tempered high-carbon steel for master weapons and armor.", ItemCategory.Resource, ItemMeshShape.SteelIngot, new Color(0.72f, 0.76f, 0.82f), 20).tier = ItemTier.Steel;
            def("SilverIngot", "Silver Ingot", "Purified silver bar for shadow wards and precision coils.", ItemCategory.Resource, ItemMeshShape.SilverIngot, new Color(0.84f, 0.88f, 0.94f), 20).tier = ItemTier.Iron;
            def("GoldIngot", "Gold Ingot", "Pure gold bullion for high-conductivity relics and trims.", ItemCategory.Resource, ItemMeshShape.GoldIngot, new Color(0.98f, 0.80f, 0.24f), 20).tier = ItemTier.Iron;
            def("IronNails", "Iron Nails", "Box of forged iron nails required for heavy carpentry.", ItemCategory.Resource, ItemMeshShape.IronNails, new Color(0.56f, 0.60f, 0.66f), 50).tier = ItemTier.Iron;

            // 4. Tiered Tools & Weapons (#64-#83)
            void Tool(string id, string name, string desc, ItemCategory cat, ItemMeshShape shape, Color accent, ItemTier tier, float dmg, float treeMult, float rockMult, float dur, float cd = 0.40f, ToolSpecialtyKind specialty = ToolSpecialtyKind.None)
            {
                var so = def(id, name, desc, cat, shape, accent, 1);
                so.tier = tier;
                so.hasDurability = true;
                so.maxDurability = dur;
                so.attackDamage = dmg;
                so.treeDamageMultiplier = treeMult;
                so.rockDamageMultiplier = rockMult;
                so.useCooldown = cd;
                so.toolSpecialty = specialty;
            }

            Tool("CopperAxe", "Copper Axe", "Clean copper felling axe (+3.0x trees, 24 dmg).", ItemCategory.Tool, ItemMeshShape.CopperAxe, new Color(0.84f, 0.48f, 0.28f), ItemTier.Copper, 24f, 3.0f, 1.0f, 160f, 0.40f, ToolSpecialtyKind.Axe);
            Tool("IronAxe", "Iron Axe", "Forged iron woodcutting axe (+3.8x trees, 30 dmg).", ItemCategory.Tool, ItemMeshShape.IronAxe, new Color(0.68f, 0.72f, 0.78f), ItemTier.Iron, 30f, 3.8f, 1.1f, 240f, 0.38f, ToolSpecialtyKind.Axe);
            Tool("SteelAxe", "Steel Axe", "Razor steel forestry axe (+4.8x trees, 38 dmg).", ItemCategory.Tool, ItemMeshShape.SteelAxe, new Color(0.76f, 0.82f, 0.90f), ItemTier.Steel, 38f, 4.8f, 1.2f, 360f, 0.36f, ToolSpecialtyKind.Axe);

            Tool("CopperPickaxe", "Copper Pickaxe", "Copper mining pick (+3.0x stone/ore, 20 dmg).", ItemCategory.Tool, ItemMeshShape.CopperPickaxe, new Color(0.84f, 0.48f, 0.28f), ItemTier.Copper, 20f, 1.0f, 3.0f, 160f, 0.44f, ToolSpecialtyKind.Pickaxe);
            Tool("IronPickaxe", "Iron Pickaxe", "Heavy iron pickaxe (+3.8x ore/granite, 26 dmg).", ItemCategory.Tool, ItemMeshShape.IronPickaxe, new Color(0.68f, 0.72f, 0.78f), ItemTier.Iron, 26f, 1.0f, 3.8f, 240f, 0.42f, ToolSpecialtyKind.Pickaxe);
            Tool("SteelPickaxe", "Steel Pickaxe", "Hardened steel pickaxe (+5.0x obsidian/ores, 34 dmg).", ItemCategory.Tool, ItemMeshShape.SteelPickaxe, new Color(0.76f, 0.82f, 0.90f), ItemTier.Steel, 34f, 1.0f, 5.0f, 360f, 0.40f, ToolSpecialtyKind.Pickaxe);

            Tool("FlintKnife", "Flint Knife", "Fast skinning & carving blade (20 dmg, rapid swing).", ItemCategory.Weapon, ItemMeshShape.FlintKnife, new Color(0.50f, 0.54f, 0.60f), ItemTier.Stone, 20f, 1.2f, 1.0f, 95f, 0.26f);
            Tool("CopperSword", "Copper Sword", "Balanced bronze-age short sword (30 dmg).", ItemCategory.Weapon, ItemMeshShape.CopperSword, new Color(0.86f, 0.50f, 0.30f), ItemTier.Copper, 30f, 1.2f, 1.0f, 180f, 0.32f);
            Tool("IronSword", "Iron Sword", "Forged broadsword for night defense (40 dmg).", ItemCategory.Weapon, ItemMeshShape.IronSword, new Color(0.72f, 0.76f, 0.82f), ItemTier.Iron, 40f, 1.3f, 1.0f, 260f, 0.32f);
            Tool("SteelMachete", "Steel Machete", "Wicked bush-clearing blade & Blood Moon slicer (48 dmg).", ItemCategory.Weapon, ItemMeshShape.SteelMachete, new Color(0.78f, 0.84f, 0.90f), ItemTier.Steel, 48f, 2.2f, 1.0f, 340f, 0.28f);

            Tool("WoodSpear", "Hardened Wood Spear", "Long-reach wooden thrusting spear (24 dmg).", ItemCategory.Weapon, ItemMeshShape.WoodSpear, new Color(0.60f, 0.42f, 0.24f), ItemTier.Wood, 24f, 1.0f, 1.0f, 100f, 0.38f);
            Tool("IronSpear", "Iron-Tipped Spear", "Armor-piercing iron spear (38 dmg).", ItemCategory.Weapon, ItemMeshShape.IronSpear, new Color(0.68f, 0.72f, 0.78f), ItemTier.Iron, 38f, 1.0f, 1.0f, 240f, 0.36f);
            Tool("ObsidianSpear", "Obsidian Spear", "Volcanic glass spear carving deep into Shadow Stalkers (56 dmg).", ItemCategory.Weapon, ItemMeshShape.ObsidianSpear, new Color(0.42f, 0.24f, 0.62f), ItemTier.Obsidian, 56f, 1.0f, 1.0f, 320f, 0.35f);

            var hoe = def("CopperHoe", "Copper Garden Hoe", "Durable garden hoe that waters & tends soil cleanly.", ItemCategory.Tool, ItemMeshShape.CopperHoe, new Color(0.84f, 0.48f, 0.28f), 1);
            hoe.tier = ItemTier.Copper; hoe.toolSpecialty = ToolSpecialtyKind.Hoe; hoe.hasDurability = true; hoe.maxDurability = 140f; hoe.attackDamage = 14f;

            var shovel = def("IronShovel", "Iron Shovel", "Heavy iron spade for digging soil, sand, mud & gravel layers.", ItemCategory.Tool, ItemMeshShape.IronShovel, new Color(0.64f, 0.68f, 0.74f), 1);
            shovel.tier = ItemTier.Iron; shovel.toolSpecialty = ToolSpecialtyKind.Shovel; shovel.soilDigMultiplier = 1.6f; shovel.hasDurability = true; shovel.maxDurability = 200f; shovel.attackDamage = 16f;

            var hammer = def("RepairHammer", "Steel Repair Hammer", "Master builder mallet for constructing & reinforcing bases.", ItemCategory.Tool, ItemMeshShape.RepairHammer, new Color(0.76f, 0.80f, 0.86f), 1);
            hammer.tier = ItemTier.Steel; hammer.toolSpecialty = ToolSpecialtyKind.Hammer; hammer.hasDurability = true; hammer.maxDurability = 280f; hammer.attackDamage = 22f;

            var cBow = def("CompositeBow", "Composite Recurve Bow", "Resin-and-steel laminated bow firing high-velocity arrows (46 dmg).", ItemCategory.Weapon, ItemMeshShape.CompositeBow, new Color(0.56f, 0.66f, 0.78f), 1);
            cBow.tier = ItemTier.Steel; cBow.hasDurability = true; cBow.maxDurability = 260f; cBow.attackDamage = 46f; cBow.isRangedWeapon = true; cBow.ammoItem = dict["WoodArrow"]; cBow.useCooldown = 0.42f;

            def("IronArrow", "Iron-Tipped Arrow", "High-penetration forged iron arrow (+10 bonus bow damage).", ItemCategory.Ammo, ItemMeshShape.IronArrow, new Color(0.72f, 0.76f, 0.82f), 30).attackDamage = 42f;
            def("SteelArrow", "Steel Broadhead Arrow", "Heavy razor steel arrow slicing through armor.", ItemCategory.Ammo, ItemMeshShape.SteelArrow, new Color(0.80f, 0.86f, 0.94f), 30).attackDamage = 52f;
            var fArrow = def("FireArrow", "Sulfur Fire Arrow", "Sulfur-and-resin incendiary arrow sparking bright ember trails.", ItemCategory.Ammo, ItemMeshShape.FireArrow, new Color(1.0f, 0.48f, 0.14f), 30);
            fArrow.attackDamage = 48f; fArrow.warmthAura = 2.5f; fArrow.repelsShadowStalkers = true;
        }

        public static void BuildBatch1Recipes(
            Dictionary<string, ItemDataSO> items,
            Action<string, string, int, CraftingStationType, (string item, int count)[]> rec)
        {
            rec("23_WoodPlank", "WoodPlank", 4, CraftingStationType.Hand, new[] { ("WoodLog", 1) });
            rec("24_HardwoodPlank", "HardwoodPlank", 4, CraftingStationType.Workbench, new[] { ("OakLog", 1), ("TreeResin", 1) });
            rec("25_CharcoalBurn", "Charcoal", 2, CraftingStationType.Campfire, new[] { ("WoodLog", 2) });
            rec("26_ResinExtract", "TreeResin", 2, CraftingStationType.Campfire, new[] { ("CedarLog", 1) });
            rec("27_CopperIngot", "CopperIngot", 1, CraftingStationType.Smelter, new[] { ("CopperOre", 1), ("Charcoal", 1) });
            rec("28_BronzeIngot", "BronzeIngot", 2, CraftingStationType.Smelter, new[] { ("CopperIngot", 1), ("IronIngot", 1) });
            rec("29_SteelIngot", "SteelIngot", 1, CraftingStationType.Smelter, new[] { ("IronIngot", 1), ("Coal", 2) });
            rec("30_SilverIngot", "SilverIngot", 1, CraftingStationType.Smelter, new[] { ("SilverOre", 1), ("Charcoal", 1) });
            rec("31_GoldIngot", "GoldIngot", 1, CraftingStationType.Smelter, new[] { ("GoldOre", 1), ("Charcoal", 1) });
            rec("32_IronNails", "IronNails", 10, CraftingStationType.Workbench, new[] { ("IronIngot", 1) });

            rec("33_FlintKnife", "FlintKnife", 1, CraftingStationType.Hand, new[] { ("StickBundle", 1), ("FlintStone", 1) });
            rec("34_WoodSpear", "WoodSpear", 1, CraftingStationType.Hand, new[] { ("WoodLog", 1), ("StickBundle", 2), ("FlintStone", 1) });
            rec("35_CopperAxe", "CopperAxe", 1, CraftingStationType.Workbench, new[] { ("WoodLog", 1), ("CopperIngot", 2), ("PlantFiber", 2) });
            rec("36_CopperPickaxe", "CopperPickaxe", 1, CraftingStationType.Workbench, new[] { ("WoodLog", 1), ("CopperIngot", 3), ("PlantFiber", 2) });
            rec("37_CopperSword", "CopperSword", 1, CraftingStationType.Workbench, new[] { ("StickBundle", 1), ("CopperIngot", 2), ("BronzeIngot", 1) });
            rec("38_CopperHoe", "CopperHoe", 1, CraftingStationType.Workbench, new[] { ("WoodLog", 1), ("CopperIngot", 2) });

            rec("39_IronAxe", "IronAxe", 1, CraftingStationType.Workbench, new[] { ("WoodPlank", 2), ("IronIngot", 3), ("PlantFiber", 2) });
            rec("40_IronPickaxe", "IronPickaxe", 1, CraftingStationType.Workbench, new[] { ("WoodPlank", 2), ("IronIngot", 3), ("IronNails", 2) });
            rec("41_IronSword", "IronSword", 1, CraftingStationType.Workbench, new[] { ("StickBundle", 1), ("IronIngot", 3), ("BronzeIngot", 1) });
            rec("42_IronSpear", "IronSpear", 1, CraftingStationType.Workbench, new[] { ("WoodLog", 1), ("IronIngot", 2), ("PlantFiber", 2) });
            rec("43_IronShovel", "IronShovel", 1, CraftingStationType.Workbench, new[] { ("WoodPlank", 2), ("IronIngot", 2) });

            rec("44_SteelAxe", "SteelAxe", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 2), ("SteelIngot", 3), ("IronNails", 4) });
            rec("45_SteelPickaxe", "SteelPickaxe", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 2), ("SteelIngot", 3), ("IronNails", 4) });
            rec("46_SteelMachete", "SteelMachete", 1, CraftingStationType.Workbench, new[] { ("SteelIngot", 2), ("TreeResin", 1), ("PlantFiber", 2) });
            rec("47_RepairHammer", "RepairHammer", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 1), ("SteelIngot", 2), ("IronNails", 4) });
            rec("48_CompositeBow", "CompositeBow", 1, CraftingStationType.Workbench, new[] { ("HardwoodPlank", 2), ("SteelIngot", 1), ("TreeResin", 2), ("PlantFiber", 4) });

            rec("49_ObsidianSpear", "ObsidianSpear", 1, CraftingStationType.Workbench, new[] { ("OakLog", 1), ("Obsidian", 2), ("SteelIngot", 1) });
            rec("50_IronArrow", "IronArrow", 8, CraftingStationType.Workbench, new[] { ("StickBundle", 2), ("IronIngot", 1), ("PlantFiber", 2) });
            rec("51_SteelArrow", "SteelArrow", 8, CraftingStationType.Workbench, new[] { ("StickBundle", 2), ("SteelIngot", 1), ("TreeResin", 1) });
            rec("52_FireArrow", "FireArrow", 6, CraftingStationType.Campfire, new[] { ("WoodArrow", 6), ("Sulfur", 2), ("TreeResin", 2) });
            rec("53_GoldQuartzRelay", "RadioBattery", 1, CraftingStationType.Workbench, new[] { ("GoldIngot", 1), ("CopperIngot", 2), ("Quartz", 2) });
            rec("54_EmeraldTalismanShard", "AncientShard", 1, CraftingStationType.Smelter, new[] { ("EmeraldGem", 1), ("RubyGem", 1), ("SilverIngot", 1) });
        }
    }
}
