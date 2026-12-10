using System;

namespace BunDauPeo.Core
{
    public enum AudioBus { Music, Sfx }

    // Cài đặt âm thanh lưu trong PlayerSave (D-005): không PlayerPrefs; Reset ghi đè new PlayerSave() nên về mặc định.
    [Serializable]
    public class AudioPrefs
    {
        public const float DefaultMusic = 0.6f;
        public const float DefaultSfx = 0.8f;

        public bool Muted = false;
        public float MusicVolume = DefaultMusic;
        public float SfxVolume = DefaultSfx;

        public static float Clamp01(float v) => float.IsNaN(v) ? 0f : v < 0f ? 0f : v > 1f ? 1f : v;

        // 0 khi tắt tiếng; còn lại là âm lượng của bus, đã kẹp 0..1 (save hỏng/sửa tay không làm vỡ loa).
        public float Effective(AudioBus bus) => Muted ? 0f : Clamp01(bus == AudioBus.Music ? MusicVolume : SfxVolume);

        public void CopyFrom(AudioPrefs o)
        {
            Muted = o.Muted;
            MusicVolume = o.MusicVolume;
            SfxVolume = o.SfxVolume;
        }
    }

    // Một chỗ giữ cài đặt âm thanh cho cả Tiêu đề (chưa có session) lẫn khi chơi. Bind khi session dựng xong.
    public sealed class SoundSettings
    {
        private PlayerSave _save;
        private Func<bool> _persist;
        private AudioPrefs _fallback = new();
        private bool _dirty;

        public SoundSettings(PlayerSave save, Func<bool> persist)
        {
            _save = save;
            _persist = persist;
        }

        public event Action Changed;

        // Save.Audio null (JSON ghi null) hoặc bị Reset thay object: luôn đọc lại từ Save, không giữ tham chiếu.
        public AudioPrefs Prefs => _save == null ? _fallback : _save.Audio ??= new AudioPrefs();

        public bool Muted => Prefs.Muted;
        public float Effective(AudioBus bus) => Prefs.Effective(bus);

        public void SetMuted(bool muted)
        {
            Prefs.Muted = muted;
            Touch();
        }

        public void SetVolume(AudioBus bus, float v)
        {
            if (bus == AudioBus.Music) Prefs.MusicVolume = AudioPrefs.Clamp01(v);
            else Prefs.SfxVolume = AudioPrefs.Clamp01(v);
            Touch();
        }

        public float Volume(AudioBus bus) => AudioPrefs.Clamp01(bus == AudioBus.Music ? Prefs.MusicVolume : Prefs.SfxVolume);

        // Lưu khi thả thanh trượt/bấm nút, không lưu mỗi khung hình khi kéo.
        public bool Commit()
        {
            if (!_dirty) return true; // không ghi đè save khi chưa đổi gì (vd. Xoá tài khoản vừa xoá bản đệm)
            _dirty = false;
            return _persist == null || _persist();
        }

        // Session dựng xong: nếu người chơi đã đổi ở Tiêu đề thì thắng bản server/save, ngược lại lấy theo save.
        public void Bind(PlayerSave save, Func<bool> persist)
        {
            var pending = _dirty ? new AudioPrefs() : null;
            pending?.CopyFrom(Prefs);
            _save = save;
            _persist = persist;
            if (pending != null)
            {
                Prefs.CopyFrom(pending);
                Commit();
            }
            Changed?.Invoke();
        }

        // Session bị bỏ (Xoá tài khoản, đăng xuất): không giữ save cũ, nếu không đổi âm ở Tiêu đề sẽ ghi lại dữ liệu đã xoá.
        public void Unbind()
        {
            _fallback.CopyFrom(Prefs);
            _save = null;
            _persist = null;
            _dirty = false;
        }

        public void NotifyReset() => Changed?.Invoke();

        private void Touch()
        {
            _dirty = true;
            Changed?.Invoke();
        }
    }
}
