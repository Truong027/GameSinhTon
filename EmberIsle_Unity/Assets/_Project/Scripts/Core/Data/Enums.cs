namespace EmberIsle.Core
{
    public enum GameModeType
    {
        Survival = 0,
        BloodMoonHardcore = 1,
        CozySandbox = 2
    }

    public enum ItemCategory
    {
        Resource = 0,
        Tool = 1,
        Weapon = 2,
        Ammo = 3,
        Food = 4,
        Consumable = 5,
        Farming = 6,
        Relic = 7,
        Narrative = 8,
        Deployable = 9
    }

    public enum ItemMeshShape
    {
        WoodLog = 0,
        StickBundle = 1,
        FlintStone = 2,
        IronOre = 3,
        IronIngot = 4,
        PlantFiber = 5,
        StoneAxe = 6,
        StonePickaxe = 7,
        Torch = 8,
        HuntingBow = 9,
        WoodArrow = 10,
        CampfireKit = 11,
        RawMeat = 12,
        CookedMeat = 13,
        BurntMeat = 14,
        WildBerry = 15,
        GlowMushroom = 16,
        MushroomSoup = 17,
        WaterFlask = 18,
        HerbBandage = 19,
        BerrySeed = 20,
        AncientShard = 21,
        RadioBattery = 22,
        CastawayJournal = 23,
        EmberHerbSeed = 24,
        EmberHerb = 25,
        SunRootSeed = 26,
        SunRoot = 27,
        FishingRod = 28,
        CoastalTrout = 29,
        LagoonPerch = 30,
        GrilledFish = 31,
        HeartyStew = 32,

        // Gói 2 — Đợt 1: Gỗ, Đá, Khoáng sản, Hợp kim & Công cụ/Vũ khí (#34–#83)
        OakLog = 33,
        BirchLog = 34,
        CedarLog = 35,
        Driftwood = 36,
        Charcoal = 37,
        TreeResin = 38,
        WoodPlank = 39,
        HardwoodPlank = 40,
        Cobblestone = 41,
        Limestone = 42,
        Granite = 43,
        Basalt = 44,
        Obsidian = 45,
        Clay = 46,
        SandPile = 47,
        Coal = 48,
        CopperOre = 49,
        SilverOre = 50,
        GoldOre = 51,
        Sulfur = 52,
        SaltCrystal = 53,
        Quartz = 54,
        EmeraldGem = 55,
        RubyGem = 56,
        CopperIngot = 57,
        BronzeIngot = 58,
        SteelIngot = 59,
        SilverIngot = 60,
        GoldIngot = 61,
        IronNails = 62,
        CopperAxe = 63,
        IronAxe = 64,
        SteelAxe = 65,
        CopperPickaxe = 66,
        IronPickaxe = 67,
        SteelPickaxe = 68,
        FlintKnife = 69,
        CopperSword = 70,
        IronSword = 71,
        SteelMachete = 72,
        WoodSpear = 73,
        IronSpear = 74,
        ObsidianSpear = 75,
        CopperHoe = 76,
        IronShovel = 77,
        RepairHammer = 78,
        CompositeBow = 79,
        IronArrow = 80,
        SteelArrow = 81,
        FireArrow = 82,

        // Gói 2 — Đợt 2: Nông sản, Hạt giống, Cây ăn quả, Hoa & Thảo mộc (#84–#133)
        TurnipSeed = 83,
        Turnip = 84,
        CarrotSeed = 85,
        Carrot = 86,
        PotatoSeed = 87,
        Potato = 88,
        TomatoSeed = 89,
        Tomato = 90,
        CornSeed = 91,
        Corn = 92,
        WheatSeed = 93,
        Wheat = 94,
        CabbageSeed = 95,
        Cabbage = 96,
        PumpkinSeed = 97,
        Pumpkin = 98,
        StrawberrySeed = 99,
        Strawberry = 100,
        OnionSeed = 101,
        Onion = 102,
        GarlicSeed = 103,
        Garlic = 104,
        ChiliPepperSeed = 105,
        ChiliPepper = 106,
        RedApple = 107,
        GreenPear = 108,
        IslandPeach = 109,
        GoldenLemon = 110,
        WildOrange = 111,
        Coconut = 112,
        IslandBanana = 113,
        WildAcorn = 114,
        Sunflower = 115,
        WildLavender = 116,
        CrimsonRose = 117,
        CoastalDaisy = 118,
        GoldenMarigold = 119,
        NightLotus = 120,
        WildMint = 121,
        Chamomile = 122,
        AloeVera = 123,
        SilverSage = 124,
        GingerRoot = 125,
        WildHoneycomb = 126,
        WheatFlour = 127,
        BakedPotato = 128,
        RoastedCorn = 129,
        PumpkinSoup = 130,
        ChamomileTea = 131,
        AloeSalve = 132,

        // Gói 3 — Đợt 3: 50 Thủy hải sản + 30 Gia vị + 50 Món Ẩm thực (#134–#263)
        // A. Thủy hải sản sống (50) — #134..#183
        SilverSardine = 133,
        CoastalMackerel = 134,
        SandFlounder = 135,
        LagoonBream = 136,
        SpottedMullet = 137,
        GoldenSnapper = 138,
        SeaBass = 139,
        RedGrouper = 140,
        EmeraldCatfish = 141,
        TidepoolGoby = 142,
        ReefParrotfish = 143,
        BlueTang = 144,
        ClownWrasse = 145,
        Lionfish = 146,
        MorayEel = 147,
        StripedTriggerfish = 148,
        CoralGrouper = 149,
        SpottedPuffer = 150,
        BarredBarracuda = 151,
        SunsetAngelfish = 152,
        BluefinTuna = 153,
        IslandSalmon = 154,
        SilverSwordfish = 155,
        MahiMahi = 156,
        DeepCod = 157,
        MoonlightLanternfish = 158,
        ObsidianSquid = 159,
        KingHalibut = 160,
        AbyssalAngler = 161,
        CrimsonOarfish = 162,
        TigerPrawn = 163,
        KingCrab = 164,
        SpinyLobster = 165,
        RockOyster = 166,
        BlueMussel = 167,
        GiantClam = 168,
        CoastalScallop = 169,
        ReefOctopus = 170,
        SeaUrchin = 171,
        SpottedAbalone = 172,
        GreenKelp = 173,
        NoriSheet = 174,
        RedDulse = 175,
        SeaGrapes = 176,
        WakameFrond = 177,
        SeaCucumber = 178,
        SandDollarClam = 179,
        RazorClam = 180,
        MantisShrimp = 181,
        GoldenCaviar = 182,

        // B. Gia vị & Nguyên liệu nấu ăn (30) — #184..#213
        RefinedSeaSalt = 183,
        IslandBlackPepper = 184,
        SmokedPaprika = 185,
        CrushedChiliFlakes = 186,
        TurmericPowder = 187,
        CinnamonBark = 188,
        StarAnise = 189,
        CuminSeed = 190,
        DriedHerbMix = 191,
        RoastedGarlicPowder = 192,
        SunflowerCookingOil = 193,
        CoconutCream = 194,
        FishSauce = 195,
        FermentedSoySauce = 196,
        OysterGlaze = 197,
        CitrusVinegar = 198,
        HoneyGlaze = 199,
        SpicyChiliOil = 200,
        HerbButter = 201,
        TamarindPaste = 202,
        DashiKelpBroth = 203,
        RichFishStock = 204,
        ShellfishBisqueBase = 205,
        BoneBroth = 206,
        FermentedMiso = 207,
        SeasonedBatter = 208,
        FlatbreadDough = 209,
        PicklingBrine = 210,
        SmokedSeaweedFlakes = 211,
        EmberSpiceRub = 212,

        // C. Món Ẩm thực đặc trưng có Buff riêng (50) — #214..#263
        CharredSardineSkewer = 213,
        MackerelSaltGrill = 214,
        SnapperHerbRoast = 215,
        EmberSpicedTunaSteak = 216,
        GarlicButterLobster = 217,
        ChargrilledOctopus = 218,
        SmokedEelSkewers = 219,
        OysterRockefeller = 220,
        SpicyMantisGrill = 221,
        GrilledSwordfishFillet = 222,
        IslandBouillabaisse = 223,
        KelpDashiMisoSoup = 224,
        CreamyClamChowder = 225,
        SpicyTomYumPrawn = 226,
        CoconutCrabCurry = 227,
        GrouperGingerBroth = 228,
        AbyssalLanternConsomme = 229,
        AbaloneGinsengStew = 230,
        CaviarVelvetBisque = 231,
        FishermanHotpot = 232,
        BlackPepperKingCrab = 233,
        ChiliGarlicSquid = 234,
        TamarindMahiGlaze = 235,
        HoneyGlazedSalmon = 236,
        ButterSearedScallops = 237,
        OysterSauceKelpStirFry = 238,
        CrispyBatteredCod = 239,
        CitrusPanFlounder = 240,
        CuminSearedBarracuda = 241,
        TurmericCatfishSkillet = 242,
        LagoonCeviche = 243,
        NoriTunaRoll = 244,
        SeaUrchinNigiri = 245,
        SeaGrapeCitrusSalad = 246,
        PickledHerringMullet = 247,
        CoconutRedDulseWrap = 248,
        ChilledMusselVinaigrette = 249,
        GoldenCaviarCanape = 250,
        WakameCucumberSalad = 251,
        SmokedParrotfishTartare = 252,
        SailorFishPie = 253,
        BakedHalibutEnPapillote = 254,
        StuffedGiantClamBake = 255,
        SeaCucumberBraise = 256,
        CrimsonOarfishBanquet = 257,
        EmberCalderaSeafoodPaella = 258,
        CoastalSmokedPlatter = 259,
        ReefKingSurfAndTurf = 260,
        RoyalTidepoolRamen = 261,
        SovereignOceanFeast = 262,

        // D. Boats & Ocean Exploration (2) — #264..#265
        WoodenRaft = 263,
        ExplorerSailboat = 264,

        // E. V34a Cordage, Grass & Starter Harvesting Tools (6) — #266..#271
        FreshGrassBlade = 265,
        PlantString = 266,
        Twine = 267,
        ReinforcedRope = 268,
        FlintShears = 269,
        WoodSickle = 270,

        // F. V34b Geological Strata Drops & Full Shovel Suite (9) — #272..#280
        SoilClod = 271,
        GravelPile = 272,
        WoodShovel = 273,
        FlintShovel = 274,
        CopperShovel = 275,
        BronzeShovel = 276,
        SteelShovel = 277,
        GoldShovel = 278,
        ObsidianShovel = 279,

        // G. V34c Full 55-Item Tool/Rod/Bait Expansion (55) — #281..#335
        CopperShears = 280,
        BronzeShears = 281,
        IronShears = 282,
        SteelShears = 283,
        ObsidianShears = 284,

        FlintSickle = 285,
        CopperSickle = 286,
        BronzeSickle = 287,
        IronSickle = 288,
        SteelSickle = 289,
        ObsidianSickle = 290,

        WoodHoe = 291,
        FlintHoe = 292,
        BronzeHoe = 293,
        IronHoe = 294,
        SteelHoe = 295,
        ObsidianHoe = 296,

        WoodMallet = 297,
        FlintHammer = 298,
        CopperHammer = 299,
        BronzeHammer = 300,
        SteelHammer = 301,
        ObsidianHammer = 302,

        FlintSaw = 303,
        CopperSaw = 304,
        BronzeSaw = 305,
        IronSaw = 306,
        SteelSaw = 307,
        ObsidianSaw = 308,

        FlintChisel = 309,
        CopperChisel = 310,
        BronzeChisel = 311,
        IronChisel = 312,
        SteelChisel = 313,
        ObsidianChisel = 314,

        BronzeAxe = 315,
        SilverAxe = 316,
        GoldAxe = 317,
        ObsidianAxe = 318,
        CrystalAxe = 319,

        BronzePickaxe = 320,
        SilverPickaxe = 321,
        GoldPickaxe = 322,
        ObsidianPickaxe = 323,
        CrystalPickaxe = 324,

        BambooFishingRod = 325,
        ReinforcedFishingRod = 326,
        CarbonFishingRod = 327,
        CrystalFishingRod = 328,

        EarthwormBait = 329,
        BerryLure = 330,
        ShrimpBait = 331,
        GlowWormLure = 332,
        SpinnerLure = 333,
        AbyssalCrystalLure = 334
    }

    public enum VoxelStratumKind
    {
        Soil = 0,
        Sand = 1,
        SwampMud = 2,
        Gravel = 3,
        Stone = 4,
        Granite = 5,
        Basalt = 6,
        Bedrock = 7,
        DeepRock = 8
    }

    public enum ToolSpecialtyKind
    {
        None = 0,
        Axe = 1,
        Pickaxe = 2,
        Shovel = 3,
        Shears = 4,
        Sickle = 5,
        Hoe = 6,
        Hammer = 7,
        Saw = 8,
        Chisel = 9,
        FishingRod = 10,
        Bait = 11
    }

    public enum BoatKind
    {
        None = 0,
        WoodenRaft = 1,
        ExplorerSailboat = 2
    }

    public enum FishingVisualPhase
    {
        None = 0,
        Casting = 1,
        Waiting = 2,
        Biting = 3,
        Reeling = 4
    }

    public enum FoodBuffType
    {
        None = 0,
        SwiftStride = 1,
        IronLungs = 2,
        VitalityRegen = 3,
        EmberWarmth = 4,
        OceanHydration = 5,
        LumberjackMight = 6,
        MinerFocus = 7,
        HunterStrike = 8,
        AnglerLuck = 9,
        ShadowWard = 10,
        BloodMoonFury = 11,
        SovereignFeast = 12
    }

    public enum ItemTier
    {
        Wood = 0,
        Stone = 1,
        Copper = 2,
        Iron = 3,
        Steel = 4,
        Obsidian = 5
    }

    public enum CraftingStationType
    {
        Hand = 0,
        Campfire = 1,
        Workbench = 2,
        Smelter = 3,
        CookingPot = 4
    }

    public enum BuildPieceType
    {
        Floor = 0,
        Wall = 1,
        Doorway = 2,
        Roof = 3,
        Campfire = 4,
        Workbench = 5,
        RespawnBed = 6,
        StorageChest = 7,
        SpikeTrap = 8,
        CropPlot = 9,
        StoneSmelter = 10,
        DeadfallTrap = 11,
        BrazierPalisade = 12,
        CookingPot = 13
    }

    public enum RecipeCraftStatus
    {
        Craftable = 0,
        MissingIngredients = 1,
        NeedsStation = 2
    }

    public enum ResourceNodeKind
    {
        PineTree = 0,
        FlintBoulder = 1,
        IronVein = 2,
        BerryBush = 3,
        MushroomCluster = 4,
        DryGrass = 5
    }

    public enum SfxKind
    {
        WoodChop = 0,
        RockHit = 1,
        BushRustle = 2,
        PickupPop = 3,
        CraftChime = 4,
        BuildSnap = 5,
        FireCrackle = 6,
        MeatSizzle = 7,
        BowShot = 8,
        Footstep = 9,
        PlayerHurt = 10,
        BloodMoonHorn = 11,
        StalkerHiss = 12,
        BoarGrunt = 13,
        UiClick = 14,
        CookComplete = 15,
        RegionDiscover = 16,
        CrateOpen = 17,
        WaterSplash = 18,
        RainAmbient = 19,
        FootstepSand = 20,
        FootstepDirt = 21,
        FootstepGrass = 22,
        FootstepRock = 23,
        FootstepWood = 24,
        FootstepWater = 25,
        UiPickup = 26,
        UiPlace = 27,
        UiSplit = 28,
        HarvestPop = 29,
        EquipSwitch = 30,
        WindAmbient = 31,
        ShovelDigSoil = 32,
        ShovelDigSand = 33,
        PickaxeHitStone = 34,
        PickaxeHitMetalOre = 35,
        PickaxeBreakCrystal = 36,
        RockShatter = 37,
        ToolSwing = 38,
        CaveDrip = 39,
        CaveRumble = 40
    }

    public enum AdaptiveMusicState
    {
        DayExploration = 0,
        NightMystery = 1,
        CaveDepths = 2,
        BloodMoonCombat = 3
    }

    public enum UndergroundOreKind
    {
        Coal = 0,
        Copper = 1,
        Iron = 2,
        SilverQuartz = 3,
        Gold = 4,
        GemCluster = 5,
        ObsidianShard = 6
    }

    public enum AmbientLoopKind
    {
        OceanSurf = 0,
        ForestWindBirds = 1,
        SwampInsects = 2,
        DesertWind = 3,
        DarkCursedDrone = 4,
        SacredHeavenChimes = 5,
        RainStorm = 6,
        CaveDeepRumble = 7
    }

    public enum CameraViewMode
    {
        FirstPerson = 0,
        ThirdPersonBack = 1,
        ThirdPersonFront = 2
    }

    public enum GroundSurfaceKind
    {
        Sand = 0,
        Dirt = 1,
        Grass = 2,
        Rock = 3,
        Wood = 4,
        Water = 5
    }

    public enum RegionId
    {
        CastawayCove = 0,
        WhisperingPines = 1,
        ShipwreckReef = 2,
        EmeraldLagoon = 3,
        SignalCliffs = 4,
        AshenCaldera = 5
    }

    public enum WeatherState
    {
        Clear = 0,
        CoastalMist = 1,
        Rainstorm = 2,
        Ashfall = 3
    }
}
