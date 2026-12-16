using System;
using BunDauPeo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Trình phát visual novel dùng chung: nền mờ, hộp thoại dưới, chân dung trái; chạm bất kỳ đâu để sang dòng kế, nút Bỏ qua, hết thì đóng.
    public class StoryPlayerPopup : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private Button _tapButton;
        [SerializeField] private Button _skipButton;
        [SerializeField] private Image _portrait;
        [SerializeField] private Text _speakerText;
        [SerializeField] private Text _bodyText;

        private StoryScript _script;
        private StoryPlayback _playback;
        private Action _onDone;
        private Sprite _defaultPortrait;

        public bool IsOpen => _root != null && _root.activeSelf;

        private void Awake()
        {
            if (_root == null || _tapButton == null || _skipButton == null || _portrait == null || _speakerText == null || _bodyText == null)
            {
                Debug.LogError($"{nameof(StoryPlayerPopup)}: a serialized reference is not assigned.", this);
                enabled = false;
                return;
            }
            _defaultPortrait = _portrait.sprite;
            _tapButton.onClick.AddListener(Next);
            _skipButton.onClick.AddListener(Finish);
            _root.SetActive(false);
        }

        // Phát `script`; script rỗng thì không mở gì (gọi onDone ngay).
        public void Play(StoryScript script, Action onDone = null)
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
            _root.SetActive(true);
            Show();
        }

        private void Next()
        {
            if (_playback == null) return;
            if (_playback.Advance()) Finish();
            else Show();
        }

        private void Show()
        {
            var line = _playback.Current;
            _speakerText.text = _script.Speaker(_playback.Index);
            _bodyText.text = _script.Text(_playback.Index);
            _portrait.sprite = line.Portrait != null ? line.Portrait : _defaultPortrait;
        }

        private void Finish()
        {
            _playback = null;
            _root.SetActive(false);
            var done = _onDone;
            _onDone = null;
            done?.Invoke();
        }
    }
}
