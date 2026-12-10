using System;
using System.Linq;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Chất lượng 9 mục (spec redesign 4). Cấu hình mẫu: mục tiêu Chuyên cần 300 giây, cửa sổ Phục vụ nhanh 20 khách, ngưỡng 0,5.
    // Giờ máy ở 12:00 ngày 2026-11-10 (hôm nay = D0); ngày d trước là D0 - d.
    public class RestaurantQualityTests
    {
        private static readonly DateTime Epoch = new DateTime(2000, 1, 1);

        private PlayerSave _save;
        private FakeClock _clock;
        private RestaurantConfig _config;
        private RestaurantQuality _quality;

        [SetUp]
        public void SetUp()
        {
            _save = new PlayerSave();
            _clock = new FakeClock();
            _config = RestaurantTestData.Config();
            _quality = new RestaurantQuality(_save, _config, _clock);
        }

        // Tính độc lập với RestaurantQuality để lỗi cách tính DayIndex không tự che.
        private static int Idx(DateTime date) => (int)(date.Date - Epoch).TotalDays;

        private int DayAgo(int days) => Idx(_clock.LocalNow.Date.AddDays(-days));

        private void SeedDay(int daysAgo, double seconds) =>
            _save.DailyPresence.Add(new DailyPresenceEntry { DayIndex = DayAgo(daysAgo), Seconds = seconds });

        private void SeedFullWeekEndingYesterday()
        {
            for (var d = 1; d <= 7; d++) SeedDay(d, 300);
        }

        // Quán có điểm nội thất đặt sẵn theo mục, đang nắng hay mưa, độ bẩn cho trước.
        private RestaurantQuality Make(Func<QualityCategory, double> placed = null, bool raining = false, double? dirt = null) =>
            new RestaurantQuality(_save, _config, _clock, placed, () => raining, dirt.HasValue ? () => dirt.Value : null);

        [Test]
        public void Today_IsNeverCounted()
        {
            _quality.RecordPresence(600);

            Assert.AreEqual(0, _quality.Attendance, 1e-9);
            Assert.AreEqual(600, _quality.TodaySeconds, 1e-9);

            _clock.Advance(TimeSpan.FromDays(1));

            Assert.AreEqual(100.0 / 7, _quality.Attendance, 1e-9);
            Assert.AreEqual(0, _quality.TodaySeconds, 1e-9);
        }

        [Test]
        public void FullYesterday_GivesOneSeventhOfAttendance()
        {
            SeedDay(1, 300);

            Assert.AreEqual(100.0 / 7, _quality.Attendance, 1e-9);
            Assert.AreEqual(1f, _quality.DayCredits[0]);
        }

        [Test]
        public void PartialDay_IsProportional_AndCappedAtOne()
        {
            SeedDay(1, 150);
            Assert.AreEqual(0.5f, _quality.DayCredits[0], 1e-6f);
            Assert.AreEqual(50.0 / 7, _quality.Attendance, 1e-9);

            _save.DailyPresence.Clear();
            SeedDay(1, 600);
            Assert.AreEqual(1f, _quality.DayCredits[0]);
            Assert.AreEqual(100.0 / 7, _quality.Attendance, 1e-9);
        }

        [Test]
        public void MissingDays_CountAsZero()
        {
            // Ngày 7 trước là ngày cuối của cửa sổ; ngày 8 trước đã ra ngoài. Mỗi ngày một mức khác nhau để sai thứ tự hay sai cửa sổ đều lệch.
            SeedDay(1, 300);
            SeedDay(3, 150);
            SeedDay(7, 300);
            SeedDay(8, 300);

            Assert.AreEqual(7, _quality.DayCredits.Count);
            CollectionAssert.AreEqual(new[] { 1f, 0f, 0.5f, 0f, 0f, 0f, 1f }, _quality.DayCredits.ToArray());
            Assert.AreEqual(100.0 * 2.5 / 7, _quality.Attendance, 1e-6);
        }

        [Test]
        public void RecordPresence_UpsertsToday_AndKeepsEightRows()
        {
            _clock.LocalNow = new DateTime(2000, 1, 5, 12, 0, 0, DateTimeKind.Local);
            _quality.RecordPresence(10);
            _quality.RecordPresence(10);
            _quality.RecordPresence(10);

            Assert.AreEqual(1, _save.DailyPresence.Count);
            Assert.AreEqual(4, _save.DailyPresence[0].DayIndex);
            Assert.AreEqual(30, _save.DailyPresence[0].Seconds, 1e-9);

            _save.DailyPresence.Clear();
            var start = new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Local);
            for (var i = 0; i < 10; i++)
            {
                _clock.LocalNow = start.AddDays(i);
                _quality.RecordPresence(1);
            }

            Assert.AreEqual(8, _save.DailyPresence.Count);
            Assert.AreEqual(Idx(start.AddDays(2)), _save.DailyPresence.Min(e => e.DayIndex));
            Assert.AreEqual(Idx(start.AddDays(9)), _save.DailyPresence.Max(e => e.DayIndex));
        }

        [Test]
        public void ClockBackwards_FutureRowsIgnoredButNotDeleted()
        {
            SeedDay(10, 300);
            SeedDay(1, 300);
            SeedDay(0, 300);
            _clock.LocalNow = _clock.LocalNow.AddDays(-3);

            // Ngày D0 - 10 là ngày thứ 7 trước của "hôm nay" mới; D0 - 1 và D0 là tương lai.
            Assert.AreEqual(100.0 / 7, _quality.Attendance, 1e-9);
            Assert.AreEqual(1f, _quality.DayCredits[6]);
            Assert.AreEqual(0f, _quality.DayCredits[0]);

            _quality.RecordPresence(5);

            Assert.AreEqual(4, _save.DailyPresence.Count);
            CollectionAssert.Contains(_save.DailyPresence.Select(e => e.DayIndex).ToList(), Idx(new DateTime(2026, 11, 10)));
            CollectionAssert.Contains(_save.DailyPresence.Select(e => e.DayIndex).ToList(), Idx(new DateTime(2026, 11, 9)));
        }

        [Test]
        public void Attendance_FullWeek_IsHundred()
        {
            SeedFullWeekEndingYesterday();

            Assert.AreEqual(100, _quality.Attendance, 1e-9);
        }

        // ---- Phục vụ nhanh: cửa sổ 20 khách gần nhất ----

        [Test]
        public void FastService_NoCustomersYet_IsHundred() => Assert.AreEqual(100, _quality.FastService, 1e-9);

        [Test]
        public void FastService_IsPercentOfCustomersWaitingUnderHalfPatience()
        {
            foreach (var ratio in new[] { 0.1, 0.4, 0.49, 0.5, 1.0 }) _quality.RecordServe(ratio);

            // 0,1 / 0,4 / 0,49 nhanh; 0,5 (không nhỏ hơn ngưỡng) và 1,0 thì không.
            Assert.AreEqual(60, _quality.FastService, 1e-9);
        }

        [Test]
        public void FastService_KeepsOnlyLastTwenty()
        {
            for (var i = 0; i < 20; i++) _quality.RecordServe(1.0);
            Assert.AreEqual(0, _quality.FastService, 1e-9);

            for (var i = 0; i < 20; i++) _quality.RecordServe(0.1);

            Assert.AreEqual(20, _save.RecentServe.Count);
            Assert.AreEqual(100, _quality.FastService, 1e-9, "20 khách chậm cũ đã trượt ra khỏi cửa sổ");
        }

        [Test]
        public void FastService_SurvivesSaveAndLoad()
        {
            _quality.RecordServe(0.1);
            _quality.RecordServe(0.9);

            var loaded = JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(_save));

            Assert.AreEqual(50, new RestaurantQuality(loaded, _config, _clock).FastService, 1e-9);
        }

        // ---- Mục tĩnh, Vệ sinh, Thời tiết xấu, điểm chung, sao ----

        [Test]
        public void StaticCategories_ComeFromPlacedPoints_ClampedToHundred()
        {
            var quality = Make(category => category == QualityCategory.Safety ? 140 : category == QualityCategory.Drinks ? 40 : 0);

            Assert.AreEqual(100, quality.Score(QualityCategory.Safety), 1e-9);
            Assert.AreEqual(40, quality.Score(QualityCategory.Drinks), 1e-9);
            Assert.AreEqual(0, quality.Score(QualityCategory.Waiting), 1e-9);
        }

        [Test]
        public void Hygiene_IsHundredMinusDirt_ClampedAtZero()
        {
            Assert.AreEqual(80, Make().Score(QualityCategory.Hygiene), 1e-9, "độ bẩn khởi đầu 20");
            Assert.AreEqual(65, Make(dirt: 35).Score(QualityCategory.Hygiene), 1e-9);
            Assert.AreEqual(0, Make(dirt: 130).Score(QualityCategory.Hygiene), 1e-9);
        }

        [Test]
        public void Total_IsAverageOfEightCategories_WhenClear()
        {
            SeedFullWeekEndingYesterday();
            for (var i = 0; i < 4; i++) _quality.RecordServe(0.1);
            var quality = Make(category => category == QualityCategory.Decor ? 60 : category == QualityCategory.Drinks ? 40 : 0, dirt: 20);

            // Chuyên cần 100 + Nhanh 100 + Vệ sinh 80 + Trang trí 60 + Nước 40 = 380 trên 8 mục (Thời tiết xấu bị bỏ khỏi mẫu số).
            Assert.AreEqual(380.0 / 8, quality.Total, 1e-9);
            Assert.IsFalse(quality.Applies(QualityCategory.BadWeather));
        }

        [Test]
        public void Total_BadWeatherJoinsTheDenominatorWhenRaining()
        {
            SeedFullWeekEndingYesterday();
            var placed = new Func<QualityCategory, double>(c => c == QualityCategory.BadWeather ? 50 : 0);
            var clear = Make(placed, raining: false, dirt: 0);
            var rain = Make(placed, raining: true, dirt: 0);

            // Nắng: (100 + 100 + 100) / 8. Mưa: (100 + 100 + 100 + 50) / 9.
            Assert.AreEqual(300.0 / 8, clear.Total, 1e-9);
            Assert.AreEqual(350.0 / 9, rain.Total, 1e-9);
            Assert.IsTrue(rain.Applies(QualityCategory.BadWeather));
        }

        [Test]
        public void Total_StaysWithinZeroAndHundred()
        {
            _quality.RecordServe(1.0);
            Assert.AreEqual(0, Make(dirt: 100).Total, 1e-9, "mọi mục áp dụng đều 0");

            SeedFullWeekEndingYesterday();
            _save.RecentServe.Clear();
            Assert.AreEqual(100, Make(category => 100, dirt: 0).Total, 1e-9);
        }

        [Test]
        public void Stars_IsFloorOfTotalOverTwenty()
        {
            Assert.AreEqual(4, StarsFor(99.9));
            Assert.AreEqual(5, StarsFor(100));
            Assert.AreEqual(1, StarsFor(20));
            Assert.AreEqual(0, StarsFor(19.99));
        }

        private static int StarsFor(double total)
        {
            var scores = Enumerable.Repeat(total, QualityScore.CategoryCount).ToArray();
            return new QualityScore(scores, false).Stars;
        }

        [Test]
        public void Total_MatchesSnapshotTotal()
        {
            SeedDay(1, 150);
            _quality.RecordServe(0.9);
            var quality = Make(category => 10 * (int)category, raining: true, dirt: 30);

            Assert.AreEqual(quality.Snapshot().Total, quality.Total, 1e-9);
            Assert.AreEqual(quality.Snapshot().Stars, quality.Stars);
        }

        [Test]
        public void Effect_FollowsTotalThroughTheConfigTiers()
        {
            RestaurantTestData.SetTiers(_config, RestaurantTestData.SpecTiers());
            var quality = Make(category => 100, dirt: 0);
            SeedFullWeekEndingYesterday();

            Assert.AreEqual(0.7, quality.Effect.ArrivalInterval, 1e-6);
            Assert.AreEqual(1.3, quality.Effect.Patience, 1e-6);
        }

        [Test]
        public void Presence_RespectsLocalMidnight()
        {
            _clock.UtcNow = new DateTime(2026, 11, 10, 12, 0, 0, DateTimeKind.Utc);
            _clock.LocalNow = new DateTime(2026, 11, 10, 23, 59, 0, DateTimeKind.Local);
            _quality.RecordPresence(10);
            _clock.LocalNow = new DateTime(2026, 11, 11, 0, 1, 0, DateTimeKind.Local);
            _quality.RecordPresence(20);

            Assert.AreEqual(2, _save.DailyPresence.Count);
            Assert.AreEqual(10, _save.DailyPresence.Single(e => e.DayIndex == Idx(new DateTime(2026, 11, 10))).Seconds, 1e-9);
            Assert.AreEqual(20, _save.DailyPresence.Single(e => e.DayIndex == Idx(new DateTime(2026, 11, 11))).Seconds, 1e-9);
        }
    }
}
