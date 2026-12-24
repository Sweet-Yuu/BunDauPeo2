using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Một ô bàn cờ: chạm là chọn hoặc đi, giữ đủ lâu là xem. Lần chạm đã tính là giữ thì không tính thêm là bấm.
    [RequireComponent(typeof(Button))]
    public sealed class ChessCellView : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _moveDot;
        [SerializeField] private Image _attackFrame;
        [SerializeField] private Image _rangeTint;
        [SerializeField] private Image _areaTint;

        private Action<int> _tapped;
        private Action<int> _held;
        private int _cell;
        private float _pressed = -1f;
        private bool _wasHeld;

        public RectTransform Rect => (RectTransform)transform;

        public void Init(int cell, Action<int> tapped, Action<int> held)
        {
            _cell = cell;
            _tapped = tapped;
            _held = held;
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(OnClick);
        }

        public void Show(ChessCellMark mark)
        {
            _moveDot.enabled = (mark & ChessCellMark.Move) != 0;
            _attackFrame.enabled = (mark & ChessCellMark.Attack) != 0;
            _rangeTint.enabled = (mark & ChessCellMark.Range) != 0;
            _areaTint.enabled = (mark & ChessCellMark.Area) != 0;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _pressed = 0f;
            _wasHeld = false;
        }

        public void OnPointerUp(PointerEventData eventData) => _pressed = -1f;

        public void OnPointerExit(PointerEventData eventData) => _pressed = -1f;

        private void Update()
        {
            if (_pressed < 0f) return;
            _pressed += Time.unscaledDeltaTime;
            if (_pressed < UiTuning.Current.Chess.HoldSeconds) return;
            _pressed = -1f;
            _wasHeld = true;
            _held?.Invoke(_cell);
        }

        private void OnClick()
        {
            if (_wasHeld)
            {
                _wasHeld = false;
                return;
            }

            _tapped?.Invoke(_cell);
        }
    }
}
