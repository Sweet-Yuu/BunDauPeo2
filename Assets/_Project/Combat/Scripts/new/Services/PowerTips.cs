using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Rules;

namespace BunDauPeo.Combat
{
    public enum PowerTipKind { LevelUp, StarUp, FillSlot, Gacha }

    // Một gợi ý ở màn thua (spec Trận cờ 6, khung H). CharacterId rỗng với gợi ý quay gacha.
    public readonly struct PowerTip
    {
        public PowerTip(PowerTipKind kind, string characterId)
        {
            Kind = kind;
            CharacterId = characterId ?? "";
        }

        public PowerTipKind Kind { get; }
        public string CharacterId { get; }
    }

    // Một mèo đã ra trận và những gì làm được ngay cho nó.
    public readonly struct TipMember
    {
        public TipMember(string characterId, int level, bool canLevelUp, bool canStarUp)
        {
            CharacterId = characterId;
            Level = level;
            CanLevelUp = canLevelUp;
            CanStarUp = canStarUp;
        }

        public string CharacterId { get; }
        public int Level { get; }
        public bool CanLevelUp { get; }
        public bool CanStarUp { get; }
    }

    // Chọn tối đa 4 gợi ý tăng sức mạnh, chỉ những việc làm được ngay. Thứ tự: lên cấp, nâng sao (mèo cấp thấp trước), thêm mèo, quay gacha.
    public static class PowerTips
    {
        public const int Max = 4;

        // Mèo đầu tiên đang có mà chưa ra trận, xếp thêm vào một ô trống của hai hàng nhà mà đội vẫn hợp lệ (còn chỗ, đúng luật); null nếu không có.
        public static string FindFill(GameData data, IReadOnlyList<ChessPlacement> team, IEnumerable<string> ownedIds)
        {
            var cells = 2 * ChessBoard.Size;
            var free = -1;
            for (var c = 0; c < cells && free < 0; c++)
                if (team.All(t => t.Cell != c)) free = c;
            if (free < 0) return null;
            foreach (var id in ownedIds)
            {
                if (team.Any(t => t.CharacterId == id)) continue;
                var next = new List<ChessPlacement>(team) { new ChessPlacement { CharacterId = id, Cell = free } };
                if (ChessRules.CheckFormation(data, next) == ChessFormationError.None) return id;
            }

            return null;
        }

        // fillCharacterId: mèo đang có mà chưa ra trận và còn chỗ cho nó, null nếu không có. canPull: đủ Gem cho một lượt quay.
        public static List<PowerTip> Build(IReadOnlyList<TipMember> team, string fillCharacterId, bool canPull)
        {
            var tips = new List<PowerTip>();
            // OrderBy ổn định: cùng cấp thì giữ thứ tự xếp trong đội.
            tips.AddRange(team.Where(m => m.CanLevelUp).OrderBy(m => m.Level).Select(m => new PowerTip(PowerTipKind.LevelUp, m.CharacterId)));
            tips.AddRange(team.Where(m => m.CanStarUp).OrderBy(m => m.Level).Select(m => new PowerTip(PowerTipKind.StarUp, m.CharacterId)));
            if (!string.IsNullOrEmpty(fillCharacterId)) tips.Add(new PowerTip(PowerTipKind.FillSlot, fillCharacterId));
            if (canPull) tips.Add(new PowerTip(PowerTipKind.Gacha, ""));
            return tips.Take(Max).ToList();
        }
    }
}
