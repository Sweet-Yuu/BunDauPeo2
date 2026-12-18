using System;
using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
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
        // Điểm hiệu ứng trong hộp (D-023 mục 8.3); null thì không có hiệu ứng.
        [SerializeField] private FxSpot _unlockFx;

        private RestaurantService _service;
        private StoryUnlock _current;
        private string _currentStage;
        private bool _notice;
        private Text _watchLabel;

        public bool IsOpen => PopupMotion.IsShown(_root);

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
            _watchLabel = _watchButton.GetComponentInChildren<Text>();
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
            if (_service == null) return;
            // Truyện màn và thông báo cấp tối đa hiện ở mọi tab của hub (không cần đang xem quán), chỉ nhường popup khác.
            var other = _service.Events?.Active != null || (_intro != null && _intro.IsOpen) || _player.IsOpen || IsOpen;
            if (!other && TryShowDemoPopup()) return;
            if (_service.StoryUnlocks.Count == 0) return;
            var blocked = Blocked(_service.IsWatching, _service.Events?.Active != null, _intro != null && _intro.IsOpen, _player.IsOpen, IsOpen);
            if (_service.StoryUnlocks.TryTake(blocked, out var unlock)) Show(unlock);
        }

        private bool TryShowDemoPopup()
        {
            if (ServiceLocator.TryGet<CombatService>(out var combat) && combat.Progress.TryTakePendingStory(false, out var stageId))
            {
                ShowStage(combat.Progress, stageId);
                return true;
            }
            if (ServiceLocator.TryGet<PlayerLevelService>(out var level) && level.DemoCapNoticePending)
            {
                level.MarkDemoCapNoticeSeen();
                ShowNotice(level.Level);
                return true;
            }
            return false;
        }

        // Id màn "st_1_3" → nhãn "1-3" và số chương.
        public static string StageLabel(string stageId) => stageId.StartsWith("st_") ? stageId.Substring(3).Replace('_', '-') : stageId;

        public static string ChapterOf(string stageId) => StageLabel(stageId).Split('-')[0];

        private void ShowStage(StageProgressService progress, string stageId)
        {
            _notice = false;
            _currentStage = stageId;
            if (_unlockFx != null) _unlockFx.Play();
            var label = StageLabel(stageId);
            _titleText.text = UiText.Get("story.unlock_title");
            _bodyText.text = UiText.Get("story.unlock_body");
            _lineText.text = UiText.Format("story.stage_popup_line", ChapterOf(stageId), label);
            _needText.text = UiText.Format("story.stage_need", label);
            if (_giftText != null) _giftText.gameObject.SetActive(false);
            SetButtons(watch: "story.watch", cancel: true);
            PopupMotion.Open(_root);
        }

        private void ShowNotice(int level)
        {
            _notice = true;
            _currentStage = null;
            _titleText.text = UiText.Get("level.cap_title");
            _bodyText.text = UiText.Format("level.cap_body", level);
            _lineText.text = "";
            _needText.text = "";
            if (_giftText != null) _giftText.gameObject.SetActive(false);
            SetButtons(watch: "level.cap_ok", cancel: false);
            PopupMotion.Open(_root);
        }

        private void SetButtons(string watch, bool cancel)
        {
            if (_watchLabel != null) _watchLabel.text = UiText.Get(watch);
            _cancelButton.gameObject.SetActive(cancel);
        }

        private void Show(StoryUnlock unlock)
        {
            _notice = false;
            _currentStage = null;
            SetButtons("story.watch", cancel: true);
            var customer = _service.Config.Iconic?.Find(unlock.CustomerId);
            if (customer == null) return;
            _current = unlock;
            if (_unlockFx != null) _unlockFx.Play();
            if (customer.Sprite != null) _portrait.sprite = customer.Sprite;
            _titleText.text = UiText.Get("story.unlock_title");
            _bodyText.text = UiText.Get("story.unlock_body");
            _lineText.text = IconicText.StoryLine(customer, unlock.Index);
            _needText.text = UiText.Format("story.unlock_need", IconicText.LevelName(unlock.Index + 1));
            ShowGift(customer, unlock.Index);
            PopupMotion.Open(_root);
        }

        private void ShowGift(IconicCustomerDefinition customer, int index)
        {
            if (_giftText == null) return;
            var has = index == IconicCustomerDefinition.GiftLevel - 1 && !string.IsNullOrEmpty(customer.GiftFurnitureId)
                && _service.Furniture != null && _service.Furniture.Catalog.TryGet(customer.GiftFurnitureId, out var gift);
            _giftText.gameObject.SetActive(has);
            if (has && _service.Furniture.Catalog.TryGet(customer.GiftFurnitureId, out gift)) _giftText.text = UiText.Format("story.unlock_gift", gift.DisplayName);
        }

        private void Close() => PopupMotion.Close(_root);

        private void WatchStage()
        {
            var stageId = _currentStage;
            Close();
            if (!ServiceLocator.TryGet<CombatService>(out var combat)) return;
            var stage = combat.Config.Stages.Items.FirstOrDefault(s => s != null && s.Id == stageId);
            if (stage == null || stage.Story == null || stage.Story.Count == 0) return;
            _player.Play(stage.Story, () => combat.Progress.MarkStorySeen(stageId));
        }

        private void Watch()
        {
            if (_notice)
            {
                Close();
                return;
            }
            if (_currentStage != null)
            {
                WatchStage();
                return;
            }
            var customer = _service.Config.Iconic?.Find(_current.CustomerId);
            var script = customer?.Story(_current.Index);
            var unlock = _current;
            Close();
            if (script == null) return;
            _player.Play(script, () => _service.Affinity.MarkStorySeen(unlock.CustomerId, unlock.Index));
        }
    }
}
