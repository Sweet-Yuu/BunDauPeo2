using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.Core;

namespace BunDauPeo.Restaurant
{
    public readonly struct WorkerInfo
    {
        public WorkerInfo(string characterId, int stat)
        {
            CharacterId = characterId;
            Stat = stat;
        }

        public string CharacterId { get; }
        public int Stat { get; }
    }

    // Điểm duy nhất mô phỏng và công thức thu nhập đọc: nguồn chỉ số mới chỉ cần đưa thêm giá trị vào đây.
    public readonly struct RestaurantProfile
    {
        // Trạm không có ai chạy ở tốc độ gốc: một "người" chỉ số 0, không phải nhân vật (CharacterId null; view bỏ qua).
        private static readonly IReadOnlyList<WorkerInfo> None = new[] { new WorkerInfo(null, 0) };

        // Chỉ số theo StationRole; null khi là default(RestaurantProfile).
        private readonly IReadOnlyList<WorkerInfo>[] _workers;
        // Hệ số nhân thời gian gốc theo StationRole (Tốc độ nấu/bưng/thu); null = ×1.
        private readonly float[] _timeMultipliers;

        private RestaurantProfile(int tables, int cookSlots, int serveSlots, int cashierSlots,
            float arrivalIntervalMultiplier, float priceMultiplier, float[] timeMultipliers, int maxWaitingLine, int menuDishes,
            IReadOnlyList<WorkerInfo>[] workers)
        {
            Tables = tables;
            CookSlots = cookSlots;
            ServeSlots = serveSlots;
            CashierSlots = cashierSlots;
            ArrivalIntervalMultiplier = arrivalIntervalMultiplier;
            PriceMultiplier = priceMultiplier;
            _timeMultipliers = timeMultipliers;
            MaxWaitingLine = maxWaitingLine;
            MenuDishes = menuDishes;
            _workers = workers;
        }

        public int Tables { get; }
        public int CookSlots { get; }
        public int ServeSlots { get; }
        public int CashierSlots { get; }
        public float ArrivalIntervalMultiplier { get; }
        public float PriceMultiplier { get; }
        public int MaxWaitingLine { get; }
        // Số món đang mở: lấy từ đầu RestaurantConfig.Dishes (người dùng nên kẹp theo số món thực có).
        public int MenuDishes { get; }

        public float TimeMultiplier(StationRole role) => _timeMultipliers?[(int)role] ?? 1f;

        public IReadOnlyList<WorkerInfo> Workers(StationRole role)
        {
            var list = _workers?[(int)role];
            return list == null || list.Count == 0 ? None : list;
        }


        public int Slots(StationRole role) => role switch
        {
            StationRole.Cook => CookSlots,
            StationRole.Server => ServeSlots,
            _ => CashierSlots,
        };

        public static RestaurantProfile Build(RestaurantConfig config, PlayerSave save, Roster roster)
        {
            var profile = new RestaurantProfile(
                (int)ValueOf(config, save, UpgradeEffect.Tables, config.BaseTables),
                (int)ValueOf(config, save, UpgradeEffect.CookSlots, config.BaseCookSlots),
                (int)ValueOf(config, save, UpgradeEffect.ServeSlots, config.BaseServeSlots),
                (int)ValueOf(config, save, UpgradeEffect.CashierSlots, config.BaseCashierSlots),
                ValueOf(config, save, UpgradeEffect.ArrivalInterval, 1f),
                ValueOf(config, save, UpgradeEffect.DishPrice, 1f),
                new[]
                {
                    ValueOf(config, save, UpgradeEffect.CookSpeed, 1f),
                    ValueOf(config, save, UpgradeEffect.ServeSpeed, 1f),
                    ValueOf(config, save, UpgradeEffect.CashierSpeed, 1f),
                },
                (int)ValueOf(config, save, UpgradeEffect.WaitingLine, config.MaxWaitingLine),
                (int)ValueOf(config, save, UpgradeEffect.MenuDishes, config.BaseMenuDishes),
                null);

            var workers = new IReadOnlyList<WorkerInfo>[3];
            var staff = roster.GetCast(config.MaxCast);
            foreach (var role in new[] { StationRole.Cook, StationRole.Server, StationRole.Cashier })
            {
                var list = new List<WorkerInfo>();
                var slots = profile.Slots(role);
                // Mỗi trạm lấy những nhân vật hợp nhất theo chỉ số của trạm, tới số ô (một người có thể phụ nhiều trạm).
                // Người thừa không bị gỡ khỏi save: nâng cấp ô sau này sẽ dùng lại họ. Sắp ổn định: bằng điểm giữ thứ tự thêm.
                foreach (var character in staff.OrderByDescending(c => StatOf(c, role)))
                {
                    if (list.Count >= slots) break;
                    list.Add(new WorkerInfo(character.Id, StatOf(character, role)));
                }

                workers[(int)role] = list;
            }

            return profile.WithWorkersArray(workers);
        }

        // Bản giả định (UI tính "→ ±X Coin/giây" khi chọn nhân viên); không cắt theo số ô.
        public RestaurantProfile WithWorkers(StationRole role, IReadOnlyList<WorkerInfo> workers)
        {
            var copy = new IReadOnlyList<WorkerInfo>[3];
            for (var i = 0; i < copy.Length; i++) copy[i] = _workers?[i] ?? Array.Empty<WorkerInfo>();
            copy[(int)role] = workers ?? Array.Empty<WorkerInfo>();
            return WithWorkersArray(copy);
        }

        private RestaurantProfile WithWorkersArray(IReadOnlyList<WorkerInfo>[] workers) =>
            new RestaurantProfile(Tables, CookSlots, ServeSlots, CashierSlots, ArrivalIntervalMultiplier, PriceMultiplier,
                _timeMultipliers, MaxWaitingLine, MenuDishes, workers);

        public static int StatOf(CharacterDefinition character, StationRole role) => role switch
        {
            StationRole.Cook => character.RestaurantStats.Cooking,
            StationRole.Server => character.RestaurantStats.Serving,
            _ => character.RestaurantStats.Cashier,
        };

        // Cấp 0 hoặc không có dòng: giá trị gốc. Cấp vượt số cấp của SO: lấy cấp cao nhất, không đổi save.
        private static float ValueOf(RestaurantConfig config, PlayerSave save, UpgradeEffect effect, float baseValue)
        {
            if (config.Upgrades == null) return baseValue;
            foreach (var upgrade in config.Upgrades.Items)
            {
                if (upgrade == null || upgrade.Effect != effect) continue;
                var level = 0;
                foreach (var entry in save.Upgrades)
                    if (entry.UpgradeId == upgrade.Id && entry.Level > level) level = entry.Level;
                if (level <= 0 || upgrade.MaxLevel == 0) return baseValue;
                return upgrade.Levels[Math.Min(level, upgrade.MaxLevel) - 1].Value;
            }

            return baseValue;
        }
    }
}
