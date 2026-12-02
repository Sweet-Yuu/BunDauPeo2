using System;
using System.IO;
using BunDauPeo.Boot;
using BunDauPeo.Core;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Luật đổi tên: lần đầu miễn phí, sau đó cách 30 ngày (chỉ chặn ở máy, spec Việc 9).
    public class NameChangeRuleTests
    {
        private static readonly long Day = TimeSpan.TicksPerDay;
        private static readonly long T0 = new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc).Ticks;

        [Test]
        public void FirstChange_IsFree()
        {
            Assert.AreEqual(0, NameChangeRule.DaysLeft(0, T0));
            Assert.IsTrue(NameChangeRule.CanChange(0, T0));
        }

        [Test]
        public void After29Days_Locked_After30Days_Open()
        {
            Assert.AreEqual(1, NameChangeRule.DaysLeft(T0, T0 + 29 * Day));
            Assert.IsFalse(NameChangeRule.CanChange(T0, T0 + 29 * Day));
            Assert.AreEqual(0, NameChangeRule.DaysLeft(T0, T0 + 30 * Day));
            Assert.IsTrue(NameChangeRule.CanChange(T0, T0 + 30 * Day));
        }

        [Test]
        public void DaysLeft_RoundsUp()
        {
            Assert.AreEqual(30, NameChangeRule.DaysLeft(T0, T0));
            Assert.AreEqual(30, NameChangeRule.DaysLeft(T0, T0 + 1));
            Assert.AreEqual(1, NameChangeRule.DaysLeft(T0, T0 + 30 * Day - 1));
        }

        [Test]
        public void MarkInTheFuture_LocksFull30Days()
        {
            Assert.AreEqual(30, NameChangeRule.DaysLeft(T0 + 5 * Day, T0));
            Assert.IsFalse(NameChangeRule.CanChange(T0 + 5 * Day, T0));
        }

        // ---- GameSession.RenamePlayer + PlayerProfile ----

        private string _dir, _path;
        private BunDauPeo.Characters.CharacterCatalog _catalog;
        private NewGameConfig _config;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(_dir);
            _path = Path.Combine(_dir, "save.json");
            var a = TestData.Character("a");
            _catalog = TestData.Catalog(a);
            _config = TestData.Config(new[] { new CurrencyAmount(CurrencyType.Coin, 500) }, a);
        }

        [TearDown]
        public void TearDown()
        {
            GameLanguage.Current = Language.Vi; // ResetToDefaults đặt tiếng Anh; trả lại cho test sau

            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private GameSession Open() => new GameSession(new SaveService(_path), _catalog, _config);

        [Test]
        public void Rename_FirstFree_ThenLocked_ThenOpenAfter30Days_AndSurvivesReopen()
        {
            var s = Open();
            Assert.AreEqual(0, s.Save.NameChangedUtcTicks, "game mới: chưa có mốc");
            Assert.AreEqual(RenameResult.Ok, s.RenamePlayer("An", T0));
            Assert.AreEqual(T0, s.Save.NameChangedUtcTicks);

            Assert.AreEqual(RenameResult.Locked, s.RenamePlayer("Bo", T0 + 29 * Day));
            Assert.AreEqual("An", s.Save.PlayerName, "bị khoá thì giữ tên cũ");
            Assert.AreEqual(T0, s.Save.NameChangedUtcTicks, "bị khoá thì không dời mốc");
            Assert.AreEqual(1, s.NameDaysLeft(T0 + 29 * Day));

            var reopened = Open();
            Assert.AreEqual("An", reopened.Save.PlayerName);
            Assert.AreEqual(T0, reopened.Save.NameChangedUtcTicks, "mốc đã ghi xuống đĩa");

            Assert.AreEqual(RenameResult.Ok, s.RenamePlayer("Bo", T0 + 30 * Day));
            Assert.AreEqual("Bo", s.Save.PlayerName);
            Assert.AreEqual(T0 + 30 * Day, s.Save.NameChangedUtcTicks);
        }

        [Test]
        public void Rename_SameNameOrEmpty_NoMark_NoLock()
        {
            var s = Open();
            Assert.AreEqual(RenameResult.Empty, s.RenamePlayer("  ", T0));
            Assert.AreEqual(RenameResult.Empty, s.RenamePlayer(null, T0));
            Assert.AreEqual(0, s.Save.NameChangedUtcTicks);
            Assert.AreEqual(RenameResult.Ok, s.RenamePlayer("An", T0));
            Assert.AreEqual(RenameResult.Ok, s.RenamePlayer("An", T0 + Day), "cùng tên: không tính là đổi");
            Assert.AreEqual(T0, s.Save.NameChangedUtcTicks, "cùng tên: không dời mốc");
            Assert.AreEqual(RenameResult.Empty, s.RenamePlayer("", T0 + Day));
            Assert.AreEqual("An", s.Save.PlayerName, "rỗng: giữ tên cũ");
        }

        [Test]
        public void Rename_ClockGoesBackwards_StaysLocked()
        {
            var s = Open();
            s.RenamePlayer("An", T0);
            Assert.AreEqual(RenameResult.Locked, s.RenamePlayer("Bo", T0 - 100 * Day), "giờ lùi không mở khoá");
            Assert.AreEqual(30, s.NameDaysLeft(T0 - 100 * Day));
        }

        [Test]
        public void OldSave_WithNameButNoMark_GetsOneFreeChange()
        {
            File.WriteAllText(_path, "{\"Version\":1,\"PlayerName\":\"Cu\"}");
            var s = Open();
            Assert.AreEqual(0, s.Save.NameChangedUtcTicks);
            Assert.AreEqual(0, s.NameDaysLeft(T0));
            Assert.AreEqual(RenameResult.Ok, s.RenamePlayer("Moi", T0));
            Assert.AreEqual(RenameResult.Locked, s.RenamePlayer("Nua", T0 + Day));
        }

        [Test]
        public void Reset_ClearsMark_InMemoryAndOnDisk()
        {
            var s = Open();
            s.RenamePlayer("An", T0);
            Assert.IsTrue(s.ResetToDefaults());
            Assert.AreEqual(0, s.Save.NameChangedUtcTicks);
            Assert.AreEqual(0, Open().Save.NameChangedUtcTicks, "file sau Reset cũng 0");
            Assert.AreEqual(RenameResult.Ok, s.RenamePlayer("Bo", T0 + Day), "Reset xong đổi lại được");
        }

        [Test]
        public void Rename_SaveFails_KeepsValueInMemory_AndReportsSaveFailed()
        {
            var s = Open();
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            try
            {
                using (new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    Assert.AreEqual(RenameResult.SaveFailed, s.RenamePlayer("An", T0));
                }
            }
            finally { UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false; }
            Assert.AreEqual("An", s.Save.PlayerName);
            Assert.AreEqual(T0, s.Save.NameChangedUtcTicks);
        }

        [Test]
        public void Mark_SurvivesUploadJson()
        {
            var save = new PlayerSave { NameChangedUtcTicks = T0 };
            Assert.AreEqual(T0, JsonUtility.FromJson<PlayerSave>(ServerStateApplier.ToUploadJson(save)).NameChangedUtcTicks);
        }

        [Test]
        public void Profile_TryRename_RaisesChanged_AndUsesNormalizedName()
        {
            var s = Open();
            var now = T0;
            var p = new PlayerProfile(() => s.Save.PlayerName, () => s.Save.AvatarCharacterId, s.SetPlayerName, s.SetAvatar,
                n => s.RenamePlayer(n, now), () => s.NameDaysLeft(now));
            var changed = 0;
            p.Changed += () => changed++;

            Assert.AreEqual(0, p.NameDaysLeft);
            Assert.AreEqual(RenameResult.Ok, p.TryRename("  An\n"));
            Assert.AreEqual("An", p.Name, "UI chuẩn hoá bằng PlayerNameRule trước khi gọi");
            Assert.AreEqual(1, changed);
            Assert.AreEqual(RenameResult.Empty, p.TryRename("\n\t"));
            now = T0 + 10 * Day;
            Assert.AreEqual(20, p.NameDaysLeft);
            Assert.AreEqual(RenameResult.Locked, p.TryRename("Bo"));
            Assert.AreEqual(RenameResult.Ok, p.TryRename("An"), "cùng tên vẫn Ok khi đang khoá");
            Assert.AreEqual(PlayerNameRule.Normalize("0123456789abcdef"), "0123456789ab");
        }
    }
}
