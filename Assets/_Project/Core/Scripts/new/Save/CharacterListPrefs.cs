using System;

namespace BunDauPeo.Core
{
    // Giá trị số được lưu trong save: chỉ thêm ở cuối.
    public enum CharacterSortKey { Acquired = 0, Rarity = 1, Name = 2, Level = 3, Upgradable = 4 }

    public enum CharacterIconInfo { Name = 0, Level = 1, Stars = 2 }

    // Tuỳ chọn sắp xếp/lọc danh sách nhân vật (spec 2026-12-04 Việc 3). Do máy giữ trong PlayerSave; save cũ thiếu field = mặc định này.
    [Serializable]
    public class CharacterListPrefs
    {
        // Bit i = Rarity thứ i (R, SR, SSR).
        public const int AllRarities = 7;

        public CharacterSortKey SortKey = CharacterSortKey.Acquired;
        // Giảm dần: Rarity SSR trước, Level cao trước, Nâng cấp được trước, Tên Z→A, Ngày nhận mới trước.
        public bool Descending = false;
        public int RarityMask = AllRarities;
        public bool UpgradableOnly = false;
        public CharacterIconInfo IconInfo = CharacterIconInfo.Name;

        // Giá trị lạ (enum ngoài khoảng, mask không bit nào) về mặc định; luôn trả bản sao.
        public CharacterListPrefs Normalized() => new()
        {
            SortKey = Enum.IsDefined(typeof(CharacterSortKey), SortKey) ? SortKey : CharacterSortKey.Acquired,
            Descending = Descending,
            RarityMask = (RarityMask & AllRarities) == 0 ? AllRarities : RarityMask & AllRarities,
            UpgradableOnly = UpgradableOnly,
            IconInfo = Enum.IsDefined(typeof(CharacterIconInfo), IconInfo) ? IconInfo : CharacterIconInfo.Name,
        };
    }

    // View đọc/ghi tuỳ chọn qua đây; Reset ghi đè cả PlayerSave tại chỗ nên đọc luôn lấy bản đang sống.
    public sealed class CharacterListSettings
    {
        private readonly PlayerSave _save;
        private readonly Func<bool> _persist;
        private readonly CharacterListPrefs _memory; // Sử dụng khi ở chế độ InMemory (không lưu vào PlayerSave).

        // Constructor dùng với PlayerSave (đã từng dùng).
        public CharacterListSettings(PlayerSave save, Func<bool> persist)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _persist = persist ?? throw new ArgumentNullException(nameof(persist));
            _memory = null;
        }

        // Constructor nội bộ cho chế độ InMemory.
        private CharacterListSettings(CharacterListPrefs initialPrefs)
        {
            _save = null;
            _persist = () => true;
            _memory = initialPrefs ?? new CharacterListPrefs();
        }

        // Factory tạo CharacterListSettings ở chế độ chỉ ghi nhớ (không liên quan PlayerSave).
        public static CharacterListSettings InMemory(CharacterListPrefs initialPrefs = null)
            => new(initialPrefs);

        // Phát sau mỗi lần Set, kể cả khi lưu lỗi (tuỳ chọn giao diện vẫn giữ trong bộ nhớ, như ngôn ngữ).
        public event Action Changed;

        public CharacterListPrefs Prefs => _save != null
            ? (_save.CharacterListPrefs ?? new CharacterListPrefs()).Normalized()
            : _memory.Normalized();

        public bool Set(CharacterListPrefs prefs)
        {
            if (_save != null)
            {
                _save.CharacterListPrefs = (prefs ?? new CharacterListPrefs()).Normalized();
            }
            else
            {
                _memory = (prefs ?? new CharacterListPrefs()).Normalized();
            }
            var ok = _persist();
            Changed.SafeInvoke();
            return ok;
        }
    }
}
