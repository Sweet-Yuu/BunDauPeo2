using System;
using System.Collections.Generic;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Popup Xếp nhân vật (mở từ thanh Xây dựng): chọn tối đa MaxCast nhân vật đã có vào quán. Done lưu, Cancel/Quay lại bỏ bản nháp.
    public class CastPanel : MonoBehaviour
    {
        private static readonly Color OffColor = new(0.30f, 0.50f, 0.90f);
        private static readonly Color OnColor = new(0.20f, 0.60f, 0.35f);

        [SerializeField] private Button _openButton;
        [SerializeField] private Button _cancelButton;
        [SerializeField] private Button _doneButton;
        [SerializeField] private GameObject _root;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _countText;
        [SerializeField] private Text _messageText;
        [SerializeField] private RectTransform _content;
        // Thẻ mẫu nằm ngoài Content và tắt; con "CastTick_PH_36x36" là dấu chọn.
        [SerializeField] private Button _cardTemplate;

        private RestaurantService _service;
        private Roster _roster;
        private StarService _stars;
        private readonly List<string> _draft = new();
        private readonly Dictionary<string, (Image Card, GameObject Tick)> _cards = new();

        public bool IsOpen => _root != null && _root.activeSelf;

        private void OnEnable()
        {
            if (!HasAllReferences()) return;

            try
            {
                _service = ServiceLocator.Get<RestaurantService>();
                _roster = ServiceLocator.Get<Roster>();
                _stars = ServiceLocator.Get<StarService>();
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"{nameof(CastPanel)}: {e.Message}", this);
                _service = null;
                return;
            }

            _openButton.onClick.AddListener(Open);
            _cancelButton.onClick.AddListener(Close);
            _doneButton.onClick.AddListener(Done);
            _root.SetActive(false);
        }

        private void OnDisable()
        {
            if (_service == null) return;
            _service.Incidents.SetSpawnBlocked(this, false);
            _openButton.onClick.RemoveListener(Open);
            _cancelButton.onClick.RemoveListener(Close);
            _doneButton.onClick.RemoveListener(Done);
            _service = null;
        }

        private bool HasAllReferences()
        {
            var ok = _openButton != null && _cancelButton != null && _doneButton != null && _root != null && _titleText != null
                     && _countText != null && _messageText != null && _content != null && _cardTemplate != null;
            if (!ok) Debug.LogError($"{nameof(CastPanel)}: a serialized reference is not assigned.", this);
            return ok;
        }

        public void Open()
        {
            if (!_service.IsRunning)
            {
                _messageText.text = RestaurantViewText.InvalidConfigLine();
                return;
            }

            // Popup che "!" nên không sinh sự cố mới; sự cố đang chạy vẫn đếm để nhân vật trong quán tự xử lý.
            _service.Incidents.SetSpawnBlocked(this, true);
            _draft.Clear();
            foreach (var character in _roster.GetCast(_service.Config.MaxCast)) _draft.Add(character.Id);
            _titleText.text = UiText.Get("cast.title");
            _messageText.text = "";
            Rebuild();
            _root.SetActive(true);
            Redraw();
        }

        // Đóng không lưu (Cancel, Quay lại, hoặc HubNav đóng trang).
        public void Close()
        {
            if (_service != null) _service.Incidents.SetSpawnBlocked(this, false);
            _root.SetActive(false);
        }

        private void Done()
        {
            _roster.SetCast(_draft);
            Close();
        }

        // Dọn thẻ cũ trước khi dựng lại, nếu không mỗi lần mở lại cộng dồn thêm thẻ.
        private void Rebuild()
        {
            for (var i = _content.childCount - 1; i >= 0; i--)
            {
                var old = _content.GetChild(i);
                old.SetParent(null, false);
                Destroy(old.gameObject);
            }

            _cards.Clear();
            foreach (var character in CastPanelRows.Candidates(_roster))
            {
                var card = Instantiate(_cardTemplate, _content, false);
                card.gameObject.SetActive(true);
                card.GetComponentInChildren<Text>().text = CastPanelRows.CardLabel(character, _stars.GetStars(character.Id));
                _cards[character.Id] = ((Image)card.targetGraphic, card.transform.Find("CastTick_PH_36x36").gameObject);
                var id = character.Id;
                card.onClick.AddListener(() => OnCard(id));
            }
        }

        private void OnCard(string id)
        {
            var result = CastPanelRows.Toggle(_draft, id, _service.Config.MaxCast);
            _messageText.text = result == CastToggle.Full ? UiText.Format("cast.full", _service.Config.MaxCast) : "";
            Redraw();
        }

        private void Redraw()
        {
            foreach (var pair in _cards)
            {
                var on = _draft.Contains(pair.Key);
                pair.Value.Card.color = on ? OnColor : OffColor;
                pair.Value.Tick.SetActive(on);
            }

            _countText.text = CastPanelRows.CountLine(_draft.Count, _service.Config.MaxCast);
        }
    }
}
