using System;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Thông tin một màn đánh (spec Trận cờ 6, khung L): địch, cấp đề xuất, hai khung thưởng, nút Quét và Xếp đội hình.
    // Không tự vào trận: Xếp đội hình bắn Challenge, Bản đồ mở trang Đội hình.
    public class StageInfoPopup : MonoBehaviour, IHubPage, IResourcePage
    {
        // _root chặn chạm; component nằm ở object luôn bật để còn nhận Open.
        [SerializeField] private GameObject _root;
        [SerializeField] private Text _title;
        [SerializeField] private Text _infoLine;
        [SerializeField, Tooltip("Hình quân địch, trái sang phải; thừa thì ẩn")] private Image[] _enemies;
        [SerializeField] private RewardPanel _fixed;
        [SerializeField] private RewardPanel _once;
        [SerializeField] private Text _messageText;
        [SerializeField] private Button _cancelButton;
        [SerializeField] private Button _sweepButton;
        [SerializeField] private Text _sweepLabel;
        [SerializeField, Tooltip("Viền nét đứt và ổ khoá, chỉ hiện khi chưa quét được")] private GameObject[] _sweepLocks;
        [SerializeField] private Button _challengeButton;

        private CombatService _service;
        private StageDefinition _stage;
        private bool _busy;
        private StageCompleteStatus _shownSweep;

        public event Action<StageDefinition> Challenge;

        public bool IsOpen => _root != null && _root.activeSelf;

        public ResourceSlots Slots => ResourceSlots.Stamina;

        public void Open(CombatService service, StageDefinition stage)
        {
            if (service == null || stage == null || !HasAllReferences()) return;

            _service = service;
            _stage = stage;
            _busy = false;
            _title.text = UiText.Format("stage.title", stage.DisplayName);
            var limit = ServiceLocator.TryGet<GameData>(out var data) ? data.Chess.TurnLimit : 0;
            _infoLine.text = UiText.Format("stage.info_line", stage.RecommendedLevel, stage.StaminaCost, limit);
            // shortcut: dữ liệu cho tới 24 địch, hộp chỉ đủ chỗ cho số ô có sẵn; nới khi có màn đông hơn 8 quân.
            for (var i = 0; i < _enemies.Length; i++)
            {
                var enemy = i < stage.Enemies.Count ? stage.Enemies[i].Character : null;
                _enemies[i].transform.parent.gameObject.SetActive(enemy != null);
                if (enemy == null) continue;
                _enemies[i].sprite = ChessUnitCard.PictureOf(enemy);
                _enemies[i].color = UiPalette.Current.Chess.EnemyCat;
            }

            _root.SetActive(true);
            // Chương chưa làm trận cờ thì chưa có địch.
            _challengeButton.interactable = stage.Enemies.Count > 0;
            _messageText.text = stage.Enemies.Count > 0 ? "" : UiText.Get("stage.no_battle");
            Refresh();
        }

        public void Close()
        {
            _stage = null;
            if (_root != null) _root.SetActive(false);
        }

        private void OnEnable()
        {
            if (!HasAllReferences()) return;

            _cancelButton.onClick.AddListener(Close);
            _sweepButton.onClick.AddListener(OnSweep);
            _challengeButton.onClick.AddListener(OnChallengeClicked);
        }

        private void OnDisable()
        {
            if (_cancelButton != null) _cancelButton.onClick.RemoveListener(Close);
            if (_sweepButton != null) _sweepButton.onClick.RemoveListener(OnSweep);
            if (_challengeButton != null) _challengeButton.onClick.RemoveListener(OnChallengeClicked);
        }

        private void Update()
        {
            // Thể lực hồi theo giờ: nút Quét phải tự sáng lên khi vừa đủ.
            if (IsOpen && _stage != null && !_busy && _service.Progress.CanSweep(_stage.Id) != _shownSweep) Refresh();
        }

        private bool HasAllReferences()
        {
            var ok = _root != null && _title != null && _infoLine != null && _fixed != null && _once != null && _messageText != null
                     && _cancelButton != null && _sweepButton != null && _sweepLabel != null && _sweepLocks != null && _challengeButton != null
                     && _enemies != null && _enemies.Length > 0 && Array.TrueForAll(_enemies, e => e != null);
            if (!ok) Debug.LogError($"{nameof(StageInfoPopup)}: references are not assigned.", this);
            return ok;
        }

        private void Refresh()
        {
            var cleared = _service.Progress.GetStatus(_stage.Id) == StageStatus.Cleared;
            _fixed.Show(UiText.Get("stage.reward_fixed"), _stage.RepeatReward, _stage.RepeatItems, false);
            _once.Show(UiText.Get("stage.reward_once"), _stage.FirstClearReward, _stage.FirstClearItems, cleared);

            _shownSweep = _service.Progress.CanSweep(_stage.Id);
            _sweepButton.interactable = !_busy && _shownSweep == StageCompleteStatus.Success;
            ShowSweep(_shownSweep, _service.Progress.SweepTickets, _stage.StaminaCost);
        }

        // Chưa quét được thì nút xám, viền nét đứt, có ổ khoá và ghi lý do (khung U).
        public void ShowSweep(StageCompleteStatus status, long tickets, int staminaCost)
        {
            var locked = status != StageCompleteStatus.Success;
            var palette = UiPalette.Current.Chess;
            _sweepButton.image.color = locked ? palette.SweepLocked : palette.SweepReady;
            foreach (var part in _sweepLocks) part.SetActive(locked);
            _sweepLabel.color = locked ? palette.SweepLockedText : palette.SweepReadyText;
            _sweepLabel.text = $"{UiText.Get("stage.sweep")}\n<size=30>{SweepLine(status, tickets, staminaCost)}</size>";
        }

        private static string SweepLine(StageCompleteStatus status, long tickets, int staminaCost) => status switch
        {
            StageCompleteStatus.Success => UiText.Format("stage.sweep_cost", GiftFormat.Amount(tickets), staminaCost),
            StageCompleteStatus.NotEnoughTickets => UiText.Get("stage.sweep_no_ticket"),
            StageCompleteStatus.NotEnoughStamina => CombatViewText.EnterFailedLine(EnterStageStatus.NotEnoughStamina),
            _ => UiText.Get("stage.sweep_locked"),
        };

        // Một lần mỗi lần bấm: nút tắt tới khi server trả lời.
        private async void OnSweep()
        {
            if (_busy || _stage == null) return;

            _busy = true;
            _messageText.text = "";
            Refresh();
            var stage = _stage;
            var line = "";
            try
            {
                var result = await _service.Progress.SweepAsync(stage.Id);
                line = CombatViewText.RewardLines(result).Replace("\n", " · ");
                if (result.Status == StageCompleteStatus.Success) line = UiText.Format("stage.sweep_done", line);
            }
            catch (Exception e)
            {
                // Lỗi ngoài ý muốn: bật lại nút, không treo hộp.
                Debug.LogException(e);
            }

            // Hộp đã đóng hoặc đang xem màn khác thì không ghi gì.
            if (this == null || _stage != stage) return;
            _busy = false;
            _messageText.text = line;
            Refresh();
        }

        private void OnChallengeClicked()
        {
            if (!_busy && _stage != null) Challenge?.Invoke(_stage);
        }
    }
}
