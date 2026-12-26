using System;
using System.Threading.Tasks;
using BunDauPeo.Core;
using BunDauPeo.Items;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Màn câu cá (khung D3) và kết quả (khung D4). Server bốc cá và trừ lượt ngay khi quăng; máy chỉ chơi trò giữ dây rồi báo câu được hay không.
    // Chỉ hiện bóng cá tới khi câu được.
    public class FishingScreen : MonoBehaviour, IHubOverlay, IPointerDownHandler, IPointerUpHandler
    {
        // Khung đứng hình không được làm mất cá.
        private const float MaxDelta = 0.1f;

        [SerializeField] private GameObject _root;
        [Header("Đang câu")]
        [SerializeField] private GameObject _playPanel;
        [SerializeField] private Text _turnsText;
        [SerializeField] private Button _giveUpButton;
        [Tooltip("Vùng xanh và bóng cá: neo theo chiều cao của thanh.")]
        [SerializeField] private RectTransform _zone;
        [SerializeField] private RectTransform _fishMark;
        [SerializeField] private Image _progress;
        [Header("Kết quả")]
        [SerializeField] private GameObject _resultPanel;
        [SerializeField] private Image _resultFrame;
        [SerializeField] private Text _resultTitle;
        [SerializeField] private Image _resultPicture;
        [SerializeField] private Text _resultName;
        [SerializeField] private Image _rarityBack;
        [SerializeField] private Text _rarityText;
        [SerializeField] private Button _backButton;
        [SerializeField] private Button _againButton;
        [SerializeField] private Text _againLabel;

        private CafeService _cafe;
        private CafeConfig _config;
        private ItemLookup _items;
        private FishingGame _game;
        private ItemDefinition _fish;
        private string _ticket = "";
        private bool _holding;
        private bool _sending;

        public bool IsOpen => PopupMotion.IsShown(_root);
        // Đang giữ dây (test và bảng DEV đọc).
        public FishingGame Game => _game;

        private void OnEnable()
        {
            if (!ServiceLocator.TryGet(out _cafe) || !ServiceLocator.TryGet(out _config))
            {
                _cafe = null;
                return;
            }

            ServiceLocator.TryGet(out _items);
            _giveUpButton.onClick.AddListener(GiveUp);
            _backButton.onClick.AddListener(Close);
            _againButton.onClick.AddListener(Again);
        }

        private void OnDisable()
        {
            if (_cafe == null) return;
            _giveUpButton.onClick.RemoveListener(GiveUp);
            _backButton.onClick.RemoveListener(Close);
            _againButton.onClick.RemoveListener(Again);
            // Đổi scene giữa ván: phiếu cũ nằm lại server, lần quăng sau đè lên.
            _game = null;
            _cafe = null;
        }

        // Quăng câu. Trả mã server; khác Ok thì màn này không mở (null = cổng đã hiện hộp của nó).
        public async Task<CommandCode?> CastAsync()
        {
            if (_cafe == null || _sending || _game != null) return null;
            _sending = true;
            try
            {
                var code = await _cafe.FishStart();
                if (this == null || _cafe == null || code is not (CommandCode.Ok or CommandCode.AlreadyDone)) return code;
                Begin(_cafe.State.FishTicket, _cafe.State.FishItemId);
                return code;
            }
            finally
            {
                _sending = false;
            }
        }

        private void Begin(string ticket, string itemId)
        {
            if (string.IsNullOrEmpty(ticket)) return;
            _ticket = ticket;
            _fish = _items?.Find(itemId);
            _game = new FishingGame(_config.Fishing, _fish != null ? _fish.Rarity : ItemRarity.Common, new System.Random());
            _holding = false;
            _turnsText.text = UiText.Format("cafe.fish_turns", _cafe.FishTurnsLeft, _cafe.Data.FishTurnsPerDay);
            _playPanel.SetActive(true);
            _resultPanel.SetActive(false);
            if (!IsOpen) PopupMotion.Open(_root);
            Draw();
        }

        public void OnPointerDown(PointerEventData eventData) => _holding = true;
        public void OnPointerUp(PointerEventData eventData) => _holding = false;

        private void Update()
        {
            if (_game == null) return;
            _game.Step(Mathf.Min(Time.unscaledDeltaTime, MaxDelta), _holding);
            Draw();
            if (_game.Result != FishingResult.Playing) End(_game.Result == FishingResult.Caught, showResult: true);
        }

        private void Draw()
        {
            var half = _config.Fishing.ZoneSize * 0.5f;
            _zone.anchorMin = new Vector2(0f, _game.ZonePosition - half);
            _zone.anchorMax = new Vector2(1f, _game.ZonePosition + half);
            _fishMark.anchorMin = _fishMark.anchorMax = new Vector2(0.5f, _game.FishPosition);
            _progress.fillAmount = _game.Progress;
        }

        private void GiveUp() => End(false, showResult: false);

        // Rời game giữa ván (cuộc gọi, chuyển app) là bỏ lượt.
        private void OnApplicationPause(bool paused)
        {
            if (paused) End(false, showResult: true);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) End(false, showResult: true);
        }

        // Đổi tab hay mở trang khác cũng đi qua đây.
        public void Close()
        {
            End(false, showResult: false);
            PopupMotion.Close(_root);
        }

        // Mất mạng thì CommandGate hỏi Thử lại và gửi cùng RequestId.
        private async void End(bool caught, bool showResult)
        {
            if (_game == null) return;
            _game = null;
            _sending = true;
            try
            {
                var code = await _cafe.FishFinish(_ticket, caught);
                if (this == null || _cafe == null) return;
                if (showResult && code != null) ShowResult(caught && code is (CommandCode.Ok or CommandCode.AlreadyDone));
                else PopupMotion.Close(_root);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            finally
            {
                _sending = false;
            }
        }

        private void ShowResult(bool caught)
        {
            var palette = UiPalette.Current.Inventory;
            var color = caught && _fish != null ? palette.RarityOf(_fish.Rarity) : palette.RarityOf(ItemRarity.Common);
            _playPanel.SetActive(false);
            _resultPanel.SetActive(true);
            _resultFrame.color = _rarityBack.color = color;
            _resultTitle.text = UiText.Get(caught ? "cafe.fish_caught" : "cafe.fish_lost");
            _resultPicture.enabled = caught && _fish != null && _fish.Icon != null;
            if (_resultPicture.enabled) _resultPicture.sprite = _fish.Icon;
            _resultName.text = caught ? InventoryText.Line(_fish, _fish != null ? _fish.Id : "", 1) : UiText.Get("cafe.fish_lost_line");
            _rarityBack.gameObject.SetActive(caught && _fish != null);
            if (_fish != null) _rarityText.text = InventoryText.RarityOf(_fish.Rarity);
            var turns = _cafe.FishTurnsLeft;
            _againLabel.text = UiText.Format("cafe.fish_again", turns);
            _againButton.interactable = turns > 0;
        }

        private async void Again()
        {
            try
            {
                var code = await CastAsync();
                if (this != null && code is not (null or CommandCode.Ok or CommandCode.AlreadyDone)) _resultName.text = CafeViewText.ErrorLine(code.Value);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
    }
}
