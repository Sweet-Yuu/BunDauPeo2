using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Characters
{
    // Một hiệu ứng của chiêu; cùng nghĩa với ChessEffectData, dùng enum để chọn trong Inspector.
    [Serializable]
    public struct ChessSkillEffect
    {
        public ChessEffectKind Kind;
        [Tooltip("% hoặc số nước chờ được giảm, tuỳ loại hiệu ứng")] public int Value;
        [Tooltip("Số lượt còn tác dụng; chỉ dùng cho buff, debuff và choáng")] public int Turns;
        [Tooltip("Bật: áp lên quân mình. Tắt: áp lên địch")] public bool OnAllies;
        [Tooltip("Chiêu di chuyển: đi như class nào. None: như class của chính quân đó")] public ChessClass MoveClass;
        [Tooltip("Chiêu di chuyển: tối đa mấy ô. 0: không giới hạn")] public int MoveLimit;
        [Tooltip("Chiêu di chuyển: nhảy qua quân chắn")] public bool IgnoreBlockers;
    }

    // Một chiêu trận cờ (spec Trận cờ 3.2, 5.2). Chiêu mới ghép từ các hiệu ứng có sẵn thì chỉ tạo asset, không sửa code.
    // Tên và mô tả ở bảng Names: <file>.name, <file>.desc.
    [CreateAssetMenu(menuName = "BunDauPeo/Characters/Chess Skill")]
    public class ChessSkillDefinition : GameDefinition
    {
        [SerializeField] private Sprite _icon;
        [SerializeField, Tooltip("Số nước của bên mình phải chờ")] private int _cooldown = 3;
        [SerializeField] private ChessTarget _target;
        [SerializeField, Tooltip("Any: tính cả chéo, bỏ qua quân chắn. Line, Diagonal: bị quân chắn. SameRowColumn: không bị chắn")] private ChessRange _range;
        [SerializeField, Tooltip("0: không giới hạn")] private int _rangeCells;
        [SerializeField] private ChessArea _area;
        [SerializeField] private ChessSkillEffect[] _effects = Array.Empty<ChessSkillEffect>();
        [SerializeField] private FrameClip _effect;
        [SerializeField] private AudioClip _sound;
        // Nhịp trình diễn (spec game feel 2.2), không xuất ra GameData. 0 = chưa đặt: ChessDataSetup điền theo bảng mẫu.
        [SerializeField, Min(0f), Tooltip("Thi triển: từ lúc bắt đầu tới lúc trúng (giây). Lớn hơn là chiêu chậm hơn; không đổi luật chơi")] private float _castSeconds;
        [SerializeField, Min(0f), Tooltip("Chỉ Ulti: dải chéo màn hiện bao lâu (giây)")] private float _stripSeconds;

        public string DisplayName => GameText.Name(this);
        public Sprite Icon => _icon;
        public int Cooldown => _cooldown;
        public ChessTarget Target => _target;
        public IReadOnlyList<ChessSkillEffect> Effects => _effects;
        public FrameClip Effect => _effect;
        public AudioClip Sound => _sound;
        public float CastSeconds => _castSeconds;
        public float StripSeconds => _stripSeconds;

        // Tham số của dòng mô tả: {0} số ô của tầm hoặc của bước đi; {1}, {2} là Value, Turns của hiệu ứng đầu; {3}, {4} của hiệu ứng thứ hai.
        public string Description
        {
            get
            {
                var first = _effects.Length > 0 ? _effects[0] : default;
                var second = _effects.Length > 1 ? _effects[1] : default;
                return string.Format(GameText.Name(this, "desc"), _target == ChessTarget.Move ? first.MoveLimit : _rangeCells,
                    first.Value, first.Turns, second.Value, second.Turns);
            }
        }

        public ChessSkillData ToData()
        {
            var data = new ChessSkillData
            {
                Id = Id, Cooldown = _cooldown, Target = (int)_target, Range = (int)_range, RangeCells = _rangeCells, Area = (int)_area,
            };
            foreach (var e in _effects)
                data.Effects.Add(new ChessEffectData
                {
                    Kind = (int)e.Kind, Value = e.Value, Turns = e.Turns, OnAllies = e.OnAllies,
                    MoveClass = (int)e.MoveClass, MoveLimit = e.MoveLimit, IgnoreBlockers = e.IgnoreBlockers,
                });
            return data;
        }

        public List<string> Validate()
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(Id)) errors.Add("Id: must not be blank");
            if (_cooldown < 1) errors.Add($"Cooldown: must be >= 1, found {_cooldown}");
            if (_rangeCells < 0) errors.Add($"RangeCells: must be >= 0, found {_rangeCells}");
            if (_effects.Length == 0) errors.Add("Effects: needs at least one effect");
            for (var i = 0; i < _effects.Length; i++)
            {
                var error = CheckEffect(_effects[i]);
                if (error != null) errors.Add($"Effects[{i}]: {error}");
            }

            return errors;
        }

        private string CheckEffect(ChessSkillEffect e)
        {
            if (e.MoveLimit < 0) return "MoveLimit must be >= 0";
            var moves = e.Kind == ChessEffectKind.MoveAs || e.Kind == ChessEffectKind.DoubleMove;
            if (moves != (_target == ChessTarget.Move)) return $"{e.Kind} does not work with target {_target}";
            if (moves || e.Kind == ChessEffectKind.ExtraMoveOnKill) return null;

            if (_target == ChessTarget.Enemy && e.OnAllies) return "target Enemy needs OnAllies off";
            if (_target is ChessTarget.Self or ChessTarget.Ally or ChessTarget.AllyOther && !e.OnAllies) return $"target {_target} needs OnAllies on";
            if (e.Kind == ChessEffectKind.Stun) return e.Turns == 1 ? null : $"Stun must last 1 turn, found {e.Turns}";
            if (e.Value < 1) return $"Value must be >= 1, found {e.Value}";
            var lasts = e.Kind is ChessEffectKind.AttackPercent or ChessEffectKind.TakenPercent or ChessEffectKind.CritBonus;
            return lasts && e.Turns < 1 ? $"Turns must be >= 1, found {e.Turns}" : null;
        }

        private void OnValidate()
        {
            foreach (var error in Validate()) Debug.LogWarning($"{name} - {error}", this);
        }
    }
}
