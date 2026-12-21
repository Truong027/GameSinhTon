using System;
using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Editor
{
    public static class ItemCatalogBatch3Definitions
    {
        public static void BuildBatch3Items(
            Dictionary<string, ItemDataSO> dict,
            Func<string, string, string, ItemCategory, ItemMeshShape, Color, int, ItemDataSO> def)
        {
            ItemDataSO Burnt = dict.TryGetValue("BurntMeat", out ItemDataSO bm) ? bm : null;
            ItemDataSO GrilledFallback = dict.TryGetValue("GrilledFish", out ItemDataSO gf) ? gf : null;

            ItemDataSO RawSeafood(string id, string name, string desc, ItemMeshShape shape, Color accent, float cookSec = 10f, bool edibleRaw = false, float rawHp = 8f, float rawStam = 12f, float rawThirst = 4f)
            {
                var so = def(id, name, desc, ItemCategory.Food, shape, accent, 15);
                so.isCookable = true;
                so.cookSeconds = cookSec;
                so.cookedOutput = GrilledFallback;
                so.burntOutput = Burnt;
                so.isFood = edibleRaw;
                if (edibleRaw)
                {
                    so.nutritionBonusHp = rawHp;
                    so.nutritionBonusStamina = rawStam;
                    so.nutritionDurationSeconds = 110f;
                    so.instantThirstRestore = rawThirst;
                }
                return so;
            }

            ItemDataSO Spice(string id, string name, string desc, ItemMeshShape shape, Color accent)
            {
                var so = def(id, name, desc, ItemCategory.Resource, shape, accent, 30);
                so.isCookingSpice = true;
                return so;
            }

            ItemDataSO Dish(string id, string name, string desc, ItemMeshShape shape, Color accent,
                float hp, float stam, float dur, FoodBuffType buff, float buffMag, string buffLabel,
                float thirst = 0f, float warmth = 0f, int stack = 10)
            {
                var so = def(id, name, desc, ItemCategory.Food, shape, accent, stack);
                so.isFood = true;
                so.nutritionBonusHp = hp;
                so.nutritionBonusStamina = stam;
                so.nutritionDurationSeconds = dur;
                so.instantThirstRestore = thirst;
                so.instantWarmthRestore = warmth;
                so.foodBuffType = buff;
                so.foodBuffMagnitude = buffMag;
                so.foodBuffSummary = buffLabel;
                return so;
            }

            // =========================================================================
            // A. 50 Thủy hải sản sống (#134–#183)
            // =========================================================================
            // 1. Cá ven bờ & Đầm phá (10)
            var sardine = RawSeafood("SilverSardine", "Silver Sardine", "Oily coastal schooling fish. Grill on Campfire or ferment into Fish Sauce.", ItemMeshShape.SilverSardine, new Color(0.76f, 0.84f, 0.90f), 8f);
            var mackerel = RawSeafood("CoastalMackerel", "Coastal Mackerel", "Striped shoreline swimmer rich in oil for salt grilling.", ItemMeshShape.CoastalMackerel, new Color(0.42f, 0.68f, 0.82f), 9f);
            var flounder = RawSeafood("SandFlounder", "Sand Flounder", "Flat camouflaged bottom-dweller ideal for citrus pan-searing.", ItemMeshShape.SandFlounder, new Color(0.72f, 0.60f, 0.44f), 9f);
            var bream = RawSeafood("LagoonBream", "Lagoon Bream", "Sweet lagoon whitefish prized for Fisherman Hotpot.", ItemMeshShape.LagoonBream, new Color(0.54f, 0.78f, 0.66f), 10f);
            var mullet = RawSeafood("SpottedMullet", "Spotted Mullet", "Mild silver-flanked fish great for coastal pickling.", ItemMeshShape.SpottedMullet, new Color(0.64f, 0.70f, 0.74f), 9f);
            var snapper = RawSeafood("GoldenSnapper", "Golden Snapper", "Vibrant peach-gold catch made for herb roasting.", ItemMeshShape.GoldenSnapper, new Color(0.95f, 0.64f, 0.36f), 10f);
            var seaBass = RawSeafood("SeaBass", "Coastal Sea Bass", "Firm delicate fillet essential for Island Bouillabaisse.", ItemMeshShape.SeaBass, new Color(0.48f, 0.76f, 0.78f), 10f);
            var redGrouper = RawSeafood("RedGrouper", "Red Grouper", "Plump crimson reef fish thriving in warm broths.", ItemMeshShape.RedGrouper, new Color(0.88f, 0.28f, 0.24f), 11f);
            var emCatfish = RawSeafood("EmeraldCatfish", "Emerald Catfish", "Whiskered lagoon bottom-feeder rich in flavor.", ItemMeshShape.EmeraldCatfish, new Color(0.28f, 0.64f, 0.34f), 10f);
            var goby = RawSeafood("TidepoolGoby", "Tidepool Goby", "Tiny nimble tidepool fish making sweet miso dashi.", ItemMeshShape.TidepoolGoby, new Color(0.74f, 0.48f, 0.28f), 8f);

            // 2. Cá rạn san hô & Đá ngầm (10)
            var parrotfish = RawSeafood("ReefParrotfish", "Reef Parrotfish", "Iridescent cyan reef fish wonderful smoked or cured.", ItemMeshShape.ReefParrotfish, new Color(0.22f, 0.88f, 0.82f), 10f);
            var blueTang = RawSeafood("BlueTang", "Reef Blue Tang", "Bright blue reef swimmer ideal for Lagoon Ceviche.", ItemMeshShape.BlueTang, new Color(0.24f, 0.62f, 0.92f), 9f);
            var clownWrasse = RawSeafood("ClownWrasse", "Clown Wrasse", "Striped orange-white wrasse adding bright color to ceviche.", ItemMeshShape.ClownWrasse, new Color(0.96f, 0.50f, 0.16f), 9f);
            var lionfish = RawSeafood("Lionfish", "Spined Lionfish", "Carefully trimmed reef predator prized on smoked platters.", ItemMeshShape.Lionfish, new Color(0.92f, 0.26f, 0.22f), 11f);
            var morayEel = RawSeafood("MorayEel", "Reef Moray Eel", "Rich marbled eel ideal for honey-soy skewers.", ItemMeshShape.MorayEel, new Color(0.32f, 0.64f, 0.26f), 12f);
            var triggerfish = RawSeafood("StripedTriggerfish", "Striped Triggerfish", "Lean firm reef fish pairing cleanly with oyster glaze.", ItemMeshShape.StripedTriggerfish, new Color(0.94f, 0.76f, 0.22f), 10f);
            var coralGrouper = RawSeafood("CoralGrouper", "Coral Grouper", "Rose-tinted reef delicacy essential to bouillabaisse.", ItemMeshShape.CoralGrouper, new Color(0.94f, 0.52f, 0.68f), 11f);
            var puffer = RawSeafood("SpottedPuffer", "Spotted Pufferfish", "Expertly cleaned delicacy for Coastal Smoked Platter.", ItemMeshShape.SpottedPuffer, new Color(0.94f, 0.80f, 0.28f), 11f);
            var barracuda = RawSeafood("BarredBarracuda", "Barred Barracuda", "Fierce sleek predator yielding bold steak cuts.", ItemMeshShape.BarredBarracuda, new Color(0.76f, 0.82f, 0.88f), 11f);
            var angelfish = RawSeafood("SunsetAngelfish", "Sunset Angelfish", "Delicate violet-gold reef swimmer great in citrus salads.", ItemMeshShape.SunsetAngelfish, new Color(0.96f, 0.60f, 0.22f), 9f);

            // 3. Cá biển sâu & Đêm săn mồi (10)
            var tuna = RawSeafood("BluefinTuna", "Bluefin Tuna", "Prized oceanic steak fish rich in iron and vigor.", ItemMeshShape.BluefinTuna, new Color(0.28f, 0.52f, 0.78f), 12f);
            var salmon = RawSeafood("IslandSalmon", "Island Salmon", "Rich coral-pink fillet ideal for honey glazing.", ItemMeshShape.IslandSalmon, new Color(0.96f, 0.56f, 0.42f), 10f);
            var swordfish = RawSeafood("SilverSwordfish", "Silver Swordfish", "Dense meaty billfish steak built for high heat.", ItemMeshShape.SilverSwordfish, new Color(0.82f, 0.88f, 0.94f), 12f);
            var mahi = RawSeafood("MahiMahi", "Mahi-Mahi", "Golden-green offshore swimmer dazzling with tamarind glaze.", ItemMeshShape.MahiMahi, new Color(0.46f, 0.84f, 0.28f), 10f);
            var deepCod = RawSeafood("DeepCod", "Deepwater Cod", "Flaky white fillet for battered fish and Sailor's Pie.", ItemMeshShape.DeepCod, new Color(0.68f, 0.74f, 0.76f), 10f);
            var lanternfish = RawSeafood("MoonlightLanternfish", "Moonlight Lanternfish", "Bioluminescent night swimmer warding against shadows.", ItemMeshShape.MoonlightLanternfish, new Color(0.22f, 0.92f, 0.90f), 9f);
            var squid = RawSeafood("ObsidianSquid", "Obsidian Squid", "Deep-water ink squid prized for night fury dishes.", ItemMeshShape.ObsidianSquid, new Color(0.46f, 0.28f, 0.66f), 9f);
            var halibut = RawSeafood("KingHalibut", "King Halibut", "Broad sweet deep-sea flatfish roasted en papillote.", ItemMeshShape.KingHalibut, new Color(0.62f, 0.48f, 0.36f), 12f);
            var angler = RawSeafood("AbyssalAngler", "Abyssal Anglerfish", "Rare glowing abyss hunter brewing shadowy consomme.", ItemMeshShape.AbyssalAngler, new Color(0.24f, 0.90f, 0.88f), 12f);
            var oarfish = RawSeafood("CrimsonOarfish", "Crimson Oarfish", "Legendary ribbon monarch of the midnight trench.", ItemMeshShape.CrimsonOarfish, new Color(0.92f, 0.20f, 0.22f), 13f);

            // 4. Giáp xác & Thân mềm (10)
            var prawn = RawSeafood("TigerPrawn", "Tiger Prawn", "Sweet plump reef prawn for Tom Yum and Paella.", ItemMeshShape.TigerPrawn, new Color(0.96f, 0.48f, 0.16f), 8f);
            var kingCrab = RawSeafood("KingCrab", "Island King Crab", "Massive sweet crab legs perfect for curry or black pepper.", ItemMeshShape.KingCrab, new Color(0.90f, 0.22f, 0.18f), 12f);
            var lobster = RawSeafood("SpinyLobster", "Spiny Lobster", "Noble red reef lobster ideal for garlic butter banquets.", ItemMeshShape.SpinyLobster, new Color(0.92f, 0.24f, 0.16f), 12f);
            var oyster = RawSeafood("RockOyster", "Rock Oyster", "Briny intertidal oyster pressed into glaze or Rockefeller.", ItemMeshShape.RockOyster, new Color(0.62f, 0.64f, 0.66f), 8f);
            var mussel = RawSeafood("BlueMussel", "Blue Mussel", "Sweet violet-shelled mussels great for vinaigrettes & hotpots.", ItemMeshShape.BlueMussel, new Color(0.32f, 0.30f, 0.56f), 8f);
            var giantClam = RawSeafood("GiantClam", "Giant Reef Clam", "Iridescent clam yielding rich bisque and stuffed bakes.", ItemMeshShape.GiantClam, new Color(0.86f, 0.90f, 0.84f), 11f);
            var scallop = RawSeafood("CoastalScallop", "Coastal Scallop", "Tender pearl-white scallop ideal for butter searing.", ItemMeshShape.CoastalScallop, new Color(0.96f, 0.68f, 0.58f), 8f);
            var octopus = RawSeafood("ReefOctopus", "Reef Octopus", "Tenderized octopus charred over smoked paprika coals.", ItemMeshShape.ReefOctopus, new Color(0.68f, 0.28f, 0.62f), 10f);
            var urchin = RawSeafood("SeaUrchin", "Sea Urchin", "Rich golden uni inside spiky violet shells.", ItemMeshShape.SeaUrchin, new Color(0.54f, 0.22f, 0.60f), 8f, edibleRaw: true, rawHp: 12f, rawStam: 18f, rawThirst: 6f);
            var abalone = RawSeafood("SpottedAbalone", "Spotted Abalone", "Prized spiral shell stewed into restorative ginseng broth.", ItemMeshShape.SpottedAbalone, new Color(0.42f, 0.78f, 0.66f), 11f);

            // 5. Rong tảo & Đặc sản biển (10)
            var kelp = RawSeafood("GreenKelp", "Green Kelp", "Mineral-rich coastal kelp used to simmer Dashi Broth.", ItemMeshShape.GreenKelp, new Color(0.24f, 0.58f, 0.22f), 8f, edibleRaw: true, rawHp: 8f, rawStam: 14f, rawThirst: 10f);
            var nori = RawSeafood("NoriSheet", "Dried Nori Sheets", "Crisp toasted seaweed sheets for rolls and nigiri.", ItemMeshShape.NoriSheet, new Color(0.16f, 0.36f, 0.18f), 7f, edibleRaw: true, rawHp: 6f, rawStam: 12f, rawThirst: 4f);
            var dulse = RawSeafood("RedDulse", "Red Dulse Seaweed", "Savory crimson seaweed rich in minerals.", ItemMeshShape.RedDulse, new Color(0.82f, 0.20f, 0.26f), 8f, edibleRaw: true, rawHp: 8f, rawStam: 14f, rawThirst: 8f);
            var seaGrapes = RawSeafood("SeaGrapes", "Coastal Sea Grapes", "Popping green sea pearls bursting with ocean hydration.", ItemMeshShape.SeaGrapes, new Color(0.42f, 0.80f, 0.28f), 7f, edibleRaw: true, rawHp: 8f, rawStam: 16f, rawThirst: 14f);
            var wakame = RawSeafood("WakameFrond", "Wakame Frond", "Silky jade seaweed for salads and oyster stir-fries.", ItemMeshShape.WakameFrond, new Color(0.42f, 0.74f, 0.54f), 8f, edibleRaw: true, rawHp: 8f, rawStam: 14f, rawThirst: 10f);
            var seaCucumber = RawSeafood("SeaCucumber", "Sea Cucumber", "Prize slow-braised delicacy rich in restorative collagen.", ItemMeshShape.SeaCucumber, new Color(0.48f, 0.36f, 0.24f), 11f);
            var sandClam = RawSeafood("SandDollarClam", "Sand Dollar Clam", "Sweet shallow-sand clam prized for Creamy Clam Chowder.", ItemMeshShape.SandDollarClam, new Color(0.90f, 0.86f, 0.74f), 9f);
            var razorClam = RawSeafood("RazorClam", "Razor Clam", "Long briny coastal clam delicious in spicy hotpots.", ItemMeshShape.RazorClam, new Color(0.76f, 0.46f, 0.24f), 9f);
            var mantis = RawSeafood("MantisShrimp", "Mantis Shrimp", "Iridescent reef mantis prized for fiery chili grilling.", ItemMeshShape.MantisShrimp, new Color(0.24f, 0.88f, 0.78f), 9f);
            var caviar = RawSeafood("GoldenCaviar", "Golden Caviar Tin", "Rare shimmering sturgeon roe elevating master feasts.", ItemMeshShape.GoldenCaviar, new Color(0.98f, 0.80f, 0.24f), 8f, edibleRaw: true, rawHp: 18f, rawStam: 24f, rawThirst: 4f);

            // =========================================================================
            // B. 30 Gia vị & Nguyên liệu nấu ăn (#184–#213)
            // =========================================================================
            Spice("RefinedSeaSalt", "Refined Sea Salt", "Fine solar-evaporated sea salt bringing out every seafood note.", ItemMeshShape.RefinedSeaSalt, new Color(0.95f, 0.96f, 0.98f));
            Spice("IslandBlackPepper", "Island Black Pepper", "Cracked aromatic peppercorns adding crisp steak heat.", ItemMeshShape.IslandBlackPepper, new Color(0.28f, 0.28f, 0.30f));
            Spice("SmokedPaprika", "Smoked Paprika", "Fire-dried scarlet pepper powder with campfire warmth.", ItemMeshShape.SmokedPaprika, new Color(0.88f, 0.22f, 0.16f));
            Spice("CrushedChiliFlakes", "Crushed Chili Flakes", "Fiery toasted red chili flakes igniting coastal grills.", ItemMeshShape.CrushedChiliFlakes, new Color(0.92f, 0.18f, 0.22f));
            Spice("TurmericPowder", "Golden Turmeric", "Earthy saffron-gold root powder for island curries.", ItemMeshShape.TurmericPowder, new Color(0.96f, 0.78f, 0.16f));
            Spice("CinnamonBark", "Cinnamon Bark", "Sweet warming inner bark quills enriching braised stews.", ItemMeshShape.CinnamonBark, new Color(0.74f, 0.42f, 0.20f));
            Spice("StarAnise", "Star Anise Pods", "Eight-pointed fragrant pods essential for fine broths.", ItemMeshShape.StarAnise, new Color(0.56f, 0.36f, 0.22f));
            Spice("CuminSeed", "Toasted Cumin Seed", "Warm smoky seeds pairing naturally with barracuda & crab.", ItemMeshShape.CuminSeed, new Color(0.66f, 0.46f, 0.28f));
            Spice("DriedHerbMix", "Dried Herb Mix", "Crushed sage, mint, and coastal herbs for roasts & bakes.", ItemMeshShape.DriedHerbMix, new Color(0.46f, 0.72f, 0.56f));
            Spice("RoastedGarlicPowder", "Roasted Garlic Powder", "Savory golden garlic seasoning amplifying butter dishes.", ItemMeshShape.RoastedGarlicPowder, new Color(0.92f, 0.88f, 0.74f));

            Spice("SunflowerCookingOil", "Sunflower Cooking Oil", "Golden pressed oil for crisp batters and pan-searing.", ItemMeshShape.SunflowerCookingOil, new Color(0.96f, 0.82f, 0.20f));
            Spice("CoconutCream", "Coconut Cream", "Silky pressed coconut cream for curries and velvet bisques.", ItemMeshShape.CoconutCream, new Color(0.96f, 0.94f, 0.88f));
            Spice("FishSauce", "Island Fish Sauce", "Deeply savory fermented sardine essence.", ItemMeshShape.FishSauce, new Color(0.76f, 0.42f, 0.18f));
            Spice("FermentedSoySauce", "Fermented Soy Sauce", "Dark glossy umami sauce for glazes, rolls, and skewers.", ItemMeshShape.FermentedSoySauce, new Color(0.42f, 0.26f, 0.16f));
            Spice("OysterGlaze", "Oyster Glaze", "Thick caramelized rock oyster sauce for stir-fries.", ItemMeshShape.OysterGlaze, new Color(0.32f, 0.24f, 0.36f));
            Spice("CitrusVinegar", "Citrus Vinegar", "Bright tangy lemon-orange vinegar for ceviche & salads.", ItemMeshShape.CitrusVinegar, new Color(0.96f, 0.58f, 0.18f));
            Spice("HoneyGlaze", "Wild Honey Glaze", "Glossy golden honeycomb reduction for salmon & eels.", ItemMeshShape.HoneyGlaze, new Color(0.98f, 0.76f, 0.18f));
            Spice("SpicyChiliOil", "Spicy Chili Oil", "Crimson chili-infused oil radiating intense warmth.", ItemMeshShape.SpicyChiliOil, new Color(0.92f, 0.20f, 0.16f));
            Spice("HerbButter", "Whipped Herb Butter", "Rich golden butter whipped with fresh coastal herbs.", ItemMeshShape.HerbButter, new Color(0.92f, 0.84f, 0.44f));
            Spice("TamarindPaste", "Tamarind Paste", "Sweet-tart coastal glaze balancing oily fish.", ItemMeshShape.TamarindPaste, new Color(0.58f, 0.36f, 0.22f));

            Spice("DashiKelpBroth", "Dashi Kelp Broth", "Clean aromatic kelp infusion for miso & ramen.", ItemMeshShape.DashiKelpBroth, new Color(0.42f, 0.72f, 0.54f));
            Spice("RichFishStock", "Rich Fish Stock", "Simmered coastal whitefish stock for hearty broths.", ItemMeshShape.RichFishStock, new Color(0.94f, 0.68f, 0.48f));
            Spice("ShellfishBisqueBase", "Shellfish Bisque Base", "Velvety crustacean reduction powering chowders & bisques.", ItemMeshShape.ShellfishBisqueBase, new Color(0.94f, 0.48f, 0.18f));
            Spice("BoneBroth", "Rich Bone Broth", "Slow-simmered boar bone broth brimming with vitality.", ItemMeshShape.BoneBroth, new Color(0.84f, 0.68f, 0.36f));
            Spice("FermentedMiso", "Fermented Miso Paste", "Salty savory umami paste for soups & tidepool salads.", ItemMeshShape.FermentedMiso, new Color(0.76f, 0.46f, 0.24f));
            Spice("SeasonedBatter", "Seasoned Batter", "Crisp spiced flour batter for deep cod & clam bakes.", ItemMeshShape.SeasonedBatter, new Color(0.94f, 0.88f, 0.72f));
            Spice("FlatbreadDough", "Flatbread Dough", "Rolled wheat dough for pies, wraps, ramen, and canapes.", ItemMeshShape.FlatbreadDough, new Color(0.94f, 0.90f, 0.78f));
            Spice("PicklingBrine", "Sea Pickling Brine", "Herb-salted coastal brine keeping seafood crisp.", ItemMeshShape.PicklingBrine, new Color(0.32f, 0.86f, 0.84f));
            Spice("SmokedSeaweedFlakes", "Smoked Seaweed Flakes", "Crisp smoky nori flakes topping nigiri & tartares.", ItemMeshShape.SmokedSeaweedFlakes, new Color(0.20f, 0.46f, 0.22f));
            Spice("EmberSpiceRub", "Ember Spice Rub", "Signature island dry rub of chili, salt, ginger & ember herb.", ItemMeshShape.EmberSpiceRub, new Color(0.96f, 0.46f, 0.14f));

            // =========================================================================
            // C. 50 Món Ẩm thực ghép cặp với 12 nhóm Buff riêng (#214–#263)
            // =========================================================================
            var d214 = Dish("CharredSardineSkewer", "Charred Sardine Skewer", "Crispy salted sardines grilled golden over embers.", ItemMeshShape.CharredSardineSkewer, new Color(0.76f, 0.84f, 0.92f), 34f, 30f, 210f, FoodBuffType.SwiftStride, 0.08f, "+8% Speed");
            var d215 = Dish("MackerelSaltGrill", "Mackerel Salt Grill", "Zesty lemon-salted mackerel boosting endurance.", ItemMeshShape.MackerelSaltGrill, new Color(0.46f, 0.74f, 0.86f), 40f, 34f, 220f, FoodBuffType.IronLungs, 0.16f, "+16% Stam Regen");
            var d216 = Dish("SnapperHerbRoast", "Snapper Herb Roast", "Butter-basted golden snapper with island herbs.", ItemMeshShape.SnapperHerbRoast, new Color(0.95f, 0.66f, 0.38f), 46f, 38f, 240f, FoodBuffType.VitalityRegen, 0.6f, "+0.6 HP/s");
            var d217 = Dish("EmberSpicedTunaSteak", "Ember-Spiced Tuna Steak", "Pepper-crusted bluefin steak forged for combat.", ItemMeshShape.EmberSpicedTunaSteak, new Color(0.84f, 0.36f, 0.22f), 56f, 44f, 270f, FoodBuffType.HunterStrike, 0.18f, "+18% Damage");
            var d218 = Dish("GarlicButterLobster", "Garlic Butter Lobster", "Tender reef lobster drenched in roasted garlic butter.", ItemMeshShape.GarlicButterLobster, new Color(0.92f, 0.26f, 0.20f), 60f, 48f, 280f, FoodBuffType.VitalityRegen, 1.1f, "+1.1 HP/s");
            var d219 = Dish("ChargrilledOctopus", "Chargrilled Octopus", "Smoky paprika-seared octopus skewers.", ItemMeshShape.ChargrilledOctopus, new Color(0.68f, 0.30f, 0.58f), 50f, 46f, 260f, FoodBuffType.IronLungs, 0.24f, "+24% Stam Regen");
            var d220 = Dish("SmokedEelSkewers", "Smoked Eel Skewers", "Caramelized honey-soy moray skewers.", ItemMeshShape.SmokedEelSkewers, new Color(0.76f, 0.44f, 0.20f), 48f, 50f, 260f, FoodBuffType.SwiftStride, 0.14f, "+14% Speed");
            var d221 = Dish("OysterRockefeller", "Oyster Rockefeller", "Herb-baked coastal oysters favored by anglers.", ItemMeshShape.OysterRockefeller, new Color(0.42f, 0.78f, 0.46f), 44f, 42f, 240f, FoodBuffType.AnglerLuck, 0.28f, "+28% Angler Luck");
            var d222 = Dish("SpicyMantisGrill", "Spicy Mantis Grill", "Chili-oil mantis shrimp warming the bones.", ItemMeshShape.SpicyMantisGrill, new Color(0.96f, 0.42f, 0.16f), 46f, 44f, 240f, FoodBuffType.EmberWarmth, 0.30f, "-30% Cold", warmth: 20f);
            var d223 = Dish("GrilledSwordfishFillet", "Grilled Swordfish Fillet", "Pepper-vinegar swordfish fillet for heavy hunts.", ItemMeshShape.GrilledSwordfishFillet, new Color(0.86f, 0.78f, 0.62f), 58f, 46f, 270f, FoodBuffType.HunterStrike, 0.22f, "+22% Damage");

            Dish("IslandBouillabaisse", "Island Bouillabaisse", "Saffron-star anise seafood stew rich with hydration.", ItemMeshShape.IslandBouillabaisse, new Color(0.96f, 0.52f, 0.18f), 62f, 50f, 300f, FoodBuffType.OceanHydration, 0.35f, "-35% Thirst", thirst: 28f);
            Dish("KelpDashiMisoSoup", "Kelp Dashi Miso Soup", "Silky kelp miso soup quenching thirst cleanly.", ItemMeshShape.KelpDashiMisoSoup, new Color(0.56f, 0.68f, 0.38f), 42f, 44f, 240f, FoodBuffType.OceanHydration, 0.30f, "-30% Thirst", thirst: 24f);
            Dish("CreamyClamChowder", "Creamy Clam Chowder", "Velvety butter clam chowder shielding against chill.", ItemMeshShape.CreamyClamChowder, new Color(0.94f, 0.88f, 0.74f), 56f, 46f, 280f, FoodBuffType.EmberWarmth, 0.35f, "-35% Cold", warmth: 22f);
            Dish("SpicyTomYumPrawn", "Spicy Tom Yum Prawn", "Hot sour-spicy prawn soup warming night expeditions.", ItemMeshShape.SpicyTomYumPrawn, new Color(0.92f, 0.26f, 0.18f), 52f, 50f, 270f, FoodBuffType.EmberWarmth, 0.40f, "-40% Cold", thirst: 16f, warmth: 26f);
            Dish("CoconutCrabCurry", "Coconut Crab Curry", "Golden turmeric king crab curry sharpening mining focus.", ItemMeshShape.CoconutCrabCurry, new Color(0.96f, 0.78f, 0.18f), 64f, 52f, 300f, FoodBuffType.MinerFocus, 0.32f, "+32% Mining");
            Dish("GrouperGingerBroth", "Grouper Ginger Broth", "Restorative ginger whitefish broth.", ItemMeshShape.GrouperGingerBroth, new Color(0.88f, 0.72f, 0.42f), 54f, 44f, 270f, FoodBuffType.VitalityRegen, 1.0f, "+1.0 HP/s", thirst: 18f, warmth: 16f);
            Dish("AbyssalLanternConsomme", "Abyssal Lantern Consomme", "Bioluminescent night soup dulling Shadow Stalker claws.", ItemMeshShape.AbyssalLanternConsomme, new Color(0.22f, 0.92f, 0.88f), 60f, 54f, 300f, FoodBuffType.ShadowWard, 0.25f, "-25% Stalker Dmg");
            Dish("AbaloneGinsengStew", "Abalone Ginseng Stew", "Slow-simmered spiral abalone & bone broth tonic.", ItemMeshShape.AbaloneGinsengStew, new Color(0.76f, 0.56f, 0.34f), 66f, 50f, 320f, FoodBuffType.VitalityRegen, 1.5f, "+1.5 HP/s", warmth: 18f);
            Dish("CaviarVelvetBisque", "Caviar Velvet Bisque", "Opulent scallop & caviar bisque blessed by the tides.", ItemMeshShape.CaviarVelvetBisque, new Color(0.98f, 0.76f, 0.36f), 64f, 54f, 310f, FoodBuffType.AnglerLuck, 0.45f, "+45% Angler Luck");
            Dish("FishermanHotpot", "Fisherman Hotpot", "Boiling cast-iron seafood pot empowering woodcutters.", ItemMeshShape.FishermanHotpot, new Color(0.92f, 0.30f, 0.22f), 60f, 48f, 300f, FoodBuffType.LumberjackMight, 0.30f, "+30% Chopping", warmth: 20f);

            Dish("BlackPepperKingCrab", "Black Pepper King Crab", "Cracked pepper crab glazed in oyster sauce.", ItemMeshShape.BlackPepperKingCrab, new Color(0.88f, 0.24f, 0.18f), 62f, 46f, 290f, FoodBuffType.HunterStrike, 0.24f, "+24% Damage");
            Dish("ChiliGarlicSquid", "Chili Garlic Squid", "Searing obsidian squid fueled for Blood Moon nights.", ItemMeshShape.ChiliGarlicSquid, new Color(0.68f, 0.20f, 0.30f), 54f, 52f, 270f, FoodBuffType.BloodMoonFury, 0.20f, "+20% Night Fury");
            Dish("TamarindMahiGlaze", "Tamarind Mahi Glaze", "Sweet-tart glazed mahi-mahi keeping steps light.", ItemMeshShape.TamarindMahiGlaze, new Color(0.82f, 0.56f, 0.24f), 52f, 50f, 270f, FoodBuffType.SwiftStride, 0.15f, "+15% Speed");
            Dish("HoneyGlazedSalmon", "Honey-Glazed Salmon", "Glossy coral salmon maximizing stamina recovery.", ItemMeshShape.HoneyGlazedSalmon, new Color(0.98f, 0.62f, 0.30f), 56f, 48f, 280f, FoodBuffType.IronLungs, 0.28f, "+28% Stam Regen");
            Dish("ButterSearedScallops", "Butter-Seared Scallops", "Caramelized paprika scallops for fleet footing.", ItemMeshShape.ButterSearedScallops, new Color(0.96f, 0.84f, 0.52f), 48f, 52f, 260f, FoodBuffType.SwiftStride, 0.13f, "+13% Speed");
            Dish("OysterSauceKelpStirFry", "Oyster Kelp Stir-Fry", "Savory seaweed & triggerfish skillet.", ItemMeshShape.OysterSauceKelpStirFry, new Color(0.32f, 0.54f, 0.28f), 46f, 44f, 240f, FoodBuffType.LumberjackMight, 0.24f, "+24% Chopping");
            Dish("CrispyBatteredCod", "Crispy Battered Cod", "Golden fried cod fillet sharpening quarry strikes.", ItemMeshShape.CrispyBatteredCod, new Color(0.92f, 0.78f, 0.36f), 54f, 46f, 260f, FoodBuffType.MinerFocus, 0.26f, "+26% Mining");
            Dish("CitrusPanFlounder", "Citrus Pan Flounder", "Light tangy flounder keeping hydration steady.", ItemMeshShape.CitrusPanFlounder, new Color(0.94f, 0.82f, 0.54f), 44f, 42f, 230f, FoodBuffType.OceanHydration, 0.25f, "-25% Thirst", thirst: 16f);
            Dish("CuminSearedBarracuda", "Cumin-Seared Barracuda", "Spiced predator steak fierce beneath moonlight.", ItemMeshShape.CuminSearedBarracuda, new Color(0.76f, 0.46f, 0.24f), 56f, 48f, 270f, FoodBuffType.BloodMoonFury, 0.22f, "+22% Night Fury");
            Dish("TurmericCatfishSkillet", "Turmeric Catfish Skillet", "Golden spiced lagoon catfish skillet.", ItemMeshShape.TurmericCatfishSkillet, new Color(0.94f, 0.74f, 0.18f), 50f, 42f, 250f, FoodBuffType.MinerFocus, 0.22f, "+22% Mining");

            Dish("LagoonCeviche", "Lagoon Ceviche", "Chilled reef fish cured in citrus vinegar & chili.", ItemMeshShape.LagoonCeviche, new Color(0.28f, 0.84f, 0.82f), 42f, 48f, 240f, FoodBuffType.OceanHydration, 0.35f, "-35% Thirst", thirst: 26f);
            Dish("NoriTunaRoll", "Nori Tuna Roll", "Hand-rolled bluefin tuna maki with soy sauce.", ItemMeshShape.NoriTunaRoll, new Color(0.84f, 0.24f, 0.24f), 48f, 54f, 260f, FoodBuffType.SwiftStride, 0.16f, "+16% Speed");
            Dish("SeaUrchinNigiri", "Sea Urchin Nigiri", "Silky golden uni over nori & crisp smoked flakes.", ItemMeshShape.SeaUrchinNigiri, new Color(0.96f, 0.60f, 0.18f), 46f, 56f, 260f, FoodBuffType.AnglerLuck, 0.40f, "+40% Angler Luck");
            Dish("SeaGrapeCitrusSalad", "Sea Grape Citrus Salad", "Refreshing popping sea pearls & mint dressing.", ItemMeshShape.SeaGrapeCitrusSalad, new Color(0.46f, 0.84f, 0.32f), 38f, 50f, 230f, FoodBuffType.OceanHydration, 0.42f, "-42% Thirst", thirst: 30f);
            Dish("PickledHerringMullet", "Pickled Mullet Board", "Brined coastal mullet & crisp onion slices.", ItemMeshShape.PickledHerringMullet, new Color(0.76f, 0.82f, 0.88f), 40f, 40f, 240f, FoodBuffType.LumberjackMight, 0.20f, "+20% Chopping");
            Dish("CoconutRedDulseWrap", "Coconut Dulse Wrap", "Savory seaweed flatbread wrap with coconut cream.", ItemMeshShape.CoconutRedDulseWrap, new Color(0.86f, 0.26f, 0.32f), 44f, 48f, 240f, FoodBuffType.IronLungs, 0.22f, "+22% Stam Regen");
            Dish("ChilledMusselVinaigrette", "Chilled Mussel Platter", "Herb-brined blue mussels on a silver tray.", ItemMeshShape.ChilledMusselVinaigrette, new Color(0.36f, 0.34f, 0.62f), 42f, 44f, 230f, FoodBuffType.AnglerLuck, 0.25f, "+25% Angler Luck");
            Dish("GoldenCaviarCanape", "Golden Caviar Canape", "Crisp flatbread bites crowned with golden roe.", ItemMeshShape.GoldenCaviarCanape, new Color(0.98f, 0.82f, 0.24f), 50f, 58f, 270f, FoodBuffType.AnglerLuck, 0.50f, "+50% Angler Luck");
            Dish("WakameCucumberSalad", "Wakame Miso Salad", "Light jade seaweed salad tossed in miso vinegar.", ItemMeshShape.WakameCucumberSalad, new Color(0.44f, 0.78f, 0.54f), 36f, 46f, 220f, FoodBuffType.SwiftStride, 0.12f, "+12% Speed", thirst: 18f);
            Dish("SmokedParrotfishTartare", "Smoked Parrotfish Tartare", "Tamarind-smoked reef fish guarding against dusk.", ItemMeshShape.SmokedParrotfishTartare, new Color(0.94f, 0.56f, 0.72f), 48f, 48f, 250f, FoodBuffType.ShadowWard, 0.18f, "-18% Stalker Dmg");

            Dish("SailorFishPie", "Sailor's Fish Pie", "Flaky buttered cod & potato pie built for lumberjacks.", ItemMeshShape.SailorFishPie, new Color(0.90f, 0.72f, 0.36f), 62f, 48f, 300f, FoodBuffType.LumberjackMight, 0.35f, "+35% Chopping");
            Dish("BakedHalibutEnPapillote", "Halibut En Papillote", "Herb-steamed king halibut parcel sealing in energy.", ItemMeshShape.BakedHalibutEnPapillote, new Color(0.92f, 0.86f, 0.70f), 64f, 52f, 310f, FoodBuffType.IronLungs, 0.32f, "+32% Stam Regen");
            Dish("StuffedGiantClamBake", "Stuffed Giant Clam Bake", "Paprika-crusted baked clam supercharging mining.", ItemMeshShape.StuffedGiantClamBake, new Color(0.94f, 0.58f, 0.24f), 62f, 50f, 300f, FoodBuffType.MinerFocus, 0.36f, "+36% Mining");
            Dish("SeaCucumberBraise", "Sea Cucumber Braise", "Aromatic star-anise & cinnamon restorative braise.", ItemMeshShape.SeaCucumberBraise, new Color(0.68f, 0.44f, 0.26f), 64f, 48f, 320f, FoodBuffType.VitalityRegen, 1.6f, "+1.6 HP/s");
            Dish("CrimsonOarfishBanquet", "Crimson Oarfish Banquet", "Legendary midnight serpent feast sparking fury.", ItemMeshShape.CrimsonOarfishBanquet, new Color(0.94f, 0.20f, 0.22f), 70f, 58f, 340f, FoodBuffType.BloodMoonFury, 0.25f, "+25% Night Fury");
            Dish("EmberCalderaSeafoodPaella", "Caldera Seafood Paella", "Saffron-paprika skillet brimming with prawn & clam.", ItemMeshShape.EmberCalderaSeafoodPaella, new Color(0.96f, 0.62f, 0.16f), 66f, 56f, 320f, FoodBuffType.EmberWarmth, 0.48f, "-48% Cold", warmth: 32f);
            Dish("CoastalSmokedPlatter", "Coastal Smoked Platter", "Smoked lionfish & puffer platter repelling dread.", ItemMeshShape.CoastalSmokedPlatter, new Color(0.72f, 0.48f, 0.34f), 62f, 54f, 310f, FoodBuffType.ShadowWard, 0.28f, "-28% Stalker Dmg");
            Dish("ReefKingSurfAndTurf", "Reef King Surf & Turf", "Spiny lobster & prime boar steak in bone broth.", ItemMeshShape.ReefKingSurfAndTurf, new Color(0.92f, 0.28f, 0.22f), 68f, 54f, 330f, FoodBuffType.HunterStrike, 0.30f, "+30% Damage");
            Dish("RoyalTidepoolRamen", "Royal Tidepool Ramen", "Steaming miso kelp ramen topped with obsidian squid.", ItemMeshShape.RoyalTidepoolRamen, new Color(0.84f, 0.46f, 0.22f), 66f, 58f, 330f, FoodBuffType.IronLungs, 0.35f, "+35% Stam Regen", thirst: 22f, warmth: 20f);
            Dish("SovereignOceanFeast", "Sovereign Ocean Feast", "Supreme royal platter uniting oarfish, lobster & caviar.", ItemMeshShape.SovereignOceanFeast, new Color(0.98f, 0.80f, 0.24f), 72f, 60f, 360f, FoodBuffType.SovereignFeast, 1.0f, "All-Aura Feast", thirst: 30f, warmth: 30f, stack: 5);

            // Bind dedicated grilled outputs for signature grillable seafood (all others gracefully grill to GrilledFish)
            sardine.cookedOutput = d214;
            mackerel.cookedOutput = d215;
            snapper.cookedOutput = d216;
            tuna.cookedOutput = d217;
            lobster.cookedOutput = d218;
            octopus.cookedOutput = d219;
            morayEel.cookedOutput = d220;
            oyster.cookedOutput = d221;
            mantis.cookedOutput = d222;
            swordfish.cookedOutput = d223;
        }

        public static void BuildBatch3Recipes(
            Dictionary<string, ItemDataSO> items,
            Action<string, string, int, CraftingStationType, (string item, int count)[]> rec)
        {
            // A. 30 Spice & Base Ingredient Recipes (89..118)
            rec("89_RefinedSeaSalt", "RefinedSeaSalt", 3, CraftingStationType.Campfire, new[] { ("SaltCrystal", 2) });
            rec("90_IslandBlackPepper", "IslandBlackPepper", 3, CraftingStationType.Hand, new[] { ("ChiliPepper", 1), ("WildAcorn", 1) });
            rec("91_SmokedPaprika", "SmokedPaprika", 3, CraftingStationType.Campfire, new[] { ("ChiliPepper", 2), ("Charcoal", 1) });
            rec("92_CrushedChiliFlakes", "CrushedChiliFlakes", 3, CraftingStationType.Hand, new[] { ("ChiliPepper", 2) });
            rec("93_TurmericPowder", "TurmericPowder", 3, CraftingStationType.Hand, new[] { ("GingerRoot", 2), ("GoldenMarigold", 1) });
            rec("94_CinnamonBark", "CinnamonBark", 2, CraftingStationType.Hand, new[] { ("CedarLog", 1) });
            rec("95_StarAnise", "StarAnise", 2, CraftingStationType.Hand, new[] { ("WildLavender", 1), ("WildAcorn", 2) });
            rec("96_CuminSeed", "CuminSeed", 2, CraftingStationType.Campfire, new[] { ("SunRootSeed", 2), ("WildMint", 1) });
            rec("97_DriedHerbMix", "DriedHerbMix", 3, CraftingStationType.Campfire, new[] { ("SilverSage", 1), ("WildMint", 1), ("EmberHerb", 1) });
            rec("98_RoastedGarlicPowder", "RoastedGarlicPowder", 3, CraftingStationType.Campfire, new[] { ("Garlic", 2) });

            rec("99_SunflowerCookingOil", "SunflowerCookingOil", 2, CraftingStationType.Hand, new[] { ("Sunflower", 2) });
            rec("100_CoconutCream", "CoconutCream", 2, CraftingStationType.Hand, new[] { ("Coconut", 2) });
            rec("101_FishSauce", "FishSauce", 2, CraftingStationType.CookingPot, new[] { ("SilverSardine", 2), ("RefinedSeaSalt", 1) });
            rec("102_FermentedSoySauce", "FermentedSoySauce", 2, CraftingStationType.CookingPot, new[] { ("Wheat", 2), ("RefinedSeaSalt", 1) });
            rec("103_OysterGlaze", "OysterGlaze", 2, CraftingStationType.CookingPot, new[] { ("RockOyster", 2), ("RefinedSeaSalt", 1) });
            rec("104_CitrusVinegar", "CitrusVinegar", 2, CraftingStationType.Hand, new[] { ("GoldenLemon", 1), ("WildOrange", 1) });
            rec("105_HoneyGlaze", "HoneyGlaze", 2, CraftingStationType.Campfire, new[] { ("WildHoneycomb", 1), ("RefinedSeaSalt", 1) });
            rec("106_SpicyChiliOil", "SpicyChiliOil", 2, CraftingStationType.CookingPot, new[] { ("SunflowerCookingOil", 1), ("CrushedChiliFlakes", 1) });
            rec("107_HerbButter", "HerbButter", 2, CraftingStationType.Hand, new[] { ("CoconutCream", 1), ("DriedHerbMix", 1) });
            rec("108_TamarindPaste", "TamarindPaste", 2, CraftingStationType.CookingPot, new[] { ("WildOrange", 1), ("WildHoneycomb", 1) });

            rec("109_DashiKelpBroth", "DashiKelpBroth", 2, CraftingStationType.CookingPot, new[] { ("GreenKelp", 2), ("RefinedSeaSalt", 1) });
            rec("110_RichFishStock", "RichFishStock", 2, CraftingStationType.CookingPot, new[] { ("LagoonBream", 1), ("Onion", 1), ("RefinedSeaSalt", 1) });
            rec("111_ShellfishBisqueBase", "ShellfishBisqueBase", 2, CraftingStationType.CookingPot, new[] { ("BlueMussel", 2), ("Garlic", 1), ("CoconutCream", 1) });
            rec("112_BoneBroth", "BoneBroth", 2, CraftingStationType.CookingPot, new[] { ("RawMeat", 1), ("GingerRoot", 1), ("RefinedSeaSalt", 1) });
            rec("113_FermentedMiso", "FermentedMiso", 2, CraftingStationType.CookingPot, new[] { ("Wheat", 1), ("RefinedSeaSalt", 2) });
            rec("114_SeasonedBatter", "SeasonedBatter", 3, CraftingStationType.Hand, new[] { ("WheatFlour", 2), ("RefinedSeaSalt", 1) });
            rec("115_FlatbreadDough", "FlatbreadDough", 3, CraftingStationType.Hand, new[] { ("WheatFlour", 2), ("SunflowerCookingOil", 1) });
            rec("116_PicklingBrine", "PicklingBrine", 2, CraftingStationType.CookingPot, new[] { ("RefinedSeaSalt", 2), ("CitrusVinegar", 1) });
            rec("117_SmokedSeaweedFlakes", "SmokedSeaweedFlakes", 3, CraftingStationType.Campfire, new[] { ("NoriSheet", 2), ("RefinedSeaSalt", 1) });
            rec("118_EmberSpiceRub", "EmberSpiceRub", 3, CraftingStationType.Hand, new[] { ("CrushedChiliFlakes", 1), ("RefinedSeaSalt", 1), ("EmberHerb", 1) });

            // B. 50 Signature Dish Recipes (119..168)
            rec("119_CharredSardineSkewer", "CharredSardineSkewer", 1, CraftingStationType.Campfire, new[] { ("SilverSardine", 1), ("RefinedSeaSalt", 1) });
            rec("120_MackerelSaltGrill", "MackerelSaltGrill", 1, CraftingStationType.Campfire, new[] { ("CoastalMackerel", 1), ("RefinedSeaSalt", 1), ("GoldenLemon", 1) });
            rec("121_SnapperHerbRoast", "SnapperHerbRoast", 1, CraftingStationType.CookingPot, new[] { ("GoldenSnapper", 1), ("DriedHerbMix", 1), ("HerbButter", 1) });
            rec("122_EmberSpicedTunaSteak", "EmberSpicedTunaSteak", 1, CraftingStationType.Campfire, new[] { ("BluefinTuna", 1), ("EmberSpiceRub", 1), ("IslandBlackPepper", 1) });
            rec("123_GarlicButterLobster", "GarlicButterLobster", 1, CraftingStationType.CookingPot, new[] { ("SpinyLobster", 1), ("HerbButter", 1), ("RoastedGarlicPowder", 1) });
            rec("124_ChargrilledOctopus", "ChargrilledOctopus", 1, CraftingStationType.Campfire, new[] { ("ReefOctopus", 1), ("SmokedPaprika", 1), ("SunflowerCookingOil", 1) });
            rec("125_SmokedEelSkewers", "SmokedEelSkewers", 1, CraftingStationType.Campfire, new[] { ("MorayEel", 1), ("HoneyGlaze", 1), ("FermentedSoySauce", 1) });
            rec("126_OysterRockefeller", "OysterRockefeller", 1, CraftingStationType.CookingPot, new[] { ("RockOyster", 1), ("HerbButter", 1), ("DriedHerbMix", 1) });
            rec("127_SpicyMantisGrill", "SpicyMantisGrill", 1, CraftingStationType.Campfire, new[] { ("MantisShrimp", 1), ("CrushedChiliFlakes", 1), ("SpicyChiliOil", 1) });
            rec("128_GrilledSwordfishFillet", "GrilledSwordfishFillet", 1, CraftingStationType.Campfire, new[] { ("SilverSwordfish", 1), ("IslandBlackPepper", 1), ("CitrusVinegar", 1) });

            rec("129_IslandBouillabaisse", "IslandBouillabaisse", 1, CraftingStationType.CookingPot, new[] { ("SeaBass", 1), ("CoralGrouper", 1), ("RichFishStock", 1), ("StarAnise", 1) });
            rec("130_KelpDashiMisoSoup", "KelpDashiMisoSoup", 1, CraftingStationType.CookingPot, new[] { ("GreenKelp", 1), ("TidepoolGoby", 1), ("DashiKelpBroth", 1), ("FermentedMiso", 1) });
            rec("131_CreamyClamChowder", "CreamyClamChowder", 1, CraftingStationType.CookingPot, new[] { ("SandDollarClam", 1), ("Potato", 1), ("ShellfishBisqueBase", 1), ("HerbButter", 1) });
            rec("132_SpicyTomYumPrawn", "SpicyTomYumPrawn", 1, CraftingStationType.CookingPot, new[] { ("TigerPrawn", 1), ("ChiliPepper", 1), ("FishSauce", 1), ("CitrusVinegar", 1) });
            rec("133_CoconutCrabCurry", "CoconutCrabCurry", 1, CraftingStationType.CookingPot, new[] { ("KingCrab", 1), ("CoconutCream", 1), ("TurmericPowder", 1), ("CuminSeed", 1) });
            rec("134_GrouperGingerBroth", "GrouperGingerBroth", 1, CraftingStationType.CookingPot, new[] { ("RedGrouper", 1), ("GingerRoot", 1), ("RichFishStock", 1), ("RefinedSeaSalt", 1) });
            rec("135_AbyssalLanternConsomme", "AbyssalLanternConsomme", 1, CraftingStationType.CookingPot, new[] { ("MoonlightLanternfish", 1), ("AbyssalAngler", 1), ("DashiKelpBroth", 1), ("StarAnise", 1) });
            rec("136_AbaloneGinsengStew", "AbaloneGinsengStew", 1, CraftingStationType.CookingPot, new[] { ("SpottedAbalone", 1), ("SunRoot", 1), ("BoneBroth", 1), ("CinnamonBark", 1) });
            rec("137_CaviarVelvetBisque", "CaviarVelvetBisque", 1, CraftingStationType.CookingPot, new[] { ("GoldenCaviar", 1), ("CoastalScallop", 1), ("ShellfishBisqueBase", 1), ("CoconutCream", 1) });
            rec("138_FishermanHotpot", "FishermanHotpot", 1, CraftingStationType.CookingPot, new[] { ("LagoonBream", 1), ("BlueMussel", 1), ("RazorClam", 1), ("SpicyChiliOil", 1) });

            rec("139_BlackPepperKingCrab", "BlackPepperKingCrab", 1, CraftingStationType.CookingPot, new[] { ("KingCrab", 1), ("IslandBlackPepper", 1), ("OysterGlaze", 1), ("RoastedGarlicPowder", 1) });
            rec("140_ChiliGarlicSquid", "ChiliGarlicSquid", 1, CraftingStationType.CookingPot, new[] { ("ObsidianSquid", 1), ("SpicyChiliOil", 1), ("RoastedGarlicPowder", 1) });
            rec("141_TamarindMahiGlaze", "TamarindMahiGlaze", 1, CraftingStationType.CookingPot, new[] { ("MahiMahi", 1), ("TamarindPaste", 1), ("FishSauce", 1) });
            rec("142_HoneyGlazedSalmon", "HoneyGlazedSalmon", 1, CraftingStationType.CookingPot, new[] { ("IslandSalmon", 1), ("HoneyGlaze", 1), ("FermentedSoySauce", 1) });
            rec("143_ButterSearedScallops", "ButterSearedScallops", 1, CraftingStationType.CookingPot, new[] { ("CoastalScallop", 1), ("HerbButter", 1), ("SmokedPaprika", 1) });
            rec("144_OysterSauceKelpStirFry", "OysterSauceKelpStirFry", 1, CraftingStationType.CookingPot, new[] { ("WakameFrond", 1), ("StripedTriggerfish", 1), ("OysterGlaze", 1), ("SunflowerCookingOil", 1) });
            rec("145_CrispyBatteredCod", "CrispyBatteredCod", 1, CraftingStationType.CookingPot, new[] { ("DeepCod", 1), ("SeasonedBatter", 1), ("SunflowerCookingOil", 1) });
            rec("146_CitrusPanFlounder", "CitrusPanFlounder", 1, CraftingStationType.CookingPot, new[] { ("SandFlounder", 1), ("CitrusVinegar", 1), ("SunflowerCookingOil", 1) });
            rec("147_CuminSearedBarracuda", "CuminSearedBarracuda", 1, CraftingStationType.CookingPot, new[] { ("BarredBarracuda", 1), ("CuminSeed", 1), ("EmberSpiceRub", 1) });
            rec("148_TurmericCatfishSkillet", "TurmericCatfishSkillet", 1, CraftingStationType.CookingPot, new[] { ("EmeraldCatfish", 1), ("TurmericPowder", 1), ("FishSauce", 1) });

            rec("149_LagoonCeviche", "LagoonCeviche", 1, CraftingStationType.Hand, new[] { ("BlueTang", 1), ("ClownWrasse", 1), ("CitrusVinegar", 1), ("CrushedChiliFlakes", 1) });
            rec("150_NoriTunaRoll", "NoriTunaRoll", 2, CraftingStationType.Hand, new[] { ("BluefinTuna", 1), ("NoriSheet", 1), ("FermentedSoySauce", 1) });
            rec("151_SeaUrchinNigiri", "SeaUrchinNigiri", 2, CraftingStationType.Hand, new[] { ("SeaUrchin", 1), ("NoriSheet", 1), ("SmokedSeaweedFlakes", 1) });
            rec("152_SeaGrapeCitrusSalad", "SeaGrapeCitrusSalad", 1, CraftingStationType.Hand, new[] { ("SeaGrapes", 1), ("SunsetAngelfish", 1), ("CitrusVinegar", 1), ("WildMint", 1) });
            rec("153_PickledHerringMullet", "PickledHerringMullet", 1, CraftingStationType.Hand, new[] { ("SpottedMullet", 1), ("PicklingBrine", 1), ("Onion", 1) });
            rec("154_CoconutRedDulseWrap", "CoconutRedDulseWrap", 1, CraftingStationType.Hand, new[] { ("RedDulse", 1), ("FlatbreadDough", 1), ("CoconutCream", 1) });
            rec("155_ChilledMusselVinaigrette", "ChilledMusselVinaigrette", 1, CraftingStationType.Hand, new[] { ("BlueMussel", 1), ("PicklingBrine", 1), ("DriedHerbMix", 1) });
            rec("156_GoldenCaviarCanape", "GoldenCaviarCanape", 2, CraftingStationType.Hand, new[] { ("GoldenCaviar", 1), ("FlatbreadDough", 1), ("HerbButter", 1) });
            rec("157_WakameCucumberSalad", "WakameCucumberSalad", 1, CraftingStationType.Hand, new[] { ("WakameFrond", 1), ("SeaGrapes", 1), ("FermentedMiso", 1), ("CitrusVinegar", 1) });
            rec("158_SmokedParrotfishTartare", "SmokedParrotfishTartare", 1, CraftingStationType.Hand, new[] { ("ReefParrotfish", 1), ("SmokedSeaweedFlakes", 1), ("TamarindPaste", 1) });

            rec("159_SailorFishPie", "SailorFishPie", 1, CraftingStationType.CookingPot, new[] { ("DeepCod", 1), ("FlatbreadDough", 1), ("HerbButter", 1), ("Potato", 1) });
            rec("160_BakedHalibutEnPapillote", "BakedHalibutEnPapillote", 1, CraftingStationType.CookingPot, new[] { ("KingHalibut", 1), ("DriedHerbMix", 1), ("CitrusVinegar", 1), ("HerbButter", 1) });
            rec("161_StuffedGiantClamBake", "StuffedGiantClamBake", 1, CraftingStationType.CookingPot, new[] { ("GiantClam", 1), ("SeasonedBatter", 1), ("SmokedPaprika", 1), ("HerbButter", 1) });
            rec("162_SeaCucumberBraise", "SeaCucumberBraise", 1, CraftingStationType.CookingPot, new[] { ("SeaCucumber", 1), ("OysterGlaze", 1), ("StarAnise", 1), ("CinnamonBark", 1) });
            rec("163_CrimsonOarfishBanquet", "CrimsonOarfishBanquet", 1, CraftingStationType.CookingPot, new[] { ("CrimsonOarfish", 1), ("EmberSpiceRub", 1), ("HoneyGlaze", 1), ("GoldenCaviar", 1) });
            rec("164_EmberCalderaSeafoodPaella", "EmberCalderaSeafoodPaella", 1, CraftingStationType.CookingPot, new[] { ("TigerPrawn", 1), ("RazorClam", 1), ("SmokedPaprika", 1), ("TurmericPowder", 1) });
            rec("165_CoastalSmokedPlatter", "CoastalSmokedPlatter", 1, CraftingStationType.CookingPot, new[] { ("Lionfish", 1), ("SpottedPuffer", 1), ("SmokedSeaweedFlakes", 1), ("PicklingBrine", 1) });
            rec("166_ReefKingSurfAndTurf", "ReefKingSurfAndTurf", 1, CraftingStationType.CookingPot, new[] { ("SpinyLobster", 1), ("RawMeat", 1), ("BoneBroth", 1), ("IslandBlackPepper", 1) });
            rec("167_RoyalTidepoolRamen", "RoyalTidepoolRamen", 1, CraftingStationType.CookingPot, new[] { ("ObsidianSquid", 1), ("FlatbreadDough", 1), ("DashiKelpBroth", 1), ("FermentedMiso", 1) });
            rec("168_SovereignOceanFeast", "SovereignOceanFeast", 1, CraftingStationType.CookingPot, new[] { ("CrimsonOarfish", 1), ("SpinyLobster", 1), ("GoldenCaviar", 1), ("EmberSpiceRub", 1) });

            // C. Alternate Culinary Pairings (169..190) — extra flexibility in CookingPot
            rec("169_SpicySardinePot", "CharredSardineSkewer", 2, CraftingStationType.CookingPot, new[] { ("SilverSardine", 2), ("EmberSpiceRub", 1) });
            rec("170_HerbTroutGrill", "SnapperHerbRoast", 1, CraftingStationType.CookingPot, new[] { ("CoastalTrout", 1), ("DriedHerbMix", 1), ("HerbButter", 1) });
            rec("171_PerchGingerBroth", "GrouperGingerBroth", 1, CraftingStationType.CookingPot, new[] { ("LagoonPerch", 1), ("GingerRoot", 1), ("DashiKelpBroth", 1) });
            rec("172_SimpleTunaRoll", "NoriTunaRoll", 1, CraftingStationType.CookingPot, new[] { ("IslandSalmon", 1), ("NoriSheet", 1), ("FermentedSoySauce", 1) });
            rec("173_MusselChowder", "CreamyClamChowder", 1, CraftingStationType.CookingPot, new[] { ("BlueMussel", 2), ("Potato", 1), ("CoconutCream", 1) });
            rec("174_ClamBisquePot", "CaviarVelvetBisque", 1, CraftingStationType.CookingPot, new[] { ("GiantClam", 1), ("ShellfishBisqueBase", 1), ("TurmericPowder", 1) });
            rec("175_GrilledOctopusChili", "ChargrilledOctopus", 1, CraftingStationType.CookingPot, new[] { ("ReefOctopus", 1), ("SpicyChiliOil", 1), ("RefinedSeaSalt", 1) });
            rec("176_HoneyEelPot", "SmokedEelSkewers", 2, CraftingStationType.CookingPot, new[] { ("MorayEel", 1), ("HoneyGlaze", 1), ("CinnamonBark", 1) });
            rec("177_SeaweedMisoQuick", "KelpDashiMisoSoup", 2, CraftingStationType.CookingPot, new[] { ("WakameFrond", 1), ("FermentedMiso", 1), ("DashiKelpBroth", 1) });
            rec("178_FishermanStewAlt", "FishermanHotpot", 1, CraftingStationType.CookingPot, new[] { ("SeaBass", 1), ("TigerPrawn", 1), ("SpicyChiliOil", 1) });
            rec("179_TamarindSnapper", "TamarindMahiGlaze", 1, CraftingStationType.CookingPot, new[] { ("GoldenSnapper", 1), ("TamarindPaste", 1), ("RefinedSeaSalt", 1) });
            rec("180_PepperSwordfish", "GrilledSwordfishFillet", 1, CraftingStationType.CookingPot, new[] { ("SilverSwordfish", 1), ("IslandBlackPepper", 1), ("HerbButter", 1) });
            rec("181_QuickCaviarBite", "GoldenCaviarCanape", 1, CraftingStationType.CookingPot, new[] { ("GoldenCaviar", 1), ("FlatbreadDough", 1) });
            rec("182_SmokedDulseFlakes", "SmokedSeaweedFlakes", 3, CraftingStationType.Campfire, new[] { ("RedDulse", 2), ("RefinedSeaSalt", 1) });
            rec("183_GarlicPrawnSkillet", "SpicyMantisGrill", 1, CraftingStationType.CookingPot, new[] { ("TigerPrawn", 2), ("RoastedGarlicPowder", 1), ("HerbButter", 1) });
            rec("184_BoarBoneHotpot", "ReefKingSurfAndTurf", 1, CraftingStationType.CookingPot, new[] { ("CookedMeat", 1), ("KingCrab", 1), ("BoneBroth", 1) });
            rec("185_AbyssalSquidRamen", "RoyalTidepoolRamen", 1, CraftingStationType.CookingPot, new[] { ("MoonlightLanternfish", 1), ("FlatbreadDough", 1), ("DashiKelpBroth", 1) });
            rec("186_CuminCatfishAlt", "TurmericCatfishSkillet", 1, CraftingStationType.CookingPot, new[] { ("EmeraldCatfish", 1), ("CuminSeed", 1), ("SunflowerCookingOil", 1) });
            rec("187_CitrusSnapperPan", "CitrusPanFlounder", 1, CraftingStationType.CookingPot, new[] { ("CoastalMackerel", 1), ("CitrusVinegar", 1), ("RefinedSeaSalt", 1) });
            rec("188_ScallopHerbBake", "OysterRockefeller", 1, CraftingStationType.CookingPot, new[] { ("CoastalScallop", 2), ("DriedHerbMix", 1), ("HerbButter", 1) });
        }
    }
}
