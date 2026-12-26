using System;
using System.Collections.Generic;
using System.Linq;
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
        [SerializeField] private EffectTipView _tip;
        [SerializeField] private SkillAimView _aim;
        [Header("Thanh trên")]
        [SerializeField] private Text _turnCounter;
        [SerializeField] private Image _turnBanner;
        [SerializeField] private Text _turnBannerText;
        [SerializeField] private Button _speedButton;
        [SerializeField] private Text _speedLabel;
        [SerializeField] private Button _autoButton;
        [SerializeField] private Image _autoPicture;
        [SerializeField] private GameObject _autoFrame;
        [SerializeField] private Button _pauseButton;
        [Header("Thông báo ngắn")]
        [SerializeField] private GameObject _notice;
        [SerializeField] private Text _noticeText;
        [Header("Hộp tạm dừng và kết quả")]
        [SerializeField] private GameObject _box;
        [SerializeField] private Text _boxText;
        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _leaveButton;
        [SerializeField] private Text _leaveLabel;
        [SerializeField, Tooltip("Bật tắt rung và chớp; chỉ hiện khi tạm dừng")] private Button _shakeButton;
        [SerializeField] private Text _shakeLabel;
        [Header("Màn Thắng và màn Thua")]
        [SerializeField] private ChessWinView _win;
        [SerializeField] private ChessLoseView _lose;
        [Header("Hỏi lại trước khi bỏ trận")]
        [SerializeField] private GameObject _leaveBox;
        [SerializeField] private Button _leaveYesButton;
        [SerializeField] private Button _leaveNoButton;

        // Trận mà scene này sẽ mở; nơi gọi đặt rồi nạp scene.
        private static ChessBattle _next;

        private BattleSettings _settings;
        private ChessBattle _battle;
        private ChessBoardInput _input;
        private bool _animating;
        // Đang chờ một nhịp trước nước của địch, hoặc nước Auto đi hộ.
        private bool _moveWaiting;
        private float _moveDelay;
        private float _noticeLeft;
        private bool _paused;
        // Quân đang chọn ở lần vẽ trước: chỉ nhún lúc vừa được chọn.
        private int _selectedId;

        public ChessBattle Battle => _battle;
        public ChessBoardInput Input => _input;
        public ChessBoardView Board => _board;
        public bool WaitingForPlayer => _battle != null && !_paused && !_input.Locked;
        public bool Ended => _battle != null && _battle.IsOver && (_win.gameObject.activeSelf || _lose.gameObject.activeSelf);
        public ChessWinView Win => _win;
        public ChessLoseView Lose => _lose;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _next = null;

        public static void Open(ChessBattle battle)
        {
            _next = battle;
            SceneManager.LoadScene(SceneName);
        }

        private void Start()
        {
            var battle = _next;
            _next = null;
            Begin(battle);
        }

        public void Begin(ChessBattle battle)
        {
            _board.Init(OnTap, OnHold);
            _card.Init(ShowStatusTip, _tip.Hide);
            _skills.Init(OnSkill, ShowSkillTip, _tip.Hide, OnCastle, OnUse, OnCancel);
            _speedButton.onClick.AddListener(OnSpeed);
            _autoButton.onClick.AddListener(OnAuto);
            _pauseButton.onClick.AddListener(() => SetPaused(true));
            _continueButton.onClick.AddListener(() => SetPaused(false));
            _leaveButton.onClick.AddListener(OnLeave);
            _shakeButton.onClick.AddListener(OnShake);
            _leaveYesButton.onClick.AddListener(Leave);
            _leaveNoButton.onClick.AddListener(() => _leaveBox.SetActive(false));
            _win.Init(Leave, GoNext);
            _lose.Init(Leave, GoFormation, Retry, GoTip);
            // Mở thẳng scene trong Editor hoặc test: chưa có save thì dùng mặc định, không lưu.
            if (!ServiceLocator.TryGet(out _settings)) _settings = new BattleSettings(new PlayerSave(), () => true, () => DateTime.UtcNow);
            _player.Init(_settings.TakeCutscene, () => _settings.Shake);
            _aim.Init(OnAimStart, OnAimMove, OnAimEnd);
            _aim.enabled = false;
            _speedLabel.text = CombatViewText.SpeedLabel(_settings.Fast);
            DrawAuto();
            _notice.SetActive(false);
            _box.SetActive(false);
            _win.gameObject.SetActive(false);
            _lose.gameObject.SetActive(false);
            _leaveBox.SetActive(false);
            _tip.Hide();

            _battle = battle;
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
            _input.ViewOnly = _settings.Auto;
            Redraw();
            WaitForMove();
        }

        private void Update() => Step(Mathf.Min(Time.unscaledDeltaTime, MaxFrameSeconds));

        // Một khung hình của trận; test gọi thẳng để không phải chờ giờ thật.
        public void Step(float realSeconds)
        {
            if (_battle == null || _paused) return;
            var speed = Speed;
            var seconds = realSeconds * speed;
            DOTween.ManualUpdate(seconds, seconds);
            if (_noticeLeft > 0f)
            {
                _noticeLeft -= seconds;
                if (_noticeLeft <= 0f) _notice.SetActive(false);
            }

            _player.Tick(seconds, speed);
            if (!_moveWaiting) return;
            _moveDelay -= seconds;
            if (_moveDelay > 0f) return;
            _moveWaiting = false;
            if (_battle.IsPlayerTurn)
            {
                Do(_battle.ChooseForPlayer());
                return;
            }

            _input.Lock();
            PlayEvents(_battle.PlayEnemy());
        }

        // Nhân vào mọi thời gian của trận, nên x2 là nửa thời gian; Pace lớn hơn là cả trận chậm hơn.
        public float Speed => (_settings.Fast ? UiTuning.Current.Chess.FastSpeed : 1f) / UiTuning.Current.ChessFeel.Pace;

        private CharacterDefinition Character(string id) => _characters.TryGet(id, out var character) ? character : null;

        // ---- Thao tác ----

        // Lượt địch và lúc hoạt cảnh chạy vẫn chạm, giữ được, nhưng chỉ để xem.
        private bool CanView => _battle != null && !_paused && !_battle.IsOver;

        private void OnTap(int cell)
        {
            if (!CanView) return;
            var move = _input.Tap(cell);
            if (move != null) Do(move);
            else RedrawView();
        }

        private void OnHold(int cell)
        {
            if (!CanView) return;
            _input.Hold(cell);
            RedrawView();
        }

        // Giữ một ô lúc đang ngắm thì thôi ngắm, nên lượt mình phải vẽ cả băng trên cùng.
        private void RedrawView()
        {
            if (_input.Locked) RedrawSelection();
            else Redraw();
        }

        private void OnSkill(int index)
        {
            if (!WaitingForPlayer) return;
            _input.StartSkill(index);
            Redraw();
        }

        private void OnAimStart() => _input.BeginDrag();

        private void OnAimMove(Vector2 position)
        {
            if (!WaitingForPlayer) return;
            _input.Drag(position);
            Redraw();
        }

        private void OnAimEnd()
        {
            if (_input == null) return;
            _input.EndDrag();
            if (WaitingForPlayer) Redraw();
        }

        private void OnCastle()
        {
            if (!WaitingForPlayer) return;
            _input.StartCastle();
            Redraw();
        }

        private void OnUse()
        {
            if (WaitingForPlayer) Do(_input.Confirm());
        }

        private void ShowSkillTip(int index, RectTransform near)
        {
            var piece = _input.Selected;
            var character = piece != null ? Character(piece.CharacterId) : null;
            var skill = character != null ? ChessViewText.SkillAt(character, piece.Promoted, index) : null;
            if (skill == null) return;
            var detail = $"{ChessViewText.SkillMeta(skill, index == ChessRules.UltimateIndex)}\n{skill.Description}";
            _tip.Show(skill.DisplayName, detail, ChessEffectText.Lines(skill), near);
        }

        private void ShowStatusTip(ChessStatus status, RectTransform near) =>
            _tip.Show(UiText.Get("chess.status_title"), "", new[] { ChessEffectText.Line(status) }, near);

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

        private void PlayEvents(List<ChessEvent> events)
        {
            _animating = true;
            _player.Play(events, _battle.State, Notice, AfterEvents);
        }

        // Địch đi, hoặc Auto đi hộ, sau một nhịp để kịp nhìn. Hoạt cảnh đang chạy thì AfterEvents gọi lại.
        private void WaitForMove()
        {
            _moveWaiting = !_animating && !_battle.IsOver && (!_battle.IsPlayerTurn || _settings.Auto);
            _moveDelay = UiTuning.Current.Chess.EnemyDelay;
        }

        private void AfterEvents()
        {
            _animating = false;
            _board.Sync(_battle.State, Character);
            _input.Refresh();
            Redraw();
            if (_battle.IsOver)
            {
                var won = _battle.State.Result == (int)ChessResult.Won;
                AudioPlayer.Sound.Play(won ? SoundCue.ChessWin : SoundCue.ChessLose);
                if (won)
                {
                    ShowWin();
                    Claim();
                }
                else
                {
                    ShowLose();
                }

                return;
            }

            WaitForMove();
            if (_battle.IsPlayerTurn && IsLate && _battle.State.ExtraMovePieceId == 0) Notice(UiText.Format("chess.turns_left", TurnsLeft));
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
            RedrawSelection();
            var palette = UiPalette.Current.Chess;
            _turnCounter.text = ChessViewText.Turns(_battle.State.TurnsUsed, _battle.Data.Chess.TurnLimit);
            _turnCounter.color = IsLate ? palette.TurnsLate : palette.TurnsNormal;
            var auto = _settings.Auto && _battle.IsPlayerTurn;
            _turnBanner.color = auto ? palette.AutoOn : _battle.IsPlayerTurn ? palette.PlayerBanner : palette.EnemyBanner;
            _turnBannerText.text = _input.Skill >= 0 ? ChessViewText.AimBanner(_input.AimKind)
                : UiText.Get(_input.Castling ? "chess.castle" : auto ? "chess.auto_turn" : _battle.IsPlayerTurn ? "chess.your_turn" : "chess.enemy_turn");
        }

        // Phần đổi theo lựa chọn. Số lượt và băng trên cùng không ở đây: chạm xem giữa hoạt cảnh không được làm chúng nhảy trước.
        private void RedrawSelection()
        {
            var selected = _input.Selected;
            var character = selected != null ? Character(selected.CharacterId) : null;
            _board.Show(_input.Marks(), _input.SelectedId);
            if (_input.SelectedId != _selectedId && _board.Piece(_input.SelectedId) is var picked && picked != null) picked.Select();
            _selectedId = _input.SelectedId;
            _aim.enabled = !_input.Locked && _input.Skill >= 0 && _input.AimKind == ChessAimKind.Place;
            _board.ShowGhosts(_input.Castling ? _input.CastleKingCell : -1, PictureIn(_input.CastleKingId), _input.Castling ? _input.CastleRookCell : -1, PictureIn(_input.CastleRookId));
            _card.Show(selected, character, _battle.Stage.RecommendedLevel);
            _skills.Show(selected, character, _input);
        }

        private Sprite PictureIn(int pieceId)
        {
            var piece = _battle.State.Pieces.Find(p => p.Id == pieceId);
            var character = piece != null ? Character(piece.CharacterId) : null;
            return character != null ? ChessUnitCard.PictureOf(character) : null;
        }

        // ---- Tốc độ, tạm dừng, kết quả ----

        private void OnSpeed()
        {
            _settings.Fast = !_settings.Fast;
            _speedLabel.text = CombatViewText.SpeedLabel(_settings.Fast);
        }

        // Bấm được cả khi hoạt cảnh đang chạy hoặc lượt địch: nước đang đi chạy nốt, đổi từ nước kế.
        private void OnAuto()
        {
            if (_battle == null || _battle.IsOver) return;
            _settings.Auto = !_settings.Auto;
            DrawAuto();
            _input.ViewOnly = _settings.Auto;
            // Lượt địch đang chờ nhịp thì để yên, bấm liên tục không làm địch chậm lại.
            if (_battle.IsPlayerTurn) WaitForMove();
            if (_battle.IsPlayerTurn && !_animating) Redraw();
            else RedrawSelection();
        }

        private void DrawAuto()
        {
            var palette = UiPalette.Current.Chess;
            _autoPicture.color = _settings.Auto ? palette.AutoOn : palette.AutoOff;
            _autoFrame.SetActive(_settings.Auto);
        }

        private void SetPaused(bool paused)
        {
            if (_battle == null || _battle.IsOver) return;
            _paused = paused;
            FramePlayer.Paused = paused;
            if (paused) ShowBox(UiText.Get("combat.pause_title"), canContinue: true);
            else _box.SetActive(false);
        }

        // Cờ dùng chung mọi FramePlayer: bỏ trận lúc đang tạm dừng thì màn sau phải cử động lại.
        private void OnDisable() => FramePlayer.Paused = false;

        private void OnShake()
        {
            _settings.Shake = !_settings.Shake;
            DrawShake();
        }

        private void DrawShake()
        {
            var palette = UiPalette.Current.Chess;
            _shakeButton.image.color = _settings.Shake ? palette.OptionOn : palette.AutoOff;
            _shakeLabel.color = palette.OptionOnText;
            _shakeLabel.text = UiText.Get(_settings.Shake ? "chess.shake_on" : "chess.shake_off");
        }

        // Gửi ngay ở nền; màn Thắng không chờ mạng, vùng thưởng chờ tới khi server trả lời. Rời scene trước khi có trả lời thì server vẫn
        // trao thưởng (spec Trận cờ 5.4). Thua hoặc bỏ trận không gửi gì.
        private async void Claim()
        {
            var result = new StageCompleteResult(StageCompleteStatus.NotPaid);
            if (ServiceLocator.TryGet<CombatService>(out var service))
            {
                try
                {
                    result = await service.Progress.CompleteAsync(_battle);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    result = new StageCompleteResult(StageCompleteStatus.Offline);
                }
            }

            if (this == null) return;
            _win.ShowReward(ChessResultText.Reward(result));
        }

        private bool HasTicket => _battle != null && !string.IsNullOrEmpty(_battle.Ticket);

        private StageProgressService Progress => ServiceLocator.TryGet<CombatService>(out var service) ? service.Progress : null;

        private string StageName => Progress?.Find(_battle.Stage.Id)?.DisplayName ?? _battle.Stage.Id;

        private void ShowWin()
        {
            var stats = _battle.Stats;
            var line = ChessResultText.WinLine(StageName, _battle.State.TurnsUsed, _battle.Data.Chess.TurnLimit);
            _win.Show(line, stats.Rows, stats.Mvp, Character, HasTicket && Progress?.NextStage(_battle.Stage.Id) != null);
        }

        // Vua còn sống nghĩa là thua vì hết lượt.
        private void ShowLose()
        {
            var king = _battle.State.Pieces.Find(p => p.Side == (int)ChessSide.Player && p.Class == (int)ChessClass.King && p.Hp > 0);
            var reason = ChessResultText.LoseReason(king != null, _battle.State.TurnsUsed, _battle.Data.Chess.TurnLimit);
            _tips = GatherTips();
            var texts = _tips.Select(TipText).ToList();
            var retry = RetryCheck();
            _lose.Show(reason, KingPicture(), texts, retry == StageEnterStatus.Ready, HasTicket, RetryNote(retry));
        }

        private Sprite KingPicture()
        {
            foreach (var row in _battle.Stats.Rows)
            {
                var who = Character(row.CharacterId);
                if (who != null && who.ChessClass == ChessClass.King) return ChessUnitCard.PictureOf(who);
            }

            return null;
        }

        // Chỉ những việc làm được ngay (đủ Coin, đủ mảnh, đủ Gem, còn chỗ trong đội).
        private List<PowerTip> GatherTips()
        {
            if (!ServiceLocator.TryGet(out CharacterLevelService levels) || !ServiceLocator.TryGet(out StarService stars)
                || !ServiceLocator.TryGet(out Roster roster) || !ServiceLocator.TryGet(out Wallet wallet)) return new List<PowerTip>();
            var members = _battle.Team.Select(t => new TipMember(t.CharacterId, levels.GetLevel(t.CharacterId), levels.CanLevelUp(t.CharacterId), stars.CanStarUp(t.CharacterId))).ToList();
            var fill = PowerTips.FindFill(_battle.Data, _battle.Team, roster.GetOwned().Select(c => c.Id));
            var gem = wallet.Get(CurrencyType.Gem);
            var canPull = FeatureGate.LockedHint(FeatureRules.Gacha) == "" && _battle.Data.Banners.Any(b => b.SingleCostGem > 0 && gem >= b.SingleCostGem);
            return PowerTips.Build(members, fill, canPull);
        }

        private (string Title, string Detail) TipText(PowerTip tip)
        {
            var who = Character(tip.CharacterId);
            var name = who != null ? who.DisplayName : tip.CharacterId;
            var level = ServiceLocator.TryGet(out CharacterLevelService levels) ? levels.GetLevel(tip.CharacterId) : 0;
            return (ChessResultText.TipTitle(tip, name), ChessResultText.TipDetail(tip, name, level, _battle.Stage.RecommendedLevel));
        }

        private StageEnterStatus RetryCheck() => HasTicket && Progress != null ? Progress.CanEnter(_battle.Stage.Id, _battle.Team.Count) : StageEnterStatus.Invalid;

        // Trận thử không vé thì không có Đánh lại; không đủ thể lực thì nói rõ lý do.
        private string RetryNote(StageEnterStatus status) => !HasTicket ? ""
            : status == StageEnterStatus.Ready ? CombatViewText.StaminaUsed(_battle.Stage.StaminaCost) : CombatViewText.EnterFailedLine(status);

        // "Đi" ở một gợi ý: về Lobby, mở đúng chỗ làm việc đó.
        private void GoTip(int index)
        {
            if (index < 0 || index >= _tips.Count) return;
            var tip = _tips[index];
            switch (tip.Kind)
            {
                case PowerTipKind.LevelUp:
                case PowerTipKind.StarUp:
                    HubFocus.Character(tip.CharacterId, tip.Kind == PowerTipKind.StarUp);
                    HubNav.OpenOnNextLoad(HubTab.Characters, menu: false, stageMap: false, focusStageId: null);
                    break;
                case PowerTipKind.FillSlot:
                    GoFormation();
                    return;
                default:
                    HubNav.OpenOnNextLoad(HubTab.Gacha, menu: false, stageMap: false, focusStageId: null);
                    break;
            }

            SceneManager.LoadScene(HubNav.SceneName);
        }

        // Về bản đồ và mở thẳng trang Đội hình của màn vừa thua.
        private void GoFormation()
        {
            HubFocus.Stage(StageOpen.Formation);
            Leave();
        }

        // Về bản đồ và mở thông tin màn sau.
        private void GoNext()
        {
            var next = Progress?.NextStage(_battle.Stage.Id);
            if (next == null)
            {
                Leave();
                return;
            }

            HubFocus.Stage(StageOpen.Info);
            HubNav.OpenOnNextLoad(HubTab.Stages, menu: false, stageMap: true, focusStageId: next.Id);
            SceneManager.LoadScene(HubNav.SceneName);
        }

        // Đánh lại giữ đội hình và trả thể lực qua EnterStage như lần đầu; thất bại thì ở lại màn Thua và báo lý do.
        private async void Retry()
        {
            if (!HasTicket || !ServiceLocator.TryGet<CombatService>(out var service)) return;
            var result = await service.EnterStageAsync(_battle.Stage.Id, _battle.Team);
            if (this == null) return;
            if (result.Status == EnterStageStatus.Entered) Open(result.Battle);
            else _lose.SetRetryNote(CombatViewText.EnterFailedLine(result.Status));
        }

        private List<PowerTip> _tips = new();

        // Trận chưa xong thì hỏi lại: bỏ trận không hoàn thể lực.
        private void OnLeave()
        {
            if (_battle == null || _battle.IsOver) Leave();
            else _leaveBox.SetActive(true);
        }

        // Trận thật về đúng chương của màn vừa đánh; trận thử (không vé) về Lobby như lúc mở.
        private void Leave()
        {
            if (_battle != null && !string.IsNullOrEmpty(_battle.Ticket))
                HubNav.OpenOnNextLoad(HubTab.Stages, menu: false, stageMap: true, focusStageId: _battle.Stage.Id);
            SceneManager.LoadScene(HubNav.SceneName);
        }

        private void ShowBox(string text, bool canContinue)
        {
            _boxText.text = text;
            _continueButton.gameObject.SetActive(canContinue);
            _shakeButton.gameObject.SetActive(canContinue);
            DrawShake();
            _leaveLabel.text = UiText.Get(canContinue ? "combat.surrender" : "combat.back_short");
            _box.SetActive(true);
        }
    }
}
