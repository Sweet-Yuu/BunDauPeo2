using System;
using System.Collections.Generic;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Luật kho (spec Item 6.2): trần 50 chỉ tính nguyên liệu (A, B); mảnh F và vé T luôn vào kho.
    public class InventoryRulesTests
    {
        static readonly DateTime Now = new DateTime(2026, 12, 23, 9, 0, 0, DateTimeKind.Utc);

        int _ids;

        [SetUp]
        public void SetUp() => _ids = 0;

        static GameData Data() => new GameData
        {
            IngredientCap = 50,
            Items = new List<ItemData>
            {
                new ItemData { Id = "A", Group = (int)ItemGroup.FarmIngredient },
                new ItemData { Id = "B", Group = (int)ItemGroup.RareIngredient },
                new ItemData { Id = "F", Group = (int)ItemGroup.Fragment, CharacterId = "c" },
                new ItemData { Id = "T", Group = (int)ItemGroup.SweepTicket },
            },
        };

        ServerContext Ctx() => new ServerContext { NowUtc = Now, NewId = () => "m" + (++_ids) };

        static ItemCount[] Lines(params (string id, long count)[] lines) => Array.ConvertAll(lines, l => new ItemCount(l.id, l.count));

        static ServerState State(params (string id, long count)[] lines) => new ServerState { Items = new List<ItemCount>(Lines(lines)) };

        GrantResult Grant(ServerState s, params (string id, long count)[] lines) =>
            InventoryRules.Grant(s, Data(), Lines(lines), "mail.source.stage", "1-3", Ctx());

        [Test]
        public void Grant_UnderCap_AllStored_NoMail()
        {
            var s = State(("A", 10));
            var r = Grant(s, ("A", 5), ("B", 3));
            CollectionAssert.AreEqual(Lines(("A", 5), ("B", 3)), r.Stored);
            CollectionAssert.IsEmpty(r.Mailed);
            Assert.AreEqual("", r.MailId);
            CollectionAssert.AreEqual(Lines(("A", 15), ("B", 3)), s.Items);
            CollectionAssert.IsEmpty(s.RewardMails);
        }

        [Test]
        public void Grant_PartialFit_OneMailForRemainder_KeyItemsAlwaysIn()
        {
            var s = State(("A", 45));
            var r = Grant(s, ("A", 4), ("B", 4), ("F", 3));

            Assert.AreEqual((49L, 1L, 3L), (InventoryRules.Count(s, "A"), InventoryRules.Count(s, "B"), InventoryRules.Count(s, "F")));
            CollectionAssert.AreEqual(Lines(("A", 4), ("B", 1), ("F", 3)), r.Stored);
            CollectionAssert.AreEqual(Lines(("B", 3)), r.Mailed);
            Assert.AreEqual(1, s.RewardMails.Count, "the remainder goes into exactly one mail");
            var mail = s.RewardMails[0];
            Assert.AreEqual(("m1", "m1", "mail.source.stage", "1-3", Now.Ticks), (r.MailId, mail.Id, mail.SourceKey, mail.SourceArg, mail.CreatedUtcTicks));
            CollectionAssert.AreEqual(Lines(("B", 3)), mail.Items);
            Assert.AreEqual(50, InventoryRules.IngredientsUsed(s, Data()));
        }

        [Test]
        public void Grant_Full_AllIngredientsToMail()
        {
            var s = State(("A", 50));
            var r = Grant(s, ("A", 2), ("B", 1));
            CollectionAssert.IsEmpty(r.Stored);
            CollectionAssert.AreEqual(Lines(("A", 2), ("B", 1)), r.Mailed, "mail lines keep the reward order");
            CollectionAssert.AreEqual(Lines(("A", 50)), s.Items);
            CollectionAssert.AreEqual(Lines(("A", 2), ("B", 1)), s.RewardMails[0].Items);
        }

        [Test]
        public void Grant_NonCapItemsWhenFull_Stored()
        {
            var s = State(("A", 50));
            var r = Grant(s, ("F", 7), ("T", 2));
            CollectionAssert.AreEqual(Lines(("F", 7), ("T", 2)), r.Stored);
            CollectionAssert.IsEmpty(r.Mailed);
            CollectionAssert.IsEmpty(s.RewardMails);
        }

        [Test]
        public void Grant_UnknownId_SetsUnknownItem_ChangesNothing()
        {
            var s = State(("A", 10));
            var before = JsonUtility.ToJson(s);
            var r = Grant(s, ("A", 5), ("nope", 1));
            Assert.IsTrue(r.UnknownItem);
            Assert.AreEqual(before, JsonUtility.ToJson(s), "nothing is granted when one line is unknown");
            Assert.AreEqual(0, _ids, "no mail id is drawn");
        }

        [Test]
        public void Grant_ZeroOrNegativeCount_Ignored()
        {
            var s = State();
            var r = Grant(s, ("A", 0), ("B", -5), ("nope", 0), ("A", 2));
            Assert.IsFalse(r.UnknownItem, "an unknown id with count 0 is skipped, not rejected");
            CollectionAssert.AreEqual(Lines(("A", 2)), r.Stored);
            CollectionAssert.AreEqual(Lines(("A", 2)), s.Items);
        }

        [Test]
        public void Grant_ClampsAtMaxCount()
        {
            var s = State(("F", InventoryRules.MaxCount - 1));
            var r = Grant(s, ("F", 5));
            Assert.AreEqual(InventoryRules.MaxCount, InventoryRules.Count(s, "F"));
            CollectionAssert.AreEqual(Lines(("F", 1)), r.Stored, "Stored is what was really added");
            Grant(s, ("T", long.MaxValue));
            Assert.AreEqual(InventoryRules.MaxCount, InventoryRules.Count(s, "T"));
        }

        [Test]
        public void TryRemove_Enough_RemovesAndDeletesZeroRow()
        {
            var s = State(("A", 5), ("F", 3));
            Assert.IsTrue(InventoryRules.TryRemove(s, "A", 2));
            Assert.AreEqual(3, InventoryRules.Count(s, "A"));
            Assert.IsTrue(InventoryRules.TryRemove(s, "F", 3));
            CollectionAssert.AreEqual(Lines(("A", 3)), s.Items, "a row that reaches 0 is removed");
        }

        [Test]
        public void TryRemove_NotEnough_FalseNoChange()
        {
            var s = State(("A", 5));
            var before = JsonUtility.ToJson(s);
            Assert.IsFalse(InventoryRules.TryRemove(s, "A", 6));
            Assert.IsFalse(InventoryRules.TryRemove(s, "B", 1));
            Assert.IsFalse(InventoryRules.TryRemove(s, "A", 0));
            Assert.IsFalse(InventoryRules.TryRemove(s, "A", -1));
            Assert.AreEqual(before, JsonUtility.ToJson(s));
        }

        static ServerState WithMail(int have, params (string id, long count)[] mail)
        {
            var s = State(("A", have));
            s.RewardMails.Add(new RewardMail { Id = "m", Items = new List<ItemCount>(Lines(mail)) });
            return s;
        }

        [Test]
        public void ClaimMail_FitsAll_MailDeleted()
        {
            var s = WithMail(10, ("A", 5), ("F", 2));
            var r = InventoryRules.ClaimMail(s, Data(), "m");
            Assert.AreEqual((true, true), (r.Found, r.MailEmptied));
            CollectionAssert.AreEqual(Lines(("A", 5), ("F", 2)), r.Stored);
            CollectionAssert.IsEmpty(s.RewardMails);
            Assert.AreEqual(15, InventoryRules.Count(s, "A"));
        }

        [Test]
        public void ClaimMail_PartialFit_RemainderStays()
        {
            var s = WithMail(48, ("A", 5), ("F", 2));
            var r = InventoryRules.ClaimMail(s, Data(), "m");
            Assert.AreEqual((true, false), (r.Found, r.MailEmptied));
            CollectionAssert.AreEqual(Lines(("A", 2), ("F", 2)), r.Stored);
            CollectionAssert.AreEqual(Lines(("A", 3)), s.RewardMails[0].Items);
            Assert.AreEqual(50, InventoryRules.Count(s, "A"));
        }

        [Test]
        public void ClaimMail_NothingFits_StoredEmpty_MailKept()
        {
            var s = WithMail(50, ("B", 4), ("gone", 1));
            var before = JsonUtility.ToJson(s);
            var r = InventoryRules.ClaimMail(s, Data(), "m");
            Assert.IsTrue(r.Found);
            CollectionAssert.IsEmpty(r.Stored);
            Assert.IsFalse(r.MailEmptied);
            Assert.AreEqual(before, JsonUtility.ToJson(s));
        }

        [Test]
        public void ClaimMail_UnknownMail_FoundFalse()
        {
            var s = WithMail(0, ("A", 1));
            var before = JsonUtility.ToJson(s);
            Assert.IsFalse(InventoryRules.ClaimMail(s, Data(), "zzz").Found);
            Assert.IsFalse(InventoryRules.ClaimMail(s, Data(), "").Found);
            Assert.IsFalse(InventoryRules.ClaimMail(s, Data(), null).Found);
            Assert.AreEqual(before, JsonUtility.ToJson(s));
        }

        [Test]
        public void ClaimMail_UnknownItemLine_StaysInMail_OthersClaimed()
        {
            var s = WithMail(0, ("gone", 1), ("A", 2));
            var r = InventoryRules.ClaimMail(s, Data(), "m");
            CollectionAssert.AreEqual(Lines(("A", 2)), r.Stored);
            CollectionAssert.AreEqual(Lines(("gone", 1)), s.RewardMails[0].Items);
        }
    }
}
