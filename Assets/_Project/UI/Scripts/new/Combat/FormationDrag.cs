using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Nơi bắt đầu kéo mèo: một thẻ trong danh sách, hoặc cả bàn cờ. Thẻ nằm trong danh sách cuộn dọc nên kéo dọc là cuộn,
    // kéo ngang (về phía bàn) mới là nhấc mèo; giữ chuột đủ lâu là xem thông tin.
    public sealed class FormationDrag : MonoBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler,
        IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField, Tooltip("Danh sách cuộn chứa thẻ này; bàn cờ để trống")] private ScrollRect _scroll;

        private bool _scrolling;
        private bool _dragging;
        private float _pressed = -1f;

        // Trả false khi không có gì để nhấc ở chỗ đó.
        public Func<PointerEventData, bool> Began;
        public Action<PointerEventData> Moved;
        public Action<PointerEventData> Dropped;
        public Action Held;

        // Lần chạm vừa rồi đã tính là giữ thì không tính thêm là bấm.
        public bool WasHeld { get; private set; }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            if (_scroll != null) _scroll.OnInitializePotentialDrag(eventData);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _pressed = -1f;
            var delta = eventData.position - eventData.pressPosition;
            _scrolling = _scroll != null && Mathf.Abs(delta.y) > Mathf.Abs(delta.x);
            if (_scrolling) _scroll.OnBeginDrag(eventData);
            else _dragging = Began != null && Began(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_scrolling) _scroll.OnDrag(eventData);
            else if (_dragging) Moved?.Invoke(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_scrolling) _scroll.OnEndDrag(eventData);
            else if (_dragging) Dropped?.Invoke(eventData);
            _scrolling = _dragging = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            WasHeld = false;
            _pressed = 0f;
        }

        public void OnPointerUp(PointerEventData eventData) => _pressed = -1f;

        public void OnPointerExit(PointerEventData eventData) => _pressed = -1f;

        private void Update()
        {
            if (_pressed < 0f || Held == null) return;
            _pressed += Time.unscaledDeltaTime;
            if (_pressed < UiTuning.Current.Chess.HoldSeconds) return;
            _pressed = -1f;
            WasHeld = true;
            Held();
        }

        private void OnDisable()
        {
            _pressed = -1f;
            _scrolling = _dragging = false;
        }
    }
}
