using System;
using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;
using EmberIsle.Gameplay;

namespace EmberIsle.Editor
{
    public static class ItemCatalogBatch2Definitions
    {
        public static void BuildBatch2Items(
            Dictionary<string, ItemDataSO> dict,
            Func<string, string, string, ItemCategory, ItemMeshShape, Color, int, ItemDataSO> def)
        {
            ItemDataSO Seed(string id, string name, string desc, ItemMeshShape shape, Color accent)
            {
                var so = def(id, name, desc, ItemCategory.Farming, shape, accent, 30);
                so.isCropSeed = true;
                return so;
            }

            ItemDataSO Food(string id, string name, string desc, ItemMeshShape shape, Color accent, float hp, float stam, float dur, int stack = 20, float thirst = 0f, float warmth = 0f)
            {
                var so = def(id, name, desc, ItemCategory.Food, shape, accent, stack);
                so.isFood = true;
                so.nutritionBonusHp = hp;
                so.nutritionBonusStamina = stam;
                so.nutritionDurationSeconds = dur;
                so.instantThirstRestore = thirst;
                so.instantWarmthRestore = warmth;
                return so;
            }

            // A. Seeds (12) — #84..#95
            Seed("TurnipSeed", "Turnip Seeds", "Fast-growing hardy coastal turnip seeds for a Crop Plot.", ItemMeshShape.TurnipSeed, new Color(0.68f, 0.36f, 0.78f));
            Seed("CarrotSeed", "Carrot Seeds", "Crisp sweet highland carrot seeds for a Crop Plot.", ItemMeshShape.CarrotSeed, new Color(0.95f, 0.52f, 0.16f));
            Seed("PotatoSeed", "Seed Potatoes", "Hearty earth-tuber starters ready for roasted campfire meals.", ItemMeshShape.PotatoSeed, new Color(0.66f, 0.48f, 0.30f));
            Seed("TomatoSeed", "Tomato Seeds", "Juicy red vine tomato seeds thriving in irrigated beds.", ItemMeshShape.TomatoSeed, new Color(0.90f, 0.24f, 0.22f));
            Seed("CornSeed", "Corn Kernels", "Tall golden maize kernels yielding versatile cobs.", ItemMeshShape.CornSeed, new Color(0.96f, 0.80f, 0.20f));
            Seed("WheatSeed", "Wheat Seeds", "Golden grain stalks harvested for flour and cordage.", ItemMeshShape.WheatSeed, new Color(0.86f, 0.72f, 0.34f));
            Seed("CabbageSeed", "Cabbage Seeds", "Dense leafy green cabbage seeds for hearty stews.", ItemMeshShape.CabbageSeed, new Color(0.42f, 0.78f, 0.34f));
            Seed("PumpkinSeed", "Pumpkin Seeds", "Broad trailing vine seeds producing rich autumn pumpkins.", ItemMeshShape.PumpkinSeed, new Color(0.92f, 0.46f, 0.14f));
            Seed("StrawberrySeed", "Strawberry Seeds", "Fragrant coastal berry runners bursting with stamina.", ItemMeshShape.StrawberrySeed, new Color(0.94f, 0.24f, 0.36f));
            Seed("OnionSeed", "Onion Sets", "Savory copper-skinned bulbs that elevate soups and stews.", ItemMeshShape.OnionSeed, new Color(0.80f, 0.50f, 0.26f));
            Seed("GarlicSeed", "Garlic Cloves", "Pungent aromatic cloves thriving alongside herb rows.", ItemMeshShape.GarlicSeed, new Color(0.92f, 0.90f, 0.82f));
            Seed("ChiliPepperSeed", "Chili Pepper Seeds", "Fiery caldera-loving pepper seeds that warm the blood.", ItemMeshShape.ChiliPepperSeed, new Color(0.92f, 0.18f, 0.16f));

            // B. Crops (12) — #96..#107
            Food("Turnip", "White-Top Turnip", "Mild earthy root (+16 MaxHP, +22 MaxStam, +6 Thirst).", ItemMeshShape.Turnip, new Color(0.76f, 0.54f, 0.84f), 16f, 22f, 150f, 20, 6f);
            Food("Carrot", "Sweet Carrot", "Crisp orange root rich in stamina (+18 MaxHP, +26 MaxStam, +8 Thirst).", ItemMeshShape.Carrot, new Color(0.95f, 0.52f, 0.16f), 18f, 26f, 165f, 20, 8f);
            var potato = Food("Potato", "Russet Potato", "Earthy tuber. Bake over a Campfire for extra nutrition (+22 MaxHP, +24 MaxStam).", ItemMeshShape.Potato, new Color(0.64f, 0.46f, 0.28f), 22f, 24f, 170f, 20);
            Food("Tomato", "Vine Tomato", "Hydrating red tomatoes (+16 MaxHP, +20 MaxStam, +14 Thirst).", ItemMeshShape.Tomato, new Color(0.90f, 0.22f, 0.20f), 16f, 20f, 150f, 20, 14f);
            var corn = Food("Corn", "Sweet Corn Cob", "Fresh golden maize cob; roast on Campfire for higher warmth.", ItemMeshShape.Corn, new Color(0.96f, 0.82f, 0.22f), 24f, 28f, 180f, 20, 6f);
            var wheat = def("Wheat", "Golden Wheat Sheaf", "Sun-dried grain stalks milled into Wheat Flour or braided into fiber.", ItemCategory.Resource, ItemMeshShape.Wheat, new Color(0.88f, 0.74f, 0.34f), 30);
            wheat.isCampfireFuel = true;
            wheat.fuelBurnSeconds = 12f;
            Food("Cabbage", "Green Cabbage", "Layered crunchy cabbage head (+26 MaxHP, +22 MaxStam, +12 Thirst).", ItemMeshShape.Cabbage, new Color(0.40f, 0.76f, 0.32f), 26f, 22f, 185f, 20, 12f);
            Food("Pumpkin", "Harvest Pumpkin", "Heavy golden pumpkin (+34 MaxHP, +28 MaxStam, +10 Thirst).", ItemMeshShape.Pumpkin, new Color(0.94f, 0.48f, 0.14f), 34f, 28f, 220f, 10, 10f);
            Food("Strawberry", "Wild Strawberries", "Sweet ruby berries (+18 MaxHP, +34 MaxStam, +16 Thirst).", ItemMeshShape.Strawberry, new Color(0.92f, 0.22f, 0.34f), 18f, 34f, 175f, 20, 16f);
            Food("Onion", "Copper Onion", "Crisp savory bulb for soups (+16 MaxHP, +24 MaxStam, +8 Warmth).", ItemMeshShape.Onion, new Color(0.82f, 0.50f, 0.26f), 16f, 24f, 160f, 20, 0f, 8f);
            Food("Garlic", "Wild Garlic Bulb", "Aromatic cloves warming against mist (+15 MaxHP, +20 MaxStam, +12 Warmth).", ItemMeshShape.Garlic, new Color(0.92f, 0.90f, 0.84f), 15f, 20f, 150f, 20, 0f, 12f);
            Food("ChiliPepper", "Island Chili Pepper", "Blistering red chilies driving away night chill (+14 MaxHP, +28 MaxStam, +24 Warmth).", ItemMeshShape.ChiliPepper, new Color(0.94f, 0.18f, 0.16f), 14f, 28f, 165f, 20, 0f, 24f);

            // C. Orchard Fruits & Nuts (8) — #108..#115
            Food("RedApple", "Orchard Red Apple", "Crisp forest-edge apple (+20 MaxHP, +26 MaxStam, +14 Thirst).", ItemMeshShape.RedApple, new Color(0.88f, 0.18f, 0.18f), 20f, 26f, 170f, 20, 14f);
            Food("GreenPear", "Crisp Green Pear", "Juicy pale-green pear (+18 MaxHP, +28 MaxStam, +16 Thirst).", ItemMeshShape.GreenPear, new Color(0.56f, 0.82f, 0.28f), 18f, 28f, 170f, 20, 16f);
            Food("IslandPeach", "Island Peach", "Velvet-skinned golden peach (+22 MaxHP, +30 MaxStam, +18 Thirst).", ItemMeshShape.IslandPeach, new Color(0.96f, 0.58f, 0.42f), 22f, 30f, 180f, 20, 18f);
            Food("GoldenLemon", "Golden Lemon", "Zesty citrus restoring stamina and thirst (+12 MaxHP, +32 MaxStam, +20 Thirst).", ItemMeshShape.GoldenLemon, new Color(0.96f, 0.84f, 0.18f), 12f, 32f, 160f, 20, 20f);
            Food("WildOrange", "Wild Coastal Orange", "Sweet sun-ripened orange (+16 MaxHP, +30 MaxStam, +22 Thirst).", ItemMeshShape.WildOrange, new Color(0.96f, 0.50f, 0.12f), 16f, 30f, 170f, 20, 22f);
            Food("Coconut", "Cracked Coconut", "Rich meat and cool coconut milk (+24 MaxHP, +26 MaxStam, +28 Thirst).", ItemMeshShape.Coconut, new Color(0.58f, 0.40f, 0.24f), 24f, 26f, 190f, 12, 28f);
            Food("IslandBanana", "Island Bananas", "High-energy tropical bunch (+18 MaxHP, +36 MaxStam, +8 Thirst).", ItemMeshShape.IslandBanana, new Color(0.96f, 0.84f, 0.22f), 18f, 36f, 180f, 20, 8f);
            var acorn = Food("WildAcorn", "Roasted Wild Acorns", "Foraged pine-oak nuts; can also burn as tinder (+14 MaxHP, +18 MaxStam).", ItemMeshShape.WildAcorn, new Color(0.60f, 0.40f, 0.24f), 14f, 18f, 140f, 30);
            acorn.isCampfireFuel = true;
            acorn.fuelBurnSeconds = 15f;

            // D. Flowers (6) — #116..#121
            def("Sunflower", "Island Sunflower", "Radiant golden bloom pressed for lamp oil and resin.", ItemCategory.Farming, ItemMeshShape.Sunflower, new Color(0.98f, 0.78f, 0.16f), 20);
            def("WildLavender", "Wild Lavender", "Soothing purple spikes used in antiseptic field wraps.", ItemCategory.Farming, ItemMeshShape.WildLavender, new Color(0.62f, 0.40f, 0.86f), 20);
            def("CrimsonRose", "Crimson Rose", "Thorny coastal rose steeped into restorative tonics.", ItemCategory.Farming, ItemMeshShape.CrimsonRose, new Color(0.88f, 0.16f, 0.26f), 20);
            def("CoastalDaisy", "Coastal Daisy", "Bright white meadow blossoms cheering castaway camps.", ItemCategory.Farming, ItemMeshShape.CoastalDaisy, new Color(0.96f, 0.94f, 0.88f), 25);
            def("GoldenMarigold", "Golden Marigold", "Warm saffron blooms prized for poultices.", ItemCategory.Farming, ItemMeshShape.GoldenMarigold, new Color(0.96f, 0.60f, 0.16f), 20);
            def("NightLotus", "Bioluminescent Night Lotus", "Rare lagoon blossom resonating softly with Conduit energy.", ItemCategory.Farming, ItemMeshShape.NightLotus, new Color(0.94f, 0.56f, 0.76f), 15);

            // E. Herbs & Honeycomb (6) — #122..#127
            def("WildMint", "Wild Mint Sprig", "Cool aromatic leaves refreshing herbal teas and soups.", ItemCategory.Farming, ItemMeshShape.WildMint, new Color(0.30f, 0.78f, 0.46f), 25);
            def("Chamomile", "Chamomile Blossoms", "Delicate golden-centered flowers brewed into calming tea.", ItemCategory.Farming, ItemMeshShape.Chamomile, new Color(0.96f, 0.88f, 0.56f), 25);
            def("AloeVera", "Aloe Vera Rosette", "Cooling succulent leaves for soothing burn and wound salves.", ItemCategory.Farming, ItemMeshShape.AloeVera, new Color(0.46f, 0.72f, 0.52f), 20);
            def("SilverSage", "Silver Sage Bundle", "Aromatic gray-green sage for salves and Conduit incense.", ItemCategory.Farming, ItemMeshShape.SilverSage, new Color(0.60f, 0.72f, 0.62f), 20);
            def("GingerRoot", "Knobby Ginger Root", "Spicy golden rhizome adding fiery warmth to island brews.", ItemCategory.Farming, ItemMeshShape.GingerRoot, new Color(0.84f, 0.64f, 0.34f), 25);
            var honey = Food("WildHoneycomb", "Wild Honeycomb", "Raw golden honeycomb brimming with natural sugar (+24 MaxHP, +34 MaxStam, +10 HP).", ItemMeshShape.WildHoneycomb, new Color(0.98f, 0.74f, 0.16f), 24f, 34f, 200f, 15, 10f);
            honey.instantHpRestore = 10f;

            // F. Processed Foods, Tea & Salve (6) — #128..#133
            def("WheatFlour", "Sack of Wheat Flour", "Stone-milled flour ready for future bakery & hearty recipes.", ItemCategory.Resource, ItemMeshShape.WheatFlour, new Color(0.94f, 0.90f, 0.78f), 30);
            var bakedPotato = Food("BakedPotato", "Campfire Baked Potato", "Fluffy herb-topped potato (+36 MaxHP, +32 MaxStam, +15 Warmth).", ItemMeshShape.BakedPotato, new Color(0.74f, 0.54f, 0.30f), 36f, 32f, 210f, 15, 0f, 15f);
            var roastedCorn = Food("RoastedCorn", "Charred Roasted Corn", "Sweet fire-blistered maize skewer (+34 MaxHP, +38 MaxStam, +14 Warmth).", ItemMeshShape.RoastedCorn, new Color(0.94f, 0.68f, 0.20f), 34f, 38f, 210f, 15, 0f, 14f);
            Food("PumpkinSoup", "Creamy Pumpkin Soup", "Rich hearth bisque (+62 MaxHP, +48 MaxStam, +26 Thirst, +32 Warmth).", ItemMeshShape.PumpkinSoup, new Color(0.95f, 0.52f, 0.14f), 62f, 48f, 300f, 5, 26f, 32f);

            var tea = def("ChamomileTea", "Chamomile Herbal Tea", "Steaming floral infusion restoring +20 HP, +38 Thirst, and +28 Warmth.", ItemCategory.Consumable, ItemMeshShape.ChamomileTea, new Color(0.96f, 0.76f, 0.24f), 10);
            tea.instantHpRestore = 20f;
            tea.instantThirstRestore = 38f;
            tea.instantWarmthRestore = 28f;

            var salve = def("AloeSalve", "Soothing Aloe Salve", "Thick botanical balm healing +55 HP and soothing +8 Warmth.", ItemCategory.Consumable, ItemMeshShape.AloeSalve, new Color(0.44f, 0.78f, 0.56f), 10);
            salve.instantHpRestore = 55f;
            salve.instantWarmthRestore = 8f;

            // Wire cookable links cleanly
            potato.isCookable = true;
            potato.cookSeconds = 11f;
            potato.cookedOutput = bakedPotato;
            potato.burntOutput = dict["BurntMeat"];

            corn.isCookable = true;
            corn.cookSeconds = 10f;
            corn.cookedOutput = roastedCorn;
            corn.burntOutput = dict["BurntMeat"];
        }

