using BunDauPeo.Core;

namespace BunDauPeo.UI
{
    // Âm mở/đóng hộp: gắn vào gốc mỗi hộp dựng bằng NavBarBuilder.OverBar. Hộp bật = PopupOpen, tắt = PopupClose; bỏ qua vài khung đầu của scene.
    // Phải ở file cùng tên class: khác tên thì scene chỉ lưu script nhúng và lúc chạy báo mất script.
    public class PopupSound : UnityEngine.MonoBehaviour
    {
        private const int WarmupFrames = 5;
        private int _born;

        private void Awake() => _born = UnityEngine.Time.frameCount;

        private void OnEnable()
        {
            if (UnityEngine.Time.frameCount - _born > WarmupFrames) AudioPlayer.Sound.Play(SoundCue.PopupOpen);
        }

        private void OnDisable()
        {
            if (UnityEngine.Time.frameCount - _born > WarmupFrames) AudioPlayer.Sound.Play(SoundCue.PopupClose);
        }
    }
}
