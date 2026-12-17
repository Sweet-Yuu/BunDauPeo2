using System;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Popup khách sự kiện (spec redesign 6.4, mockup 7): tên, lời thoại, 2–3 lựa chọn kèm chi phí/kết quả, đồng hồ đếm ngược.
    // Lựa chọn miễn phí mờ và ghi điều kiện khi mục chất lượng chưa đủ; hết giờ thì EventDirector tự chọn mặc định.
    // Chỉ hiện khi người chơi ở màn quán (đúng lúc EventDirector chạy); mở trang khác thì ẩn, giờ đứng yên.
    public class EventPopup : MonoBehaviour
    {
        private static Color OpenColor => UiPalette.Current.Common.Accent;
        private static Color LockedColor => UiPalette.Current.Restaurant.EventLocked;

        [SerializeField] private GameObject _root;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _lineText;
        [SerializeField] private Text _timerText;
        [SerializeField] private Text _messageText;
        [SerializeField] private Button[] _choiceButtons;
        [SerializeField] private Text[] _choiceTexts;

        private RestaurantService _service;
        private ActiveEvent _shown;

        public bool IsOpen => PopupMotion.IsShown(_root);

        private void OnEnable()
        {
            if (!HasAllReferences()) return;
            try
            {
                _service = ServiceLocator.Get<RestaurantService>();
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"{nameof(EventPopup)}: {e.Message}", this);
                _service = null;
                return;
            }
            for (var i = 0; i < _choiceButtons.Length; i++)
            {
                var index = i;
                _choiceButtons[i].onClick.AddListener(() => OnChoice(index));
            }
            _root.SetActive(false);
        }

        private void OnDisable()
        {
            if (_service == null) return;
            foreach (var button in _choiceButtons) button.onClick.RemoveAllListeners();
            _service = null;
            _shown = null;
        }

        private bool HasAllReferences()
        {
            var ok = _root != null && _titleText != null && _lineText != null && _timerText != null && _messageText != null
                     && _choiceButtons != null && _choiceTexts != null && _choiceButtons.Length == 3 && _choiceTexts.Length == 3
                     && Array.TrueForAll(_choiceButtons, b => b != null) && Array.TrueForAll(_choiceTexts, t => t != null);
            if (!ok) Debug.LogError($"{nameof(EventPopup)}: a serialized reference is not assigned.", this);
            return ok;
        }

        private void Update()
        {
            if (_service == null || _service.Events == null) return;
            var active = _service.Events.Active;
            var show = active != null && _service.IsWatching;
            if (!show)
            {
                _shown = null;
                if (IsOpen) PopupMotion.Close(_root);
                return;
            }
            if (!ReferenceEquals(active, _shown)) Bind(active);
            if (!IsOpen) PopupMotion.Open(_root);
            _timerText.text = UiText.Format("event.time_left", Mathf.CeilToInt(Mathf.Max(0f, active.Remaining)));
            RefreshChoices(active);
        }

        private void Bind(ActiveEvent active)
        {
            _shown = active;
            var kind = (int)active.Definition.Kind;
            _titleText.text = UiText.Get($"event.title_{kind}");
            _lineText.text = UiText.Get($"event.line_{kind}");
            _messageText.text = "";
        }

        private void RefreshChoices(ActiveEvent active)
        {
            var events = _service.Events;
            var choices = active.Definition.Choices;
            var kind = (int)active.Definition.Kind;
            for (var i = 0; i < _choiceButtons.Length; i++)
            {
                var on = i < choices.Length;
                if (_choiceButtons[i].gameObject.activeSelf != on) _choiceButtons[i].gameObject.SetActive(on);
                if (!on) continue;
                var available = events.ChoiceAvailable(i);
                var choice = choices[i];
                // Chi phí hoặc thưởng hiện bằng Coin: {0} của chuỗi là số đã quy từ phút thu nhập.
                var amount = choice.Kind == EventChoiceKind.Paid ? events.CostOf(i) : (long)Math.Round(choice.RewardMinutes * 60.0 * _service.Estimate.CoinsPerSecond);
                var text = UiText.Format($"event.choice_{kind}_{i}", amount);
                if (!available)
                    text += "\n" + UiText.Format("event.locked", UiText.Get($"quality.cat_{(int)active.Definition.Category}"), _service.Config.Iconic.FreeChoiceThreshold);
                _choiceTexts[i].text = text;
                // Mở: màu nút của builder (xanh, chữ trắng); khoá: xám đục để chữ trắng vẫn đọc được trên nền popup sáng.
                ((Image)_choiceButtons[i].targetGraphic).color = available ? OpenColor : LockedColor;
            }
        }

        private void OnChoice(int index)
        {
            if (_service == null || _service.Events == null) return;
            if (_service.Events.Choose(index)) return;
            // Khoá hoặc thiếu Coin: sự kiện vẫn mở, báo lý do.
            _messageText.text = _service.Events.ChoiceAvailable(index) ? UiText.Get("event.not_enough") : "";
        }
    }
}
