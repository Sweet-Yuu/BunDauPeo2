using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.UI;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Panel Nhân viên (user 2026-12-03): chỉ chọn ai vào quán, không chọn vai; mỗi hàng chỉ hiện trạm giỏi nhất của người đó.
    public class StaffPanelRowsTests
    {
        private static Roster Make()
        {
            var catalog = TestData.Catalog(
                RestaurantTestData.Worker("cook", 50, 10, 10),
                RestaurantTestData.Worker("server", 10, 40, 20),
                RestaurantTestData.Worker("cashier", 5, 5, 30),
                RestaurantTestData.Worker("tie", 20, 20, 20),
                RestaurantTestData.Worker("notOwned", 99, 99, 99));
            var roster = new Roster(new PlayerSave(), catalog);
            foreach (var id in new[] { "cook", "server", "cashier", "tie" }) roster.Add(id);
            return roster;
        }

        [Test]
        public void BestRole_PicksHighestStat_TieGoesToFirstStation()
        {
            var roster = Make();
            var all = roster.GetOwned().ToDictionary(c => c.Id);

            Assert.AreEqual(StaffRole.Cook, StaffPanelRows.BestRole(all["cook"]));
            Assert.AreEqual(StaffRole.Server, StaffPanelRows.BestRole(all["server"]));
            Assert.AreEqual(StaffRole.Cashier, StaffPanelRows.BestRole(all["cashier"]));
            Assert.AreEqual(StaffRole.Cook, StaffPanelRows.BestRole(all["tie"]), "bằng nhau: Nấu trước");
        }

        [Test]
        public void Candidates_OwnedOnly_SortedByBestStatDescending()
        {
            var rows = StaffPanelRows.Candidates(Make());

            CollectionAssert.AreEqual(new[] { "cook", "server", "cashier", "tie" }, rows.Select(r => r.Character.Id).ToArray());
            CollectionAssert.AreEqual(new[] { 50, 40, 30, 20 }, rows.Select(r => r.BestStat).ToArray());
            Assert.IsFalse(rows.Any(r => r.Character.Id == "notOwned"));
        }

        [Test]
        public void Candidates_MarksStaff_AndKeepsBattleTeamMembersSelectable()
        {
            var roster = Make();
            roster.AssignStaff("server", StaffRole.Cook);
            roster.AddToTeam("cook");

            var rows = StaffPanelRows.Candidates(roster);

            Assert.IsTrue(rows.Single(r => r.Character.Id == "server").IsStaff);
            Assert.IsFalse(rows.Single(r => r.Character.Id == "cook").IsStaff, "ở đội chiến đấu không cản việc thêm vào quán");
            Assert.AreEqual(1, rows.Count(r => r.IsStaff));
        }

        [Test]
        public void RowLabel_NameRarityBestStation_FallsBackToId_AndMarksStaff()
        {
            var roster = Make();
            TestData.Edit(roster.GetOwned().Single(c => c.Id == "cook"), so => so.FindProperty("_displayName").stringValue = "Mắm Tôm");
            roster.AssignStaff("server", StaffRole.Cook);
            var rows = StaffPanelRows.Candidates(roster);

            var cook = StaffPanelRows.RowLabel(rows.Single(r => r.Character.Id == "cook"));
            StringAssert.Contains("Mắm Tôm", cook);
            StringAssert.Contains("[R]", cook);
            StringAssert.Contains("giỏi nhất: Đầu bếp 50", cook);
            StringAssert.DoesNotContain("đã là nhân viên", cook);

            var server = StaffPanelRows.RowLabel(rows.Single(r => r.Character.Id == "server"));
            StringAssert.Contains("server", server, "tên rỗng thì dùng Id");
            StringAssert.Contains("giỏi nhất: Phục vụ 40", server);
            StringAssert.Contains("đã là nhân viên", server);
        }

        [Test]
        public void SlotLabel_NameAndBestStation()
        {
            var roster = Make();
            StringAssert.Contains("Thu ngân 30", StaffPanelRows.SlotLabel(roster.GetOwned().Single(c => c.Id == "cashier")));
        }

        [TearDown]
        public void TearDown() => GameLanguage.Current = Language.Vi;

        [Test]
        public void RoleName_English_EveryRole()
        {
            GameLanguage.Current = Language.En;

            Assert.AreEqual("Cook", StaffPanelRows.RoleName(StaffRole.Cook));
            Assert.AreEqual("Server", StaffPanelRows.RoleName(StaffRole.Server));
            Assert.AreEqual("Cashier", StaffPanelRows.RoleName(StaffRole.Cashier));
        }

        // Dòng phụ của ô nhân viên: "<độ hiếm> · <sao>★" (spec UI hub B 5.7, ví dụ "SR · 3★"); thẻ Chọn đội vẫn vẽ "SR ★★★".
        [Test]
        public void SlotInfo_RarityAndStars()
        {
            Assert.AreEqual("SR · 3★", StaffPanelRows.SlotInfo(TestData.Character("a", Rarity.SR), 3));
            Assert.AreEqual("R · 1★", StaffPanelRows.SlotInfo(TestData.Character("b", Rarity.R), 1));
            Assert.AreEqual("SSR · 0★", StaffPanelRows.SlotInfo(TestData.Character("c", Rarity.SSR), 0));
        }
    }
}
