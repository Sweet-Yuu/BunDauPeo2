using System;
using System.Collections.Generic;
using BunDauPeo.Rules;

namespace BunDauPeo.Core
{
    // Giá trị số được lưu trong save: chỉ thêm ở cuối.
    public enum CutsceneMode { Always = 0, OncePerDay = 1, Never = 2 }

    // Ngày gần nhất đã xem cutscene Ulti của một mèo. JsonUtility không lưu được dictionary nên là danh sách.
    [Serializable]
    public class CutsceneDay
    {
        public string CharacterId = "";
        public int Day;
    }

    public static class CutsceneRule
    {
        // So khác ngày chứ không so lớn hơn: chỉnh lùi giờ máy không làm mất cutscene mãi.
        public static bool ShouldShow(CutsceneMode mode, string characterId, int today, int lastShownDay) => mode switch
        {
            CutsceneMode.Always => !string.IsNullOrEmpty(characterId),
            CutsceneMode.Never => false,
            _ => !string.IsNullOrEmpty(characterId) && today != lastShownDay,
        };
    }

    // Tuỳ chọn Trận cờ máy giữ trong PlayerSave: x2, Auto, rung và chớp, cutscene Ulti. Reset ghi đè PlayerSave tại chỗ nên đọc luôn lấy bản đang sống.
    public sealed class BattleSettings
    {
        private readonly PlayerSave _save;
        private readonly Func<bool> _persist;
        private readonly Func<DateTime> _nowUtc;

        public BattleSettings(PlayerSave save, Func<bool> persist, Func<DateTime> nowUtc)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _persist = persist ?? throw new ArgumentNullException(nameof(persist));
            _nowUtc = nowUtc ?? throw new ArgumentNullException(nameof(nowUtc));
        }

        public event Action Changed;

        public bool Fast
        {
            get => _save.BattleFast;
            set
            {
                _save.BattleFast = value;
                Commit();
            }
        }

        // Nút Auto trong trận.
        public bool Auto
        {
            get => _save.BattleAuto;
            set
            {
                _save.BattleAuto = value;
                Commit();
            }
        }

        // Rung và chớp (spec game feel 4).
        public bool Shake
        {
            get => _save.BattleShake;
            set
            {
                _save.BattleShake = value;
                Commit();
            }
        }

        // Giá trị lạ trong save về mặc định.
        public CutsceneMode Cutscene
        {
            get => Enum.IsDefined(typeof(CutsceneMode), _save.CutsceneMode) ? _save.CutsceneMode : CutsceneMode.OncePerDay;
            set
            {
                _save.CutsceneMode = value;
                Commit();
            }
        }

        // true: hiện cutscene của mèo này bây giờ, và ghi là hôm nay đã xem. Cùng mốc ngày với nhiệm vụ ngày.
        public bool TakeCutscene(string characterId)
        {
            var today = (int)MissionRules.DayIndex(_nowUtc());
            var days = _save.CutsceneDays ??= new List<CutsceneDay>();
            var last = days.Find(d => d.CharacterId == characterId);
            if (!CutsceneRule.ShouldShow(Cutscene, characterId, today, last?.Day ?? 0)) return false;
            if (last == null) days.Add(last = new CutsceneDay { CharacterId = characterId });
            if (last.Day == today) return true;
            last.Day = today;
            _persist();
            return true;
        }

        private void Commit()
        {
            _persist();
            Changed.SafeInvoke();
        }
    }
}
