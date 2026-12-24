using System;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BunDauPeo.UI
{
    // Vuốt trên bàn để dời vùng chiêu (spec Trận cờ 6.1, kiểu Chỉ định ô). Chỉ bật khi đang đặt chiêu:
    // bật luôn thì một lần chạm hơi lệch tay cũng bị EventSystem coi là kéo và mất lần bấm.
    public sealed class SkillAimView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField, Tooltip("Khung chứa đúng 6×6 ô")] private RectTransform _cells;

        private Action _started;
        private Action<Vector2> _moved;
        private Action _ended;

        // moved nhận vị trí theo ô: (0, 0) là giữa ô A1, số lẻ là nằm giữa hai ô.
        public void Init(Action started, Action<Vector2> moved, Action ended)
        {
            _started = started;
            _moved = moved;
            _ended = ended;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            _started?.Invoke();
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_cells, e.position, e.pressEventCamera, out var local)) _moved?.Invoke(ToCell(_cells.rect, local));
        }

        public void OnEndDrag(PointerEventData e) => _ended?.Invoke();

        // Tắt giữa lúc kéo (bấm Huỷ bằng ngón khác) thì EventSystem không gửi OnEndDrag nữa.
        private void OnDisable() => _ended?.Invoke();

        public static Vector2 ToCell(Rect board, Vector2 local) =>
            new((local.x - board.xMin) / board.width * ChessBoard.Size - 0.5f, (local.y - board.yMin) / board.height * ChessBoard.Size - 0.5f);
    }
}
