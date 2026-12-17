using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Tests.EditMode
{
    public sealed class WorldExpansionTests
    {
        [Test]
        public void IslandTopology_HasDistinctBiomes_AndOceanDropoff()
        {
            float coveBeach = IslandTopology.SampleHeight(0f, -95f);
            float signalPlateau = IslandTopology.SampleHeight(92f, 82f);
            float calderaFloor = IslandTopology.SampleHeight(-88f, 92f);
            float calderaRim = IslandTopology.SampleHeight(-88f, 121f);
            float lagoonBasin = IslandTopology.SampleHeight(-102f, -8f);
            float deepOcean = IslandTopology.SampleHeight(175f, 175f);

            Assert.Greater(coveBeach, 1.0f);
            Assert.Greater(signalPlateau, 10.0f);
            Assert.Greater(calderaRim, calderaFloor + 3.0f);
            Assert.Less(lagoonBasin, 0.2f);
            Assert.Less(deepOcean, -1.0f);
        }

        [Test]
        public void IslandRegionCatalog_MapsAllSixRegionsAtTheirCenters()
        {
            Assert.AreEqual(6, IslandRegionCatalog.AllRegions.Length);
            for (int i = 0; i < IslandRegionCatalog.AllRegions.Length; i++)
            {
                IslandRegionInfo info = IslandRegionCatalog.AllRegions[i];
                IslandRegionInfo resolved = IslandRegionCatalog.GetRegionAt(new Vector3(info.centerXZ.x, 0f, info.centerXZ.y));
                Assert.AreEqual(info.id, resolved.id);
            }
        }

        [Test]
        public void EmberIsleSaveData_RoundTripsViaJsonUtility()
        {
            var src = new EmberIsleSaveData
            {
                modeIndex = 1,
                dayCount = 4,
                normalizedTime = 0.62f,
                weatherState = (int)WeatherState.Rainstorm,
                playerPosition = new Vector3(12.5f, 4.2f, -33.1f),
                playerYaw = 148.5f,
                respawnPoint = new Vector3(0f, 1.75f, -95f),
                hp = 88f,
                stamina = 74f,
                thirst = 62f,
                warmth = 91f,
                selectedHotbarIndex = 2,
                discoveredRegions = new List<int> { 0, 1, 4 }
            };
            src.inventorySlots.Add(new SavedSlotData { itemId = "StoneAxe", count = 1, durability = 77f });
            src.placedBuildings.Add(new SavedBuildData { pieceId = "Campfire", position = new Vector3(3f, 2f, -90f), rotation = Quaternion.identity });

            string json = JsonUtility.ToJson(src);
            EmberIsleSaveData loaded = JsonUtility.FromJson<EmberIsleSaveData>(json);

            Assert.IsNotNull(loaded);
            Assert.AreEqual(4, loaded.dayCount);
            Assert.AreEqual((int)WeatherState.Rainstorm, loaded.weatherState);
            Assert.AreEqual(88f, loaded.hp, 0.01f);
            Assert.AreEqual(3, loaded.discoveredRegions.Count);
            Assert.AreEqual(1, loaded.inventorySlots.Count);
            Assert.AreEqual("StoneAxe", loaded.inventorySlots[0].itemId);
            Assert.AreEqual(1, loaded.placedBuildings.Count);
            Assert.AreEqual("Campfire", loaded.placedBuildings[0].pieceId);
        }
    }
}
