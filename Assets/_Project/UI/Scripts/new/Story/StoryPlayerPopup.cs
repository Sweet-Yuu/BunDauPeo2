using System;
using BunDauPeo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Màn truyện kiểu visual novel dùng chung (khung I): kín màn hình, nền cảnh, người đang nói bên trái, người nói trước đó mờ bên phải, khung thoại dưới.
    // Chạm bất kỳ đâu để sang câu kế; Tự chạy, Xem lại câu trước, Bỏ qua; hết thì đóng.
    public class StoryPlayerPopup : MonoBehaviour
    {
        // Tự chạy: mỗi câu đứng ít nhất chừng này, câu dài đứng lâu hơn.
        private const float AutoSeconds = 1.5f, AutoSecondsPerLetter = 0.05f;

        [SerializeField] private GameObject _root;
        [SerializeField] private Button _tapButton;
        [SerializeField] private Button _skipButton;
        [SerializeField] private Button _autoButton;
        [SerializeField] private Button _backButton;
        [SerializeField] private Image _portrait;
        [SerializeField] private Image _otherPortrait;
        [SerializeField] private Text _speakerText;
        [SerializeField] private Text _bodyText;

        private StoryScript _script;
        private StoryPlayback _playback;
        private Action _onDone;
        private Sprite _defaultPortrait;
        private Sprite _fallback;
        private bool _auto;
        private float _autoLeft;

        public bool IsOpen => PopupMotion.IsShown(_root);

        private void Awake()
        {
            if (_root == null || _tapButton == null || _skipButton == null || _autoButton == null || _backButton == null || _portrait == null
                || _otherPortrait == null || _speakerText == null || _bodyText == null)
            {
                Debug.LogError($"{nameof(StoryPlayerPopup)}: a serialized reference is not assigned.", this);
                enabled = false;
                return;
            }
            _defaultPortrait = _portrait.sprite;
            _tapButton.onClick.AddListener(Next);
            _skipButton.onClick.AddListener(Finish);
            _autoButton.onClick.AddListener(ToggleAuto);
            _backButton.onClick.AddListener(Back);
            _root.SetActive(false);
        }

        // Phát `script`; script rỗng thì không mở gì (gọi onDone ngay). portrait: chân dung của câu không ghi chân dung riêng.
        public void Play(StoryScript script, Action onDone = null, Sprite portrait = null)
        {
            if (!enabled) return;
            if (script == null || script.Count == 0)
            {
                onDone?.Invoke();
                return;
            }
            _script = script;
            _playback = new StoryPlayback(script);
            _onDone = onDone;
            _fallback = portrait != null ? portrait : _defaultPortrait;
            SetAuto(false);
            PopupMotion.Open(_root);
            Show();
        }

        private void Next()
        {
            if (_playback == null) return;
            if (_playback.Advance()) Finish();
            else Show();
        }

        private void Back()
        {
            if (_playback == null) return;
            _playback.Back();
            SetAuto(false);
            Show();
        }

        private void ToggleAuto() => SetAuto(!_auto);

        private void SetAuto(bool on)
        {
            _auto = on;
            _autoLeft = LineSeconds();
            var palette = UiPalette.Current.Cafe;
            _autoButton.targetGraphic.color = on ? palette.Selected : palette.StoryButton;
        }

        private float LineSeconds() => AutoSeconds + AutoSecondsPerLetter * _bodyText.text.Length;

        private void Update()
        {
            if (!_auto || _playback == null) return;
            _autoLeft -= Time.unscaledDeltaTime;
            if (_autoLeft <= 0f) Next();
        }

        private void Show()
        {
            var index = _playback.Index;
            var speaker = _script.Speaker(index);
            _speakerText.text = speaker;
            _bodyText.text = _script.Text(index);
            _portrait.sprite = PortraitOf(index);
            var other = OtherSpeaker(index, speaker);
            _otherPortrait.enabled = other >= 0;
            if (other >= 0) _otherPortrait.sprite = PortraitOf(other);
            _backButton.interactable = index > 0;
            _autoLeft = LineSeconds();
        }

        private Sprite PortraitOf(int index) => _script[index].Portrait != null ? _script[index].Portrait : _fallback;

        // Câu gần nhất trước đó của người khác, -1 khi chưa ai khác nói.
        private int OtherSpeaker(int index, string speaker)
        {
            for (var i = index - 1; i >= 0; i--)
                if (_script.Speaker(i) != speaker) return i;
            return -1;
        }

        private void Finish()
        {
            _playback = null;
            _auto = false;
            // Đóng trước, gọi sau: người gọi có thể phát ngay mẩu kế.
            PopupMotion.Close(_root);
            var done = _onDone;
            _onDone = null;
            done?.Invoke();
        }
    }
}
