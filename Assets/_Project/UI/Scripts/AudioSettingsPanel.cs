using BunDauPeo.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Hai thanh trượt Nhạc/Hiệu ứng ở Menu. Kéo: đổi trong bộ nhớ ngay; thả: lưu (không lưu mỗi khung hình).
    // Tắt tiếng thì làm mờ nhưng vẫn kéo được, giá trị giữ nguyên.
    public class AudioSettingsPanel : MonoBehaviour
    {
        [SerializeField] private Slider _music;
        [SerializeField] private Slider _sfx;
        [SerializeField] private CanvasGroup _dim;

        private SoundSettings _settings;

        private void OnEnable()
        {
            if (_music == null || _sfx == null || !ServiceLocator.TryGet(out _settings)) return;
            _music.onValueChanged.AddListener(OnMusic);
            _sfx.onValueChanged.AddListener(OnSfx);
            _music.gameObject.AddComponent<ReleaseCommit>().Init(this, false);
            _sfx.gameObject.AddComponent<ReleaseCommit>().Init(this, true);
            _settings.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (_settings == null) return;
            _music.onValueChanged.RemoveListener(OnMusic);
            _sfx.onValueChanged.RemoveListener(OnSfx);
            foreach (var r in GetComponentsInChildren<ReleaseCommit>(true)) Destroy(r);
            _settings.Changed -= Refresh;
            _settings.Commit();
            _settings = null;
        }

        private void OnMusic(float v) => _settings.SetVolume(AudioBus.Music, v);
        private void OnSfx(float v) => _settings.SetVolume(AudioBus.Sfx, v);

        private void Released(bool sfx)
        {
            _settings.Commit();
            if (sfx) AudioPlayer.Sound.Play(SoundCue.UiClick);
        }

        // Đặt giá trị không bắn lại onValueChanged (tránh vòng lặp Changed → Refresh → Changed).
        private void Refresh()
        {
            _music.SetValueWithoutNotify(_settings.Volume(AudioBus.Music));
            _sfx.SetValueWithoutNotify(_settings.Volume(AudioBus.Sfx));
            if (_dim != null) _dim.alpha = _settings.Muted ? 0.45f : 1f;
        }

        private sealed class ReleaseCommit : MonoBehaviour, IPointerUpHandler
        {
            private AudioSettingsPanel _owner;
            private bool _sfx;
            public void Init(AudioSettingsPanel owner, bool sfx) { _owner = owner; _sfx = sfx; }
            public void OnPointerUp(PointerEventData eventData) => _owner.Released(_sfx);
        }
    }
}
