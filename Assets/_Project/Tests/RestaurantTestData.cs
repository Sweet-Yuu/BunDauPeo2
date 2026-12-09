using System;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEditor;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // UtcNow và LocalNow đặt riêng được, để thử mốc nửa đêm theo giờ máy và đồng hồ chạy lùi.
    internal sealed class FakeClock : IClock
    {
        public FakeClock(DateTime? start = null)
        {
            UtcNow = start ?? new DateTime(2026, 11, 10, 12, 0, 0, DateTimeKind.Utc);
            LocalNow = DateTime.SpecifyKind(UtcNow, DateTimeKind.Local);
        }

        public DateTime UtcNow { get; set; }
        public DateTime LocalNow { get; set; }

        public void Advance(TimeSpan by)
        {
            UtcNow += by;
            LocalNow += by;
        }
    }

    // Dựng SO của Restaurant qua SerializedObject, giống TestData; giá trị mặc định là số khởi điểm của spec.
    internal static class RestaurantTestData
    {
        public static DishDefinition Dish(long price = 20, float cook = 5)
        {
            var dish = ScriptableObject.CreateInstance<DishDefinition>();
            TestData.Edit(dish, so =>
            {
                so.FindProperty("_basePrice").longValue = price;
                so.FindProperty("_cookSeconds").floatValue = cook;
            });
            return dish;
        }

        public static CustomerDefinition Customer(float weight = 1, float patience = 40, float pay = 1)
        {
            var customer = ScriptableObject.CreateInstance<CustomerDefinition>();
            TestData.Edit(customer, so =>
            {
                so.FindProperty("_spawnWeight").floatValue = weight;
                so.FindProperty("_patienceSeconds").floatValue = patience;
                so.FindProperty("_payMultiplier").floatValue = pay;
            });
            return customer;
        }

        public static IncidentDefinition Incident(StationRole role, float weight = 1, string name = null)
        {
            var incident = ScriptableObject.CreateInstance<IncidentDefinition>();
            TestData.Edit(incident, so =>
            {
                so.FindProperty("_role").enumValueIndex = (int)role;
                so.FindProperty("_weight").floatValue = weight;
                if (name != null) so.FindProperty("_displayName").stringValue = name;
            });
            return incident;
        }

        public static UpgradeLevelDef Level(float value, long coin, long material) => new UpgradeLevelDef
        {
            Value = value,
            Cost = new[]
            {
                new CurrencyAmount(CurrencyType.Coin, coin),
                new CurrencyAmount(CurrencyType.Material, material),
            },
        };

        public static UpgradeDefinition Upgrade(string id, UpgradeEffect effect, params UpgradeLevelDef[] levels)
        {
            var upgrade = ScriptableObject.CreateInstance<UpgradeDefinition>();
            TestData.Edit(upgrade, so =>
            {
                so.FindProperty("_id").stringValue = id;
                so.FindProperty("_effect").enumValueIndex = (int)effect;
                var array = so.FindProperty("_levels");
                array.arraySize = levels.Length;
                for (var i = 0; i < levels.Length; i++)
                {
                    var element = array.GetArrayElementAtIndex(i);
                    element.FindPropertyRelative("Value").floatValue = levels[i].Value;
                    var cost = element.FindPropertyRelative("Cost");
                    var lines = levels[i].Cost ?? new CurrencyAmount[0];
                    cost.arraySize = lines.Length;
                    for (var j = 0; j < lines.Length; j++)
                    {
                        var line = cost.GetArrayElementAtIndex(j);
                        line.FindPropertyRelative("Type").enumValueIndex = (int)lines[j].Type;
                        line.FindPropertyRelative("Amount").longValue = lines[j].Amount;
                    }
                }
            });
            return upgrade;
        }

        public static UpgradeCatalog UpgradeCatalog(params UpgradeDefinition[] items)
        {
            var catalog = ScriptableObject.CreateInstance<UpgradeCatalog>();
            SetList(catalog, "_items", items);
            return catalog;
        }

        public static FurnitureDefinition Furniture(string id, FurnitureKind kind, int w, int h, int points = 0, long cost = 0, int max = 0,
            Vector2[] spots = null, Vector2[] serveSpots = null)
        {
            var def = ScriptableObject.CreateInstance<FurnitureDefinition>();
            TestData.Edit(def, so =>
            {
                so.FindProperty("_id").stringValue = id;
                so.FindProperty("_kind").enumValueIndex = (int)kind;
                so.FindProperty("_width").intValue = w;
                so.FindProperty("_height").intValue = h;
                so.FindProperty("_decorPoints").intValue = points;
                so.FindProperty("_coinCost").longValue = cost;
                so.FindProperty("_maxOwned").intValue = max;
                SetVectors(so.FindProperty("_spots"), spots ?? new Vector2[0]);
                SetVectors(so.FindProperty("_serveSpots"), serveSpots ?? new Vector2[0]);
            });
            return def;
        }

        private static void SetVectors(SerializedProperty array, Vector2[] values)
        {
            array.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).vector2Value = values[i];
        }

        // Bàn 2×1, bếp 3×1, thu ngân 2×1 (điểm đứng theo spec Nội thất 3), chậu 1×1 (3 điểm, 200 Coin), kệ 2×1 (5 điểm, 450 Coin), mỗi món mua tối đa 5.
        public static FurnitureCatalog FurnitureCatalog()
        {
            var catalog = ScriptableObject.CreateInstance<FurnitureCatalog>();
            SetList(catalog, "_items",
                Furniture("table", FurnitureKind.Table, 2, 1),
                Furniture("kitchen", FurnitureKind.Kitchen, 3, 1, spots: new[] { new Vector2(0.5f, 1.5f), new Vector2(1.5f, 1.5f), new Vector2(2.5f, 1.5f) },
                    serveSpots: new[] { new Vector2(1.5f, 2.5f), new Vector2(2.5f, 2.5f), new Vector2(0.5f, 2.5f) }),
                Furniture("cashier", FurnitureKind.Cashier, 2, 1, spots: new[] { new Vector2(0.5f, 1.5f), new Vector2(1.5f, 1.5f), new Vector2(1f, 2.5f) }),
                Furniture("plant", FurnitureKind.Decor, 1, 1, 3, 200, 5),
                Furniture("shelf", FurnitureKind.Decor, 2, 1, 5, 450, 5));
            return catalog;
        }

        // Một món 20 Coin nấu 5 giây, một khách ×1, ba sự cố mỗi vai một cái, catalog nâng cấp rỗng nếu không truyền; còn lại là số của spec.
        public static RestaurantConfig Config(UpgradeCatalog upgrades = null, params IncidentDefinition[] incidents)
        {
            var config = ScriptableObject.CreateInstance<RestaurantConfig>();
            SetList(config, "_dishes", Dish());
            SetList(config, "_customers", Customer());
            if (incidents == null || incidents.Length == 0)
                incidents = new[] { Incident(StationRole.Cook), Incident(StationRole.Server), Incident(StationRole.Cashier) };
            SetList(config, "_incidents", incidents);
            TestData.SetRef(config, "_upgrades", upgrades != null ? upgrades : UpgradeCatalog());
            TestData.SetRef(config, "_furniture", FurnitureCatalog());
            return config;
        }

        public static CharacterDefinition Worker(string id, int cook, int serve, int cashier)
        {
            var worker = TestData.Character(id);
            TestData.Edit(worker, so =>
            {
                var stats = so.FindProperty("_restaurantStats");
                stats.FindPropertyRelative("Cooking").intValue = cook;
                stats.FindPropertyRelative("Serving").intValue = serve;
                stats.FindPropertyRelative("Cashier").intValue = cashier;
            });
            return worker;
        }

        // Hồ sơ với nhân viên giả (id "cook0", "serve0"...), chỉ số theo từng vai; số ô không bị cắt.
        public static RestaurantProfile Profile(RestaurantConfig config, int[] cook, int[] serve, int[] cashier, PlayerSave save = null)
        {
            save ??= new PlayerSave();
            var roster = new Roster(save, TestData.Catalog());
            return RestaurantProfile.Build(config, save, roster)
                .WithWorkers(StationRole.Cook, Crew("cook", cook))
                .WithWorkers(StationRole.Server, Crew("serve", serve))
                .WithWorkers(StationRole.Cashier, Crew("cashier", cashier));
        }

        private static WorkerInfo[] Crew(string prefix, int[] stats)
        {
            var crew = new WorkerInfo[stats.Length];
            for (var i = 0; i < stats.Length; i++) crew[i] = new WorkerInfo($"{prefix}{i}", stats[i]);
            return crew;
        }

        public static void SetList(UnityEngine.Object target, string field, params UnityEngine.Object[] items)
        {
            TestData.Edit(target, so =>
            {
                var array = so.FindProperty(field);
                array.arraySize = items.Length;
                for (var i = 0; i < items.Length; i++)
                    array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            });
        }
    }
}
