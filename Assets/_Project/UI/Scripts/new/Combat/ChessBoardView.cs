using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Bàn 6×6: 36 ô có sẵn trong scene, quân và hiệu ứng nhân bản từ mẫu. Chỉ vẽ, không biết luật.
    public sealed class ChessBoardView : MonoBehaviour
    {
        [SerializeField, Tooltip("36 ô, xếp theo số ô: hàng 0 (phía người chơi) trước, trái sang phải")] private ChessCellView[] _cells;
        [SerializeField] private ChessPieceView _piecePrefab;
        [SerializeField] private RectTransform _pieceLayer;
        [SerializeField] private FramePlayer _fxTemplate;
        [SerializeField] private HitNumber _floatTemplate;
        [SerializeField, Tooltip("Bóng mờ Vua rồi Xe ở chỗ sẽ đứng khi nhập thành")] private Image[] _ghosts;
        [SerializeField] private Text[] _ghostLabels;

        private readonly Dictionary<int, ChessPieceView> _pieces = new();
        private readonly Stack<FramePlayer> _idleFx = new();
        private readonly Stack<HitNumber> _idleNumbers = new();
        private Vector2? _home;

        public IReadOnlyDictionary<int, ChessPieceView> Pieces => _pieces;

        public void Init(Action<int> tapped, Action<int> held)
        {
            for (var i = 0; i < _cells.Length; i++) _cells[i].Init(i, tapped, held);
        }

        public ChessCellView CellAt(int cell) => _cells[cell];

        public Vector2 Position(int cell) => _cells[cell].Rect.anchoredPosition;

        // Lệch cả bàn sang ngang so với chỗ gốc; 0 là đúng chỗ.
        public void Shake(float x)
        {
            var rect = (RectTransform)transform;
            _home ??= rect.anchoredPosition;
            rect.anchoredPosition = _home.Value + new Vector2(x, 0f);
        }

        public float CellSize => _cells[0].Rect.sizeDelta.x;

        // Đưa hình về đúng trạng thái trận: thêm quân thiếu, bỏ quân đã chết, đặt lại ô, máu, huy hiệu.
        public void Sync(ChessState state, Func<string, CharacterDefinition> characters)
        {
            foreach (var id in _pieces.Keys.Where(id => state.Pieces.All(p => p.Id != id)).ToList())
            {
                Destroy(_pieces[id].gameObject);
                _pieces.Remove(id);
            }

            foreach (var p in state.Pieces)
            {
                if (!_pieces.TryGetValue(p.Id, out var view))
                {
                    _pieces[p.Id] = view = Instantiate(_piecePrefab, _pieceLayer);
                    view.name = $"Piece{p.Id}";
                }

                DOTween.Kill(view.Rect);
                view.Bind(p, characters(p.CharacterId), p.Side == (int)ChessSide.Enemy);
                view.Rect.anchoredPosition = Position(p.Cell);
            }

            // Quân ở hàng gần người chơi vẽ đè lên quân phía sau.
            foreach (var view in _pieces.Values.OrderByDescending(v => ChessBoard.Row(v.Cell))) view.transform.SetAsLastSibling();
        }

        public ChessPieceView Piece(int id) => _pieces.TryGetValue(id, out var view) ? view : null;

        public void Show(ChessCellMark[] marks, int selectedId)
        {
            for (var i = 0; i < _cells.Length; i++) _cells[i].Show(marks[i]);
            foreach (var pair in _pieces) pair.Value.SetSelected(pair.Key == selectedId);
        }

        // Ô âm: không có bóng.
        public void ShowGhosts(int kingCell, Sprite king, int rookCell, Sprite rook)
        {
            Ghost(0, kingCell, king, ChessClass.King);
            Ghost(1, rookCell, rook, ChessClass.Rook);
        }

        private void Ghost(int index, int cell, Sprite picture, ChessClass chessClass)
        {
            _ghosts[index].gameObject.SetActive(cell >= 0);
            if (cell < 0) return;
            _ghosts[index].sprite = picture;
            _ghosts[index].rectTransform.anchoredPosition = Position(cell);
            _ghostLabels[index].text = ChessViewText.ClassName((int)chessClass);
        }

        public void PlayFx(FrameClip clip, int cell, float speed, float scale = 1f, float startAt = 0f)
        {
            if (clip == null) return;
            var fx = _idleFx.Count > 0 ? _idleFx.Pop() : Instantiate(_fxTemplate, _fxTemplate.transform.parent);
            ((RectTransform)fx.transform).anchoredPosition = Position(cell);
            fx.transform.localScale = Vector3.one * scale;
            fx.gameObject.SetActive(true);
            fx.transform.SetAsLastSibling();
            fx.Play(clip, speed, () =>
            {
                fx.gameObject.SetActive(false);
                _idleFx.Push(fx);
            }, startAt);
        }

        private const int NumberSize = 44, HeavyNumberSize = 58;

        // Số sát thương hoặc hồi máu bật từng chữ rồi bay lên từ ô. heavy: số chí mạng, to hơn và trắng một nhịp.
        public void Float(string text, Color color, int cell, bool heavy)
        {
            var tuning = UiTuning.Current.Chess;
            var number = _idleNumbers.Count > 0 ? _idleNumbers.Pop() : Instantiate(_floatTemplate, _floatTemplate.transform.parent);
            number.transform.SetAsLastSibling();
            number.Show(text, color, heavy ? HeavyNumberSize : NumberSize, whiteFirst: heavy);
            var label = number.GetComponent<Text>();
            var rect = label.rectTransform;
            DOTween.Kill(rect);
            rect.anchoredPosition = Position(cell);
            UiTween.AnchorPos(rect, rect.anchoredPosition + Vector2.up * tuning.FloatRise, tuning.FloatSeconds, Ease.OutQuad, manual: true);
            var fade = UiTween.Alpha(label, 0f, tuning.FloatSeconds, Ease.InQuad, manual: true);
            if (fade == null) Recycle(number);
            else fade.OnComplete(() => Recycle(number));
        }

        private void Recycle(HitNumber number)
        {
            number.gameObject.SetActive(false);
            _idleNumbers.Push(number);
        }
    }
}
