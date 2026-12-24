using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BunDauPeo.UI
{
    // Giữ đủ lâu thì báo một lần, thả hoặc trượt ra thì báo hết giữ. Dùng chung cho ô bàn cờ, nút chiêu và icon trạng thái.
    public sealed class HoldPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Action _held;
        private Action _released;
        private float _pressed = -1f;
        private bool _holding;
        private bool _wasHeld;

        public void Init(Action held, Action released)
        {
            _held = held;
            _released = released;
        }

        // Lần chạm đã tính là giữ thì không tính thêm là bấm: nơi nhận onClick hỏi câu này trước, hỏi xong là xoá dấu.
        public bool TakeHeldClick()
        {
            var held = _wasHeld;
            _wasHeld = false;
            return held;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _pressed = 0f;
            _wasHeld = false;
        }

        public void OnPointerUp(PointerEventData eventData) => End();

        public void OnPointerExit(PointerEventData eventData) => End();

        // Đối tượng bị ẩn giữa lúc giữ thì không nhận được lần thả tay.
        private void OnDisable() => End();

        private void Update() => Tick(Time.unscaledDeltaTime);

        public void Tick(float seconds)
        {
            if (_pressed < 0f) return;
            _pressed += seconds;
            if (_pressed < UiTuning.Current.Chess.HoldSeconds) return;
            _pressed = -1f;
            _wasHeld = true;
            _holding = true;
            _held?.Invoke();
        }

        private void End()
        {
            _pressed = -1f;
            if (!_holding) return;
            _holding = false;
            _released?.Invoke();
        }
    }
}
