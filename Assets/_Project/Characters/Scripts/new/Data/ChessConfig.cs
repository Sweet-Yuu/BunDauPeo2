using System;
using System.Collections.Generic;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Characters
{
    // Khoảng chuẩn cấp 1 của một class (spec Trận cờ 3.1). x là nhỏ nhất, y là lớn nhất, tính cả hai đầu.
    [Serializable]
    public struct ChessClassRange
    {
        public ChessClass Class;
        public int Slots;
        [Tooltip("Tối đa mấy quân class này trong đội; 0: không giới hạn")] public int MaxCount;
        public Vector2Int Hp;
        public Vector2Int Attack;
        public Vector2Int Crit;
    }

    // Số chung của trận cờ. % mỗi cấp và mỗi sao dùng chung với màn nâng cấp, nằm ở LevelConfig và StarConfig.
    [CreateAssetMenu(menuName = "BunDauPeo/Characters/Chess Config")]
    public class ChessConfig : ScriptableObject
    {
        [SerializeField, Tooltip("Hết số lượt này mà chưa hạ Vua địch thì thua")] private int _turnLimit = 50;
        [SerializeField, Tooltip("150: chí mạng gây gấp rưỡi")] private int _critPercent = 150;
        [SerializeField, Tooltip("Đầu trận Ulti phải chờ mấy nước")] private int _ultimateStartCooldown = 2;
        [SerializeField, Tooltip("Số chỗ của một đội")] private int _slotLimit = 6;
        [SerializeField] private ChessClassRange[] _classes =
        {
            Range(ChessClass.King, 1, 1, 280, 320, 12, 18, 0, 5),
            Range(ChessClass.Queen, 2, 1, 135, 165, 36, 44, 15, 25),
            Range(ChessClass.Rook, 1, 0, 155, 185, 26, 32, 5, 10),
            Range(ChessClass.Bishop, 1, 0, 90, 110, 22, 28, 10, 15),
            Range(ChessClass.Knight, 1, 0, 105, 130, 30, 36, 20, 30),
            Range(ChessClass.Pawn, 1, 0, 60, 80, 15, 20, 5, 15),
        };

        private static ChessClassRange Range(ChessClass c, int slots, int max, int hp0, int hp1, int attack0, int attack1, int crit0, int crit1) => new()
        {
            Class = c, Slots = slots, MaxCount = max, Hp = new Vector2Int(hp0, hp1), Attack = new Vector2Int(attack0, attack1), Crit = new Vector2Int(crit0, crit1),
        };

        public ChessRulesData ToData(int percentPerLevel, int percentPerStar)
        {
            var data = new ChessRulesData
            {
                TurnLimit = _turnLimit, CritPercent = _critPercent, UltimateStartCooldown = _ultimateStartCooldown, SlotLimit = _slotLimit,
                PercentPerLevel = percentPerLevel, PercentPerStar = percentPerStar,
            };
            foreach (var c in _classes) data.Classes.Add(new ChessClassData { Class = (int)c.Class, Slots = c.Slots, MaxCount = c.MaxCount });
            return data;
        }

        // Chỉ nhắc, không chặn: khoảng là gợi ý khi tạo nhân vật (spec 3.1).
        public List<string> RangeWarnings(CharacterDefinition c)
        {
            var warnings = new List<string>();
            var i = Array.FindIndex(_classes, k => k.Class == c.ChessClass);
            if (i < 0) return warnings;
            Check(warnings, "Máu", c.ChessHp, _classes[i].Hp);
            Check(warnings, "Tấn công", c.ChessAttack, _classes[i].Attack);
            Check(warnings, "Chí mạng", c.ChessCrit, _classes[i].Crit);
            return warnings;
        }

        private static void Check(List<string> warnings, string label, int value, Vector2Int range)
        {
            if (value < range.x || value > range.y) warnings.Add($"{label} {value} nằm ngoài khoảng {range.x}–{range.y} của class này.");
        }

        public List<string> Validate()
        {
            var errors = new List<string>();
            if (_turnLimit < 1) errors.Add($"TurnLimit: must be >= 1, found {_turnLimit}");
            if (_critPercent < 100) errors.Add($"CritPercent: must be >= 100, found {_critPercent}");
            if (_ultimateStartCooldown < 0) errors.Add($"UltimateStartCooldown: must be >= 0, found {_ultimateStartCooldown}");
            if (_slotLimit < 2) errors.Add($"SlotLimit: must be >= 2, found {_slotLimit}");
            for (var k = ChessClass.King; k <= ChessClass.Pawn; k++)
                if (Array.FindAll(_classes, c => c.Class == k).Length != 1) errors.Add($"Classes: needs exactly one {k} row");
            foreach (var c in _classes)
                if (c.Slots < 1 || c.MaxCount < 0) errors.Add($"Classes: {c.Class} needs Slots >= 1 and MaxCount >= 0");
            return errors;
        }

        private void OnValidate()
        {
            foreach (var error in Validate()) Debug.LogWarning($"{name} - {error}", this);
        }
    }
}
