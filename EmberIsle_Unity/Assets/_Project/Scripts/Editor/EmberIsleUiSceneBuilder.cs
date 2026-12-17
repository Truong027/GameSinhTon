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
    public static class EmberIsleUiSceneBuilder
    {
        public static void BuildGameCanvasAndPreviewStudio(
            VitalsEventChannelSO vitalsEv,
            TimeEventChannelSO timeEv,
            InteractionPromptEventChannelSO promptEv,
            StringEventChannelSO toastEv,
            NarrativeEventChannelSO narrativeEv,
            CraftingRecipeSO[] recipes,
            RenderTexture previewRt)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // 1. Offscreen 3D Item Inspection Studio
            var studioGo = new GameObject("ItemPreviewStudio");
            studioGo.transform.position = new Vector3(0f, -200f, 0f);
            var pivotGo = new GameObject("TurntablePivot");
            pivotGo.transform.SetParent(studioGo.transform, false);

            var camGo = new GameObject("PreviewCamera");
            camGo.transform.SetParent(studioGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.22f, -1.35f);
            camGo.transform.LookAt(pivotGo.transform.position);
            Camera previewCam = camGo.AddComponent<Camera>();
            previewCam.clearFlags = CameraClearFlags.SolidColor;
            previewCam.backgroundColor = new Color(0.05f, 0.07f, 0.11f, 1f);
            previewCam.fieldOfView = 34f;
            previewCam.nearClipPlane = 0.05f;
            previewCam.farClipPlane = 8f;
            previewCam.targetTexture = previewRt;

            // Local Point Lights only (never Directional, which would illuminate the main island!)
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

            // 2. EventSystem (New Input System)
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // 3. Main Canvas
            var canvasGo = new GameObject("EmberIsle_HUD_Canvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            Color glassDark = new Color(0.06f, 0.09f, 0.13f, 0.78f);
            Color glassAccent = new Color(0.11f, 0.15f, 0.21f, 0.88f);

            // Edge Vignette
            Image vignette = CreatePanel(canvasGo.transform, "EdgeVignette", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0));
            vignette.raycastTarget = false;

            // Crosshair
            Image crosshair = CreatePanel(canvasGo.transform, "Crosshair", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f), new Color(1f, 1f, 1f, 0.85f));
            crosshair.raycastTarget = false;

            // Top-Center Compass Strip, Time & Status Pill
            Image compassCard = CreatePanel(canvasGo.transform, "CompassBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(680f, 34f), glassDark);
            Text compassBearing = CreateText(compassCard.transform, "Bearing", "W · · NW · · [N] · · NE · · E", 15, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.52f), font);
            Text regionBadge = CreateText(compassCard.transform, "RegionName", "CASTAWAY COVE · [M] Map", 13, TextAnchor.MiddleLeft, new Color(0.68f, 0.94f, 0.86f), font);
            regionBadge.rectTransform.offsetMin = new Vector2(14f, 0f);
            Text nearestPoi = CreateText(compassCard.transform, "NearestPoi", "Nearest: Whispering Pines 85m N", 12, TextAnchor.MiddleRight, new Color(0.76f, 0.84f, 0.92f), font);
            nearestPoi.rectTransform.offsetMax = new Vector2(-14f, 0f);

            Image timeCard = CreatePanel(canvasGo.transform, "TimeBadge", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(560f, 38f), glassDark);
            Text timeText = CreateText(timeCard.transform, "TimeText", "DAY 1 · 06:45 · DAY · CLEAR · 20°C", 16, TextAnchor.MiddleCenter, Color.white, font);

            Image statusCard = CreatePanel(canvasGo.transform, "StatusBadge", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(400f, 28f), new Color(0.08f, 0.12f, 0.16f, 0.72f));
            Text statusText = CreateText(statusCard.transform, "StatusText", "EXPOSED", 13, TextAnchor.MiddleCenter, new Color(0.75f, 0.92f, 0.88f), font);

            // Region Discovery Banner
            Image discBanner = CreatePanel(canvasGo.transform, "DiscoveryBanner", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 215f), new Vector2(620f, 82f), new Color(0.05f, 0.09f, 0.14f, 0.88f));
            CanvasGroup discCg = discBanner.gameObject.AddComponent<CanvasGroup>();
            Text discTitle = CreateText(discBanner.transform, "Title", "DISCOVERED: CASTAWAY COVE", 22, TextAnchor.UpperCenter, new Color(1f, 0.82f, 0.34f), font);
            discTitle.rectTransform.offsetMax = new Vector2(-12f, -10f);
            Text discSub = CreateText(discBanner.transform, "Sub", "Sunlit Southern Landing & Wooden Jetty", 14, TextAnchor.LowerCenter, new Color(0.82f, 0.92f, 0.96f), font);
            discSub.rectTransform.offsetMin = new Vector2(12f, 12f);

            // Bottom-Left Vitals + 3 Valheim Food Slots
            Image vitalsCard = CreatePanel(canvasGo.transform, "VitalsPanel", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(210f, 130f), new Vector2(360f, 210f), glassDark);
            CreateBar(vitalsCard.transform, "HP", new Vector2(0f, 70f), new Color(0.86f, 0.24f, 0.24f), font, out Image hpFill, out Text hpText);
            CreateBar(vitalsCard.transform, "STAM", new Vector2(0f, 36f), new Color(0.95f, 0.72f, 0.20f), font, out Image stamFill, out Text stamText);
            CreateBar(vitalsCard.transform, "THIRST", new Vector2(0f, 2f), new Color(0.22f, 0.68f, 0.95f), font, out Image thirstFill, out _);
            CreateBar(vitalsCard.transform, "WARMTH", new Vector2(0f, -32f), new Color(0.96f, 0.45f, 0.16f), font, out Image warmthFill, out _);

            Text[] foodTexts = new Text[3];
            Image[] foodFills = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                float x = -108f + i * 108f;
                Image slotBg = CreatePanel(vitalsCard.transform, $"FoodSlot_{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, -74f), new Vector2(100f, 38f), glassAccent);
                Image fill = CreateFillBar(slotBg.transform, new Color(0.32f, 0.78f, 0.44f, 0.85f));
                Text ft = CreateText(slotBg.transform, "FoodName", "Empty Food", 12, TextAnchor.MiddleCenter, Color.white, font);
                foodFills[i] = fill;
                foodTexts[i] = ft;
            }

            // Bottom-Center 8-Slot Hotbar
            Image hotbarRoot = CreatePanel(canvasGo.transform, "Hotbar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 54f), new Vector2(760f, 82f), glassDark);
            Image[] hotbarFrames = new Image[8];
            Text[] hotbarLabels = new Text[8];
            Image[] hotbarDurBars = new Image[8];
            for (int i = 0; i < 8; i++)
            {
                float x = -315f + i * 90f;
                Image frame = CreatePanel(hotbarRoot.transform, $"Slot_{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(82f, 70f), glassAccent);
                Text lbl = CreateText(frame.transform, "Label", $"{i + 1}\n-", 12, TextAnchor.MiddleCenter, Color.white, font);
                Image dur = CreatePanel(frame.transform, "Durability", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(72f, 5f), new Color(0.28f, 0.90f, 0.52f));
                dur.type = Image.Type.Filled;
                dur.fillMethod = Image.FillMethod.Horizontal;
                dur.enabled = false;
                hotbarFrames[i] = frame;
                hotbarLabels[i] = lbl;
                hotbarDurBars[i] = dur;
            }

            // Center-Bottom Interaction Prompt
            Image promptCard = CreatePanel(canvasGo.transform, "InteractPrompt", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -110f), new Vector2(420f, 64f), glassDark);
            Text promptKey = CreateText(promptCard.transform, "Key", "[E]", 20, TextAnchor.MiddleLeft, new Color(1f, 0.78f, 0.25f), font);
            promptKey.rectTransform.offsetMin = new Vector2(18f, 0f);
            Text promptLabel = CreateText(promptCard.transform, "Label", "Interact", 18, TextAnchor.UpperCenter, Color.white, font);
            promptLabel.rectTransform.offsetMin = new Vector2(60f, 24f);
            promptLabel.rectTransform.offsetMax = new Vector2(-12f, -8f);
            Text promptSub = CreateText(promptCard.transform, "Sub", "", 13, TextAnchor.LowerCenter, new Color(0.75f, 0.85f, 0.92f), font);
            promptSub.rectTransform.offsetMin = new Vector2(60f, 8f);
            promptSub.rectTransform.offsetMax = new Vector2(-12f, -30f);

            // Toast Notification
            Image toastCard = CreatePanel(canvasGo.transform, "ToastBanner", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -148f), new Vector2(640f, 40f), new Color(0.14f, 0.20f, 0.26f, 0.92f));
            Text toastText = CreateText(toastCard.transform, "ToastText", "", 16, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.48f), font);

            SurvivalHudController hudCtrl = canvasGo.AddComponent<SurvivalHudController>();
            hudCtrl.Configure(
                vitalsEv, timeEv, promptEv, toastEv,
                hpFill, hpText, stamFill, stamText, thirstFill, warmthFill, vignette,
                statusText, timeText, foodTexts, foodFills,
                promptCard.gameObject, promptKey, promptLabel, promptSub,
                toastCard.gameObject, toastText,
                hotbarFrames, hotbarLabels, hotbarDurBars);

            // 4. Inventory + Crafting + Live 3D Inspector Panel (Tab)
            Image invRoot = CreatePanel(canvasGo.transform, "InventoryCraftingPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1380f, 760f), new Color(0.05f, 0.08f, 0.12f, 0.94f));
            Text stationHeader = CreateText(invRoot.transform, "StationHeader", "STATION: HAND", 20, TextAnchor.UpperLeft, new Color(1f, 0.78f, 0.32f), font);
            stationHeader.rectTransform.offsetMin = new Vector2(28f, 0f);
            stationHeader.rectTransform.offsetMax = new Vector2(-28f, -18f);

            Button[] invBtns = new Button[24];
            Text[] invTxts = new Text[24];
            for (int i = 0; i < 24; i++)
            {
                int col = i % 4;
                int row = i / 4;
                float x = -460f + col * 116f;
                float y = 210f - row * 94f;
                Button b = CreateButton(invRoot.transform, $"Inv_{i}", new Vector2(x, y), new Vector2(108f, 84f), glassAccent, font, "-", 12, out Text t);
                invBtns[i] = b;
                invTxts[i] = t;
            }

            int rCount = recipes != null ? recipes.Length : 18;
            Button[] recBtns = new Button[rCount];
            Text[] recTxts = new Text[rCount];
            for (int i = 0; i < rCount; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float x = 25f + col * 245f;
                float y = 240f - row * 64f;
                Button b = CreateButton(invRoot.transform, $"Rec_{i}", new Vector2(x, y), new Vector2(236f, 56f), glassAccent, font, "Recipe", 11, out Text t);
                recBtns[i] = b;
                recTxts[i] = t;
            }

            // Live 3D Item Inspection Preview on Right
            Image inspCard = CreatePanel(invRoot.transform, "Inspector3DCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(495f, 40f), new Vector2(310f, 520f), glassAccent);
            var rawGo = new GameObject("Preview3DImage");
            rawGo.transform.SetParent(inspCard.transform, false);
            RectTransform rawRt = rawGo.AddComponent<RectTransform>();
            rawRt.anchoredPosition = new Vector2(0f, 105f);
            rawRt.sizeDelta = new Vector2(270f, 270f);
            RawImage rawImg = rawGo.AddComponent<RawImage>();
            rawImg.texture = previewRt;

            Text inspTitle = CreateText(inspCard.transform, "InspTitle", "3D Item Inspector", 18, TextAnchor.UpperCenter, new Color(1f, 0.85f, 0.45f), font);
            inspTitle.rectTransform.offsetMin = new Vector2(12f, 20f);
            inspTitle.rectTransform.offsetMax = new Vector2(-12f, -310f);

            Text inspDesc = CreateText(inspCard.transform, "InspDesc", "Select an item to rotate its 3D model.", 14, TextAnchor.UpperLeft, Color.white, font);
            inspDesc.rectTransform.offsetMin = new Vector2(14f, 16f);
            inspDesc.rectTransform.offsetMax = new Vector2(-14f, -345f);

            CraftingInventoryPanel invPanel = canvasGo.AddComponent<CraftingInventoryPanel>();
            invPanel.Configure(invRoot.gameObject, recipes, invBtns, invTxts, recBtns, recTxts, inspTitle, inspDesc, stationHeader, stage);

            // 5. Build Mode Bar (B)
            Image buildRoot = CreatePanel(canvasGo.transform, "BuildModeBar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 165f), new Vector2(1260f, 118f), glassDark);
            Button[] pieceBtns = new Button[11];
            Text[] pieceTxts = new Text[11];
            for (int i = 0; i < 11; i++)
            {
                float x = -550f + i * 110f;
                Button b = CreateButton(buildRoot.transform, $"BuildPiece_{i}", new Vector2(x, 14f), new Vector2(102f, 54f), glassAccent, font, "Piece", 11, out Text t);
                pieceBtns[i] = b;
                pieceTxts[i] = t;
            }
            Text buildCostText = CreateText(buildRoot.transform, "BuildCostText", "Select a piece", 14, TextAnchor.LowerCenter, new Color(0.95f, 0.86f, 0.56f), font);
            buildCostText.rectTransform.offsetMin = new Vector2(12f, 8f);
            BuildModeHud buildHud = canvasGo.AddComponent<BuildModeHud>();
            buildHud.Configure(buildRoot.gameObject, pieceBtns, pieceTxts, buildCostText);

            // 6. Narrative Ink Dialogue Panel
            Image narRoot = CreatePanel(canvasGo.transform, "NarrativePanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 440f), new Color(0.05f, 0.07f, 0.11f, 0.95f));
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
                Button b = CreateButton(narRoot.transform, $"Choice_{i}", new Vector2(0f, -45f - i * 44f), new Vector2(750f, 38f), glassAccent, font, $"[{i + 1}] Choice", 14, out Text t);
                chBtns[i] = b;
                chTxts[i] = t;
            }
            NarrativeDialoguePanel narPanel = canvasGo.AddComponent<NarrativeDialoguePanel>();
            narPanel.Configure(narrativeEv, narRoot.gameObject, narSpeaker, narBody, chBtns, chTxts);

            // 7. Game Mode & Pause Modal (Esc / Start)
            Image modeRoot = CreatePanel(canvasGo.transform, "GameModeMenuPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 580f), new Color(0.04f, 0.06f, 0.10f, 0.95f));
            Text title = CreateText(modeRoot.transform, "GameTitle", "EMBERISLE — 3D SURVIVAL VERTICAL SLICE", 28, TextAnchor.UpperCenter, new Color(1f, 0.72f, 0.28f), font);
            title.rectTransform.offsetMin = new Vector2(20f, 0f);
            title.rectTransform.offsetMax = new Vector2(-20f, -24f);

            Text activeModeText = CreateText(modeRoot.transform, "ActiveMode", "Current Mode: Survival", 17, TextAnchor.UpperCenter, new Color(0.65f, 0.92f, 0.85f), font);
            activeModeText.rectTransform.offsetMin = new Vector2(20f, 0f);
            activeModeText.rectTransform.offsetMax = new Vector2(-20f, -68f);

            Button[] modeBtns = new Button[3];
            Text[] modeTxts = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                float x = -280f + i * 280f;
                Button b = CreateButton(modeRoot.transform, $"ModeBtn_{i}", new Vector2(x, 60f), new Vector2(260f, 180f), glassAccent, font, "Mode", 14, out Text t);
                modeBtns[i] = b;
                modeTxts[i] = t;
            }

            Text controlsHelp = CreateText(
                modeRoot.transform,
                "ControlsGuide",
                "CONTROLS: WASD Move/Swim | Shift Sprint | Space Jump/Swim Up | LMB Chop/Attack/Build | E Interact/Cook/Loot\nF Quick-Eat | Q Drop 3D Item | 1-8 Hotbar | Tab Craft & 3D Inspect | B Build | R Rotate | M Island Map | F5/F9 Save/Load | Esc Menu",
                13,
                TextAnchor.MiddleCenter,
                new Color(0.84f, 0.88f, 0.94f),
                font);
            controlsHelp.rectTransform.offsetMin = new Vector2(24f, 95f);
            controlsHelp.rectTransform.offsetMax = new Vector2(-24f, -380f);

            Button resumeBtn = CreateButton(modeRoot.transform, "ResumeBtn", new Vector2(0f, -225f), new Vector2(250f, 52f), new Color(0.18f, 0.56f, 0.34f, 0.95f), font, "RESUME / PLAY", 18, out _);
            Button saveBtn = CreateButton(modeRoot.transform, "SaveBtn", new Vector2(-280f, -225f), new Vector2(210f, 46f), glassAccent, font, "SAVE GAME (F5)", 15, out _);
            Button loadBtn = CreateButton(modeRoot.transform, "LoadBtn", new Vector2( 280f, -225f), new Vector2(210f, 46f), glassAccent, font, "LOAD GAME (F9)", 15, out _);

            GameModeMenuPanel modePanel = canvasGo.AddComponent<GameModeMenuPanel>();
            modePanel.Configure(modeRoot.gameObject, modeBtns, modeTxts, resumeBtn, activeModeText, saveBtn, loadBtn);

            // 8. Interactive Island Cartography Map Overlay (M)
            Image mapRoot = CreatePanel(canvasGo.transform, "IslandMapPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 710f), new Color(0.04f, 0.06f, 0.10f, 0.95f));
            Text mapTitle = CreateText(mapRoot.transform, "MapTitle", "EMBERISLE — CARTOGRAPHY MAP (6 REGIONS)", 22, TextAnchor.UpperCenter, new Color(1f, 0.80f, 0.36f), font);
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

            Image playerArrow = CreatePanel(mapImgGo.transform, "PlayerArrow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14f, 20f), new Color(1f, 0.92f, 0.25f, 1f));
            Text mapStats = CreateText(mapRoot.transform, "MapStats", "Regions Explored: 1 / 6 | Press [M] or [Esc] to close", 15, TextAnchor.LowerCenter, new Color(0.75f, 0.92f, 0.88f), font);
            mapStats.rectTransform.offsetMin = new Vector2(16f, 16f);

            CompassAndMapHud compassHud = canvasGo.AddComponent<CompassAndMapHud>();
            compassHud.Configure(
                compassBearing, regionBadge, nearestPoi,
                discBanner.gameObject, discTitle, discSub, discCg,
                mapRoot.gameObject, mapRawImg, playerArrow.rectTransform, mapStats, pinRts, pinTexts);
        }

        private static Image CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color color)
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
            txt.raycastTarget = false;
            return txt;
        }

        private static Button CreateButton(Transform parent, string name, Vector2 pos, Vector2 size, Color bgColor, Font font, string label, int fontSize, out Text txt)
        {
            Image img = CreatePanel(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, bgColor);
            Button btn = img.gameObject.AddComponent<Button>();
            txt = CreateText(img.transform, "Text", label, fontSize, TextAnchor.MiddleCenter, Color.white, font);
            return btn;
        }

        private static void CreateBar(Transform parent, string label, Vector2 pos, Color fillColor, Font font, out Image fillImg, out Text valueText)
        {
            Image bg = CreatePanel(parent, $"{label}BarBg", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(324f, 26f), new Color(0.04f, 0.05f, 0.08f, 0.9f));
            fillImg = CreateFillBar(bg.transform, fillColor);
            Text nameTxt = CreateText(bg.transform, "Name", label, 13, TextAnchor.MiddleLeft, Color.white, font);
            nameTxt.rectTransform.offsetMin = new Vector2(8f, 0f);
            valueText = CreateText(bg.transform, "Value", "", 13, TextAnchor.MiddleRight, Color.white, font);
            valueText.rectTransform.offsetMax = new Vector2(-8f, 0f);
        }

        private static Image CreateFillBar(Transform parent, Color color)
        {
            Image fill = CreatePanel(parent, "Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, color);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 1f;
            fill.raycastTarget = false;
            return fill;
        }
    }
}
