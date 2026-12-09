using System;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Giới thiệu ván (spec redesign 8, mockup 4): ảnh khách, tên, mức thân thiết, luật một dòng, thưởng, nút Chơi / Để sau.
    // Để sau = không phạt, đếm ngược vẫn chạy. Khách hết giờ khi popup đang mở thì popup tự đóng.
    public class IconicIntroPopup : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private Image _portrait;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _levelText;
        [SerializeField] private Text _pointsText;
        [SerializeField] private Image[] _pips;
        [SerializeField] private Text _ruleText;
        [SerializeField] private Text _rewardText;
        [SerializeField] private Button _playButton;
        [SerializeField] private Button _laterButton;
        [SerializeField] private MemoryGameScreen _game;

        private static readonly Color PipOn = new(0.91f, 0.62f, 0.10f);
        private static readonly Color PipOff = new(0.80f, 0.80f, 0.82f);

        private RestaurantService _service;
        private IconicGuest _guest;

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
                Debug.LogError($"{nameof(IconicIntroPopup)}: {e.Message}", this);
                _service = null;
                return;
            }
            _service.RuntimeReset += Close;
            _playButton.onClick.AddListener(Play);
            _laterButton.onClick.AddListener(Close);
            _root.SetActive(false);
        }

        private void OnDisable()
        {
            if (_service == null) return;
            _service.RuntimeReset -= Close;
            _playButton.onClick.RemoveListener(Play);
            _laterButton.onClick.RemoveListener(Close);
            _service = null;
        }

        private bool HasAllReferences()
        {
            var ok = _root != null && _portrait != null && _titleText != null && _levelText != null && _pointsText != null && _pips != null
                     && Array.TrueForAll(_pips, p => p != null) && _ruleText != null && _rewardText != null && _playButton != null
                     && _laterButton != null && _game != null;
            if (!ok) Debug.LogError($"{nameof(IconicIntroPopup)}: a serialized reference is not assigned.", this);
            return ok;
        }

        private void Update()
        {
            if (_service == null || !IsOpen) return;
            // Khách đã đi (hết hạn) hoặc ngoài màn quán: đóng, không để popup nổi lên trang khác.
            if (_guest == null || !_service.Iconic.IsSeated(_guest) || !_service.IsWatching) Close();
        }

        public void Show(IconicGuest guest)
        {
            if (_service == null || guest == null || guest.State != IconicGuestState.Waiting) return;
            _guest = guest;
            var definition = guest.Definition;
            var affinity = _service.Affinity;
            _portrait.sprite = definition.Sprite != null ? definition.Sprite : _portrait.sprite;
            _titleText.text = UiText.Format("iconic.intro_title", definition.DisplayName);
            var level = affinity.Level(definition.Id);
            _levelText.text = IconicText.LevelLine(level);
            _pointsText.text = IconicText.PointsLine(affinity, definition.Id);
            for (var i = 0; i < _pips.Length; i++) _pips[i].color = i < level ? PipOn : PipOff;
            var config = _service.Config.Iconic;
            _ruleText.text = UiText.Format("iconic.rule_memory", config.MemoryBaseTurns + config.MemoryTurnsPerLevel * level);
            _rewardText.text = IconicText.RewardLine(definition, affinity);
            _root.SetActive(true);
        }

        private void Play()
        {
            var guest = _guest;
            Close();
            if (guest == null || _service == null || !_service.Iconic.IsSeated(guest)) return;
            _service.Iconic.BeginGame(guest);
            _game.Open(guest);
        }

        public void Close()
        {
            _guest = null;
            if (_root != null) _root.SetActive(false);
        }
    }
}
