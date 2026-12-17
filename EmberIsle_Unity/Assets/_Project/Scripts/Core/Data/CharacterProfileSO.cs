using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [Serializable]
    public struct CharacterAppearanceData
    {
        public string survivorName;
        public int bodyPreset;
        public int hairStyle;
        public int skinToneIndex;
        public int outfitIndex;
        public bool hasCreatedCharacter;
    }

    [Serializable]
    public struct CharacterOutfitPalette
    {
        public string outfitName;
        public Color tunicColor;
        public Color trousersColor;
        public Color bootsColor;
    }

    [CreateAssetMenu(menuName = "EmberIsle/Config/Character Profile", fileName = "CharacterProfile")]
    public sealed class CharacterProfileSO : ScriptableObject
    {
        public Color[] skinTones =
        {
            new Color(0.95f, 0.80f, 0.70f, 1f),
            new Color(0.88f, 0.69f, 0.56f, 1f),
            new Color(0.76f, 0.55f, 0.41f, 1f),
            new Color(0.56f, 0.37f, 0.27f, 1f),
            new Color(0.36f, 0.24f, 0.18f, 1f)
        };

        public CharacterOutfitPalette[] outfits =
        {
            new CharacterOutfitPalette
            {
                outfitName = "Castaway Linen",
                tunicColor = new Color(0.72f, 0.64f, 0.52f, 1f),
                trousersColor = new Color(0.30f, 0.27f, 0.24f, 1f),
                bootsColor = new Color(0.28f, 0.18f, 0.12f, 1f)
            },
            new CharacterOutfitPalette
            {
                outfitName = "Pine Ranger",
                tunicColor = new Color(0.25f, 0.38f, 0.26f, 1f),
                trousersColor = new Color(0.24f, 0.20f, 0.16f, 1f),
                bootsColor = new Color(0.20f, 0.14f, 0.10f, 1f)
            },
            new CharacterOutfitPalette
            {
                outfitName = "Caldera Coat",
                tunicColor = new Color(0.46f, 0.24f, 0.20f, 1f),
                trousersColor = new Color(0.18f, 0.20f, 0.24f, 1f),
                bootsColor = new Color(0.16f, 0.14f, 0.14f, 1f)
            }
        };

        public string[] hairNames = { "Short Crop", "Tied Bun", "Wavy Tousled", "Buzz Cut" };

        public Color[] hairColors =
        {
            new Color(0.18f, 0.13f, 0.10f, 1f),
            new Color(0.36f, 0.24f, 0.14f, 1f),
            new Color(0.58f, 0.38f, 0.20f, 1f),
            new Color(0.24f, 0.24f, 0.26f, 1f)
        };

        public CharacterAppearanceData activeAppearance = new CharacterAppearanceData
        {
            survivorName = "Castaway",
            bodyPreset = 0,
            hairStyle = 0,
            skinToneIndex = 1,
            outfitIndex = 0,
            hasCreatedCharacter = false
        };

        public Color GetSkinColor(int index)
        {
            if (skinTones == null || skinTones.Length == 0) return new Color(0.85f, 0.68f, 0.56f, 1f);
            return skinTones[Mathf.Clamp(index, 0, skinTones.Length - 1)];
        }

        public CharacterOutfitPalette GetOutfit(int index)
        {
            if (outfits == null || outfits.Length == 0)
            {
                return new CharacterOutfitPalette
                {
                    outfitName = "Castaway Linen",
                    tunicColor = new Color(0.72f, 0.64f, 0.52f, 1f),
                    trousersColor = new Color(0.30f, 0.27f, 0.24f, 1f),
                    bootsColor = new Color(0.28f, 0.18f, 0.12f, 1f)
                };
            }
            return outfits[Mathf.Clamp(index, 0, outfits.Length - 1)];
        }

        public Color GetHairColor(int styleIndex)
        {
            if (hairColors == null || hairColors.Length == 0) return new Color(0.18f, 0.13f, 0.10f, 1f);
            return hairColors[Mathf.Clamp(styleIndex, 0, hairColors.Length - 1)];
        }

        public CharacterAppearanceData Sanitize(CharacterAppearanceData data)
        {
            data.survivorName = string.IsNullOrWhiteSpace(data.survivorName) ? "Castaway" : data.survivorName.Trim();
            data.bodyPreset = Mathf.Clamp(data.bodyPreset, 0, 1);
            int maxHair = hairNames != null && hairNames.Length > 0 ? hairNames.Length - 1 : 3;
            int maxSkin = skinTones != null && skinTones.Length > 0 ? skinTones.Length - 1 : 4;
            int maxOutfit = outfits != null && outfits.Length > 0 ? outfits.Length - 1 : 2;
            data.hairStyle = Mathf.Clamp(data.hairStyle, 0, maxHair);
            data.skinToneIndex = Mathf.Clamp(data.skinToneIndex, 0, maxSkin);
            data.outfitIndex = Mathf.Clamp(data.outfitIndex, 0, maxOutfit);
            return data;
        }
    }
}
