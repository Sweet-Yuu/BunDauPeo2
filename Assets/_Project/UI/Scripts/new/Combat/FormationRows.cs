using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.Rules;

namespace BunDauPeo.UI
{
    public readonly struct FormationRow
    {
        public FormationRow(CharacterDefinition character, bool owned, bool placed)
        {
            Character = character;
            Owned = owned;
            Placed = placed;
        }

        public CharacterDefinition Character { get; }
        public bool Owned { get; }
        public bool Placed { get; }
    }

    // Danh sách mèo ở màn Đội hình: lọc theo class (None = tất cả), đã có đứng trước, còn lại giữ thứ tự danh mục.
    public static class FormationRows
    {
        public static List<FormationRow> Build(IEnumerable<CharacterDefinition> characters, Func<string, bool> owned, IReadOnlyList<ChessPlacement> team, ChessClass filter) =>
            characters.Where(c => c != null && c.ChessClass != ChessClass.None && (filter == ChessClass.None || c.ChessClass == filter))
                .Select(c => new FormationRow(c, owned(c.Id), team.Any(p => p.CharacterId == c.Id)))
                .OrderByDescending(r => r.Owned).ToList();
    }
}
