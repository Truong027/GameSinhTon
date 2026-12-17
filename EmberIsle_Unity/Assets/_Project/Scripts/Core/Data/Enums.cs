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
        HeartyStew = 32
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
