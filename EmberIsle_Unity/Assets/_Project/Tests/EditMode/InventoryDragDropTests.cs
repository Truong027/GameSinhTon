using NUnit.Framework;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Tests.EditMode
{
    public sealed class InventoryDragDropTests
    {
        private static ItemDataSO MakeStackItem(string id, int maxStack)
        {
            var item = ScriptableObject.CreateInstance<ItemDataSO>();
            item.itemId = id;
            item.displayName = id;
            item.maxStack = maxStack;
            return item;
        }

        [Test]
        public void MoveOrMergeSlot_MergesStacksUpToCap_AndSwapsDistinct()
        {
            ItemDataSO wood = MakeStackItem("Wood", 5);
            ItemDataSO flint = MakeStackItem("Flint", 5);
            var inv = new InventoryModel(24, 8);
            inv.SetSlotDirect(0, wood, 4, 0f);
            inv.SetSlotDirect(1, wood, 3, 0f);
            inv.SetSlotDirect(2, flint, 2, 0f);

            // Merge 4 into 3 -> slot 1 becomes 5, slot 0 keeps remainder 2
            Assert.IsTrue(inv.MoveOrMergeSlot(0, 1));
            Assert.AreEqual(5, inv.GetSlot(1).count);
            Assert.AreEqual(2, inv.GetSlot(0).count);

            // Swap wood(2) with flint(2)
            Assert.IsTrue(inv.MoveOrMergeSlot(0, 2));
            Assert.AreEqual(flint, inv.GetSlot(0).item);
            Assert.AreEqual(wood, inv.GetSlot(2).item);

            Object.DestroyImmediate(wood);
            Object.DestroyImmediate(flint);
        }

        [Test]
        public void LeftAndRightClickSlot_SplitHalfDropOne_AndReturnCursorSafely()
        {
            ItemDataSO berry = MakeStackItem("Berry", 10);
            var inv = new InventoryModel(24, 8);
            inv.SetSlotDirect(0, berry, 7, 0f);

            // RMB split odd 7 -> cursor holds Ceil(3.5)=4, slot keeps 3
            Assert.IsTrue(inv.RightClickSlot(0));
            Assert.AreEqual(4, inv.CursorStack.count);
            Assert.AreEqual(3, inv.GetSlot(0).count);

            // RMB drop single onto empty slot 5
            Assert.IsTrue(inv.RightClickSlot(5));
            Assert.AreEqual(1, inv.GetSlot(5).count);
            Assert.AreEqual(3, inv.CursorStack.count);

            // LMB drop remainder onto slot 6
            Assert.IsTrue(inv.LeftClickSlot(6));
            Assert.IsTrue(inv.CursorStack.IsEmpty);
            Assert.AreEqual(3, inv.GetSlot(6).count);
            Assert.AreEqual(7, inv.CountOf(berry));

            // Pick up again and cancel/return cursor safely
            Assert.IsTrue(inv.LeftClickSlot(6));
            Assert.AreEqual(3, inv.CursorStack.count);
            Assert.IsTrue(inv.ReturnCursorToInventory());
            Assert.IsTrue(inv.CursorStack.IsEmpty);
            Assert.AreEqual(7, inv.CountOf(berry));

            Object.DestroyImmediate(berry);
        }

        [Test]
        public void IslandTopology_SampleSurfaceKind_DetectsWaterSandAndRock()
        {
            Assert.AreEqual(GroundSurfaceKind.Water, IslandTopology.SampleSurfaceKind(new Vector3(0f, -0.2f, -120f), Vector3.up));
            Assert.AreEqual(GroundSurfaceKind.Sand, IslandTopology.SampleSurfaceKind(new Vector3(0f, 0.7f, -95f), Vector3.up));
            Assert.AreEqual(GroundSurfaceKind.Rock, IslandTopology.SampleSurfaceKind(new Vector3(92f, 12.0f, 82f), new Vector3(0.5f, 0.5f, 0f)));
        }
    }
}
