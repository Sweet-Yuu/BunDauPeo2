using System;
using System.Collections.Generic;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Chỉ vẽ: không chứa luật. Mỗi khung so CombatService.Current với trận đang vẽ; khác thì vẽ lại hoặc về "Chưa có trận".
    // Hoạt hình phát từng BattleActionResult theo Time.unscaledDeltaTime (không dùng Time.timeScale, để quán không bị ảnh hưởng).
    // Phần hình (nhích, số bay, thanh máu, chớp, băng đợt) là tween UpdateType.Manual, tua bằng DOTween.ManualUpdate
    // đúng một lần mỗi khung với dt của trận: tạm dừng (dt = 0) thì đứng, x2 thì nhịp ngắn lại nên nhanh gấp đôi.
    public class BattleView : MonoBehaviour
    {
        public const string BattleScene = "Battle", RestaurantScene = "Restaurant";

        private const int SlotCount = 5, TurnCellCount = 10;

        private static Color DamageOnEnemy => UiPalette.Current.Battle.DamageOnEnemy;
        private static Color DamageOnAlly => UiPalette.Current.Battle.DamageOnAlly;
        private static Color HealColor => UiPalette.Current.Battle.Heal;
        private static Color AutoOn => UiPalette.Current.Battle.AutoOn;
        private static Color AutoOff => UiPalette.Current.Common.FrameOff;
        private static Color AllyCell => UiPalette.Current.Common.Accent;
        private static Color EnemyCell => UiPalette.Current.Battle.EnemyCell;

        [SerializeField] private BattleUnitView[] _allies;
        [SerializeField] private BattleUnitView[] _enemies;
        [SerializeField] private Text _floatTemplate;
        [SerializeField] private GameObject _emptyRoot;
        [SerializeField] private Button _emptyBackButton;
        [SerializeField] private BattleActionPanel _panel;
        [SerializeField] private BattleResultView _result;
        // Thanh trên: chữ đợt, thanh lượt 10 ô, Menu / AUTO / tốc độ, banner đợt mới, popup tạm dừng.
        [SerializeField] private GameObject _topBar;
        [SerializeField] private Text _waveText;
        [SerializeField] private Image[] _turnCells;
        [SerializeField] private Button _menuButton;
        [SerializeField] private Button _autoButton;
        [SerializeField] private Button _speedButton;
        [SerializeField] private GameObject _waveBanner;
        [SerializeField] private Text _waveBannerText;
        [SerializeField] private BattlePausePopup _pause;

        private readonly Queue<BattleActionResult> _queue = new();
        private readonly List<Text> _floats = new();

        private CombatService _service;
        private BattleSession _drawn;
        private bool _hasDrawn;
        private bool _ready;
        private readonly List<(Button Button, UnityAction Action)> _listeners = new();
        private BattleActionResult _playing;
        private BattleUnitView _actorView;
        private float _elapsed, _duration;
        private bool _impacted;
        // Đợt đang hiện trên màn: chỉ tăng khi đòn kết liễu phát xong, cùng lúc quái mới hiện.
        private int _shownWave;
        private TweenCallback _hideBanner;
        private Text _speedLabel;
        private Text[] _cellLabels;
        private string[] _cellNames;
        private readonly List<BattleUnit> _order = new();
        private int _shownWaveLabel = -1, _shownWaveCount = -1;
        private bool _shownFast;

        public static float ActionSeconds(bool fast) =>
            fast ? UiTuning.Current.Battle.FastActionSeconds : UiTuning.Current.Battle.ActionSeconds;

        // Task sau (bảng chiêu) đưa kết quả đòn của người chơi vào đây.
        public bool IsBusy => _playing != null || _queue.Count > 0;

        // Người đang ra đòn trong hoạt hình; null khi rảnh.
        public BattleUnit ActingUnit => _playing?.Actor;

        // Popup tạm dừng đang mở: hoạt hình, quái và AUTO đứng yên.
        public bool IsPaused => _pause != null && _pause.IsOpen;

        public IReadOnlyList<BattleUnitView> AllyViews => _allies;

        public IReadOnlyList<BattleUnitView> EnemyViews => _enemies;

        public void Enqueue(BattleActionResult result)
        {
            if (result != null && result.Status == BattleActionStatus.Success) _queue.Enqueue(result);
        }

        private void OnEnable()
        {
            if (!HasAllReferences()) return;

            try
            {
                _service = ServiceLocator.Get<CombatService>();
            }
            catch (InvalidOperationException)
            {
                // Mở Battle không qua Boot: không có dịch vụ thì chỉ hiện "Chưa có trận".
                _service = null;
            }

            _emptyBackButton.onClick.AddListener(Back);
            Listen(_menuButton, OnMenuClicked);
            Listen(_autoButton, OnAutoClicked);
            Listen(_speedButton, OnSpeedClicked);
            _speedLabel = _speedButton.GetComponentInChildren<Text>(true);
            _cellLabels = System.Array.ConvertAll(_turnCells, c => c.GetComponentInChildren<Text>(true));
            _cellNames = new string[_turnCells.Length];
            _hideBanner ??= () => _waveBanner.SetActive(false);
            // Chạm quái hoặc người phe ta đặt mục tiêu (đồng minh cho chiêu hồi máu). Đọc Unit lúc chạm vì hình được dùng lại giữa các đợt.
            foreach (var view in _enemies) Listen(view.Button, () => _panel.ChooseEnemy(view.Unit));
            foreach (var view in _allies) Listen(view.Button, () => _panel.ChooseAlly(view.Unit));
            _hasDrawn = false;
            _ready = true;
        }

        private void OnDisable()
        {
            _ready = false;
            if (_emptyBackButton != null) _emptyBackButton.onClick.RemoveListener(Back);
            foreach (var (button, action) in _listeners)
                if (button != null) button.onClick.RemoveListener(action);
            _listeners.Clear();
        }

        private void Listen(Button button, UnityAction action)
        {
            button.onClick.AddListener(action);
            _listeners.Add((button, action));
        }

        private bool HasAllReferences()
        {
            var ok = _floatTemplate != null && _emptyRoot != null && _emptyBackButton != null
                     && _panel != null && _result != null
                     && _topBar != null && _waveText != null && _menuButton != null && _autoButton != null && _speedButton != null
                     && _waveBanner != null && _waveBannerText != null && _pause != null
                     && _turnCells != null && _turnCells.Length == TurnCellCount && System.Array.TrueForAll(_turnCells, c => c != null)
                     && Complete(_allies) && Complete(_enemies);
            if (!ok) Debug.LogError($"{nameof(BattleView)}: references are not assigned.", this);
            return ok;
        }

        private static bool Complete(BattleUnitView[] views)
        {
            if (views == null || views.Length != SlotCount) return false;
            foreach (var view in views)
                if (view == null) return false;
            return true;
        }

        // Bản đồ là panel của Lobby: về quán với ô Màn chơi mở sẵn (spec UI hub 5.7).
        private void Back()
        {
            HubNav.OpenOnNextLoad(HubTab.Stages, menu: false, stageMap: true, focusStageId: _service?.Current?.Stage?.Id);
            SceneManager.LoadScene(RestaurantScene);
        }

        private void OnMenuClicked()
        {
            var session = _service?.Current;
            if (session != null && session.State != BattleState.Won && session.State != BattleState.Lost) _pause.Open(session, _service.Config.MaxEnergy, unit => _allies[unit.SlotIndex].ShownHp);
        }

        private void OnAutoClicked()
        {
            if (_service != null) _service.AutoEnabled = !_service.AutoEnabled;
        }

        private void OnSpeedClicked()
        {
            if (_service != null) _service.FastEnabled = !_service.FastEnabled;
        }

        private void Update()
        {
            if (!_ready) return;

            var dt = Time.unscaledDeltaTime;
            var session = _service?.Current;
            if (!_hasDrawn || !ReferenceEquals(session, _drawn)) Redraw(session);

            // Tạm dừng: không phát tiếp, không gọi EnemyAct hay AUTO, và mọi bộ đếm thời gian đứng yên.
            var paused = IsPaused;
            if (paused) dt = 0f;
            if (session != null && !paused) Animate(session, dt);
            // Sau Animate để tween vừa tạo trong khung này đi ngay dt, như bộ đếm cũ.
            DOTween.ManualUpdate(dt, dt);
            if (session != null)
            {
                RefreshHud(session);
                RefreshTopBar(session);
            }
        }

        private void RefreshTopBar(BattleSession session)
        {
            // Mọi chuỗi chỉ gán khi đổi: Update chạy mỗi khung, không được tạo chuỗi hay danh sách mới (performance.md).
            if (_shownWaveLabel != _shownWave || _shownWaveCount != session.WaveCount)
            {
                _shownWaveLabel = _shownWave;
                _shownWaveCount = session.WaveCount;
                _waveText.text = CombatViewText.WaveLabel(_shownWave + 1, session.WaveCount);
            }

            session.CopyRemainingOrder(_order);
            var order = _order;
            var pal = UiPalette.Current.Battle;
            for (var i = 0; i < _turnCells.Length; i++)
            {
                var cell = _turnCells[i];
                cell.gameObject.SetActive(i < order.Count);
                if (i >= order.Count) continue;

                var baseColor = order[i].IsAlly ? AllyCell : EnemyCell;
                var tail = baseColor;
                tail.a = pal.TurnCellAlpha;
                cell.color = i == 0 ? Color.Lerp(baseColor, pal.TurnCellMixTarget, pal.TurnCellMix) : tail;
                var name = order[i].DisplayName;
                if (ReferenceEquals(_cellNames[i], name)) continue;
                _cellNames[i] = name;
                _cellLabels[i].text = string.IsNullOrEmpty(name) ? "" : name.Substring(0, 1);
            }

            ((Image)_autoButton.targetGraphic).color = _service.AutoEnabled ? AutoOn : AutoOff;
            if (_shownFast != _service.FastEnabled)
            {
                _shownFast = _service.FastEnabled;
                _speedLabel.text = CombatViewText.SpeedLabel(_shownFast);
            }
        }

        // Màn kết quả chỉ hiện khi đòn cuối đã phát xong.
        private void RefreshHud(BattleSession session)
        {
            // Show chỉ làm việc ở lần đầu của mỗi trận (CompleteBattle đúng một lần).
            var ended = (session.State == BattleState.Won || session.State == BattleState.Lost) && !IsBusy;
            if (ended) _result.Show(_service, session);
        }

        private void Redraw(BattleSession session)
        {
            _drawn = session;
            _hasDrawn = true;
            _queue.Clear();
            _playing = null;
            _actorView = null;
            foreach (var text in _floats) HideFloat(text);
            _emptyRoot.SetActive(session == null);
            _pause.Close();
            DOTween.Kill(_waveBanner);
            _waveBanner.SetActive(false);
            _shownWave = session?.WaveIndex ?? 0;
            _topBar.SetActive(session != null);

            _result.Hide();
            _panel.gameObject.SetActive(session != null);
            foreach (var view in _allies) view.Hide();
            foreach (var view in _enemies) view.Hide();
            if (session == null) return;

            foreach (var ally in session.Allies) _allies[ally.SlotIndex].Bind(ally, BattleLayout.AllyRect(ally.SlotIndex));
            BindEnemies(session);
        }

        private void BindEnemies(BattleSession session)
        {
            foreach (var view in _enemies) view.Hide();
            foreach (var enemy in session.Enemies)
                _enemies[enemy.SlotIndex].Bind(enemy, BattleLayout.EnemyRect(enemy.SlotIndex, enemy.IsBoss));
        }

        private void Animate(BattleSession session, float dt)
        {
            if (_playing == null)
            {
                if (_queue.Count > 0) Begin(_queue.Dequeue());
                // Chỉ khi hàng đợi trống: hết đòn người chơi cũ thì mới tới quái, đúng thứ tự trận.
                else if (session.State == BattleState.EnemyTurn) Enqueue(session.EnemyAct());
                else if (session.State == BattleState.PlayerTurn && _service.AutoEnabled)
                {
                    var choice = AutoPolicy.Choose(session);
                    Enqueue(session.PlayerAct(choice.Kind, choice.Target));
                }
                if (_playing == null && _queue.Count > 0) Begin(_queue.Dequeue());
            }

            if (_playing == null) return;

            _elapsed += dt;
            var t = Mathf.Clamp01(_elapsed / _duration);
            if (!_impacted && t >= 0.5f) Impact(_playing);
            if (_elapsed < _duration) return;

            if (!_impacted) Impact(_playing);
            if (_actorView != null) _actorView.Rest();
            // Đợt mới chỉ hiện sau khi đòn kết liễu phát xong.
            if (_playing.NextWaveStarted)
            {
                BindEnemies(_drawn);
                _shownWave++;
                _waveBannerText.text = CombatViewText.WaveLabel(_shownWave + 1, _drawn.WaveCount);
                _waveBanner.SetActive(true);
                DOTween.Kill(_waveBanner);
                // Băng đợt cũng theo đồng hồ trận: tạm dừng thì vẫn hiện.
                DOVirtual.DelayedCall(UiTuning.Current.Battle.WaveBannerSeconds, _hideBanner)
                    .SetUpdate(UpdateType.Manual, true).SetTarget(_waveBanner).SetLink(_waveBanner);
            }

            _playing = null;
            _actorView = null;
        }

        private void Begin(BattleActionResult result)
        {
            _playing = result;
            _actorView = ViewOf(result.Actor);
            _elapsed = 0f;
            _duration = ActionSeconds(_service != null && _service.FastEnabled);
            _impacted = false;
            if (_actorView != null) _actorView.Strike(StrikeOffset(result), _duration);
        }

        // Hướng nhích về phía mục tiêu đầu tiên; đòn không có mục tiêu (không xảy ra ở trận thường) thì nhích về phía đối diện.
        private Vector2 StrikeOffset(BattleActionResult result)
        {
            if (_actorView == null) return Vector2.zero;
            var target = result.Hits.Count > 0 ? ViewOf(result.Hits[0].Target) : null;
            var direction = target != null
                ? target.Home - _actorView.Home
                : (result.Actor.IsAlly ? Vector2.right : Vector2.left);
            return direction.normalized * UiTuning.Current.Battle.StrikeDistance;
        }

        private void Impact(BattleActionResult result)
        {
            _impacted = true;
            // Đòn kỹ năng/tuyệt chiêu = nặng; boss (phe địch) đánh cả đội = gầm kèm rung màn.
            var heavy = result.Skill != null && result.Skill.Kind != SkillKind.Basic;
            if (heavy && result.Actor != null && !result.Actor.IsAlly && result.Skill.Target == SkillTarget.AllEnemies)
            {
                AudioPlayer.Sound.Play(SoundCue.BossRoar);
                if (_allies.Length > 0 && _allies[0].transform.parent is RectTransform field) Fx.Shake(field, UiTuning.Current.Shake.BossSkill);
            }

            foreach (var hit in result.Hits)
            {
                var view = ViewOf(hit.Target);
                if (view == null) continue;
                AudioPlayer.Sound.Play(hit.IsHeal ? SoundCue.Heal : heavy ? SoundCue.HitHeavy : SoundCue.HitLight);
                Fx.BurstAt(hit.IsHeal ? FxId.Heal : FxId.Hit, (RectTransform)view.transform);

                view.ApplyDelta(hit.IsHeal ? hit.Amount : -hit.Amount);
                var color = hit.IsHeal ? HealColor : hit.Target.IsAlly ? DamageOnAlly : DamageOnEnemy;
                SpawnFloat(view.Home, (hit.IsHeal ? "+" : "-") + hit.Amount, color);
                if (!hit.IsHeal && !hit.Target.IsAlive)
                {
                    AudioPlayer.Sound.Play(SoundCue.UnitDown);
                    Fx.BurstAt(FxId.Down, (RectTransform)view.transform);
                }
            }
        }

        // Tìm hình của một người theo ô; so tham chiếu để hình của đợt cũ không nhận đòn của đợt mới.
        private BattleUnitView ViewOf(BattleUnit unit)
        {
            if (unit == null) return null;
            var views = unit.IsAlly ? _allies : _enemies;
            return unit.SlotIndex >= 0 && unit.SlotIndex < views.Length && ReferenceEquals(views[unit.SlotIndex].Unit, unit)
                ? views[unit.SlotIndex]
                : null;
        }

        private void SpawnFloat(Vector2 anchoredPosition, string text, Color color)
        {
            var entry = _floats.Find(f => !f.gameObject.activeSelf);
            if (entry == null)
            {
                entry = Instantiate(_floatTemplate, _floatTemplate.transform.parent);
                _floats.Add(entry);
            }

            var b = UiTuning.Current.Battle;
            var life = ActionSeconds(_service != null && _service.FastEnabled) * b.FloatLifeFactor;
            HideFloat(entry);
            if (life <= 0f) return; // UiTween.Alpha trả null khi ≤ 0: không có OnComplete để tắt, số sẽ bật mãi.
            entry.text = text;
            entry.color = color;
            entry.rectTransform.anchoredPosition = anchoredPosition;
            entry.gameObject.SetActive(true);
            UiTween.AnchorPos(entry.rectTransform, anchoredPosition + Vector2.up * b.FloatRise, life, Ease.Linear, manual: true);
            UiTween.Alpha(entry, 0f, life, b.FloatFadeEase, manual: true)?.OnComplete(() => entry.gameObject.SetActive(false));
        }

        private static void HideFloat(Text text)
        {
            DOTween.Kill(text);
            DOTween.Kill(text.rectTransform);
            text.gameObject.SetActive(false);
        }
    }
}
