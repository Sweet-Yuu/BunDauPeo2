using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Characters
{
    // Số khởi điểm theo spec hành trình 3.2, 5.2, 5.3 (cả game cân bằng lại ở lần làm thứ hai); chỉnh trong Inspector, không cần sửa code.
    [CreateAssetMenu(menuName = "BunDauPeo/Characters/Level Config")]
    public class LevelConfig : ScriptableObject
    {
        [Header("Cấp người chơi")]
        [Tooltip("Dòng đầu là EXP từ cấp 1 lên cấp 2. Cấp tối đa = số dòng + 1.")]
        [SerializeField] private long[] _expToNext =
        {
            10, 10, 10, 40, 60, 80, 100, 120, 140,
            180, 200, 220, 240, 260, 280, 300, 320, 340, 360,
            380, 400, 420, 440, 460, 480, 500, 520, 540, 560,
        };
        [Tooltip("Thưởng lên cấp: Coin × cấp mới (server cộng).")]
        [SerializeField] private int _levelUpRewardCoinPerLevel = 200;
        [Tooltip("Lọ EXP tặng khi lên cấp: cấp mới dùng dòng đầu tiên có Up To Level từ cấp đó trở lên.")]
        [SerializeField] private LevelRewardData[] _levelRewards =
        {
            new() { UpToLevel = 10, ItemId = "item_exp_m", Count = 1 },
            new() { UpToLevel = 20, ItemId = "item_exp_m", Count = 2 },
            new() { UpToLevel = 30, ItemId = "item_exp_l", Count = 1 },
        };

        [Header("Cấp mèo")]
        [Tooltip("% chỉ số gốc cộng thêm cho mỗi cấp trên cấp 1 (HP, Attack, Defense).")]
        [SerializeField] private int _statPercentPerLevel = 2;
        [Tooltip("EXP để lên cấp đích T = T × khoản này.")]
        [SerializeField] private int _expPerTargetLevel = 20;
        [Tooltip("Coin cho mỗi điểm EXP bỏ vào mèo.")]
        [SerializeField] private int _coinPerExp = 3;
        [Tooltip("Trần cấp khi chưa thăng cấp, sau lần 1, sau lần 2… Nhiều hơn Ascensions đúng một dòng.")]
        [SerializeField] private int[] _characterLevelCaps = { 20, 30, 40 };
        [SerializeField] private AscensionData[] _ascensions =
        {
            new() { ItemId = "item_ascension_01", Count = 1, Coin = 2000 },
            new() { ItemId = "item_ascension_02", Count = 1, Coin = 5000 },
        };

        public int MaxPlayerLevel => _expToNext.Length + 1;
        public int StatPercentPerLevel => _statPercentPerLevel;
        public int LevelUpRewardCoinPerLevel => _levelUpRewardCoinPerLevel;
        public IReadOnlyList<LevelRewardData> LevelRewards => _levelRewards;
        public IReadOnlyList<AscensionData> Ascensions => _ascensions;

        public long ExpToNext(int level)
        {
            if (level < 1 || level >= MaxPlayerLevel) throw new ArgumentOutOfRangeException(nameof(level), level, $"Level must be 1 to {MaxPlayerLevel - 1}");
            return _expToNext[level - 1];
        }

        // Bản chép sâu: ai sửa GameData cũng không sửa vào asset.
        public LevelingData ToData() => JsonUtility.FromJson<LevelingData>(JsonUtility.ToJson(new LevelingData
        {
            MaxPlayerLevel = MaxPlayerLevel,
            ExpToNext = new List<long>(_expToNext),
            LevelUpRewardCoinPerLevel = _levelUpRewardCoinPerLevel,
            LevelRewards = new List<LevelRewardData>(_levelRewards),
            CharacterLevelCaps = new List<int>(_characterLevelCaps),
            ExpPerTargetLevel = _expPerTargetLevel,
            CoinPerExp = _coinPerExp,
            Ascensions = new List<AscensionData>(_ascensions),
        }));

        // Mỗi lỗi bắt đầu bằng tên field ("ExpToNext: ...").
        public List<string> Validate()
        {
            var errors = new List<string>();
            if (_expToNext.Any(e => e < 1)) errors.Add("ExpToNext: every line must be >= 1");
            if (_statPercentPerLevel < 0) errors.Add("StatPercentPerLevel: must be >= 0");
            if (_levelUpRewardCoinPerLevel < 0) errors.Add("LevelUpRewardCoinPerLevel: must be >= 0");
            for (var i = 0; i < _levelRewards.Length; i++)
                if (_levelRewards[i].Count < 1 || (i > 0 && _levelRewards[i].UpToLevel <= _levelRewards[i - 1].UpToLevel))
                    errors.Add($"LevelRewards: line {i + 1} needs Count >= 1 and a higher UpToLevel than the line before");
            if (_expPerTargetLevel < 1) errors.Add("ExpPerTargetLevel: must be >= 1");
            if (_coinPerExp < 0) errors.Add("CoinPerExp: must be >= 0");
            if (_characterLevelCaps.Length != _ascensions.Length + 1) errors.Add($"CharacterLevelCaps: needs {_ascensions.Length + 1} lines (Ascensions + 1), found {_characterLevelCaps.Length}");
            for (var i = 0; i < _characterLevelCaps.Length; i++)
                if (_characterLevelCaps[i] <= (i == 0 ? 0 : _characterLevelCaps[i - 1])) errors.Add($"CharacterLevelCaps: line {i + 1} must be higher than the one before");
            if (_ascensions.Any(a => a.Count < 1 || a.Coin < 0)) errors.Add("Ascensions: every line needs Count >= 1 and Coin >= 0");
            return errors;
        }

        private void OnValidate()
        {
            foreach (var error in Validate()) Debug.LogWarning($"{name} - {error}", this);
        }
    }
}
