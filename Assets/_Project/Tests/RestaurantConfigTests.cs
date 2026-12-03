using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEditor;

namespace BunDauPeo.Tests
{
    public class RestaurantConfigTests
    {
        private static RestaurantConfig Edited(System.Action<SerializedObject> set)
        {
            var config = RestaurantTestData.Config();
            TestData.Edit(config, set);
            return config;
        }

        private static void SetNumber(SerializedObject so, string field, double value)
        {
            var property = so.FindProperty(field);
            Assert.IsNotNull(property, field);
            if (property.propertyType == SerializedPropertyType.Integer) property.intValue = (int)value;
            else property.floatValue = (float)value;
        }

        // "_baseTables" -> "BaseTables": lỗi bắt đầu bằng tên property.
        private static string Pascal(string field) => char.ToUpperInvariant(field[1]) + field.Substring(2);

        private static void AssertReports(List<string> errors, string fragment) =>
            Assert.IsTrue(errors.Exists(e => e.Contains(fragment)), $"expected an error containing '{fragment}', got: {string.Join(" | ", errors)}");

        [Test]
        public void Validate_SampleConfig_NoErrors() => CollectionAssert.IsEmpty(RestaurantTestData.Config().Validate());

        [TestCase("_dishes", false, "Dishes: must not be empty")]
        [TestCase("_dishes", true, "Dishes[0]: missing reference")]
        [TestCase("_customers", false, "Customers: must not be empty")]
        [TestCase("_incidents", false, "Incidents: must not be empty")]
        public void Validate_EmptyOrNullList_Reported(string field, bool nullElement, string expected)
        {
            var config = RestaurantTestData.Config();
            RestaurantTestData.SetList(config, field, nullElement ? new UnityEngine.Object[] { null } : new UnityEngine.Object[0]);
            AssertReports(config.Validate(), expected);
        }

        [TestCase("_basePrice", "BasePrice")]
        [TestCase("_cookSeconds", "CookSeconds")]
        public void Validate_NonPositiveDishValue_Reported(string field, string expected)
        {
            var dish = RestaurantTestData.Dish();
            TestData.Edit(dish, so => SetNumber(so, field, 0));
            var config = RestaurantTestData.Config();
            RestaurantTestData.SetList(config, "_dishes", dish);
            AssertReports(config.Validate(), $"Dishes[0].{expected}");
        }

        [TestCase("_spawnWeight", "SpawnWeight")]
        [TestCase("_patienceSeconds", "PatienceSeconds")]
        [TestCase("_payMultiplier", "PayMultiplier")]
        public void Validate_NonPositiveCustomerValue_Reported(string field, string expected)
        {
            var customer = RestaurantTestData.Customer();
            TestData.Edit(customer, so => SetNumber(so, field, 0));
            var config = RestaurantTestData.Config();
            RestaurantTestData.SetList(config, "_customers", customer);
            AssertReports(config.Validate(), $"Customers[0].{expected}");
        }

        [TestCase("_baseArrivalInterval")]
        [TestCase("_serveSeconds")]
        [TestCase("_eatSeconds")]
        [TestCase("_cashierSeconds")]
        [TestCase("_baseTables")]
        [TestCase("_baseCookSlots")]
        public void Validate_NonPositiveBaseValue_Reported(string field) =>
            AssertReports(Edited(so => SetNumber(so, field, 0)).Validate(), $"{Pascal(field)}: must be > 0");

        // Review: 0 ở các field này vẫn qua Validate cũ nhưng làm chất lượng NaN (daily goal), mọi khách bỏ về (hàng chờ) hoặc popup mất số giây vắng (ngưỡng popup).
        [Test]
        public void Validate_DailyGoalWaitingLineAndPopupMin_Reported()
        {
            foreach (var (field, bad, expected) in new[]
                     {
                         ("_dailyGoalSeconds", 0.0, "DailyGoalSeconds: must be > 0"),
                         ("_dailyGoalSeconds", -5.0, "DailyGoalSeconds: must be > 0"),
                         ("_afkPopupMinSeconds", 0.0, "AfkPopupMinSeconds: must be > 0"),
                         ("_maxWaitingLine", 0.0, "MaxWaitingLine: must be >= 1"),
                     })
            {
                var errors = Edited(so => SetNumber(so, field, bad)).Validate();
                Assert.IsTrue(errors.Exists(e => e.Contains(expected)), $"{field} = {bad}: expected '{expected}', got: {string.Join(" | ", errors)}");
            }
        }

        [Test]
        public void Config_Defaults_AreValid()
        {
            var config = RestaurantTestData.Config();
            Assert.AreEqual((40f, 40f, 20f), (config.AttendanceMax, config.IncidentMax, config.DecorMax));
            Assert.AreEqual(100f, config.AttendanceMax + config.IncidentMax + config.DecorMax);
            CollectionAssert.IsEmpty(config.Validate());
        }

        [Test]
        public void Config_Validate_RejectsQualityNotSummingTo100()
        {
            AssertReports(Edited(so => SetNumber(so, "_incidentMax", 30)).Validate(), "AttendanceMax + IncidentMax + DecorMax");
            AssertReports(Edited(so => SetNumber(so, "_decorMax", 0)).Validate(), "AttendanceMax + IncidentMax + DecorMax");
            // Cấu hình cũ 50/50 cùng DecorMax 20 (tổng 120) là lỗi: L-016 tắt cả quán.
            AssertReports(Edited(so =>
            {
                SetNumber(so, "_attendanceMax", 50);
                SetNumber(so, "_incidentMax", 50);
            }).Validate(), "must add up to 100");
        }

