using System;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Trang Khách quen của màn Cốt truyện (mockup 11): 3 cột khách, mỗi cột 4 đoạn. Đoạn mở: Xem (chưa xem, kèm dấu Mới) hoặc Xem lại;
    // đoạn khoá: mờ, tên ???, ghi mức cần đạt; khách chưa gặp: dấu hỏi. Phát bằng StoryPlayerPopup; phát hết hoặc Bỏ qua = đã xem.
    public class StoryRegularsPage : MonoBehaviour
    {
        private static Color RowOpen => UiPalette.Current.Common.RowOpen;
        private static Color RowLocked => UiPalette.Current.Common.RowLocked;

        [SerializeField] private StoryGuestColumn[] _columns;
        [SerializeField] private StoryPlayerPopup _player;

        private RestaurantService _service;

        public bool HasAllReferences => _columns != null && _player != null && Array.TrueForAll(_columns, c => c != null && c.HasAllReferences);

        private void OnEnable()
        {
            if (!HasAllReferences)
            {
                Debug.LogError($"{nameof(StoryRegularsPage)}: a serialized reference is not assigned.", this);
                return;
            }
            try
            {
                _service = ServiceLocator.Get<RestaurantService>();
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"{nameof(StoryRegularsPage)}: {e.Message}", this);
                return;
            }
            Refresh();
        }

        private void OnDisable() => _service = null;

        public void Refresh()
        {
            if (_service == null || _service.Affinity == null) return;
            var customers = _service.Config.Iconic != null ? _service.Config.Iconic.Customers : null;
            for (var c = 0; c < _columns.Length; c++)
            {
                var customer = customers != null && c < customers.Count ? customers[c] : null;
                _columns[c].gameObject.SetActive(customer != null);
                if (customer != null) Fill(_columns[c], customer);
            }
        }

        private void Fill(StoryGuestColumn column, IconicCustomerDefinition customer)
        {
            var affinity = _service.Affinity;
            var met = affinity.Points(customer.Id) > 0;
            var level = affinity.Level(customer.Id);
            column.NameText.text = met ? customer.DisplayName : "?";
            column.LevelText.text = met ? IconicText.LevelLine(level) : UiText.Get("iconic.profile_unknown");
            if (customer.Sprite != null) column.Portrait.sprite = customer.Sprite;
            column.Bar.fillAmount = met ? IconicText.Progress(affinity, customer.Id) : 0f;
            var unlocked = met ? affinity.StoryUnlocked(customer.Id) : 0;
            for (var i = 0; i < column.Rows.Length; i++)
            {
                var row = column.Rows[i];
                var script = customer.Story(i);
                var open = i < unlocked;
                var seen = affinity.IsStorySeen(customer.Id, i);
                row.PartText.text = UiText.Format("story.part", i + 1);
                row.TitleText.text = open ? (script != null && !string.IsNullOrEmpty(script.Title) ? script.Title : UiText.Get("story.part")) : UiText.Get("story.unknown_title");
                row.StatusText.text = open ? "" : UiText.Format("story.unlock_at", IconicText.LevelName(i + 1));
                row.Back.color = open ? RowOpen : RowLocked;
                row.PlayButton.gameObject.SetActive(open);
                row.PlayLabel.text = UiText.Get(seen ? "story.replay" : "story.watch");
                row.NewBadge.SetActive(open && !seen);
                row.PlayButton.onClick.RemoveAllListeners();
                if (!open || script == null || script.Count == 0) continue;
                var id = customer.Id;
                var index = i;
                row.PlayButton.onClick.AddListener(() => _player.Play(script, () =>
                {
                    _service.Affinity.MarkStorySeen(id, index);
                    Refresh();
                }));
            }
        }
    }
}
