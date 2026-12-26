using System.Linq;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using static BunDauPeo.Tests.CafeTestData;

namespace BunDauPeo.Tests
{
    // Mèo khách ở phía máy (spec Quán 3.5): lúc nào tới, dấu "!", truyện đã mở. Khách thật trong CafeConfig cần cấp 8.
    public class GuestVisitsTests
    {
        private CafeRig _rig;
        private CafeConfig _config;
        private GuestDefinition _guest;
        private GuestVisits _visits;
        private int _level;
        private double _open;

        [SetUp]
        public void SetUp()
        {
            _config = AssetDatabase.LoadAssetAtPath<CafeConfig>(CafeDataSetup.ConfigPath);
            _guest = _config.Guests.Single(g => g.Id == Guest);
            _rig = new CafeRig(1);
            _rig.Seed(s => s.PlayerExp = State(8).PlayerExp);
            _level = 8;
            _open = 0;
            _visits = Visits(_rig.Cafe);
        }

        private GuestVisits Visits(CafeService cafe) => new(cafe, _config, () => _level, () => _open);

        // Đã từng giao cho một khách: không còn là lần đầu.
        private void NotFirstGuest(int done = 0) => _rig.Seed(s => s.Cafe.Guests.Add(new GuestProgress { GuestId = Guest, QuestsDone = done }));

        private void DeliverFirst()
        {
            _rig.Seed(s => Give(s, Milk, 10));
            Assert.AreEqual(CommandCode.Ok, _rig.Cafe.DeliverQuest(Guest, 0).Sync());
        }

        [Test]
        public void Arrives_180sAfterOpen_WhenLevel8()
        {
            NotFirstGuest();
            _open = 179;
            Assert.IsFalse(_visits.IsHere(_guest));
            _open = 180;
            Assert.IsTrue(_visits.IsHere(_guest));
            _level = 7;
            Assert.IsFalse(_visits.IsHere(_guest));
        }

        [Test]
        public void StaysAfterSwitchingTabs()
        {
            NotFirstGuest();
            _open = 180;
            Assert.IsTrue(_visits.IsHere(_guest));
            // Đổi tab dựng lại màn, không dựng lại GuestVisits; giao xong cũng không đi.
            _rig.Cafe.Rebuild();
            _open = 181;
            Assert.IsTrue(_visits.IsHere(_guest));
            Assert.IsTrue(_visits.HasMark(_guest));
        }

        [Test]
        public void LevelUpTo8_WhileOpen_ArrivesAfter180sFromOpen()
        {
            NotFirstGuest();
            _level = 7;
            _open = 100;
            Assert.IsFalse(_visits.IsHere(_guest));
            _level = 8;
            Assert.IsFalse(_visits.IsHere(_guest), "đủ cấp nhưng chưa đủ giờ");
            _open = 180;
            Assert.IsTrue(_visits.IsHere(_guest), "tính từ lúc mở game, không từ lúc lên cấp");
        }

        [Test]
        public void FirstGuestEver_ArrivesAtOnce()
        {
            _level = 7;
            Assert.IsFalse(_visits.IsHere(_guest));
            _level = 8;
            Assert.IsTrue(_visits.IsHere(_guest));
        }

        [Test]
        public void Popup_ShowsNeedsAndHave()
        {
            var quest = new QuestData { Needs = { new ItemCount(Milk, 10), new ItemCount(Tea, 5) } };
            var lines = GuestQuestPopup.NeedLines(quest, id => id == Milk ? 14 : 1, id => "tên " + id);
            Assert.AreEqual(("tên " + Milk, "14/10", true), (lines[0].Label, lines[0].Value, lines[0].Ok));
            Assert.AreEqual(("1/5", false), (lines[1].Value, lines[1].Ok));
        }

        [Test]
        public void HiddenMark_OnlyWhenReady()
        {
            NotFirstGuest(done: 5);
            _open = 180;
            Assert.IsFalse(_visits.HasMark(_guest), "xong 5 nhiệm vụ, chưa có cá vàng");
            Assert.AreEqual(-1, _visits.QuestIndex(_guest));
            _rig.Seed(s => Give(s, Gold, 1));
            Assert.IsTrue(_visits.HasMark(_guest));
            Assert.IsTrue(_visits.HiddenReady(_guest));
        }

        [Test]
        public void Story_PlaysAfterDeliver_CanReplay()
        {
            CollectionAssert.IsEmpty(_visits.Stories(_guest));
            DeliverFirst();
            CollectionAssert.AreEqual(new[] { _guest.Stories[0] }, _visits.Stories(_guest));
            Assert.AreEqual(1, _visits.QuestIndex(_guest), "nhiệm vụ kế");
        }

        [Test]
        public void Story_CloseAppMidway_StillUnlocked()
        {
            DeliverFirst();
            // Mở lại game: máy mới, state lấy từ server.
            var reopened = new CafeRig(1);
            reopened.Apply(_rig.Server.State.Clone());
            CollectionAssert.AreEqual(new[] { _guest.Stories[0] }, Visits(reopened.Cafe).Stories(_guest));
        }

        [Test]
        public void BattleQuest_ClaimOnlyAfterWin()
        {
            _rig.Data.Cafe.Guests[0].Quests[0] = BattleQuest("order_1");
            Assert.AreEqual(CommandCode.NotCleared, _rig.Cafe.DeliverQuest(Guest, 0).Sync());
            Assert.AreEqual(0, _visits.QuestIndex(_guest));
            _rig.Seed(s => s.ClearedStages.Add("order_1"));
            Assert.AreEqual(CommandCode.Ok, _rig.Cafe.DeliverQuest(Guest, 0).Sync());
            Assert.AreEqual(1, _visits.QuestIndex(_guest));
        }
    }
}
