using System;
using System.Collections.Generic;
using UnityEngine;

namespace BunDauPeo.Combat
{
    // Thể lực và danh sách màn, chương; số của trận cờ ở ChessConfig. Chỉnh trong Inspector, không cần sửa code.
    [CreateAssetMenu(menuName = "BunDauPeo/Combat/Combat Config")]
    public class CombatConfig : ScriptableObject
    {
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
        public int MaxStamina => _maxStamina;
        public int StaminaRegenSeconds => _staminaRegenSeconds;
        public int RewardStaminaCap => _rewardStaminaCap;

        // Mỗi lỗi bắt đầu bằng tên field ("MaxStamina: ...").
        public List<string> Validate()
        {
            var errors = new List<string>();
            if (_maxStamina < 1) errors.Add("MaxStamina: must be >= 1");
            if (_staminaRegenSeconds <= 0) errors.Add("StaminaRegenSeconds: must be > 0");

            CheckStages(errors);
            return errors;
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

        // Hợp các chapter theo thứ tự phải đúng bằng StageCatalog trừ ải ngoài chương (cùng phần tử, cùng thứ tự, mỗi màn đúng một chapter).
        private void CheckChapters(List<string> errors)
        {
            if (_chapters == null || _chapters.Items.Count == 0) return;

            foreach (var error in _chapters.Validate()) errors.Add($"Chapters: {error}");

            var stages = new List<StageDefinition>();
            foreach (var stage in _stages.Items)
                if (stage == null || !stage.OffChapter) stages.Add(stage);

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
                    if (flat >= stages.Count || stages[flat] != stage) mismatch = true;
                    flat++;
                }
            }

            if (mismatch || flat != stages.Count)
                errors.Add("Chapters: stages of all chapters in order must equal Stages exactly");
        }

        private void OnValidate()
        {
            foreach (var error in Validate()) Debug.LogWarning($"{name} - {error}", this);
        }
    }
}
