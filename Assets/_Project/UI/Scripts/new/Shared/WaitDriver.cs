using DG.Tweening;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Chờ WaitOverlay.ShowAfterSeconds (đồng hồ thật) rồi hiện ô xoay + chữ, ô quay đều vô hạn; nhả chờ thì kill.
    // File riêng cùng tên class: gắn trong prefab (L-076).
    [RequireComponent(typeof(WaitOverlayView))]
    public class WaitDriver : MonoBehaviour
    {
        private WaitOverlayView _view;
        private TweenCallback _show;

        private void Awake()
        {
            _view = GetComponent<WaitOverlayView>();
            _show = Show;
        }

        public void Restart()
        {
            Stop();
            DOVirtual.DelayedCall(WaitOverlay.ShowAfterSeconds, _show).SetUpdate(true).SetTarget(this).SetLink(gameObject);
        }

        public void Stop()
        {
            DOTween.Kill(this);
            if (_view != null) DOTween.Kill(_view.Spinner.transform);
        }

        private void Show()
        {
            if (_view == null) return;
            // Chữ đọc lúc hiện, không lúc dựng: đổi ngôn ngữ giữa game vẫn đúng.
            _view.Text.text = UiText.Get("online.sending");
            _view.Spinner.SetActive(true);
            _view.Label.SetActive(true);
            var spin = _view.Spinner.transform;
            spin.localRotation = Quaternion.identity;
            var degrees = UiTuning.Current.Wait.SpinDegreesPerSecond;
            if (degrees <= 0f) return;
            spin.DORotate(new Vector3(0f, 0f, -360f), 360f / degrees, RotateMode.FastBeyond360)
                .SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart).SetUpdate(true).SetLink(_view.Spinner);
        }
    }
}
