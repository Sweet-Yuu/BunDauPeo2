using System;
using System.Collections.Generic;
using UnityEngine;

namespace BunDauPeo.Combat
{
    // Giá trị số được dùng làm chỉ số mảng và lưu: chỉ thêm ở cuối.
    public enum BattlePosition { Front = 0, Mid = 1, Back = 2 }

    // Sự kiện cho Aura (Energy): trúng đòn, dùng skill, đánh thường.
    public enum AuraEvent { Hit, Skill, Basic }

    // Tỉ lệ rút ba bậc lõi (Thường, Hiếm, Thần) của một wave; là trọng số, không cần cộng đủ 100.
    [Serializable]
    public struct CoreTierWeights
    {
        public float Common, Rare, Mythic;

        public CoreTierWeights(float common, float rare, float mythic)
        {
            Common = common;
            Rare = rare;
            Mythic = mythic;
        }
    }

    // Số khởi điểm theo spec Combat 3.4; chỉnh trong Inspector, không cần sửa code.
    [CreateAssetMenu(menuName = "BunDauPeo/Combat/Combat Config")]
    public class CombatConfig : ScriptableObject
    {
        [Header("Nhắm mục tiêu")]
        [SerializeField] private float _frontWeight = 3f;
        [SerializeField] private float _midWeight = 2f;
        [SerializeField] private float _backWeight = 1f;

        // Aura theo hàng (spec Combat 2 mục 4): mỗi hàng có một sự kiện chính nhận AuraMain, hai sự kiện kia nhận AuraSide.
        // Trước: trúng đòn; Giữa: dùng skill; Cuối: đánh thường. Số khởi điểm user chốt 2026-12-01 (20 / 5).
        [Header("Aura theo hàng")]
        [SerializeField] private int _auraMain = 20;
        [SerializeField] private int _auraSide = 5;

        // Chọn Lõi (spec mục 6): phiếu mỗi nhân vật nhận đầu wave, may mắn đầu wave 2, số ô Đồ, roll lại, giây AUTO tự chọn.
        [Header("Chọn Lõi")]
        [SerializeField] private int _ticketsPerWave = 2;
        [SerializeField] [Range(0f, 1f)] private float _luckyChance = 0.15f;
        [SerializeField] private int _luckyTickets = 2;
        [SerializeField] private int _slotCount = 6;
        [SerializeField] private int _rerollCount = 1;
        [SerializeField] private float _autoPickSeconds = 3f;
        // Phần tử i là wave i + 1; wave vượt mảng dùng phần tử cuối. Khởi điểm: wave 1 chủ yếu Thường, wave 3 nhiều Hiếm và Thần.
        [SerializeField] private CoreTierWeights[] _coreTierByWave =
        {
            new CoreTierWeights(80f, 18f, 2f),
            new CoreTierWeights(55f, 35f, 10f),
            new CoreTierWeights(30f, 45f, 25f),
        };

        [Header("Giới hạn")]
        // Cả trận; quá thì thua, chặn trận không bao giờ kết thúc vì hồi máu liên tục.
        [SerializeField] private int _maxRounds = 60;

        [Header("AUTO")]
        [SerializeField] private float _autoHealBelow = 0.7f;

        [Header("Thể lực")]
        [SerializeField] private int _maxStamina = 100;
        // Một điểm mỗi khoảng này; là mẫu số của StaminaService.
        [SerializeField] private int _staminaRegenSeconds = 300;
        // Trần khi nhận thể lực thưởng (nhiệm vụ); vượt MaxStamina được, không tự hồi khi còn vượt.
        [SerializeField] private int _rewardStaminaCap = 999;

        [Header("Màn")]
        [SerializeField] private StageCatalog _stages;
        // Chỉ thêm ở cuối. Tuỳ chọn: null/rỗng thì mọi màn là một chapter ảo (ChapterService).
        [SerializeField] private ChapterCatalog _chapters;
        // Chỉ để cảnh báo map dài (ChapterDefinition.Warnings), không phải lỗi.
        [SerializeField] private int _maxStagesPerChapter = 12;

        public StageCatalog Stages => _stages;
        public ChapterCatalog Chapters => _chapters;
        public int MaxStagesPerChapter => _maxStagesPerChapter;
        public float FrontWeight => _frontWeight;
        public float MidWeight => _midWeight;
        public float BackWeight => _backWeight;
        public int AuraMain => _auraMain;
        public int AuraSide => _auraSide;
        public int TicketsPerWave => _ticketsPerWave;
        public float LuckyChance => _luckyChance;
        public int LuckyTickets => _luckyTickets;
        public int SlotCount => _slotCount;
        public int RerollCount => _rerollCount;
        public float AutoPickSeconds => _autoPickSeconds;
        public IReadOnlyList<CoreTierWeights> CoreTierByWave => _coreTierByWave;
        public int MaxRounds => _maxRounds;
        public float AutoHealBelow => _autoHealBelow;
        public int MaxStamina => _maxStamina;
        public int StaminaRegenSeconds => _staminaRegenSeconds;
        public int RewardStaminaCap => _rewardStaminaCap;

        public float Weight(BattlePosition position) => position switch
        {
            BattlePosition.Front => _frontWeight,
            BattlePosition.Mid => _midWeight,
            BattlePosition.Back => _backWeight,
            _ => throw new ArgumentOutOfRangeException(nameof(position), position, null),
        };

