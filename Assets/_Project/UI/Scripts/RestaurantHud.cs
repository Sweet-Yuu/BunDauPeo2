using System;
using System.Globalization;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Thanh chất lượng của màn quán: nhãn thu nhập, sao chất lượng và chữ "+N" bay lên từ quầy. Số dư nằm ở ResourceBarView.
    public class RestaurantHud : MonoBehaviour
    {
        private const float FloatSeconds = 1f;
        private const float FloatRise = 90f;

        [SerializeField] private Text _incomeText;
        [SerializeField] private Image _warningIcon;
        [SerializeField] private Image[] _stars;
        // Nút Thu AFK và thanh báo cũ: AFK nay tự cộng ví (spec redesign 7); chỉ còn trong scene dựng trước đó, HUD tắt đi. Phiên 3 gỡ khỏi scene.
        [SerializeField] private Button _afkButton;
        [SerializeField] private GameObject _afkMessageRoot;
        [SerializeField] private RectTransform _floatOrigin;
        // Bể 8 đối tượng, dùng vòng tròn: chữ cũ nhất bị ghi đè khi có quá nhiều khoản thu cùng lúc.
        [SerializeField] private Text[] _floatTexts;

        private RestaurantService _service;
        private float[] _floatAge;
        private Vector3[] _floatStart;
        private int _nextFloat;
        private double _shownTotal = -1;

        private void OnEnable()
        {
            if (!HasAllReferences()) return;

            try
            {
                _service = ServiceLocator.Get<RestaurantService>();
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"{nameof(RestaurantHud)}: {e.Message}", this);
                _service = null;
                return;
            }

            _floatAge = new float[_floatTexts.Length];
            _floatStart = new Vector3[_floatTexts.Length];
            for (var i = 0; i < _floatTexts.Length; i++)
            {
                _floatAge[i] = FloatSeconds;
                _floatTexts[i].gameObject.SetActive(false);
            }

            _service.ProfileChanged += RedrawIncome;
            _service.Simulation.CustomerPaid += OnCustomerPaid;
            _shownTotal = -1;
            if (_afkButton != null) _afkButton.gameObject.SetActive(false);
            if (_afkMessageRoot != null) _afkMessageRoot.SetActive(false);
            RedrawIncome();
            RedrawStars();
        }

        private void RedrawStars()
        {
            double stars = _service.Quality.Stars;
            for (var i = 0; i < _stars.Length; i++) _stars[i].fillAmount = RestaurantViewText.StarFill(stars, i);
        }

        private void OnDisable()
        {
            if (_service == null) return;
            _service.ProfileChanged -= RedrawIncome;
            _service.Simulation.CustomerPaid -= OnCustomerPaid;
            _service = null;
        }

        private void Update()
        {
            if (_service == null) return;

            var total = _service.Quality.Total;
            // Chất lượng đổi khi qua nửa đêm, đặt nội thất hay đổi thời tiết, không có event, nên so mỗi khung (rẻ).
            if (total != _shownTotal)
            {
                _shownTotal = total;
                RedrawStars();
            }

            AnimateFloats(Time.unscaledDeltaTime);
        }

        private bool HasAllReferences()
        {
            var ok = _incomeText != null
                     && _warningIcon != null && _floatOrigin != null
                     && _stars != null && _stars.Length > 0 && _floatTexts != null && _floatTexts.Length > 0;
            if (!ok) Debug.LogError($"{nameof(RestaurantHud)}: a serialized reference is not assigned.", this);
            return ok;
        }

        private void RedrawIncome()
        {
            _incomeText.text = _service.IsRunning ? RestaurantViewText.IncomeLine(_service.Estimate) : RestaurantViewText.InvalidConfigLine();
            _warningIcon.enabled = !_service.IsRunning;
        }

        private void OnCustomerPaid(int customerId, long coins)
        {
            var i = _nextFloat;
            _nextFloat = (_nextFloat + 1) % _floatTexts.Length;
            _floatAge[i] = 0f;
            _floatStart[i] = _floatOrigin.position;
            var text = _floatTexts[i];
            text.text = "+" + coins.ToString(CultureInfo.InvariantCulture);
            text.rectTransform.position = _floatStart[i];
            // Nền phòng sáng nên dùng màu cam đậm.
            text.color = new Color(0.92f, 0.50f, 0.05f, 1f);
            text.gameObject.SetActive(true);
        }

        private void AnimateFloats(float dt)
        {
            var rise = FloatRise * transform.lossyScale.x;
            for (var i = 0; i < _floatTexts.Length; i++)
            {
                if (_floatAge[i] >= FloatSeconds) continue;
                _floatAge[i] += dt;
                var t = Mathf.Clamp01(_floatAge[i] / FloatSeconds);
                var text = _floatTexts[i];
                text.rectTransform.position = _floatStart[i] + Vector3.up * (rise * t);
                var color = text.color;
                color.a = 1f - t;
                text.color = color;
                if (t >= 1f) text.gameObject.SetActive(false);
            }
        }
    }
}
