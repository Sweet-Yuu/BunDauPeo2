using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Lớp hiệu ứng phủ cả màn (một Canvas con, vẽ trên mọi hộp, không nhận chạm). Mỗi scene có FxLayer riêng (Quán, Trận); id → prefab ở FxBank.
    // Hồ chứa: mỗi id tái dùng prefab đã dựng, không Instantiate mỗi lần. Trần: MaxActive vụ cùng lúc, vụ thừa bị bỏ (spec mục 7).
    public class FxLayer : MonoBehaviour
    {
        public const int MaxActive = 6;

        public static FxLayer Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        [SerializeField] private FxBank _bank;
        [SerializeField] private RectTransform _root;

        private readonly Dictionary<FxId, List<UiFxBurst>> _pool = new();
        private readonly Dictionary<RectTransform, Vector2> _shaking = new();

        public bool HasAllReferences => _bank != null && _root != null;

        public int ActiveCount
        {
            get
            {
                var n = 0;
                foreach (var list in _pool.Values) foreach (var b in list) if (b != null && b.IsPlaying) n++;
                return n;
            }
        }

        private void OnEnable()
        {
            if (!HasAllReferences)
            {
                Debug.LogError($"{nameof(FxLayer)}: a serialized reference is not assigned.", this);
                return;
            }
            Current = this;
        }

        private void OnDisable()
        {
            if (Current == this) Current = null;
            DOTween.Kill(this);
            foreach (var pair in _shaking) if (pair.Key != null) pair.Key.anchoredPosition = pair.Value;
            _shaking.Clear();
        }

        // Phát tại điểm màn hình (px, Canvas overlay: position của RectTransform cũng là px màn). false khi bị bỏ (đủ trần, không có prefab).
        public bool PlayAtScreen(FxId id, Vector2 screenPoint)
        {
            if (!HasAllReferences || ActiveCount >= MaxActive) return false;
            var slot = _bank.Find(id);
            if (slot == null || slot.Prefab == null) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screenPoint, null, out var local)) return false;
            var burst = Rent(id, slot.Prefab);
            burst.Play(local);
            return true;
        }

        private UiFxBurst Rent(FxId id, UiFxBurst prefab)
        {
            if (!_pool.TryGetValue(id, out var list)) _pool[id] = list = new List<UiFxBurst>();
            foreach (var b in list) if (b != null && !b.IsPlaying) return b;
            var made = Instantiate(prefab, _root);
            made.gameObject.SetActive(false);
            list.Add(made);
            return made;
        }

        // Dừng mọi vụ của một id (mưa tạnh).
        public void StopAll(FxId id)
        {
            if (_pool.TryGetValue(id, out var list)) foreach (var b in list) if (b != null) b.Stop();
        }

        // Rung ngang một RectTransform (ui_deny, boss ra chiêu, thua trận); đang rung thì bỏ lượt mới (vị trí gốc không trôi).
        // DOTween.Punch (lõi) = DOPunchAnchorPos của module; đồng hồ thật, không dừng khi tạm dừng trận (spec 5.3).
        public void Shake(RectTransform target, ShakePreset preset)
        {
            if (target == null || preset == null || _shaking.ContainsKey(target) || !isActiveAndEnabled) return;
            if (preset.Seconds <= 0f || preset.Amplitude == 0f) return;
            var origin = target.anchoredPosition;
            _shaking[target] = origin;
            // Target là FxLayer, không phải nút: PopupTween.Press kill tween theo nút sẽ không cắt ngang rung.
            DOTween.Punch(() => target.anchoredPosition, v => target.anchoredPosition = v,
                    new Vector3(preset.Amplitude, 0f, 0f), preset.Seconds, UiTuning.Current.Shake.Vibrato, 1f)
                .SetTarget(this).SetLink(target.gameObject).SetUpdate(true)
                .OnKill(() =>
                {
                    if (target != null) target.anchoredPosition = origin;
                    _shaking.Remove(target);
                });
        }
    }

    // Cổng gọi gọn cho view: không có FxLayer (Tiêu đề, test) thì im lặng.
    public static class Fx
    {
        public static void BurstAt(FxId id, RectTransform where)
        {
            if (where != null && FxLayer.Current != null) FxLayer.Current.PlayAtScreen(id, RectTransformUtility.WorldToScreenPoint(null, where.position));
        }

        public static void BurstWorld(FxId id, Vector3 world)
        {
            var cam = Camera.main;
            if (cam != null && FxLayer.Current != null) FxLayer.Current.PlayAtScreen(id, cam.WorldToScreenPoint(world));
        }

        public static void BurstScreenCenter(FxId id)
        {
            if (FxLayer.Current != null) FxLayer.Current.PlayAtScreen(id, new Vector2(Screen.width / 2f, Screen.height / 2f));
        }

        // preset null = UiTuning Shake.Default.
        public static void Shake(RectTransform target, ShakePreset preset = null)
        {
            if (FxLayer.Current != null) FxLayer.Current.Shake(target, preset ?? UiTuning.Current.Shake.Default);
        }
    }
}
