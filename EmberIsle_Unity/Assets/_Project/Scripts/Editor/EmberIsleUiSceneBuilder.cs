using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using EmberIsle.Core;
using EmberIsle.Gameplay;
using EmberIsle.Narrative;
using EmberIsle.UI;

namespace EmberIsle.Editor
{
    public struct UiSpriteSet
    {
        public Sprite roundedCard;
        public Sprite whiteFill;
        public Sprite circleRing;
        public Sprite circleTrack;
        public Sprite barTrack;
        public Sprite barFill;
        public Sprite barTicks;
        public Sprite slotFrame;
        public Sprite slotSelected;
        public Sprite crosshair;
        public Sprite compassPointer;
        public Sprite iconHeart;
        public Sprite iconStamina;
        public Sprite iconThirst;
        public Sprite iconWarmth;
        public Sprite iconFood;
        public Sprite iconSun;
        public Sprite iconMoon;
        public Sprite iconCompass;
        public Sprite[] categoryIcons;
    }

    public static class EmberIsleUiSceneBuilder
    {
        public static void BuildGameCanvasAndPreviewStudio(
            VitalsEventChannelSO vitalsEv,
            TimeEventChannelSO timeEv,
            InteractionPromptEventChannelSO promptEv,
            StringEventChannelSO toastEv,
            NarrativeEventChannelSO narrativeEv,
            CraftingRecipeSO[] recipes,
            RenderTexture previewRt,
            ItemToastEventChannelSO itemToastEv,
            WorldBadgeEventChannelSO worldBadgeEv,
            RenderTexture toastPreviewRt,
            InventorySnapshotEventChannelSO invSnapEv,
            CraftRequestEventChannelSO craftReqEv,
            InventoryActionEventChannelSO invActEv,
            BuildModeStateEventChannelSO buildStateEv,
            IntEventChannelSO selectPieceEv,
            CharacterProfileSO charProfile,
            CharacterProfileEventChannelSO charProfileEv,
            CharacterProfileEventChannelSO confirmCharEv,
            CharacterCreatorStateEventChannelSO creatorStateEv,
            RenderTexture charPreviewRt,
            Mesh[] bodyMeshes,
            Material[][] bodyMatsPerPreset,
            Mesh[] hairMeshes,
            Material[][] hairMatsPerStyle,
            Mesh[] facialHairMeshes,
            Material[][] facialHairMatsPerStyle,
            Mesh[] accessoryMeshes,
            Material[][] accessoryMatsPerStyle,
            UiSpriteSet sprites,
            GameObject masterCharFbx = null,
            RuntimeAnimatorController survivor3PCtrl = null,
            Cubemap studioCubemap = null,
            GameFeelConfigSO feelConfig = null,
            CookingPotSnapshotEventChannelSO cookingPotSnapEv = null,
            CookingPotActionEventChannelSO cookingPotActEv = null,
            RadialMenuConfigSO radialConfig = null,
            RadialWheelSnapshotEventChannelSO radialSnapEv = null,
            RadialWheelSelectionEventChannelSO radialSelEv = null)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // 1. Offscreen 3D Item Inspection & Toast Studios
            ItemPreviewStageController stage = BuildPreviewStudio("ItemPreviewStudio", new Vector3(0f, -200f, 0f), previewRt, new Color(0.04f, 0.06f, 0.10f, 1f), disableCamByDefault: true);
            ItemPreviewStageController toastStage = toastPreviewRt != null
                ? BuildPreviewStudio("ToastPreviewStudio", new Vector3(0f, -500f, 0f), toastPreviewRt, new Color(0.05f, 0.08f, 0.13f, 1f), disableCamByDefault: true)
                : null;

            CharacterPreviewStageController charStage = BuildCharacterPreviewStudio(
                charProfile, charPreviewRt,
                bodyMeshes, bodyMatsPerPreset,
                hairMeshes, hairMatsPerStyle,
                facialHairMeshes, facialHairMatsPerStyle,
                accessoryMeshes, accessoryMatsPerStyle,
                masterCharFbx, survivor3PCtrl, studioCubemap, feelConfig);

            // 2. EventSystem (New Input System)
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // 3. Main HUD Canvas (Obsidian Slate & Warm Ember)
            var canvasGo = new GameObject("EmberIsle_HUD_Canvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            Color glassDark = new Color(0.043f, 0.067f, 0.102f, 0.88f);
            Color glassSub = new Color(0.075f, 0.110f, 0.165f, 0.90f);
            Color modalBg = new Color(0.035f, 0.055f, 0.086f, 0.95f);

            // Edge Vignette & Precision Crosshair
            Image vignette = CreatePanel(canvasGo.transform, "EdgeVignette", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0), null);
            vignette.raycastTarget = false;
            Image crosshair = CreatePanel(canvasGo.transform, "Crosshair", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24f, 24f), new Color(1f, 1f, 1f, 0.92f), sprites.crosshair != null ? sprites.crosshair : sprites.circleRing);
            crosshair.preserveAspect = true;
            crosshair.raycastTarget = false;

            // Top-Center Compass Strip + Pointer + Time/Weather/Shelter Pill
            Image compassCard = CreateGlassPanel(canvasGo.transform, "CompassBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(720f, 36f), glassDark, sprites);
            CanvasGroup compassCg = compassCard.gameObject.AddComponent<CanvasGroup>();
            Image compassPtr = CreatePanel(compassCard.transform, "Pointer", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -3f), new Vector2(12f, 8f), new Color(1f, 0.78f, 0.28f, 0.95f), sprites.compassPointer);
            compassPtr.raycastTarget = false;
            Image compassIcon = CreatePanel(compassCard.transform, "RegionIcon", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(16f, 16f), new Color(0.45f, 0.92f, 0.78f), sprites.iconCompass);
            compassIcon.preserveAspect = true;
            compassIcon.raycastTarget = false;

