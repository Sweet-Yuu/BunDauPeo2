using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.Core;

namespace BunDauPeo.UI
{
    public readonly struct CharacterListRow
    {
        public CharacterListRow(CharacterDefinition character, int stars, long fragments, int nextCost, bool isMax, bool canStarUp, CombatStats now, CombatStats next,
            int level = 1, bool canLevelUp = false)
        {
            Character = character;
            Stars = stars;
            Fragments = fragments;
            NextCost = nextCost;
            IsMax = isMax;
            CanStarUp = canStarUp;
            Now = now;
            Next = next;
            Level = level;
            CanLevelUp = canLevelUp;
        }

        public CharacterDefinition Character { get; }
        public int Stars { get; }
        public long Fragments { get; }
        public int NextCost { get; }
        public bool IsMax { get; }
        public bool CanStarUp { get; }
        // Chỉ số hiện tại, đã gồm cấp nhân vật khi Build có truyền dịch vụ cấp.
        public CombatStats Now { get; }
        // Chỉ số sau khi nâng sao (cùng cấp); bằng Now khi đã tối đa.
        public CombatStats Next { get; }
        // Cấp hiệu lực (min cấp đã lưu, cấp người chơi).
        public int Level { get; }
        // Đủ thuốc EXP + Coin và cấp hiệu lực < cấp người chơi (CharacterLevelService.CanLevelUp); false khi không truyền dịch vụ cấp.
        public bool CanLevelUp { get; }
    }

    // Hàm thuần của màn Nhân vật: view chỉ vẽ kết quả.
    public static class CharacterListRows
    {
        // Theo thứ tự sở hữu. Không truyền levels/config thì mọi nhân vật Lv1 và chỉ số chỉ theo sao (như trước khi có cấp).
        public static IReadOnlyList<CharacterListRow> Build(Roster roster, StarService stars, CharacterLevelService levels = null, LevelConfig config = null, StarConfig starConfig = null) =>
            roster.GetOwned().Select(c => RowOf(c, roster, stars, levels, config, starConfig)).ToList();

        // Lọc rarity + "chỉ nâng sao được" rồi sắp xếp; rows đã theo thứ tự nhận nên LINQ ổn định giữ thứ tự đó khi bằng nhau.
        public static List<CharacterListRow> Arrange(IReadOnlyList<CharacterListRow> rows, CharacterListPrefs prefs, CultureInfo culture)
        {
            prefs = (prefs ?? new CharacterListPrefs()).Normalized();
            var kept = rows.Where(r => (prefs.RarityMask >> (int)r.Character.Rarity & 1) != 0 && (!prefs.UpgradableOnly || r.CanStarUp));
            if (prefs.SortKey == CharacterSortKey.Acquired) return (prefs.Descending ? kept.Reverse() : kept).ToList();

            var compare = Comparer<CharacterListRow>.Create((a, b) => prefs.SortKey switch
            {
                CharacterSortKey.Rarity => ((int)a.Character.Rarity).CompareTo((int)b.Character.Rarity),
                CharacterSortKey.Name => culture.CompareInfo.Compare(NameOf(a), NameOf(b), CompareOptions.IgnoreCase),
                CharacterSortKey.Level => a.Level.CompareTo(b.Level),
                _ => a.CanStarUp.CompareTo(b.CanStarUp),
            });
            return (prefs.Descending ? kept.OrderByDescending(r => r, compare) : kept.OrderBy(r => r, compare)).ToList();
        }

        // Chấm tab Nhân vật: có nhân vật sở hữu nào đủ mảnh nâng sao. Gọi theo sự kiện, không gọi trong Update.
        public static bool AnyCanStarUp(Roster roster, StarService stars)
        {
            foreach (var c in roster.GetOwned())
                if (CanStarUp(c.Id, roster, stars)) return true;
            return false;
        }

        private static bool CanStarUp(string id, Roster roster, StarService stars)
        {
            var cost = stars.GetNextCost(id);
            return stars.GetStars(id) < StarConfig.MaxStars && cost > 0 && roster.GetFragments(id) >= cost;
        }

        public static string NameOf(CharacterListRow row) =>
            string.IsNullOrEmpty(row.Character.DisplayName) ? row.Character.Id : row.Character.DisplayName;

        private static CharacterListRow RowOf(CharacterDefinition character, Roster roster, StarService stars, CharacterLevelService levels, LevelConfig config, StarConfig starConfig)
        {
            var id = character.Id;
            var starUps = stars.GetStarUps(id);
            var level = levels?.GetLevel(id) ?? 1;
            CombatStats StatsAt(int ups) => levels != null && levels.IsConfigValid && config != null && starConfig != null
                ? GrowthStats.Get(character, ups, level, starConfig.StatPercentPerStar, config.StatPercentPerLevel)
                : stars.GetCombatStats(character, ups);
            var now = StatsAt(starUps);
            var isMax = stars.GetStars(id) >= StarConfig.MaxStars;
            var cost = stars.GetNextCost(id);
            var fragments = roster.GetFragments(id);
            var next = isMax ? now : StatsAt(starUps + 1);
            return new CharacterListRow(character, stars.GetStars(id), fragments, cost, isMax, CanStarUp(id, roster, stars), now, next, level, levels?.CanLevelUp(id) ?? false);
        }
    }
}
