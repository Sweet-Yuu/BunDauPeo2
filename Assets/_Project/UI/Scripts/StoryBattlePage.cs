using System;
using System.Linq;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Trang Màn đánh của màn Cốt truyện (mockup B1): tab chương bên trái, 10 dòng đoạn truyện bên phải (2 cột). Đoạn mở: câu truyện + Xem / Xem lại
    // (chưa xem: nút xanh + dấu Mới); đoạn khoá: "???" + "Qua màn x-y". Phát bằng StoryPlayerPopup; phát hết hoặc Bỏ qua = đã xem.
    public class StoryBattlePage : MonoBehaviour
    {
        private static Color RowOpen => UiPalette.Current.Common.RowOpen;
        private static Color RowLocked => UiPalette.Current.Common.RowLocked;
        private static Color TabOn => UiPalette.Current.Hub.StoryTabOn;
        private static Color TabOff => UiPalette.Current.Common.Muted;
        private static Color Watch => UiPalette.Current.Hub.StoryWatch;
        private static Color WatchNew => UiPalette.Current.Hub.StoryWatchNew;

        [SerializeField] private Button[] _chapterTabs;
        [SerializeField] private Text[] _chapterTabTexts;
        [SerializeField] private StoryRowView[] _rows;
        [SerializeField] private StoryPlayerPopup _player;

        private CombatService _combat;
        private int _chapter;

        public bool HasAllReferences => _chapterTabs != null && _chapterTabTexts != null && _rows != null && _player != null
                                         && _chapterTabs.Length == _chapterTabTexts.Length
                                         && Array.TrueForAll(_chapterTabs, b => b != null) && Array.TrueForAll(_chapterTabTexts, t => t != null)
                                         && Array.TrueForAll(_rows, r => r != null && r.HasAllReferences);

        private void OnEnable()
        {
            if (!HasAllReferences)
            {
                Debug.LogError($"{nameof(StoryBattlePage)}: a serialized reference is not assigned.", this);
                return;
            }
            if (!ServiceLocator.TryGet(out _combat)) return;
            for (var i = 0; i < _chapterTabs.Length; i++)
            {
                var index = i;
                _chapterTabs[i].onClick.AddListener(() => Select(index));
            }
            Select(Math.Min(_chapter, Math.Max(0, _combat.Chapters.Count - 1)));
        }

        private void OnDisable()
        {
            if (_chapterTabs != null) foreach (var tab in _chapterTabs) if (tab != null) tab.onClick.RemoveAllListeners();
            _combat = null;
        }

        public void Select(int chapter)
        {
            _chapter = chapter;
            Refresh();
        }

        public void Refresh()
        {
            if (_combat == null) return;
            var progress = _combat.Progress;
            var chapters = _combat.Chapters;
            for (var c = 0; c < _chapterTabs.Length; c++)
            {
                var exists = c < chapters.Count;
                _chapterTabs[c].gameObject.SetActive(exists);
                if (!exists) continue;
                var stages = chapters.Stages(c);
                var opened = stages.Count(s => progress.IsStoryOpen(s.Id));
                var total = stages.Count(s => progress.HasStory(s.Id));
                _chapterTabTexts[c].text = UiText.Format("story.stage_chapter", c + 1, opened, total);
                _chapterTabs[c].targetGraphic.color = c == _chapter ? TabOn : TabOff;
            }

            var list = chapters.Count > _chapter ? chapters.Stages(_chapter) : null;
            for (var i = 0; i < _rows.Length; i++)
            {
                var stage = list != null && i < list.Count ? list[i] : null;
                _rows[i].gameObject.SetActive(stage != null);
                if (stage != null) Fill(_rows[i], stage, progress);
            }
        }

        private void Fill(StoryRowView row, StageDefinition stage, StageProgressService progress)
        {
            var label = StoryUnlockPresenter.StageLabel(stage.Id);
            var open = progress.IsStoryOpen(stage.Id);
            var isNew = progress.IsStoryNew(stage.Id);
            row.PartText.text = UiText.Format("story.stage_label", label);
            row.TitleText.text = open ? Sentence(stage.Story) : UiText.Get("story.unknown_title");
            row.StatusText.text = open ? "" : UiText.Format("story.stage_locked", label);
            row.Back.color = open ? RowOpen : RowLocked;
            row.PlayButton.gameObject.SetActive(open);
            row.PlayLabel.text = UiText.Get(isNew ? "story.watch" : "story.replay");
            row.PlayButton.targetGraphic.color = isNew ? WatchNew : Watch;
            row.NewBadge.SetActive(isNew);
            row.PlayButton.onClick.RemoveAllListeners();
            if (!open) return;
            var id = stage.Id;
            var script = stage.Story;
            row.PlayButton.onClick.AddListener(() => _player.Play(script, () =>
            {
                progress.MarkStorySeen(id);
                Refresh();
            }));
        }

        private static string Sentence(StoryScript script) => script.Count > 0 ? script.Text(0) : "";
    }
}
