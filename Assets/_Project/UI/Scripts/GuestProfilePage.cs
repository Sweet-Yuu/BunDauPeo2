using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Hồ sơ khách quen (spec redesign 8, mockup 6), mở từ mục "Khách quen" của Menu quán: cột trái là thẻ từng khách, bên phải là chi tiết khách đang chọn
    // (5 mức, thanh điểm, hệ số thưởng, 4 đoạn cốt truyện mở theo mức, bấm đoạn đã mở để xem lại bằng StoryPlayerPopup, đoạn chưa mở ghi điều kiện). Khách chưa gặp (0 điểm) hiện dấu hỏi.
    public class GuestProfilePage : MonoBehaviour, IHubPage
    {
        private static Color ChipOn => UiPalette.Current.Common.Gold;
        private static Color ChipOff => UiPalette.Current.Common.Muted;
        private static Color StoryOpen => UiPalette.Current.Restaurant.GuestStoryOpen;
        private static Color StoryLocked => UiPalette.Current.Restaurant.GuestStoryLocked;
        private static Color FrameOn => UiPalette.Current.Restaurant.GuestFrameOn;
        private static Color FrameOff => UiPalette.Current.Restaurant.GuestFrameOff;

        [SerializeField] private Button _openButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private GameObject _root;
        [SerializeField] private Text _emptyText;
        [SerializeField] private RectTransform _listRoot;
        [SerializeField] private GuestProfileRow _rowTemplate;
        [SerializeField] private float _rowHeight = 250f;
        [SerializeField] private GameObject _detailRoot;
        [SerializeField] private Text _detailTitle;
        [SerializeField] private Image[] _levelChips;
        [SerializeField] private Text[] _levelChipTexts;
        [SerializeField] private Image _bar;
        [SerializeField] private Text _pointsText;
        [SerializeField] private Image[] _storyBacks;
        [SerializeField] private Text[] _storyTexts;
        // Mỗi đoạn là nút "Xem lại" phát kịch bản bằng trình phát dùng chung.
        [SerializeField] private Button[] _storyButtons;
        [SerializeField] private StoryPlayerPopup _storyPlayer;
        // Dấu "Mới" của đoạn đã mở mà chưa xem (cùng cờ với trang Khách quen của màn Cốt truyện).
        [SerializeField] private GameObject[] _storyNewBadges;

        private readonly List<GuestProfileRow> _rows = new();
        private readonly List<IconicCustomerDefinition> _shown = new();
        private RestaurantService _service;
        private int _selected;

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
            var ok = _openButton != null && _closeButton != null && _root != null && _emptyText != null && _listRoot != null && _rowTemplate != null
                     && _detailRoot != null && _detailTitle != null && _levelChips != null && _levelChipTexts != null && _bar != null && _pointsText != null
                     && _storyBacks != null && _storyTexts != null && _storyButtons != null && _storyButtons.Length == _storyBacks.Length && _storyPlayer != null && _storyNewBadges != null && _storyNewBadges.Length == _storyBacks.Length && Array.TrueForAll(_storyNewBadges, b => b != null) && _levelChips.Length == _levelChipTexts.Length && _storyBacks.Length == _storyTexts.Length
                     && Array.TrueForAll(_levelChips, c => c != null) && Array.TrueForAll(_levelChipTexts, c => c != null)
                     && Array.TrueForAll(_storyBacks, c => c != null) && Array.TrueForAll(_storyTexts, c => c != null);
            if (!ok) Debug.LogError($"{nameof(GuestProfilePage)}: a serialized reference is not assigned.", this);
            return ok;
        }

        public void Open()
        {
            foreach (var row in _rows) Destroy(row.gameObject);
            _rows.Clear();
            _shown.Clear();
            var customers = _service.Config.Iconic != null ? _service.Config.Iconic.Customers : null;
            _emptyText.text = UiText.Get("iconic.profile_empty");
            var empty = customers == null || customers.Count == 0 || _service.Affinity == null;
            _emptyText.gameObject.SetActive(empty);
            _detailRoot.SetActive(!empty);
            if (!empty)
            {
                foreach (var customer in customers) if (customer != null) _shown.Add(customer);
                for (var i = 0; i < _shown.Count; i++)
                {
                    var index = i;
                    var row = Instantiate(_rowTemplate, _listRoot, false);
                    ((RectTransform)row.transform).anchoredPosition = new Vector2(0f, -i * _rowHeight);
                    row.gameObject.SetActive(true);
                    row.Button.onClick.AddListener(() => Select(index));
                    _rows.Add(row);
                }
                Select(Mathf.Clamp(_selected, 0, _shown.Count - 1));
            }
            _root.SetActive(true);
        }

        public void Close()
        {
            if (_root != null) _root.SetActive(false);
        }

        // Khách đã gặp khi có điểm thân thiết; mức Lạ với 0 điểm là chưa gặp.
        private bool Met(IconicCustomerDefinition customer) => _service.Affinity.Points(customer.Id) > 0;

        private void Select(int index)
        {
            _selected = index;
            for (var i = 0; i < _rows.Count; i++) FillRow(_rows[i], _shown[i], i == index);
            FillDetail(_shown[index]);
        }

        private void FillRow(GuestProfileRow row, IconicCustomerDefinition customer, bool selected)
        {
            var met = Met(customer);
            row.NameText.text = met ? customer.DisplayName : "?";
            row.LevelText.text = met ? IconicText.LevelLine(_service.Affinity.Level(customer.Id)) : "";
            if (customer.Sprite != null) row.Portrait.sprite = customer.Sprite;
            row.Frame.color = selected ? FrameOn : FrameOff;
        }

        private void FillDetail(IconicCustomerDefinition customer)
        {
            var affinity = _service.Affinity;
            var met = Met(customer);
            var level = affinity.Level(customer.Id);
            _detailTitle.text = met ? UiText.Format("iconic.profile_detail", customer.DisplayName, UiText.Get("iconic.game_" + customer.MiniGameId)) : UiText.Get("iconic.profile_unknown");
            for (var i = 0; i < _levelChips.Length; i++)
            {
                _levelChips[i].color = i <= level && met ? ChipOn : ChipOff;
                _levelChipTexts[i].text = IconicText.LevelName(i);
            }
            _bar.fillAmount = met ? IconicText.Progress(affinity, customer.Id) : 0f;
            _pointsText.text = met ? IconicText.PointsLine(affinity, customer.Id) + " · " + UiText.Format("iconic.reward_mult", affinity.RewardMultiplier(customer.Id)) : "";
            var unlocked = met ? affinity.StoryUnlocked(customer.Id) : 0;
            for (var i = 0; i < _storyTexts.Length; i++)
            {
                var script = customer.Story(i);
                _storyButtons[i].onClick.RemoveAllListeners();
                if (i < unlocked)
                {
                    var preview = script != null && script.Count > 0 ? script.Text(0) : "";
                    _storyTexts[i].text = (i + 1) + ". " + (string.IsNullOrEmpty(preview) ? UiText.Get("iconic.story_empty") : preview);
                    _storyNewBadges[i].SetActive(!affinity.IsStorySeen(customer.Id, i));
                    var index = i;
                    if (script != null && script.Count > 0)
                        _storyButtons[i].onClick.AddListener(() => _storyPlayer.Play(script, () =>
                        {
                            affinity.MarkStorySeen(customer.Id, index);
                            FillDetail(customer);
                        }));
                }
                else
                {
                    _storyNewBadges[i].SetActive(false);
                    _storyTexts[i].text = (i + 1) + ". " + UiText.Format("iconic.story_locked", IconicText.LevelName(i + 1));
                }
                _storyBacks[i].color = i < unlocked ? StoryOpen : StoryLocked;
                _storyButtons[i].interactable = i < unlocked && script != null && script.Count > 0;
            }
        }
    }
}
