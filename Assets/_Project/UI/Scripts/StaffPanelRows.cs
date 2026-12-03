using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;

namespace BunDauPeo.UI
{
    public readonly struct CandidateRow
    {
        public CandidateRow(CharacterDefinition character, StaffRole bestRole, int bestStat, bool isStaff)
        {
            Character = character;
            BestRole = bestRole;
            BestStat = bestStat;
            IsStaff = isStaff;
        }

        public CharacterDefinition Character { get; }
        // Trạm hợp nhất nhất của nhân vật (chỉ để hiện; quán tự xếp nhân viên vào trạm).
        public StaffRole BestRole { get; }
        public int BestStat { get; }
        public bool IsStaff { get; }
    }

    // Hàm thuần của panel Nhân viên: view chỉ vẽ kết quả. Người chơi chỉ chọn ai vào quán, không chọn vai.
    public static class StaffPanelRows
    {
        private static readonly StaffRole[] Roles = { StaffRole.Cook, StaffRole.Server, StaffRole.Cashier };

        // Cao nhất thắng; bằng nhau thì theo thứ tự Nấu, Phục vụ, Thu ngân.
        public static StaffRole BestRole(CharacterDefinition character)
        {
            var best = Roles[0];
            foreach (var role in Roles)
                if (RestaurantProfile.StatOf(character, role) > RestaurantProfile.StatOf(character, best)) best = role;
            return best;
        }

        // Mọi nhân vật đã có, chỉ số trạm mạnh nhất giảm dần (ổn định: bằng nhau giữ thứ tự sở hữu).
        public static IReadOnlyList<CandidateRow> Candidates(Roster roster)
        {
            var staff = new HashSet<string>(roster.GetStaff().Select(c => c.Id));
            return roster.GetOwned()
                .Select(c =>
                {
                    var role = BestRole(c);
                    return new CandidateRow(c, role, RestaurantProfile.StatOf(c, role), staff.Contains(c.Id));
                })
                .OrderByDescending(r => r.BestStat)
                .ToList();
        }

        public static string RoleName(StaffRole role) => UiText.Get(role switch
        {
            StaffRole.Cook => "common.role_cook",
            StaffRole.Server => "common.role_server",
            _ => "common.role_cashier",
        });

        public static string NameOf(CharacterDefinition character) =>
            string.IsNullOrEmpty(character.DisplayName) ? character.Id : character.DisplayName;

        public static string RowLabel(CandidateRow row)
        {
            var label = $"{NameOf(row.Character)} [{row.Character.Rarity}] · {UiText.Format("restaurant.best_station", RoleName(row.BestRole), row.BestStat)}";
            if (row.IsStaff) label += " · " + UiText.Get("restaurant.row_is_staff");
            return label;
        }

        // Dòng phụ của ô có người: "<độ hiếm> · <sao>★" (spec UI hub B 5.7), ví dụ "SR · 3★".
        public static string SlotInfo(CharacterDefinition character, int stars) => $"{character.Rarity} · {stars}★";

        // Ô nhân viên: "<tên> · <trạm mạnh nhất> <chỉ số>".
        public static string SlotLabel(CharacterDefinition character)
        {
            var role = BestRole(character);
            return $"{NameOf(character)} · {RoleName(role)} {RestaurantProfile.StatOf(character, role)}";
        }
    }
}
