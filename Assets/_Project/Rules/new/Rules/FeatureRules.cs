#nullable disable
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    // Tính năng mở theo cấp người chơi hoặc theo màn đã thắng (spec hành trình 3.1). Server tự từ chối, máy dùng cùng hàm để tô tối nút.
    public static class FeatureRules
    {
        public const string Characters = "characters", Inventory = "inventory", Story = "story";
        public const string Gacha = "gacha", Formation = "formation", AutoArrange = "auto_arrange";
        public const string Build = "build", Hot = "hot", Missions = "missions", Shop = "shop";
        public const string Fishing = "fishing", Trend = "trend", Decor = "decor", Floor2 = "floor2";
        public const string Ascend = "ascend", Hard = "hard";

        public static bool IsOpen(GameData d, string id, int playerLevel, ICollection<string> cleared)
        {
            var feature = d.Features.Find(f => f.Id == id);
            return feature == null || (playerLevel >= feature.PlayerLevel && (string.IsNullOrEmpty(feature.StageId) || cleared.Contains(feature.StageId)));
        }

        // Thứ mở vì người chơi lên từ cấp from tới cấp to: tính năng, công trình (Level = cấp công trình), mèo khách. Thứ còn đòi thắng màn thì không tính.
        public static List<(string Id, int Level)> UnlockedBetween(GameData d, int from, int to)
        {
            bool In(int level) => level > from && level <= to;
            var unlocked = new List<(string, int)>();
            foreach (var feature in d.Features)
                if (In(feature.PlayerLevel) && string.IsNullOrEmpty(feature.StageId)) unlocked.Add((feature.Id, 0));
            foreach (var building in d.Cafe.Buildings)
                for (var i = 0; i < building.Levels.Count; i++)
                    if (In(building.Levels[i].PlayerLevel)) unlocked.Add((building.Id, i + 1));
            foreach (var guest in d.Cafe.Guests)
                if (In(guest.PlayerLevel)) unlocked.Add((guest.Id, 0));
            return unlocked;
        }

        public static bool IsOpen(GameData d, ServerState s, string id) => IsOpen(d, id, PlayerLevelRules.LevelOf(s.PlayerExp, d.Leveling), s.ClearedStages);
    }
}
