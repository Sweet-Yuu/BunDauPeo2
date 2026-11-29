using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using UnityEngine;

namespace BunDauPeo.Combat
{
    // Một chapter của Bản đồ: tiêu đề, các màn đúng thứ tự trên map, nền map. Server không biết chapter (danh sách màn vẫn phẳng).
    [CreateAssetMenu(menuName = "BunDauPeo/Combat/Chapter")]
    public class ChapterDefinition : GameDefinition
    {
        [SerializeField] private int _part;
        [SerializeField] private int _number = 1;
        [SerializeField] private string _title;
        [SerializeField] private string _titleEn;
        [SerializeField] private string _summary;
        [SerializeField] private string _summaryEn;
        [SerializeField] private StageDefinition[] _stages = Array.Empty<StageDefinition>();
        [SerializeField] private Color _mapTint = Color.gray;
        // Trống cho tới khi có art thật; view dùng nếu có.
        [SerializeField] private Sprite _mapSprite;
        // Tuỳ chọn: trống = zíc-zắc mặc định, có thì đúng một toạ độ mỗi màn.
        [SerializeField] private Vector2[] _nodePositions = Array.Empty<Vector2>();

        public int Part => _part;
        public int Number => _number;
        public string Title => GameLanguage.Pick(_title, _titleEn);
        public string Summary => GameLanguage.Pick(_summary, _summaryEn);
        public IReadOnlyList<StageDefinition> Stages => _stages;
        public Color MapTint => _mapTint;
        public Sprite MapSprite => _mapSprite;
        public IReadOnlyList<Vector2> NodePositions => _nodePositions;

        // Mỗi lỗi bắt đầu bằng tên field. Lỗi riêng của từng màn (kể cả IsBoss trên màn Story) do StageDefinition.Validate báo.
        public List<string> Validate()
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(Id)) errors.Add("Id: must not be blank");
            if (_number < 1) errors.Add("Number: must be >= 1");
            if (_part < 0) errors.Add("Part: must be >= 0");
            if (string.IsNullOrWhiteSpace(_title)) errors.Add("Title: must not be blank");
            if (string.IsNullOrWhiteSpace(_titleEn)) errors.Add("TitleEn: must not be blank");
            if (_nodePositions.Length != 0 && _nodePositions.Length != _stages.Length)
                errors.Add($"NodePositions: must be empty or have {_stages.Length} entries, found {_nodePositions.Length}");

            if (_stages.Length == 0)
            {
                errors.Add("Stages: a chapter needs at least one stage");
                return errors;
            }

            var bossCount = 0;
            var lastBattle = -1;
            for (var i = 0; i < _stages.Length; i++)
            {
                var stage = _stages[i];
                if (stage == null)
                {
                    errors.Add($"Stages[{i}]: missing reference");
                    continue;
                }

                if (stage.Kind == StageKind.Battle) lastBattle = i;
                if (stage.IsBoss) bossCount++;
            }

            if (bossCount > 1) errors.Add("Stages: at most one boss stage per chapter");
            for (var i = 0; i < _stages.Length; i++)
            {
                var stage = _stages[i];
                if (stage != null && stage.IsBoss && stage.Kind == StageKind.Battle && i != lastBattle)
                    errors.Add($"Stages[{i}]: the boss must be the last Battle of the chapter");
            }

            return errors;
        }

        // Không phải lỗi: map dài quá khó đọc.
        public List<string> Warnings(int maxStages)
        {
            var warnings = new List<string>();
            if (_stages.Length > maxStages) warnings.Add($"Stages: {_stages.Length} stages is above the advised {maxStages}");
            return warnings;
        }

        private void OnValidate()
        {
            foreach (var error in Validate()) Debug.LogWarning($"{name} - {error}", this);
        }
    }
}
