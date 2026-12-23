using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Core.Inventory: bản chép Item + thư của server (spec Item 8.2). Màn hình Inventory cũ ở InventoryTests.
    public class InventoryModelTests
    {
        private readonly PlayerSave _save = new();

        private Inventory Make(int cap) => new(_save, id => id switch
        {
            "farm" => ItemGroup.FarmIngredient,
            "rare" => ItemGroup.RareIngredient,
            "item_frag_a" => ItemGroup.Fragment,
            _ => null,
        }, cap);

        [SetUp]
        public void SetUp() => _save.Items = new List<ItemCount>();

        [Test]
        public void Inventory_IsFull_AtCap()
        {
            var inventory = Make(10);
            _save.Items.Add(new ItemCount("farm", 6));
            _save.Items.Add(new ItemCount("item_frag_a", 500));
            _save.Items.Add(new ItemCount("rare", 3));
            Assert.AreEqual((9L, false), (inventory.IngredientsUsed, inventory.IsFull), "fragments take no room");

            _save.Items[0] = new ItemCount("farm", 7);
            Assert.IsTrue(inventory.IsFull);
            _save.Items[0] = new ItemCount("farm", 50);
            Assert.IsTrue(inventory.IsFull, "over the cap (the cap was lowered)");
        }

        [Test]
        public void Inventory_UnknownId_NotCounted_NoThrow()
        {
            var inventory = Make(10);
            _save.Items.Add(new ItemCount("from_a_newer_server", 99));
            Assert.AreEqual((0L, false), (inventory.IngredientsUsed, inventory.IsFull));
            Assert.AreEqual((99L, 0L), (inventory.Count("from_a_newer_server"), inventory.Count("nope")));
            Assert.AreEqual(1, inventory.All.Count, "still listed");
        }

        [Test]
        public void ReadsTheLiveSave_AfterApplyAndReset()
        {
            var inventory = Make(10);
            ServerStateApplier.Apply(_save, new ServerState
            {
                Items = { new ItemCount("farm", 2) },
                RewardMails = { new RewardMail { Id = "m1" } },
            });
            Assert.AreEqual((2L, 1), (inventory.Count("farm"), inventory.Mails.Count));

            ServerStateApplier.Apply(_save, new ServerState());
            Assert.AreEqual((0L, 0), (inventory.Count("farm"), inventory.Mails.Count));
        }
    }
}
