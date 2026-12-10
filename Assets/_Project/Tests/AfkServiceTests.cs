using System;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // AFK mới (spec redesign 7). Đồng hồ giả bắt đầu 12:00 UTC ngày 2026-11-10. Cấu hình mẫu: trần 12 giờ, hệ số cố định 0,3, popup từ 300 giây.
    public class AfkServiceTests
    {
        private const double MaxSeconds = 12 * 3600;
        // Cùng giá trị float với _afkFixedFactor, để tính double khớp từng bit.
        private const double Factor = 0.3f;

        private PlayerSave _save;
        private Wallet _wallet;
        private FakeClock _clock;
        private RestaurantConfig _config;
        private AfkService _afk;
        private LevelConfig _levelConfig;
        private double _rate;
        private int _persists;
        private bool _persistResult;

        [SetUp]
        public void SetUp()
        {
            _save = new PlayerSave();
            _wallet = new Wallet(_save);
            _clock = new FakeClock();
            _rate = 1;
            _persists = 0;
            _persistResult = true;
            _config = RestaurantTestData.Config();
            _levelConfig = ScriptableObject.CreateInstance<LevelConfig>();
            _afk = new AfkService(_save, _wallet, _config, _clock, () => _rate, _levelConfig, () => { _persists++; return _persistResult; });
        }

        // Giống một lần thoát app rồi mở lại sau `span`: Heartbeat lúc thoát, ApplyOfflineReport lúc mở.
        private AfkReport? Away(TimeSpan span)
        {
            _afk.Heartbeat();
            _clock.Advance(span);
            return _afk.ApplyOfflineReport();
        }

        private static TimeSpan Hours(double h) => TimeSpan.FromHours(h);

        [Test]
        public void Report_CoinsAreRateTimesElapsedTimesFixedFactor_AndGoStraightToWallet()
        {
            _rate = 2;

            var report = Away(Hours(1));

            Assert.IsTrue(report.HasValue);
            var expected = (long)Math.Floor(2 * 3600 * Factor);
            Assert.AreEqual(expected, report.Value.Coins);
            Assert.AreEqual(expected, _wallet.Get(CurrencyType.Coin), "tự cộng ví, không có bước Thu");
            Assert.AreEqual(3600, report.Value.AbsenceSeconds, 1e-6);
            Assert.IsFalse(report.Value.Capped);
            Assert.IsTrue(report.Value.Saved);
        }

        [Test]
        public void Report_IsTakenOnce()
        {
            Away(Hours(1));

            Assert.IsTrue(_afk.TakePendingReport().HasValue);
            Assert.IsNull(_afk.TakePendingReport());
        }

        [Test]
        public void Report_ConvertsCoinToPotionByAfkCoinPerPotion()
        {
            _rate = 1250 / (Factor * 3600) + 1e-9;

            var report = Away(Hours(1));

            Assert.AreEqual(1250, _wallet.Get(CurrencyType.Coin));
            Assert.AreEqual(2, _wallet.Get(CurrencyType.ExpPotion));
            Assert.AreEqual(2, report.Value.Potions);
            Assert.AreEqual(250, _save.AfkPotionRemainderCoin);
        }

        [Test]
        public void Report_KeepsPotionRemainderAcrossReports_AndSurvivesSaveAndLoad()
        {
            _rate = 1250 / (Factor * 3600) + 1e-9;
            Away(Hours(1));
            _rate = 300 / (Factor * 3600) + 1e-9;
            Away(Hours(1));

            Assert.AreEqual(3, _wallet.Get(CurrencyType.ExpPotion));
            Assert.AreEqual(50, _save.AfkPotionRemainderCoin);
            var loaded = JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(_save));
            Assert.AreEqual(50, loaded.AfkPotionRemainderCoin);
        }

        [Test]
        public void Report_SetsAfkCollectedForTheNewbieMission()
        {
            Assert.IsFalse(_save.AfkCollected);

            Away(Hours(1));

            Assert.IsTrue(_save.AfkCollected);
        }

        [Test]
        public void Heartbeat_StoresTicksAndCurrentRate()
        {
            _rate = 1.5;
            _afk.Heartbeat();
            Assert.AreEqual(_clock.UtcNow.Ticks, _save.Afk.LastActiveUtcTicks);
            Assert.AreEqual(1.5, _save.Afk.RatePerSecond);

            _clock.Advance(TimeSpan.FromMinutes(7));
            _rate = 0.25;
            _afk.Heartbeat();
            Assert.AreEqual(_clock.UtcNow.Ticks, _save.Afk.LastActiveUtcTicks);
            Assert.AreEqual(0.25, _save.Afk.RatePerSecond);
        }

        [Test]
        public void Rate_IsFrozenAtHeartbeat_NotReadAtReturn()
        {
            _rate = 1;
            _afk.Heartbeat();
            _rate = 100;
            _clock.Advance(Hours(1));

            var report = _afk.ApplyOfflineReport();

            Assert.AreEqual((long)Math.Floor(3600 * Factor), report.Value.Coins);
        }

        [Test]
        public void Absence_BelowPopupMinimum_PaysNothing_ButMovesTheAnchor()
        {
            var report = Away(TimeSpan.FromSeconds(299));

            Assert.IsNull(report);
            Assert.AreEqual(0, _wallet.Get(CurrencyType.Coin));
            Assert.AreEqual(0, _persists);
            Assert.AreEqual(_clock.UtcNow.Ticks, _save.Afk.LastActiveUtcTicks);
        }

        [Test]
        public void Absence_AtPopupMinimum_Pays()
        {
            _rate = 2;

            var report = Away(TimeSpan.FromSeconds(300));

            Assert.AreEqual((long)Math.Floor(2 * 300 * Factor), report.Value.Coins);
        }

        [Test]
        public void Cap_TwelveHours_ExtraIsLost_AndReportSaysCapped()
        {
            _rate = 1;

            var report = Away(Hours(20));

            Assert.AreEqual((long)Math.Floor(MaxSeconds * Factor), report.Value.Coins);
            Assert.IsTrue(report.Value.Capped);
            Assert.AreEqual(20 * 3600, report.Value.AbsenceSeconds, 1e-6);
        }

        [Test]
        public void Cap_ExactlyTwelveHours_IsNotCapped()
        {
            var report = Away(Hours(12));

            Assert.IsFalse(report.Value.Capped);
        }

        [Test]
        public void ClockBackwards_PaysNothing_AndResetsAnchor()
        {
            _afk.Heartbeat();
            _clock.Advance(TimeSpan.FromHours(-2));

            var report = _afk.ApplyOfflineReport();

            Assert.IsNull(report);
            Assert.AreEqual(0, _wallet.Get(CurrencyType.Coin));
            Assert.AreEqual(_clock.UtcNow.Ticks, _save.Afk.LastActiveUtcTicks);
        }

        [Test]
        public void TwoConsecutiveApplies_SecondPaysNothing()
        {
            Away(Hours(1));
            var coins = _wallet.Get(CurrencyType.Coin);

            Assert.IsNull(_afk.ApplyOfflineReport());
            Assert.AreEqual(coins, _wallet.Get(CurrencyType.Coin));
        }

        [Test]
        public void NewGame_ZeroTicks_OnlyAnchors()
        {
            _clock.Advance(Hours(5));

            Assert.IsNull(_afk.ApplyOfflineReport());
            Assert.AreEqual(_clock.UtcNow.Ticks, _save.Afk.LastActiveUtcTicks);
            Assert.AreEqual(0, _wallet.Get(CurrencyType.Coin));
        }

        [Test]
        public void ZeroRate_PaysNothing_AndStaysQuiet()
        {
            _rate = 0;

            var report = Away(Hours(12));

            Assert.IsNull(report);
            Assert.AreEqual(0, _persists);
        }

        [Test]
        public void PersistFails_CoinsStillPaid_AndReportSaysNotSaved()
        {
            _persistResult = false;

            var report = Away(Hours(1));

            Assert.IsFalse(report.Value.Saved);
            Assert.AreEqual(report.Value.Coins, _wallet.Get(CurrencyType.Coin));
            Assert.AreEqual(1, _persists);
        }

        [Test]
        public void Report_PersistsOnce()
        {
            Away(Hours(1));

            Assert.AreEqual(1, _persists);
        }

        [Test]
        public void LegacyPendingTheoretical_IsFoldedIntoTheNextReportOnce()
        {
            _rate = 0;
            _save.Afk.PendingTheoretical = 1000;

            var report = Away(Hours(1));

            Assert.AreEqual((long)Math.Floor(1000 * Factor), report.Value.Coins);
            Assert.AreEqual(0, _save.Afk.PendingTheoretical);
        }

        [Test]
        public void Rewind_MovesAnchorBack_ThenReportPays()
        {
            _rate = 1;
            _afk.Heartbeat();

            _afk.Rewind(Hours(2));
            var report = _afk.ApplyOfflineReport();

            Assert.AreEqual((long)Math.Floor(2 * 3600 * Factor), report.Value.Coins);
        }

        [Test]
        public void FixedFactor_ComesFromConfig()
        {
            TestData.Edit(_config, so => so.FindProperty("_afkFixedFactor").floatValue = 0.5f);
            _rate = 1;

            var report = Away(Hours(1));

            Assert.AreEqual(1800, report.Value.Coins);
        }
    }
}
