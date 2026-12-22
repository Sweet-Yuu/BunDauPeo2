using System;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Màn Cốt truyện (spec redesign 8.1, mockup 10 và 12): thẻ lớn Màn đánh + 3 thẻ nhỏ Nhân vật, Khách quen, Sự kiện (khoá).
    // Màn đánh / Nhân vật mở trang rỗng; Khách quen mở StoryRegularsPage; Sự kiện chỉ hiện "Sắp có". Panel tắt/bật theo ô Cốt truyện của HubNav nên
    // mỗi lần mở lại bắt đầu ở hub.
    public class StoryHubView : MonoBehaviour
    {
        [SerializeField] private HubNav _hub;
        [SerializeField] private GameObject _hubRoot;
        [SerializeField] private GameObject _regularsRoot;
        [SerializeField] private GameObject _emptyRoot;
        [SerializeField] private Button _battleCard;
        [SerializeField] private Button _charsCard;
        [SerializeField] private Button _regularsCard;
        [SerializeField] private Button _eventsCard;
        [SerializeField] private Text _regularsDescText;
        [SerializeField] private Text _regularsChipText;
        [SerializeField] private GameObject _regularsBadge;
        [SerializeField] private Button _regularsBack;
        [SerializeField] private Button _emptyBack;
        [SerializeField] private Text _emptyPageTitle;
        [SerializeField] private Text _emptyMessage;
        [SerializeField] private StoryRegularsPage _regularsPage;
        [SerializeField] private GameObject _battleRoot;
        [SerializeField] private Button _battleBack;
        [SerializeField] private StoryBattlePage _battlePage;
        [SerializeField] private Text _battleChipText;
        [SerializeField] private GameObject _battleBadge;

        private RestaurantService _service;

        public bool InHub => _hubRoot != null && _hubRoot.activeSelf;

        private bool HasAllReferences() =>
            _hub != null && _hubRoot != null && _regularsRoot != null && _emptyRoot != null && _battleCard != null && _charsCard != null && _regularsCard != null
            && _eventsCard != null && _regularsDescText != null && _regularsChipText != null && _regularsBadge != null && _regularsBack != null
            && _emptyBack != null && _emptyPageTitle != null && _emptyMessage != null && _regularsPage != null
            && _battleRoot != null && _battleBack != null && _battlePage != null && _battleChipText != null && _battleBadge != null;

        private void OnEnable()
        {
            if (!HasAllReferences())
            {
                Debug.LogError($"{nameof(StoryHubView)}: a serialized reference is not assigned.", this);
                return;
            }
            try
            {
                _service = ServiceLocator.Get<RestaurantService>();
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"{nameof(StoryHubView)}: {e.Message}", this);
                _service = null;
            }
            _battleCard.onClick.AddListener(OpenBattle);
            _charsCard.onClick.AddListener(OpenCharacters);
            _regularsCard.onClick.AddListener(OpenRegulars);
            _eventsCard.onClick.AddListener(_hub.ShowComingSoon);
            _regularsBack.onClick.AddListener(ShowHub);
            _emptyBack.onClick.AddListener(ShowHub);
            _battleBack.onClick.AddListener(ShowHub);
            ShowHub();
        }

        private void OnDisable()
        {
            if (_battleCard == null) return;
            _battleCard.onClick.RemoveListener(OpenBattle);
            _charsCard.onClick.RemoveListener(OpenCharacters);
            _regularsCard.onClick.RemoveListener(OpenRegulars);
            _eventsCard.onClick.RemoveListener(_hub.ShowComingSoon);
            _regularsBack.onClick.RemoveListener(ShowHub);
            _emptyBack.onClick.RemoveListener(ShowHub);
            _battleBack.onClick.RemoveListener(ShowHub);
            _service = null;
        }

        private void Update()
        {
            // Chấm "Mới" của thẻ Khách quen theo dõi cờ đã xem (đổi khi xem xong ở trang con rồi quay lại).
            if (InHub)
            {
                RefreshRegularsCard();
                RefreshBattleCard();
            }
        }

        public void ShowHub()
        {
            _hubRoot.SetActive(true);
            _regularsRoot.SetActive(false);
            _emptyRoot.SetActive(false);
            _battleRoot.SetActive(false);
            RefreshRegularsCard();
            RefreshBattleCard();
        }

        public void OpenRegulars()
        {
            _hubRoot.SetActive(false);
            _emptyRoot.SetActive(false);
            _battleRoot.SetActive(false);
            _regularsRoot.SetActive(true);
            _regularsPage.Refresh();
        }

        private void OpenBattle()
        {
            if (!ServiceLocator.TryGet<CombatService>(out _))
            {
                ShowEmpty("story.page_battle", "story.empty_battle");
                return;
            }
            _hubRoot.SetActive(false);
            _regularsRoot.SetActive(false);
            _emptyRoot.SetActive(false);
            _battleRoot.SetActive(true);
            _battlePage.Refresh();
        }

        private void OpenCharacters() => ShowEmpty("story.page_chars", "story.empty_chars");

        private void ShowEmpty(string titleKey, string messageKey)
        {
            _emptyPageTitle.text = UiText.Get(titleKey);
            _emptyMessage.text = UiText.Get(messageKey);
            _hubRoot.SetActive(false);
            _regularsRoot.SetActive(false);
            _battleRoot.SetActive(false);
            _emptyRoot.SetActive(true);
        }

        private void RefreshBattleCard()
        {
            var has = ServiceLocator.TryGet<CombatService>(out var combat);
            var total = has ? combat.Progress.StoryTotal() : 0;
            _battleChipText.text = UiText.Format("story.stage_chip", has ? combat.Progress.StoryOpened() : 0, total);
            _battleBadge.SetActive(has && combat.Progress.StoryUnseen() > 0);
        }

        private void RefreshRegularsCard()
        {
            var customers = _service?.Config.Iconic != null ? _service.Config.Iconic.Customers : null;
            var count = customers?.Count ?? 0;
            var opened = 0;
            if (customers != null && _service.Affinity != null)
                foreach (var customer in customers)
                    if (customer != null) opened += Math.Min(_service.Affinity.StoryUnlocked(customer.Id), IconicCustomerDefinition.StoryCount);
            _regularsDescText.text = UiText.Format("story.card_regulars_desc", count);
            _regularsChipText.text = UiText.Format("story.chip_opened", opened, count * IconicCustomerDefinition.StoryCount);
            _regularsBadge.SetActive(_service?.Affinity != null && _service.Affinity.UnseenTotal() > 0);
        }
    }
}
