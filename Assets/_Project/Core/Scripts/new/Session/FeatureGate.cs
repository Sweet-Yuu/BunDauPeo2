using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Rules;

namespace BunDauPeo.Core
{
    // Tính năng nào đang mở với người chơi này (spec hành trình 3.3). Chỉ để tô nút và báo cách mở; server tự kiểm lại bằng cùng FeatureRules.
    public sealed class FeatureGate
    {
        private readonly PlayerSave _save;
        private readonly GameData _data;
        private readonly Func<string, string> _stageName;
        private readonly Func<bool> _persist;
        private HashSet<string> _open;

        public FeatureGate(PlayerSave save, GameData data, Func<string, string> stageName, Func<bool> persist)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _stageName = stageName ?? throw new ArgumentNullException(nameof(stageName));
            _persist = persist ?? throw new ArgumentNullException(nameof(persist));
            _open = OpenNow();
            SeedSeen();
        }

        // Có tính năng vừa mở, vừa khoá lại (Reset) hoặc vừa được xem.
        public event Action Changed;

        private int Level => PlayerLevelRules.LevelOf(_save.PlayerExp, _data.Leveling);

        public bool IsOpen(string id) => FeatureRules.IsOpen(_data, id, Level, _save.ClearedStages);

        // Cho nơi không có GateButton: "" là đang mở (hoặc mở scene không qua Boot).
        public static string LockedHint(string id) => ServiceLocator.TryGet(out FeatureGate gate) ? gate.Hint(id) : "";

        // Cách mở, cấp báo trước rồi tới màn; "" khi đã mở.
        public string Hint(string id)
        {
            if (IsOpen(id)) return "";
            var feature = _data.Features.Find(f => f.Id == id);
            return Level < feature.PlayerLevel
                ? string.Format(GameText.Get(GameText.TableUi, "gate.level"), feature.PlayerLevel)
                : string.Format(GameText.Get(GameText.TableUi, "gate.stage"), _stageName(feature.StageId));
        }

        public bool IsNew(string id) => IsOpen(id) && !_save.SeenFeatures.Contains(id) && _data.Features.Exists(f => f.Id == id);

        public void MarkSeen(string id)
        {
            if (!IsNew(id)) return;
            _save.SeenFeatures.Add(id);
            _persist();
            Changed.SafeInvoke();
        }

        // Gọi sau mỗi lần chép state server vào save.
        public void NotifyStateApplied()
        {
            SeedSeen();
            var open = OpenNow();
            if (open.SetEquals(_open)) return;
            _open = open;
            Changed.SafeInvoke();
        }

        private HashSet<string> OpenNow() => new(_data.Features.Select(f => f.Id).Where(IsOpen));

        // Save cũ chưa có danh sách này: mọi thứ đang mở coi như đã biết, không bật chấm đỏ hàng loạt.
        // Không tự ghi save: lần áp state làm mở tính năng kế tiếp luôn ghi, và Reset hỏng file thì không báo lỗi hai lần.
        private void SeedSeen()
        {
            if (_save.SeenFeaturesReady) return;
            _save.SeenFeaturesReady = true;
            _save.SeenFeatures = OpenNow().ToList();
        }
    }
}