        // Aura nhận được: sự kiện chính của hàng là AuraMain, còn lại AuraSide.
        public int AuraGain(BattlePosition position, AuraEvent evt)
        {
            var main = position switch
            {
                BattlePosition.Front => AuraEvent.Hit,
                BattlePosition.Mid => AuraEvent.Skill,
                BattlePosition.Back => AuraEvent.Basic,
                _ => throw new ArgumentOutOfRangeException(nameof(position), position, null),
            };
            return evt == main ? _auraMain : _auraSide;
        }

        // Trọng số bậc lõi của wave (chỉ số từ 0).
        public CoreTierWeights TierWeights(int waveIndex) =>
            _coreTierByWave[Math.Max(0, Math.Min(waveIndex, _coreTierByWave.Length - 1))];

        // Mỗi lỗi bắt đầu bằng tên field ("FrontWeight: ...", "MaxStamina: ...").
        public List<string> Validate()
        {
            var errors = new List<string>();

            // Viết dạng !(x > 0) để NaN cũng bị bắt.
            if (!(_frontWeight > 0f)) errors.Add("FrontWeight: must be > 0");
            if (!(_midWeight > 0f)) errors.Add("MidWeight: must be > 0");
            if (!(_backWeight > 0f)) errors.Add("BackWeight: must be > 0");

            if (_auraMain < 0) errors.Add("AuraMain: must be >= 0");
            if (_auraSide < 0) errors.Add("AuraSide: must be >= 0");
            if (_ticketsPerWave < 0) errors.Add("TicketsPerWave: must be >= 0");
            if (!(_luckyChance >= 0f && _luckyChance <= 1f)) errors.Add("LuckyChance: must be in [0, 1]");
            if (_luckyTickets < 0) errors.Add("LuckyTickets: must be >= 0");
            if (_slotCount < 1) errors.Add("SlotCount: must be >= 1");
            if (_rerollCount < 0) errors.Add("RerollCount: must be >= 0");
            if (!(_autoPickSeconds >= 0f)) errors.Add("AutoPickSeconds: must be >= 0");
            CheckCoreTiers(errors);

            if (_maxRounds < 1) errors.Add("MaxRounds: must be >= 1");
            if (!(_autoHealBelow > 0f && _autoHealBelow <= 1f)) errors.Add("AutoHealBelow: must be in (0, 1]");

            if (_maxStamina < 1) errors.Add("MaxStamina: must be >= 1");
            if (_staminaRegenSeconds <= 0) errors.Add("StaminaRegenSeconds: must be > 0");

            CheckStages(errors);
            return errors;
        }

        private void CheckCoreTiers(List<string> errors)
        {
            if (_coreTierByWave == null || _coreTierByWave.Length == 0)
            {
                errors.Add("CoreTierByWave: needs at least one entry");
                return;
            }

            for (var i = 0; i < _coreTierByWave.Length; i++)
            {
                var w = _coreTierByWave[i];
                if (!(w.Common >= 0f && w.Rare >= 0f && w.Mythic >= 0f && w.Common + w.Rare + w.Mythic > 0f))
                    errors.Add($"CoreTierByWave[{i}]: weights must be >= 0 and not all 0");
            }
        }

        private void CheckStages(List<string> errors)
        {
            if (_stages == null)
            {
                errors.Add("Stages: missing catalog");
                return;
            }

            if (_stages.Items.Count == 0) errors.Add("Stages: empty");
            foreach (var error in _stages.Validate()) errors.Add($"Stages: {error}");

            for (var i = 0; i < _stages.Items.Count; i++)
            {
                var stage = _stages.Items[i];
                if (stage == null) continue;
                var prefix = $"Stages[{i}] ({stage.Id})";
                foreach (var error in stage.Validate()) errors.Add($"{prefix}: {error}");
                // Màn mà thể lực tối đa không đủ trả thì không bao giờ vào được.
                if (stage.Kind == StageKind.Battle && stage.StaminaCost > _maxStamina)
                    errors.Add($"{prefix}: StaminaCost {stage.StaminaCost} is above MaxStamina {_maxStamina}");
            }

            CheckChapters(errors);
        }

        // Hợp các chapter theo thứ tự phải đúng bằng StageCatalog (cùng phần tử, cùng thứ tự, mỗi màn đúng một chapter).
        private void CheckChapters(List<string> errors)
        {
            if (_chapters == null || _chapters.Items.Count == 0) return;

            foreach (var error in _chapters.Validate()) errors.Add($"Chapters: {error}");

            var parts = new HashSet<(int, int)>();
            var flat = 0;
            var mismatch = false;
            for (var c = 0; c < _chapters.Items.Count; c++)
            {
                var chapter = _chapters.Items[c];
                if (chapter == null) continue;
                var prefix = $"Chapters[{c}] ({chapter.Id})";
                foreach (var error in chapter.Validate()) errors.Add($"{prefix}: {error}");
                if (!parts.Add((chapter.Part, chapter.Number)))
                    errors.Add($"{prefix}: duplicate (Part {chapter.Part}, Number {chapter.Number})");

                foreach (var stage in chapter.Stages)
                {
                    if (stage == null) continue;
                    if (flat >= _stages.Items.Count || _stages.Items[flat] != stage) mismatch = true;
                    flat++;
                }
            }

            if (mismatch || flat != _stages.Items.Count)
                errors.Add("Chapters: stages of all chapters in order must equal Stages exactly");
        }

        private void OnValidate()
        {
            foreach (var error in Validate()) Debug.LogWarning($"{name} - {error}", this);
        }
    }
}
