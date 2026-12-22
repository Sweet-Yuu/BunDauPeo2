using System;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Một cụm hạt vẽ bằng Image con (Canvas overlay không hiện ParticleSystem): hạt dựng sẵn trong prefab `Fx<Tên>_PH`, thay prefab/sprite/số liệu
    // qua Inspector. Chạy bằng thời gian không co giãn; hết đời thì tự tắt (hồ chứa của FxLayer dùng lại). Loop = mưa: hạt tái sinh liên tục.
    public class UiFxBurst : MonoBehaviour, IFxPlayable
    {
        // Trần số hạt của một vụ nổ (spec mục 7).
        public const int MaxParts = 30;

        [SerializeField] private RectTransform[] _parts = Array.Empty<RectTransform>();
        [SerializeField] private float _lifetime = 0.8f;
        [SerializeField] private float _speedMin = 200f;
        [SerializeField] private float _speedMax = 500f;
        [SerializeField] private float _gravity = 900f;
        [SerializeField] private float _centerDegrees = 90f;
        [SerializeField] private float _spreadDegrees = 360f;
        [SerializeField] private float _startScale = 1f;
        [SerializeField] private float _endScale = 0.2f;
        // Vùng sinh hạt quanh điểm gốc (px); (0,0) = một điểm.
        [SerializeField] private Vector2 _area = Vector2.zero;
        [SerializeField] private bool _loop;

        private Vector2[] _pos;
        private Vector2[] _vel;
        private float[] _age;
        private Graphic[] _graphics;
        private float[] _alpha;
        private bool _active;
        private int _seed = 1;

        public int PartCount => _parts != null ? _parts.Length : 0;
        public float Lifetime => _lifetime;
        public bool IsPlaying => _active;

        public bool HasAllReferences => _parts != null && _parts.Length > 0 && Array.TrueForAll(_parts, p => p != null && p.GetComponent<Graphic>() != null);

        // Chạy tại tâm điểm hiệu ứng (FxSpot).
        public void Play() => Play(Vector2.zero);

        // Đặt tại anchoredPosition của cha (FxLayer) rồi phát.
        public void Play(Vector2 anchoredPosition)
        {
            if (!HasAllReferences) return;
            ((RectTransform)transform).anchoredPosition = anchoredPosition;
            Init();
            for (var i = 0; i < _parts.Length; i++) Respawn(i, _loop ? Next() * _lifetime : 0f);
            _active = true;
            gameObject.SetActive(true);
            Apply();
        }

        public void Stop()
        {
            _active = false;
            gameObject.SetActive(false);
        }

        private void Init()
        {
            if (_pos != null && _pos.Length == _parts.Length) return;
            _pos = new Vector2[_parts.Length];
            _vel = new Vector2[_parts.Length];
            _age = new float[_parts.Length];
            _alpha = new float[_parts.Length];
            _graphics = new Graphic[_parts.Length];
            for (var i = 0; i < _parts.Length; i++)
            {
                _graphics[i] = _parts[i].GetComponent<Graphic>();
                _alpha[i] = _graphics[i].color.a;
            }
        }

        private void Respawn(int i, float age)
        {
            var angle = (_centerDegrees + (Next() - 0.5f) * _spreadDegrees) * Mathf.Deg2Rad;
            var speed = Mathf.Lerp(_speedMin, _speedMax, Next());
            _vel[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
            _pos[i] = new Vector2((Next() - 0.5f) * _area.x, (Next() - 0.5f) * _area.y);
            _age[i] = -age; // âm = chưa tới lượt (mưa nhả dần)
        }

        // Số ngẫu nhiên 0..1 đơn giản, không phụ thuộc UnityEngine.Random (test dựng lại được).
        private float Next()
        {
            _seed = _seed * 1103515245 + 12345;
            return ((_seed >> 8) & 0xFFFF) / 65535f;
        }

        private void Update() => Advance(Time.unscaledDeltaTime);

        public void Advance(float dt)
        {
            if (!_active || !(dt > 0f)) return;
            var alive = false;
            for (var i = 0; i < _parts.Length; i++)
            {
                _age[i] += dt;
                if (_age[i] < 0f) { alive = true; continue; }
                if (_age[i] >= _lifetime)
                {
                    if (_loop) Respawn(i, 0f);
                    continue;
                }

                alive = true;
                _vel[i].y -= _gravity * dt;
                _pos[i] += _vel[i] * dt;
            }

            Apply();
            if (!alive && !_loop) Stop();
        }

        private void Apply()
        {
            for (var i = 0; i < _parts.Length; i++)
            {
                var on = _age[i] >= 0f && _age[i] < _lifetime;
                if (_parts[i].gameObject.activeSelf != on) _parts[i].gameObject.SetActive(on);
                if (!on) continue;
                var t = _age[i] / _lifetime;
                _parts[i].anchoredPosition = _pos[i];
                _parts[i].localScale = Vector3.one * Mathf.Lerp(_startScale, _endScale, t);
                var c = _graphics[i].color;
                c.a = _alpha[i] * (1f - t * t);
                _graphics[i].color = c;
            }
        }
    }
}
