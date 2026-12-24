using System;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Một ô bàn cờ: chạm là chọn hoặc đi, giữ đủ lâu là xem. Lần chạm đã tính là giữ thì không tính thêm là bấm.
    [RequireComponent(typeof(Button))]
    public sealed class ChessCellView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private HoldPress _hold;
        [SerializeField] private Image _moveDot;
        [SerializeField] private Image _attackFrame;
        [SerializeField] private Image _rangeTint;
        [SerializeField] private Image _areaTint;
        [SerializeField, Tooltip("Ô sẽ đứng khi nhập thành")] private GameObject _castleTint;
        [SerializeField, Tooltip("Vùng chiêu trước khi vuốt, nét đứt")] private GameObject _oldArea;

        public RectTransform Rect => (RectTransform)transform;

        public void Init(int cell, Action<int> tapped, Action<int> held)
        {
            _hold.Init(() => held(cell), null);
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(() =>
            {
                if (!_hold.TakeHeldClick()) tapped(cell);
            });
        }

        public void Show(ChessCellMark mark)
        {
            _moveDot.enabled = (mark & ChessCellMark.Move) != 0;
            _attackFrame.enabled = (mark & ChessCellMark.Attack) != 0;
            _rangeTint.enabled = (mark & ChessCellMark.Range) != 0;
            _areaTint.enabled = (mark & ChessCellMark.Area) != 0;
            _castleTint.SetActive((mark & ChessCellMark.Castle) != 0);
            _oldArea.SetActive((mark & ChessCellMark.Old) != 0);
        }
    }
}
