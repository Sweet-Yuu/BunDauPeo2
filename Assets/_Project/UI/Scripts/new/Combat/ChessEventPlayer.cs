using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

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

        [Header("Lớp phủ của chiêu và Ulti")]
        [SerializeField, Tooltip("Bàn tối lại khi ra Ulti; nằm trên ô, dưới quân")] private Image _tint;
        [SerializeField, Tooltip("Tên chiêu trên đầu mèo")] private CanvasGroup _skillName;
        [SerializeField] private Text _skillNameText;
        [SerializeField, Tooltip("Tổng sát thương khi một chiêu trúng từ 2 quân")] private HitNumber _total;

        // Spec game feel 3.2, 3.3. Giây ở Pace 1.
        private const float DimLead = 0.30f, DimSeconds = 0.20f, BrightDelay = 0.25f, BrightSeconds = 0.25f;
        private const float UltiFlashSeconds = 0.22f;
        private const float TotalDelay = 0.05f, TotalFade = 0.20f;
        private const int TotalSize = 54;
        private const float NameLinger = 0.40f, NamePop = 0.14f, NameFade = 0.12f, NameRise = 105f, NameHalfWidth = 150f;
        private const float NameTop = 4f; // hàng trên cùng: bong bóng không đè thanh lượt
        // Chiêu trên bàn nhẹ hơn cảnh phóng to: bật lùi 45%, rung nửa mức; hiệu ứng nhỏ lại cho vừa ô.
        private const float BoardKnock = 0.45f, BoardShake = 0.5f, BoardFx = 0.8f, BoardCritFx = 0.95f;
        private const float DustScale = 1.12f;

        private readonly Queue<ChessEvent> _queue = new();
        private readonly List<(ChessPieceView Piece, float At)> _landings = new();
        // Giây trận từ lúc mở; _now là mốc đúng của sự kiện đang bắt đầu, không lệch theo độ dài khung hình.
        private float _clock;
        private float _now;
        private float _dimAt;
        private float _brightAt;
        private HitStyle _shaking;
        private float _shakeAt;
        private float _shakePart;
        private bool _over;
        // Chiêu đang diễn và số đòn đã trúng.
        private ChessEvent _skill;
        private int _hits;
        private int _damage;
        private ChessState _state;
        private Action<string> _notice;
        private Action _onDone;
        private float _wait;
        private float _speed;
        private Func<string, bool> _takeCutscene;
        private Func<bool> _shake;
        // Quân ngã trong cảnh phóng to, đóng cảnh thì bỏ khỏi bàn.
        private ChessPieceView _fallen;

        public bool Playing { get; private set; }

        // takeCutscene: mèo này có được hiện dải Ulti bây giờ không. shake: người chơi có bật rung và chớp không (không đưa vào là bật).
        public void Init(Func<string, bool> takeCutscene, Func<bool> shake = null)
        {
            _takeCutscene = takeCutscene;
            _shake = shake ?? (() => true);
            _duel.Hide();
            Clear();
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
            _over = false;
            Playing = true;
            Clear();
        }

        // Dọn mọi lớp phủ: bàn sáng, đúng chỗ, không sót chớp, dải, tên chiêu hay "Tổng".
        private void Clear()
        {
            _strip.Hide();
            _duel.ClearFlash();
            _tint.gameObject.SetActive(false);
            _shaking = null;
            _board.Shake(0f);
            DOTween.Kill(_skillName);
            _skillName.gameObject.SetActive(false);
            DOTween.Kill(_total.transform);
            _total.gameObject.SetActive(false);
        }

        // seconds đã nhân tốc độ; speed chỉ để khung ảnh chạy cùng nhịp.
        public void Tick(float seconds, float speed)
        {
            _speed = speed;
            _clock += seconds;
            Land();
            // Hết hoạt cảnh thì bàn vẫn sáng lại nốt và quân vẫn đáp nốt.
            if (Playing) Advance(seconds, speed);
            DrawTint();
            DrawShake();
        }

        private void Advance(float seconds, float speed)
        {
            _wait -= seconds;
            _duel.Tick(seconds, speed);
            while (Playing && _wait <= 0f)
            {
                _now = _clock + _wait;
                CloseDuel();
                if (_strip.IsOpen)
                {
                    _strip.Hide();
                    if (_shake()) _duel.Flash(UiTuning.Current.ChessFeel.UltiFlash, UltiFlashSeconds);
                    var cast = UseSkill(_skill, _board.Piece(_skill.PieceId));
                    HoldTint(cast);
                    _wait += cast;
                    continue;
                }

                if (_queue.Count > 0)
                {
                    var e = _queue.Dequeue();
                    var wait = Show(e);
                    HoldTint(e.Kind == (int)ChessEventKind.SkillUsed ? wait : 0f);
                    _wait += wait;
                    continue;
                }

                Playing = false;
                if (_over) Clear();
                _onDone?.Invoke();
            }
        }

        // Bàn tối tới hết việc cuối của Ulti rồi mới sáng lại. busy: việc cuối còn kéo dài bao lâu.
        private void HoldTint(float busy) => _brightAt = _queue.Count > 0 ? float.PositiveInfinity : _now + busy + BrightDelay;

        private void DrawTint()
        {
            if (!_tint.gameObject.activeSelf) return;
            var color = UiPalette.Current.Chess.UltiDim;
            color.a *= HitFeel.Part(_clock, _dimAt, DimSeconds) * (1f - HitFeel.Part(_clock, _brightAt, BrightSeconds));
            _tint.color = color;
            if (_clock >= _brightAt + BrightSeconds) _tint.gameObject.SetActive(false);
        }

        private void DrawShake()
        {
            if (_shaking == null) return;
            var elapsed = _clock - _shakeAt;
            _board.Shake(HitFeel.ShakeX(elapsed, _shaking) * _shakePart);
            if (elapsed >= _shaking.ShakeSeconds) _shaking = null;
        }

        // Quân đi tới nơi: nhún, bụi, một tiếng bước. Chồng lên nhịp sau nên không bắt chờ.
        private void Land()
        {
            var landed = false;
            for (var i = _landings.Count - 1; i >= 0; i--)
            {
                var (piece, at) = _landings[i];
                if (_clock < at) continue;
                _landings.RemoveAt(i);
                if (piece == null) continue;
                piece.Land();
                _board.PlayFx(_dust, piece.Cell, _speed, DustScale, HitFeel.SecondFrame(_dust));
                landed = true;
            }

            if (landed) AudioPlayer.Sound.Play(SoundCue.ChessStep);
        }

        private void CloseDuel()
        {
            _duel.Hide();
            if (_fallen != null) _fallen.Remove();
            _fallen = null;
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
                    MoveTo(piece, e.From, e.To);
                    return tuning.MoveSeconds;

                case ChessEventKind.Castled:
                    _notice(UiText.Get("chess.castled"));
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
                    // Chiêu còn đòn sau thì không chờ con đang ngã.
                    return Queued(ChessEventKind.Struck) ? 0f : tuning.DeathSeconds;

                case ChessEventKind.Healed:
                    if (piece == null) return 0f;
                    piece.SetHp(piece.Hp + e.Value, piece.MaxHp);
                    _board.Float($"+{e.Value}", UiPalette.Current.Battle.Heal, piece.Cell, heavy: false);
                    AudioPlayer.Sound.Play(SoundCue.Heal);
                    return AfterHit(e);

                case ChessEventKind.StatusAdded:
                    if (piece == null || e.Value != (int)ChessEffectKind.Stun) return 0f;
                    _board.PlayFx(_stun, piece.Cell, _speed);
                    return tuning.StrikeSeconds;

                case ChessEventKind.SkillUsed:
                    _skill = e;
                    _hits = _damage = 0;
                    if (e.Skill != ChessRules.UltimateIndex || piece == null) return UseSkill(e, piece);
                    var skill = piece.SkillAt(e.Skill);
                    var scene = piece.Cutscene;
                    var cutscene = scene != null && _takeCutscene(piece.Character.Id) ? scene.Seconds : 0f;
                    _dimAt = _now + Mathf.Max(0f, cutscene - DimLead);
                    _tint.gameObject.SetActive(true);
                    if (cutscene <= 0f) return UseSkill(e, piece);
                    _strip.Show(scene, piece.Character, piece.Enemy, skill.DisplayName, _shake());
                    return cutscene;

                case ChessEventKind.Promoted:
                    _notice(UiText.Get("chess.promoted"));
                    if (piece == null) return tuning.NoticeSeconds;
                    var after = _state.Pieces.Find(p => p.Id == e.PieceId);
                    if (after != null) piece.SetHp(after.Hp, after.MaxHp);
                    piece.Promote(_speed);
                    _board.PlayFx(_promote, piece.Cell, _speed);
                    AudioPlayer.Sound.Play(SoundCue.ChessPromote);
                    return tuning.NoticeSeconds;

                case ChessEventKind.Finished:
                    _over = true;
                    return 0f;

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
            var seconds = UiTuning.Current.Chess.MoveSeconds;
            DOTween.Kill(piece.Rect);
            UiTween.AnchorPos(piece.Rect, _board.Position(to), seconds, Ease.InOutQuad, manual: true);
            piece.Hop(seconds);
            _landings.Add((piece, _now + seconds));
        }

        // Đòn đánh thường, đòn đánh trả và con bị hạ ngay sau đó diễn chung một cảnh phóng to. Bàn cờ bị che nên máu đổi luôn.
        private float Duel(ChessEvent hit, ChessPieceView attacker, ChessPieceView target)
        {
            ChessEvent? counter = null;
            if (_queue.Count > 0 && _queue.Peek() is var next && next.Kind == (int)ChessEventKind.Struck && next.Skill < 0 && next.PieceId == hit.OtherId && next.OtherId == hit.PieceId)
                counter = _queue.Dequeue();
            if (_queue.Count > 0 && _queue.Peek() is var died && died.Kind == (int)ChessEventKind.Died && (died.PieceId == hit.PieceId || died.PieceId == hit.OtherId))
                _fallen = _board.Piece(_queue.Dequeue().PieceId);
            var seconds = _duel.Show(attacker, target, hit, counter, _fallen != null, _shake());
            attacker.Face(attacker.Cell, target.Cell);
            target.SetHp(target.Hp - hit.Value, target.MaxHp);
            if (counter != null) attacker.SetHp(attacker.Hp - counter.Value.Value, attacker.MaxHp);
            return seconds;
        }

        // Đòn của chiêu: hiệu ứng chiêu đã bay tới, chỉ còn quân trúng đòn.
        private float Strike(ChessEvent e, ChessPieceView target)
        {
            if (target == null) return 0f;
            var feel = UiTuning.Current.ChessFeel;
            var palette = UiPalette.Current.Chess;
            var crit = e.Crit;
            var ultimate = _skill.Skill == ChessRules.UltimateIndex;
            var style = ultimate || crit ? feel.Crit : feel.Normal;
            var fx = crit ? _crit : _hit;
            _hits++;
            _damage += e.Value;
            target.Hurt(_speed, style.KnockPx * BoardKnock, ChessPieceView.Direction(e.From, target.Cell));
            target.DropHp(target.Hp - e.Value);
            _board.PlayFx(fx, target.Cell, _speed, feel.Normal.FxScale * (crit ? BoardCritFx : BoardFx), HitFeel.SecondFrame(fx));
            _board.Float(crit ? $"-{e.Value}!" : $"-{e.Value}", crit ? palette.HeavyNumber : palette.Damage, target.Cell, heavy: crit);
            AudioPlayer.Sound.Play(crit ? SoundCue.ChessCrit : SoundCue.ChessHit);
            if (_shake() && (_hits == 1 || crit)) (_shaking, _shakeAt, _shakePart) = (style, _now, ultimate ? 1f : BoardShake);
            if (_hits > 1 && !Queued(ChessEventKind.Struck)) ShowTotal();
            return AfterHit(e);
        }

        private bool Queued(ChessEventKind kind)
        {
            foreach (var e in _queue)
                if (e.Kind == (int)kind && e.Skill >= 0) return true;
            return false;
        }

        // Còn đòn cùng loại thì nối nhanh; vừa hạ gục thì khựng rồi ngã.
        private float AfterHit(ChessEvent e)
        {
            var feel = UiTuning.Current.ChessFeel;
            if (e.Skill >= 0 && Queued((ChessEventKind)e.Kind)) return feel.MultiHitGap;
            return _queue.Count > 0 && _queue.Peek().Kind == (int)ChessEventKind.Died ? feel.Kill.Stop : UiTuning.Current.Chess.StrikeSeconds;
        }

        private void ShowTotal()
        {
            var seconds = TotalDelay + UiTuning.Current.ChessFeel.TotalSeconds;
            _total.Show(UiText.Format("chess.total", _damage), UiPalette.Current.Chess.LightNumber, TotalSize, whiteFirst: false, TotalDelay);
            var text = _total.GetComponent<Text>();
            DOTween.Kill(_total.transform);
            UiTween.Value(_total.transform, seconds, Ease.Linear, k =>
            {
                var color = text.color;
                color.a = 1f - HitFeel.Part(k * seconds, seconds - TotalFade, TotalFade);
                text.color = color;
                if (k >= 1f) text.gameObject.SetActive(false);
            }, manual: true);
        }

        // Hiện tới hết thi triển + một nhịp; không tràn ra ngoài hai mép bàn, không đè thanh lượt phía trên.
        private void ShowSkillName(string name, int cell, float cast)
        {
            var seconds = cast + NameLinger;
            var at = _board.Position(cell);
            var edge = _board.CellSize * ChessBoard.Size - NameHalfWidth;
            var rect = (RectTransform)_skillName.transform;
            rect.anchoredPosition = new Vector2(Mathf.Clamp(at.x, NameHalfWidth, edge), Mathf.Min(at.y + NameRise, NameTop));
            _skillNameText.text = name;
            _skillName.gameObject.SetActive(true);
            DOTween.Kill(_skillName);
            UiTween.Value(_skillName, seconds, Ease.Linear, k =>
            {
                var t = k * seconds;
                rect.localScale = Vector3.one * HitFeel.Eased(0f, 1f, HitFeel.Part(t, 0f, NamePop), Ease.OutBack);
                _skillName.alpha = 1f - HitFeel.Part(t, seconds - NameFade, NameFade);
                if (k >= 1f) _skillName.gameObject.SetActive(false);
            }, manual: true);
        }

        private float UseSkill(ChessEvent e, ChessPieceView caster)
        {
            var skill = caster != null ? caster.SkillAt(e.Skill) : null;
            if (skill == null) return 0f;
            caster.Face(e.From, e.To);
            var cast = skill.CastSeconds;
            caster.Cast(cast, _speed, ChessPieceView.Direction(e.From, e.To));
            ShowSkillName(skill.DisplayName, caster.Cell, cast);
            AudioPlayer.Sound.PlayClip(skill.Sound);
            // Hiệu ứng trải đều theo thi triển: khung cuối rơi vào lúc trúng.
            var clip = skill.Effect;
            var speed = clip != null && cast > 0f ? _speed * clip.Frames.Count / clip.FramesPerSecond / cast : _speed;
            foreach (var cell in ChessRules.AreaCells(skill.ToData(), e.From, e.To)) _board.PlayFx(clip, cell, speed);
            return cast;
        }
    }
}
