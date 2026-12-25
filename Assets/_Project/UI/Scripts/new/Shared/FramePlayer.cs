using System;
using BunDauPeo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Phát FrameClip lên một Image. Chạy theo giờ thật nên không phụ thuộc Time.timeScale.
    public sealed class FramePlayer : MonoBehaviour
    {
        // Trận cờ tạm dừng thì mọi mèo đứng khung; ai bật thì phải tắt khi rời màn.
        public static bool Paused;

        [SerializeField] private Image _image;

        private FrameClip _clip;
        private float _speed;
        private float _time;
        private Action _onDone;

        public bool Playing => _clip != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Paused = false;

        // Clip trống hoặc có ô ảnh trống không làm hỏng trận: báo xong ngay, hình giữ nguyên.
        // startAt: bắt đầu từ giây thứ mấy của clip, để nhiều quân không cùng nhịp.
        public void Play(FrameClip clip, float speed, Action onDone = null, float startAt = 0f)
        {
            _clip = null;
            if (clip == null || clip.Frames.Count == 0)
            {
                onDone?.Invoke();
                return;
            }

            _clip = clip;
            _speed = speed;
            _time = startAt;
            _onDone = onDone;
            Show(FrameAt(_time, clip.FramesPerSecond, clip.Frames.Count, clip.Loop));
        }

        public void Stop()
        {
            _clip = null;
            _onDone = null;
        }

        private void Update() => Tick(Time.unscaledDeltaTime);

        public void Tick(float seconds)
        {
            if (_clip == null || Paused) return;
            _time += seconds * _speed;
            Show(FrameAt(_time, _clip.FramesPerSecond, _clip.Frames.Count, _clip.Loop));
            if (_clip.Loop || _time * _clip.FramesPerSecond < _clip.Frames.Count) return;
            // Xoá trước khi báo: onDone thường gọi Play clip kế.
            var done = _onDone;
            Stop();
            done?.Invoke();
        }

        private void Show(int frame)
        {
            if (_clip.Frames[frame] != null) _image.sprite = _clip.Frames[frame];
        }

        public static int FrameAt(float seconds, float framesPerSecond, int count, bool loop)
        {
            if (count <= 0) return 0;
            var frame = Mathf.Max(0, Mathf.FloorToInt(seconds * framesPerSecond));
            return loop ? frame % count : Mathf.Min(frame, count - 1);
        }
    }
}
