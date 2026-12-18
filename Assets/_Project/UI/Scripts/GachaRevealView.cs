using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Gacha;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Chỉ hiển thị: thứ tự và luật bỏ qua nằm trong GachaRevealSequence.
    public class GachaRevealView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private Animator _commonAnimator;
        [SerializeField] private Animator _legendaryAnimator;
        [SerializeField] private GameObject _revealPanel;
        [SerializeField] private Image _flash;
        [SerializeField] private Image _portrait;
        [SerializeField] private Text _nameText;
        [SerializeField] private Text _starsText;
        // Điểm hiệu ứng theo độ hiếm trong trang Gacha (D-023 mục 8.3); null thì không có hiệu ứng.
        [SerializeField] private FxSpot _revealTopFx;
        [SerializeField] private FxSpot _revealMidFx;
        [SerializeField] private FxSpot _revealLowFx;

        private IReadOnlyList<GachaPullEntry> _entries;
        private Func<string, int> _starsOf;
        private GachaRevealSequence _sequence;
        private float _tapReadyAt;

        public event Action Finished;

        public bool CanSkipAll => _sequence != null && _sequence.CanSkipAll;

        private void Awake()
        {
            // Cutscene dùng unscaled time để không bị đứng khi Time.timeScale = 0.
            _commonAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
            _legendaryAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
        }

        public void Play(IReadOnlyList<GachaPullEntry> entries, bool isTen, Func<string, int> starsOf = null)
        {
            _starsOf = starsOf;
            AudioPlayer.Sound.Play(SoundCue.GachaPull);
            _entries = entries;
            _sequence = new GachaRevealSequence(entries, isTen);
            _root.SetActive(true);
            Enter();
        }

        public void SkipToSsrOrTotal()
        {
            if (_sequence == null) return;
            if (_sequence.SkipToSsrOrTotal()) Enter();
        }

        private void Update()
        {
            if (_sequence == null) return;

            var kind = _sequence.Current.Kind;
            if (kind is RevealStepKind.CommonCutscene or RevealStepKind.LegendaryCutscene)
            {
                var animator = kind == RevealStepKind.CommonCutscene ? _commonAnimator : _legendaryAnimator;
                if (animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f && !animator.IsInTransition(0))
                {
                    if (_sequence.ClipFinished()) Enter();
                    return;
                }
            }

            if (Time.unscaledTime >= _tapReadyAt && WasTapped() && _sequence.Tap()) Enter();
        }

        private static bool WasTapped() =>
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame);

        private void Enter()
        {
            var step = _sequence.Current;
            // Chờ trước khi chạm có tác dụng (UiTuning Gacha), để không lướt qua nhân vật khi bấm nhanh.
            _tapReadyAt = Time.unscaledTime + UiTuning.Current.Gacha.TapDelaySeconds;
            // Lóe sáng dở dang không được kéo sang cutscene hay lượt quay sau.
            if (step.Kind != RevealStepKind.Reveal) ClearFlash();
            _commonAnimator.gameObject.SetActive(step.Kind == RevealStepKind.CommonCutscene);
            _legendaryAnimator.gameObject.SetActive(step.Kind == RevealStepKind.LegendaryCutscene);
            _revealPanel.SetActive(step.Kind == RevealStepKind.Reveal);

            if (step.Kind == RevealStepKind.CommonCutscene) _commonAnimator.Play("Summon", 0, 0f);
            else if (step.Kind == RevealStepKind.LegendaryCutscene) _legendaryAnimator.Play("Summon", 0, 0f);
            else if (step.Kind == RevealStepKind.Reveal) ShowReveal(_entries[step.EntryIndex]);
            else if (step.Kind == RevealStepKind.Total)
            {
                _root.SetActive(false);
                _sequence = null;
                Finished.SafeInvoke();
            }
        }

        private void ShowReveal(GachaPullEntry entry)
        {
            var character = entry.Character;
            AudioPlayer.Sound.Play(character.Rarity == Characters.Rarity.SSR ? SoundCue.GachaRevealTop : character.Rarity == Characters.Rarity.SR ? SoundCue.GachaRevealMid : SoundCue.GachaRevealLow);
            var fx = character.Rarity == Characters.Rarity.SSR ? _revealTopFx : character.Rarity == Characters.Rarity.SR ? _revealMidFx : _revealLowFx;
            if (fx != null) fx.Play();
            _portrait.sprite = character.Portrait;
            _nameText.text = string.IsNullOrEmpty(character.DisplayName) ? character.Id : character.DisplayName;
            _starsText.text = GachaViewText.StarsText(_starsOf?.Invoke(character.Id) ?? character.Stars);
            // Chạm nhanh liên tiếp: dừng lóe sáng cũ để hai lần không chồng lên nhau.
            ClearFlash();
            Flash(GachaViewText.RarityColor(character.Rarity));
        }

        private void ClearFlash()
        {
            var panel = _revealPanel.transform;
            DOTween.Kill(_flash);
            DOTween.Kill(panel);
            panel.localScale = Vector3.one;
            var clear = _flash.color;
            clear.a = 0f;
            _flash.color = clear;
        }

        // Thẻ phóng nhẹ vào trong lúc lóe; lóe lên tới FlashPeak rồi mờ về 0 (Yoyo 2 lượt, OutSine = sin cũ).
        private void Flash(Color color)
        {
            var g = UiTuning.Current.Gacha;
            color.a = 0f;
            _flash.color = color;
            UiTween.Alpha(_flash, g.FlashPeak, g.FlashSeconds / 2f, g.FlashEase)?.SetLoops(2, LoopType.Yoyo);
            if (g.FlashSeconds <= 0f) _flash.color = color;

            var panel = _revealPanel.transform;
            if (g.PopSeconds <= 0f) return;
            panel.localScale = Vector3.one * g.PopFromScale;
            panel.DOScale(1f, g.PopSeconds).SetEase(g.PopEase).SetUpdate(true).SetLink(panel.gameObject);
        }
    }
}
