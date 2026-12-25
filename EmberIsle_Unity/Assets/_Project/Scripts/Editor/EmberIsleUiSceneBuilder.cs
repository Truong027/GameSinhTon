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
            RadialWheelSelectionEventChannelSO radialSelEv = null,
            StorageChestSnapshotEventChannelSO chestSnapEv = null,
            StorageChestActionEventChannelSO chestActEv = null,
            GraphicsSettingsSnapshotEventChannelSO gfxSnapEv = null,
            GraphicsSettingsActionEventChannelSO gfxActEv = null)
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
            Image compassCard = CreateGlassPanel(canvasGo.transform, "CompassBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(860f, 36f), glassDark, sprites);
            CanvasGroup compassCg = compassCard.gameObject.AddComponent<CanvasGroup>();
            Image compassPtr = CreatePanel(compassCard.transform, "Pointer", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -3f), new Vector2(12f, 8f), new Color(1f, 0.78f, 0.28f, 0.95f), sprites.compassPointer);
            compassPtr.raycastTarget = false;
            Image compassIcon = CreatePanel(compassCard.transform, "RegionIcon", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(16f, 16f), new Color(0.45f, 0.92f, 0.78f), sprites.iconCompass);
            compassIcon.preserveAspect = true;
            compassIcon.raycastTarget = false;

            Text compassBearing = CreateText(compassCard.transform, "Bearing", "W · · NW · · [N] · · NE · · E", 15, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.48f), font);
            Text regionBadge = CreateText(compassCard.transform, "RegionName", "CASTAWAY COVE · [M]", 11, TextAnchor.MiddleLeft, new Color(0.45f, 0.92f, 0.78f), font);
            regionBadge.rectTransform.offsetMin = new Vector2(34f, 0f);
            regionBadge.rectTransform.offsetMax = new Vector2(-565f, 0f);
            Text nearestPoi = CreateText(compassCard.transform, "NearestPoi", "Whispering Pines 85m N", 11, TextAnchor.MiddleRight, new Color(0.74f, 0.84f, 0.94f), font);
            nearestPoi.rectTransform.offsetMin = new Vector2(565f, 0f);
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

            // 7. AAA Cinematic Survival Title Screen & Pause Left-Rail Overlay
            // Create a dedicated GameplayHudGroup container for clean Title Screen HUD hiding
            var hudGroupGo = new GameObject("GameplayHudGroup");
            hudGroupGo.transform.SetParent(canvasGo.transform, false);
            RectTransform hudGroupRt = hudGroupGo.AddComponent<RectTransform>();
            hudGroupRt.anchorMin = Vector2.zero;
            hudGroupRt.anchorMax = Vector2.one;
            hudGroupRt.offsetMin = Vector2.zero;
            hudGroupRt.offsetMax = Vector2.zero;
            string[] hudChildren = { "Crosshair", "CompassBar", "TimeAndStatusCard", "VitalsPanel", "HeldItemBadge", "Hotbar", "ControlsLegend" };
            for (int hc = 0; hc < hudChildren.Length; hc++)
            {
                Transform found = canvasGo.transform.Find(hudChildren[hc]);
                if (found != null) found.SetParent(hudGroupGo.transform, worldPositionStays: true);
            }

            // Full-screen transparent root hosting the asymmetric left smoked-glass sidebar
            var modeRootGo = new GameObject("GameModeMenuPanel");
            modeRootGo.transform.SetParent(canvasGo.transform, false);
            RectTransform modeRootRt = modeRootGo.AddComponent<RectTransform>();
            modeRootRt.anchorMin = Vector2.zero;
            modeRootRt.anchorMax = Vector2.one;
            modeRootRt.offsetMin = Vector2.zero;
            modeRootRt.offsetMax = Vector2.zero;

            // Subtle dark vignette edge on the right so foreground campfire/ocean breathes brightly
            Image lobbyRightTint = CreatePanel(modeRootGo.transform, "LobbyEdgeTint", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.05f, 0.14f), sprites.whiteFill);
            lobbyRightTint.raycastTarget = false;

            // Asymmetric Left Smoked-Glass Rail (490px wide, full height — right ~74% completely open!)
            Image leftRail = CreatePanel(modeRootGo.transform, "TitleLeftRail", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero, new Color(0.03f, 0.045f, 0.07f, 0.88f), sprites.whiteFill);
            leftRail.rectTransform.pivot = new Vector2(0f, 0.5f);
            leftRail.rectTransform.sizeDelta = new Vector2(490f, 0f);
            leftRail.rectTransform.anchoredPosition = Vector2.zero;

            // Thin glowing Warm Ember border line separating rail from live 3D island vista
            Image railGlowEdge = CreatePanel(leftRail.transform, "EmberAccentEdge", new Vector2(1f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(2f, 0f), new Color(0.96f, 0.58f, 0.18f, 0.85f), sprites.whiteFill);
            railGlowEdge.raycastTarget = false;

            // Hero Title Block
            Text title = CreateText(leftRail.transform, "GameTitle", "EMBERISLE", 46, TextAnchor.UpperLeft, new Color(0.98f, 0.72f, 0.28f), font);
            title.fontStyle = FontStyle.Bold;
            title.rectTransform.offsetMin = new Vector2(36f, 0f);
            title.rectTransform.offsetMax = new Vector2(-24f, -44f);
            Outline titleOl = title.gameObject.AddComponent<Outline>();
            titleOl.effectColor = new Color(0.0f, 0.0f, 0.0f, 0.85f);
            titleOl.effectDistance = new Vector2(2f, -2f);

            Image titleRule = CreatePanel(leftRail.transform, "TitleAccentRule", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(146f, -108f), new Vector2(220f, 3f), new Color(0.96f, 0.54f, 0.14f, 0.95f), sprites.whiteFill);
            titleRule.raycastTarget = false;

            Text subtitle = CreateText(leftRail.transform, "GameSubtitle", "8KM PROCEDURAL SURVIVAL  ·  9 BIOMES", 13, TextAnchor.UpperLeft, new Color(0.84f, 0.90f, 0.96f), font);
            subtitle.rectTransform.offsetMin = new Vector2(38f, 0f);
            subtitle.rectTransform.offsetMax = new Vector2(-24f, -120f);

            Text hardwareBadge = CreateText(leftRail.transform, "HardwareBadge", "v33a  ·  AUTO: MEDIUM  ·  8KM × 8KM (-128..+392)", 11, TextAnchor.UpperLeft, new Color(0.45f, 0.92f, 0.78f), font);
            hardwareBadge.rectTransform.offsetMin = new Vector2(38f, 0f);
            hardwareBadge.rectTransform.offsetMax = new Vector2(-24f, -142f);

            Text activeModeText = CreateText(leftRail.transform, "ActiveMode", "ACTIVE: SURVIVAL", 12, TextAnchor.UpperLeft, new Color(0.96f, 0.82f, 0.42f), font);
            activeModeText.fontStyle = FontStyle.Bold;
            activeModeText.rectTransform.offsetMin = new Vector2(38f, 0f);
            activeModeText.rectTransform.offsetMax = new Vector2(-24f, -172f);

            // Vertical Stack of 3 Survival Mode Cards
            Button[] modeBtns = new Button[3];
            Text[] modeTxts = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                float my = 152f - i * 82f;
                modeBtns[i] = CreateButton(leftRail.transform, $"ModeBtn_{i}", new Vector2(0f, my), new Vector2(418f, 70f), glassSub, font, "Mode", 13, sprites, out modeTxts[i]);
                modeTxts[i].color = new Color(0.92f, 0.96f, 0.99f, 1f);
                modeTxts[i].alignment = TextAnchor.MiddleLeft;
                modeTxts[i].rectTransform.offsetMin = new Vector2(16f, 6f);
                modeTxts[i].rectTransform.offsetMax = new Vector2(-14f, -6f);
            }

            // World Seed Bar
            Image seedBar = CreateGlassPanel(leftRail.transform, "WorldSeedBar", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -104f), new Vector2(418f, 44f), glassSub, sprites);
            Text seedLbl = CreateText(seedBar.transform, "SeedLabel", "SEED", 12, TextAnchor.MiddleLeft, new Color(0.96f, 0.80f, 0.42f), font);
            seedLbl.rectTransform.offsetMin = new Vector2(14f, 0f);
            seedLbl.rectTransform.offsetMax = new Vector2(-340f, 0f);

            var seedInputBgGo = new GameObject("SeedInput");
            seedInputBgGo.transform.SetParent(seedBar.transform, false);
            RectTransform seedInputRt = seedInputBgGo.AddComponent<RectTransform>();
            seedInputRt.anchoredPosition = new Vector2(-58f, 0f);
            seedInputRt.sizeDelta = new Vector2(148f, 30f);
            Image seedInputBg = seedInputBgGo.AddComponent<Image>();
            seedInputBg.color = new Color(0.025f, 0.04f, 0.07f, 0.96f);
            InputField seedInput = seedInputBgGo.AddComponent<InputField>();
            Text seedText = CreateText(seedInputBgGo.transform, "Text", string.Empty, 13, TextAnchor.MiddleCenter, Color.white, font);
            seedText.supportRichText = false;
            Text seedPlaceholder = CreateText(seedInputBgGo.transform, "Placeholder", "Blank = Random...", 11, TextAnchor.MiddleCenter, new Color(0.55f, 0.62f, 0.72f), font);
            seedInput.textComponent = seedText;
            seedInput.placeholder = seedPlaceholder;
            seedInput.text = string.Empty;
            seedInput.characterLimit = 18;

            Button randomSeedBtn = CreateButton(seedBar.transform, "RandomSeedBtn", new Vector2(72f, 0f), new Vector2(92f, 28f), new Color(0.20f, 0.50f, 0.62f, 0.96f), font, "RANDOM", 11, sprites, out _);
            Text seedHint = CreateText(seedBar.transform, "SeedHint", "Blank = Random Seed", 10, TextAnchor.MiddleRight, new Color(0.68f, 0.88f, 0.82f), font);
            seedHint.rectTransform.offsetMin = new Vector2(315f, 0f);
            seedHint.rectTransform.offsetMax = new Vector2(-10f, 0f);

            // Lobby Graphics Settings button (opens full Wave 3 GraphicsSettingsPanel!)
            Button gfxPresetBtn = CreateButton(leftRail.transform, "GraphicsPresetBtn", new Vector2(0f, -158f), new Vector2(418f, 40f), new Color(0.09f, 0.14f, 0.21f, 0.96f), font, "GRAPHICS SETTINGS  ·  MEDIUM (4/10)", 12, sprites, out Text gfxPresetLbl);

            // Prominent Primary CTA & Save/Load Row
            Button resumeBtn = CreateButton(leftRail.transform, "ResumeBtn", new Vector2(0f, -222f), new Vector2(418f, 54f), new Color(0.90f, 0.50f, 0.12f, 0.98f), font, "START NEW SURVIVAL", 17, sprites, out Text resumeLbl);
            resumeLbl.fontStyle = FontStyle.Bold;
            Button saveBtn = CreateButton(leftRail.transform, "SaveBtn", new Vector2(-107f, -284f), new Vector2(204f, 42f), glassSub, font, "SAVE GAME (F6)", 13, sprites, out _);
            Button loadBtn = CreateButton(leftRail.transform, "LoadBtn", new Vector2( 107f, -284f), new Vector2(204f, 42f), glassSub, font, "LOAD GAME (F9)", 13, sprites, out _);

            // Subtle Bottom-Right Translucent Controls Pill (keeps right 75% scenic vista wide open!)
            Image footerPill = CreateGlassPanel(modeRootGo.transform, "LobbyControlsFooter", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 22f), new Vector2(740f, 34f), new Color(0.03f, 0.05f, 0.08f, 0.72f), sprites);
            Text controlsHelp = CreateText(
                footerPill.transform,
                "ControlsGuide",
                "WASD Move/Swim  ·  Shift Sprint  ·  LMB Action/Dig  ·  E Interact  ·  F5 1P/3P  ·  Tab Craft  ·  B Build  ·  M Map (Z Atlas)  ·  Esc Menu",
                11,
                TextAnchor.MiddleCenter,
                new Color(0.84f, 0.89f, 0.94f),
                font);
            controlsHelp.rectTransform.offsetMin = new Vector2(12f, 0f);
            controlsHelp.rectTransform.offsetMax = new Vector2(-12f, 0f);

            GameModeMenuPanel modePanel = canvasGo.AddComponent<GameModeMenuPanel>();
            modePanel.Configure(
                modeRootGo, modeBtns, modeTxts, resumeBtn, activeModeText, saveBtn, loadBtn,
                seedInput, randomSeedBtn, seedHint, gfxPresetBtn, gfxPresetLbl, hardwareBadge, hudGroupGo);

            // 8. Interactive Island / 8km Atlas Cartography Map Overlay (M)
            Image mapRoot = CreateGlassPanel(canvasGo.transform, "IslandMapPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 720f), modalBg, sprites);
            Text mapTitle = CreateText(mapRoot.transform, "MapTitle", "EMBERISLE — LOCAL TOPOGRAPHIC MAP", 21, TextAnchor.UpperCenter, new Color(0.96f, 0.72f, 0.28f), font);
            mapTitle.rectTransform.offsetMax = new Vector2(-140f, -18f);

            Button mapZoomBtn = CreateButton(mapRoot.transform, "MapZoomToggleBtn", new Vector2(335f, 326f), new Vector2(150f, 34f), new Color(0.18f, 0.44f, 0.56f, 0.96f), font, "8KM ATLAS [Z]", 12, sprites, out Text mapZoomLbl);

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
                mapRoot.gameObject, mapRawImg, playerArrow.rectTransform, mapStats, pinRts, pinTexts,
                mapZoomBtn, mapZoomLbl, mapTitle);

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

            // 13B-2. Interactive Storage Chest Modal (Obsidian Slate & Warm Ember — 4 / 8 / 12 / 16 dynamic slots)
            Image chestRoot = CreateGlassPanel(canvasGo.transform, "StorageChestPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080f, 560f), modalBg, sprites);
            Text chestTitle = CreateText(chestRoot.transform, "ChestTitle", "WOODEN STORAGE CHEST", 20, TextAnchor.MiddleLeft, new Color(1.0f, 0.78f, 0.36f), font);
            chestTitle.fontStyle = FontStyle.Bold;
            chestTitle.rectTransform.offsetMin = new Vector2(28f, 496f);
            chestTitle.rectTransform.offsetMax = new Vector2(-260f, -16f);

            Text chestCapTxt = CreateText(chestRoot.transform, "ChestCapacity", "0 / 16 SLOTS", 13, TextAnchor.MiddleRight, new Color(0.76f, 0.86f, 0.94f), font);
            chestCapTxt.rectTransform.offsetMin = new Vector2(720f, 496f);
            chestCapTxt.rectTransform.offsetMax = new Vector2(-84f, -16f);

            Button chestCloseBtn = CreateButton(chestRoot.transform, "ChestCloseBtn", new Vector2(502f, 246f), new Vector2(44f, 36f), new Color(0.45f, 0.16f, 0.14f, 0.96f), font, "X", 15, sprites, out _);

            Image chestLeftCol = CreateGlassPanel(chestRoot.transform, "ChestLeftCol", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-258f, -10f), new Vector2(500f, 430f), glassDark, sprites);
            Text chestSecLbl = CreateText(chestLeftCol.transform, "SecLbl", "CHEST CONTENTS  (Click slot to withdraw)", 12, TextAnchor.MiddleLeft, new Color(0.92f, 0.74f, 0.42f), font);
            chestSecLbl.rectTransform.offsetMin = new Vector2(16f, 390f);
            chestSecLbl.rectTransform.offsetMax = new Vector2(-16f, -8f);

            var chestBtns = new Button[16];
            var chestIcons = new Image[16];
            var chestCounts = new Text[16];
            for (int i = 0; i < 16; i++)
            {
                int col = i % 4;
                int row = i / 4;
                Vector2 pos = new Vector2(-141f + col * 94f, 128f - row * 82f);
                Image sl = CreateSlotPanel(chestLeftCol.transform, $"ChestSlot_{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(82f, 72f), glassSub, sprites);
                chestBtns[i] = sl.gameObject.AddComponent<Button>();
                chestIcons[i] = CreatePanel(sl.transform, "Icon", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(48f, 48f), Color.white, sprites.whiteFill);
                chestIcons[i].preserveAspect = true;
                chestIcons[i].raycastTarget = false;
                chestIcons[i].enabled = false;
                chestCounts[i] = CreateText(sl.transform, "Count", string.Empty, 12, TextAnchor.LowerRight, Color.white, font);
                chestCounts[i].rectTransform.offsetMin = new Vector2(4f, 3f);
                chestCounts[i].rectTransform.offsetMax = new Vector2(-6f, -4f);
            }

            Button chestQuickStackBtn = CreateButton(chestLeftCol.transform, "QuickStackBtn", new Vector2(-106f, -182f), new Vector2(190f, 38f), new Color(0.18f, 0.44f, 0.58f, 0.96f), font, "QUICK STACK", 13, sprites, out _);
            Button chestTakeAllBtn = CreateButton(chestLeftCol.transform, "TakeAllBtn", new Vector2(106f, -182f), new Vector2(190f, 38f), new Color(0.84f, 0.48f, 0.14f, 0.96f), font, "TAKE ALL", 13, sprites, out _);

            Image chestRightCol = CreateGlassPanel(chestRoot.transform, "ChestRightCol", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(262f, -10f), new Vector2(500f, 430f), glassDark, sprites);
            Text bagSecLbl = CreateText(chestRightCol.transform, "BagLbl", "BACKPACK  (Click item to deposit)", 12, TextAnchor.MiddleLeft, new Color(0.72f, 0.88f, 0.96f), font);
            bagSecLbl.rectTransform.offsetMin = new Vector2(16f, 390f);
            bagSecLbl.rectTransform.offsetMax = new Vector2(-16f, -8f);

            var chestBagBtns = new Button[24];
            var chestBagIcons = new Image[24];
            var chestBagCounts = new Text[24];
            for (int i = 0; i < 24; i++)
            {
                int col = i % 6;
                int row = i / 6;
                Vector2 pos = new Vector2(-187.5f + col * 75f, 128f - row * 78f);
                Image sl = CreateSlotPanel(chestRightCol.transform, $"BagSlot_{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(68f, 68f), glassSub, sprites);
                chestBagBtns[i] = sl.gameObject.AddComponent<Button>();
                chestBagIcons[i] = CreatePanel(sl.transform, "Icon", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(44f, 44f), Color.white, sprites.whiteFill);
                chestBagIcons[i].preserveAspect = true;
                chestBagIcons[i].raycastTarget = false;
                chestBagIcons[i].enabled = false;
                chestBagCounts[i] = CreateText(sl.transform, "Count", string.Empty, 11, TextAnchor.LowerRight, Color.white, font);
                chestBagCounts[i].rectTransform.offsetMin = new Vector2(3f, 2f);
                chestBagCounts[i].rectTransform.offsetMax = new Vector2(-5f, -3f);
            }

            Text chestStatusTxt = CreateText(chestRoot.transform, "ChestStatus", "Click items to store or withdraw.", 12, TextAnchor.MiddleCenter, new Color(0.84f, 0.89f, 0.94f), font);
            chestStatusTxt.rectTransform.offsetMin = new Vector2(28f, 10f);
            chestStatusTxt.rectTransform.offsetMax = new Vector2(-28f, -520f);

            StorageChestPanel chestPanel = canvasGo.AddComponent<StorageChestPanel>();
            chestPanel.Configure(
                chestSnapEv, chestActEv, invSnapEv,
                chestRoot.gameObject, chestTitle, chestStatusTxt, chestCapTxt,
                chestCloseBtn, chestQuickStackBtn, chestTakeAllBtn,
                chestBtns, chestIcons, chestCounts,
                chestBagBtns, chestBagIcons, chestBagCounts);
            chestRoot.gameObject.SetActive(false);

            // 13B-3. Live Graphics & Audio Settings Panel (Obsidian Slate & Warm Ember — opens over Lobby or Pause Menu)
            Image gfxRoot = CreateGlassPanel(canvasGo.transform, "GraphicsSettingsPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 760f), modalBg, sprites);
            Text gfxTitle = CreateText(gfxRoot.transform, "GfxTitle", "GRAPHICS & AUDIO SETTINGS", 22, TextAnchor.MiddleLeft, new Color(1.0f, 0.78f, 0.36f), font);
            gfxTitle.fontStyle = FontStyle.Bold;
            gfxTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            gfxTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            gfxTitle.rectTransform.offsetMin = new Vector2(28f, -52f);
            gfxTitle.rectTransform.offsetMax = new Vector2(-90f, -12f);

            Button gfxCloseBtn = CreateButton(gfxRoot.transform, "GfxCloseBtn", new Vector2(440f, 344f), new Vector2(44f, 34f), new Color(0.45f, 0.16f, 0.14f, 0.96f), font, "X", 15, sprites, out _);

            Image gfxHwBar = CreateGlassPanel(gfxRoot.transform, "HardwareBadgeBar", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 290f), new Vector2(904f, 32f), glassDark, sprites);
            Text gfxHwTxt = CreateText(gfxHwBar.transform, "HardwareBadge", "GPU Auto-Detection Ready", 12, TextAnchor.MiddleCenter, new Color(0.72f, 0.88f, 0.96f), font);

            // Quality Preset Buttons Row (Low / Medium / High / Ultra)
            string[] presetNames = { "LOW", "MEDIUM", "HIGH", "ULTRA" };
            var presetBtns = new Button[4];
            var presetBgs = new Image[4];
            for (int p = 0; p < 4; p++)
            {
                float px = -339f + p * 226f;
                presetBtns[p] = CreateButton(gfxRoot.transform, $"Preset_{presetNames[p]}", new Vector2(px, 240f), new Vector2(214f, 38f), new Color(0.11f, 0.16f, 0.24f, 0.96f), font, presetNames[p], 13, sprites, out Text pLbl);
                pLbl.fontStyle = FontStyle.Bold;
                presetBgs[p] = presetBtns[p].GetComponent<Image>();
            }

            Image gfxBody = CreateGlassPanel(gfxRoot.transform, "GfxControlsCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 28f), new Vector2(904f, 356f), glassDark, sprites);

            // Left Column: 4 Continuous Sliders
            Slider rdSlider = CreateGfxSliderRow(gfxBody.transform, "RenderDistance", -224f, 122f, "RENDER DISTANCE", 3, 7, 4, font, sprites, out Text rdVal);
            Slider rsSlider = CreateGfxSliderRow(gfxBody.transform, "RenderScale", -224f, 40f, "RENDER SCALE", 50, 100, 90, font, sprites, out Text rsVal);
            Slider sdSlider = CreateGfxSliderRow(gfxBody.transform, "ShadowDistance", -224f, -42f, "SHADOW DISTANCE", 35, 140, 65, font, sprites, out Text sdVal);
            Slider fdSlider = CreateGfxSliderRow(gfxBody.transform, "FoliageDensity", -224f, -124f, "FOLIAGE DENSITY", 25, 100, 75, font, sprites, out Text fdVal);

            // Right Column: 5 Cycle/Toggle Buttons
            Button msaaBtn = CreateGfxToggleRow(gfxBody.transform, "MSAA", 224f, 134f, "ANTI-ALIASING (MSAA)", font, sprites, out Text msaaVal);
            Button sqBtn = CreateGfxToggleRow(gfxBody.transform, "ShadowQuality", 224f, 68f, "SHADOW QUALITY", font, sprites, out Text sqVal);
            Button pfxBtn = CreateGfxToggleRow(gfxBody.transform, "PostFX", 224f, 2f, "POST-PROCESSING (ACES)", font, sprites, out Text pfxVal);
            Button vsBtn = CreateGfxToggleRow(gfxBody.transform, "VSync", 224f, -64f, "V-SYNC", font, sprites, out Text vsVal);
            Button fpsBtn = CreateGfxToggleRow(gfxBody.transform, "TargetFPS", 224f, -130f, "TARGET FPS", font, sprites, out Text fpsVal);

            // v35b Audio Mix Card: 5 Bus Volume Sliders (Master / Music / SFX / Ambience / UI)
            Image audioCard = CreateGlassPanel(gfxRoot.transform, "AudioMixCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -218f), new Vector2(904f, 112f), glassDark, sprites);
            Text audioHdr = CreateText(audioCard.transform, "AudioHeader", "AUDIO MIXER  ·  44.1 kHz STEREO  ·  DYNAMIC CAVE ACOUSTICS", 11, TextAnchor.MiddleLeft, new Color(1.0f, 0.78f, 0.36f), font);
            audioHdr.fontStyle = FontStyle.Bold;
            audioHdr.rectTransform.anchorMin = new Vector2(0f, 1f);
            audioHdr.rectTransform.anchorMax = new Vector2(1f, 1f);
            audioHdr.rectTransform.offsetMin = new Vector2(20f, -26f);
            audioHdr.rectTransform.offsetMax = new Vector2(-20f, -4f);

            Slider masterVolS = CreateCompactSliderCol(audioCard.transform, "MasterVol", -348f, -14f, "MASTER", 100, font, sprites, out Text masterVolTxt);
            Slider musicVolS = CreateCompactSliderCol(audioCard.transform, "MusicVol", -174f, -14f, "MUSIC", 65, font, sprites, out Text musicVolTxt);
            Slider sfxVolS = CreateCompactSliderCol(audioCard.transform, "SfxVol", 0f, -14f, "SFX", 90, font, sprites, out Text sfxVolTxt);
            Slider ambVolS = CreateCompactSliderCol(audioCard.transform, "AmbienceVol", 174f, -14f, "AMBIENCE", 80, font, sprites, out Text ambVolTxt);
            Slider uiVolS = CreateCompactSliderCol(audioCard.transform, "UiVol", 348f, -14f, "UI", 85, font, sprites, out Text uiVolTxt);

            // Footer: Reset Auto, Status & Apply
            Text gfxStatusTxt = CreateText(gfxRoot.transform, "GfxStatus", "Adjust graphics or audio mix and click APPLY", 12, TextAnchor.MiddleCenter, new Color(0.78f, 0.88f, 0.84f), font);
            gfxStatusTxt.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            gfxStatusTxt.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            gfxStatusTxt.rectTransform.anchoredPosition = new Vector2(0f, 82f);
            gfxStatusTxt.rectTransform.sizeDelta = new Vector2(860f, 24f);

            Button gfxResetBtn = CreateButton(gfxRoot.transform, "GfxResetAutoBtn", new Vector2(-224f, -338f), new Vector2(290f, 42f), new Color(0.16f, 0.34f, 0.46f, 0.96f), font, "RESET (AUTO-DETECT)", 13, sprites, out _);
            Button gfxApplyBtn = CreateButton(gfxRoot.transform, "GfxApplyBtn", new Vector2(224f, -338f), new Vector2(290f, 42f), new Color(0.88f, 0.48f, 0.14f, 0.98f), font, "APPLY & SAVE", 14, sprites, out Text applyLbl);
            applyLbl.fontStyle = FontStyle.Bold;

            GraphicsSettingsPanel gfxPanel = canvasGo.AddComponent<GraphicsSettingsPanel>();
            gfxPanel.Configure(
                gfxSnapEv, gfxActEv,
                gfxRoot.gameObject, gfxHwTxt, gfxStatusTxt,
                presetBtns, presetBgs,
                rdSlider, rdVal,
                rsSlider, rsVal,
                sdSlider, sdVal,
                fdSlider, fdVal,
                msaaBtn, msaaVal,
                sqBtn, sqVal,
                pfxBtn, pfxVal,
                vsBtn, vsVal,
                fpsBtn, fpsVal,
                gfxResetBtn, gfxApplyBtn, gfxCloseBtn,
                masterVolS, masterVolTxt,
                musicVolS, musicVolTxt,
                sfxVolS, sfxVolTxt,
                ambVolS, ambVolTxt,
                uiVolS, uiVolTxt);
            gfxRoot.gameObject.SetActive(false);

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
                new[] { invPanelImg.gameObject, potRoot.gameObject, charRoot.gameObject, mapRoot.gameObject, narRoot.gameObject, modeRootGo, radialRootGo },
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
            modeRootGo.SetActive(false);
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
            RadialWheelSelectionEventChannelSO radialSelEv = null,
            StorageChestSnapshotEventChannelSO chestSnapEv = null,
            StorageChestActionEventChannelSO chestActEv = null,
            GraphicsSettingsSnapshotEventChannelSO gfxSnapEv = null,
            GraphicsSettingsActionEventChannelSO gfxActEv = null)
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

        private static Slider CreateCompactSliderCol(
            Transform parent, string name, float x, float y, string label,
            int defaultPct, Font font, UiSpriteSet sprites, out Text valueText)
        {
            var colGo = new GameObject($"AudioCol_{name}");
            colGo.transform.SetParent(parent, false);
            RectTransform colRt = colGo.AddComponent<RectTransform>();
            colRt.anchoredPosition = new Vector2(x, y);
            colRt.sizeDelta = new Vector2(156f, 58f);

            Text lbl = CreateText(colGo.transform, "Label", label, 11, TextAnchor.MiddleLeft, new Color(0.90f, 0.93f, 0.97f), font);
            lbl.fontStyle = FontStyle.Bold;
            lbl.rectTransform.anchorMin = new Vector2(0f, 0.56f);
            lbl.rectTransform.anchorMax = new Vector2(0.62f, 1f);
            lbl.rectTransform.offsetMin = Vector2.zero;
            lbl.rectTransform.offsetMax = Vector2.zero;

            valueText = CreateText(colGo.transform, "Value", $"{defaultPct}%", 11, TextAnchor.MiddleRight, new Color(1.0f, 0.78f, 0.36f), font);
            valueText.fontStyle = FontStyle.Bold;
            valueText.rectTransform.anchorMin = new Vector2(0.55f, 0.56f);
            valueText.rectTransform.anchorMax = new Vector2(1f, 1f);
            valueText.rectTransform.offsetMin = Vector2.zero;
            valueText.rectTransform.offsetMax = Vector2.zero;

            var sliderGo = new GameObject($"Slider_{name}");
            sliderGo.transform.SetParent(colGo.transform, false);
            RectTransform sRt = sliderGo.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0.10f);
            sRt.anchorMax = new Vector2(1f, 0.48f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;

            CreatePanel(sliderGo.transform, "Background", new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), Vector2.zero, Vector2.zero, new Color(0.03f, 0.05f, 0.09f, 0.96f), sprites.barTrack ?? sprites.whiteFill);
            var fillAreaGo = new GameObject("Fill Area");
            fillAreaGo.transform.SetParent(sliderGo.transform, false);
            RectTransform faRt = fillAreaGo.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.25f);
            faRt.anchorMax = new Vector2(1f, 0.75f);
            faRt.offsetMin = new Vector2(3f, 0f);
            faRt.offsetMax = new Vector2(-3f, 0f);

            Image fill = CreatePanel(fillAreaGo.transform, "Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.32f, 0.76f, 0.92f, 0.98f), sprites.barFill ?? sprites.whiteFill);
            var handleAreaGo = new GameObject("Handle Slide Area");
            handleAreaGo.transform.SetParent(sliderGo.transform, false);
            RectTransform haRt = handleAreaGo.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(6f, 0f);
            haRt.offsetMax = new Vector2(-6f, 0f);

            Image handle = CreatePanel(handleAreaGo.transform, "Handle", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(14f, 18f), new Color(1.0f, 0.84f, 0.44f, 1f), sprites.whiteFill);
            Slider slider = sliderGo.AddComponent<Slider>();
            slider.minValue = 0;
            slider.maxValue = 100;
            slider.wholeNumbers = true;
            slider.value = defaultPct;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            return slider;
        }

        private static Slider CreateGfxSliderRow(
            Transform parent, string name, float x, float y, string label,
            int minVal, int maxVal, int defaultVal, Font font, UiSpriteSet sprites, out Text valueText)
        {
            var rowGo = new GameObject($"Row_{name}");
            rowGo.transform.SetParent(parent, false);
            RectTransform rowRt = rowGo.AddComponent<RectTransform>();
            rowRt.anchoredPosition = new Vector2(x, y);
            rowRt.sizeDelta = new Vector2(390f, 64f);

            Text lbl = CreateText(rowGo.transform, "Label", label, 12, TextAnchor.MiddleLeft, new Color(0.90f, 0.93f, 0.97f), font);
            lbl.rectTransform.anchorMin = new Vector2(0f, 0.55f);
            lbl.rectTransform.anchorMax = new Vector2(0.55f, 1f);
            lbl.rectTransform.offsetMin = Vector2.zero;
            lbl.rectTransform.offsetMax = Vector2.zero;

            valueText = CreateText(rowGo.transform, "Value", defaultVal.ToString(), 12, TextAnchor.MiddleRight, new Color(1.0f, 0.78f, 0.36f), font);
            valueText.fontStyle = FontStyle.Bold;
            valueText.rectTransform.anchorMin = new Vector2(0.45f, 0.55f);
            valueText.rectTransform.anchorMax = new Vector2(1f, 1f);
            valueText.rectTransform.offsetMin = Vector2.zero;
            valueText.rectTransform.offsetMax = Vector2.zero;

            var sliderGo = new GameObject($"Slider_{name}");
            sliderGo.transform.SetParent(rowGo.transform, false);
            RectTransform sRt = sliderGo.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0.1f);
            sRt.anchorMax = new Vector2(1f, 0.45f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;

            Image bg = CreatePanel(sliderGo.transform, "Background", new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), Vector2.zero, Vector2.zero, new Color(0.03f, 0.05f, 0.09f, 0.96f), sprites.barTrack ?? sprites.whiteFill);

            var fillAreaGo = new GameObject("Fill Area");
            fillAreaGo.transform.SetParent(sliderGo.transform, false);
            RectTransform faRt = fillAreaGo.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.25f);
            faRt.anchorMax = new Vector2(1f, 0.75f);
            faRt.offsetMin = new Vector2(4f, 0f);
            faRt.offsetMax = new Vector2(-4f, 0f);

            Image fill = CreatePanel(fillAreaGo.transform, "Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.90f, 0.52f, 0.16f, 0.98f), sprites.barFill ?? sprites.whiteFill);

            var handleAreaGo = new GameObject("Handle Slide Area");
            handleAreaGo.transform.SetParent(sliderGo.transform, false);
            RectTransform haRt = handleAreaGo.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(8f, 0f);
            haRt.offsetMax = new Vector2(-8f, 0f);

            Image handle = CreatePanel(handleAreaGo.transform, "Handle", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(18f, 22f), new Color(1.0f, 0.92f, 0.76f, 1f), sprites.roundedCard ?? sprites.whiteFill);

            Slider slider = sliderGo.AddComponent<Slider>();
            slider.minValue = minVal;
            slider.maxValue = maxVal;
            slider.wholeNumbers = true;
            slider.value = defaultVal;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            _ = bg;
            return slider;
        }

        private static Button CreateGfxToggleRow(
            Transform parent, string name, float x, float y, string label,
            Font font, UiSpriteSet sprites, out Text valueText)
        {
            var rowGo = new GameObject($"Row_{name}");
            rowGo.transform.SetParent(parent, false);
            RectTransform rowRt = rowGo.AddComponent<RectTransform>();
            rowRt.anchoredPosition = new Vector2(x, y);
            rowRt.sizeDelta = new Vector2(390f, 48f);

            Image bg = CreateSlotPanel(rowGo.transform, "Bg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.06f, 0.09f, 0.14f, 0.94f), sprites);
            bg.raycastTarget = false;

            Text lbl = CreateText(rowGo.transform, "Label", label, 12, TextAnchor.MiddleLeft, new Color(0.88f, 0.92f, 0.96f), font);
            lbl.rectTransform.offsetMin = new Vector2(14f, 0f);
            lbl.rectTransform.offsetMax = new Vector2(-148f, 0f);

            Button btn = CreateButton(rowGo.transform, $"Btn_{name}", new Vector2(118f, 0f), new Vector2(132f, 34f), new Color(0.16f, 0.34f, 0.48f, 0.96f), font, "VALUE", 12, sprites, out valueText);
            valueText.fontStyle = FontStyle.Bold;
            return btn;
        }
    }
}
