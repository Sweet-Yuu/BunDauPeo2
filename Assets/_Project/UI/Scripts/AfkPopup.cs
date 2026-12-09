using System;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Báo cáo AFK (spec redesign 7): hiện khi vào màn quán sau một khoảng vắng đủ dài (RestaurantView gọi Show). Coin đã tự cộng ví
    // từ trước; popup chỉ báo. Nút Thu (_collectButton) là phần scene cũ, ẩn đi tới khi Phiên 3 dựng lại UI.
    public class AfkPopup : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private Text _summaryText;
        [SerializeField] private Text _tipText;
        [SerializeField] private Text _fullText;
        [SerializeField] private Text _messageText;
        [SerializeField] private Button _collectButton;
        [SerializeField] private Button _laterButton;
        [SerializeField] private Text _laterLabel;

        private RestaurantService _service;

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
                Debug.LogError($"{nameof(AfkPopup)}: {e.Message}", this);
                _service = null;
                return;
            }

            _collectButton.gameObject.SetActive(false);
            _service.RuntimeReset += OnRuntimeReset;
            _laterButton.onClick.AddListener(Close);
            _root.SetActive(false);
        }

        private void OnDisable()
        {
            if (_service == null) return;
            _service.RuntimeReset -= OnRuntimeReset;
            _laterButton.onClick.RemoveListener(Close);
            _service = null;
        }

        private bool HasAllReferences()
        {
            var ok = _root != null && _summaryText != null && _tipText != null && _fullText != null && _messageText != null
                     && _collectButton != null && _laterButton != null && _laterLabel != null;
            if (!ok) Debug.LogError($"{nameof(AfkPopup)}: a serialized reference is not assigned.", this);
            return ok;
        }

        public void Show(AfkReport report)
        {
            if (_service == null) return;

            _tipText.text = RestaurantViewText.TipLine(_service.Config.DailyGoalSeconds);
            _summaryText.text = RestaurantViewText.AfkSummary(report);
            _fullText.text = RestaurantViewText.FullCapLine(report.Capped, _service.Config.AfkMaxHours);
            // "Chưa lưu được" chỉ hiện khi lưu lỗi; Coin vẫn đã vào ví.
            _messageText.text = RestaurantViewText.SaveWarning(report.Saved);
            _laterLabel.text = UiText.Get("common.close");
            _root.SetActive(true);
        }

        // Reset Save Data giữa lúc popup hiện thì số trong báo cáo không còn đúng.
        private void OnRuntimeReset()
        {
            if (IsOpen) Close();
        }

        private void Close() => _root.SetActive(false);
    }
}