        public static void BuildBatch2Recipes(
            Dictionary<string, ItemDataSO> items,
            Action<string, string, int, CraftingStationType, (string item, int count)[]> rec)
        {
            rec("55_TurnipSeed", "TurnipSeed", 2, CraftingStationType.Hand, new[] { ("Turnip", 1) });
            rec("56_CarrotSeed", "CarrotSeed", 2, CraftingStationType.Hand, new[] { ("Carrot", 1) });
            rec("57_PotatoSeed", "PotatoSeed", 2, CraftingStationType.Hand, new[] { ("Potato", 1) });
            rec("58_TomatoSeed", "TomatoSeed", 2, CraftingStationType.Hand, new[] { ("Tomato", 1) });
            rec("59_CornSeed", "CornSeed", 2, CraftingStationType.Hand, new[] { ("Corn", 1) });
            rec("60_WheatSeed", "WheatSeed", 2, CraftingStationType.Hand, new[] { ("Wheat", 1) });
            rec("61_CabbageSeed", "CabbageSeed", 2, CraftingStationType.Hand, new[] { ("Cabbage", 1) });
            rec("62_PumpkinSeed", "PumpkinSeed", 2, CraftingStationType.Hand, new[] { ("Pumpkin", 1) });
            rec("63_StrawberrySeed", "StrawberrySeed", 2, CraftingStationType.Hand, new[] { ("Strawberry", 1) });
            rec("64_OnionSeed", "OnionSeed", 2, CraftingStationType.Hand, new[] { ("Onion", 1) });
            rec("65_GarlicSeed", "GarlicSeed", 2, CraftingStationType.Hand, new[] { ("Garlic", 1) });
            rec("66_ChiliPepperSeed", "ChiliPepperSeed", 2, CraftingStationType.Hand, new[] { ("ChiliPepper", 1) });
            rec("67_EmberHerbSeed", "EmberHerbSeed", 2, CraftingStationType.Hand, new[] { ("EmberHerb", 1) });
            rec("68_SunRootSeed", "SunRootSeed", 2, CraftingStationType.Hand, new[] { ("SunRoot", 1) });

            rec("69_WheatFlour", "WheatFlour", 2, CraftingStationType.Hand, new[] { ("Wheat", 2) });
            rec("70_BakedPotato", "BakedPotato", 1, CraftingStationType.Campfire, new[] { ("Potato", 1) });
            rec("71_RoastedCorn", "RoastedCorn", 1, CraftingStationType.Campfire, new[] { ("Corn", 1) });
            rec("72_PumpkinSoup", "PumpkinSoup", 1, CraftingStationType.Campfire, new[] { ("Pumpkin", 1), ("Onion", 1), ("WildMint", 1) });
            rec("73_ChamomileTea", "ChamomileTea", 2, CraftingStationType.Campfire, new[] { ("Chamomile", 2), ("WildHoneycomb", 1) });
            rec("74_ChamomileTea_Mint", "ChamomileTea", 2, CraftingStationType.Campfire, new[] { ("Chamomile", 2), ("WildMint", 2) });
            rec("75_AloeSalve", "AloeSalve", 1, CraftingStationType.Hand, new[] { ("AloeVera", 2), ("SilverSage", 1), ("PlantFiber", 1) });
            rec("76_AloeSalve_Honey", "AloeSalve", 2, CraftingStationType.Workbench, new[] { ("AloeVera", 2), ("WildHoneycomb", 1) });

            rec("77_HeartyStew_Garden", "HeartyStew", 1, CraftingStationType.Campfire, new[] { ("Carrot", 1), ("Potato", 1), ("Tomato", 1), ("Garlic", 1) });
            rec("78_MushroomSoup_Cream", "MushroomSoup", 1, CraftingStationType.Campfire, new[] { ("GlowMushroom", 2), ("Onion", 1), ("Cabbage", 1) });
            rec("79_HerbBandage_Lavender", "HerbBandage", 2, CraftingStationType.Hand, new[] { ("PlantFiber", 2), ("WildLavender", 1) });
            rec("80_HerbBandage_Marigold", "HerbBandage", 2, CraftingStationType.Hand, new[] { ("PlantFiber", 2), ("GoldenMarigold", 1) });
            rec("81_PlantFiber_FromWheat", "PlantFiber", 4, CraftingStationType.Hand, new[] { ("Wheat", 2) });
            rec("82_Charcoal_FromAcorn", "Charcoal", 1, CraftingStationType.Campfire, new[] { ("WildAcorn", 4) });
            rec("83_TreeResin_FromSunflower", "TreeResin", 1, CraftingStationType.Campfire, new[] { ("Sunflower", 2) });
            rec("84_ChiliWarmStew", "HeartyStew", 1, CraftingStationType.Campfire, new[] { ("RawMeat", 1), ("ChiliPepper", 1), ("Corn", 1) });
            rec("85_AncientShard_NightLotus", "AncientShard", 1, CraftingStationType.Workbench, new[] { ("NightLotus", 2), ("Quartz", 1), ("SilverSage", 1) });
            rec("86_PumpkinSoup_Spicy", "PumpkinSoup", 2, CraftingStationType.Campfire, new[] { ("Pumpkin", 1), ("ChiliPepper", 1), ("GingerRoot", 1) });
            rec("87_CoconutWater_Flask", "WaterFlask", 1, CraftingStationType.Hand, new[] { ("Coconut", 1), ("PlantFiber", 2) });
            rec("88_RoseHoney_Tonic", "ChamomileTea", 2, CraftingStationType.Campfire, new[] { ("CrimsonRose", 1), ("GingerRoot", 1), ("GoldenLemon", 1) });
        }

