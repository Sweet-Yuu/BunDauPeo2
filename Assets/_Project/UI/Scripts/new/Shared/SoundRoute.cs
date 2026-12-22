using BunDauPeo.Core;

namespace BunDauPeo.UI
{
    // Chọn cue cho một lần bấm Button theo TÊN object (quy ước không phải sửa tay từng nút): thuần, test được.
    public static class SoundRoute
    {
        public static SoundCue ForButton(string name, bool interactable)
        {
            if (!interactable) return SoundCue.UiDeny;
            if (name.StartsWith("NavTab")) return SoundCue.TabSwitch;
            if (Has(name, "Back") || Has(name, "Close") || Has(name, "Cancel") || Has(name, "Later") || Has(name, "No")) return SoundCue.UiBack;
            if (Has(name, "Confirm") || Has(name, "Yes") || Has(name, "Done") || Has(name, "Ok")) return SoundCue.UiConfirm;
            return SoundCue.UiClick;
        }

        // Từ khoá viết hoa đầu, kết thúc ở ranh giới từ CamelCase ("StoryBattleBackButton" có Back; "NotebookButton" không có No).
        private static bool Has(string name, string word)
        {
            var from = 0;
            while (true)
            {
                var i = name.IndexOf(word, from, System.StringComparison.Ordinal);
                if (i < 0) return false;
                var end = i + word.Length;
                if (end >= name.Length || !char.IsLower(name[end])) return true;
                from = i + 1;
            }
        }
    }
}
