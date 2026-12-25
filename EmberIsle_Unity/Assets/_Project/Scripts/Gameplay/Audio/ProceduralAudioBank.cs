using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    /// <summary>
    /// v35b AAA 44.1 kHz Multi-Layer Procedural Audio Bank:
    /// - 3-layer acoustic synthesis (Attack Transient + Mid Body + Tail/Debris/Resonance)
    /// - 3-4 Round-Robin pitch/timbre variants for high-frequency gameplay SFX (41 SfxKind entries)
    /// - 8 seamless looping 44.1 kHz ambient beds for biome, weather, and subterranean acoustics
    /// Zero runtime GC during playback (synthesized once at Awake).
    /// </summary>
    public static class ProceduralAudioBank
    {
        public const int SampleRateHz = 44100;

        private static Dictionary<SfxKind, AudioClip[]> _cachedVariants;
        private static Dictionary<AmbientLoopKind, AudioClip> _cachedAmbientLoops;

        public static Dictionary<SfxKind, AudioClip> BuildAllClips()
        {
            var variants = BuildAllVariantClips();
            var single = new Dictionary<SfxKind, AudioClip>(variants.Count);
            foreach (var kv in variants)
            {
                if (kv.Value != null && kv.Value.Length > 0)
                {
                    single[kv.Key] = kv.Value[0];
                }
            }
            return single;
        }

        public static Dictionary<SfxKind, AudioClip[]> BuildAllVariantClips()
        {
            if (_cachedVariants != null &&
                _cachedVariants.TryGetValue(SfxKind.WoodChop, out AudioClip[] sample) &&
                sample != null && sample.Length > 0 && sample[0] != null)
            {
                return _cachedVariants;
            }

            var d = new Dictionary<SfxKind, AudioClip[]>(48)
            {
                [SfxKind.WoodChop] = MakeVariants(3, (v, s) => MakeLayeredWoodChop($"SFX_WoodChop_{v}", s, v)),
                [SfxKind.RockHit] = MakeVariants(3, (v, s) => MakeLayeredStoneHit($"SFX_RockHit_{v}", s, v, 720f + v * 75f, 0.20f)),
                [SfxKind.BushRustle] = MakeVariants(3, (v, s) => MakeLayeredBrush($"SFX_BushRustle_{v}", s, 0.26f, 0.34f, 0.38f + v * 0.08f)),
                [SfxKind.PickupPop] = Single(MakeLayeredTone("SFX_PickupPop", 0.12f, 520f, 920f, 0.28f, 1.5f)),
                [SfxKind.CraftChime] = Single(MakeLayeredChord("SFX_CraftChime", 0.34f, 440f, 659.25f, 880f, 0.36f)),
                [SfxKind.BuildSnap] = MakeVariants(2, (v, s) => MakeLayeredPercussive($"SFX_BuildSnap_{v}", 0.17f, 340f + v * 45f, 115f, 0.26f, s, 0.65f)),
                [SfxKind.FireCrackle] = Single(MakeFireCrackle("SFX_FireCrackle", 0.42f, 11)),
                [SfxKind.MeatSizzle] = Single(MakeLayeredBrush("SFX_MeatSizzle", 23, 0.34f, 0.28f, 0.72f)),
                [SfxKind.BowShot] = Single(MakeLayeredBowShot("SFX_BowShot", 31)),
                [SfxKind.Footstep] = MakeVariants(4, (v, s) => MakeLayeredFootstep($"SFX_Footstep_{v}", s, GroundSurfaceKind.Dirt, v)),
                [SfxKind.PlayerHurt] = Single(MakeLayeredTone("SFX_PlayerHurt", 0.24f, 185f, 76f, 0.42f, 2.1f)),
                [SfxKind.BloodMoonHorn] = Single(MakeBloodMoonHorn("SFX_BloodMoonHorn")),
                [SfxKind.StalkerHiss] = Single(MakeStalkerHiss("SFX_StalkerHiss", 47)),
                [SfxKind.BoarGrunt] = Single(MakeLayeredTone("SFX_BoarGrunt", 0.24f, 145f, 82f, 0.38f, 1.6f)),
                [SfxKind.UiClick] = Single(MakeLayeredTone("SFX_UiClick", 0.055f, 760f, 520f, 0.18f, 2.0f)),
                [SfxKind.CookComplete] = Single(MakeLayeredChord("SFX_CookComplete", 0.32f, 587.33f, 880f, 1174.66f, 0.34f)),
                [SfxKind.RegionDiscover] = Single(MakeLayeredChord("SFX_RegionDiscover", 0.90f, 329.63f, 493.88f, 659.25f, 0.40f)),
                [SfxKind.CrateOpen] = Single(MakeLayeredPercussive("SFX_CrateOpen", 0.26f, 240f, 95f, 0.42f, 59, 0.58f)),
                [SfxKind.WaterSplash] = MakeVariants(3, (v, s) => MakeWaterSplash($"SFX_WaterSplash_{v}", s, 0.32f + v * 0.04f)),
                [SfxKind.RainAmbient] = Single(MakeLayeredBrush("SFX_RainAmbient", 71, 0.55f, 0.18f, 0.58f)),
                [SfxKind.FootstepSand] = MakeVariants(4, (v, s) => MakeLayeredFootstep($"SFX_FootstepSand_{v}", s, GroundSurfaceKind.Sand, v)),
                [SfxKind.FootstepDirt] = MakeVariants(4, (v, s) => MakeLayeredFootstep($"SFX_FootstepDirt_{v}", s, GroundSurfaceKind.Dirt, v)),
                [SfxKind.FootstepGrass] = MakeVariants(4, (v, s) => MakeLayeredFootstep($"SFX_FootstepGrass_{v}", s, GroundSurfaceKind.Grass, v)),
                [SfxKind.FootstepRock] = MakeVariants(4, (v, s) => MakeLayeredFootstep($"SFX_FootstepRock_{v}", s, GroundSurfaceKind.Rock, v)),
                [SfxKind.FootstepWood] = MakeVariants(4, (v, s) => MakeLayeredFootstep($"SFX_FootstepWood_{v}", s, GroundSurfaceKind.Wood, v)),
                [SfxKind.FootstepWater] = MakeVariants(4, (v, s) => MakeLayeredFootstep($"SFX_FootstepWater_{v}", s, GroundSurfaceKind.Water, v)),
                [SfxKind.UiPickup] = Single(MakeLayeredTone("SFX_UiPickup", 0.06f, 560f, 880f, 0.18f, 1.5f)),
                [SfxKind.UiPlace] = Single(MakeLayeredTone("SFX_UiPlace", 0.065f, 620f, 400f, 0.19f, 1.8f)),
                [SfxKind.UiSplit] = Single(MakeLayeredTone("SFX_UiSplit", 0.07f, 780f, 1040f, 0.17f, 1.5f)),
                [SfxKind.HarvestPop] = Single(MakeLayeredChord("SFX_HarvestPop", 0.19f, 480f, 720f, 960f, 0.30f)),
                [SfxKind.EquipSwitch] = Single(MakeLayeredTone("SFX_EquipSwitch", 0.085f, 300f, 460f, 0.19f, 1.4f)),
                [SfxKind.WindAmbient] = Single(MakeLayeredBrush("SFX_WindAmbient", 97, 0.65f, 0.14f, 0.22f)),

                // v35b Specialized Mining, Excavation & Cave Acoustic SFX (with Round-Robin variants)
                [SfxKind.ShovelDigSoil] = MakeVariants(4, (v, s) => MakeShovelDig($"SFX_ShovelSoil_{v}", s, false, v)),
                [SfxKind.ShovelDigSand] = MakeVariants(4, (v, s) => MakeShovelDig($"SFX_ShovelSand_{v}", s, true, v)),
                [SfxKind.PickaxeHitStone] = MakeVariants(4, (v, s) => MakeLayeredStoneHit($"SFX_PickStone_{v}", s, v, 860f + v * 90f, 0.22f)),
                [SfxKind.PickaxeHitMetalOre] = MakeVariants(4, (v, s) => MakePickaxeMetalOre($"SFX_PickMetal_{v}", s, v)),
                [SfxKind.PickaxeBreakCrystal] = MakeVariants(3, (v, s) => MakeCrystalShatter($"SFX_Crystal_{v}", s, v)),
                [SfxKind.RockShatter] = MakeVariants(3, (v, s) => MakeRockShatter($"SFX_RockShatter_{v}", s, v)),
                [SfxKind.ToolSwing] = MakeVariants(3, (v, s) => MakeToolSwing($"SFX_ToolSwing_{v}", s, v)),
                [SfxKind.CaveDrip] = MakeVariants(4, (v, s) => MakeCaveDrip($"SFX_CaveDrip_{v}", s, v)),
                [SfxKind.CaveRumble] = Single(MakeCaveRumbleBurst("SFX_CaveRumble", 173))
            };
            _cachedVariants = d;
            return d;
        }

        public static Dictionary<AmbientLoopKind, AudioClip> BuildAmbientLoops()
        {
            if (_cachedAmbientLoops != null &&
                _cachedAmbientLoops.TryGetValue(AmbientLoopKind.OceanSurf, out AudioClip sample) &&
                sample != null)
            {
                return _cachedAmbientLoops;
            }

            var dict = new Dictionary<AmbientLoopKind, AudioClip>(8)
            {
                [AmbientLoopKind.OceanSurf] = MakeOceanSurfLoop("AMB_OceanSurf", 4.5f, 1001),
                [AmbientLoopKind.ForestWindBirds] = MakeForestWindBirdsLoop("AMB_ForestWindBirds", 4.8f, 1002),
                [AmbientLoopKind.SwampInsects] = MakeSwampInsectsLoop("AMB_SwampInsects", 4.2f, 1003),
                [AmbientLoopKind.DesertWind] = MakeDesertWindLoop("AMB_DesertWind", 4.5f, 1004),
                [AmbientLoopKind.DarkCursedDrone] = MakeDarkDroneLoop("AMB_DarkCursedDrone", 4.8f, 1005),
                [AmbientLoopKind.SacredHeavenChimes] = MakeSacredChimesLoop("AMB_SacredHeavenChimes", 5.0f, 1006),
                [AmbientLoopKind.RainStorm] = MakeRainStormLoop("AMB_RainStorm", 4.0f, 1007),
                [AmbientLoopKind.CaveDeepRumble] = MakeCaveDeepRumbleLoop("AMB_CaveDeepRumble", 5.0f, 1008)
            };
            _cachedAmbientLoops = dict;
            return dict;
        }

        private static AudioClip[] Single(AudioClip clip) => new[] { clip };

        private static AudioClip[] MakeVariants(int count, System.Func<int, int, AudioClip> factory)
        {
            var arr = new AudioClip[count];
            for (int i = 0; i < count; i++) arr[i] = factory(i, 313 + i * 97);
            return arr;
        }

        private static AudioClip MakeLayeredWoodChop(string name, int seed, int variant)
        {
            int n = Mathf.RoundToInt(SampleRateHz * (0.20f + variant * 0.015f));
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float lp = 0f;
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float sec = (float)i / SampleRateHz;
                // Layer 1: crisp bark crack transient
                float rawNoise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float crack = rawNoise * Mathf.Exp(-sec * 95f) * 0.65f;
                // Layer 2: hollow wood body resonance
                float freq = Mathf.Lerp(235f + variant * 18f, 78f, Mathf.Pow(t, 0.7f));
                phase += 2f * Mathf.PI * freq / SampleRateHz;
                float body = (Mathf.Sin(phase) * 0.75f + Mathf.Sin(phase * 1.92f) * 0.25f) * Mathf.Exp(-sec * 22f) * 0.78f;
                // Layer 3: splinter tail
                lp = Mathf.Lerp(lp, rawNoise, 0.24f);
                float tail = lp * Mathf.Exp(-sec * 14f) * 0.28f;
                data[i] = Mathf.Clamp((crack + body + tail) * 0.85f, -0.98f, 0.98f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeLayeredStoneHit(string name, int seed, int variant, float baseHz, float dur)
        {
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float ph1 = 0f, ph2 = 0f;
            float chipLP = 0f;
            for (int i = 0; i < n; i++)
            {
                float sec = (float)i / SampleRateHz;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                // Layer 1: sharp mineral spark strike
                float click = raw * Mathf.Exp(-sec * 180f) * 0.82f;
                // Layer 2: dense granite clack (dual inharmonic partials)
                ph1 += 2f * Mathf.PI * (baseHz * (1f - sec * 1.2f)) / SampleRateHz;
                ph2 += 2f * Mathf.PI * (baseHz * 1.67f) / SampleRateHz;
                float body = (Mathf.Sin(ph1) * 0.55f + Mathf.Sin(ph2) * 0.30f) * Mathf.Exp(-sec * 28f) * 0.62f;
                // Layer 3: pebble debris rattle
                chipLP = Mathf.Lerp(chipLP, raw, 0.42f);
                float debris = chipLP * Mathf.Exp(-sec * 18f) * 0.36f * (0.65f + 0.35f * Mathf.Sin(sec * 115f));
                data[i] = Mathf.Clamp((click + body + debris) * 0.85f, -0.98f, 0.98f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeShovelDig(string name, int seed, bool isSand, int variant)
        {
            float dur = isSand ? 0.28f : 0.25f;
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float lp = 0f, prev = 0f;
            float ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float sec = (float)i / SampleRateHz;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                // Layer 1: blade entry thud
                float f = Mathf.Lerp(isSand ? 160f : 120f + variant * 12f, 52f, t);
                ph += 2f * Mathf.PI * f / SampleRateHz;
                float thud = Mathf.Sin(ph) * Mathf.Exp(-sec * 26f) * (isSand ? 0.28f : 0.52f);
                // Layer 2: granular scoop friction
                lp = Mathf.Lerp(lp, raw, isSand ? 0.52f : 0.26f);
                float hp = raw - prev; prev = raw;
                float grain = (isSand ? (lp * 0.55f + hp * 0.45f) : (lp * 0.78f + hp * 0.22f));
                float scoopEnv = Mathf.Sin(Mathf.Clamp01(t * 1.15f) * Mathf.PI) * Mathf.Pow(1f - t, 0.85f);
                // Layer 3: loose soil/sand cascade
                float cascade = lp * Mathf.Clamp01((t - 0.18f) * 3f) * Mathf.Pow(1f - t, 1.4f) * (isSand ? 0.55f : 0.35f);
                data[i] = Mathf.Clamp((thud + grain * scoopEnv * 0.58f + cascade) * 0.88f, -0.98f, 0.98f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakePickaxeMetalOre(string name, int seed, int variant)
        {
            float dur = 0.42f;
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float f0 = 1380f + variant * 145f;
            for (int i = 0; i < n; i++)
            {
                float sec = (float)i / SampleRateHz;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                // Layer 1: bright iron-on-ore ping transient
                float strike = raw * Mathf.Exp(-sec * 210f) * 0.70f;
                // Layer 2: rock impact weight
                float rock = Mathf.Sin(2f * Mathf.PI * 240f * sec * (1f - sec * 0.6f)) * Mathf.Exp(-sec * 34f) * 0.38f;
                // Layer 3: singing metallic bell tail (characteristic "leng keng")
                float ring = (Mathf.Sin(2f * Mathf.PI * f0 * sec) * 0.45f
                            + Mathf.Sin(2f * Mathf.PI * (f0 * 1.54f) * sec) * 0.28f
                            + Mathf.Sin(2f * Mathf.PI * (f0 * 2.41f) * sec) * 0.18f) * Mathf.Exp(-sec * 8.5f);
                data[i] = Mathf.Clamp((strike + rock + ring * 0.68f) * 0.84f, -0.98f, 0.98f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeCrystalShatter(string name, int seed, int variant)
        {
            float dur = 0.48f;
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float[] freqs = { 1760f + variant * 190f, 2349f + variant * 120f, 3136f + variant * 160f, 4186f };
            for (int i = 0; i < n; i++)
            {
                float sec = (float)i / SampleRateHz;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                float chime = 0f;
                for (int k = 0; k < freqs.Length; k++)
                {
                    float delay = k * 0.018f;
                    if (sec >= delay)
                    {
                        float ls = sec - delay;
                        chime += Mathf.Sin(2f * Mathf.PI * freqs[k] * ls) * Mathf.Exp(-ls * (6.2f + k * 2.1f)) * (0.34f - k * 0.05f);
                    }
                }
                float sparkle = raw * Mathf.Exp(-sec * 65f) * 0.30f;
                data[i] = Mathf.Clamp((chime + sparkle) * 0.88f, -0.98f, 0.98f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeRockShatter(string name, int seed, int variant)
        {
            float dur = 0.56f;
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float lp = 0f;
            float ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float sec = (float)i / SampleRateHz;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                // Layer 1: heavy bass fracture
                ph += 2f * Mathf.PI * Mathf.Lerp(115f + variant * 12f, 36f, t) / SampleRateHz;
                float boom = Mathf.Sin(ph) * Mathf.Exp(-sec * 11f) * 0.68f;
                // Layer 2: sharp initial crack
                float crack = raw * Mathf.Exp(-sec * 60f) * 0.52f;
                // Layer 3: tumbling stone rubble bursts
                lp = Mathf.Lerp(lp, raw, 0.32f);
                float bursts = 0.5f + 0.5f * Mathf.Sin(sec * (54f + variant * 13f)) * Mathf.Cos(sec * 27f);
                float rubble = lp * bursts * Mathf.Exp(-sec * 4.5f) * 0.52f;
                data[i] = Mathf.Clamp((boom + crack + rubble) * 0.86f, -0.98f, 0.98f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeToolSwing(string name, int seed, int variant)
        {
            float dur = 0.19f;
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                float sweep = Mathf.Lerp(0.08f, 0.38f + variant * 0.05f, Mathf.Sin(t * Mathf.PI));
                lp = Mathf.Lerp(lp, raw, sweep);
                float env = Mathf.Pow(Mathf.Sin(t * Mathf.PI), 1.6f);
                data[i] = Mathf.Clamp(lp * env * 0.65f, -0.98f, 0.98f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeCaveDrip(string name, int seed, int variant)
        {
            float dur = 0.24f;
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            float fStart = 960f + variant * 165f;
            float ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float sec = (float)i / SampleRateHz;
                // Classic upward pitch-chirp of a falling water drop into a cavern pool
                float f = fStart * (1f + Mathf.Clamp01(sec * 18f) * 0.95f);
                ph += 2f * Mathf.PI * f / SampleRateHz;
                float env = Mathf.Exp(-sec * 24f) * Mathf.Clamp01(sec * 300f);
                data[i] = Mathf.Sin(ph) * env * 0.72f;
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeCaveRumbleBurst(string name, int seed)
        {
            float dur = 1.6f;
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float sec = (float)i / SampleRateHz;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, raw, 0.015f);
                float sub = Mathf.Sin(2f * Mathf.PI * 44f * sec) * 0.32f;
                float env = Mathf.Sin(t * Mathf.PI);
                data[i] = Mathf.Clamp((lp * 2.4f + sub) * env * 0.55f, -0.95f, 0.95f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeLayeredFootstep(string name, int seed, GroundSurfaceKind surface, int variant)
        {
            float dur = surface == GroundSurfaceKind.Water ? 0.22f : 0.11f;
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float lp = 0f, ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float sec = (float)i / SampleRateHz;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                float vOff = 1f + (variant - 1.5f) * 0.07f;
                switch (surface)
                {
                    case GroundSurfaceKind.Sand:
                        lp = Mathf.Lerp(lp, raw, 0.44f);
                        data[i] = lp * Mathf.Sin(t * Mathf.PI) * 0.34f;
                        break;
                    case GroundSurfaceKind.Grass:
                        lp = Mathf.Lerp(lp, raw, 0.56f);
                        data[i] = lp * Mathf.Pow(1f - t, 1.3f) * Mathf.Clamp01(t * 14f) * 0.28f;
                        break;
                    case GroundSurfaceKind.Rock:
                        ph += 2f * Mathf.PI * (420f * vOff) * (1f - t * 0.4f) / SampleRateHz;
                        data[i] = (Mathf.Sin(ph) * 0.5f + raw * 0.35f) * Mathf.Exp(-sec * 42f) * 0.48f;
                        break;
                    case GroundSurfaceKind.Wood:
                        ph += 2f * Mathf.PI * (225f * vOff) * (1f - t * 0.45f) / SampleRateHz;
                        data[i] = (Mathf.Sin(ph) * 0.72f + raw * 0.22f) * Mathf.Exp(-sec * 36f) * 0.50f;
                        break;
                    case GroundSurfaceKind.Water:
                        lp = Mathf.Lerp(lp, raw, 0.48f);
                        data[i] = lp * Mathf.Sin(t * Mathf.PI) * (0.45f + 0.25f * Mathf.Sin(sec * 85f)) * 0.52f;
                        break;
                    default: // Dirt
                        ph += 2f * Mathf.PI * (128f * vOff) * (1f - t * 0.4f) / SampleRateHz;
                        lp = Mathf.Lerp(lp, raw, 0.28f);
                        data[i] = (Mathf.Sin(ph) * 0.48f + lp * 0.52f) * Mathf.Exp(-sec * 30f) * 0.48f;
                        break;
                }
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeLayeredBowShot(string name, int seed)
        {
            int n = Mathf.RoundToInt(SampleRateHz * 0.24f);
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float ph = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float sec = (float)i / SampleRateHz;
                ph += 2f * Mathf.PI * Mathf.Lerp(380f, 120f, t) / SampleRateHz;
                float twang = (Mathf.Sin(ph) + 0.35f * Mathf.Sin(ph * 2.02f)) * Mathf.Exp(-sec * 16f) * 0.55f;
                lp = Mathf.Lerp(lp, (float)(rng.NextDouble() * 2.0 - 1.0), 0.38f);
                float whoosh = lp * Mathf.Sin(t * Mathf.PI) * 0.32f;
                data[i] = Mathf.Clamp(twang + whoosh, -0.95f, 0.95f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeBloodMoonHorn(string name)
        {
            int n = Mathf.RoundToInt(SampleRateHz * 1.45f);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float sec = (float)i / SampleRateHz;
                float env = Mathf.Clamp01(t * 7f) * Mathf.Pow(1f - t, 1.15f);
                float sig = Mathf.Sin(2f * Mathf.PI * 110f * sec) * 0.52f
                          + Mathf.Sin(2f * Mathf.PI * 146.83f * sec) * 0.35f
                          + Mathf.Sin(2f * Mathf.PI * 220f * sec) * 0.24f
                          + Mathf.Sin(2f * Mathf.PI * 330f * sec) * 0.14f;
                data[i] = Mathf.Clamp(sig * env * 0.65f, -0.95f, 0.95f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeStalkerHiss(string name, int seed)
        {
            int n = Mathf.RoundToInt(SampleRateHz * 0.42f);
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float sec = (float)i / SampleRateHz;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hp = raw - prev; prev = raw;
                float mod = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 28f * sec);
                float env = Mathf.Sin(t * Mathf.PI);
                data[i] = Mathf.Clamp(hp * mod * env * 0.52f, -0.95f, 0.95f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeFireCrackle(string name, float dur, int seed)
        {
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, raw, 0.12f);
                float pop = rng.NextDouble() > 0.996 ? raw * 0.9f : 0f;
                data[i] = Mathf.Clamp((lp * 0.3f + pop) * Mathf.Sin(t * Mathf.PI), -0.9f, 0.9f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeWaterSplash(string name, int seed, float dur)
        {
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float sec = (float)i / SampleRateHz;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, raw, 0.36f);
                float body = lp * Mathf.Pow(1f - t, 1.3f) * Mathf.Clamp01(t * 25f) * 0.65f;
                float drop = Mathf.Sin(2f * Mathf.PI * 820f * sec * (1f + sec * 3f)) * Mathf.Exp(-sec * 22f) * 0.2f;
                data[i] = Mathf.Clamp(body + drop, -0.95f, 0.95f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeLayeredPercussive(string name, float dur, float startHz, float endHz, float noiseMix, int seed, float amp)
        {
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float env = Mathf.Pow(1f - t, 2.2f);
                ph += 2f * Mathf.PI * Mathf.Lerp(startHz, endHz, t) / SampleRateHz;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                data[i] = Mathf.Clamp((Mathf.Sin(ph) * (1f - noiseMix) + raw * noiseMix) * env * amp, -0.95f, 0.95f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeLayeredBrush(string name, int seed, float dur, float amp, float brightness)
        {
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                prev = Mathf.Lerp(prev, raw, Mathf.Clamp(brightness, 0.08f, 0.9f));
                data[i] = prev * Mathf.Sin(t * Mathf.PI) * amp;
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeLayeredTone(string name, float dur, float startHz, float endHz, float amp, float curve)
        {
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            float ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float env = Mathf.Pow(Mathf.Sin(t * Mathf.PI), curve);
                ph += 2f * Mathf.PI * Mathf.Lerp(startHz, endHz, t) / SampleRateHz;
                float sig = Mathf.Sin(ph) * 0.80f + Mathf.Sin(ph * 2f) * 0.20f;
                data[i] = Mathf.Clamp(sig * env * amp, -0.95f, 0.95f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeLayeredChord(string name, float dur, float f1, float f2, float f3, float amp)
        {
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float sec = (float)i / SampleRateHz;
                float env = Mathf.Pow(1f - t, 1.35f) * Mathf.Clamp01(t * 20f);
                float sig = Mathf.Sin(2f * Mathf.PI * f1 * sec) * 0.44f
                          + Mathf.Sin(2f * Mathf.PI * f2 * sec) * 0.34f
                          + Mathf.Sin(2f * Mathf.PI * f3 * sec) * 0.24f;
                data[i] = Mathf.Clamp(sig * env * amp, -0.95f, 0.95f);
            }
            return BuildClip(name, data);
        }

        // ── Seamless Looping Ambient Beds (44.1 kHz, loop crossfaded) ─────────
        private static AudioClip MakeOceanSurfLoop(string name, float dur, int seed)
        {
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                float wave = 0.55f + 0.45f * Mathf.Sin(t * 2f * Mathf.PI * 2f);
                lp = Mathf.Lerp(lp, raw, Mathf.Lerp(0.03f, 0.14f, wave));
                data[i] = lp * (0.28f + 0.32f * wave);
            }
            return FinalizeSeamlessLoop(name, data);
        }

        private static AudioClip MakeForestWindBirdsLoop(string name, float dur, int seed)
        {
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float sec = (float)i / SampleRateHz;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                float breeze = 0.6f + 0.4f * Mathf.Sin(t * 2f * Mathf.PI);
                lp = Mathf.Lerp(lp, raw, 0.06f);
                float bird = 0f;
                float local = Mathf.Repeat(sec + 0.4f, 2.4f);
                if (local < 0.14f)
                {
                    float f = Mathf.Lerp(2650f, 3450f, local / 0.14f);
                    bird = Mathf.Sin(2f * Mathf.PI * f * local) * Mathf.Sin((local / 0.14f) * Mathf.PI) * 0.09f;
                }
                else if (local > 0.22f && local < 0.34f)
                {
                    float k = (local - 0.22f) / 0.12f;
                    bird = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(3300f, 2400f, k) * k) * Mathf.Sin(k * Mathf.PI) * 0.07f;
                }
                data[i] = lp * 0.26f * breeze + bird;
            }
            return FinalizeSeamlessLoop(name, data);
        }

        private static AudioClip MakeSwampInsectsLoop(string name, float dur, int seed)
        {
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float sec = (float)i / SampleRateHz;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, raw, 0.05f);
                float chirpEnv = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * 1.9f * sec)), 4f);
                float cricket = Mathf.Sin(2f * Mathf.PI * 4150f * sec) * chirpEnv * 0.055f;
                float frog = Mathf.Sin(2f * Mathf.PI * 165f * sec) * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * 0.48f * sec)), 16f) * 0.10f;
                data[i] = lp * 0.22f + cricket + frog;
            }
            return FinalizeSeamlessLoop(name, data);
        }

        private static AudioClip MakeDesertWindLoop(string name, float dur, int seed)
        {
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                float gust = 0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI);
                lp = Mathf.Lerp(lp, raw, Mathf.Lerp(0.05f, 0.18f, gust));
                data[i] = lp * (0.18f + 0.28f * gust);
            }
            return FinalizeSeamlessLoop(name, data);
        }

        private static AudioClip MakeDarkDroneLoop(string name, float dur, int seed)
        {
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float sec = (float)i / SampleRateHz;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, raw, 0.03f);
                float pulse = 0.7f + 0.3f * Mathf.Sin(t * 2f * Mathf.PI);
                float drone = (Mathf.Sin(2f * Mathf.PI * 55f * sec) * 0.16f + Mathf.Sin(2f * Mathf.PI * 82.4f * sec) * 0.10f) * pulse;
                data[i] = drone + lp * 0.20f;
            }
            return FinalizeSeamlessLoop(name, data);
        }

        private static AudioClip MakeSacredChimesLoop(string name, float dur, int seed)
        {
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float lp = 0f;
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f };
            for (int i = 0; i < n; i++)
            {
                float sec = (float)i / SampleRateHz;
                lp = Mathf.Lerp(lp, (float)(rng.NextDouble() * 2.0 - 1.0), 0.04f);
                float pad = (Mathf.Sin(2f * Mathf.PI * 261.63f * sec) + Mathf.Sin(2f * Mathf.PI * 392f * sec)) * 0.06f;
                int slot = Mathf.FloorToInt(sec / 1.25f) % notes.Length;
                float local = Mathf.Repeat(sec, 1.25f);
                float chime = Mathf.Sin(2f * Mathf.PI * notes[slot] * local) * Mathf.Exp(-local * 3.0f) * 0.11f;
                data[i] = pad + chime + lp * 0.10f;
            }
            return FinalizeSeamlessLoop(name, data);
        }

        private static AudioClip MakeRainStormLoop(string name, float dur, int seed)
        {
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float lp = 0f, prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, raw, 0.28f);
                float hp = raw - prev; prev = raw;
                data[i] = lp * 0.30f + hp * 0.09f;
            }
            return FinalizeSeamlessLoop(name, data);
        }

        private static AudioClip MakeCaveDeepRumbleLoop(string name, float dur, int seed)
        {
            int n = Mathf.RoundToInt(SampleRateHz * dur);
            float[] data = new float[n];
            var rng = new System.Random(seed);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float sec = (float)i / SampleRateHz;
                lp = Mathf.Lerp(lp, (float)(rng.NextDouble() * 2.0 - 1.0), 0.018f);
                float sub = Mathf.Sin(2f * Mathf.PI * 38f * sec) * 0.18f + Mathf.Sin(2f * Mathf.PI * 57f * sec) * 0.08f;
                float swell = 0.75f + 0.25f * Mathf.Sin(t * 2f * Mathf.PI);
                data[i] = Mathf.Clamp((lp * 1.4f + sub) * swell * 0.45f, -0.95f, 0.95f);
            }
            return FinalizeSeamlessLoop(name, data);
        }

        private static AudioClip FinalizeSeamlessLoop(string name, float[] data)
        {
            int xf = Mathf.Min(data.Length / 8, SampleRateHz / 2);
            for (int i = 0; i < xf; i++)
            {
                float k = (float)i / xf;
                float inG = Mathf.Sin(k * Mathf.PI * 0.5f);
                float outG = Mathf.Cos(k * Mathf.PI * 0.5f);
                data[i] = data[i] * inG + data[data.Length - xf + i] * outG;
            }
            return BuildClip(name, data);
        }

        private static AudioClip BuildClip(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRateHz, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