            Text compassBearing = CreateText(compassCard.transform, "Bearing", "W · · NW · · [N] · · NE · · E", 15, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.48f), font);
            Text regionBadge = CreateText(compassCard.transform, "RegionName", "CASTAWAY COVE · [M] Map", 12, TextAnchor.MiddleLeft, new Color(0.45f, 0.92f, 0.78f), font);
            regionBadge.rectTransform.offsetMin = new Vector2(34f, 0f);
            Text nearestPoi = CreateText(compassCard.transform, "NearestPoi", "Whispering Pines 85m N", 12, TextAnchor.MiddleRight, new Color(0.74f, 0.84f, 0.94f), font);
            nearestPoi.rectTransform.offsetMax = new Vector2(-14f, 0f);

            Image timeCard = CreateGlassPanel(canvasGo.transform, "TimeAndStatusCard", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(620f, 30f), glassDark, sprites);
            CanvasGroup timeCg = timeCard.gameObject.AddComponent<CanvasGroup>();
            Image timePhaseIcon = CreatePanel(timeCard.transform, "PhaseIcon", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(16f, 16f), new Color(0.98f, 0.76f, 0.26f), sprites.iconSun);
            timePhaseIcon.preserveAspect = true;
            timePhaseIcon.raycastTarget = false;
            Text timeAndStatusText = CreateText(timeCard.transform, "TimeAndStatusText", "DAY 1 · 06:45 · DAY · CLEAR · 20°C · EXPOSED", 13, TextAnchor.MiddleCenter, Color.white, font);
            timeAndStatusText.rectTransform.offsetMin = new Vector2(32f, 0f);

            // Region Discovery Banner
            Image discBanner = CreateGlassPanel(canvasGo.transform, "DiscoveryBanner", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(620f, 82f), modalBg, sprites);
            CanvasGroup discCg = discBanner.gameObject.AddComponent<CanvasGroup>();
            Text discTitle = CreateText(discBanner.transform, "Title", "DISCOVERED: CASTAWAY COVE", 22, TextAnchor.UpperCenter, new Color(1f, 0.82f, 0.34f), font);
            discTitle.rectTransform.offsetMax = new Vector2(-12f, -10f);
            Text discSub = CreateText(discBanner.transform, "Sub", "Sunlit Southern Landing & Wooden Jetty", 14, TextAnchor.LowerCenter, new Color(0.82f, 0.92f, 0.96f), font);
            discSub.rectTransform.offsetMin = new Vector2(12f, 12f);

            // Bottom-Left Vitals Card (pivot 0,0) + Icon Badges + Glossy Bars + Nutrition Medallions + Active Buff Strip
            Image vitalsCard = CreateGlassPanel(canvasGo.transform, "VitalsPanel", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 24f), new Vector2(354f, 252f), glassDark, sprites);
            CanvasGroup vitalsCg = vitalsCard.gameObject.AddComponent<CanvasGroup>();
            CreateBar(vitalsCard.transform, "HP", new Vector2(0f, 94f), new Color(0.86f, 0.22f, 0.24f), sprites.iconHeart, font, sprites, out Image hpFill, out Image hpGhostFill, out Text hpText);
            CreateBar(vitalsCard.transform, "STAM", new Vector2(0f, 62f), new Color(0.86f, 0.58f, 0.10f), sprites.iconStamina, font, sprites, out Image stamFill, out Image stamGhostFill, out Text stamText);
            CreateBar(vitalsCard.transform, "THIRST", new Vector2(0f, 30f), new Color(0.14f, 0.62f, 0.90f), sprites.iconThirst, font, sprites, out Image thirstFill, out Image thirstGhostFill, out Text thirstText);
            CreateBar(vitalsCard.transform, "WARMTH", new Vector2(0f, -2f), new Color(0.94f, 0.42f, 0.14f), sprites.iconWarmth, font, sprites, out Image warmthFill, out Image warmthGhostFill, out Text warmthText);

            Image divider = CreatePanel(vitalsCard.transform, "VitalsDivider", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -21f), new Vector2(318f, 1f), new Color(0.65f, 0.78f, 0.92f, 0.18f), sprites.whiteFill);
            divider.raycastTarget = false;

            Text[] foodTexts = new Text[3];
            Image[] foodRings = new Image[3];
            Image[] foodIcons = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                float x = -104f + i * 104f;
                Image slotBg = CreateSlotPanel(vitalsCard.transform, $"FoodSlot_{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, -62f), new Vector2(96f, 66f), glassSub, sprites);
                Image track = CreatePanel(slotBg.transform, "RingTrack", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(36f, 36f), new Color(0.32f, 0.40f, 0.52f, 0.85f), sprites.circleTrack != null ? sprites.circleTrack : sprites.circleRing);
                track.raycastTarget = false;
                Image ring = CreatePanel(slotBg.transform, "RingFill", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(36f, 36f), new Color(0.20f, 0.83f, 0.60f, 0.95f), sprites.circleRing);
                ring.type = Image.Type.Filled;
                ring.fillMethod = Image.FillMethod.Radial360;
                ring.fillOrigin = (int)Image.Origin360.Top;
                ring.fillClockwise = true;
                ring.fillAmount = 0f;
                ring.raycastTarget = false;

                Image fIcon = CreatePanel(slotBg.transform, "FoodIcon", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(18f, 18f), new Color(0.55f, 0.64f, 0.76f, 0.48f), sprites.iconFood);
                fIcon.preserveAspect = true;
                fIcon.raycastTarget = false;

                Text ft = CreateText(slotBg.transform, "FoodName", "Empty", 10, TextAnchor.LowerCenter, new Color(0.68f, 0.76f, 0.86f), font);
                ft.rectTransform.offsetMin = new Vector2(4f, 3f);
                ft.rectTransform.offsetMax = new Vector2(-4f, -38f);
                foodRings[i] = ring;
                foodIcons[i] = fIcon;
                foodTexts[i] = ft;
            }
            Text activeBuffsText = CreateText(vitalsCard.transform, "ActiveBuffsText", "", 10, TextAnchor.MiddleCenter, new Color(0.96f, 0.82f, 0.36f), font);
            activeBuffsText.rectTransform.anchorMin = new Vector2(0f, 0f);
            activeBuffsText.rectTransform.anchorMax = new Vector2(1f, 0f);
            activeBuffsText.rectTransform.offsetMin = new Vector2(10f, 6f);
            activeBuffsText.rectTransform.offsetMax = new Vector2(-10f, 26f);
            activeBuffsText.gameObject.SetActive(false);

            // Bottom-Center 8-Slot Hotbar & Floating Held Item Pill (pivot 0.5, 0)
            Image heldBadgeBg = CreateGlassPanel(canvasGo.transform, "HeldItemBadge", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 112f), new Vector2(280f, 26f), glassDark, sprites);
            heldBadgeBg.raycastTarget = false;
            CanvasGroup heldBadgeCg = heldBadgeBg.gameObject.AddComponent<CanvasGroup>();
            heldBadgeCg.alpha = 0f;
            heldBadgeCg.blocksRaycasts = false;
            heldBadgeCg.interactable = false;
            Text heldItemBadgeText = CreateText(heldBadgeBg.transform, "Text", string.Empty, 13, TextAnchor.MiddleCenter, new Color(0.98f, 0.96f, 0.90f), font);
            heldItemBadgeText.fontStyle = FontStyle.Bold;
            heldBadgeBg.gameObject.SetActive(false);

            Image hotbarRoot = CreateGlassPanel(canvasGo.transform, "Hotbar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(748f, 92f), glassDark, sprites);
            Image[] hotbarFrames = new Image[8];
            Image[] hotbarIcons = new Image[8];
            Image[] hotbarSelOverlays = new Image[8];
            Text[] hotbarLabels = new Text[8];
            Image[] hotbarDurBars = new Image[8];
            UiMicroInteraction[] hotbarMicros = new UiMicroInteraction[8];
            for (int i = 0; i < 8; i++)
            {
                float x = -311.5f + i * 89f;
                Image frame = CreateSlotPanel(hotbarRoot.transform, $"Slot_{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(82f, 76f), glassSub, sprites);
                UiMicroInteraction micro = frame.gameObject.AddComponent<UiMicroInteraction>();

                Image hIcon = CreatePanel(frame.transform, "Icon", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(62f, 62f), Color.white, sprites.whiteFill);
                hIcon.preserveAspect = true;
                hIcon.raycastTarget = false;
                hIcon.enabled = false;

                Text numKey = CreateText(frame.transform, "KeyNum", $"{i + 1}", 11, TextAnchor.UpperLeft, new Color(0.84f, 0.90f, 0.96f, 0.95f), font);
                numKey.fontStyle = FontStyle.Bold;
                numKey.rectTransform.offsetMin = new Vector2(6f, 48f);
                numKey.rectTransform.offsetMax = new Vector2(-50f, -4f);

                Text lbl = CreateText(frame.transform, "Label", "", 14, TextAnchor.LowerRight, Color.white, font);
                lbl.fontStyle = FontStyle.Bold;
                lbl.rectTransform.offsetMin = new Vector2(22f, 7f);
                lbl.rectTransform.offsetMax = new Vector2(-6f, -46f);
                Outline lblOl = lbl.gameObject.AddComponent<Outline>();
                lblOl.effectColor = new Color(0f, 0f, 0f, 0.92f);
                lblOl.effectDistance = new Vector2(1f, -1f);

                Image dur = CreatePanel(frame.transform, "Durability", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 3f), new Vector2(66f, 4f), new Color(0.20f, 0.83f, 0.60f), sprites.barFill != null ? sprites.barFill : sprites.whiteFill);
                dur.type = Image.Type.Filled;
                dur.fillMethod = Image.FillMethod.Horizontal;
                dur.raycastTarget = false;
                dur.enabled = false;

                Image selOv = CreatePanel(frame.transform, "SelectGlow", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(1.0f, 0.68f, 0.16f, 1f), sprites.slotSelected);
                if (sprites.slotSelected != null) selOv.type = Image.Type.Sliced;
                selOv.raycastTarget = false;
                selOv.enabled = (i == 0);

                hotbarFrames[i] = frame;
                hotbarIcons[i] = hIcon;
                hotbarSelOverlays[i] = selOv;
                hotbarLabels[i] = lbl;
                hotbarDurBars[i] = dur;
                hotbarMicros[i] = micro;
            }

            // Bottom-Right Quick Controls Pill
            Image legendCard = CreateGlassPanel(canvasGo.transform, "ControlsLegend", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 24f), new Vector2(288f, 48f), glassDark, sprites);
            legendCard.raycastTarget = false;
            CanvasGroup legendCg = legendCard.gameObject.AddComponent<CanvasGroup>();
            Text legendTxt = CreateText(legendCard.transform, "LegendText", "[V] Wheel · [Tab] Craft · [B] Build\n[F5] Cam · [M] Map · [F6/F9] Save/Load", 11, TextAnchor.MiddleCenter, new Color(0.76f, 0.86f, 0.94f), font);

            // Center-Bottom Interaction Prompt & Legacy Toast
            Image promptCard = CreateGlassPanel(canvasGo.transform, "InteractPrompt", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -110f), new Vector2(440f, 64f), glassDark, sprites);
            Text promptKey = CreateText(promptCard.transform, "Key", "[E]", 20, TextAnchor.MiddleLeft, new Color(0.96f, 0.68f, 0.20f), font);
            promptKey.rectTransform.offsetMin = new Vector2(18f, 0f);
            Text promptLabel = CreateText(promptCard.transform, "Label", "Interact", 17, TextAnchor.UpperCenter, Color.white, font);
            promptLabel.rectTransform.offsetMin = new Vector2(60f, 26f);
            promptLabel.rectTransform.offsetMax = new Vector2(-12f, -8f);
            Text promptSub = CreateText(promptCard.transform, "Sub", "", 12, TextAnchor.LowerCenter, new Color(0.75f, 0.85f, 0.92f), font);
            promptSub.rectTransform.offsetMin = new Vector2(60f, 8f);
            promptSub.rectTransform.offsetMax = new Vector2(-12f, -30f);

            Image toastCard = CreateGlassPanel(canvasGo.transform, "ToastBanner", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(620f, 36f), glassSub, sprites);
            Text toastText = CreateText(toastCard.transform, "ToastText", "", 15, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.44f), font);

            SurvivalHudController hudCtrl = canvasGo.AddComponent<SurvivalHudController>();
            hudCtrl.Configure(
                vitalsEv, timeEv, promptEv, toastEv, invSnapEv,
                hpFill, hpText, stamFill, stamText, thirstFill, thirstText, warmthFill, warmthText, vignette,
                timeAndStatusText, foodTexts, foodRings,
                promptCard.gameObject, promptKey, promptLabel, promptSub,
                toastCard.gameObject, toastText,
                hotbarFrames, hotbarLabels, hotbarDurBars, heldItemBadgeText, invActEv,
                timePhaseIcon, sprites.iconSun, sprites.iconMoon,
                foodIcons, hotbarIcons, hotbarSelOverlays, sprites.categoryIcons,
                hotbarMicros, heldBadgeBg.gameObject, heldBadgeCg, activeBuffsText,
                hpGhostFill, stamGhostFill, thirstGhostFill, warmthGhostFill);

            // 4. Redesigned 3-Column Crafting + Spacious Inventory Panel (Tab)
            Image invPanelImg = CreateGlassPanel(canvasGo.transform, "InventoryCraftingPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1300f, 736f), modalBg, sprites);
            Image invTopTrim = CreatePanel(invPanelImg.transform, "EmberTopTrim", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(-24f, 3f), new Color(0.96f, 0.62f, 0.14f, 0.85f), sprites.whiteFill);
            invTopTrim.raycastTarget = false;
            Image headerBar = CreateGlassPanel(invPanelImg.transform, "HeaderBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(1236f, 52f), glassSub, sprites);

            Button modeCraftBtn = CreateButton(headerBar.transform, "Tab_Crafting", new Vector2(-490f, 0f), new Vector2(190f, 38f), glassDark, font, "CRAFTING", 14, sprites, out _);
            Button modeInvBtn = CreateButton(headerBar.transform, "Tab_Inventory", new Vector2(-288f, 0f), new Vector2(200f, 38f), glassDark, font, "INVENTORY (0/24)", 14, sprites, out Text modeInvLabel);
            Text stationHeader = CreateText(headerBar.transform, "StationHeader", "STATION: HAND · [Tab] Close", 15, TextAnchor.MiddleRight, new Color(0.96f, 0.68f, 0.24f), font);
            stationHeader.rectTransform.offsetMax = new Vector2(-20f, 0f);

            // 4A. Crafting 3-Column Root
            var craftRootGo = new GameObject("Crafting3ColRoot");
            craftRootGo.transform.SetParent(invPanelImg.transform, false);
            RectTransform craftRootRt = craftRootGo.AddComponent<RectTransform>();
            craftRootRt.anchorMin = Vector2.zero;
            craftRootRt.anchorMax = Vector2.one;
            craftRootRt.offsetMin = new Vector2(22f, 20f);
            craftRootRt.offsetMax = new Vector2(-22f, -76f);

            // Left Column: Search Box + Filter Tabs + ScrollRect of Recipes
            Image leftCol = CreateGlassPanel(craftRootGo.transform, "Left_RecipesCol", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(360f, 616f), glassDark, sprites);
            Image searchBg = CreateSlotPanel(leftCol.transform, "RecipeSearchBg", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(336f, 30f), glassSub, sprites);
            InputField searchInput = searchBg.gameObject.AddComponent<InputField>();
            Text searchPh = CreateText(searchBg.transform, "Placeholder", "Tìm công thức / nguyên liệu...", 12, TextAnchor.MiddleLeft, new Color(0.52f, 0.64f, 0.76f, 0.75f), font);
            searchPh.rectTransform.offsetMin = new Vector2(10f, 0f);
            Text searchTxt = CreateText(searchBg.transform, "Text", "", 12, TextAnchor.MiddleLeft, Color.white, font);
            searchTxt.rectTransform.offsetMin = new Vector2(10f, 0f);
            searchInput.textComponent = searchTxt;
            searchInput.placeholder = searchPh;
            searchInput.characterLimit = 32;

            string[] filterNames = { "All", "Tools", "Food", "Build/Relic" };
            Button[] filterBtns = new Button[4];
            for (int f = 0; f < 4; f++)
            {
                float fx = -126f + f * 84f;
                filterBtns[f] = CreateButton(leftCol.transform, $"Filter_{f}", new Vector2(fx, 246f), new Vector2(80f, 30f), glassSub, font, filterNames[f], 11, sprites, out _);
            }

            var scrollGo = new GameObject("RecipeScroll");
            scrollGo.transform.SetParent(leftCol.transform, false);
            RectTransform scrollRt = scrollGo.AddComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(10f, 12f);
            scrollRt.offsetMax = new Vector2(-10f, -88f);
            Image scrollBg = scrollGo.AddComponent<Image>();
            scrollBg.color = new Color(0.02f, 0.03f, 0.05f, 0.45f);
            scrollGo.AddComponent<RectMask2D>();
            ScrollRect sr = scrollGo.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 28f;

            var contentGo = new GameObject("Content");
            contentGo.transform.SetParent(scrollGo.transform, false);
            RectTransform contentRt = contentGo.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.sizeDelta = new Vector2(0f, 960f);
            VerticalLayoutGroup vlg = contentGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.padding = new RectOffset(4, 4, 4, 4);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            ContentSizeFitter csf = contentGo.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = contentRt;

            int rCount = recipes != null ? recipes.Length : 22;
            Button[] recBtns = new Button[rCount];
            Image[] recSwatches = new Image[rCount];
            Text[] recNames = new Text[rCount];
            Text[] recMarks = new Text[rCount];
            for (int i = 0; i < rCount; i++)
            {
                Image rowBg = CreateGlassPanel(contentGo.transform, $"RecipeRow_{i}", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320f, 44f), glassSub, sprites);
                LayoutElement le = rowBg.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 44f;
                Button btn = rowBg.gameObject.AddComponent<Button>();
                rowBg.gameObject.AddComponent<UiMicroInteraction>();

                Image sw = CreatePanel(rowBg.transform, "Swatch", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(32f, 32f), Color.white, sprites.whiteFill);
                sw.preserveAspect = true;
                sw.raycastTarget = false;
                Text rName = CreateText(rowBg.transform, "Name", "Recipe", 13, TextAnchor.MiddleLeft, Color.white, font);
                rName.rectTransform.offsetMin = new Vector2(44f, 2f);
                rName.rectTransform.offsetMax = new Vector2(-34f, -2f);
                Text rMark = CreateText(rowBg.transform, "Status", "✓", 15, TextAnchor.MiddleRight, Color.white, font);
                rMark.rectTransform.offsetMax = new Vector2(-10f, 0f);

                recBtns[i] = btn;
                recSwatches[i] = sw;
                recNames[i] = rName;
                recMarks[i] = rMark;
            }

            // Center Column: Big 3D Preview + Drag Rotator + Station Badge
            Image centerCol = CreateGlassPanel(craftRootGo.transform, "Center_PreviewCol", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-24f, 0f), new Vector2(420f, 616f), glassDark, sprites);
            var rawGo = new GameObject("Preview3DImage");
            rawGo.transform.SetParent(centerCol.transform, false);
            RectTransform rawRt = rawGo.AddComponent<RectTransform>();
            rawRt.anchoredPosition = new Vector2(0f, 44f);
            rawRt.sizeDelta = new Vector2(360f, 360f);
            RawImage rawImg = rawGo.AddComponent<RawImage>();
            rawImg.texture = previewRt;
            rawGo.AddComponent<PreviewDragRotator>().Configure(stage);

            Text dragHint = CreateText(centerCol.transform, "DragHint", "◀  Kéo chuột để xoay mô hình 3D PBR  ▶", 12, TextAnchor.MiddleCenter, new Color(0.64f, 0.74f, 0.84f), font);
            dragHint.rectTransform.anchoredPosition = new Vector2(0f, -158f);
            dragHint.rectTransform.sizeDelta = new Vector2(380f, 26f);

            Image stationBadgeBg = CreateGlassPanel(centerCol.transform, "StationBadge", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(360f, 44f), glassSub, sprites);
            Text stationBadgeText = CreateText(stationBadgeBg.transform, "Text", "HAND · READY", 14, TextAnchor.MiddleCenter, new Color(0.20f, 0.83f, 0.60f), font);

            // Right Column: Selected Recipe Info + 4 Ingredient Rows [Have/Need] + Progress + CRAFT
            Image rightCol = CreateGlassPanel(craftRootGo.transform, "Right_DetailCol", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(424f, 616f), glassDark, sprites);
            Text detTitle = CreateText(rightCol.transform, "DetailTitle", "STONE AXE x1", 22, TextAnchor.UpperLeft, Color.white, font);
            detTitle.rectTransform.offsetMin = new Vector2(20f, 520f);
            detTitle.rectTransform.offsetMax = new Vector2(-20f, -16f);

            Text detCat = CreateText(rightCol.transform, "DetailCategory", "TOOL · HAND", 12, TextAnchor.UpperLeft, new Color(0.58f, 0.76f, 0.90f), font);
            detCat.rectTransform.offsetMin = new Vector2(20f, 492f);
            detCat.rectTransform.offsetMax = new Vector2(-20f, -48f);

            Text detDesc = CreateText(rightCol.transform, "DetailDesc", "Description", 13, TextAnchor.UpperLeft, new Color(0.86f, 0.90f, 0.95f), font);
            detDesc.rectTransform.offsetMin = new Vector2(20f, 412f);
            detDesc.rectTransform.offsetMax = new Vector2(-20f, -74f);

            Text detStats = CreateText(rightCol.transform, "DetailStats", "Damage: 18", 13, TextAnchor.UpperLeft, new Color(0.96f, 0.82f, 0.42f), font);
            detStats.rectTransform.offsetMin = new Vector2(20f, 340f);
            detStats.rectTransform.offsetMax = new Vector2(-20f, -158f);

            Text ingHeader = CreateText(rightCol.transform, "IngHeader", "NGUYÊN LIỆU CẦN THIẾT  [Đang có / Cần]", 12, TextAnchor.UpperLeft, new Color(0.64f, 0.74f, 0.84f), font);
            ingHeader.rectTransform.offsetMin = new Vector2(20f, 306f);
            ingHeader.rectTransform.offsetMax = new Vector2(-20f, -280f);

            GameObject[] ingRows = new GameObject[4];
            Image[] ingSwatches = new Image[4];
            Text[] ingNames = new Text[4];
            Text[] ingCounts = new Text[4];
            for (int k = 0; k < 4; k++)
            {
                float iy = -24f - k * 46f;
                Image iRow = CreateGlassPanel(rightCol.transform, $"IngRow_{k}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, iy), new Vector2(384f, 40f), glassSub, sprites);
                Image iSw = CreatePanel(iRow.transform, "Swatch", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(28f, 28f), Color.white, sprites.whiteFill);
                iSw.preserveAspect = true;
                iSw.raycastTarget = false;
                Text iNm = CreateText(iRow.transform, "Name", "Wood Log", 14, TextAnchor.MiddleLeft, Color.white, font);
                iNm.rectTransform.offsetMin = new Vector2(44f, 0f);
                iNm.rectTransform.offsetMax = new Vector2(-110f, 0f);
                Text iCnt = CreateText(iRow.transform, "Count", "[4 / 2]", 14, TextAnchor.MiddleRight, new Color(0.20f, 0.83f, 0.60f), font);
                iCnt.rectTransform.offsetMax = new Vector2(-14f, 0f);
                ingRows[k] = iRow.gameObject;
                ingSwatches[k] = iSw;
                ingNames[k] = iNm;
                ingCounts[k] = iCnt;
            }

            Image craftBarBg = CreatePanel(rightCol.transform, "CraftProgressBg", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 84f), new Vector2(384f, 10f), new Color(0.02f, 0.03f, 0.05f, 0.95f), sprites.whiteFill);
            Image craftBarFill = CreateFillBar(craftBarBg.transform, new Color(0.96f, 0.62f, 0.14f, 1f), sprites);
            craftBarFill.fillAmount = 0f;

            Button craftBtn = CreateButton(rightCol.transform, "CraftActionBtn", new Vector2(0f, -248f), new Vector2(384f, 52f), new Color(0.86f, 0.50f, 0.12f, 0.96f), font, "CRAFT x1", 17, sprites, out Text craftBtnTxt);

            // 4B. Spacious 24-Slot Inventory Tab
            var invRootGo = new GameObject("InventoryTabRoot");
            invRootGo.transform.SetParent(invPanelImg.transform, false);
            RectTransform invRootRt = invRootGo.AddComponent<RectTransform>();
            invRootRt.anchorMin = Vector2.zero;
            invRootRt.anchorMax = Vector2.one;
            invRootRt.offsetMin = new Vector2(22f, 20f);
            invRootRt.offsetMax = new Vector2(-22f, -76f);

            Image invGridCard = CreateGlassPanel(invRootGo.transform, "InventoryGridCard", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(780f, 616f), glassDark, sprites);
            Text invHintBar = CreateText(invGridCard.transform, "DragHint", "Kéo thả hoặc LMB để hoán đổi/gộp · RMB chia đôi/thả 1 · Hàng [H1-H8] là Hotbar", 12, TextAnchor.UpperCenter, new Color(0.62f, 0.82f, 0.96f), font);
            invHintBar.rectTransform.offsetMin = new Vector2(12f, 566f);
            invHintBar.rectTransform.offsetMax = new Vector2(-12f, -12f);

            Button[] invBtns = new Button[24];
            Text[] invTxts = new Text[24];
            Image[] invSwatches = new Image[24];
            Image[] invIcons = new Image[24];
            for (int i = 0; i < 24; i++)
            {
                int col = i % 6;
                int row = i / 6;
                float ix = -305f + col * 122f;
                float iy = 172f - row * 120f;
                Image slotImg = CreateSlotPanel(invGridCard.transform, $"InvSlot_{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(ix, iy), new Vector2(112f, 108f), glassSub, sprites);
                invBtns[i] = slotImg.gameObject.AddComponent<Button>();
                slotImg.gameObject.AddComponent<UiMicroInteraction>();

                Image sw = CreatePanel(slotImg.transform, "Swatch", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(92f, 4f), Color.white, sprites.barFill != null ? sprites.barFill : sprites.whiteFill);
                sw.raycastTarget = false;
                sw.enabled = false;
                invSwatches[i] = sw;

                Image icon = CreatePanel(slotImg.transform, "Icon", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(64f, 64f), Color.white, sprites.whiteFill);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                icon.enabled = false;
                invIcons[i] = icon;

                invTxts[i] = CreateText(slotImg.transform, "Text", "—", 10, TextAnchor.LowerCenter, Color.white, font);
                invTxts[i].rectTransform.offsetMin = new Vector2(4f, 4f);
                invTxts[i].rectTransform.offsetMax = new Vector2(-4f, -74f);

                Text cornerNum = CreateText(slotImg.transform, "SlotNum", i < 8 ? $"H{i + 1}" : $"{i + 1}", 10, TextAnchor.UpperLeft, i < 8 ? new Color(0.22f, 0.74f, 0.97f) : new Color(0.55f, 0.64f, 0.76f), font);
                cornerNum.fontStyle = FontStyle.Bold;
                cornerNum.rectTransform.offsetMin = new Vector2(6f, 74f);
                cornerNum.rectTransform.offsetMax = new Vector2(-60f, -8f);
            }

            Image dragGhostRoot = CreateGlassPanel(canvasGo.transform, "DragCursorGhost", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), Vector2.zero, new Vector2(210f, 52f), modalBg, sprites);
            dragGhostRoot.raycastTarget = false;
            Image dragGhostSwatch = CreatePanel(dragGhostRoot.transform, "Swatch", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(40f, 40f), Color.white, sprites.whiteFill);
            dragGhostSwatch.preserveAspect = true;
            dragGhostSwatch.raycastTarget = false;
            Text dragGhostLabel = CreateText(dragGhostRoot.transform, "Label", "Item x1", 12, TextAnchor.MiddleLeft, Color.white, font);
            dragGhostLabel.rectTransform.offsetMin = new Vector2(52f, 2f);
            dragGhostLabel.rectTransform.offsetMax = new Vector2(-8f, -2f);
            dragGhostRoot.gameObject.SetActive(false);

            Image invDetailCard = CreateGlassPanel(invRootGo.transform, "InventoryDetailCard", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(430f, 616f), glassDark, sprites);
            var invRawGo = new GameObject("InvPreview3D");
            invRawGo.transform.SetParent(invDetailCard.transform, false);
            RectTransform invRawRt = invRawGo.AddComponent<RectTransform>();
            invRawRt.anchoredPosition = new Vector2(0f, 145f);
            invRawRt.sizeDelta = new Vector2(260f, 260f);
            invRawGo.AddComponent<RawImage>().texture = previewRt;

            Text invDetTitle = CreateText(invDetailCard.transform, "InvTitle", "Selected Item", 20, TextAnchor.UpperCenter, new Color(0.96f, 0.72f, 0.24f), font);
            invDetTitle.rectTransform.offsetMin = new Vector2(18f, 240f);
            invDetTitle.rectTransform.offsetMax = new Vector2(-18f, -310f);
            Text invDetDesc = CreateText(invDetailCard.transform, "InvDesc", "Select a slot to inspect.", 14, TextAnchor.UpperLeft, Color.white, font);
            invDetDesc.rectTransform.offsetMin = new Vector2(20f, 95f);
            invDetDesc.rectTransform.offsetMax = new Vector2(-20f, -346f);

            Button invUseBtn = CreateButton(invDetailCard.transform, "UseConsumeBtn", new Vector2(-95f, -252f), new Vector2(178f, 46f), new Color(0.18f, 0.58f, 0.36f, 0.95f), font, "USE / CONSUME", 14, sprites, out _);
            Button invDropBtn = CreateButton(invDetailCard.transform, "DropItemBtn", new Vector2(95f, -252f), new Vector2(178f, 46f), glassSub, font, "DROP 3D [Q]", 14, sprites, out _);

            CraftingInventoryPanel invPanel = canvasGo.AddComponent<CraftingInventoryPanel>();
            invPanel.Configure(
                invSnapEv, craftReqEv, invActEv,
                invPanelImg.gameObject, craftRootGo, invRootGo,
                modeCraftBtn, modeInvBtn, modeInvLabel, stationHeader,
                recipes, filterBtns, recBtns, recSwatches, recNames, recMarks,
                stage, stationBadgeText, stationBadgeBg,
                detTitle, detCat, detDesc, detStats,
                ingRows, ingSwatches, ingNames, ingCounts,
                craftBarFill, craftBtn, craftBtnTxt,
                invBtns, invTxts, invDetTitle, invDetDesc, invUseBtn, invDropBtn,
                invSwatches, dragGhostRoot.gameObject, dragGhostSwatch, dragGhostLabel, searchInput, contentRt,
                invIcons, sprites.categoryIcons);

            // 5. Build Mode Bar (B) — 14 Pieces compact & clear above Hotbar and between VitalsPanel / ControlsLegend
            Image buildRoot = CreateGlassPanel(canvasGo.transform, "BuildModeBar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1092f, 108f), glassDark, sprites);
            Button[] pieceBtns = new Button[14];
            Text[] pieceTxts = new Text[14];
            for (int i = 0; i < 14; i++)
            {
                float bx = -487.5f + i * 75f;
                pieceBtns[i] = CreateButton(buildRoot.transform, $"BuildPiece_{i}", new Vector2(bx, 17f), new Vector2(71f, 50f), glassSub, font, "Piece", 9, sprites, out pieceTxts[i]);
            }
            Text buildCostText = CreateText(buildRoot.transform, "BuildCostText", "Select a build piece", 13, TextAnchor.LowerCenter, Color.white, font);
            buildCostText.rectTransform.offsetMin = new Vector2(16f, 8f);
            BuildModeHud buildHud = canvasGo.AddComponent<BuildModeHud>();
            buildHud.Configure(buildStateEv, invSnapEv, selectPieceEv, buildRoot.gameObject, pieceBtns, pieceTxts, buildCostText);

            // 6. Narrative Ink Dialogue Panel
            Image narRoot = CreateGlassPanel(canvasGo.transform, "NarrativePanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 440f), modalBg, sprites);
            Text narSpeaker = CreateText(narRoot.transform, "Speaker", "Narrator", 22, TextAnchor.UpperLeft, new Color(0.38f, 0.92f, 0.86f), font);
            narSpeaker.rectTransform.offsetMin = new Vector2(28f, 0f);
            narSpeaker.rectTransform.offsetMax = new Vector2(-28f, -20f);
            Text narBody = CreateText(narRoot.transform, "Body", "...", 17, TextAnchor.UpperLeft, Color.white, font);
            narBody.rectTransform.offsetMin = new Vector2(28f, 175f);
            narBody.rectTransform.offsetMax = new Vector2(-28f, -64f);

            Button[] chBtns = new Button[4];
            Text[] chTxts = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                chBtns[i] = CreateButton(narRoot.transform, $"Choice_{i}", new Vector2(0f, -45f - i * 44f), new Vector2(750f, 38f), glassSub, font, $"[{i + 1}] Choice", 14, sprites, out chTxts[i]);
            }
            NarrativeDialoguePanel narPanel = canvasGo.AddComponent<NarrativeDialoguePanel>();
            narPanel.Configure(narrativeEv, narRoot.gameObject, narSpeaker, narBody, chBtns, chTxts);

            // 7. Game Mode & Pause Modal (Esc / Start)
            Image modeRoot = CreateGlassPanel(canvasGo.transform, "GameModeMenuPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940f, 580f), modalBg, sprites);
            Text title = CreateText(modeRoot.transform, "GameTitle", "EMBERISLE — 3D SURVIVAL", 28, TextAnchor.UpperCenter, new Color(0.96f, 0.68f, 0.24f), font);
            title.rectTransform.offsetMin = new Vector2(20f, 0f);
            title.rectTransform.offsetMax = new Vector2(-20f, -24f);

            Text activeModeText = CreateText(modeRoot.transform, "ActiveMode", "Current Mode: Survival", 17, TextAnchor.UpperCenter, new Color(0.45f, 0.92f, 0.78f), font);
            activeModeText.rectTransform.offsetMin = new Vector2(20f, 0f);
            activeModeText.rectTransform.offsetMax = new Vector2(-20f, -68f);

            Button[] modeBtns = new Button[3];
            Text[] modeTxts = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                float mx = -286f + i * 286f;
                modeBtns[i] = CreateButton(modeRoot.transform, $"ModeBtn_{i}", new Vector2(mx, 60f), new Vector2(266f, 180f), glassSub, font, "Mode", 14, sprites, out modeTxts[i]);
            }

            Text controlsHelp = CreateText(
                modeRoot.transform,
                "ControlsGuide",
                "WASD Move/Swim | Shift Sprint | Space Jump | LMB Action | E Interact | F5 Camera (1P/3P)\nF Quick-Eat | Q Drop | 1-8 Hotbar | Tab Craft & Drag-Drop | B Build | R Rotate | M Map | F6/F9 Save/Load | Esc Menu",
                12,
                TextAnchor.MiddleCenter,
                new Color(0.84f, 0.88f, 0.94f),
                font);
            controlsHelp.rectTransform.offsetMin = new Vector2(24f, 95f);
            controlsHelp.rectTransform.offsetMax = new Vector2(-24f, -380f);

            Button resumeBtn = CreateButton(modeRoot.transform, "ResumeBtn", new Vector2(0f, -225f), new Vector2(280f, 52f), new Color(0.86f, 0.50f, 0.12f, 0.96f), font, "START / CREATE SURVIVOR", 16, sprites, out _);
            Button saveBtn = CreateButton(modeRoot.transform, "SaveBtn", new Vector2(-300f, -225f), new Vector2(210f, 46f), glassSub, font, "SAVE GAME (F6)", 14, sprites, out _);
            Button loadBtn = CreateButton(modeRoot.transform, "LoadBtn", new Vector2( 300f, -225f), new Vector2(210f, 46f), glassSub, font, "LOAD GAME (F9)", 14, sprites, out _);

            GameModeMenuPanel modePanel = canvasGo.AddComponent<GameModeMenuPanel>();
            modePanel.Configure(modeRoot.gameObject, modeBtns, modeTxts, resumeBtn, activeModeText, saveBtn, loadBtn);

            // 8. Interactive Island Cartography Map Overlay (M)
            Image mapRoot = CreateGlassPanel(canvasGo.transform, "IslandMapPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 710f), modalBg, sprites);
            Text mapTitle = CreateText(mapRoot.transform, "MapTitle", "EMBERISLE — CARTOGRAPHY MAP (6 REGIONS)", 22, TextAnchor.UpperCenter, new Color(0.96f, 0.72f, 0.28f), font);
            mapTitle.rectTransform.offsetMax = new Vector2(-16f, -18f);

            var mapImgGo = new GameObject("MapTextureImage");
            mapImgGo.transform.SetParent(mapRoot.transform, false);
            RectTransform mapImgRt = mapImgGo.AddComponent<RectTransform>();
            mapImgRt.anchoredPosition = new Vector2(0f, -10f);
            mapImgRt.sizeDelta = new Vector2(540f, 540f);
            RawImage mapRawImg = mapImgGo.AddComponent<RawImage>();

            RectTransform[] pinRts = new RectTransform[6];
            Text[] pinTexts = new Text[6];
            for (int i = 0; i < 6; i++)
            {
                var pinGo = new GameObject($"RegionPin_{i}");
                pinGo.transform.SetParent(mapImgGo.transform, false);
                RectTransform prt = pinGo.AddComponent<RectTransform>();
                prt.sizeDelta = new Vector2(160f, 28f);
                Text pt = CreateText(pinGo.transform, "PinLabel", "Region", 12, TextAnchor.MiddleCenter, Color.white, font);
                pinRts[i] = prt;
                pinTexts[i] = pt;
            }

            Image playerArrow = CreatePanel(mapImgGo.transform, "PlayerArrow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14f, 20f), new Color(1f, 0.92f, 0.25f, 1f), sprites.roundedCard);
            Text mapStats = CreateText(mapRoot.transform, "MapStats", "Regions Explored: 1 / 6 | Press [M] or [Esc] to close", 15, TextAnchor.LowerCenter, new Color(0.75f, 0.92f, 0.88f), font);
            mapStats.rectTransform.offsetMin = new Vector2(16f, 16f);

            CompassAndMapHud compassHud = canvasGo.AddComponent<CompassAndMapHud>();
            compassHud.Configure(
                compassBearing, regionBadge, nearestPoi,
                discBanner.gameObject, discTitle, discSub, discCg,
                mapRoot.gameObject, mapRawImg, playerArrow.rectTransform, mapStats, pinRts, pinTexts);

            // 9. Rich 3D PBR Character Creation & Customization Panel
            Image charRoot = CreateGlassPanel(canvasGo.transform, "CharacterCreationPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240f, 736f), modalBg, sprites);
            Text charTitle = CreateText(charRoot.transform, "Title", "CREATE YOUR SURVIVOR", 26, TextAnchor.UpperLeft, new Color(0.96f, 0.68f, 0.24f), font);
            charTitle.rectTransform.offsetMin = new Vector2(28f, 670f);
            charTitle.rectTransform.offsetMax = new Vector2(-280f, -18f);

            Text charModeSub = CreateText(charRoot.transform, "ModeSub", "MODE: SURVIVAL", 15, TextAnchor.UpperRight, new Color(0.45f, 0.92f, 0.78f), font);
            charModeSub.rectTransform.offsetMin = new Vector2(700f, 670f);
            charModeSub.rectTransform.offsetMax = new Vector2(-28f, -22f);

            Image charLeft = CreateGlassPanel(charRoot.transform, "CharPreviewCard", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, -22f), new Vector2(440f, 628f), glassDark, sprites);
            var charRawGo = new GameObject("CharPreviewRaw");
            charRawGo.transform.SetParent(charLeft.transform, false);
            RectTransform charRawRt = charRawGo.AddComponent<RectTransform>();
            charRawRt.anchoredPosition = new Vector2(0f, 32f);
            charRawRt.sizeDelta = new Vector2(360f, 500f);
            charRawGo.AddComponent<RawImage>().texture = charPreviewRt;
            charRawGo.AddComponent<CharacterTurntableDrag>().Configure(charStage);

            Button rotLeftBtn = CreateButton(charLeft.transform, "RotateLeft", new Vector2(-142f, -268f), new Vector2(118f, 36f), glassSub, font, "◀ XOAY", 12, sprites, out _);
            Button randCharBtn = CreateButton(charLeft.transform, "RandomizeBtn", new Vector2(0f, -268f), new Vector2(142f, 36f), new Color(0.16f, 0.44f, 0.56f, 0.94f), font, "NGẪU NHIÊN", 12, sprites, out _);
            Button rotRightBtn = CreateButton(charLeft.transform, "RotateRight", new Vector2(142f, -268f), new Vector2(118f, 36f), glassSub, font, "XOAY ▶", 12, sprites, out _);

            Image charRight = CreateGlassPanel(charRoot.transform, "CharControlsCard", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, -22f), new Vector2(730f, 628f), glassDark, sprites);

            Text MakeCharLabel(string objName, string caption, Vector2 pos, Vector2 size)
            {
                var lGo = new GameObject(objName);
                lGo.transform.SetParent(charRight.transform, false);
                RectTransform lrt = lGo.AddComponent<RectTransform>();
                lrt.anchoredPosition = pos;
                lrt.sizeDelta = size;
                Text lt = lGo.AddComponent<Text>();
                lt.font = font;
                lt.text = caption;
                lt.fontSize = 11;
                lt.alignment = TextAnchor.MiddleLeft;
                lt.color = new Color(0.64f, 0.76f, 0.88f);
                lt.raycastTarget = false;
                return lt;
            }

            // 1. Name
            MakeCharLabel("NameLbl", "TÊN NHÂN VẬT", new Vector2(0f, 286f), new Vector2(682f, 16f));
            Image inputBg = CreateGlassPanel(charRight.transform, "NameInputBg", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 260f), new Vector2(682f, 34f), glassSub, sprites);
            InputField nameInput = inputBg.gameObject.AddComponent<InputField>();
            Text nameTxt = CreateText(inputBg.transform, "Text", "Castaway", 15, TextAnchor.MiddleLeft, Color.white, font);
            nameTxt.rectTransform.offsetMin = new Vector2(12f, 0f);
            nameInput.textComponent = nameTxt;
            nameInput.characterLimit = 20;

            // 2. Body Preset (4)
            MakeCharLabel("BodyLbl", "VÓC DÁNG & TỈ LỆ TAY (4)", new Vector2(0f, 228f), new Vector2(682f, 16f));
            string[] bodyTitles = charProfile != null && charProfile.bodyNames != null && charProfile.bodyNames.Length >= 4
                ? charProfile.bodyNames
                : new[] { "Nam · Rắn rỏi", "Nam · Vạm vỡ", "Nữ · Linh hoạt", "Nữ · Mạnh mẽ" };
            Button[] bodyBtns = new Button[4];
            for (int b = 0; b < 4; b++)
            {
                float bx = -255f + b * 170f;
                bodyBtns[b] = CreateButton(charRight.transform, $"Body_{b}", new Vector2(bx, 202f), new Vector2(162f, 32f), glassSub, font, bodyTitles[b], 12, sprites, out _);
            }

            // 3. Hair Style (8 in 2x4 grid)
            MakeCharLabel("HairLbl", "KIỂU TÓC (8)", new Vector2(0f, 170f), new Vector2(682f, 16f));
            string[] hairTitles = charProfile != null && charProfile.hairNames != null && charProfile.hairNames.Length >= 8
                ? charProfile.hairNames
                : new[] { "Tóc ngắn", "Búi sau", "Xoăn rối", "Cạo gọn", "Dài thẳng", "Đuôi ngựa", "Mohawk", "Mái rẽ" };
            Button[] hairBtns = new Button[8];
            for (int h = 0; h < 8; h++)
            {
                int col = h % 4;
                int row = h / 4;
                float hx = -255f + col * 170f;
                float hy = 144f - row * 36f;
                hairBtns[h] = CreateButton(charRight.transform, $"Hair_{h}", new Vector2(hx, hy), new Vector2(162f, 30f), glassSub, font, hairTitles[h], 12, sprites, out _);
            }

            // 4. Skin Tones (8)
            MakeCharLabel("SkinLbl", "MÀU DA ĐỒNG BỘ TAY GÓC NHÌN 1 & 3 (8)", new Vector2(0f, 76f), new Vector2(682f, 16f));
            Button[] skinBtns = new Button[8];
            for (int s = 0; s < 8; s++)
            {
                Color swCol = charProfile != null ? charProfile.GetSkinColor(s) : Color.white;
                skinBtns[s] = CreateButton(charRight.transform, $"Skin_{s}", new Vector2(-298f + s * 85f, 52f), new Vector2(76f, 28f), swCol, font, "", 11, sprites, out _);
            }

            // 5. Hair Color (8) + Eye Color (5)
            MakeCharLabel("HairColLbl", "MÀU TÓC (8)", new Vector2(-174f, 22f), new Vector2(334f, 16f));
            Button[] hairColBtns = new Button[8];
            for (int hc = 0; hc < 8; hc++)
            {
                Color hcCol = charProfile != null ? charProfile.GetHairColor(hc) : Color.black;
                hairColBtns[hc] = CreateButton(charRight.transform, $"HairCol_{hc}", new Vector2(-315f + hc * 42f, 0f), new Vector2(36f, 26f), hcCol, font, "", 10, sprites, out _);
            }

            MakeCharLabel("EyeColLbl", "MÀU MẮT (5)", new Vector2(180f, 22f), new Vector2(320f, 16f));
            Button[] eyeBtns = new Button[5];
            for (int ec = 0; ec < 5; ec++)
            {
                Color eCol = charProfile != null ? charProfile.GetEyeColor(ec) : Color.blue;
                eyeBtns[ec] = CreateButton(charRight.transform, $"EyeCol_{ec}", new Vector2(72f + ec * 56f, 0f), new Vector2(48f, 26f), eCol, font, "", 10, sprites, out _);
            }

            // 6. Facial Hair (4) + Accessory (4)
            MakeCharLabel("FacialLbl", "RÂU MẶT (4)", new Vector2(-174f, -28f), new Vector2(334f, 16f));
            string[] facialTitles = charProfile != null && charProfile.facialHairNames != null && charProfile.facialHairNames.Length >= 4
                ? charProfile.facialHairNames
                : new[] { "Không", "Râu lún phún", "Râu quai nón", "Râu dê" };
            Button[] facialBtns = new Button[4];
            for (int f = 0; f < 4; f++)
            {
                facialBtns[f] = CreateButton(charRight.transform, $"Facial_{f}", new Vector2(-292f + f * 83f, -54f), new Vector2(77f, 28f), glassSub, font, facialTitles[f], 10, sprites, out _);
            }

            MakeCharLabel("AccLbl", "PHỤ KIỆN (4)", new Vector2(174f, -28f), new Vector2(334f, 16f));
            string[] accTitles = charProfile != null && charProfile.accessoryNames != null && charProfile.accessoryNames.Length >= 4
                ? charProfile.accessoryNames
                : new[] { "Không", "Khăn trán", "Mũ thám hiểm", "Khăn choàng" };
            Button[] accBtns = new Button[4];
            for (int a = 0; a < 4; a++)
            {
                accBtns[a] = CreateButton(charRight.transform, $"Acc_{a}", new Vector2(56f + a * 83f, -54f), new Vector2(77f, 28f), glassSub, font, accTitles[a], 10, sprites, out _);
            }

            // 7. Outfits (6 in 2x3 grid)
            MakeCharLabel("OutfitLbl", "TRANG PHỤC SINH TỒN (6)", new Vector2(0f, -86f), new Vector2(682f, 16f));
            Button[] outfitBtns = new Button[6];
            for (int o = 0; o < 6; o++)
            {
                int col = o % 3;
                int row = o / 3;
                float ox = -226f + col * 226f;
                float oy = -114f - row * 36f;
                string oName = charProfile != null ? charProfile.GetOutfit(o).outfitName : $"Outfit {o + 1}";
                outfitBtns[o] = CreateButton(charRight.transform, $"Outfit_{o}", new Vector2(ox, oy), new Vector2(216f, 30f), glassSub, font, oName, 12, sprites, out _);
            }

            MakeCharLabel("OnceNote", "* Đồng bộ 100% tay góc nhìn 1 & mô hình góc nhìn 3 [F5] · [F6/F9] Lưu/Tải", new Vector2(0f, -194f), new Vector2(682f, 20f));

            Button confirmCharBtn = CreateButton(charRight.transform, "ConfirmSurvivorBtn", new Vector2(0f, -250f), new Vector2(682f, 52f), new Color(0.86f, 0.50f, 0.12f, 0.98f), font, "BẮT ĐẦU SINH TỒN  ▶", 18, sprites, out _);

            CharacterCreationPanel charPanel = canvasGo.AddComponent<CharacterCreationPanel>();
            charPanel.Configure(
                creatorStateEv, charProfileEv, confirmCharEv, charProfile,
                charRoot.gameObject, charModeSub, nameInput,
                bodyBtns, hairBtns, hairColBtns, skinBtns, eyeBtns, facialBtns, accBtns, outfitBtns,
                rotLeftBtn, rotRightBtn, randCharBtn, confirmCharBtn, charStage);

            // 10. Contextual Glassmorphic HUD Controller
            ContextualHudController ctxHud = canvasGo.AddComponent<ContextualHudController>();
            ctxHud.Configure(vitalsEv, timeEv, promptEv, new[] { vitalsCg, timeCg, compassCg, legendCg });

            // 11. Right-side 3D Item Toast Notification Card
            Image toast3DCard = CreateGlassPanel(canvasGo.transform, "ItemToast3DCard", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(360f, -135f), new Vector2(356f, 108f), modalBg, sprites);
            CanvasGroup toast3DCg = toast3DCard.gameObject.AddComponent<CanvasGroup>();
            Image toastAccent = CreatePanel(toast3DCard.transform, "AccentStrip", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(3f, 0f), new Vector2(6f, 0f), new Color(0.96f, 0.62f, 0.14f, 1f), sprites.whiteFill);
            var toastRawGo = new GameObject("Toast3DRaw");
            toastRawGo.transform.SetParent(toast3DCard.transform, false);
            RectTransform toastRawRt = toastRawGo.AddComponent<RectTransform>();
            toastRawRt.anchorMin = new Vector2(0f, 0.5f);
            toastRawRt.anchorMax = new Vector2(0f, 0.5f);
            toastRawRt.anchoredPosition = new Vector2(58f, 0f);
            toastRawRt.sizeDelta = new Vector2(84f, 84f);
            toastRawGo.AddComponent<RawImage>().texture = toastPreviewRt != null ? toastPreviewRt : previewRt;

            Text toastKindTxt = CreateText(toast3DCard.transform, "KindBadge", "PICKUP", 11, TextAnchor.UpperLeft, new Color(0.45f, 0.92f, 0.78f), font);
            toastKindTxt.rectTransform.offsetMin = new Vector2(110f, 64f);
            toastKindTxt.rectTransform.offsetMax = new Vector2(-12f, -10f);
            Text toastTitleTxt = CreateText(toast3DCard.transform, "ToastTitle", "+1 Grilled Fish", 16, TextAnchor.MiddleLeft, Color.white, font);
            toastTitleTxt.rectTransform.offsetMin = new Vector2(110f, 28f);
            toastTitleTxt.rectTransform.offsetMax = new Vector2(-12f, -26f);
            Text toastSubTxt = CreateText(toast3DCard.transform, "ToastSub", "Food · Bag 1", 12, TextAnchor.LowerLeft, new Color(0.76f, 0.84f, 0.92f), font);
            toastSubTxt.rectTransform.offsetMin = new Vector2(110f, 12f);
            toastSubTxt.rectTransform.offsetMax = new Vector2(-12f, -64f);
            Image toastTimerBar = CreatePanel(toast3DCard.transform, "TimerBar", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 2f), new Vector2(0f, 4f), new Color(0.96f, 0.62f, 0.14f, 1f), sprites.whiteFill);
            toastTimerBar.type = Image.Type.Filled;
            toastTimerBar.fillMethod = Image.FillMethod.Horizontal;

            ItemToast3DPanel toast3DPanel = canvasGo.AddComponent<ItemToast3DPanel>();
            toast3DPanel.Configure(itemToastEv, toast3DCard.rectTransform, toast3DCg, toastAccent, toastTimerBar, toastTitleTxt, toastSubTxt, toastKindTxt, toastStage);

            // 12. Top-Center Crimson Blood Moon Alert Banner
            Image bmBanner = CreateGlassPanel(canvasGo.transform, "BloodMoonAlertBanner", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 110f), new Vector2(640f, 74f), new Color(0.24f, 0.04f, 0.05f, 0.92f), sprites);
            CanvasGroup bmCg = bmBanner.gameObject.AddComponent<CanvasGroup>();
            Image bmGlowTrim = CreatePanel(bmBanner.transform, "GlowTrim", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 2f), new Vector2(0f, 4f), new Color(1f, 0.24f, 0.16f, 1f), sprites.whiteFill);
            Text bmTitle = CreateText(bmBanner.transform, "BMTitle", "BLOOD MOON RISES", 20, TextAnchor.UpperCenter, new Color(1f, 0.42f, 0.32f), font);
            bmTitle.rectTransform.offsetMax = new Vector2(-12f, -8f);
            Text bmSub = CreateText(bmBanner.transform, "BMSub", "Shadow Stalkers grow bold! Hold Torches & Guard Campfires", 13, TextAnchor.LowerCenter, new Color(0.98f, 0.84f, 0.80f), font);
            bmSub.rectTransform.offsetMin = new Vector2(12f, 10f);

            BloodMoonAlertBanner bmBannerCtrl = canvasGo.AddComponent<BloodMoonAlertBanner>();
            bmBannerCtrl.Configure(timeEv, bmBanner.rectTransform, bmCg, bmGlowTrim, bmTitle, bmSub);

            // 13. Screen-Space Overlay Projected World Badge (renders ABOVE all 3D geometry, BELOW modal panels!)
            Image wbPlate = CreateGlassPanel(canvasGo.transform, "WorldBadgeCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(326f, 86f), modalBg, sprites);
            wbPlate.raycastTarget = false;
            wbPlate.transform.SetSiblingIndex(2); // Right after EdgeVignette & Crosshair -> under all modals & HUD alerts!
            CanvasGroup wbCg = wbPlate.gameObject.AddComponent<CanvasGroup>();
            wbCg.alpha = 0f;
            wbCg.blocksRaycasts = false;
            wbCg.interactable = false;

            Image wbAccent = CreatePanel(wbPlate.transform, "Accent", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(3f, 0f), new Vector2(6f, 0f), new Color(1f, 0.65f, 0.24f, 1f), sprites.whiteFill);
            wbAccent.raycastTarget = false;
            Text wbTitle = CreateText(wbPlate.transform, "Title", "Station", 16, TextAnchor.UpperLeft, Color.white, font);
            wbTitle.fontStyle = FontStyle.Bold;
            wbTitle.raycastTarget = false;
            wbTitle.rectTransform.offsetMin = new Vector2(16f, 34f);
            wbTitle.rectTransform.offsetMax = new Vector2(-12f, -8f);
            Text wbSub = CreateText(wbPlate.transform, "Subtitle", "Status", 11, TextAnchor.UpperLeft, new Color(0.80f, 0.90f, 0.96f), font);
            wbSub.raycastTarget = false;
            wbSub.rectTransform.offsetMin = new Vector2(16f, 20f);
            wbSub.rectTransform.offsetMax = new Vector2(-12f, -30f);
            Image wbTrack = CreatePanel(wbPlate.transform, "ProgressTrack", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(2f, 9f), new Vector2(-28f, 7f), new Color(0.03f, 0.05f, 0.08f, 0.95f), sprites.whiteFill);
            wbTrack.raycastTarget = false;
            Image wbFill = CreateFillBar(wbTrack.transform, new Color(1f, 0.65f, 0.24f, 1f), sprites);
            wbFill.raycastTarget = false;

            // Campfire 3-Slot Visual Cooking Card sub-hierarchy
            var cookRowGo = new GameObject("CookSlotsRow");
            cookRowGo.transform.SetParent(wbPlate.transform, false);
            RectTransform cookRowRt = cookRowGo.AddComponent<RectTransform>();
            cookRowRt.anchorMin = new Vector2(0f, 0f);
            cookRowRt.anchorMax = new Vector2(1f, 0f);
            cookRowRt.pivot = new Vector2(0.5f, 0f);
            cookRowRt.anchoredPosition = new Vector2(4f, 28f);
            cookRowRt.sizeDelta = new Vector2(-26f, 68f);

            var cookIcons = new Image[3];
            var cookBars = new Image[3];
            var cookLabels = new Text[3];
            for (int cs = 0; cs < 3; cs++)
            {
                float cx = -114f + cs * 114f;
                Image slotBox = CreateSlotPanel(cookRowGo.transform, $"CookSlot_{cs}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, 0f), new Vector2(106f, 64f), glassSub, sprites);
                slotBox.raycastTarget = false;

                Image sIcon = CreatePanel(slotBox.transform, "Icon", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 4f), new Vector2(36f, 36f), Color.white, sprites.whiteFill);
                sIcon.preserveAspect = true;
                sIcon.raycastTarget = false;
                sIcon.enabled = false;

                Text sLbl = CreateText(slotBox.transform, "State", "EMPTY", 11, TextAnchor.MiddleRight, new Color(0.76f, 0.86f, 0.94f), font);
                sLbl.fontStyle = FontStyle.Bold;
                sLbl.rectTransform.offsetMin = new Vector2(42f, 16f);
                sLbl.rectTransform.offsetMax = new Vector2(-8f, -6f);

                Image sBarTrack = CreatePanel(slotBox.transform, "BarTrack", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 7f), new Vector2(-12f, 6f), new Color(0.02f, 0.03f, 0.05f, 0.95f), sprites.whiteFill);
                sBarTrack.raycastTarget = false;
                Image sBarFill = CreateFillBar(sBarTrack.transform, new Color(0.96f, 0.72f, 0.22f, 1f), sprites);
                sBarFill.raycastTarget = false;

                cookIcons[cs] = sIcon;
                cookBars[cs] = sBarFill;
                cookLabels[cs] = sLbl;
            }
            cookRowGo.SetActive(false);

            Image wbFuelTrack = CreatePanel(wbPlate.transform, "FuelTrack", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(4f, 12f), new Vector2(-28f, 12f), new Color(0.03f, 0.05f, 0.08f, 0.95f), sprites.whiteFill);
            wbFuelTrack.raycastTarget = false;
            Image wbFuelFill = CreateFillBar(wbFuelTrack.transform, new Color(0.98f, 0.46f, 0.14f, 1f), sprites);
            wbFuelFill.raycastTarget = false;
            Text wbFuelText = CreateText(wbFuelTrack.transform, "FuelText", "FUEL 75s", 9, TextAnchor.MiddleCenter, Color.white, font);
            wbFuelText.fontStyle = FontStyle.Bold;
            wbFuelTrack.gameObject.SetActive(false);

            // 13B. Interactive Cooking Pot Panel (Pure SO Event Channels)
            Image potRoot = CreateGlassPanel(canvasGo.transform, "CookingPotPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1260f, 690f), modalBg, sprites);
            Image potHeader = CreateGlassPanel(potRoot.transform, "PotHeader", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(1216f, 48f), glassSub, sprites);
            Text potTitle = CreateText(potHeader.transform, "PotTitle", "COOKING POT  ·  FUEL + 3 INGREDIENTS + 2 SPICES", 16, TextAnchor.MiddleLeft, new Color(1f, 0.78f, 0.34f), font);
            potTitle.rectTransform.offsetMin = new Vector2(18f, 0f);
            potTitle.fontStyle = FontStyle.Bold;
            Button potCloseBtn = CreateButton(potHeader.transform, "PotCloseBtn", new Vector2(546f, 0f), new Vector2(96f, 34f), new Color(0.55f, 0.16f, 0.16f, 0.92f), font, "CLOSE", 12, sprites, out _);

            // Left: 24-slot Backpack quick-deposit grid (4 cols x 6 rows)
            Image potBagCol = CreateGlassPanel(potRoot.transform, "PotBagCol", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, -24f), new Vector2(360f, 590f), glassDark, sprites);
            Text potBagHdr = CreateText(potBagCol.transform, "BagHdr", "BACKPACK (Click to Load)", 13, TextAnchor.UpperCenter, new Color(0.84f, 0.90f, 0.96f), font);
            potBagHdr.rectTransform.offsetMax = new Vector2(0f, -12f);
            Button[] potBagBtns = new Button[24];
            Image[] potBagIcons = new Image[24];
            Text[] potBagCounts = new Text[24];
            for (int i = 0; i < 24; i++)
            {
                int row = i / 4;
                int col = i % 4;
                float bx = -120f + col * 80f;
                float by = 216f - row * 82f;
                Button b = CreateButton(potBagCol.transform, $"PotBag_{i}", new Vector2(bx, by), new Vector2(72f, 72f), glassSub, font, "", 11, sprites, out Text ct);
                ct.alignment = TextAnchor.LowerRight;
                ct.rectTransform.offsetMin = new Vector2(4f, 4f);
                ct.rectTransform.offsetMax = new Vector2(-6f, -44f);
                Image ic = CreatePanel(b.transform, "Icon", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(52f, 52f), Color.white, sprites.whiteFill);
                ic.preserveAspect = true;
                ic.raycastTarget = false;
                ic.enabled = false;
                potBagBtns[i] = b;
                potBagIcons[i] = ic;
                potBagCounts[i] = ct;
            }

            // Center: Fuel + 3 Ingredients + 2 Spices + Result Preview + Cook Bar + Output
            Image potMidCol = CreateGlassPanel(potRoot.transform, "PotStationCol", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-10f, -24f), new Vector2(450f, 590f), glassDark, sprites);
            Text potStatusTxt = CreateText(potMidCol.transform, "PotStatus", "Add fuel, seafood/produce & spices", 13, TextAnchor.UpperCenter, new Color(0.95f, 0.88f, 0.72f), font);
            potStatusTxt.rectTransform.offsetMax = new Vector2(-10f, -14f);

            void MakePotSlot(string name, Vector2 pos, string tag, out Button btn, out Image icon, out Text count)
            {
                btn = CreateButton(potMidCol.transform, name, pos, new Vector2(88f, 82f), glassSub, font, tag, 11, sprites, out count);
                count.alignment = TextAnchor.LowerCenter;
                count.rectTransform.offsetMin = new Vector2(2f, 4f);
                count.rectTransform.offsetMax = new Vector2(-2f, -54f);
                icon = CreatePanel(btn.transform, "Icon", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(52f, 52f), Color.white, sprites.whiteFill);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                icon.enabled = false;
            }

            Text potIngLbl = CreateText(potMidCol.transform, "IngLbl", "MAIN INGREDIENTS (3)", 11, TextAnchor.MiddleCenter, new Color(0.68f, 0.82f, 0.94f), font);
            potIngLbl.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            potIngLbl.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            potIngLbl.rectTransform.anchoredPosition = new Vector2(0f, 232f);
            potIngLbl.rectTransform.sizeDelta = new Vector2(360f, 22f);

            Button[] potIngBtns = new Button[3];
            Image[] potIngIcons = new Image[3];
            Text[] potIngCounts = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                MakePotSlot($"PotIng_{i}", new Vector2(-104f + i * 104f, 176f), "Ing", out potIngBtns[i], out potIngIcons[i], out potIngCounts[i]);
            }

            Text potSpiceLbl = CreateText(potMidCol.transform, "SpiceLbl", "SPICES / BROTHS (2)  ·  FUEL (1)", 11, TextAnchor.MiddleCenter, new Color(0.96f, 0.78f, 0.36f), font);
            potSpiceLbl.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            potSpiceLbl.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            potSpiceLbl.rectTransform.anchoredPosition = new Vector2(0f, 114f);
            potSpiceLbl.rectTransform.sizeDelta = new Vector2(380f, 22f);

            Button[] potSpiceBtns = new Button[2];
            Image[] potSpiceIcons = new Image[2];
            Text[] potSpiceCounts = new Text[2];
            MakePotSlot("PotSpice_0", new Vector2(-120f, 58f), "Spice", out potSpiceBtns[0], out potSpiceIcons[0], out potSpiceCounts[0]);
            MakePotSlot("PotSpice_1", new Vector2(-16f, 58f), "Spice", out potSpiceBtns[1], out potSpiceIcons[1], out potSpiceCounts[1]);
            MakePotSlot("PotFuel", new Vector2(124f, 58f), "Fuel", out Button potFuelBtn, out Image potFuelIcon, out Text potFuelCount);

            Text potFuelTimer = CreateText(potMidCol.transform, "FuelTimer", "UNLIT — ADD FUEL", 11, TextAnchor.MiddleCenter, new Color(1f, 0.62f, 0.24f), font);
            potFuelTimer.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            potFuelTimer.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            potFuelTimer.rectTransform.anchoredPosition = new Vector2(124f, 6f);
            potFuelTimer.rectTransform.sizeDelta = new Vector2(140f, 22f);

            Image potPreviewBox = CreateGlassPanel(potMidCol.transform, "PotPreviewBox", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -66f), new Vector2(404f, 106f), glassSub, sprites);
            Image potPrevIcon = CreatePanel(potPreviewBox.transform, "PrevIcon", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(54f, 0f), new Vector2(76f, 76f), Color.white, sprites.whiteFill);
            potPrevIcon.preserveAspect = true;
            potPrevIcon.raycastTarget = false;
            potPrevIcon.enabled = false;
            Text potPrevTitle = CreateText(potPreviewBox.transform, "PrevTitle", "No Matching Recipe", 15, TextAnchor.UpperLeft, Color.white, font);
            potPrevTitle.fontStyle = FontStyle.Bold;
            potPrevTitle.rectTransform.offsetMin = new Vector2(104f, 54f);
            potPrevTitle.rectTransform.offsetMax = new Vector2(-12f, -12f);
            Text potPrevStats = CreateText(potPreviewBox.transform, "PrevStats", "", 11, TextAnchor.MiddleLeft, new Color(0.80f, 0.90f, 0.96f), font);
            potPrevStats.rectTransform.offsetMin = new Vector2(104f, 32f);
            potPrevStats.rectTransform.offsetMax = new Vector2(-12f, -42f);
            Text potPrevBuff = CreateText(potPreviewBox.transform, "PrevBuff", "", 12, TextAnchor.LowerLeft, new Color(0.98f, 0.80f, 0.28f), font);
            potPrevBuff.rectTransform.offsetMin = new Vector2(104f, 12f);
            potPrevBuff.rectTransform.offsetMax = new Vector2(-12f, -68f);

            Image potProgTrack = CreatePanel(potMidCol.transform, "PotProgressTrack", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -138f), new Vector2(404f, 14f), new Color(0.03f, 0.05f, 0.08f, 0.95f), sprites.whiteFill);
            Image potProgFill = CreateFillBar(potProgTrack.transform, new Color(0.98f, 0.62f, 0.16f, 1f), sprites);

            Button potCookBtn = CreateButton(potMidCol.transform, "PotCookBtn", new Vector2(-92f, -196f), new Vector2(198f, 52f), new Color(0.18f, 0.58f, 0.34f, 0.95f), font, "COOK DISH", 15, sprites, out Text potCookTxt);
            potCookTxt.fontStyle = FontStyle.Bold;
            Button potOutBtn = CreateButton(potMidCol.transform, "PotOutputBtn", new Vector2(114f, -196f), new Vector2(174f, 68f), glassSub, font, "Dish Output", 11, sprites, out Text potOutLbl);
            potOutLbl.alignment = TextAnchor.LowerCenter;
            potOutLbl.rectTransform.offsetMin = new Vector2(4f, 4f);
            potOutLbl.rectTransform.offsetMax = new Vector2(-4f, -38f);
            Image potOutIcon = CreatePanel(potOutBtn.transform, "Icon", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(44f, 44f), Color.white, sprites.whiteFill);
            potOutIcon.preserveAspect = true;
            potOutIcon.raycastTarget = false;
            potOutIcon.enabled = false;

            // Right: Scrollable Pot Recipes Quick-Load List
            Image potRecCol = CreateGlassPanel(potRoot.transform, "PotRecipesCol", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-22f, -24f), new Vector2(380f, 590f), glassDark, sprites);
            Text potRecHdr = CreateText(potRecCol.transform, "RecHdr", "POT RECIPES (Click to Quick-Load)", 12, TextAnchor.UpperCenter, new Color(0.45f, 0.92f, 0.78f), font);
            potRecHdr.rectTransform.offsetMax = new Vector2(0f, -12f);

            var potScrollGo = new GameObject("PotRecipeScroll");
            potScrollGo.transform.SetParent(potRecCol.transform, false);
            RectTransform potScrollRt = potScrollGo.AddComponent<RectTransform>();
            potScrollRt.anchorMin = Vector2.zero;
            potScrollRt.anchorMax = Vector2.one;
            potScrollRt.offsetMin = new Vector2(10f, 10f);
            potScrollRt.offsetMax = new Vector2(-10f, -38f);
            ScrollRect potScroll = potScrollGo.AddComponent<ScrollRect>();
            potScroll.horizontal = false;
            potScroll.vertical = true;
            var potVpGo = new GameObject("Viewport");
            potVpGo.transform.SetParent(potScrollGo.transform, false);
            RectTransform potVpRt = potVpGo.AddComponent<RectTransform>();
            potVpRt.anchorMin = Vector2.zero; potVpRt.anchorMax = Vector2.one; potVpRt.offsetMin = Vector2.zero; potVpRt.offsetMax = Vector2.zero;
            potVpGo.AddComponent<Image>().color = new Color(0, 0, 0, 0.01f);
            potVpGo.AddComponent<Mask>().showMaskGraphic = false;
            var potContentGo = new GameObject("Content");
            potContentGo.transform.SetParent(potVpGo.transform, false);
            RectTransform potContentRt = potContentGo.AddComponent<RectTransform>();
            potContentRt.anchorMin = new Vector2(0f, 1f); potContentRt.anchorMax = new Vector2(1f, 1f); potContentRt.pivot = new Vector2(0.5f, 1f);
            potContentRt.offsetMin = Vector2.zero; potContentRt.offsetMax = Vector2.zero;
            VerticalLayoutGroup potVlg = potContentGo.AddComponent<VerticalLayoutGroup>();
            potVlg.spacing = 4f;
            potVlg.childControlHeight = true;
            potVlg.childControlWidth = true;
            potVlg.childForceExpandHeight = false;
            potVlg.childForceExpandWidth = true;
            potContentGo.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            potScroll.viewport = potVpRt;
            potScroll.content = potContentRt;

            int maxPotRows = recipes != null ? recipes.Length : 120;
            Button[] potRecBtns = new Button[maxPotRows];
            Image[] potRecIcons = new Image[maxPotRows];
            Text[] potRecLabels = new Text[maxPotRows];
            for (int i = 0; i < maxPotRows; i++)
            {
                Image row = CreateSlotPanel(potContentGo.transform, $"PotRec_{i}", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 38f), glassSub, sprites);
                LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 38f;
                Button rb = row.gameObject.AddComponent<Button>();
                Image ri = CreatePanel(row.transform, "Icon", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(28f, 28f), Color.white, sprites.whiteFill);
                ri.preserveAspect = true;
                ri.raycastTarget = false;
                Text rl = CreateText(row.transform, "Label", "Recipe", 11, TextAnchor.MiddleLeft, Color.white, font);
                rl.rectTransform.offsetMin = new Vector2(42f, 0f);
                rl.rectTransform.offsetMax = new Vector2(-8f, 0f);
                potRecBtns[i] = rb;
                potRecIcons[i] = ri;
                potRecLabels[i] = rl;
            }

            CookingPotPanel potPanel = canvasGo.AddComponent<CookingPotPanel>();
            potPanel.Configure(
                cookingPotSnapEv, cookingPotActEv, invSnapEv,
                potRoot.gameObject, potCloseBtn, potCookBtn, potProgFill, potStatusTxt, potFuelTimer,
                potFuelBtn, potFuelIcon, potFuelCount,
                potIngBtns, potIngIcons, potIngCounts,
                potSpiceBtns, potSpiceIcons, potSpiceCounts,
                potOutBtn, potOutIcon, potOutLbl,
                potPrevIcon, potPrevTitle, potPrevStats, potPrevBuff,
                potBagBtns, potBagIcons, potBagCounts,
                potRecBtns, potRecIcons, potRecLabels);

            // 13C. Radial Quick-Wheel Menu (Hold V / MMB / Gamepad LB)
            var radialRootGo = new GameObject("RadialQuickWheelRoot");
            radialRootGo.transform.SetParent(canvasGo.transform, false);
            RectTransform radialRt = radialRootGo.AddComponent<RectTransform>();
            radialRt.anchorMin = Vector2.zero;
            radialRt.anchorMax = Vector2.one;
            radialRt.offsetMin = Vector2.zero;
            radialRt.offsetMax = Vector2.zero;
            CanvasGroup radialCg = radialRootGo.AddComponent<CanvasGroup>();
            Image radialDim = radialRootGo.AddComponent<Image>();
            radialDim.color = new Color(0.01f, 0.02f, 0.04f, 0.36f);

            Image ringHeaderPill = CreateGlassPanel(radialRootGo.transform, "RingHeaderPill", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 268f), new Vector2(400f, 36f), modalBg, sprites);
            Text ringTitleTxt = CreateText(ringHeaderPill.transform, "RingTitle", "QUICK WHEEL · HOTBAR (1-8)", 14, TextAnchor.MiddleCenter, new Color(1f, 0.78f, 0.32f), font);
            ringTitleTxt.fontStyle = FontStyle.Bold;

            float wheelRadius = radialConfig != null ? radialConfig.wheelRadius : 168f;
            var wedgeRoots = new RectTransform[8];
            var wedgeBgs = new Image[8];
            var wedgeIcons = new Image[8];
            var wedgeLabels = new Text[8];
            var wedgeBadges = new Text[8];
            var wedgeBtns = new Button[8];
            for (int w = 0; w < 8; w++)
            {
                float rad = (w * 45f) * Mathf.Deg2Rad;
                Vector2 pos = new Vector2(Mathf.Sin(rad) * wheelRadius, Mathf.Cos(rad) * wheelRadius);
                Image wBg = CreateGlassPanel(radialRootGo.transform, $"RadialWedge_{w}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(104f, 88f), glassDark, sprites);
                Button wBtn = wBg.gameObject.AddComponent<Button>();
                Image wIcon = CreatePanel(wBg.transform, "Icon", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(46f, 46f), Color.white, sprites.whiteFill);
                wIcon.preserveAspect = true;
                wIcon.raycastTarget = false;
                wIcon.enabled = false;
                Text wLbl = CreateText(wBg.transform, "Label", $"Slot {w + 1}", 10, TextAnchor.LowerCenter, Color.white, font);
                wLbl.rectTransform.offsetMin = new Vector2(4f, 6f);
                wLbl.rectTransform.offsetMax = new Vector2(-4f, -58f);
                Text wBadge = CreateText(wBg.transform, "Badge", $"{w + 1}", 10, TextAnchor.UpperRight, new Color(0.96f, 0.78f, 0.34f), font);
                wBadge.fontStyle = FontStyle.Bold;
                wBadge.rectTransform.offsetMin = new Vector2(60f, 62f);
                wBadge.rectTransform.offsetMax = new Vector2(-6f, -4f);

                wedgeRoots[w] = wBg.rectTransform;
                wedgeBgs[w] = wBg;
                wedgeIcons[w] = wIcon;
                wedgeLabels[w] = wLbl;
                wedgeBadges[w] = wBadge;
                wedgeBtns[w] = wBtn;
            }

            Image hubCard = CreateGlassPanel(radialRootGo.transform, "RadialHub", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(158f, 158f), modalBg, sprites);
            Image hubIcon = CreatePanel(hubCard.transform, "HubIcon", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 22f), new Vector2(56f, 56f), Color.white, sprites.whiteFill);
            hubIcon.preserveAspect = true;
            hubIcon.raycastTarget = false;
            hubIcon.enabled = false;
            Text hubTitle = CreateText(hubCard.transform, "HubTitle", "HOTBAR", 13, TextAnchor.MiddleCenter, Color.white, font);
            hubTitle.fontStyle = FontStyle.Bold;
            hubTitle.rectTransform.offsetMin = new Vector2(8f, 36f);
            hubTitle.rectTransform.offsetMax = new Vector2(-8f, -86f);
            Text hubSub = CreateText(hubCard.transform, "HubSub", "Aim & release V", 10, TextAnchor.LowerCenter, new Color(0.80f, 0.90f, 0.98f), font);
            hubSub.rectTransform.offsetMin = new Vector2(8f, 14f);
            hubSub.rectTransform.offsetMax = new Vector2(-8f, -110f);

            Button switchRingBtn = CreateButton(radialRootGo.transform, "SwitchRingBtn", new Vector2(0f, -268f), new Vector2(300f, 34f), glassSub, font, "RMB / Scroll: Build Ring 1/2", 12, sprites, out Text switchHintTxt);

            RadialQuickWheelPanel radialPanel = canvasGo.AddComponent<RadialQuickWheelPanel>();
            radialPanel.Configure(
                radialConfig, radialSnapEv, radialSelEv,
                radialRootGo, radialCg, ringTitleTxt, switchHintTxt,
                hubIcon, hubTitle, hubSub, switchRingBtn,
                wedgeRoots, wedgeBgs, wedgeIcons, wedgeLabels, wedgeBadges, wedgeBtns);
            radialRootGo.SetActive(false);

            // Consistent Warm Ember top trim on key modals
            CreatePanel(potRoot.transform, "EmberTopTrim", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(-24f, 3f), new Color(0.96f, 0.62f, 0.14f, 0.85f), sprites.whiteFill).raycastTarget = false;
            CreatePanel(buildRoot.transform, "EmberTopTrim", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -1f), new Vector2(-18f, 2f), new Color(0.96f, 0.62f, 0.14f, 0.80f), sprites.whiteFill).raycastTarget = false;
            CreatePanel(narRoot.transform, "EmberTopTrim", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(-24f, 3f), new Color(0.96f, 0.62f, 0.14f, 0.85f), sprites.whiteFill).raycastTarget = false;
            CreatePanel(mapRoot.transform, "EmberTopTrim", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), new Vector2(-24f, 3f), new Color(0.45f, 0.92f, 0.78f, 0.80f), sprites.whiteFill).raycastTarget = false;

            DiegeticWorldBadgeController wbCtrl = canvasGo.AddComponent<DiegeticWorldBadgeController>();
            wbCtrl.Configure(
                worldBadgeEv, wbPlate.transform, wbCg, wbAccent, wbFill, wbTrack.gameObject, wbTitle, wbSub,
                wbPlate.rectTransform, canvasGo.GetComponent<RectTransform>(), canvas,
                new[] { invPanelImg.gameObject, potRoot.gameObject, charRoot.gameObject, mapRoot.gameObject, narRoot.gameObject, modeRoot.gameObject, radialRootGo },
                cookRowGo, cookIcons, cookBars, cookLabels, wbFuelTrack.gameObject, wbFuelFill, wbFuelText);

            // 14. Clean Edit-Mode State: Hide all modal overlays until opened at runtime
            invPanelImg.gameObject.SetActive(false);
            potRoot.gameObject.SetActive(false);
            mapRoot.gameObject.SetActive(false);
            buildRoot.gameObject.SetActive(false);
            narRoot.gameObject.SetActive(false);
            promptCard.gameObject.SetActive(false);
            toastCard.gameObject.SetActive(false);
            discBanner.gameObject.SetActive(false);
            charRoot.gameObject.SetActive(false);
            modeRoot.gameObject.SetActive(false);
            dragGhostRoot.transform.SetAsLastSibling();
        }

        private static ItemPreviewStageController BuildPreviewStudio(string name, Vector3 worldPos, RenderTexture targetRt, Color bgColor, bool disableCamByDefault)
        {
            var studioGo = new GameObject(name);
            studioGo.transform.position = worldPos;
            var pivotGo = new GameObject("TurntablePivot");
            pivotGo.transform.SetParent(studioGo.transform, false);

            var camGo = new GameObject("PreviewCamera");
            camGo.transform.SetParent(studioGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.20f, -1.30f);
            camGo.transform.LookAt(pivotGo.transform.position);
            Camera previewCam = camGo.AddComponent<Camera>();
            previewCam.clearFlags = CameraClearFlags.SolidColor;
            previewCam.backgroundColor = bgColor;
            previewCam.fieldOfView = 34f;
            previewCam.nearClipPlane = 0.05f;
            previewCam.farClipPlane = 8f;
            previewCam.targetTexture = targetRt;
            previewCam.enabled = !disableCamByDefault;

            var keyLightGo = new GameObject("PreviewKeyLight");
            keyLightGo.transform.SetParent(studioGo.transform, false);
            keyLightGo.transform.localPosition = new Vector3(1.0f, 0.9f, -1.25f);
            Light keyLight = keyLightGo.AddComponent<Light>();
            keyLight.type = LightType.Point;
            keyLight.color = new Color(1.0f, 0.95f, 0.88f);
            keyLight.range = 7f;
            keyLight.intensity = 5.2f;

            var rimLightGo = new GameObject("PreviewRimLight");
            rimLightGo.transform.SetParent(studioGo.transform, false);
            rimLightGo.transform.localPosition = new Vector3(-1.1f, 0.5f, 0.9f);
            Light rimLight = rimLightGo.AddComponent<Light>();
            rimLight.type = LightType.Point;
            rimLight.color = new Color(0.55f, 0.78f, 1.0f);
            rimLight.range = 6f;
            rimLight.intensity = 2.4f;

            ItemPreviewStageController stage = studioGo.AddComponent<ItemPreviewStageController>();
            stage.Configure(pivotGo.transform, previewCam);
            return stage;
        }

        private static CharacterPreviewStageController BuildCharacterPreviewStudio(
            CharacterProfileSO profile,
            RenderTexture targetRt,
            Mesh[] bodyMeshes, Material[][] bodyMatsPerPreset,
            Mesh[] hairMeshes, Material[][] hairMatsPerStyle,
            Mesh[] facialHairMeshes, Material[][] facialHairMatsPerStyle,
            Mesh[] accessoryMeshes, Material[][] accessoryMatsPerStyle,
            GameObject masterCharFbx = null,
            RuntimeAnimatorController survivor3PCtrl = null,
            Cubemap studioCubemap = null,
            GameFeelConfigSO feelConfig = null,
            CookingPotSnapshotEventChannelSO cookingPotSnapEv = null,
            CookingPotActionEventChannelSO cookingPotActEv = null,
            RadialMenuConfigSO radialConfig = null,
            RadialWheelSnapshotEventChannelSO radialSnapEv = null,
            RadialWheelSelectionEventChannelSO radialSelEv = null)
        {
            var studioGo = new GameObject("CharacterPreviewStudio");
            studioGo.transform.position = new Vector3(400f, -300f, 0f);

            var pivotGo = new GameObject("CharacterTurntable");
            pivotGo.transform.SetParent(studioGo.transform, false);
            // Face the camera (+Z) at a clean 3/4 portrait angle so face/eyes/beard/outfit are directly visible
            pivotGo.transform.localRotation = Quaternion.Euler(0f, -14f, 0f);

            GameObject[] BuildGroup(string prefix, Mesh[] meshes, Material[][] matsPerMesh, bool firstActiveOnly)
            {
                int count = meshes != null ? meshes.Length : 0;
                var roots = new GameObject[count];
                for (int i = 0; i < count; i++)
                {
                    var go = new GameObject($"{prefix}_{i}");
                    go.transform.SetParent(pivotGo.transform, false);
                    if (meshes[i] != null)
                    {
                        go.AddComponent<MeshFilter>().sharedMesh = meshes[i];
                        Material[] mats = (matsPerMesh != null && i < matsPerMesh.Length) ? matsPerMesh[i] : null;
                        go.AddComponent<MeshRenderer>().sharedMaterials = mats;
                    }
                    go.SetActive(firstActiveOnly && i == 0);
                    roots[i] = go;
                }
                return roots;
            }

            GameObject[] bodyRoots;
            GameObject[] hairRoots;
            GameObject[] facialRoots;
            GameObject[] accRoots;
            GameObject[] outfitDetailRoots = null;
            HairSpringBone studioHairSpring = null;

            if (masterCharFbx != null)
            {
                var charGo = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(masterCharFbx, pivotGo.transform);
                charGo.name = "CharacterPreviewModel";
                charGo.transform.localPosition = Vector3.zero;
                charGo.transform.localRotation = Quaternion.identity;

                Animator previewAnim = charGo.GetComponent<Animator>();
                if (previewAnim == null) previewAnim = charGo.AddComponent<Animator>();
                if (survivor3PCtrl != null) previewAnim.runtimeAnimatorController = survivor3PCtrl;
                previewAnim.applyRootMotion = false;
                previewAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                previewAnim.updateMode = AnimatorUpdateMode.Normal;

                foreach (SkinnedMeshRenderer smr in charGo.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    smr.updateWhenOffscreen = true;
                }

                EmberIsleAssetImporter.CollectCharacterVariantGroups(
                    charGo.transform, out bodyRoots, out hairRoots, out facialRoots, out accRoots, out outfitDetailRoots);
                studioHairSpring = EmberIsleAssetImporter.WireHairSpringBone(charGo.transform, feelConfig, charGo.transform, isStudio: true);
            }
            else
            {
                bodyRoots = BuildGroup("Body", bodyMeshes, bodyMatsPerPreset, firstActiveOnly: true);
                hairRoots = BuildGroup("Hair", hairMeshes, hairMatsPerStyle, firstActiveOnly: true);
                facialRoots = BuildGroup("FacialHair", facialHairMeshes, facialHairMatsPerStyle, firstActiveOnly: false);
                accRoots = BuildGroup("Accessory", accessoryMeshes, accessoryMatsPerStyle, firstActiveOnly: false);
            }

            var camGo = new GameObject("CharacterPreviewCamera");
            camGo.transform.SetParent(studioGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.96f, 2.90f);
            camGo.transform.LookAt(studioGo.transform.position + new Vector3(0f, 0.90f, 0f));
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.045f, 0.068f, 0.105f, 1f);
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 10f;
            cam.targetTexture = targetRt;
            cam.enabled = false;

            // Warm campfire key light + soft front face fill + cool coastal rim light
            var keyGo = new GameObject("CharCampfireKey");
            keyGo.transform.SetParent(studioGo.transform, false);
            keyGo.transform.localPosition = new Vector3(-1.35f, 1.48f, 2.05f);
            Light key = keyGo.AddComponent<Light>();
            key.type = LightType.Point;
            key.color = new Color(1.0f, 0.78f, 0.56f);
            key.range = 8f;
            key.intensity = 6.5f;

            var fillGo = new GameObject("CharFrontFill");
            fillGo.transform.SetParent(studioGo.transform, false);
            fillGo.transform.localPosition = new Vector3(1.15f, 1.55f, 2.25f);
            Light fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = new Color(0.95f, 0.95f, 1.0f);
            fill.range = 8f;
            fill.intensity = 4.2f;

            var rimGo = new GameObject("CharCoastalRim");
            rimGo.transform.SetParent(studioGo.transform, false);
            rimGo.transform.localPosition = new Vector3(1.5f, 1.65f, -1.6f);
            Light rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Point;
            rim.color = new Color(0.45f, 0.75f, 1.0f);
            rim.range = 8f;
            rim.intensity = 3.8f;

            if (studioCubemap != null)
            {
                var probeGo = new GameObject("CharStudioReflectionProbe");
                probeGo.transform.SetParent(studioGo.transform, false);
                probeGo.transform.localPosition = new Vector3(0f, 1.0f, 0f);
                ReflectionProbe probe = probeGo.AddComponent<ReflectionProbe>();
                probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Custom;
                probe.customBakedTexture = studioCubemap;
                probe.boxProjection = false;
                probe.size = new Vector3(12f, 12f, 12f);
                probe.intensity = 0.90f;
                probe.importance = 10;
            }

            CharacterPreviewStageController ctrl = studioGo.AddComponent<CharacterPreviewStageController>();
            ctrl.Configure(profile, pivotGo.transform, cam, bodyRoots, hairRoots, facialRoots, accRoots, outfitDetailRoots, studioHairSpring);
            return ctrl;
        }

        private static Image CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color color, Sprite sprite)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = color;
            if (sprite != null) img.sprite = sprite;
            return img;
        }

        private static Image CreateGlassPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size, Color color, UiSpriteSet sprites)
        {
            Image img = CreatePanel(parent, name, anchorMin, anchorMax, anchoredPos, size, color, sprites.roundedCard);
            img.rectTransform.pivot = pivot;
            if (sprites.roundedCard != null) img.type = Image.Type.Sliced;

            Outline border = img.gameObject.AddComponent<Outline>();
            border.effectColor = new Color(0.58f, 0.78f, 0.96f, 0.22f);
            border.effectDistance = new Vector2(1f, -1f);

            Shadow drop = img.gameObject.AddComponent<Shadow>();
            drop.effectColor = new Color(0f, 0f, 0f, 0.52f);
            drop.effectDistance = new Vector2(0f, -3f);
            return img;
        }

        private static Image CreateSlotPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color color, UiSpriteSet sprites)
        {
            Sprite spr = sprites.slotFrame != null ? sprites.slotFrame : sprites.roundedCard;
            Image img = CreatePanel(parent, name, anchorMin, anchorMax, anchoredPos, size, color, spr);
            if (spr != null) img.type = Image.Type.Sliced;

            Outline border = img.gameObject.AddComponent<Outline>();
            border.effectColor = new Color(0.58f, 0.78f, 0.96f, 0.22f);
            border.effectDistance = new Vector2(1f, -1f);

            Shadow drop = img.gameObject.AddComponent<Shadow>();
            drop.effectColor = new Color(0f, 0f, 0f, 0.45f);
            drop.effectDistance = new Vector2(0f, -2f);
            return img;
        }

        private static Text CreateText(Transform parent, string name, string content, int size, TextAnchor align, Color color, Font font)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(4f, 2f);
            rt.offsetMax = new Vector2(-4f, -2f);
            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = size;
            txt.alignment = align;
            txt.color = color;
            txt.supportRichText = true;
            txt.raycastTarget = false;

            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.78f);
            sh.effectDistance = new Vector2(1f, -1f);
            return txt;
        }

        private static Button CreateButton(Transform parent, string name, Vector2 pos, Vector2 size, Color bgColor, Font font, string label, int fontSize, UiSpriteSet sprites, out Text txt)
        {
            Image img = CreateGlassPanel(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, bgColor, sprites);
            Button btn = img.gameObject.AddComponent<Button>();
            img.gameObject.AddComponent<UiMicroInteraction>();
            txt = CreateText(img.transform, "Text", label, fontSize, TextAnchor.MiddleCenter, Color.white, font);
            return btn;
        }

        private static void CreateBar(Transform parent, string label, Vector2 pos, Color fillColor, Sprite iconSprite, Font font, UiSpriteSet sprites, out Image fillImg, out Image ghostFillImg, out Text valueText)
        {
            Image badgeBg = CreateSlotPanel(parent, $"{label}IconBg", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-148f, pos.y), new Vector2(26f, 24f), new Color(fillColor.r * 0.28f, fillColor.g * 0.28f, fillColor.b * 0.28f, 0.94f), sprites);
            badgeBg.raycastTarget = false;
            if (iconSprite != null)
            {
                Image ic = CreatePanel(badgeBg.transform, "Icon", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(15f, 15f), Color.Lerp(Color.white, fillColor, 0.35f), iconSprite);
                ic.preserveAspect = true;
                ic.raycastTarget = false;
            }

            Sprite trackSpr = sprites.barTrack != null ? sprites.barTrack : sprites.roundedCard;
            Image bg = CreatePanel(parent, $"{label}BarBg", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(14f, pos.y), new Vector2(276f, 24f), new Color(0.025f, 0.038f, 0.06f, 0.94f), trackSpr);
            if (trackSpr != null) bg.type = Image.Type.Sliced;
            Outline ol = bg.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.58f, 0.78f, 0.96f, 0.20f);
            ol.effectDistance = new Vector2(1f, -1f);
            bg.raycastTarget = false;

            // Damage-Ghosting delayed catch-up bar rendered behind the crisp live Fill
            ghostFillImg = CreateFillBar(bg.transform, new Color(1.0f, 0.90f, 0.78f, 0.82f), sprites);
            ghostFillImg.gameObject.name = "GhostFill";
            ghostFillImg.rectTransform.offsetMin = new Vector2(2f, 2f);
            ghostFillImg.rectTransform.offsetMax = new Vector2(-2f, -2f);

            fillImg = CreateFillBar(bg.transform, fillColor, sprites);
            fillImg.rectTransform.offsetMin = new Vector2(2f, 2f);
            fillImg.rectTransform.offsetMax = new Vector2(-2f, -2f);

            if (sprites.barTicks != null)
            {
                Image ticks = CreatePanel(bg.transform, "Ticks", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0.22f), sprites.barTicks);
                ticks.raycastTarget = false;
            }

            Text nameTxt = CreateText(bg.transform, "Name", label, 11, TextAnchor.MiddleLeft, Color.white, font);
            nameTxt.rectTransform.offsetMin = new Vector2(9f, 0f);
            Outline nameOl = nameTxt.gameObject.AddComponent<Outline>();
            nameOl.effectColor = new Color(0f, 0f, 0f, 0.85f);
            nameOl.effectDistance = new Vector2(1f, -1f);

            valueText = CreateText(bg.transform, "Value", "100", 12, TextAnchor.MiddleRight, Color.white, font);
            valueText.rectTransform.offsetMax = new Vector2(-9f, 0f);
            Outline valOl = valueText.gameObject.AddComponent<Outline>();
            valOl.effectColor = new Color(0f, 0f, 0f, 0.85f);
            valOl.effectDistance = new Vector2(1f, -1f);
        }

        private static Image CreateFillBar(Transform parent, Color color, UiSpriteSet sprites)
        {
            Sprite fillSpr = sprites.barFill != null ? sprites.barFill : sprites.whiteFill;
            Image fill = CreatePanel(parent, "Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, color, fillSpr);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 1f;
            fill.raycastTarget = false;
            return fill;
        }
    }
}
