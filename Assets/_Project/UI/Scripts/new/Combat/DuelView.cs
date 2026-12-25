using BunDauPeo.Core;
using BunDauPeo.Rules;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Phóng to hai quân khi đánh thường (spec Trận cờ 6, khung D; nhịp ở spec game feel 3.1). Mèo của người chơi luôn bên trái. Không có chạm bỏ qua (user).
    // Thời gian do ChessEventPlayer đưa vào nên tạm dừng và x2 ăn theo.
    public sealed class DuelView : MonoBehaviour
    {
        // Ô trên bàn 150, ở đây 390: bắt đầu nhỏ bằng bàn rồi lớn dần thành cảnh gần.
        private const float BoardScale = 150f / 390f;
        private const float KingFlashSeconds = 0.20f;
        // Máy quay đẩy về phía Vua bị hạ, tính từ giữa màn.
        private static readonly Vector2 PushPoint = new(490f, -20f);
        // Mỗi đòn có 4 mốc: vung, trúng, tiếng ngã, khói chạm đất.
        private const int CuesPerBlow = 4;
        private const float DownSoundLead = 0.06f;

        [SerializeField] private GameObject _root;
        [SerializeField] private RectTransform _zoom;
        [SerializeField] private DuelSideView _player;
        [SerializeField] private DuelSideView _enemy;
        [SerializeField] private FrameClip _hit;
        [SerializeField] private FrameClip _crit;
        [SerializeField] private FrameClip _smoke;
        [SerializeField, Tooltip("Thêm vào đòn hạ Vua")] private FrameClip _kingBlast;
        [SerializeField, Tooltip("Lớp trắng phủ cả màn, chớp một lần khi hạ Vua và khi Ulti nổ")] private Image _flash;

        private readonly ChessEvent[] _blows = new ChessEvent[2];
        private readonly HitTier[] _tiers = new HitTier[2];
        private DuelTimeline _timeline;
        private DuelSideView _attacker;
        private DuelSideView _target;
        private Vector2 _from;
        private float _time;
        private int _cue;
        private bool _shake;

        public bool IsOpen => _root.activeSelf;

        public DuelTimeline Timeline => _timeline;

        // Gọi trước khi máu trên bàn đổi: máu lúc đầu lấy từ hai quân đang vẽ. dies: đòn cuối của cảnh hạ con trúng. Trả số giây của cảnh.
        public float Show(ChessPieceView attacker, ChessPieceView target, ChessEvent hit, ChessEvent? counter, bool dies, bool shake)
        {
            _blows[0] = hit;
            _blows[1] = counter ?? default;
            _tiers[0] = HitFeel.Tier(hit.Crit, dies && counter == null, target.King);
            _tiers[1] = HitFeel.Tier(_blows[1].Crit, dies, attacker.King);
            _timeline = counter == null
                ? new DuelTimeline(UiTuning.Current.ChessFeel, attacker.Character.AttackPace, _tiers[0])
                : new DuelTimeline(UiTuning.Current.ChessFeel, attacker.Character.AttackPace, _tiers[0], target.Character.AttackPace, _tiers[1]);
            _shake = shake;
            _time = 0f;
            _cue = 0;
            _attacker = attacker.Enemy ? _enemy : _player;
            _target = attacker.Enemy ? _player : _enemy;
            _root.SetActive(true);
            _attacker.Show(attacker);
            _target.Show(target);
            _attacker.ToFront();
            _zoom.position = (attacker.Rect.position + target.Rect.position) * 0.5f;
            _from = _zoom.anchoredPosition;
            Pose();
            return _timeline.End;
        }

        public void Hide() => _root.SetActive(false);

        public void Tick(float seconds, float speed)
        {
            if (!IsOpen) return;
            _time += seconds;
            var cues = _timeline.HasCounter ? CuesPerBlow * 2 : CuesPerBlow;
            while (_cue < cues && _time >= CueAt(_cue / CuesPerBlow, _cue % CuesPerBlow))
            {
                Cue(_cue / CuesPerBlow, _cue % CuesPerBlow, speed);
                _cue++;
            }

            Pose();
        }

        private float CueAt(int blow, int cue) => cue switch
        {
            0 => _timeline.SwingAt(blow),
            1 => _timeline.ContactAt(blow),
            2 => _timeline.Kills(blow) ? _timeline.LandAt(blow) - DownSoundLead : _timeline.ContactAt(blow),
            _ => _timeline.Kills(blow) ? _timeline.LandAt(blow) : _timeline.ContactAt(blow),
        };

        private void Cue(int blow, int cue, float speed)
        {
            var from = blow == 0 ? _attacker : _target;
            var to = blow == 0 ? _target : _attacker;
            var heavy = _tiers[blow] != HitTier.Normal;
            var king = _tiers[blow] == HitTier.King;
            switch (cue)
            {
                case 0:
                    from.ToFront();
                    AudioPlayer.Sound.Play(SoundCue.ChessSwing);
                    break;
                case 1:
                    to.Hit(_blows[blow], UiTuning.Current.ChessFeel.Style(_tiers[blow]), heavy, heavy ? _crit : _hit, speed);
                    AudioPlayer.Sound.Play(heavy ? SoundCue.ChessCrit : SoundCue.ChessHit);
                    if (!king) break;
                    to.Blast(_kingBlast, speed);
                    if (_shake) Flash(UiTuning.Current.ChessFeel.KingFlash, KingFlashSeconds);
                    break;
                case 2:
                    if (_timeline.Kills(blow)) AudioPlayer.Sound.Play(SoundCue.ChessDown);
                    break;
                default:
                    if (_timeline.Kills(blow)) to.Smoke(_smoke, speed);
                    break;
            }
        }

        private void Pose()
        {
            _attacker.Apply(_timeline.Attacker(_time));
            _target.Apply(_timeline.Target(_time));
            _target.SetTrail(_timeline.Trail(0, _time));
            if (_timeline.HasCounter) _attacker.SetTrail(_timeline.Trail(1, _time));

            var zoom = HitFeel.Eased(0f, 1f, HitFeel.Part(_time, 0f, UiTuning.Current.ChessFeel.ZoomSeconds), Ease.OutCubic);
            var push = _shake ? _timeline.Push(_time) : 1f;
            var shake = _shake ? _timeline.ShakeX(_time) : 0f;
            var victim = _timeline.HasCounter ? _attacker : _target;
            var point = victim == _enemy ? PushPoint : new Vector2(-PushPoint.x, PushPoint.y);
            _zoom.anchoredPosition = _from * ((1f - zoom) * push) + point * (1f - push) + new Vector2(shake, 0f);
            _zoom.localScale = Vector3.one * ((BoardScale + (1f - BoardScale) * zoom) * push);
        }

        public void Flash(float peak, float seconds)
        {
            DOTween.Kill(_flash);
            _flash.gameObject.SetActive(true);
            UiTween.Value(_flash, seconds, Ease.Linear, k =>
            {
                var color = _flash.color;
                color.a = peak * (1f - k);
                _flash.color = color;
                if (k >= 1f) _flash.gameObject.SetActive(false);
            }, manual: true);
        }

        public void ClearFlash()
        {
            DOTween.Kill(_flash);
            _flash.gameObject.SetActive(false);
        }
    }
}
