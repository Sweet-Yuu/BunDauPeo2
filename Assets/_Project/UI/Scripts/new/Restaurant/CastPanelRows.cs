using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Characters;

namespace BunDauPeo.UI
{
    public enum CastToggle { Added, Removed, Full }

    // Hàm thuần của popup Xếp nhân vật: view chỉ vẽ kết quả.
    public static class CastPanelRows
    {
        // Mọi nhân vật đã có: độ hiếm cao trước, bằng nhau giữ thứ tự nhận (OrderBy của LINQ ổn định).
        public static IReadOnlyList<CharacterDefinition> Candidates(Roster roster) =>
            roster.GetOwned().OrderByDescending(c => c.Rarity).ToList();

        // Chọn/bỏ chọn một nhân vật trong bản nháp; người thứ max + 1 bị chặn.
        public static CastToggle Toggle(List<string> draft, string id, int max)
        {
            if (draft.Remove(id)) return CastToggle.Removed;
            if (draft.Count >= max) return CastToggle.Full;
            draft.Add(id);
            return CastToggle.Added;
        }

        public static string NameOf(CharacterDefinition character) =>
            string.IsNullOrEmpty(character.DisplayName) ? character.Id : character.DisplayName;

        // Thẻ: "<tên>\n<độ hiếm> · <sao>★".
        public static string CardLabel(CharacterDefinition character, int stars) => $"{NameOf(character)}\n{character.Rarity} · {stars}★";

        public static string CountLine(int count, int max) => UiText.Format("cast.count", count, max);
    }
}
