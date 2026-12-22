using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Characters;

namespace BunDauPeo.UI
{
    public readonly struct TeamSelectRow
    {
        public TeamSelectRow(CharacterDefinition character, bool inTeam, int stars)
        {
            Stars = stars;
            Character = character;
            InTeam = inTeam;
        }

        public CharacterDefinition Character { get; }
        // Sao hiện tại (đã tính lần nâng), không phải sao khởi điểm của SO.
        public int Stars { get; }
        public bool InTeam { get; }
    }

    // Hàm thuần của popup chọn đội: view chỉ vẽ kết quả. Nhân viên quán vẫn chọn vào đội được (user 2026-12-03).
    public static class TeamSelectRows
    {
        // Theo thứ tự sở hữu.
        public static IReadOnlyList<TeamSelectRow> Build(Roster roster, StarService stars)
        {
            var team = new HashSet<string>(roster.GetBattleTeam().Select(c => c.Id));
            return roster.GetOwned().Select(c => new TeamSelectRow(c, team.Contains(c.Id), stars.GetStars(c.Id))).ToList();
        }
    }
}