        [Test]
        public void Validate_FurnitureCatalogMissingOrIncomplete_Reported()
        {
            var config = RestaurantTestData.Config();
            TestData.SetRef(config, "_furniture", null);
            AssertReports(config.Validate(), "Furniture: missing catalog");

            var noKitchen = RestaurantTestData.Config();
            RestaurantTestData.SetList(noKitchen.Furniture, "_items", RestaurantTestData.Furniture("table", FurnitureKind.Table, 2, 1));
            AssertReports(noKitchen.Validate(), "no Kitchen definition");
        }

        [Test]
        public void Validate_FurnitureDefinitionBad_Reported()
        {
            var config = RestaurantTestData.Config();
            config.Furniture.TryGet("plant", out var plant);
            TestData.Edit(plant, so => so.FindProperty("_width").intValue = FurnitureLayout.Size + 1);
            AssertReports(config.Validate(), "Width");
        }

        // Asset thật (L-047): GetOrCreateAsset không vá asset đã có, nên ProjectSetup.Run phải chuyển 50/50 và gán catalog.
        [Test]
        public void RestaurantConfigAsset_QualityPartsSumTo100_AndCatalogAssigned()
        {
            var config = UnityEditor.AssetDatabase.LoadAssetAtPath<RestaurantConfig>(BunDauPeo.EditorTools.ProjectSetup.RestaurantConfigPath);
            Assert.IsNotNull(config);
            Assert.AreEqual(100f, config.AttendanceMax + config.IncidentMax + config.DecorMax, 1e-4f);
            Assert.IsNotNull(config.Furniture, "FurnitureCatalog is assigned");
            CollectionAssert.IsEmpty(config.Validate());
        }

        [TestCase(-0.1, 0.5, "AfkFactorMin: must be >= 0")]
        [TestCase(0.6, 0.5, "AfkFactorMin: must be <= AfkFactorMax")]
        [TestCase(0.1, 1.0, "AfkFactorMax: must be < 1")]
        public void Validate_AfkFactor_Reported(double min, double max, string expected) =>
            AssertReports(Edited(so =>
            {
                SetNumber(so, "_afkFactorMin", min);
                SetNumber(so, "_afkFactorMax", max);
            }).Validate(), expected);

        [Test]
        public void Validate_AfkMaxHoursNonPositive_Reported() =>
            AssertReports(Edited(so => SetNumber(so, "_afkMaxHours", 0)).Validate(), "AfkMaxHours");

        [TestCase("_incidentSpawnMin", 130, "IncidentSpawnMin: must be <= IncidentSpawnMax")]
        [TestCase("_incidentFastSeconds", 20, "IncidentFastSeconds: must be < IncidentLateSeconds")]
        public void Validate_IncidentTimes_Reported(string field, double value, string expected) =>
            AssertReports(Edited(so => SetNumber(so, field, value)).Validate(), expected);

        // Tự xử lý sự cố phải nhanh hơn ngưỡng "kịp" (8 giây) thì mới tính là kịp; MaxStaff phải dương.
        [TestCase("_incidentAutoSeconds", 8, "IncidentAutoSeconds")]
        [TestCase("_incidentAutoSeconds", 0, "IncidentAutoSeconds")]
        [TestCase("_maxStaff", 0, "MaxStaff")]
        public void Validate_StaffAutoRules_Reported(string field, double value, string expected) =>
            AssertReports(Edited(so => SetNumber(so, field, value)).Validate(), expected);

        [Test]
        public void Defaults_StaffAutoRules_AreValid()
        {
            var config = RestaurantTestData.Config();
            Assert.AreEqual(5, config.MaxStaff);
            Assert.Less(config.IncidentAutoSeconds, config.IncidentFastSeconds);
            CollectionAssert.IsEmpty(config.Validate());
        }

        [Test]
        public void Validate_AutosaveNonPositive_Reported() =>
            AssertReports(Edited(so => SetNumber(so, "_autosaveSeconds", 0)).Validate(), "AutosaveSeconds");

        [Test]
        public void Validate_Upgrades_Reported_WhenCatalogIsNull()
        {
            var config = RestaurantTestData.Config();
            TestData.SetRef(config, "_upgrades", null);
            AssertReports(config.Validate(), "Upgrades: missing catalog");
        }

        [Test]
        public void Validate_Upgrades_Reported_WhenTwoShareAnEffect()
        {
            var catalog = RestaurantTestData.UpgradeCatalog(
                RestaurantTestData.Upgrade("a", UpgradeEffect.Tables, RestaurantTestData.Level(4, 1, 1)),
                RestaurantTestData.Upgrade("b", UpgradeEffect.Tables, RestaurantTestData.Level(5, 1, 1)));
            AssertReports(RestaurantTestData.Config(catalog).Validate(), "Upgrades: more than one upgrade has Effect Tables");
        }

        [Test]
        public void Validate_Upgrades_Reported_WhenAnUpgradeIsInvalid()
        {
            var catalog = RestaurantTestData.UpgradeCatalog(RestaurantTestData.Upgrade("up_bad", UpgradeEffect.Tables));
            AssertReports(RestaurantTestData.Config(catalog).Validate(), "Upgrades[0] (up_bad)");
        }
    }
}
