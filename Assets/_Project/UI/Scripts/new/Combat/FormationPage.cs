using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Màn Đội hình (spec Trận cờ 6, khung A). Mở từ Bản đồ thì có địch của màn và nút Vào trận; mở từ Lobby thì chỉ xếp và Lưu.
    // Kéo thả, hoặc bấm mèo rồi bấm ô. Luật xếp nằm ở FormationService, trang này chỉ vẽ và chuyển thao tác.
    public sealed class FormationPage : MonoBehaviour, IHubFullScreen
    {
        private const int EnemyId = 1000;

        // Component nằm ở object luôn bật để còn nhận Open; _root chặn chạm xuống trang dưới.
        [SerializeField] private GameObject _root;
        [SerializeField, Tooltip("Gán ở scene: ẩn thanh dưới và thanh tài nguyên khi trang mở")] private HubNav _hub;
        [SerializeField] private CharacterCatalog _characters;
        [SerializeField] private Button _backButton;
        [SerializeField] private Text _stageLine;
        [Header("Bàn cờ")]
        [SerializeField] private ChessBoardView _board;
        [SerializeField] private FormationDrag _boardDrag;
        [SerializeField, Tooltip("Hình mèo đi theo ngón tay lúc kéo")] private Image _ghost;
        [Header("Danh sách")]
        [SerializeField, Tooltip("7 nút: Tất cả, rồi đúng thứ tự của ChessClass")] private Button[] _filters;
        [SerializeField] private RectTransform _cardGrid;
        [SerializeField] private FormationCardView _cardTemplate;
        [SerializeField] private ScrollRect _scroll;
        [Header("Dưới")]
        [SerializeField] private Text _counter;
        [SerializeField] private Text _message;
        [SerializeField] private Button _startButton;
        [SerializeField] private Text _startLabel;
        [SerializeField] private UnitInfoPanel _info;

        private readonly List<FormationCardView> _cards = new();
        private readonly ChessCellMark[] _marks = new ChessCellMark[ChessBoard.Size * ChessBoard.Size];

        private FormationService _formation;
        private CombatService _combat;
        private CharacterLevelService _levels;
        private Roster _roster;
        private GameData _data;
        private StageDefinition _stage;
        private ChessState _shown;
        private ChessClass _filter;
        private string _picked;
        private string _dragged;
        private bool _busy;
        private bool _affordable;

        public bool IsOpen => _root != null && _root.activeSelf;

        // stage null: mở từ Lobby.
        public void Open(StageDefinition stage)
        {
            if (!Bind()) return;
            _stage = stage;
            _busy = false;
            _picked = null;
            _dragged = null;
            _filter = ChessClass.None;
            _ghost.enabled = false;
            _info.Close();
            _message.text = "";
            _formation.Reload();
            _stageLine.text = stage == null ? "" : UiText.Format("formation.stage_line", stage.DisplayName, stage.RecommendedLevel);
            _root.SetActive(true);
            _hub.SetBarHidden(this, true);
            // Bàn lần mở trước có thể còn quân của màn khác.
            _board.Sync(new ChessState(), Character);
            Redraw();
            _scroll.verticalNormalizedPosition = 1f;
        }

        // Quay lại: bỏ phần xếp chưa lưu.
        public void Close()
        {
            if (!IsOpen) return;
            _info.Close();
            _root.SetActive(false);
            _hub.SetBarHidden(this, false);
            _stage = null;
            _formation.Reload();
        }

        // Dịch vụ lấy lại mỗi lần mở: đổi tài khoản là một bộ dịch vụ mới.
        private bool Bind()
        {
            if (ServiceLocator.TryGet(out _formation) && ServiceLocator.TryGet(out _combat) && ServiceLocator.TryGet(out _levels)
                && ServiceLocator.TryGet(out _roster) && ServiceLocator.TryGet(out _data)) return true;
            Debug.LogError($"{nameof(FormationPage)}: opened without Boot services.", this);
            return false;
        }

        private void Awake()
        {
            _board.Init(OnCell, OnCellHeld);
            _boardDrag.Began = e => BeginDrag(PieceAt(CellAt(e, e.pressPosition)), e);
            _boardDrag.Moved = MoveGhost;
            _boardDrag.Dropped = e => Drop(e, fromBoard: true);
            for (var i = 0; i < _filters.Length; i++)
            {
                var filter = (ChessClass)i;
                _filters[i].onClick.AddListener(() => OnFilter(filter));
            }

            _backButton.onClick.AddListener(Close);
            _startButton.onClick.AddListener(OnStart);
        }

        private void Update()
        {
            // Thể lực hồi theo giờ nên nút Vào trận phải tự sáng lên khi vừa đủ.
            if (IsOpen && _stage != null && _affordable != _combat.Stamina.CanAfford(_stage.StaminaCost)) Redraw();
        }

        private CharacterDefinition Character(string id) => _characters.TryGet(id, out var character) ? character : null;

        // ---- Vẽ ----

        private ChessPlacement WithGrowth(string id, int cell) => new()
        {
            CharacterId = id, Cell = cell, Level = LevelOf(id), StarUps = _combat.Stars.GetStarUps(id),
        };

        // Mèo chưa có vẫn xem được chỉ số ở cấp 1.
        private int LevelOf(string id) => Mathf.Max(1, _levels.GetLevel(id));

        private void Redraw()
        {
            var team = _formation.Current;
            var stage = _stage == null ? null : _data.Stages.Find(s => s.Id == _stage.Id);
            _shown = ChessRules.Setup(_data, stage != null ? stage.Enemies : new List<ChessEnemyData>(), team.Select(p => WithGrowth(p.CharacterId, p.Cell)).ToList());
            // Số quân đi theo nhân vật chứ không theo thứ tự xếp, để hình trên bàn không đổi mèo giữa chừng.
            for (var i = 0; i < _shown.Pieces.Count; i++)
                _shown.Pieces[i].Id = i < team.Count ? 1 + _data.Characters.FindIndex(c => c.Id == team[i].CharacterId) : EnemyId + i - team.Count;
            _board.Sync(_shown, Character);

            for (var i = 0; i < _marks.Length; i++) _marks[i] = _picked != null && i < 2 * ChessBoard.Size ? ChessCellMark.Move : ChessCellMark.None;
            _board.Show(_marks, _shown.Pieces.Find(p => p.Side == (int)ChessSide.Player && p.CharacterId == _picked)?.Id ?? 0);

            RedrawCards();
            var queen = _data.Chess.Classes.Find(c => c.Class == (int)ChessClass.Queen);
            _counter.text = UiText.Format("formation.slots", _formation.SlotsUsed, _formation.SlotLimit, queen?.Slots ?? 0);
            RedrawStart();
        }

        private void RedrawCards()
        {
            var rows = FormationRows.Build(_characters.Items, _roster.IsOwned, _formation.Current, _filter);
            while (_cards.Count < rows.Count)
            {
                var card = Instantiate(_cardTemplate, _cardGrid);
                card.name = $"CharacterCard{_cards.Count}";
                card.Button.onClick.AddListener(() => OnCard(card));
                card.Drag.Began = e => BeginDrag(card.Row.Owned ? card.Row.Character.Id : null, e);
                card.Drag.Moved = MoveGhost;
                card.Drag.Dropped = e => Drop(e, fromBoard: false);
                card.Drag.Held = () => ShowInfo(card.Row.Character);
                _cards.Add(card);
            }

            for (var i = 0; i < _cards.Count; i++)
            {
                _cards[i].gameObject.SetActive(i < rows.Count);
                if (i < rows.Count) _cards[i].Bind(rows[i], rows[i].Character.Id == _picked);
            }

            var palette = UiPalette.Current.Chess;
            for (var i = 0; i < _filters.Length; i++) _filters[i].targetGraphic.color = i == (int)_filter ? palette.FilterOn : palette.FilterOff;
        }

        // Nút xám thì dòng dưới của nút ghi lý do.
        private void RedrawStart()
        {
            var error = _formation.Error;
            _affordable = _stage == null || _combat.Stamina.CanAfford(_stage.StaminaCost);
            _startButton.interactable = !_busy && error == ChessFormationError.None && _affordable;
            var line = error != ChessFormationError.None ? ErrorText(error)
                : _stage == null ? ""
                : _affordable ? UiText.Format("formation.stamina", _stage.StaminaCost)
                : CombatViewText.EnterFailedLine(EnterStageStatus.NotEnoughStamina);
            var title = UiText.Get(_stage == null ? "formation.save" : "formation.start");
            _startLabel.text = line == "" ? title : $"{title}\n<size=26>{line}</size>";
        }

        public static string ErrorText(ChessFormationError error) => UiText.Get($"formation.error_{error.ToString().ToLowerInvariant()}");

        // ---- Bấm ----

        private void OnFilter(ChessClass filter)
        {
            _filter = filter;
            Redraw();
            _scroll.verticalNormalizedPosition = 1f;
        }

        private void OnCard(FormationCardView card)
        {
            if (_busy || card.Drag.WasHeld) return;
            var id = card.Row.Character.Id;
            if (!card.Row.Owned)
            {
                _message.text = UiText.Get("formation.not_owned");
                return;
            }

            Pick(_picked == id ? null : id);
        }

        private void OnCell(int cell)
        {
            if (_busy) return;
            var there = PieceAt(cell);
            if (_picked == null)
            {
                if (there != null) Pick(there);
                else OnCellHeld(cell);
                return;
            }

            if (there == _picked) Pick(null);
            else Place(_picked, cell);
        }

        private void OnCellHeld(int cell)
        {
            var piece = _shown?.Pieces.Find(p => p.Cell == cell);
            if (piece == null) return;
            var level = piece.Side == (int)ChessSide.Enemy
                ? _data.Stages.Find(s => s.Id == _stage.Id).Enemies.Find(e => ChessBoard.Cell(e.Column, e.Row) == cell).Level
                : LevelOf(piece.CharacterId);
            _info.Show(piece, Character(piece.CharacterId), level);
        }

        private void Pick(string id)
        {
            _picked = id;
            _message.text = id == null ? "" : UiText.Get("formation.pick_cell");
            Redraw();
        }

        private void Place(string id, int cell)
        {
            _picked = null;
            _message.text = _formation.Place(id, cell) ? "" : ErrorText(_formation.Refused);
            Redraw();
        }

        private void ShowInfo(CharacterDefinition character)
        {
            var piece = ChessRules.Setup(_data, new List<ChessEnemyData>(), new[] { WithGrowth(character.Id, 0) }).Pieces[0];
            _info.Show(piece, character, LevelOf(character.Id));
        }

        // ---- Kéo thả ----

        private string PieceAt(int cell) => _formation.Current.FirstOrDefault(p => p.Cell == cell)?.CharacterId;

        private int CellAt(PointerEventData e, Vector2 screen)
        {
            for (var i = 0; i < _marks.Length; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(_board.CellAt(i).Rect, screen, e.pressEventCamera)) return i;
            return -1;
        }

        private bool BeginDrag(string id, PointerEventData e)
        {
            if (_busy || id == null) return false;
            _dragged = id;
            Pick(id);
            _ghost.sprite = ChessUnitCard.PictureOf(Character(id));
            _ghost.enabled = true;
            MoveGhost(e);
            return true;
        }

        private void MoveGhost(PointerEventData e)
        {
            var parent = (RectTransform)_ghost.transform.parent;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position, e.pressEventCamera, out var point))
                _ghost.transform.localPosition = point;
        }

        // Thả lên ô thì đặt. Nhấc quân từ bàn thả ra ngoài thì gỡ khỏi đội; kéo thẻ mà không tới bàn thì thôi.
        private void Drop(PointerEventData e, bool fromBoard)
        {
            _ghost.enabled = false;
            var id = _dragged;
            _dragged = null;
            if (!IsOpen || id == null) return;
            var cell = CellAt(e, e.position);
            if (cell >= 0)
            {
                Place(id, cell);
                return;
            }

            if (fromBoard) _formation.Remove(id);
            Pick(null);
        }

        // ---- Lưu, vào trận ----

        private void OnStart()
        {
            if (_busy || _formation.Error != ChessFormationError.None) return;
            var saved = _formation.Save();
            if (_stage != null) Enter(_stage.Id);
            else _message.text = saved ? UiText.Get("formation.saved") : RestaurantViewText.SaveWarning(false);
        }

        // Một lần mỗi lần bấm; chỉ Entered mới mở trận.
        private async void Enter(string stageId)
        {
            _busy = true;
            _message.text = "";
            RedrawStart();
            try
            {
                var result = await _combat.EnterStageAsync(stageId, _formation.Current);
                if (this == null) return;
                if (result.Status == EnterStageStatus.Entered)
                {
                    ChessBattleView.Open(result.Battle);
                    return;
                }

                _message.text = CombatViewText.EnterFailedLine(result.Status);
            }
            catch (Exception e)
            {
                // Lỗi ngoài ý muốn: bật lại nút, không treo trang.
                Debug.LogException(e);
            }

            _busy = false;
            if (this != null && IsOpen) RedrawStart();
        }
    }
}
