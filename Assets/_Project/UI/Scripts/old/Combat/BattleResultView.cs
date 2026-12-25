using System;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Màn kết quả của trận cũ. Trận thật đã sang bàn cờ (ChessBattleView) nên trận tới đây luôn là trận thử của dải DEV: không thưởng, không thể lực.
    // BattleView gọi Show mỗi khung khi trận đã hết và hoạt hình đã xong; Show chỉ làm việc ở lần đầu của mỗi trận.
    public class BattleResultView : MonoBehaviour
    {
        // _root chặn chạm xuống trận; component nằm ở object luôn bật để còn nhận Show.
        [SerializeField] private GameObject _root;
        [SerializeField] private Text _banner;
        [SerializeField] private RewardRow _rewardRow;
        // Gợi ý khi thua và dòng "Trận thử"; thưởng thắng thật nằm ở _rewardRow.
        [SerializeField] private Text _rewardText;
        [SerializeField] private Text _staminaText;
        [SerializeField] private Text _warningText;
        [SerializeField] private Text _messageText;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private Button _retryButton;
        [SerializeField] private Button _backButton;

        private CombatService _service;
        private BattleSession _shown;

        public bool IsOpen => _root != null && _root.activeSelf;

        public void Show(CombatService service, BattleSession session)
        {
            if (service == null || session == null || !HasAllReferences()) return;

            _service = service;
            if (ReferenceEquals(_shown, session)) return;

            _shown = session;
            _banner.text = CombatViewText.EndBanner(session.State);
            _messageText.text = "";
            _warningText.text = "";
            _rewardRow.Hide();
            _staminaText.text = "";
            _root.SetActive(true);

            var won = session.State == BattleState.Won;
            AudioPlayer.Sound.Play(won ? SoundCue.BattleWin : SoundCue.BattleLose);
            if (won) Fx.BurstScreenCenter(FxId.Confetti);
            else Fx.Shake((RectTransform)_root.transform, UiTuning.Current.Shake.Lose);
            // Thắng canh giữa quanh hàng ô thưởng; thua canh trái như ảnh mẫu.
            _rewardText.alignment = won ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            _staminaText.alignment = _rewardText.alignment;
            _confirmButton.gameObject.SetActive(won);
            _retryButton.gameObject.SetActive(!won);
            _backButton.gameObject.SetActive(!won);
            _retryButton.interactable = true;
            _rewardText.text = won ? CombatViewText.TrialLine() : CombatViewText.FailHint();
        }

        // Trận mới đã thay trận cũ (Thử lại, hoặc Reset): đóng.
        public void Hide()
        {
            _shown = null;
            if (_root != null) _root.SetActive(false);
        }

        private void OnEnable()
        {
            if (!HasAllReferences()) return;

            _confirmButton.onClick.AddListener(ToMap);
            _backButton.onClick.AddListener(ToMap);
            _retryButton.onClick.AddListener(Retry);
        }

        private void OnDisable()
        {
            if (_confirmButton != null) _confirmButton.onClick.RemoveListener(ToMap);
            if (_backButton != null) _backButton.onClick.RemoveListener(ToMap);
            if (_retryButton != null) _retryButton.onClick.RemoveListener(Retry);
        }

        private bool HasAllReferences()
        {
            var ok = _root != null && _banner != null && _rewardRow != null && _rewardText != null && _staminaText != null && _warningText != null
                     && _messageText != null && _confirmButton != null && _retryButton != null && _backButton != null;
            if (!ok) Debug.LogError($"{nameof(BattleResultView)}: references are not assigned.", this);
            return ok;
        }

        private void ToMap()
        {
            var stageId = _service?.Current?.Stage?.Id; // EndBattle xoá Current; Bản đồ mở đúng chapter của màn vừa chơi
            _service?.EndBattle();
            HubNav.OpenOnNextLoad(HubTab.Stages, menu: false, stageMap: true, focusStageId: stageId);
            SceneManager.LoadScene(BattleView.RestaurantScene);
        }

        private void Retry()
        {
            if (_shown == null || _service == null) return;
            if (_service.StartBattle(_shown.Stage.Id).Status == StartBattleStatus.Success) return;
            _messageText.text = CombatViewText.EnterFailedLine(EnterStageStatus.Unknown);
        }
    }
}
