using BunDauPeo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Nút bật/tắt tiếng dùng ở Tiêu đề (loa tròn) và Menu. Cùng một SoundSettings; lưu ngay khi bấm.
    public class AudioMuteButton : MonoBehaviour
    {
        // Chữ do view ghi lúc chạy theo trạng thái nên không gắn LocalizedText.
        [SerializeField] private Button _button;
        [SerializeField] private Image _image;
        [SerializeField] private Text _label;
        [SerializeField] private bool _speakerWording;
        [SerializeField] private Color _onColor = new(0.22f, 0.55f, 0.32f);
        [SerializeField] private Color _offColor = new(0.45f, 0.45f, 0.5f);

        private SoundSettings _settings;

        private void OnEnable()
        {
            if (_button == null || !ServiceLocator.TryGet(out _settings)) return;
            _button.onClick.AddListener(Toggle);
            _settings.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (_settings == null) return;
            _button.onClick.RemoveListener(Toggle);
            _settings.Changed -= Refresh;
            _settings = null;
        }

        private void Toggle()
        {
            _settings.SetMuted(!_settings.Muted);
            _settings.Commit();
            // Bật lại thì có tiếng bấm xác nhận; tắt thì im (router click đã chạy trước khi tắt).
            if (!_settings.Muted) AudioPlayer.Sound.Play(SoundCue.UiClick);
        }

        private void Refresh()
        {
            var muted = _settings.Muted;
            if (_image != null) _image.color = muted ? _offColor : _onColor;
            if (_label != null) _label.text = UiText.Get(_speakerWording ? (muted ? "audio.speaker_off" : "audio.speaker_on") : (muted ? "audio.off" : "audio.on"));
        }
    }
}
