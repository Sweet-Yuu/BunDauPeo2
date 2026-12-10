using System;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Popup "Cốt truyện mới!" (spec redesign 8.1, mockup 13): lấy đoạn mở khoá từ RestaurantService.StoryUnlocks khi người chơi đang ở màn quán và
    // không popup nào chặn (Kết quả mini game, giới thiệu, sự kiện, trình phát). Xem = phát bằng StoryPlayerPopup (xong thì đánh dấu đã xem);
    // Huỷ = đóng, đoạn vẫn "chưa xem" nên còn dấu Mới ở thẻ, chấm đỏ ở ô Cốt truyện và dòng trong Alerts.
    public class StoryUnlockPresenter : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private Image _portrait;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _bodyText;
        [SerializeField] private Text _lineText;
        [SerializeField] private Text _needText;
        // Dòng quà nội thất của đoạn 4 (tuỳ chọn); ẩn khi đoạn không có quà.
        [SerializeField] private Text _giftText;
        [SerializeField] private Button _watchButton;
        [SerializeField] private Button _cancelButton;
        [SerializeField] private StoryPlayerPopup _player;
        [SerializeField] private IconicIntroPopup _intro;

        private RestaurantService _service;
        private StoryUnlock _current;

        public bool IsOpen => _root != null && _root.activeSelf;

        // Luật chặn thuần (test được): chỉ hiện khi đang xem quán và không popup nào khác mở.
        public static bool Blocked(bool watching, bool eventOpen, bool introOpen, bool playerOpen, bool popupOpen) =>
            !watching || eventOpen || introOpen || playerOpen || popupOpen;

        private void OnEnable()
        {
            if (_root == null || _portrait == null || _titleText == null || _bodyText == null || _lineText == null || _needText == null
                || _watchButton == null || _cancelButton == null || _player == null)
            {
                Debug.LogError($"{nameof(StoryUnlockPresenter)}: a serialized reference is not assigned.", this);
                enabled = false;
                return;
            }
            try
            {
                _service = ServiceLocator.Get<RestaurantService>();
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"{nameof(StoryUnlockPresenter)}: {e.Message}", this);
                enabled = false;
                return;
            }
            _watchButton.onClick.AddListener(Watch);
            _cancelButton.onClick.AddListener(Close);
            _root.SetActive(false);
        }

        private void OnDisable()
        {
            if (_watchButton != null) _watchButton.onClick.RemoveListener(Watch);
            if (_cancelButton != null) _cancelButton.onClick.RemoveListener(Close);
            _service = null;
        }

        private void Update()
        {
            if (_service == null || _service.StoryUnlocks.Count == 0) return;
            var blocked = Blocked(_service.IsWatching, _service.Events?.Active != null, _intro != null && _intro.IsOpen, _player.IsOpen, IsOpen);
            if (_service.StoryUnlocks.TryTake(blocked, out var unlock)) Show(unlock);
        }

        private void Show(StoryUnlock unlock)
        {
            var customer = _service.Config.Iconic?.Find(unlock.CustomerId);
            if (customer == null) return;
            _current = unlock;
            if (customer.Sprite != null) _portrait.sprite = customer.Sprite;
            _titleText.text = UiText.Get("story.unlock_title");
            _bodyText.text = UiText.Get("story.unlock_body");
            _lineText.text = IconicText.StoryLine(customer, unlock.Index);
            _needText.text = UiText.Format("story.unlock_need", IconicText.LevelName(unlock.Index + 1));
            ShowGift(customer, unlock.Index);
            _root.SetActive(true);
        }

        private void ShowGift(IconicCustomerDefinition customer, int index)
        {
            if (_giftText == null) return;
            var has = index == IconicCustomerDefinition.GiftLevel - 1 && !string.IsNullOrEmpty(customer.GiftFurnitureId)
                && _service.Furniture != null && _service.Furniture.Catalog.TryGet(customer.GiftFurnitureId, out var gift);
            _giftText.gameObject.SetActive(has);
            if (has && _service.Furniture.Catalog.TryGet(customer.GiftFurnitureId, out gift)) _giftText.text = UiText.Format("story.unlock_gift", gift.DisplayName);
        }

        private void Close() => _root.SetActive(false);

        private void Watch()
        {
            var customer = _service.Config.Iconic?.Find(_current.CustomerId);
            var script = customer?.Story(_current.Index);
            var unlock = _current;
            Close();
            if (script == null) return;
            _player.Play(script, () => _service.Affinity.MarkStorySeen(unlock.CustomerId, unlock.Index));
        }
    }
}
