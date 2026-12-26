using System;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using BunDauPeo.Missions;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Nút Thông báo (spec UI hub C 5.3): chấm đỏ khi còn thưởng chưa nhận (thưởng nhiệm vụ, quà), bấm mở hộp, bấm dòng thì tới
    // trang nhận. Đọc service mỗi 0,5 giây (thưởng đổi qua nhiều service, không gom được event); luật nằm ở NotifyRule.
    public class NotifyView : MonoBehaviour
    {
        private const float PollSeconds = 0.5f;

        [SerializeField] private HubNav _hub;
        [SerializeField] private Button _button;
        [SerializeField] private GameObject _dot;
        [SerializeField] private NotifyPopup _popup;
        // Các đích của dòng.
        [SerializeField] private MissionsPage _missionsPage;
        [SerializeField] private MailPage _mailPage;
        // Dòng "Cốt truyện mới" mở trang Khách quen của màn Cốt truyện; tuỳ chọn.
        [SerializeField] private StoryHubView _storyHub;

        // Mèo khách của quán mới; tuỳ chọn.
        [SerializeField] private CafeView _cafe;

        private MissionService _missions;
        private GiftService _gifts;
        // Không bắt buộc: Alerts vẫn chạy khi mở không qua Boot hay quán không có khách quen.
        private RestaurantService _restaurant;
        private NotifySnapshot _shown;
        private float _pollLeft;

        private void OnEnable()
        {
            if (!HasAllReferences()) return;

            try
            {
                _missions = ServiceLocator.Get<MissionService>();
                _gifts = ServiceLocator.Get<GiftService>();
                _restaurant = ServiceLocator.Get<RestaurantService>();
            }
            catch (InvalidOperationException e)
            {
                // Mở không qua Boot: chấm tắt, hộp mở ra trống.
                Debug.LogError($"{nameof(NotifyView)}: {e.Message}", this);
                _missions = null;
                _gifts = null;
            }

            _button.onClick.AddListener(OpenBox);
            _popup.RowClicked += Go;
            Refresh(announce: false);
        }

        private void OnDisable()
        {
            if (_button != null) _button.onClick.RemoveListener(OpenBox);
            if (_popup != null) _popup.RowClicked -= Go;
            _missions = null;
            _gifts = null;
            _restaurant = null;
        }

        private bool HasAllReferences()
        {
            var ok = _hub != null && _button != null && _dot != null && _popup != null
                     && _missionsPage != null && _mailPage != null;
            if (!ok) Debug.LogError($"{nameof(NotifyView)}: references are not assigned.", this);
            return ok;
        }

        private void Update()
        {
            if (_missions == null) return;

            _pollLeft -= Time.unscaledDeltaTime;
            if (_pollLeft <= 0f) Refresh();
        }

        // announce: chấm đỏ vừa bật thì báo âm (lần dựng đầu của scene không báo).
        private void Refresh(bool announce = true)
        {
            _pollLeft = PollSeconds;
            _shown = Capture();
            var any = NotifyRule.HasAny(_shown);
            if (_dot.activeSelf != any)
            {
                _dot.SetActive(any);
                if (any && announce) AudioPlayer.Sound.Play(SoundCue.NotifyNew);
            }
        }

        private NotifySnapshot Capture()
        {
            if (_missions == null) return default;

            // Chưa mở Nhiệm vụ thì không nhắc: dòng nhắc dẫn thẳng vào trang đang khoá.
            var missionsOpen = FeatureGate.LockedHint(FeatureRules.Missions) == "";
            return new NotifySnapshot(missionsOpen && _missions.ClaimableCount(MissionService.TabDaily) > 0,
                missionsOpen && _missions.ClaimableCount(MissionService.TabNewbie) > 0, _gifts.ClaimableCount > 0, !CafeView.NewCafe && (_restaurant?.Iconic?.HasWaiting ?? false),
                IconicText.StoryNewAlert(_restaurant), WaitingGuest()?.DisplayName);
        }

        private GuestDefinition WaitingGuest() => _cafe != null ? _cafe.WaitingGuest : null;

        private void OpenBox()
        {
            Refresh();
            _popup.Open(_shown);
        }

        // Hộp đã đóng. Thưởng đã nhận ngay trước khi bấm vẫn tới trang, trang tự báo rỗng.
        public void Go(NotifyKind kind)
        {
            if (kind == NotifyKind.StoryNew)
            {
                _hub.Select(HubTab.Story);
                if (_storyHub != null) _storyHub.OpenRegulars();
                return;
            }

            _hub.Select(HubTab.Restaurant);

            switch (kind)
            {
                case NotifyKind.MissionReward:
                    _missionsPage.Open(NotifyRule.MissionTab(_shown));
                    break;
                case NotifyKind.GiftReward:
                    _mailPage.Open(true);
                    break;
                // Quán mới: mở luôn nhiệm vụ của mèo khách. Quán cũ: chỉ đưa về màn quán, huy hiệu và bong bóng "Giúp" nằm ở đó.
                case NotifyKind.IconicWaiting:
                    if (WaitingGuest() is { } guest) _cafe.OpenGuest(guest);
                    break;
                case NotifyKind.StoryNew:
                    break;
            }
        }
    }
}
