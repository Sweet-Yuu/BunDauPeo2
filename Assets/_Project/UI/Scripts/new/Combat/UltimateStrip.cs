using System.Collections.Generic;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using DG.Tweening;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Chỗ chiếu cutscene Ulti: dựng prefab riêng của mèo rồi đưa giờ trận vào. Hiện hay không do BattleSettings.TakeCutscene.
    public sealed class UltimateStrip : MonoBehaviour
    {
        [SerializeField] private GameObject _root;

        // Prefab đã dựng thì dùng lại cho lần Ulti sau.
        private readonly Dictionary<UltimateCutscene, UltimateCutscene> _built = new();

        public bool IsOpen => _root.activeSelf;

        public void Show(UltimateCutscene prefab, CharacterDefinition character, bool enemy, string skill, bool flash)
        {
            _root.SetActive(true);
            if (!_built.ContainsKey(prefab)) _built[prefab] = Instantiate(prefab, _root.transform, false);
            foreach (var pair in _built) pair.Value.gameObject.SetActive(pair.Key == prefab);
            var scene = _built[prefab];
            scene.Begin(character, enemy, skill, flash);
            AudioPlayer.Sound.Play(SoundCue.ChessPromote);
            DOTween.Kill(_root.transform);
            UiTween.Value(_root.transform, prefab.Seconds, Ease.Linear, k => scene.Draw(k * prefab.Seconds), manual: true);
        }

        public void Hide()
        {
            DOTween.Kill(_root.transform);
            _root.SetActive(false);
        }
    }
}
