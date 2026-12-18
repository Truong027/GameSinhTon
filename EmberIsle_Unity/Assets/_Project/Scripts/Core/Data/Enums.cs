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
        AloeSalve = 132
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
        Smelter = 3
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
        BrazierPalisade = 12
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
        MushroomCluster = 4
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
        WindAmbient = 31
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
