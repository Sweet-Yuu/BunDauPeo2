using System;
using System.Collections.Generic;
using System.Text;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Hồ sơ khách quen (spec redesign 8, mockup 6), mở từ mục "Khách quen" của Menu quán: mỗi khách một hàng (tên, mức, thanh điểm,
    // 4 đoạn cốt truyện mở theo mức, đoạn chưa mở ghi điều kiện). Bản Phiên 4; lưới 3 khách đầy đủ làm ở Phiên 5.
    public class GuestProfilePage : MonoBehaviour, IHubPage
    {
        [SerializeField] private Button _openButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private GameObject _root;
        [SerializeField] private Text _emptyText;
        [SerializeField] private RectTransform _listRoot;
        [SerializeField] private GuestProfileRow _rowTemplate;
        [SerializeField] private float _rowHeight = 300f;

        private readonly List<GuestProfileRow> _rows = new();
        private RestaurantService _service;
        private readonly StringBuilder _story = new();

        public bool IsOpen => _root != null && _root.activeSelf;

        private void OnEnable()
        {
            if (!HasAllReferences()) return;
            try
            {
                _service = ServiceLocator.Get<RestaurantService>();
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"{nameof(GuestProfilePage)}: {e.Message}", this);
                _service = null;
                return;
            }
            _openButton.onClick.AddListener(Open);
            _closeButton.onClick.AddListener(Close);
            _root.SetActive(false);
        }

        private void OnDisable()
        {
            if (_service == null) return;
            _openButton.onClick.RemoveListener(Open);
            _closeButton.onClick.RemoveListener(Close);
            _service = null;
        }

        private bool HasAllReferences()
        {
            var ok = _openButton != null && _closeButton != null && _root != null && _emptyText != null && _listRoot != null && _rowTemplate != null;
            if (!ok) Debug.LogError($"{nameof(GuestProfilePage)}: a serialized reference is not assigned.", this);
            return ok;
        }

        public void Open()
        {
            foreach (var row in _rows) Destroy(row.gameObject);
            _rows.Clear();
            var customers = _service.Config.Iconic != null ? _service.Config.Iconic.Customers : null;
            _emptyText.text = UiText.Get("iconic.profile_empty");
            _emptyText.gameObject.SetActive(customers == null || customers.Count == 0 || _service.Affinity == null);
            if (!_emptyText.gameObject.activeSelf)
            {
                for (var i = 0; i < customers.Count; i++)
                {
                    if (customers[i] == null) continue;
                    var row = Instantiate(_rowTemplate, _listRoot, false);
                    var rect = (RectTransform)row.transform;
                    rect.anchoredPosition = new Vector2(0f, -i * _rowHeight);
                    row.gameObject.SetActive(true);
                    Fill(row, customers[i]);
                    _rows.Add(row);
                }
            }
            _root.SetActive(true);
        }

        public void Close()
        {
            if (_root != null) _root.SetActive(false);
        }

        private void Fill(GuestProfileRow row, IconicCustomerDefinition customer)
        {
            var affinity = _service.Affinity;
            var level = affinity.Level(customer.Id);
            row.NameText.text = customer.DisplayName;
            row.LevelText.text = IconicText.LevelLine(level);
            row.PointsText.text = IconicText.PointsLine(affinity, customer.Id);
            row.Bar.fillAmount = IconicText.Progress(affinity, customer.Id);
            _story.Clear();
            var unlocked = affinity.StoryUnlocked(customer.Id);
            for (var i = 0; i < IconicCustomerDefinition.StoryCount; i++)
            {
                if (i > 0) _story.Append('\n');
                if (i < unlocked)
                {
                    var text = customer.Story(i);
                    _story.Append(i + 1).Append(". ").Append(string.IsNullOrEmpty(text) ? UiText.Get("iconic.story_empty") : text);
                }
                else
                {
                    _story.Append(i + 1).Append(". ").Append(UiText.Format("iconic.story_locked", IconicText.LevelName(i + 1)));
                }
            }
            row.StoryText.text = _story.ToString();
        }
    }
}
