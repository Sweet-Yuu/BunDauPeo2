using System;
using System.Linq;
using System.Text.RegularExpressions;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BunDauPeo.Tests
{
    public class RosterTests
    {
        private static Roster Owning(PlayerSave save, params string[] ids)
        {
            var roster = new Roster(save, TestData.Catalog(ids.Concat(new[] { "x" }).Distinct().Select(id => TestData.Character(id)).ToArray()));
            foreach (var id in ids) roster.Add(id);
            return roster;
        }

        [Test]
        public void CastCount_MatchesGetCast_IgnoringUnknownAndUnownedIds()
        {
            var save = new PlayerSave();
            var roster = Owning(save, "a", "b");
            roster.AddToCast("a");
            roster.AddToCast("b");
            save.RestaurantCast.Add("ghost");
            save.RestaurantCast.Add("x");

            Assert.AreEqual(2, roster.CastCount(5));
            Assert.AreEqual(roster.GetCast(5).Count, roster.CastCount(5));
        }

        [Test]
        public void GetCast_CutsAtMax_KeepsOwnedCharacters()
        {
            var save = new PlayerSave();
            var roster = Owning(save, "a", "b", "c", "d");
            foreach (var id in new[] { "a", "b", "c", "d" }) roster.AddToCast(id);

            CollectionAssert.AreEqual(new[] { "a", "b" }, roster.GetCast(2).Select(c => c.Id).ToArray());
            Assert.AreEqual(2, roster.CastCount(2));
            Assert.AreEqual(4, roster.GetOwned().Count, "cắt cast không làm mất nhân vật");
        }

        // Chưa từng chọn (save cũ Staff rỗng hoặc game mới): tự lấy tối đa max nhân vật sở hữu đầu tiên theo thứ tự nhận.
        [Test]
        public void GetCast_NeverCustomized_TakesFirstOwnedInReceiveOrder()
        {
            var save = new PlayerSave();
            var roster = Owning(save, "a", "b", "c", "d", "e", "f", "g");

            CollectionAssert.AreEqual(new[] { "a", "b", "c", "d", "e" }, roster.GetCast(5).Select(c => c.Id).ToArray());
            Assert.IsFalse(save.RestaurantCastCustomized);
        }

        [Test]
        public void GetCast_Customized_EmptyMeansNobody()
        {
            var save = new PlayerSave();
            var roster = Owning(save, "a", "b");
            roster.SetCast(new string[0]);

            Assert.AreEqual(0, roster.GetCast(5).Count);
            Assert.IsTrue(save.RestaurantCastCustomized);
        }

        [Test]
        public void SetCast_DropsUnownedUnknownAndDuplicates_RaisesChanged()
        {
            var save = new PlayerSave();
            var roster = Owning(save, "a", "b");
            var raised = 0;
            roster.Changed += () => raised++;

            roster.SetCast(new[] { "b", "x", "ghost", "b", "a" });

            CollectionAssert.AreEqual(new[] { "b", "a" }, save.RestaurantCast);
            Assert.AreEqual(1, raised);
        }

        // Di trú một lần: save cũ có Staff → RestaurantCast theo thứ tự cũ, Customized, Staff rỗng; id lạ được giữ.
        [Test]
        public void Migration_OldSaveWithStaff_CopiesToCast_ClearsStaff_KeepsUnknownIds()
        {
            var save = JsonUtility.FromJson<PlayerSave>(
                "{\"OwnedCharacterIds\":[\"a\",\"b\",\"c\"],\"Staff\":[{\"CharacterId\":\"c\",\"Role\":1},{\"CharacterId\":\"ghost\",\"Role\":0},{\"CharacterId\":\"a\",\"Role\":2}]}");
            LogAssert.Expect(LogType.Warning, new Regex("ghost"));
            var roster = new Roster(save, TestData.Catalog(TestData.Character("a"), TestData.Character("b"), TestData.Character("c")));

            CollectionAssert.AreEqual(new[] { "c", "ghost", "a" }, save.RestaurantCast);
            Assert.IsTrue(save.RestaurantCastCustomized);
            Assert.AreEqual(0, save.Staff.Count);
            CollectionAssert.AreEqual(new[] { "c", "a" }, roster.GetCast(5).Select(d => d.Id).ToArray(), "id lạ giữ trong save nhưng không hiện");

            LogAssert.Expect(LogType.Warning, new Regex("ghost"));
            var again = new Roster(save, TestData.Catalog(TestData.Character("a"), TestData.Character("b"), TestData.Character("c")));
            CollectionAssert.AreEqual(new[] { "c", "ghost", "a" }, save.RestaurantCast, "chạy lần hai không đổi gì");
            Assert.IsNotNull(again);
        }

        [Test]
        public void Migration_OldSaveWithoutStaff_StaysNotCustomized()
        {
            var save = JsonUtility.FromJson<PlayerSave>("{\"OwnedCharacterIds\":[\"a\",\"b\"]}");
            var roster = new Roster(save, TestData.Catalog(TestData.Character("a"), TestData.Character("b")));

            Assert.IsFalse(save.RestaurantCastCustomized);
            CollectionAssert.AreEqual(new[] { "a", "b" }, roster.GetCast(5).Select(d => d.Id).ToArray());
        }

        // D-005: Reset ghi đè bằng save mới; cast và cờ về mặc định.
        [Test]
        public void Reset_OverwritingSave_ClearsCastAndCustomized()
        {
            var save = new PlayerSave();
            var roster = Owning(save, "a");
            roster.AddToCast("a");

            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new PlayerSave()), save);

            Assert.AreEqual(0, save.RestaurantCast.Count);
            Assert.IsFalse(save.RestaurantCastCustomized);
        }

        private CharacterCatalog _catalog;
        private PlayerSave _save;
        private Roster _roster;

        [SetUp]
        public void SetUp()
        {
            _catalog = TestData.Catalog(Enumerable.Range(0, 7).Select(i => TestData.Character("c" + i)).ToArray());
            _save = new PlayerSave();
            _roster = new Roster(_save, _catalog);
            for (var i = 0; i < 7; i++) _roster.Add("c" + i);
        }

        [Test]
        public void Add_Duplicate_ReturnsFalse() => Assert.IsFalse(_roster.Add("c0"));

        [Test]
        public void Add_NotInCatalog_ReturnsFalse() => Assert.IsFalse(_roster.Add("ghost"));

        [Test]
        public void AddToTeam_NotOwned_ReturnsFalse()
        {
            var roster = new Roster(new PlayerSave(), _catalog);
            Assert.IsFalse(roster.AddToTeam("c0"));
        }

        [Test]
        public void AddToTeam_KeepsCast()
        {
            _roster.AddToCast("c0");
            Assert.IsTrue(_roster.AddToTeam("c0"));
            Assert.AreEqual("c0", _roster.GetCast(int.MaxValue)[0].Id);
            Assert.AreEqual("c0", _roster.GetBattleTeam()[0].Id);
        }

        [Test]
        public void AddToCast_KeepsTeam()
        {
            _roster.AddToTeam("c0");
            Assert.IsTrue(_roster.AddToCast("c0"));
            Assert.AreEqual("c0", _roster.GetBattleTeam()[0].Id);
            Assert.AreEqual("c0", _roster.GetCast(int.MaxValue)[0].Id);
        }

        [Test]
        public void GetCast_ReturnsEveryoneInChosenOrder()
        {
            _roster.AddToCast("c1");
            _roster.AddToCast("c0");
            _roster.AddToCast("c2");

            CollectionAssert.AreEqual(new[] { "c1", "c0", "c2" }, _roster.GetCast(int.MaxValue).Select(c => c.Id).ToArray());
        }

        [Test]
        public void AddToTeam_Full_RejectedAndStaysAtRestaurant()
        {
            for (var i = 1; i <= 5; i++) _roster.AddToTeam("c" + i);
            _roster.AddToCast("c0");
            Assert.IsFalse(_roster.AddToTeam("c0"));
            Assert.AreEqual(5, _roster.GetBattleTeam().Count);
            Assert.AreEqual("c0", _roster.GetCast(int.MaxValue)[0].Id);
        }

        [Test]
        public void AddToTeam_AlreadyInTeam_ReturnsFalse()
        {
            _roster.AddToTeam("c0");
            Assert.IsFalse(_roster.AddToTeam("c0"));
            Assert.AreEqual(1, _roster.GetBattleTeam().Count);
        }

        [Test]
        public void AddToCast_Duplicate_ReturnsFalse_WithoutChanged()
        {
            _roster.AddToCast("c0");
            var raised = 0;
            _roster.Changed += () => raised++;
            Assert.IsFalse(_roster.AddToCast("c0"));
            Assert.AreEqual(0, raised);
            Assert.AreEqual(1, _roster.GetCast(int.MaxValue).Count);
        }

        [Test]
        public void UnknownId_SkippedInLists_ButKeptInSave()
        {
            var save = new PlayerSave();
            save.OwnedCharacterIds.Add("ghost");
            save.BattleTeam.Add("ghost");
            var roster = new Roster(save, _catalog);
            CollectionAssert.IsEmpty(roster.GetOwned());
            CollectionAssert.IsEmpty(roster.GetBattleTeam());
            Assert.Contains("ghost", save.OwnedCharacterIds);
            Assert.Contains("ghost", save.BattleTeam);
        }

        [Test]
        public void OwnedGhost_CannotJoinTeam()
        {
            var save = new PlayerSave();
            save.OwnedCharacterIds.Add("ghost");
            Assert.IsFalse(new Roster(save, _catalog).AddToTeam("ghost"));
        }

        [Test]
        public void Changed_HandlerThrows_ChangeStillApplies_AndLaterHandlersRun()
        {
            var raised = 0;
            _roster.Changed += () => throw new InvalidOperationException("boom");
            _roster.Changed += () => raised++;
            LogAssert.Expect(LogType.Exception, new Regex("boom"));
            Assert.IsTrue(_roster.AddToTeam("c0"));
            Assert.AreEqual(1, _roster.GetBattleTeam().Count);
            Assert.AreEqual(1, raised);
        }

        [Test]
        public void Changed_RaisedOnRealChangeOnly()
        {
            var raised = 0;
            _roster.Changed += () => raised++;
            _roster.AddToTeam("c0");
            _roster.RemoveFromTeam("c0");
            _roster.RemoveFromTeam("c0");
            Assert.AreEqual(2, raised);
        }

        [Test]
        public void AddFragments_Owned_AddsAndRaisesChanged()
        {
            var raised = 0;
            _roster.Changed += () => raised++;
            Assert.IsTrue(_roster.AddFragments("c0", 2));
            Assert.AreEqual(2, _roster.GetFragments("c0"));
            Assert.AreEqual(1, raised);
        }

        [Test]
        public void AddFragments_Accumulates()
        {
            _roster.AddFragments("c0", 2);
            _roster.AddFragments("c0", 3);
            Assert.AreEqual(5, _roster.GetFragments("c0"));
            Assert.AreEqual(1, _save.Fragments.Count);
        }

        [Test]
        public void AddFragments_NotOwned_ReturnsFalse_AndChangesNothing()
        {
            var roster = new Roster(new PlayerSave(), _catalog);
            var raised = 0;
            roster.Changed += () => raised++;
            Assert.IsFalse(roster.AddFragments("c0", 1));
            Assert.AreEqual(0, roster.GetFragments("c0"));
            Assert.AreEqual(0, raised);
        }

        [Test]
        public void AddFragments_UnknownId_ReturnsFalse()
        {
            var save = new PlayerSave();
            save.OwnedCharacterIds.Add("ghost");
            LogAssert.Expect(LogType.Warning, new Regex("ghost"));
            var roster = new Roster(save, _catalog);
            Assert.IsFalse(roster.AddFragments("ghost", 1));
            Assert.IsEmpty(save.Fragments);
        }

        [Test]
        public void AddFragments_NonPositive_ReturnsFalse_WithoutChanged()
        {
            var raised = 0;
            _roster.Changed += () => raised++;
            Assert.IsFalse(_roster.AddFragments("c0", 0));
            Assert.IsFalse(_roster.AddFragments("c0", -1));
            Assert.AreEqual(0, _roster.GetFragments("c0"));
            Assert.AreEqual(0, raised);
        }

        [Test]
        public void AddFragments_Overflow_ClampsAtMax()
        {
            _roster.AddFragments("c0", long.MaxValue);
            _roster.AddFragments("c0", 5);
            Assert.AreEqual(long.MaxValue, _roster.GetFragments("c0"));
        }

        [Test]
        public void SpendFragments_Enough_SubtractsAndRaisesChanged()
        {
            _roster.AddFragments("c0", 5);
            var raised = 0;
            _roster.Changed += () => raised++;
            Assert.IsTrue(_roster.SpendFragments("c0", 2));
            Assert.AreEqual(3, _roster.GetFragments("c0"));
            Assert.AreEqual(1, raised);

            // Biên: tiêu đúng hết số đang có vẫn được.
            Assert.IsTrue(_roster.SpendFragments("c0", 3));
            Assert.AreEqual(0, _roster.GetFragments("c0"));
        }

        [Test]
        public void SpendFragments_InvalidOrShort_ChangesNothing()
        {
            _roster.AddFragments("c0", 5);
            var raised = 0;
            _roster.Changed += () => raised++;
            Assert.IsFalse(_roster.SpendFragments("c0", 0));
            Assert.IsFalse(_roster.SpendFragments("c0", -1));
            Assert.IsFalse(_roster.SpendFragments(null, 1));
            Assert.IsFalse(_roster.SpendFragments("c0", 6));
            Assert.AreEqual(5, _roster.GetFragments("c0"));
            Assert.AreEqual(0, raised);
        }

        [Test]
        public void GetFragments_NoEntry_ReturnsZero()
        {
            Assert.AreEqual(0, _roster.GetFragments("c0"));
            Assert.AreEqual(0, _roster.GetFragments(null));
        }

        [Test]
        public void Fragments_AreStoredInSave()
        {
            _roster.AddFragments("c0", 4);
            Assert.AreEqual(4, new Roster(_save, _catalog).GetFragments("c0"));
        }

        // N1 (D-005): ảnh chụp đội chụp trước Reset; sau Reset save là game mới, nên Huỷ không được ghi lại id không còn sở hữu.
        [Test]
        public void RestoreTeam_AfterSaveOverwritten_DropsIdsNoLongerOwned()
        {
            _roster.AddToTeam("c0");
            _roster.AddToTeam("c1");
            _roster.AddToCast("c2");
            _roster.AddToCast("c3");
            var snapshot = _roster.SnapshotTeam();

            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new PlayerSave()), _save);
            _roster.Add("c0");
            _roster.Add("c2");
            _roster.RestoreTeam(snapshot);

            CollectionAssert.AreEqual(new[] { "c0" }, _save.BattleTeam, "c1 is no longer owned");
            Assert.IsFalse(_roster.IsOwned("c1"));
        }

        [Test]
        public void RestoreTeam_NothingChanged_DoesNotRaiseChanged()
        {
            _roster.AddToTeam("c0");
            _roster.AddToCast("c1");
            var snapshot = _roster.SnapshotTeam();
            var raised = 0;
            _roster.Changed += () => raised++;

            _roster.RestoreTeam(snapshot);
            Assert.AreEqual(0, raised, "same team as the snapshot");

            _roster.AddToTeam("c2");
            raised = 0;
            _roster.RestoreTeam(snapshot);
            Assert.AreEqual(1, raised, "a real change is announced exactly once");
            CollectionAssert.AreEqual(new[] { "c0" }, _save.BattleTeam);
        }
    }
}
