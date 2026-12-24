using System;
using System.Collections.Generic;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Màn trận cờ (spec Trận cờ 6, khung B, B2, I). Nối bàn cờ, ô thông tin, cột chiêu với ChessBattle và giữ nhịp:
    // người chơi đi → phát hoạt cảnh → chờ một nhịp → địch đi → phát hoạt cảnh → người chơi.
    // Nằm ở scene riêng cạnh scene Battle cũ tới khi Task 13 thay hẳn trận cũ.
    public sealed class ChessBattleView : MonoBehaviour
    {
        public const string SceneName = "ChessBattle";
        private const int LateTurns = 5;
        // Khung hình bị khựng (nạp scene, đổi cửa sổ) không được làm hoạt cảnh nhảy cóc.
        private const float MaxFrameSeconds = 0.1f;

        [SerializeField] private CharacterCatalog _characters;
        [SerializeField] private ChessBoardView _board;
        [SerializeField] private ChessEventPlayer _player;
        [SerializeField] private ChessUnitCard _card;
        [SerializeField] private ChessSkillPanel _skills;
        [Header("Thanh trên")]
        [SerializeField] private Text _turnCounter;
        [SerializeField] private Image _turnBanner;
        [SerializeField] private Text _turnBannerText;
        [SerializeField] private Button _speedButton;
        [SerializeField] private Text _speedLabel;
        [SerializeField] private Button _pauseButton;
        [Header("Thông báo ngắn")]
        [SerializeField] private GameObject _notice;
        [SerializeField] private Text _noticeText;
        [Header("Hộp tạm dừng và kết quả")]
        [SerializeField] private GameObject _box;
        [SerializeField] private Text _boxText;
        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _leaveButton;

        // Trận mà scene này sẽ mở; nơi gọi đặt rồi nạp scene.
        private static ChessBattle _next;
        // shortcut: nhớ x2 tới khi tắt game; ghi vào PlayerSave khi trận cờ thay hẳn trận cũ (Task 13).
        private static bool _fast;

        private ChessBattle _battle;
        private ChessBoardInput _input;
        private bool _enemyWaiting;
        private float _enemyDelay;
        private float _noticeLeft;
        private bool _paused;

        public ChessBattle Battle => _battle;
        public ChessBoardInput Input => _input;
        public ChessBoardView Board => _board;
        public bool WaitingForPlayer => _battle != null && !_paused && !_input.Locked;
        public bool Ended => _battle != null && _battle.IsOver && _box.activeSelf;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _next = null;
            _fast = false;
        }

        public static void Open(ChessBattle battle)
        {
            _next = battle;
            SceneManager.LoadScene(SceneName);
        }

        private void Start()
        {
            _board.Init(OnTap, OnHold);
            _skills.Init(OnSkill, OnUse, OnCancel);
            _speedButton.onClick.AddListener(OnSpeed);
            _pauseButton.onClick.AddListener(() => SetPaused(true));
            _continueButton.onClick.AddListener(() => SetPaused(false));
            _leaveButton.onClick.AddListener(Leave);
            _speedLabel.text = CombatViewText.SpeedLabel(_fast);
            _notice.SetActive(false);
            _box.SetActive(false);

            _battle = _next;
            _next = null;
            if (_battle == null)
            {
                // Mở thẳng scene này trong Editor, không qua nút thử: không có trận để vẽ.
                ShowBox(UiText.Get("combat.empty_battle"), canContinue: false);
                return;
            }

            _input = new ChessBoardInput(_battle);
            _board.Sync(_battle.State, Character);
            // Chọn sẵn Vua để ô thông tin và cột chiêu không trống lúc vào trận.
            var king = _battle.State.Pieces.Find(p => p.Side == (int)ChessSide.Player && p.Class == (int)ChessClass.King);
            if (king != null) _input.Hold(king.Cell);
            Redraw();
        }

        private void Update()
        {
            if (_battle == null || _paused) return;
            var speed = _fast ? UiTuning.Current.Chess.FastSpeed : 1f;
            var seconds = Mathf.Min(Time.unscaledDeltaTime, MaxFrameSeconds) * speed;
            DOTween.ManualUpdate(seconds, seconds);
            if (_noticeLeft > 0f)
            {
                _noticeLeft -= seconds;
                if (_noticeLeft <= 0f) _notice.SetActive(false);
            }

            _player.Tick(seconds, speed);
            if (!_enemyWaiting) return;
            _enemyDelay -= seconds;
            if (_enemyDelay > 0f) return;
            _enemyWaiting = false;
            PlayEvents(_battle.PlayEnemy());
        }

        private CharacterDefinition Character(string id) => _characters.TryGet(id, out var character) ? character : null;

        // ---- Thao tác ----

        private void OnTap(int cell)
        {
            if (WaitingForPlayer) Do(_input.Tap(cell));
        }

        private void OnHold(int cell)
        {
            if (!WaitingForPlayer) return;
            _input.Hold(cell);
            Redraw();
        }

        private void OnSkill(int index)
        {
            if (!WaitingForPlayer) return;
            _input.StartSkill(index);
            Redraw();
        }

        private void OnUse()
        {
            if (WaitingForPlayer) Do(_input.Confirm());
        }

        // Cùng một nút: đang dùng chiêu là Huỷ, đang được đi thêm là Không đi.
        private void OnCancel()
        {
            if (!WaitingForPlayer) return;
            if (_input.ExtraMove)
            {
                Do(_input.SkipExtra());
                return;
            }

            _input.Cancel();
            Redraw();
        }

        private void Do(ChessMove? move)
        {
            if (move == null)
            {
                Redraw();
                return;
            }

            _input.Lock();
            // Vẽ trước khi trận đổi: bỏ dấu trên bàn, còn máu và lượt thì đợi hoạt cảnh xong mới đổi.
            Redraw();
            PlayEvents(_battle.Play(move.Value));
        }

        // ---- Nhịp trận ----

        private void PlayEvents(List<ChessEvent> events) => _player.Play(events, _battle.State, Notice, AfterEvents);

        private void AfterEvents()
        {
            _board.Sync(_battle.State, Character);
            _input.Refresh();
            Redraw();
            if (_battle.IsOver)
            {
                var won = _battle.State.Result == (int)ChessResult.Won;
                AudioPlayer.Sound.Play(won ? SoundCue.BattleWin : SoundCue.BattleLose);
                ShowBox(ChessViewText.Result(_battle.State.Result), canContinue: false);
                if (won) Claim();
                return;
            }

            if (!_battle.IsPlayerTurn)
            {
                _enemyWaiting = true;
                _enemyDelay = UiTuning.Current.Chess.EnemyDelay;
            }
            else if (IsLate && _battle.State.ExtraMovePieceId == 0) Notice(UiText.Format("chess.turns_left", TurnsLeft));
        }

        private int TurnsLeft => _battle.Data.Chess.TurnLimit - _battle.State.TurnsUsed;
        private bool IsLate => TurnsLeft <= LateTurns;

        private void Notice(string text)
        {
            _noticeText.text = text;
            _notice.SetActive(true);
            _noticeLeft = UiTuning.Current.Chess.NoticeSeconds;
        }

        private void Redraw()
        {
            var palette = UiPalette.Current.Chess;
            var selected = _input.Selected;
            var character = selected != null ? Character(selected.CharacterId) : null;
            _board.Show(_input.Marks(), _input.SelectedId);
            _card.Show(selected, character, _battle.Stage.RecommendedLevel);
            _skills.Show(selected, character, _input);
            _turnCounter.text = ChessViewText.Turns(_battle.State.TurnsUsed, _battle.Data.Chess.TurnLimit);
            _turnCounter.color = IsLate ? palette.TurnsLate : palette.TurnsNormal;
            _turnBanner.color = _battle.IsPlayerTurn ? palette.PlayerBanner : palette.EnemyBanner;
            _turnBannerText.text = UiText.Get(_battle.IsPlayerTurn ? "chess.your_turn" : "chess.enemy_turn");
        }

        // ---- Tốc độ, tạm dừng, kết quả ----

        private void OnSpeed()
        {
            _fast = !_fast;
            _speedLabel.text = CombatViewText.SpeedLabel(_fast);
        }

        private void SetPaused(bool paused)
        {
            if (_battle == null || _battle.IsOver) return;
            _paused = paused;
            if (paused) ShowBox(UiText.Get("combat.pause_title"), canContinue: true);
            else _box.SetActive(false);
        }

        // Gửi ngay ở nền; chữ Thắng không chờ mạng. Rời scene trước khi có trả lời thì server vẫn trao thưởng (spec Trận cờ 5.4).
        // Thua hoặc bỏ trận không gửi gì.
        private async void Claim()
        {
            if (!ServiceLocator.TryGet<CombatService>(out var service)) return;
            try
            {
                var result = await service.Progress.CompleteAsync(_battle);
                if (this == null) return;
                var lines = CombatViewText.RewardLines(result);
                if (lines != "") _boxText.text = $"{ChessViewText.Result(_battle.State.Result)}\n<size=34>{lines}</size>";
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        // Trận thật về đúng chương của màn vừa đánh; trận thử (không vé) về Lobby như lúc mở.
        private void Leave()
        {
            if (_battle != null && !string.IsNullOrEmpty(_battle.Ticket))
                HubNav.OpenOnNextLoad(HubTab.Stages, menu: false, stageMap: true, focusStageId: _battle.Stage.Id);
            SceneManager.LoadScene(BattleView.RestaurantScene);
        }

        private void ShowBox(string text, bool canContinue)
        {
            _boxText.text = text;
            _continueButton.gameObject.SetActive(canContinue);
            _box.SetActive(true);
        }
    }
}
