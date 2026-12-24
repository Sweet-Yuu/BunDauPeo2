using BunDauPeo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Mục Cutscene Ulti trong Menu (spec Trận cờ 6, khung F): ba nút, nút đang chọn tô cam.
    public sealed class CutsceneOptions : MonoBehaviour
    {
        [SerializeField, Tooltip("Đúng thứ tự CutsceneMode: luôn hiện, 1 lần mỗi ngày, không hiện")] private Button[] _options;

        private BattleSettings _settings;

        private void OnEnable()
        {
            if (!ServiceLocator.TryGet(out _settings)) return;
            for (var i = 0; i < _options.Length; i++)
            {
                var mode = (CutsceneMode)i;
                _options[i].onClick.AddListener(() => _settings.Cutscene = mode);
            }

            _settings.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (_settings == null) return;
            foreach (var option in _options) option.onClick.RemoveAllListeners();
            _settings.Changed -= Refresh;
            _settings = null;
        }

        private void Refresh()
        {
            var palette = UiPalette.Current.Chess;
            for (var i = 0; i < _options.Length; i++)
            {
                var chosen = i == (int)_settings.Cutscene;
                _options[i].image.color = chosen ? palette.OptionOn : palette.OptionOff;
                _options[i].GetComponentInChildren<Text>().color = chosen ? palette.OptionOnText : palette.OptionOffText;
            }
        }
    }
}
