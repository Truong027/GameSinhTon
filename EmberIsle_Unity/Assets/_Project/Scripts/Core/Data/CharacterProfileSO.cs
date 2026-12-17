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
        public int hairColorIndex;
        public int skinToneIndex;
        public int eyeColorIndex;
        public int facialHairIndex;
        public int accessoryIndex;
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
        public string[] bodyNames =
        {
            "Nam · Rắn rỏi",
            "Nam · Vạm vỡ",
            "Nữ · Linh hoạt",
            "Nữ · Mạnh mẽ"
        };

        public Color[] skinTones =
        {
            new Color(0.96f, 0.85f, 0.77f, 1f),
            new Color(0.93f, 0.78f, 0.66f, 1f),
            new Color(0.87f, 0.68f, 0.54f, 1f),
            new Color(0.77f, 0.56f, 0.41f, 1f),
            new Color(0.65f, 0.45f, 0.32f, 1f),
            new Color(0.52f, 0.35f, 0.24f, 1f),
            new Color(0.39f, 0.26f, 0.18f, 1f),
            new Color(0.28f, 0.18f, 0.13f, 1f)
        };

        public CharacterOutfitPalette[] outfits =
        {
            new CharacterOutfitPalette
            {
                outfitName = "Castaway Linen",
                tunicColor = new Color(0.74f, 0.66f, 0.53f, 1f),
                trousersColor = new Color(0.30f, 0.27f, 0.24f, 1f),
                bootsColor = new Color(0.32f, 0.21f, 0.14f, 1f)
            },
            new CharacterOutfitPalette
            {
                outfitName = "Pine Ranger",
                tunicColor = new Color(0.24f, 0.40f, 0.25f, 1f),
                trousersColor = new Color(0.22f, 0.19f, 0.15f, 1f),
                bootsColor = new Color(0.22f, 0.15f, 0.10f, 1f)
            },
            new CharacterOutfitPalette
            {
                outfitName = "Caldera Coat",
                tunicColor = new Color(0.50f, 0.23f, 0.19f, 1f),
                trousersColor = new Color(0.18f, 0.20f, 0.24f, 1f),
                bootsColor = new Color(0.17f, 0.14f, 0.14f, 1f)
            },
            new CharacterOutfitPalette
            {
                outfitName = "Tide Mariner",
                tunicColor = new Color(0.19f, 0.34f, 0.46f, 1f),
                trousersColor = new Color(0.24f, 0.27f, 0.30f, 1f),
                bootsColor = new Color(0.20f, 0.16f, 0.12f, 1f)
            },
            new CharacterOutfitPalette
            {
                outfitName = "Ash Nomad",
                tunicColor = new Color(0.30f, 0.31f, 0.34f, 1f),
                trousersColor = new Color(0.16f, 0.16f, 0.18f, 1f),
                bootsColor = new Color(0.14f, 0.12f, 0.12f, 1f)
            },
            new CharacterOutfitPalette
            {
                outfitName = "Highland Scout",
                tunicColor = new Color(0.58f, 0.44f, 0.22f, 1f),
                trousersColor = new Color(0.25f, 0.22f, 0.17f, 1f),
                bootsColor = new Color(0.26f, 0.17f, 0.11f, 1f)
            }
        };

        public string[] hairNames =
        {
            "Tóc ngắn",
            "Búi sau",
            "Xoăn rối",
            "Cạo gọn",
            "Dài thẳng",
            "Đuôi ngựa",
            "Mohawk",
            "Mái rẽ"
        };

        public Color[] hairColors =
        {
            new Color(0.12f, 0.10f, 0.10f, 1f),
            new Color(0.24f, 0.16f, 0.11f, 1f),
            new Color(0.42f, 0.24f, 0.14f, 1f),
            new Color(0.74f, 0.58f, 0.30f, 1f),
            new Color(0.62f, 0.24f, 0.13f, 1f),
            new Color(0.54f, 0.56f, 0.59f, 1f),
            new Color(0.78f, 0.78f, 0.76f, 1f),
            new Color(0.20f, 0.24f, 0.30f, 1f)
        };

        public Color[] eyeColors =
        {
            new Color(0.24f, 0.15f, 0.09f, 1f),
            new Color(0.52f, 0.38f, 0.16f, 1f),
            new Color(0.20f, 0.48f, 0.26f, 1f),
            new Color(0.18f, 0.44f, 0.72f, 1f),
            new Color(0.42f, 0.48f, 0.54f, 1f)
        };

        public string[] facialHairNames = { "Không", "Râu lún phún", "Râu quai nón", "Râu dê" };
        public string[] accessoryNames = { "Không", "Khăn trán", "Mũ thám hiểm", "Khăn choàng" };

        public CharacterAppearanceData activeAppearance = new CharacterAppearanceData
        {
            survivorName = "Castaway",
            bodyPreset = 0,
            hairStyle = 0,
            hairColorIndex = 1,
            skinToneIndex = 2,
            eyeColorIndex = 0,
            facialHairIndex = 0,
            accessoryIndex = 0,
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
                    tunicColor = new Color(0.74f, 0.66f, 0.53f, 1f),
                    trousersColor = new Color(0.30f, 0.27f, 0.24f, 1f),
                    bootsColor = new Color(0.32f, 0.21f, 0.14f, 1f)
                };
            }
            return outfits[Mathf.Clamp(index, 0, outfits.Length - 1)];
        }

        public Color GetHairColor(int colorIndex)
        {
            if (hairColors == null || hairColors.Length == 0) return new Color(0.18f, 0.13f, 0.10f, 1f);
            return hairColors[Mathf.Clamp(colorIndex, 0, hairColors.Length - 1)];
        }

        public Color GetEyeColor(int eyeIndex)
        {
            if (eyeColors == null || eyeColors.Length == 0) return new Color(0.24f, 0.15f, 0.09f, 1f);
            return eyeColors[Mathf.Clamp(eyeIndex, 0, eyeColors.Length - 1)];
        }

        // Unified PBR MaterialPropertyBlock tint helpers shared by FP Arms, 3P Avatar & Studio Preview
        public Color GetTintedSkin(int skinToneIndex) => Color.Lerp(Color.white, GetSkinColor(skinToneIndex), 0.88f);
        public Color GetTintedTunic(int outfitIndex) => Color.Lerp(Color.white, GetOutfit(outfitIndex).tunicColor, 0.90f);
        public Color GetTintedTrousers(int outfitIndex) => Color.Lerp(Color.white, GetOutfit(outfitIndex).trousersColor, 0.90f);
        public Color GetTintedLeather(int outfitIndex) => Color.Lerp(Color.white, GetOutfit(outfitIndex).bootsColor, 0.86f);
        public Color GetTintedHair(int hairColorIndex) => Color.Lerp(Color.white, GetHairColor(hairColorIndex), 0.92f);
        public Color GetTintedEye(int eyeColorIndex) => Color.Lerp(Color.white, GetEyeColor(eyeColorIndex), 0.92f);

        public static bool IsFemalePreset(int bodyPreset) => bodyPreset == 2 || bodyPreset == 3;

        public Vector3 GetFpArmsScale(int bodyPreset)
        {
            switch (Mathf.Clamp(bodyPreset, 0, 3))
            {
                case 1: return new Vector3(1.10f, 1.07f, 1.03f); // Nam vam vo
                case 2: return new Vector3(0.84f, 0.85f, 0.96f); // Nu linh hoat
                case 3: return new Vector3(0.92f, 0.92f, 0.98f); // Nu manh me
                default: return Vector3.one;                     // Nam ran roi
            }
        }

        public Vector3 GetBodyScale(int bodyPreset)
        {
            switch (Mathf.Clamp(bodyPreset, 0, 3))
            {
                case 1: return new Vector3(1.09f, 1.03f, 1.08f);
                case 2: return new Vector3(0.96f, 0.97f, 0.96f);
                case 3: return new Vector3(1.02f, 1.00f, 1.01f);
                default: return Vector3.one;
            }
        }

        public CharacterAppearanceData CreateRandom(System.Random rng, string currentName)
        {
            int bodyMax = bodyNames != null && bodyNames.Length > 0 ? bodyNames.Length : 4;
            int hairMax = hairNames != null && hairNames.Length > 0 ? hairNames.Length : 8;
            int hairColMax = hairColors != null && hairColors.Length > 0 ? hairColors.Length : 8;
            int skinMax = skinTones != null && skinTones.Length > 0 ? skinTones.Length : 8;
            int eyeMax = eyeColors != null && eyeColors.Length > 0 ? eyeColors.Length : 5;
            int facialMax = facialHairNames != null && facialHairNames.Length > 0 ? facialHairNames.Length : 4;
            int accMax = accessoryNames != null && accessoryNames.Length > 0 ? accessoryNames.Length : 4;
            int outMax = outfits != null && outfits.Length > 0 ? outfits.Length : 6;

            int body = rng.Next(0, bodyMax);
            int facial = IsFemalePreset(body) ? 0 : rng.Next(0, facialMax);
            return Sanitize(new CharacterAppearanceData
            {
                survivorName = string.IsNullOrWhiteSpace(currentName) ? "Castaway" : currentName,
                bodyPreset = body,
                hairStyle = rng.Next(0, hairMax),
                hairColorIndex = rng.Next(0, hairColMax),
                skinToneIndex = rng.Next(0, skinMax),
                eyeColorIndex = rng.Next(0, eyeMax),
                facialHairIndex = facial,
                accessoryIndex = rng.Next(0, accMax),
                outfitIndex = rng.Next(0, outMax),
                hasCreatedCharacter = false
            });
        }

        public CharacterAppearanceData Sanitize(CharacterAppearanceData data)
        {
            data.survivorName = string.IsNullOrWhiteSpace(data.survivorName) ? "Castaway" : data.survivorName.Trim();
            int maxBody = bodyNames != null && bodyNames.Length > 0 ? bodyNames.Length - 1 : 3;
            int maxHair = hairNames != null && hairNames.Length > 0 ? hairNames.Length - 1 : 7;
            int maxHairCol = hairColors != null && hairColors.Length > 0 ? hairColors.Length - 1 : 7;
            int maxSkin = skinTones != null && skinTones.Length > 0 ? skinTones.Length - 1 : 7;
            int maxEye = eyeColors != null && eyeColors.Length > 0 ? eyeColors.Length - 1 : 4;
            int maxFacial = facialHairNames != null && facialHairNames.Length > 0 ? facialHairNames.Length - 1 : 3;
            int maxAcc = accessoryNames != null && accessoryNames.Length > 0 ? accessoryNames.Length - 1 : 3;
            int maxOutfit = outfits != null && outfits.Length > 0 ? outfits.Length - 1 : 5;

            data.bodyPreset = Mathf.Clamp(data.bodyPreset, 0, maxBody);
            data.hairStyle = Mathf.Clamp(data.hairStyle, 0, maxHair);
            data.hairColorIndex = Mathf.Clamp(data.hairColorIndex, 0, maxHairCol);
            data.skinToneIndex = Mathf.Clamp(data.skinToneIndex, 0, maxSkin);
            data.eyeColorIndex = Mathf.Clamp(data.eyeColorIndex, 0, maxEye);
            data.facialHairIndex = Mathf.Clamp(data.facialHairIndex, 0, maxFacial);
            data.accessoryIndex = Mathf.Clamp(data.accessoryIndex, 0, maxAcc);
            data.outfitIndex = Mathf.Clamp(data.outfitIndex, 0, maxOutfit);
            return data;
        }
    }
}
