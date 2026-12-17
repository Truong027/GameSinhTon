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
            Mesh maleBodyMesh,
            Material[] maleBodyMats,
            Mesh femaleBodyMesh,
            Material[] femaleBodyMats,
            Mesh[] hairMeshes,
            Material[] hairMats,
            UiSpriteSet sprites)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // 1. Offscreen 3D Item Inspection & Toast Studios
            ItemPreviewStageController stage = BuildPreviewStudio("ItemPreviewStudio", new Vector3(0f, -200f, 0f), previewRt, new Color(0.04f, 0.06f, 0.10f, 1f), disableCamByDefault: true);
            ItemPreviewStageController toastStage = toastPreviewRt != null
                ? BuildPreviewStudio("ToastPreviewStudio", new Vector3(0f, -500f, 0f), toastPreviewRt, new Color(0.05f, 0.08f, 0.13f, 1f), disableCamByDefault: true)
                : null;

            CharacterPreviewStageController charStage = BuildCharacterPreviewStudio(
                charProfile, charPreviewRt, maleBodyMesh, maleBodyMats, femaleBodyMesh, femaleBodyMats, hairMeshes, hairMats);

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

            // Edge Vignette & Crosshair
            Image vignette = CreatePanel(canvasGo.transform, "EdgeVignette", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0), null);
            vignette.raycastTarget = false;
            Image crosshair = CreatePanel(canvasGo.transform, "Crosshair", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f), new Color(1f, 1f, 1f, 0.86f), sprites.circleRing);
            crosshair.raycastTarget = false;

            // Top-Center Compass Strip + Unified Time/Weather/Shelter Pill
            Image compassCard = CreateGlassPanel(canvasGo.transform, "CompassBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(680f, 32f), glassDark, sprites);
            CanvasGroup compassCg = compassCard.gameObject.AddComponent<CanvasGroup>();
            Text compassBearing = CreateText(compassCard.transform, "Bearing", "W · · NW · · [N] · · NE · · E", 15, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.48f), font);
            Text regionBadge = CreateText(compassCard.transform, "RegionName", "CASTAWAY COVE · [M] Map", 12, TextAnchor.MiddleLeft, new Color(0.45f, 0.92f, 0.78f), font);
            regionBadge.rectTransform.offsetMin = new Vector2(14f, 0f);
            Text nearestPoi = CreateText(compassCard.transform, "NearestPoi", "Whispering Pines 85m N", 12, TextAnchor.MiddleRight, new Color(0.74f, 0.84f, 0.94f), font);
            nearestPoi.rectTransform.offsetMax = new Vector2(-14f, 0f);

            Image timeCard = CreateGlassPanel(canvasGo.transform, "TimeAndStatusCard", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(640f, 32f), glassDark, sprites);
            CanvasGroup timeCg = timeCard.gameObject.AddComponent<CanvasGroup>();
            Text timeAndStatusText = CreateText(timeCard.transform, "TimeAndStatusText", "DAY 1 · 06:45 · DAY · CLEAR · 20°C · EXPOSED", 14, TextAnchor.MiddleCenter, Color.white, font);

            // Region Discovery Banner
            Image discBanner = CreateGlassPanel(canvasGo.transform, "DiscoveryBanner", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(620f, 82f), modalBg, sprites);
            CanvasGroup discCg = discBanner.gameObject.AddComponent<CanvasGroup>();
            Text discTitle = CreateText(discBanner.transform, "Title", "DISCOVERED: CASTAWAY COVE", 22, TextAnchor.UpperCenter, new Color(1f, 0.82f, 0.34f), font);
            discTitle.rectTransform.offsetMax = new Vector2(-12f, -10f);
            Text discSub = CreateText(discBanner.transform, "Sub", "Sunlit Southern Landing & Wooden Jetty", 14, TextAnchor.LowerCenter, new Color(0.82f, 0.92f, 0.96f), font);
            discSub.rectTransform.offsetMin = new Vector2(12f, 12f);

            // Bottom-Left Vitals Card (pivot 0,0 -> never clipped!) + 3 Radial360 Food Rings
            Image vitalsCard = CreateGlassPanel(canvasGo.transform, "VitalsPanel", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 24f), new Vector2(324f, 214f), glassDark, sprites);
            CanvasGroup vitalsCg = vitalsCard.gameObject.AddComponent<CanvasGroup>();
            CreateBar(vitalsCard.transform, "HP", new Vector2(0f, 76f), new Color(0.86f, 0.25f, 0.25f), font, sprites, out Image hpFill, out Text hpText);
            CreateBar(vitalsCard.transform, "STAM", new Vector2(0f, 44f), new Color(0.95f, 0.70f, 0.18f), font, sprites, out Image stamFill, out Text stamText);
            CreateBar(vitalsCard.transform, "THIRST", new Vector2(0f, 12f), new Color(0.22f, 0.68f, 0.95f), font, sprites, out Image thirstFill, out Text thirstText);
            CreateBar(vitalsCard.transform, "WARMTH", new Vector2(0f, -20f), new Color(0.96f, 0.45f, 0.16f), font, sprites, out Image warmthFill, out Text warmthText);

            Text[] foodTexts = new Text[3];
            Image[] foodRings = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                float x = -96f + i * 96f;
                Image slotBg = CreateGlassPanel(vitalsCard.transform, $"FoodSlot_{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, -68f), new Vector2(86f, 56f), glassSub, sprites);
                Image track = CreatePanel(slotBg.transform, "RingTrack", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 46f), new Color(0.10f, 0.14f, 0.20f, 0.9f), sprites.circleRing);
                track.raycastTarget = false;
                Image ring = CreatePanel(slotBg.transform, "RingFill", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 46f), new Color(0.16f, 0.22f, 0.30f, 0.85f), sprites.circleRing);
                ring.type = Image.Type.Filled;
                ring.fillMethod = Image.FillMethod.Radial360;
                ring.fillOrigin = (int)Image.Origin360.Top;
                ring.fillClockwise = true;
                ring.fillAmount = 0f;
                ring.raycastTarget = false;
                Text ft = CreateText(slotBg.transform, "FoodName", "Empty", 11, TextAnchor.MiddleCenter, new Color(0.42f, 0.50f, 0.60f), font);
                foodRings[i] = ring;
                foodTexts[i] = ft;
            }

            // Bottom-Center 8-Slot Hotbar & Held Item Pill (pivot 0.5, 0)
            Image heldBadgeBg = CreateGlassPanel(canvasGo.transform, "HeldItemBadge", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 100f), new Vector2(480f, 24f), glassDark, sprites);
            Text heldItemBadgeText = CreateText(heldBadgeBg.transform, "Text", "UNARMED · [1-8] Select · [Tab] Craft · [B] Build", 11, TextAnchor.MiddleCenter, new Color(0.82f, 0.90f, 0.96f), font);

            Image hotbarRoot = CreateGlassPanel(canvasGo.transform, "Hotbar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(720f, 76f), glassDark, sprites);
            Image[] hotbarFrames = new Image[8];
            Text[] hotbarLabels = new Text[8];
            Image[] hotbarDurBars = new Image[8];
            for (int i = 0; i < 8; i++)
            {
                float x = -301f + i * 86f;
                Image frame = CreateGlassPanel(hotbarRoot.transform, $"Slot_{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(78f, 64f), glassSub, sprites);
                Text lbl = CreateText(frame.transform, "Label", $"{i + 1}\n—", 11, TextAnchor.MiddleCenter, Color.white, font);
                Image dur = CreatePanel(frame.transform, "Durability", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(66f, 4f), new Color(0.20f, 0.83f, 0.60f), sprites.whiteFill);
                dur.type = Image.Type.Filled;
                dur.fillMethod = Image.FillMethod.Horizontal;
                dur.enabled = false;
                hotbarFrames[i] = frame;
                hotbarLabels[i] = lbl;
                hotbarDurBars[i] = dur;
            }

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
                hotbarFrames, hotbarLabels, hotbarDurBars, heldItemBadgeText);

            // 4. Redesigned 3-Column Crafting + Spacious Inventory Panel (Tab)
            Image invPanelImg = CreateGlassPanel(canvasGo.transform, "InventoryCraftingPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1280f, 720f), modalBg, sprites);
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

            // Left Column: Filter Tabs + ScrollRect of Recipes
            Image leftCol = CreateGlassPanel(craftRootGo.transform, "Left_RecipesCol", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(360f, 616f), glassDark, sprites);
            string[] filterNames = { "All", "Tools", "Food", "Build/Relic" };
            Button[] filterBtns = new Button[4];
            for (int f = 0; f < 4; f++)
            {
                float fx = -126f + f * 84f;
                filterBtns[f] = CreateButton(leftCol.transform, $"Filter_{f}", new Vector2(fx, 282f), new Vector2(80f, 32f), glassSub, font, filterNames[f], 11, sprites, out _);
            }

            var scrollGo = new GameObject("RecipeScroll");
            scrollGo.transform.SetParent(leftCol.transform, false);
            RectTransform scrollRt = scrollGo.AddComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(10f, 12f);
            scrollRt.offsetMax = new Vector2(-10f, -54f);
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

                Image sw = CreatePanel(rowBg.transform, "Swatch", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(16f, 24f), Color.white, sprites.roundedCard);
                Text rName = CreateText(rowBg.transform, "Name", "Recipe", 13, TextAnchor.MiddleLeft, Color.white, font);
                rName.rectTransform.offsetMin = new Vector2(34f, 2f);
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
                Image iSw = CreatePanel(iRow.transform, "Swatch", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(14f, 22f), Color.white, sprites.roundedCard);
                Text iNm = CreateText(iRow.transform, "Name", "Wood Log", 14, TextAnchor.MiddleLeft, Color.white, font);
                iNm.rectTransform.offsetMin = new Vector2(36f, 0f);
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
            Button[] invBtns = new Button[24];
            Text[] invTxts = new Text[24];
            for (int i = 0; i < 24; i++)
            {
                int col = i % 6;
                int row = i / 6;
                float ix = -305f + col * 122f;
                float iy = 180f - row * 122f;
                invBtns[i] = CreateButton(invGridCard.transform, $"InvSlot_{i}", new Vector2(ix, iy), new Vector2(112f, 110f), glassSub, font, $"{i + 1}\n—", 12, sprites, out invTxts[i]);
            }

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
                invBtns, invTxts, invDetTitle, invDetDesc, invUseBtn, invDropBtn);

            // 5. Build Mode Bar (B) — Positioned completely clear of VitalsPanel + Rich [Have/Need]
            Image buildRoot = CreateGlassPanel(canvasGo.transform, "BuildModeBar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 130f), new Vector2(1160f, 114f), glassDark, sprites);
            Button[] pieceBtns = new Button[13];
            Text[] pieceTxts = new Text[13];
            for (int i = 0; i < 13; i++)
            {
                float bx = -516f + i * 86f;
                pieceBtns[i] = CreateButton(buildRoot.transform, $"BuildPiece_{i}", new Vector2(bx, 18f), new Vector2(82f, 52f), glassSub, font, "Piece", 10, sprites, out pieceTxts[i]);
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
                "WASD Move/Swim | Shift Sprint | Space Jump/Swim Up | LMB Chop/Attack/Fish/Build | E Interact/Cook/Water/Blueprint\nF Quick-Eat | Q Drop 3D Item | 1-8 Hotbar | Tab Crafting & Inventory | B Build | R Rotate | M Map | F5/F9 Save/Load | Esc Menu",
                12,
                TextAnchor.MiddleCenter,
                new Color(0.84f, 0.88f, 0.94f),
                font);
            controlsHelp.rectTransform.offsetMin = new Vector2(24f, 95f);
            controlsHelp.rectTransform.offsetMax = new Vector2(-24f, -380f);

            Button resumeBtn = CreateButton(modeRoot.transform, "ResumeBtn", new Vector2(0f, -225f), new Vector2(280f, 52f), new Color(0.86f, 0.50f, 0.12f, 0.96f), font, "START / CREATE SURVIVOR", 16, sprites, out _);
            Button saveBtn = CreateButton(modeRoot.transform, "SaveBtn", new Vector2(-300f, -225f), new Vector2(210f, 46f), glassSub, font, "SAVE GAME (F5)", 14, sprites, out _);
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

            // 9. Character Creation & Customization Panel (Once per run + dedicated test trigger)
            Image charRoot = CreateGlassPanel(canvasGo.transform, "CharacterCreationPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1180f, 680f), modalBg, sprites);
            Text charTitle = CreateText(charRoot.transform, "Title", "CREATE YOUR SURVIVOR", 26, TextAnchor.UpperLeft, new Color(0.96f, 0.68f, 0.24f), font);
            charTitle.rectTransform.offsetMin = new Vector2(28f, 615f);
            charTitle.rectTransform.offsetMax = new Vector2(-280f, -18f);

            Text charModeSub = CreateText(charRoot.transform, "ModeSub", "MODE: SURVIVAL", 15, TextAnchor.UpperRight, new Color(0.45f, 0.92f, 0.78f), font);
            charModeSub.rectTransform.offsetMin = new Vector2(700f, 615f);
            charModeSub.rectTransform.offsetMax = new Vector2(-28f, -24f);

            Image charLeft = CreateGlassPanel(charRoot.transform, "CharPreviewCard", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, -22f), new Vector2(460f, 570f), glassDark, sprites);
            var charRawGo = new GameObject("CharPreviewRaw");
            charRawGo.transform.SetParent(charLeft.transform, false);
            RectTransform charRawRt = charRawGo.AddComponent<RectTransform>();
            charRawRt.anchoredPosition = new Vector2(0f, 34f);
            charRawRt.sizeDelta = new Vector2(360f, 460f);
            charRawGo.AddComponent<RawImage>().texture = charPreviewRt;
            charRawGo.AddComponent<CharacterTurntableDrag>().Configure(charStage);

            Button rotLeftBtn = CreateButton(charLeft.transform, "RotateLeft", new Vector2(-115f, -238f), new Vector2(150f, 36f), glassSub, font, "◀  XOAY", 13, sprites, out _);
            Button rotRightBtn = CreateButton(charLeft.transform, "RotateRight", new Vector2( 115f, -238f), new Vector2(150f, 36f), glassSub, font, "XOAY  ▶", 13, sprites, out _);

            Image charRight = CreateGlassPanel(charRoot.transform, "CharControlsCard", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-26f, -22f), new Vector2(640f, 570f), glassDark, sprites);

            // Name InputField
            Text nameLbl = CreateText(charRight.transform, "NameLbl", "TÊN NHÂN VẬT", 12, TextAnchor.UpperLeft, new Color(0.64f, 0.74f, 0.84f), font);
            nameLbl.rectTransform.offsetMin = new Vector2(24f, 520f);
            nameLbl.rectTransform.offsetMax = new Vector2(-24f, -18f);
            Image inputBg = CreateGlassPanel(charRight.transform, "NameInputBg", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(592f, 40f), glassSub, sprites);
            InputField nameInput = inputBg.gameObject.AddComponent<InputField>();
            Text nameTxt = CreateText(inputBg.transform, "Text", "Castaway", 16, TextAnchor.MiddleLeft, Color.white, font);
            nameTxt.rectTransform.offsetMin = new Vector2(14f, 0f);
            nameInput.textComponent = nameTxt;
            nameInput.characterLimit = 20;

            // Body Preset (2)
            Text bodyLbl = CreateText(charRight.transform, "BodyLbl", "VÓC DÁNG / KHUÔN MẶT", 12, TextAnchor.UpperLeft, new Color(0.64f, 0.74f, 0.84f), font);
            bodyLbl.rectTransform.offsetMin = new Vector2(24f, 444f);
            bodyLbl.rectTransform.offsetMax = new Vector2(-24f, -98f);
            Button[] bodyBtns = new Button[2];
            bodyBtns[0] = CreateButton(charRight.transform, "Body_0", new Vector2(-148f, 140f), new Vector2(288f, 40f), glassSub, font, "Nam · Rắn rỏi", 14, sprites, out _);
            bodyBtns[1] = CreateButton(charRight.transform, "Body_1", new Vector2( 148f, 140f), new Vector2(288f, 40f), glassSub, font, "Nữ · Linh hoạt", 14, sprites, out _);

            // Hair Style (4)
            Text hairLbl = CreateText(charRight.transform, "HairLbl", "KIỂU TÓC (4)", 12, TextAnchor.UpperLeft, new Color(0.64f, 0.74f, 0.84f), font);
            hairLbl.rectTransform.offsetMin = new Vector2(24f, 366f);
            hairLbl.rectTransform.offsetMax = new Vector2(-24f, -176f);
            string[] hairTitles = { "Ngắn", "Búi sau", "Xoăn rối", "Cạo gọn" };
            Button[] hairBtns = new Button[4];
            for (int h = 0; h < 4; h++)
            {
                hairBtns[h] = CreateButton(charRight.transform, $"Hair_{h}", new Vector2(-222f + h * 148f, 62f), new Vector2(140f, 38f), glassSub, font, hairTitles[h], 13, sprites, out _);
            }

            // Skin Tone Swatches (5)
            Text skinLbl = CreateText(charRight.transform, "SkinLbl", "MÀU DA (ĐỒNG BỘ TAY GÓC NHÌN 1)", 12, TextAnchor.UpperLeft, new Color(0.64f, 0.74f, 0.84f), font);
            skinLbl.rectTransform.offsetMin = new Vector2(24f, 288f);
            skinLbl.rectTransform.offsetMax = new Vector2(-24f, -254f);
            Button[] skinBtns = new Button[5];
            for (int s = 0; s < 5; s++)
            {
                Color swCol = charProfile != null ? charProfile.GetSkinColor(s) : Color.white;
                skinBtns[s] = CreateButton(charRight.transform, $"Skin_{s}", new Vector2(-232f + s * 116f, -16f), new Vector2(104f, 40f), swCol, font, "", 12, sprites, out _);
            }

            // Outfit (3)
            Text outfitLbl = CreateText(charRight.transform, "OutfitLbl", "TRANG PHỤC SINH TỒN", 12, TextAnchor.UpperLeft, new Color(0.64f, 0.74f, 0.84f), font);
            outfitLbl.rectTransform.offsetMin = new Vector2(24f, 210f);
            outfitLbl.rectTransform.offsetMax = new Vector2(-24f, -332f);
            string[] outfitTitles = { "Castaway Linen", "Pine Ranger", "Caldera Coat" };
            Button[] outfitBtns = new Button[3];
            for (int o = 0; o < 3; o++)
            {
                outfitBtns[o] = CreateButton(charRight.transform, $"Outfit_{o}", new Vector2(-196f + o * 196f, -94f), new Vector2(188f, 42f), glassSub, font, outfitTitles[o], 13, sprites, out _);
            }

            Text onceNote = CreateText(charRight.transform, "OnceNote", "* Tạo 1 lần duy nhất cho lượt chơi này (mở lại qua vật phẩm ở bản mở rộng sau).", 12, TextAnchor.MiddleCenter, new Color(0.58f, 0.68f, 0.78f), font);
            onceNote.rectTransform.anchoredPosition = new Vector2(0f, -158f);
            onceNote.rectTransform.sizeDelta = new Vector2(580f, 34f);

            Button confirmCharBtn = CreateButton(charRight.transform, "ConfirmSurvivorBtn", new Vector2(0f, -222f), new Vector2(592f, 54f), new Color(0.86f, 0.50f, 0.12f, 0.98f), font, "BẮT ĐẦU SINH TỒN  ▶", 18, sprites, out _);

            CharacterCreationPanel charPanel = canvasGo.AddComponent<CharacterCreationPanel>();
            charPanel.Configure(
                creatorStateEv, charProfileEv, confirmCharEv, charProfile,
                charRoot.gameObject, charModeSub, nameInput,
                bodyBtns, hairBtns, skinBtns, outfitBtns,
                rotLeftBtn, rotRightBtn, confirmCharBtn, charStage);

            // 10. Contextual Glassmorphic HUD Controller
            ContextualHudController ctxHud = canvasGo.AddComponent<ContextualHudController>();
            ctxHud.Configure(vitalsEv, timeEv, promptEv, new[] { vitalsCg, timeCg, compassCg });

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

            // 13. Diegetic World-Space 3D Badge Canvas
            var wbCanvasGo = new GameObject("EmberIsle_WorldBadge_Canvas");
            Canvas wbCanvas = wbCanvasGo.AddComponent<Canvas>();
            wbCanvas.renderMode = RenderMode.WorldSpace;
            wbCanvasGo.transform.localScale = Vector3.one * 0.0045f;
            RectTransform wbRt = wbCanvasGo.GetComponent<RectTransform>();
            wbRt.sizeDelta = new Vector2(460f, 130f);
            CanvasGroup wbCg = wbCanvasGo.AddComponent<CanvasGroup>();

            Image wbPlate = CreateGlassPanel(wbCanvasGo.transform, "BadgePlate", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, modalBg, sprites);
            Image wbAccent = CreatePanel(wbPlate.transform, "Accent", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(4f, 0f), new Vector2(8f, 0f), new Color(1f, 0.65f, 0.24f, 1f), sprites.whiteFill);
            Text wbTitle = CreateText(wbPlate.transform, "Title", "Station", 24, TextAnchor.UpperLeft, Color.white, font);
            wbTitle.rectTransform.offsetMin = new Vector2(22f, 52f);
            wbTitle.rectTransform.offsetMax = new Vector2(-16f, -12f);
            Text wbSub = CreateText(wbPlate.transform, "Subtitle", "Status", 18, TextAnchor.MiddleLeft, new Color(0.80f, 0.90f, 0.96f), font);
            wbSub.rectTransform.offsetMin = new Vector2(22f, 26f);
            wbSub.rectTransform.offsetMax = new Vector2(-16f, -48f);
            Image wbTrack = CreatePanel(wbPlate.transform, "ProgressTrack", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(4f, 14f), new Vector2(-36f, 12f), new Color(0.03f, 0.05f, 0.08f, 0.95f), sprites.whiteFill);
            Image wbFill = CreateFillBar(wbTrack.transform, new Color(1f, 0.65f, 0.24f, 1f), sprites);

            DiegeticWorldBadgeController wbCtrl = wbCanvasGo.AddComponent<DiegeticWorldBadgeController>();
            wbCtrl.Configure(worldBadgeEv, wbCanvasGo.transform, wbCg, wbAccent, wbFill, wbTrack.gameObject, wbTitle, wbSub);

            // 14. Clean Edit-Mode State: Hide all modal overlays until opened at runtime
            invPanelImg.gameObject.SetActive(false);
            mapRoot.gameObject.SetActive(false);
            buildRoot.gameObject.SetActive(false);
            narRoot.gameObject.SetActive(false);
            promptCard.gameObject.SetActive(false);
            toastCard.gameObject.SetActive(false);
            discBanner.gameObject.SetActive(false);
            charRoot.gameObject.SetActive(false);
            modeRoot.gameObject.SetActive(false);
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
            keyLight.range = 6f;
            keyLight.intensity = 4.2f;

            var rimLightGo = new GameObject("PreviewRimLight");
            rimLightGo.transform.SetParent(studioGo.transform, false);
            rimLightGo.transform.localPosition = new Vector3(-1.1f, 0.5f, 0.9f);
            Light rimLight = rimLightGo.AddComponent<Light>();
            rimLight.type = LightType.Point;
            rimLight.color = new Color(0.55f, 0.78f, 1.0f);
            rimLight.range = 5f;
            rimLight.intensity = 1.8f;

            ItemPreviewStageController stage = studioGo.AddComponent<ItemPreviewStageController>();
            stage.Configure(pivotGo.transform, previewCam);
            return stage;
        }

        private static CharacterPreviewStageController BuildCharacterPreviewStudio(
            CharacterProfileSO profile,
            RenderTexture targetRt,
            Mesh maleMesh, Material[] maleMats,
            Mesh femaleMesh, Material[] femaleMats,
            Mesh[] hairMeshes, Material[] hairMats)
        {
            var studioGo = new GameObject("CharacterPreviewStudio");
            studioGo.transform.position = new Vector3(400f, -300f, 0f);

            var pivotGo = new GameObject("CharacterTurntable");
            pivotGo.transform.SetParent(studioGo.transform, false);
            pivotGo.transform.localRotation = Quaternion.Euler(0f, 162f, 0f);

            var maleGo = new GameObject("Body_Male");
            maleGo.transform.SetParent(pivotGo.transform, false);
            if (maleMesh != null)
            {
                maleGo.AddComponent<MeshFilter>().sharedMesh = maleMesh;
                maleGo.AddComponent<MeshRenderer>().sharedMaterials = maleMats;
            }

            var femaleGo = new GameObject("Body_Female");
            femaleGo.transform.SetParent(pivotGo.transform, false);
            if (femaleMesh != null)
            {
                femaleGo.AddComponent<MeshFilter>().sharedMesh = femaleMesh;
                femaleGo.AddComponent<MeshRenderer>().sharedMaterials = femaleMats;
            }
            femaleGo.SetActive(false);

            int hairCount = hairMeshes != null ? hairMeshes.Length : 0;
            var hairRoots = new GameObject[hairCount];
            for (int i = 0; i < hairCount; i++)
            {
                var hGo = new GameObject($"Hair_{i}");
                hGo.transform.SetParent(pivotGo.transform, false);
                if (hairMeshes[i] != null)
                {
                    hGo.AddComponent<MeshFilter>().sharedMesh = hairMeshes[i];
                    hGo.AddComponent<MeshRenderer>().sharedMaterials = hairMats;
                }
                hGo.SetActive(i == 0);
                hairRoots[i] = hGo;
            }

            var camGo = new GameObject("CharacterPreviewCamera");
            camGo.transform.SetParent(studioGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.02f, 2.55f);
            camGo.transform.LookAt(studioGo.transform.position + new Vector3(0f, 0.94f, 0f));
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.045f, 0.068f, 0.105f, 1f);
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 10f;
            cam.targetTexture = targetRt;
            cam.enabled = false;

            // Warm campfire key light + cool coastal rim light (local Point Lights only)
            var keyGo = new GameObject("CharCampfireKey");
            keyGo.transform.SetParent(studioGo.transform, false);
            keyGo.transform.localPosition = new Vector3(-1.35f, 1.45f, 1.95f);
            Light key = keyGo.AddComponent<Light>();
            key.type = LightType.Point;
            key.color = new Color(1.0f, 0.72f, 0.45f);
            key.range = 8f;
            key.intensity = 6.2f;

            var rimGo = new GameObject("CharCoastalRim");
            rimGo.transform.SetParent(studioGo.transform, false);
            rimGo.transform.localPosition = new Vector3(1.5f, 1.65f, -1.6f);
            Light rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Point;
            rim.color = new Color(0.45f, 0.75f, 1.0f);
            rim.range = 8f;
            rim.intensity = 3.6f;

            CharacterPreviewStageController ctrl = studioGo.AddComponent<CharacterPreviewStageController>();
            ctrl.Configure(profile, pivotGo.transform, cam, maleGo, femaleGo, hairRoots);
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
            border.effectColor = new Color(0.55f, 0.74f, 0.92f, 0.18f);
            border.effectDistance = new Vector2(1f, -1f);

            Shadow drop = img.gameObject.AddComponent<Shadow>();
            drop.effectColor = new Color(0f, 0f, 0f, 0.45f);
            drop.effectDistance = new Vector2(0f, -3f);

            Image topRim = CreatePanel(img.transform, "TopRim", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -1f), new Vector2(-8f, 1.5f), new Color(0.85f, 0.94f, 1.0f, 0.24f), sprites.whiteFill);
            topRim.raycastTarget = false;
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

        private static void CreateBar(Transform parent, string label, Vector2 pos, Color fillColor, Font font, UiSpriteSet sprites, out Image fillImg, out Text valueText)
        {
            Image bg = CreateGlassPanel(parent, $"{label}BarBg", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(292f, 24f), new Color(0.025f, 0.038f, 0.06f, 0.94f), sprites);
            fillImg = CreateFillBar(bg.transform, fillColor, sprites);
            Text nameTxt = CreateText(bg.transform, "Name", label, 12, TextAnchor.MiddleLeft, Color.white, font);
            nameTxt.rectTransform.offsetMin = new Vector2(8f, 0f);
            valueText = CreateText(bg.transform, "Value", "100", 12, TextAnchor.MiddleRight, Color.white, font);
            valueText.rectTransform.offsetMax = new Vector2(-8f, 0f);
        }

        private static Image CreateFillBar(Transform parent, Color color, UiSpriteSet sprites)
        {
            Image fill = CreatePanel(parent, "Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, color, sprites.whiteFill);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 1f;
            fill.raycastTarget = false;
            return fill;
        }
    }
}
