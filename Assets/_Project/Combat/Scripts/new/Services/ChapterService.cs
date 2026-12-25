using System;
using System.Collections.Generic;
using System.Linq;

namespace BunDauPeo.Combat
{
    public enum ChapterStatus { Unknown, Locked, Available, Cleared }

    // Trạng thái chapter suy thuần từ StageProgressService (không lưu gì), đọc lại mỗi lần nên Reset không để lại gì cũ.
    // Chapters null/rỗng: toàn bộ StageCatalog là một chapter ảo (Get trả null, HasChapters false, không banner).
    // shortcut: chapter ảo cho cấu hình thiếu catalog, gỡ khi mọi fixture có chapter.
    public sealed class ChapterService
    {
        private readonly CombatConfig _config;
        private readonly StageProgressService _progress;

        public ChapterService(CombatConfig config, StageProgressService progress)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _progress = progress ?? throw new ArgumentNullException(nameof(progress));
        }

        private ChapterCatalog Catalog => _config.Chapters;
        private bool HasStages => _config.Stages != null && _config.Stages.Items.Count > 0;

        public bool HasChapters => Catalog != null && Catalog.Items.Count > 0;
        public int Count => HasChapters ? Catalog.Items.Count : HasStages ? 1 : 0;

        // Null với chapter ảo hoặc chỉ số lạ.
        public ChapterDefinition Get(int index) =>
            HasChapters && index >= 0 && index < Catalog.Items.Count ? Catalog.Items[index] : null;

        public IReadOnlyList<StageDefinition> Stages(int index)
        {
            if (index < 0 || index >= Count) return Array.Empty<StageDefinition>();
            return HasChapters ? Catalog.Items[index].Stages : _config.Stages.Items.Where(s => s == null || !s.OffChapter).ToList();
        }

        public ChapterStatus GetStatus(int index)
        {
            var stages = Stages(index);
            if (stages.Count == 0 || stages[0] == null) return ChapterStatus.Unknown;
            if (_progress.GetStatus(stages[0].Id) == StageStatus.Locked) return ChapterStatus.Locked;
            return ClearedCount(index) == stages.Count ? ChapterStatus.Cleared : ChapterStatus.Available;
        }

        // Chỉ đếm màn của chapter này; id lạ trong ClearedStages không vào đây.
        public int ClearedCount(int index)
        {
            var count = 0;
            var stages = Stages(index);
            for (var i = 0; i < stages.Count; i++)
                if (stages[i] != null && _progress.GetStatus(stages[i].Id) == StageStatus.Cleared) count++;
            return count;
        }

        // Chapter chứa màn có id này, -1 nếu không có.
        public int IndexOfStage(string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            for (var c = 0; c < Count; c++)
            {
                var stages = Stages(c);
                for (var i = 0; i < stages.Count; i++)
                    if (stages[i] != null && stages[i].Id == id) return c;
            }

            return -1;
        }

        // Chapter chứa màn NEXT (màn mở đầu tiên chưa clear); hết màn thì chapter cuối.
        public int DefaultIndex()
        {
            for (var c = 0; c < Count; c++)
            {
                var stages = Stages(c);
                for (var i = 0; i < stages.Count; i++)
                    if (stages[i] != null && _progress.GetStatus(stages[i].Id) == StageStatus.Available) return c;
            }

            return Math.Max(0, Count - 1);
        }

        // Chapter khoá đầu tiên (xem được "???" nhưng không đi xa hơn), hoặc chapter cuối.
        public int MaxReachableIndex()
        {
            for (var c = 0; c < Count; c++)
                if (GetStatus(c) == ChapterStatus.Locked) return c;
            return Math.Max(0, Count - 1);
        }
    }
}
