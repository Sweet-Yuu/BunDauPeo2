using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Phần chung của hai hộp ở Tiêu đề (spec 2026-12-16 5.3): nền mờ chặn chạm, hộp hiện/ẩn bằng PopupTween, nút ✕.
    public abstract class TitleBox : MonoBehaviour
    {
        [SerializeField] private RectTransform _panel;
        [SerializeField] private CanvasGroup _dim;
        [SerializeField] private PopupTweenSettings _tween;
        [SerializeField] private Button _close;

        // Đúng ngay khi gọi Show/Hide, không chờ hiệu ứng.
        public bool IsShown { get; private set; }

        protected virtual void Awake() => Bind(_close, Hide);

        protected void Bind(Button button, System.Action clicked) => button.onClick.AddListener(() =>
        {
            PopupTween.Press((RectTransform)button.transform, _tween);
            clicked?.Invoke();
        });

        public void Show()
        {
            IsShown = true;
            gameObject.SetActive(true);
            PopupTween.Show(_panel, _dim, _tween);
        }

        public void Hide()
        {
            if (!IsShown) return;
            IsShown = false;
            PopupTween.Hide(_panel, _dim, _tween, () => gameObject.SetActive(false));
        }
    }
}
