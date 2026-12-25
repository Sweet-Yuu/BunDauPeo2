using UnityEngine;

namespace BunDauPeo.UI
{
    // Cutscene tự làm bằng cửa sổ Animation: trạng thái đầu tiên của Animator được kéo giãn cho vừa Seconds.
    // Hình được đặt theo mốc thời gian, nên Animation Event và Particle System trong clip không chạy.
    public sealed class AnimatorCutscene : UltimateCutscene
    {
        [SerializeField] private Animator _animator;
        [SerializeField, Tooltip("Lớp chớp trắng (nếu có): tự ẩn khi người chơi tắt Rung và chớp")] private GameObject _flashLayer;

        public override void Draw(float time)
        {
            if (_flashLayer != null) _flashLayer.SetActive(Flash);
            if (_animator == null || _animator.runtimeAnimatorController == null) return;
            _animator.speed = 0f;
            // Dừng ngay trước 1 để clip lặp không quay về khung đầu.
            _animator.Play(0, 0, Mathf.Min(time / Seconds, 0.999f));
            _animator.Update(0f);
        }
    }
}
