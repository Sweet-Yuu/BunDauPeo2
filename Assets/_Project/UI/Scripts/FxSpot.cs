using UnityEngine;

namespace BunDauPeo.UI
{
    // Điểm hiệu ứng (D-023 mục 8): RectTransform rỗng đặt trong màn, mọi hiệu ứng con (IFxPlayable, ParticleSystem) chạy khi điểm bật và dừng khi tắt.
    // Hiệu ứng vẽ đúng lớp của màn chứa nó; màn đóng thì hiệu ứng tắt theo. Code chỉ gọi Play()/PlayAt(), không biết hiệu ứng nào.
    public class FxSpot : MonoBehaviour
    {
        // Bật sẵn (mưa, hộp Lên cấp): hiện là chạy. Tắt: chỉ chạy khi code gọi Play(), để mở lại màn không phát lại hiệu ứng cũ.
        [SerializeField] private bool _playOnEnable = true;

        private bool _armed;

        private void OnEnable()
        {
            if (_playOnEnable || _armed) PlayChildren(transform);
            _armed = false;
        }

        private void OnDisable() => StopChildren(transform);

        // shortcut: gọi lại khi đang chạy thì chạy lại từ đầu, không chồng vụ; cần chồng thì làm pool ở đây.
        public void Play()
        {
            _armed = true;
            gameObject.SetActive(false);
            gameObject.SetActive(true);
        }

        // Đặt điểm tại toạ độ màn hình (px, Canvas overlay) rồi chạy.
        public void PlayAt(Vector2 screenPoint)
        {
            if (transform is RectTransform rect && transform.parent is RectTransform parent
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint, null, out var local))
            {
                var anchor = parent.rect.min + Vector2.Scale((rect.anchorMin + rect.anchorMax) / 2f, parent.rect.size);
                rect.anchoredPosition = local - anchor;
            }
            Play();
        }

        public static void PlayChildren(Transform spot)
        {
            foreach (var fx in spot.GetComponentsInChildren<IFxPlayable>(true)) fx.Play();
            foreach (var ps in spot.GetComponentsInChildren<ParticleSystem>(true))
                if (ps.transform.parent == null || ps.transform.parent.GetComponentInParent<ParticleSystem>() == null) ps.Play(true);
        }

        public static void StopChildren(Transform spot)
        {
            foreach (var fx in spot.GetComponentsInChildren<IFxPlayable>(true)) fx.Stop();
            foreach (var ps in spot.GetComponentsInChildren<ParticleSystem>(true))
                if (ps.transform.parent == null || ps.transform.parent.GetComponentInParent<ParticleSystem>() == null) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