        public static CropPlotStation.CropRecipeEntry[] BuildAllCropPlotEntries(Dictionary<string, ItemDataSO> items)
        {
            return new[]
            {
                new CropPlotStation.CropRecipeEntry { seedItem = items["BerrySeed"], harvestItem = items["WildBerry"], growSeconds = 40f, harvestYield = 3 },
                new CropPlotStation.CropRecipeEntry { seedItem = items["EmberHerbSeed"], harvestItem = items["EmberHerb"], growSeconds = 40f, harvestYield = 2 },
                new CropPlotStation.CropRecipeEntry { seedItem = items["SunRootSeed"], harvestItem = items["SunRoot"], growSeconds = 50f, harvestYield = 2 },
                new CropPlotStation.CropRecipeEntry { seedItem = items["TurnipSeed"], harvestItem = items["Turnip"], growSeconds = 35f, harvestYield = 3 },
                new CropPlotStation.CropRecipeEntry { seedItem = items["CarrotSeed"], harvestItem = items["Carrot"], growSeconds = 40f, harvestYield = 3 },
                new CropPlotStation.CropRecipeEntry { seedItem = items["PotatoSeed"], harvestItem = items["Potato"], growSeconds = 45f, harvestYield = 3 },
                new CropPlotStation.CropRecipeEntry { seedItem = items["TomatoSeed"], harvestItem = items["Tomato"], growSeconds = 50f, harvestYield = 3 },
                new CropPlotStation.CropRecipeEntry { seedItem = items["CornSeed"], harvestItem = items["Corn"], growSeconds = 55f, harvestYield = 3 },
                new CropPlotStation.CropRecipeEntry { seedItem = items["WheatSeed"], harvestItem = items["Wheat"], growSeconds = 45f, harvestYield = 4 },
                new CropPlotStation.CropRecipeEntry { seedItem = items["CabbageSeed"], harvestItem = items["Cabbage"], growSeconds = 55f, harvestYield = 2 },
                new CropPlotStation.CropRecipeEntry { seedItem = items["PumpkinSeed"], harvestItem = items["Pumpkin"], growSeconds = 85f, harvestYield = 2 },
                new CropPlotStation.CropRecipeEntry { seedItem = items["StrawberrySeed"], harvestItem = items["Strawberry"], growSeconds = 60f, harvestYield = 4 },
                new CropPlotStation.CropRecipeEntry { seedItem = items["OnionSeed"], harvestItem = items["Onion"], growSeconds = 45f, harvestYield = 3 },
                new CropPlotStation.CropRecipeEntry { seedItem = items["GarlicSeed"], harvestItem = items["Garlic"], growSeconds = 50f, harvestYield = 3 },
                new CropPlotStation.CropRecipeEntry { seedItem = items["ChiliPepperSeed"], harvestItem = items["ChiliPepper"], growSeconds = 65f, harvestYield = 3 }
            };
        }
    }
}
