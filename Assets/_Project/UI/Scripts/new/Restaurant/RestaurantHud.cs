using System;
using System.Globalization;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Thanh chất lượng của màn quán: nhãn thu nhập, sao chất lượng và chữ "+N" bay lên từ quầy. Số dư nằm ở ResourceBarView.
    public class RestaurantHud : MonoBehaviour
    {
        [SerializeField] private Text _incomeText;
        [SerializeField] private Image _warningIcon;
        [SerializeField] private Image[] _stars;
        [SerializeField] private RectTransform _floatOrigin;
        // Điểm hiệu ứng xu ở FloatOrigin (D-023 mục 8.3): code chỉ biết lúc nào, hiệu ứng là con kéo thả.
        [SerializeField] private FxSpot _coinFx;
        // Bể 8 đối tượng, dùng vòng tròn: chữ cũ nhất bị ghi đè khi có quá nhiều khoản thu cùng lúc.
        [SerializeField] private Text[] _floatTexts;

        private RestaurantService _service;
        // Tạo một lần: mỗi lần có khoản thu không cấp phát closure mới (Restaurant giữ GC thấp).
        private TweenCallback[] _hideFloat;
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

            _hideFloat ??= Array.ConvertAll(_floatTexts, text => (TweenCallback)(() => text.gameObject.SetActive(false)));
            foreach (var text in _floatTexts)
            {
                KillFloat(text);
                text.gameObject.SetActive(false);
            }

            _service.ProfileChanged += RedrawIncome;
            _service.Simulation.CustomerPaid += OnCustomerPaid;
            _shownTotal = -1;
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
            if (_coinFx != null) _coinFx.Play();
            var i = _nextFloat;
            _nextFloat = (_nextFloat + 1) % _floatTexts.Length;
            var text = _floatTexts[i];
            KillFloat(text);
            var start = _floatOrigin.position;
            text.text = "+" + coins.ToString(CultureInfo.InvariantCulture);
            text.rectTransform.position = start;
            // Nền phòng sáng nên dùng màu cam đậm.
            text.color = UiPalette.Current.Restaurant.HudBonus;
            text.gameObject.SetActive(true);

            // Bay CoinFloatRise px (theo cỡ Canvas) và mờ dần, cả hai tuyến tính như cũ.
            var r = UiTuning.Current.Restaurant;
            var end = start + Vector3.up * (r.CoinFloatRise * transform.lossyScale.x);
            if (r.CoinFloatSeconds <= 0f)
            {
                text.gameObject.SetActive(false);
                return;
            }

            text.rectTransform.DOMove(end, r.CoinFloatSeconds).SetEase(Ease.Linear).SetUpdate(true).SetLink(text.gameObject);
            UiTween.Alpha(text, 0f, r.CoinFloatSeconds, Ease.Linear).OnComplete(_hideFloat[i]);
        }

        private static void KillFloat(Text text)
        {
            DOTween.Kill(text);
            DOTween.Kill(text.rectTransform);
        }
    }
}
