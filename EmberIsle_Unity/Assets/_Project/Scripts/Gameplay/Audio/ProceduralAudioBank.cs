using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public static class ProceduralAudioBank
    {
        private const int SampleRate = 22050;

        public static Dictionary<SfxKind, AudioClip> BuildAllClips()
        {
            var dict = new Dictionary<SfxKind, AudioClip>(16)
            {
                [SfxKind.WoodChop] = MakePercussive("SFX_WoodChop", 0.16f, 210f, 85f, 0.35f),
                [SfxKind.RockHit] = MakePercussive("SFX_RockHit", 0.14f, 640f, 280f, 0.45f),
                [SfxKind.BushRustle] = MakeNoise("SFX_BushRustle", 0.22f, 0.35f),
                [SfxKind.PickupPop] = MakeTone("SFX_PickupPop", 0.11f, 520f, 880f, 0.25f),
                [SfxKind.CraftChime] = MakeChord("SFX_CraftChime", 0.28f, 440f, 660f, 880f),
                [SfxKind.BuildSnap] = MakePercussive("SFX_BuildSnap", 0.15f, 320f, 120f, 0.2f),
                [SfxKind.FireCrackle] = MakeNoise("SFX_FireCrackle", 0.30f, 0.20f),
                [SfxKind.MeatSizzle] = MakeNoise("SFX_MeatSizzle", 0.28f, 0.30f),
                [SfxKind.BowShot] = MakeTone("SFX_BowShot", 0.18f, 360f, 130f, 0.22f),
                [SfxKind.Footstep] = MakePercussive("SFX_Footstep", 0.08f, 140f, 65f, 0.25f),
                [SfxKind.PlayerHurt] = MakeTone("SFX_PlayerHurt", 0.22f, 190f, 90f, 0.4f),
                [SfxKind.BloodMoonHorn] = MakeChord("SFX_BloodMoonHorn", 0.90f, 110f, 146.8f, 220f),
                [SfxKind.StalkerHiss] = MakeNoise("SFX_StalkerHiss", 0.32f, 0.55f),
                [SfxKind.BoarGrunt] = MakeTone("SFX_BoarGrunt", 0.20f, 150f, 95f, 0.35f),
                [SfxKind.UiClick] = MakeTone("SFX_UiClick", 0.06f, 700f, 520f, 0.18f),
                [SfxKind.CookComplete] = MakeChord("SFX_CookComplete", 0.24f, 587f, 880f, 1174f),
                [SfxKind.RegionDiscover] = MakeChord("SFX_RegionDiscover", 0.65f, 329.6f, 493.9f, 659.3f),
                [SfxKind.CrateOpen] = MakePercussive("SFX_CrateOpen", 0.22f, 260f, 110f, 0.45f),
                [SfxKind.WaterSplash] = MakeNoise("SFX_WaterSplash", 0.26f, 0.32f),
                [SfxKind.RainAmbient] = MakeNoise("SFX_RainAmbient", 0.45f, 0.14f),
                [SfxKind.FootstepSand] = MakeNoise("SFX_FootstepSand", 0.10f, 0.22f),
                [SfxKind.FootstepDirt] = MakePercussive("SFX_FootstepDirt", 0.085f, 130f, 60f, 0.45f),
                [SfxKind.FootstepGrass] = MakeNoise("SFX_FootstepGrass", 0.11f, 0.18f),
                [SfxKind.FootstepRock] = MakePercussive("SFX_FootstepRock", 0.07f, 440f, 180f, 0.28f),
                [SfxKind.FootstepWood] = MakePercussive("SFX_FootstepWood", 0.08f, 240f, 105f, 0.18f),
                [SfxKind.FootstepWater] = MakeNoise("SFX_FootstepWater", 0.18f, 0.28f),
                [SfxKind.UiPickup] = MakeTone("SFX_UiPickup", 0.06f, 560f, 820f, 0.18f),
                [SfxKind.UiPlace] = MakeTone("SFX_UiPlace", 0.065f, 640f, 420f, 0.18f),
                [SfxKind.UiSplit] = MakeTone("SFX_UiSplit", 0.07f, 760f, 980f, 0.16f),
                [SfxKind.HarvestPop] = MakeChord("SFX_HarvestPop", 0.16f, 480f, 720f, 960f),
                [SfxKind.EquipSwitch] = MakeTone("SFX_EquipSwitch", 0.08f, 290f, 420f, 0.16f),
                [SfxKind.WindAmbient] = MakeNoise("SFX_WindAmbient", 0.65f, 0.10f)
            };
            return dict;
        }

        private static AudioClip MakePercussive(string name, float duration, float startHz, float endHz, float noiseMix)
        {
            int samples = Mathf.Max(256, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[samples];
            float phase = 0f;
            var rng = new System.Random(name.GetHashCode());

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = Mathf.Pow(1f - t, 2.4f);
                float freq = Mathf.Lerp(startHz, endHz, t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float tone = Mathf.Sin(phase);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                data[i] = Mathf.Clamp((tone * (1f - noiseMix) + noise * noiseMix) * env * 0.7f, -1f, 1f);
            }

            return BuildClip(name, data);
        }

        private static AudioClip MakeTone(string name, float duration, float startHz, float endHz, float amp)
        {
            int samples = Mathf.Max(256, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = Mathf.Sin(t * Mathf.PI);
                float freq = Mathf.Lerp(startHz, endHz, t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                data[i] = Mathf.Sin(phase) * env * amp;
            }

            return BuildClip(name, data);
        }

        private static AudioClip MakeNoise(string name, float duration, float amp)
        {
            int samples = Mathf.Max(256, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[samples];
            var rng = new System.Random(name.GetHashCode());
            float prev = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = Mathf.Sin(t * Mathf.PI);
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                prev = Mathf.Lerp(prev, n, 0.35f);
                data[i] = prev * env * amp;
            }

            return BuildClip(name, data);
        }

        private static AudioClip MakeChord(string name, float duration, float f1, float f2, float f3)
        {
            int samples = Mathf.Max(256, Mathf.RoundToInt(SampleRate * duration));
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = Mathf.Pow(1f - t, 1.4f) * Mathf.Clamp01(t * 14f);
                float time = (float)i / SampleRate;
                float sig = Mathf.Sin(2f * Mathf.PI * f1 * time) * 0.45f
                          + Mathf.Sin(2f * Mathf.PI * f2 * time) * 0.35f
                          + Mathf.Sin(2f * Mathf.PI * f3 * time) * 0.25f;
                data[i] = Mathf.Clamp(sig * env * 0.4f, -1f, 1f);
            }

            return BuildClip(name, data);
        }

        private static AudioClip BuildClip(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
