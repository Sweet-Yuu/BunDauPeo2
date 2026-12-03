using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Luật nhân viên mới (user 2026-12-03): tối đa MaxStaff người, không chọn vai, vừa ở đội vừa làm quán được.
    public class StaffingServiceTests
    {
        private PlayerSave _save;
        private Roster _roster;
        private RestaurantConfig _config;
        private StaffingService _staffing;

        [SetUp]
        public void SetUp()
        {
            _save = new PlayerSave();
            // "x" có trong catalog nhưng người chơi chưa sở hữu.
            var characters = new[]
            {
                TestData.Character("c1"), TestData.Character("c2"), TestData.Character("c3"), TestData.Character("c4"),
                TestData.Character("c5"), TestData.Character("c6"), TestData.Character("x"),
            };
            _roster = new Roster(_save, TestData.Catalog(characters));
            foreach (var id in new[] { "c1", "c2", "c3", "c4", "c5", "c6" }) _roster.Add(id);
            _config = RestaurantTestData.Config();
            _staffing = new StaffingService(_roster, _config);
        }

        private static string[] Ids(System.Collections.Generic.IReadOnlyList<CharacterDefinition> list)
        {
            var ids = new string[list.Count];
            for (var i = 0; i < ids.Length; i++) ids[i] = list[i].Id;
            return ids;
        }

        [Test]
        public void MaxStaff_IsFive()
        {
            Assert.AreEqual(5, _config.MaxStaff);
        }

        [Test]
        public void TryAdd_Success_AndRemove()
        {
            Assert.AreEqual(StaffAssignResult.Success, _staffing.TryAdd("c1"));
            CollectionAssert.AreEqual(new[] { "c1" }, Ids(_roster.GetStaff()));

            Assert.IsTrue(_staffing.Remove("c1"));
            CollectionAssert.IsEmpty(_roster.GetStaff());
            Assert.IsFalse(_staffing.Remove("c1"));
        }

        [Test]
        public void TryAdd_SixthPerson_ReturnsStaffFull_AndChangesNothing()
        {
            foreach (var id in new[] { "c1", "c2", "c3", "c4", "c5" })
                Assert.AreEqual(StaffAssignResult.Success, _staffing.TryAdd(id));

            Assert.AreEqual(StaffAssignResult.StaffFull, _staffing.TryAdd("c6"));

            Assert.AreEqual(5, _staffing.Count);
            CollectionAssert.DoesNotContain(Ids(_roster.GetStaff()), "c6");
        }

        [Test]
        public void TryAdd_AfterRemovingOne_FreesASeat()
        {
            foreach (var id in new[] { "c1", "c2", "c3", "c4", "c5" }) _staffing.TryAdd(id);
            _staffing.Remove("c3");

            Assert.AreEqual(StaffAssignResult.Success, _staffing.TryAdd("c6"));
        }

        [Test]
        public void TryAdd_NotOwned()
        {
            Assert.AreEqual(StaffAssignResult.NotOwned, _staffing.TryAdd("x"));
            Assert.AreEqual(StaffAssignResult.NotOwned, _staffing.TryAdd("nobody"));
            CollectionAssert.IsEmpty(_roster.GetStaff());
        }

        [Test]
        public void TryAdd_AlreadyStaff_ReturnsAlreadyStaff_NotFull()
        {
            foreach (var id in new[] { "c1", "c2", "c3", "c4", "c5" }) _staffing.TryAdd(id);

            Assert.AreEqual(StaffAssignResult.AlreadyStaff, _staffing.TryAdd("c1"));
            Assert.AreEqual(5, _staffing.Count);
        }

        [Test]
        public void TryAdd_CharacterInBattleTeam_StaysInTeam()
        {
            _roster.AddToTeam("c1");

            Assert.AreEqual(StaffAssignResult.Success, _staffing.TryAdd("c1"));

            CollectionAssert.AreEqual(new[] { "c1" }, Ids(_roster.GetBattleTeam()));
            CollectionAssert.AreEqual(new[] { "c1" }, Ids(_roster.GetStaff()));
        }

        [Test]
        public void AddToTeam_AfterStaff_StaysStaff()
        {
            _staffing.TryAdd("c1");

            Assert.IsTrue(_roster.AddToTeam("c1"));

            CollectionAssert.AreEqual(new[] { "c1" }, Ids(_roster.GetStaff()));
        }

        [Test]
        public void OldSave_WithRoles_CountsEveryoneRegardlessOfRole()
        {
            // Save cũ: ba vai cho ba người; Role còn trong save nhưng không còn ý nghĩa.
            _roster.AssignStaff("c1", StaffRole.Cook);
            _roster.AssignStaff("c2", StaffRole.Server);
            _roster.AssignStaff("c3", StaffRole.Cashier);

            Assert.AreEqual(3, _staffing.Count);
            Assert.AreEqual(StaffAssignResult.Success, _staffing.TryAdd("c4"));
            Assert.AreEqual(StaffAssignResult.Success, _staffing.TryAdd("c5"));
            Assert.AreEqual(StaffAssignResult.StaffFull, _staffing.TryAdd("c6"));
        }
    }
}
