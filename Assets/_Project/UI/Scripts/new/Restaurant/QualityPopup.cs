using System;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Một hàng của màn Chất lượng: tên, thanh 0–100, điểm, gợi ý, nút Mua / Nâng cấp (spec redesign 4.6).
    [Serializable]
    public class QualityRow
    {
        public GameObject Root;
        public CanvasGroup Group;
        public Text Name;
        public Image Bar;
        public Text Score;
        public Text Hint;
        public Button Button;
        public Text ButtonLabel;
    }

    // Bấm thẻ sao ở HUD mở màn này (spec redesign 4.6): 9 hàng theo QualityCategory, điểm chung, tác dụng hiện tại.
    // Chỉ đọc RestaurantQuality; số vẽ lại mỗi khung khi đang mở.
    public class QualityPopup : MonoBehaviour, IHubPage
    {
        [SerializeField] private Button _openButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private GameObject _root;
        [SerializeField] private Text _headlineText;
        [SerializeField] private Text _effectTitleText;
        [SerializeField] private Text _effectText;
        // Hàng i ứng với (QualityCategory)i.
        [SerializeField] private QualityRow[] _rows;
        // Nút Mua mở Xây dựng + Cửa hàng lọc theo mục; nút Phục vụ nhanh mở trang Nâng cấp.
        [SerializeField] private FurnitureShopPanel _shop;
        [SerializeField] private PlaceController _place;
        [SerializeField] private Button _upgradeOpenButton;

        private static Color DimColor => UiPalette.Current.Restaurant.QualityDim;
        private RestaurantService _service;

        public bool IsOpen => _root != null && _root.activeSelf;
        public QualityRow Row(QualityCategory category) => _rows[(int)category];

        private void OnEnable()
        {
            if (!HasAllReferences()) return;

            try
            {
                _service = ServiceLocator.Get<RestaurantService>();
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"{nameof(QualityPopup)}: {e.Message}", this);
                _service = null;
                return;
            }

            _effectTitleText.text = UiText.Get("quality.effect_title");
            _openButton.onClick.AddListener(Open);
            _closeButton.onClick.AddListener(Close);
            for (var i = 0; i < _rows.Length; i++)
            {
                var category = (QualityCategory)i;
                _rows[i].Name.text = RestaurantViewText.CategoryName(category);
                if (category == QualityCategory.Attendance) _rows[i].Button.gameObject.SetActive(false);
                else if (category == QualityCategory.FastService) _rows[i].Button.onClick.AddListener(OpenUpgrades);
                else _rows[i].Button.onClick.AddListener(() => Buy(category));
            }

            _root.SetActive(false);
        }

        private void OnDisable()
        {
            if (_service == null) return;
            _openButton.onClick.RemoveListener(Open);
            _closeButton.onClick.RemoveListener(Close);
            foreach (var row in _rows) row.Button.onClick.RemoveAllListeners();
            _service = null;
        }

        private bool HasAllReferences()
        {
            var ok = _openButton != null && _closeButton != null && _root != null && _headlineText != null
                     && _effectTitleText != null && _effectText != null && _rows != null && _rows.Length == QualityScore.CategoryCount;
            if (ok)
                foreach (var row in _rows)
                    ok &= row != null && row.Root != null && row.Group != null && row.Name != null && row.Bar != null
                          && row.Score != null && row.Hint != null && row.Button != null && row.ButtonLabel != null;

            if (!ok) Debug.LogError($"{nameof(QualityPopup)}: a serialized reference is not assigned.", this);
            return ok;
        }

        public void Open()
        {
            if (_service == null) return;
            _root.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            if (_root != null) _root.SetActive(false);
        }

        // Mua: đóng màn, vào Xây dựng, mở Cửa hàng đã lọc theo mục.
        public void Buy(QualityCategory category)
        {
            if (_service == null) return;
            Close();
            if (_place != null) _place.EnterBuild();
            if (_shop != null) _shop.OpenFiltered(category);
        }

        private void OpenUpgrades()
        {
            Close();
            if (_upgradeOpenButton != null) _upgradeOpenButton.onClick.Invoke();
        }

        private void Update()
        {
            if (_service != null && _root.activeSelf) Refresh();
        }

        private void Refresh()
        {
            var quality = _service.Quality;
            var applied = 0;
            for (var i = 0; i < _rows.Length; i++) if (quality.Applies((QualityCategory)i)) applied++;
            _headlineText.text = UiText.Format("quality.headline", quality.Stars, UiText.Decimal(quality.Total, "0"), applied);
            _effectText.text = RestaurantViewText.EffectBody(quality.Effect);

            for (var i = 0; i < _rows.Length; i++)
            {
                var category = (QualityCategory)i;
                var row = _rows[i];
                var applies = quality.Applies(category);
                var score = quality.Score(category);
                row.Group.alpha = applies ? 1f : DimColor.a;
                row.Bar.fillAmount = applies ? (float)(score / QualityScore.Max) : 0f;
                row.Score.text = applies ? UiText.Decimal(score, "0") : UiText.Get("quality.no_score");
                row.Hint.text = HintFor(category, quality);
                // Phục vụ nhanh mở bảng Nâng cấp: nút mở bảng đang ẩn ở Menu thì hàng này cũng không có nút.
                if (category == QualityCategory.FastService)
                    row.Button.gameObject.SetActive(_upgradeOpenButton != null && _upgradeOpenButton.gameObject.activeSelf);
                row.ButtonLabel.text = UiText.Get(category == QualityCategory.FastService ? "quality.upgrade" : "quality.buy");
            }
        }

        private string HintFor(QualityCategory category, RestaurantQuality quality) => category switch
        {
            QualityCategory.Attendance => RestaurantViewText.TodayLine(quality.TodaySeconds, _service.Config.DailyGoalSeconds),
            QualityCategory.FastService => UiText.Get("quality.hint_1"),
            QualityCategory.Hygiene => UiText.Format("quality.hint_2", UiText.Decimal(_service.Hygiene.Dirt, "0")),
            QualityCategory.BadWeather => UiText.Get("quality.hint_7"),
            _ => UiText.Get("quality.hint_static"),
        };
    }
}
