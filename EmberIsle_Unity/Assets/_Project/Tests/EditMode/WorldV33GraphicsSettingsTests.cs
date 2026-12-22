using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Tests.EditMode
{
    public sealed class WorldV33GraphicsSettingsTests
    {
        [Test]
        public void GraphicsSettingsPresets_AreMonotonicAndSanitizeBounds()
        {
            GraphicsSettingsData low = GraphicsSettingsCatalog.ForPreset(GraphicsQualityPreset.Low);
            GraphicsSettingsData med = GraphicsSettingsCatalog.ForPreset(GraphicsQualityPreset.Medium);
            GraphicsSettingsData high = GraphicsSettingsCatalog.ForPreset(GraphicsQualityPreset.High);
            GraphicsSettingsData ultra = GraphicsSettingsCatalog.ForPreset(GraphicsQualityPreset.Ultra);

            Assert.Less(low.detailedChunkRadius, med.detailedChunkRadius);
            Assert.Less(med.detailedChunkRadius, high.detailedChunkRadius);
            Assert.Less(high.detailedChunkRadius, ultra.detailedChunkRadius);

            Assert.Less(low.lodChunkRadius, med.lodChunkRadius);
            Assert.Less(med.lodChunkRadius, high.lodChunkRadius);
            Assert.Less(high.lodChunkRadius, ultra.lodChunkRadius);

            Assert.Less(low.renderScale, ultra.renderScale);
            Assert.Less(low.msaaSamples, ultra.msaaSamples);
            Assert.Less(low.shadowQuality, ultra.shadowQuality);
            Assert.Less(low.shadowDistance, ultra.shadowDistance);
            Assert.Less(low.foliageDensity, ultra.foliageDensity);
            Assert.IsFalse(low.postProcessingEnabled);
            Assert.IsTrue(ultra.postProcessingEnabled);

            GraphicsSettingsData dirty = new GraphicsSettingsData
            {
                preset = GraphicsQualityPreset.Custom,
                detailedChunkRadius = 99,
                lodChunkRadius = 2,
                renderScale = 0.1f,
                msaaSamples = 8,
                shadowQuality = 9,
                shadowDistance = 5f,
                foliageDensity = 0.01f,
                vSyncCount = 5,
                targetFrameRate = 77
            }.Sanitized();

            Assert.AreEqual(7, dirty.detailedChunkRadius);
            Assert.AreEqual(10, dirty.lodChunkRadius);
            Assert.AreEqual(0.50f, dirty.renderScale, 0.001f);
            Assert.AreEqual(4, dirty.msaaSamples);
            Assert.AreEqual(3, dirty.shadowQuality);
            Assert.AreEqual(35f, dirty.shadowDistance, 0.001f);
            Assert.AreEqual(0.25f, dirty.foliageDensity, 0.001f);
            Assert.AreEqual(1, dirty.vSyncCount);
            Assert.AreEqual(60, dirty.targetFrameRate);
        }

        [Test]
        public void GraphicsSettingsEventChannels_RaiseSnapshotAndActionCleanly()
        {
            var snapEv = ScriptableObject.CreateInstance<GraphicsSettingsSnapshotEventChannelSO>();
            var actEv = ScriptableObject.CreateInstance<GraphicsSettingsActionEventChannelSO>();
            try
            {
                GraphicsSettingsSnapshot gotSnap = null;
                GraphicsSettingsAction gotAct = default;
                snapEv.Raised += s => gotSnap = s;
                actEv.Raised += a => gotAct = a;

                GraphicsSettingsData high = GraphicsSettingsCatalog.ForPreset(GraphicsQualityPreset.High);
                snapEv.Raise(new GraphicsSettingsSnapshot { isOpen = true, current = high, hardwareRecommended = GraphicsQualityPreset.Medium, statusMessage = "OK" });
                actEv.Raise(new GraphicsSettingsAction { kind = GraphicsSettingsActionKind.ApplySettings, data = high });

                Assert.IsNotNull(gotSnap);
                Assert.IsTrue(gotSnap.isOpen);
                Assert.AreEqual(GraphicsQualityPreset.High, gotSnap.current.preset);
                Assert.AreEqual(GraphicsSettingsActionKind.ApplySettings, gotAct.kind);
                Assert.AreEqual(high.detailedChunkRadius, gotAct.data.detailedChunkRadius);
            }
            finally
            {
                Object.DestroyImmediate(snapEv);
                Object.DestroyImmediate(actEv);
            }
        }

        [Test]
        public void GraphicsSettingsAssets_ExistAndPanelUsesPureCoreEventsOnly()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GraphicsSettingsSnapshotEventChannelSO>("Assets/_Project/Config/Events/Ev_GraphicsSettingsSnapshot.asset"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GraphicsSettingsActionEventChannelSO>("Assets/_Project/Config/Events/Ev_GraphicsSettingsAction.asset"));

            string panelPath = Path.GetFullPath("Assets/_Project/Scripts/UI/GraphicsSettingsPanel.cs");
            Assert.IsTrue(File.Exists(panelPath), "Missing GraphicsSettingsPanel.cs");
            string src = File.ReadAllText(panelPath);
            Assert.IsFalse(src.Contains("using EmberIsle.Gameplay"), "GraphicsSettingsPanel must remain pure Event-Channel UI with ZERO EmberIsle.Gameplay dependency.");
            Assert.IsFalse(src.Contains("TMPro"), "GraphicsSettingsPanel must use LegacyRuntime.ttf UnityEngine.UI.Text only.");
        }

        [Test]
        public void GraphicsSettingsPanel_WiredInProjectBuilderAndUiSceneBuilder()
        {
            string uiBuilderSrc = File.ReadAllText(Path.GetFullPath("Assets/_Project/Scripts/Editor/EmberIsleUiSceneBuilder.cs"));
            Assert.IsTrue(uiBuilderSrc.Contains("GraphicsSettingsPanel"), "EmberIsleUiSceneBuilder must build GraphicsSettingsPanel.");
            Assert.IsTrue(uiBuilderSrc.Contains("LegacyRuntime.ttf"), "EmberIsleUiSceneBuilder must use LegacyRuntime.ttf.");

            string projBuilderSrc = File.ReadAllText(Path.GetFullPath("Assets/_Project/Scripts/Editor/EmberIsleProjectBuilder.cs"));
            Assert.IsTrue(projBuilderSrc.Contains("Ev_GraphicsSettingsSnapshot.asset"), "EmberIsleProjectBuilder must create Ev_GraphicsSettingsSnapshot.asset.");
            Assert.IsTrue(projBuilderSrc.Contains("Ev_GraphicsSettingsAction.asset"), "EmberIsleProjectBuilder must create Ev_GraphicsSettingsAction.asset.");
            Assert.IsTrue(projBuilderSrc.Contains("ConfigureGraphicsEvents"), "EmberIsleProjectBuilder must wire ConfigureGraphicsEvents.");
        }
    }
}
