using BunDauPeo.Core;
using BunDauPeo.Rules;
using DG.Tweening;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Phóng to hai quân khi đánh thường (spec Trận cờ 6, khung D). Mèo của người chơi luôn bên trái. Không có chạm bỏ qua (user).
    // Thời gian do ChessEventPlayer đưa vào nên tạm dừng và x2 ăn theo.
    public sealed class DuelView : MonoBehaviour
    {
        // Ô trên bàn 150, ở đây 390: bắt đầu nhỏ bằng bàn rồi lớn dần thành cảnh gần.
        private const float BoardScale = 150f / 390f;

        [SerializeField] private GameObject _root;
        [SerializeField] private RectTransform _zoom;
        [SerializeField] private DuelSideView _player;
        [SerializeField] private DuelSideView _enemy;
        [SerializeField] private FrameClip _hit;
        [SerializeField] private FrameClip _crit;

        private ChessEvent? _first;
        private ChessEvent? _counter;
        private DuelSideView _attacker;
        private DuelSideView _target;
        private float _time;

        public bool IsOpen => _root.activeSelf;

        // Gọi trước khi máu trên bàn đổi: máu lúc đầu lấy từ hai quân đang vẽ.
        public void Show(ChessPieceView attacker, ChessPieceView target, ChessEvent hit, ChessEvent? counter)
        {
            var tuning = UiTuning.Current.Chess;
            _first = hit;
            _counter = counter;
            _time = 0f;
            _attacker = attacker.Enemy ? _enemy : _player;
            _target = attacker.Enemy ? _player : _enemy;
            _root.SetActive(true);
            _attacker.Show(attacker);
            _target.Show(target);

            DOTween.Kill(_zoom);
            var middle = (attacker.Rect.position + target.Rect.position) * 0.5f;
            _zoom.position = middle;
            _zoom.localScale = Vector3.one * BoardScale;
            UiTween.AnchorPos(_zoom, Vector2.zero, tuning.DuelZoomSeconds, Ease.OutCubic, manual: true);
            UiTween.Scale(_zoom, 1f, tuning.DuelZoomSeconds, Ease.OutCubic, manual: true);
        }

        public void Hide()
        {
            _first = _counter = null;
            _root.SetActive(false);
        }

        public void Tick(float seconds, float speed)
        {
            if (!IsOpen) return;
            var tuning = UiTuning.Current.Chess;
            _time += seconds;
            if (_first != null && _time >= tuning.DuelHitSeconds)
            {
                Land(_attacker, _target, _first.Value, speed);
                _first = null;
            }

            if (_counter == null || _time < tuning.DuelCounterSeconds) return;
            Land(_target, _attacker, _counter.Value, speed);
            _counter = null;
        }

        private void Land(DuelSideView from, DuelSideView to, ChessEvent hit, float speed)
        {
            from.Attack(speed);
            to.Hurt(hit, hit.Crit ? _crit : _hit, speed);
            AudioPlayer.Sound.Play(SoundCue.ChessSwing);
            AudioPlayer.Sound.Play(hit.Crit ? SoundCue.ChessCrit : SoundCue.ChessHit);
        }
    }
}
