using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Gacha;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Điều phối: bấm quay, giao kết quả cho reveal, trang tổng (có Cancel / Pull again) và lịch sử. Không giữ luật nào.
    public class GachaView : MonoBehaviour
    {
        [SerializeField] private GachaBannerDefinition _banner;
        [SerializeField] private CharacterCatalog _characters;
        [SerializeField] private Text _bannerNameText;
        [SerializeField] private Text _pityText;
        [SerializeField] private Text _messageText;
        [SerializeField] private Button _singleButton;
        [SerializeField] private Button _tenButton;
        // Nhãn "Còn 1 lượt miễn phí hôm nay" (tuỳ chọn).
        [SerializeField] private Text _freeLeftText;
        [SerializeField] private Button _skipButton;
        [SerializeField] private Button _historyButton;
        [SerializeField] private Button _backButton;
        [SerializeField] private GachaRevealView _revealView;
        [SerializeField] private GachaTotalView _totalView;
        [SerializeField] private GachaHistoryPopup _historyPopup;
        // Thanh dưới ẩn từ lúc bấm quay (cutscene, lộ, tổng) tới lúc về trang roll (spec UI hub 5.3).
        [SerializeField] private HubNav _hub;

        private Wallet _wallet;
        private Roster _roster;
        private GachaService _gacha;
        private StarService _stars;
        private bool _subscribed;
        // Từ lúc bấm quay đến lúc bấm Thôi: khoá nút quay trên trang roll.
        private bool _busy;
        // Đang chờ server trả lời một lượt quay.
        private bool _pulling;
        private bool _lastIsTen;
        private bool _lastSaved = true;
        private IReadOnlyList<GachaPullEntry> _entries;

        private void OnEnable()
        {
            if (!HasAllReferences()) return;

            try
            {
                _wallet = ServiceLocator.Get<Wallet>();
                _roster = ServiceLocator.Get<Roster>();
                _gacha = ServiceLocator.Get<GachaService>();
                _stars = ServiceLocator.Get<StarService>();
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"{nameof(GachaView)}: {e.Message}", this);
                return;
            }

            _wallet.Changed += Redraw;
            _roster.Changed += Redraw;
            _singleButton.onClick.AddListener(PullSingle);
            _tenButton.onClick.AddListener(PullTen);
            _skipButton.onClick.AddListener(_revealView.SkipToSsrOrTotal);
            _historyButton.onClick.AddListener(OpenHistory);
            _backButton.onClick.AddListener(Back);
            _revealView.Finished += ShowTotal;
            _totalView.PullAgainClicked += RollAgain;
            _totalView.CancelClicked += Dismiss;
            _historyPopup.CloseClicked += CloseHistory;
            _subscribed = true;
            Redraw();
        }

        private void OnDisable()
        {
            if (!_subscribed) return;
            _subscribed = false;
            // Panel tắt giữa lượt quay (nạp lại scene...) thì trả chủ ẩn thanh, để thanh không kẹt.
            _hub.SetBarHidden(this, false);
            _wallet.Changed -= Redraw;
            _roster.Changed -= Redraw;
            _singleButton.onClick.RemoveListener(PullSingle);
            _tenButton.onClick.RemoveListener(PullTen);
            _skipButton.onClick.RemoveListener(_revealView.SkipToSsrOrTotal);
            _historyButton.onClick.RemoveListener(OpenHistory);
            _backButton.onClick.RemoveListener(Back);
            _revealView.Finished -= ShowTotal;
            _totalView.PullAgainClicked -= RollAgain;
            _totalView.CancelClicked -= Dismiss;
            _historyPopup.CloseClicked -= CloseHistory;
        }

        // Nút Bỏ qua chỉ hiện khi reveal cho phép (Quay 10, không ở cutscene SSR).
        private void Update()
        {
            if (_subscribed) _skipButton.gameObject.SetActive(_busy && _revealView.CanSkipAll);
        }

        private void Back() => _hub.Select(HubTab.Restaurant);

        private bool HasAllReferences()
        {
            var ok = _banner != null && _characters != null && _bannerNameText != null
                     && _pityText != null && _messageText != null && _singleButton != null && _tenButton != null
                     && _skipButton != null && _historyButton != null && _backButton != null && _revealView != null && _totalView != null
                     && _historyPopup != null && _hub != null;
            if (!ok) Debug.LogError($"{nameof(GachaView)}: a serialized reference is not assigned.", this);
            return ok;
        }

        // Còn lượt miễn phí thì nút ×1 là Quay miễn phí; hết thì lại là nút có giá (spec đợt 3 8.4).
        private void PullSingle() =>
            TryPull(_gacha.FreePullAvailable(_banner.Id) ? () => _gacha.PullFreeAsync(_banner.Id) : () => _gacha.PullSingleAsync(_banner.Id), isTen: false);

        private void PullTen() => TryPull(() => _gacha.PullTenAsync(_banner.Id), isTen: true);

        private async void TryPull(Func<Task<GachaPullResult>> pull, bool isTen)
        {
            // Một lệnh mỗi lúc: bấm lần hai trong lúc chờ server không gửi gì.
            if (_pulling) return;
            _pulling = true;
            _busy = true;
            Redraw();
            GachaPullResult result;
            try
            {
                result = await pull();
            }
            catch (Exception e)
            {
                // Server lỗi thì chưa có gì đổi; mở lại nút thay vì khoá vĩnh viễn.
                Debug.LogException(e, this);
                _pulling = false;
                _busy = false;
                if (_subscribed) Redraw();
                return;
            }

            _pulling = false;
            // Panel bị tắt trong lúc chờ: state đã áp, không còn gì để vẽ.
            if (this == null || !_subscribed) return;
            StartPull(result, isTen);
        }

        private void StartPull(GachaPullResult result, bool isTen)
        {
            _messageText.text = GachaViewText.StatusMessage(result.Status, result.Saved);
            if (result.Status != GachaPullStatus.Success)
            {
                // Lỗi (thiếu Gem, banner lỗi) thì không có lượt nào để xem: mở lại nút.
                _busy = false;
                Redraw();
                return;
            }

            _lastIsTen = isTen;
            _lastSaved = result.Saved;
            _entries = result.Entries;
            _busy = true;
            _revealView.Play(result.Entries, isTen, _stars.GetStars);
            Redraw();
        }

        private void ShowTotal()
        {
            var cost = CurrentCost();
            _totalView.Show(_entries, GachaViewText.RollAgainLabel(cost), GachaViewText.CanRollAgain(_wallet, cost), TotalGem(cost));
        }

        private void RollAgain()
        {
            _totalView.Hide();
            if (_lastIsTen) PullTen();
            else PullSingle();
        }

        private void Dismiss()
        {
            _totalView.Hide();
            _busy = false;
            // Cảnh báo chưa lưu được nằm trên trang roll, bị reveal che; giữ lại tới lúc người chơi về trang này.
            _messageText.text = GachaViewText.StatusMessage(GachaPullStatus.Success, _lastSaved);
            Redraw();
        }

        private void OpenHistory() => _historyPopup.Open(_gacha.History, NameOf, RarityOf);

        private void CloseHistory() => _historyPopup.Close();

        private CurrencyAmount[] CurrentCost() => _lastIsTen ? _banner.TenCost : _banner.SingleCost;

        private static long TotalGem(IReadOnlyList<CurrencyAmount> cost)
        {
            long total = 0;
            foreach (var line in cost)
                if (line.Type == CurrencyType.Gem) total += line.Amount;
            return total;
        }

        // null = id không còn trong catalog: dòng lịch sử hiện "?" và rarity "-".
        private string NameOf(string id) =>
            _characters.TryGet(id, out var character) && !string.IsNullOrEmpty(character.DisplayName) ? character.DisplayName : null;

        private Rarity? RarityOf(string id) => _characters.TryGet(id, out var character) ? character.Rarity : null;

        private void Redraw()
        {
            _bannerNameText.text = _banner.DisplayName;
            _pityText.text = GachaViewText.PityLine(_banner.SsrPityThreshold, _gacha.GetPity(_banner.Id));
            var free = _gacha.FreePullAvailable(_banner.Id);
            if (free)
            {
                _singleButton.interactable = !_busy;
                var label = _singleButton.GetComponentInChildren<Text>();
                if (label != null) label.text = UiText.Get("gacha.free_pull");
            }
            else SetButton(_singleButton, 1, _banner.SingleCost);
            SetButton(_tenButton, 10, _banner.TenCost);
            if (_freeLeftText != null)
            {
                _freeLeftText.gameObject.SetActive(free && !_busy);
                if (free) _freeLeftText.text = UiText.Get("gacha.free_left");
            }
            _historyButton.interactable = !_busy;
            _backButton.interactable = !_busy;
            _hub.SetBarHidden(this, _busy);
        }

        private void SetButton(Button button, int count, CurrencyAmount[] cost)
        {
            button.interactable = !_busy && _wallet.CanAfford(cost);
            var label = button.GetComponentInChildren<Text>();
            if (label != null) label.text = GachaViewText.PullLabel(count, cost);
        }
    }
}
