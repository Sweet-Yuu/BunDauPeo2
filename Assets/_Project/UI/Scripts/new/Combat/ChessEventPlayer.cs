using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using DG.Tweening;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Phát lần lượt các sự kiện của một nước đi. Thời gian do ChessBattleView đưa vào nên tạm dừng và x2 chỉ cần sửa một chỗ.
    public sealed class ChessEventPlayer : MonoBehaviour
    {
        [SerializeField] private ChessBoardView _board;
        [SerializeField] private DuelView _duel;
        [SerializeField] private UltimateStrip _strip;
        [Header("Hiệu ứng chung")]
        [SerializeField] private FrameClip _dust;
        [SerializeField] private FrameClip _hit;
        [SerializeField] private FrameClip _crit;
        [SerializeField] private FrameClip _smoke;
        [SerializeField] private FrameClip _stun;
        [SerializeField] private FrameClip _promote;

        private readonly Queue<ChessEvent> _queue = new();
        private ChessState _state;
        private Action<string> _notice;
        private Action _onDone;
        private float _wait;
        private float _speed;
        private Func<string, bool> _takeCutscene;
        private ChessEvent _ultimate;

        public bool Playing { get; private set; }

        // takeCutscene: mèo này có được hiện dải Ulti bây giờ không.
        public void Init(Func<string, bool> takeCutscene)
        {
            _takeCutscene = takeCutscene;
            _duel.Hide();
            _strip.Hide();
        }

        // state là trạng thái sau nước đi, chỉ dùng để lấy máu mới của quân vừa phong cấp.
        public void Play(IEnumerable<ChessEvent> events, ChessState state, Action<string> notice, Action onDone)
        {
            _queue.Clear();
            foreach (var e in events) _queue.Enqueue(e);
            _state = state;
            _notice = notice;
            _onDone = onDone;
            _wait = 0f;
            Playing = true;
        }

        // seconds đã nhân tốc độ; speed chỉ để khung ảnh chạy cùng nhịp.
        public void Tick(float seconds, float speed)
        {
            if (!Playing) return;
            _speed = speed;
            _wait -= seconds;
            _duel.Tick(seconds, speed);
            while (Playing && _wait <= 0f)
            {
                _duel.Hide();
                if (_strip.IsOpen)
                {
                    _strip.Hide();
                    _wait += UseSkill(_ultimate, _board.Piece(_ultimate.PieceId));
                    continue;
                }

                if (_queue.Count > 0)
                {
                    _wait += Show(_queue.Dequeue());
                    continue;
                }

                Playing = false;
                _onDone?.Invoke();
            }
        }

        // Trả số giây phải chờ trước sự kiện kế.
        private float Show(ChessEvent e)
        {
            var tuning = UiTuning.Current.Chess;
            var piece = _board.Piece(e.PieceId);
            switch ((ChessEventKind)e.Kind)
            {
                case ChessEventKind.Moved:
                case ChessEventKind.Bounced:
                    // Đánh thường diễn ở cảnh phóng to nên trên bàn quân vẫn ở ô cũ, không có gì để lùi.
                    if (e.Kind == (int)ChessEventKind.Bounced && piece != null && piece.Cell == e.To && piece.Rect.anchoredPosition == _board.Position(e.To)) return 0f;
                    _board.PlayFx(_dust, e.From, _speed);
                    AudioPlayer.Sound.Play(SoundCue.ChessStep);
                    MoveTo(piece, e.From, e.To);
                    return tuning.MoveSeconds;

                case ChessEventKind.Castled:
                    _notice(UiText.Get("chess.castled"));
                    AudioPlayer.Sound.Play(SoundCue.ChessStep);
                    MoveTo(piece, e.From, e.To);
                    var rook = _board.Piece(e.OtherId);
                    if (rook != null) MoveTo(rook, rook.Cell, e.Value);
                    return tuning.NoticeSeconds;

                case ChessEventKind.Struck:
                    var target = _board.Piece(e.OtherId);
                    return e.Skill < 0 && piece != null && target != null ? Duel(e, piece, target) : Strike(e, target);

                case ChessEventKind.Died:
                    if (piece == null) return 0f;
                    _board.PlayFx(_smoke, piece.Cell, _speed);
                    piece.Die(_speed, tuning.DeathSeconds);
                    AudioPlayer.Sound.Play(SoundCue.ChessDown);
                    return tuning.DeathSeconds;

                case ChessEventKind.Healed:
                    if (piece == null) return 0f;
                    piece.SetHp(piece.Hp + e.Value, piece.MaxHp);
                    _board.Float($"+{e.Value}", UiPalette.Current.Battle.Heal, piece.Cell);
                    AudioPlayer.Sound.Play(SoundCue.Heal);
                    return tuning.StrikeSeconds;

                case ChessEventKind.StatusAdded:
                    if (piece == null || e.Value != (int)ChessEffectKind.Stun) return 0f;
                    _board.PlayFx(_stun, piece.Cell, _speed);
                    return tuning.StrikeSeconds;

                case ChessEventKind.SkillUsed:
                    if (e.Skill != ChessRules.UltimateIndex || piece == null || !_takeCutscene(piece.Character.Id)) return UseSkill(e, piece);
                    _ultimate = e;
                    _strip.Show(piece.Character, piece.Enemy, piece.SkillAt(e.Skill).DisplayName);
                    return tuning.UltimateSeconds;

                case ChessEventKind.Promoted:
                    _notice(UiText.Get("chess.promoted"));
                    if (piece == null) return tuning.NoticeSeconds;
                    var after = _state.Pieces.Find(p => p.Id == e.PieceId);
                    if (after != null) piece.SetHp(after.Hp, after.MaxHp);
                    piece.Promote(_speed);
                    _board.PlayFx(_promote, piece.Cell, _speed);
                    AudioPlayer.Sound.Play(SoundCue.ChessPromote);
                    return tuning.NoticeSeconds;

                case ChessEventKind.TurnPassed:
                    _notice(UiText.Get(e.Value == (int)ChessSide.Player ? "chess.passed" : "chess.enemy_passed"));
                    return tuning.NoticeSeconds;

                default:
                    return 0f;
            }
        }

        private void MoveTo(ChessPieceView piece, int from, int to)
        {
            if (piece == null) return;
            piece.Face(from, to);
            piece.Walk(_speed);
            piece.SetCell(to);
            piece.transform.SetAsLastSibling();
            var tween = UiTween.AnchorPos(piece.Rect, _board.Position(to), UiTuning.Current.Chess.MoveSeconds, Ease.InOutSine, manual: true);
            if (tween == null) piece.Idle();
            else tween.OnComplete(piece.Idle);
        }

        // Đòn đánh thường và đòn đánh trả ngay sau nó diễn chung một cảnh phóng to. Bàn cờ bị che nên máu đổi luôn.
        private float Duel(ChessEvent hit, ChessPieceView attacker, ChessPieceView target)
        {
            ChessEvent? counter = null;
            if (_queue.Count > 0 && _queue.Peek() is var next && next.Kind == (int)ChessEventKind.Struck && next.Skill < 0 && next.PieceId == hit.OtherId && next.OtherId == hit.PieceId)
                counter = _queue.Dequeue();
            _duel.Show(attacker, target, hit, counter);
            attacker.Face(attacker.Cell, target.Cell);
            target.SetHp(target.Hp - hit.Value, target.MaxHp);
            if (counter != null) attacker.SetHp(attacker.Hp - counter.Value.Value, attacker.MaxHp);
            return UiTuning.Current.Chess.DuelSeconds;
        }

        // Đòn của chiêu: hiệu ứng chiêu đã bay tới, chỉ còn quân trúng đòn.
        private float Strike(ChessEvent e, ChessPieceView target)
        {
            if (target == null) return 0f;
            var crit = e.Crit;
            target.Hurt(_speed);
            target.SetHp(target.Hp - e.Value, target.MaxHp);
            _board.PlayFx(crit ? _crit : _hit, target.Cell, _speed);
            _board.Float(crit ? $"-{e.Value}!" : $"-{e.Value}", UiPalette.Current.Chess.Damage, target.Cell);
            AudioPlayer.Sound.Play(crit ? SoundCue.ChessCrit : SoundCue.ChessHit);
            return UiTuning.Current.Chess.StrikeSeconds;
        }

        private float UseSkill(ChessEvent e, ChessPieceView caster)
        {
            var skill = caster != null ? caster.SkillAt(e.Skill) : null;
            if (skill == null) return 0f;
            caster.Face(e.From, e.To);
            caster.Cast(_speed);
            AudioPlayer.Sound.PlayClip(skill.Sound);
            foreach (var cell in ChessRules.AreaCells(skill.ToData(), e.From, e.To)) _board.PlayFx(skill.Effect, cell, _speed);
            return UiTuning.Current.Chess.SkillSeconds;
        }
    }
}
