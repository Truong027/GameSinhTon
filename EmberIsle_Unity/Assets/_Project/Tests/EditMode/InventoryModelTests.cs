using NUnit.Framework;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Tests.EditMode
{
    public sealed class InventoryModelTests
    {
        private ItemDataSO MakeItem(string id, int maxStack = 20, bool hasDurability = false, float maxDur = 100f)
        {
            var so = ScriptableObject.CreateInstance<ItemDataSO>();
            so.itemId = id;
            so.displayName = id;
            so.maxStack = maxStack;
            so.hasDurability = hasDurability;
            so.maxDurability = maxDur;
            return so;
        }

        [Test]
        public void AddAndStack_RespectsMaxStackAndRollsOverToNextSlot()
        {
            var inv = new InventoryModel(4, 2);
            var wood = MakeItem("WoodLog", maxStack: 5);

            int leftover = inv.AddItem(wood, 7);

            Assert.AreEqual(0, leftover);
            Assert.AreEqual(7, inv.CountOf(wood));
            Assert.AreEqual(5, inv.GetSlot(0).count);
            Assert.AreEqual(2, inv.GetSlot(1).count);
            Object.DestroyImmediate(wood);
        }

        [Test]
        public void ConsumeDurability_BreaksItemWhenReachingZero()
        {
            var inv = new InventoryModel(4, 2);
            var axe = MakeItem("StoneAxe", maxStack: 1, hasDurability: true, maxDur: 10f);
            inv.AddItem(axe, 1);

            bool brokeFirst = inv.ConsumeDurability(0, 6f);
            Assert.IsFalse(brokeFirst);
            Assert.AreEqual(4f, inv.GetSlot(0).durability, 0.01f);

            bool brokeSecond = inv.ConsumeDurability(0, 5f);
            Assert.IsTrue(brokeSecond);
            Assert.IsTrue(inv.GetSlot(0).IsEmpty);
            Object.DestroyImmediate(axe);
        }

        [Test]
        public void ExtractAllForDropPouch_EmptiesInventoryAndPreservesStacks()
        {
            var inv = new InventoryModel(4, 2);
            var flint = MakeItem("FlintStone", maxStack: 10);
            inv.AddItem(flint, 6);

            var dropped = inv.ExtractAllForDropPouch();

            Assert.AreEqual(1, dropped.Count);
            Assert.AreEqual(6, dropped[0].count);
            Assert.AreEqual(0, inv.CountOf(flint));
            Object.DestroyImmediate(flint);
        }
    }
}
