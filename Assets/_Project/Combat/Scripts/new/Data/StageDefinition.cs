using System;
using System.Collections.Generic;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Combat
{
    // Giá trị số được lưu trong asset: chỉ thêm ở cuối.
    public enum StageKind { Battle = 0, Story = 1 }

    // Một quân địch trên bàn cờ. Cột 0–5 từ trái sang, hàng 0 là hàng đầu của người chơi, hàng 5 là hàng cuối phía địch.
    // Máu, Tấn công, Chí mạng gõ thẳng ở đây và là số trong trận (spec Trận cờ 3.1, user chốt 2026-12-25); Character chỉ quyết định class, hình, chiêu.
    [Serializable]
    public struct ChessEnemy
    {
        public CharacterDefinition Character;
        [Tooltip("Chỉ là chữ hiển thị (\"cấp N\"), không ảnh hưởng chỉ số. Chỉ số gõ ở Hp, Attack, Crit Percent.")]
        public int Level;
        public int Column;
        public int Row;
        [Tooltip("Máu trong trận, đúng số gõ vào (1 tới 1.000.000). Không nhân cấp, không theo khoảng class.")]
        public int Hp;
        [Tooltip("Tấn công trong trận, đúng số gõ vào (0 tới 1.000.000).")]
        public int Attack;
        [Tooltip("Chí mạng %, đúng số gõ vào (0 tới 100).")]
        public int CritPercent;
    }

    // Màn Story không có đợt, không tốn thể lực, không thưởng; tên là chữ giữ chỗ cho cốt truyện.
    [CreateAssetMenu(menuName = "BunDauPeo/Combat/Stage")]
    public class StageDefinition : GameDefinition
    {
        [SerializeField] private StageKind _kind;
        [SerializeField] private WaveDefinition[] _waves = Array.Empty<WaveDefinition>();
        [SerializeField] private int _staminaCost;
        // Item thưởng (spec Item 5.2): Id phải có trong ItemCatalog, không nhóm Dish (GameDataBuilder.Validate).
        // Giữ tên field cũ để không mất số đã nhập (spec Trận cờ 8).
        [Header("Thưởng cố định (mọi lần thắng)")]
        [SerializeField] private CurrencyAmount[] _repeatReward = Array.Empty<CurrencyAmount>();
        [SerializeField] private ItemCount[] _repeatItems = Array.Empty<ItemCount>();
        [Header("Thưởng một lần (cộng thêm lần đầu)")]
        [SerializeField] private CurrencyAmount[] _firstClearReward = Array.Empty<CurrencyAmount>();
        [SerializeField] private ItemCount[] _firstClearItems = Array.Empty<ItemCount>();
        [Header("Trận cờ")]
        [SerializeField] private int _recommendedLevel;
        [SerializeField] private ChessAiLevel _aiLevel;
        [SerializeField] private ChessEnemy[] _chessEnemies = Array.Empty<ChessEnemy>();
        [Header("Khác")]
        // Cờ trên màn đánh, không phải loại màn mới; chỉ để Bản đồ vẽ nút thủ lĩnh (server không biết).
        [SerializeField] private bool _isBoss;
        // Đoạn cốt truyện mở khi thắng màn lần đầu (demo, dữ liệu tạm); trống = màn không có truyện.
        [SerializeField] private StoryScript _story;

        public string DisplayName => GameText.Name(this);
        public StageKind Kind => _kind;
        public IReadOnlyList<WaveDefinition> Waves => _waves;
        public int StaminaCost => _staminaCost;
        public IReadOnlyList<CurrencyAmount> FirstClearReward => _firstClearReward;
        public IReadOnlyList<CurrencyAmount> RepeatReward => _repeatReward;
        public IReadOnlyList<ItemCount> FirstClearItems => _firstClearItems;
        public IReadOnlyList<ItemCount> RepeatItems => _repeatItems;
        public bool IsBoss => _isBoss;
        public StoryScript Story => _story;
        public int RecommendedLevel => _recommendedLevel;
        public ChessAiLevel AiLevel => _aiLevel;
        public IReadOnlyList<ChessEnemy> Enemies => _chessEnemies;

        // Mỗi lỗi bắt đầu bằng tên field ("Waves[0].Enemies[1]: ...", "FirstClearReward[1]: ...").
        public List<string> Validate()
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(Id)) errors.Add("Id: must not be blank");

            if (_kind == StageKind.Battle)
            {
                if (_waves.Length == 0) errors.Add("Waves: a Battle needs at least one wave");
                for (var i = 0; i < _waves.Length; i++) CheckWave(errors, i, _waves[i]);
                if (_staminaCost < 1) errors.Add("StaminaCost: a Battle needs >= 1");
                if (_firstClearReward.Length == 0) errors.Add("FirstClearReward: a Battle needs a first-clear reward");
            }
            else
            {
                if (_waves.Length != 0) errors.Add("Waves: a Story has no waves");
                if (_staminaCost != 0) errors.Add("StaminaCost: a Story must be 0");
                if (_firstClearReward.Length != 0) errors.Add("FirstClearReward: a Story has no reward");
                if (_repeatReward.Length != 0) errors.Add("RepeatReward: a Story has no reward");
                if (_firstClearItems.Length != 0 || _repeatItems.Length != 0) errors.Add("Items: a Story has no reward");
                if (_isBoss) errors.Add("IsBoss: only a Battle can be a boss stage");
            }

            CheckRewardLines(errors, "FirstClearReward", _firstClearReward);
            CheckRewardLines(errors, "RepeatReward", _repeatReward);
            // Màn chưa có quân địch (chương 2) thì chưa đánh cờ được, không phải dữ liệu hỏng.
            if (_chessEnemies.Length > 0) CheckChessEnemies(errors);
            return errors;
        }

        // Spec Trận cờ 4.1: đúng một Vua, mỗi quân một ô, trừ hai hàng của người chơi.
        private void CheckChessEnemies(List<string> errors)
        {
            if (_recommendedLevel < 1) errors.Add($"RecommendedLevel: must be >= 1, found {_recommendedLevel}");
            // Khó xét nhiều thế cờ: server phải tính lại mọi nước của địch nên chưa dùng được cho màn (spec 5.3).
            if (_aiLevel == ChessAiLevel.Hard) errors.Add("AiLevel: Hard is only for the player's Auto button");
            var kings = 0;
            var used = new HashSet<(int, int)>();
            for (var i = 0; i < _chessEnemies.Length; i++)
            {
                var e = _chessEnemies[i];
                var prefix = $"Enemies[{i}]";
                if (e.Character == null) errors.Add($"{prefix}: missing character");
                else if (e.Character.ChessClass == ChessClass.King) kings++;
                if (e.Level < 1) errors.Add($"{prefix}: Level must be >= 1, found {e.Level}");
                // Chỉ chặn số vô nghĩa; không có khoảng theo class cho địch (user 2026-12-25).
                if (e.Hp < 1 || e.Hp > ChessEnemyLimits.MaxStat) errors.Add($"{prefix}: Hp must be 1..{ChessEnemyLimits.MaxStat}, found {e.Hp}");
                if (e.Attack < 0 || e.Attack > ChessEnemyLimits.MaxStat) errors.Add($"{prefix}: Attack must be 0..{ChessEnemyLimits.MaxStat}, found {e.Attack}");
                if (e.CritPercent < 0 || e.CritPercent > 100) errors.Add($"{prefix}: CritPercent must be 0..100, found {e.CritPercent}");
                if (e.Column < 0 || e.Column >= ChessBoard.Size || e.Row < 2 || e.Row >= ChessBoard.Size)
                    errors.Add($"{prefix}: cell ({e.Column}, {e.Row}) must be column 0..5, row 2..5");
                if (!used.Add((e.Column, e.Row))) errors.Add($"{prefix}: cell ({e.Column}, {e.Row}) is taken");
            }

            if (kings != 1) errors.Add($"Enemies: needs exactly one King, found {kings}");
        }

        private static void CheckWave(List<string> errors, int index, WaveDefinition wave)
        {
            var count = wave.Enemies.Count;
            if (count < 1 || count > WaveDefinition.MaxEnemies)
                errors.Add($"Waves[{index}]: must have 1..{WaveDefinition.MaxEnemies} enemies, found {count}");

            for (var j = 0; j < count; j++)
            {
                var enemy = wave.Enemies[j];
                var prefix = $"Waves[{index}].Enemies[{j}]";
                if (enemy == null) errors.Add($"{prefix}: missing reference");
                else foreach (var error in enemy.Validate()) errors.Add($"{prefix}: {error}");
            }
        }

        // Coin thưởng màn được phép từ Kattery v2 (spec Item 5.2).
        private static void CheckRewardLines(List<string> errors, string field, CurrencyAmount[] lines)
        {
            for (var i = 0; i < lines.Length; i++)
            {
                if (lines[i].Amount <= 0) errors.Add($"{field}[{i}]: Amount must be > 0");
            }
        }

        private void OnValidate()
        {
            foreach (var error in Validate()) Debug.LogWarning($"{name} - {error}", this);
        }
    }
}
