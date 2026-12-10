using System;
using System.Collections.Generic;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Hiệu ứng theo spec 2026-12-10-audio-fx-design.md mục 7. Thứ tự không quan trọng (FxBank tìm theo giá trị enum).
    public enum FxId
    {
        CoinBurst, LevelUp, StoryUnlock, Upgrade, PlacePuff, IconicArrive, Hit, Heal, Down, Confetti,
        GachaRevealLow, GachaRevealMid, GachaRevealTop, Rain,
    }

    // Bảng id → prefab hạt (UiFxBurst). Prefab `Fx<Tên>_PH` do Editor dựng; thay prefab thật bằng cách kéo vào Slot trong Inspector.
    // Slot trống = không hiệu ứng, không lỗi. Giống SoundBank: dựng lại scene không đụng prefab đã gán.
    [CreateAssetMenu(menuName = "BunDauPeo/Fx Bank")]
    public class FxBank : ScriptableObject
    {
        [Serializable]
        public class Slot
        {
            public string Label;
            public FxId Id;
            public UiFxBurst Prefab;
        }

        [SerializeField] private List<Slot> _slots = new();

        public IReadOnlyList<Slot> Slots => _slots;

        public Slot Find(FxId id)
        {
            foreach (var s in _slots) if (s != null && s.Id == id) return s;
            return null;
        }

        // Thêm slot còn thiếu cho mọi id; không đụng prefab đã gán. true nếu có đổi.
        public bool EnsureSlots()
        {
            var changed = false;
            foreach (FxId id in Enum.GetValues(typeof(FxId)))
            {
                if (Find(id) != null) continue;
                _slots.Add(new Slot { Id = id, Label = $"fx_{id}_PH" });
                changed = true;
            }

            return changed;
        }

        public List<string> Validate()
        {
            var errors = new List<string>();
            var seen = new HashSet<FxId>();
            foreach (var s in _slots)
            {
                if (s == null) { errors.Add("Slots: null slot"); continue; }
                if (!seen.Add(s.Id)) errors.Add($"Slots: duplicate {s.Id}");
                if (s.Prefab != null && s.Prefab.PartCount > UiFxBurst.MaxParts) errors.Add($"Slots[{s.Id}]: {s.Prefab.PartCount} parts > {UiFxBurst.MaxParts}");
            }

            foreach (FxId id in Enum.GetValues(typeof(FxId))) if (!seen.Contains(id)) errors.Add($"Slots: missing {id}");
            return errors;
        }
    }
}
