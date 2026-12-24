using System;
using BunDauPeo.Characters;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Một nút chiêu ở cột phải: hình, tên và tối đa hai hiệu ứng dạng icon + chữ. Mô tả đầy đủ xem bằng cách giữ (spec Trận cờ 6.1).
    public sealed class ChessSkillButton : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private HoldPress _hold;
        [SerializeField] private Image _border;
        [SerializeField] private Image _back;
        [SerializeField] private Image _icon;
        [SerializeField, Tooltip("Nền tối đè lên hình khi chiêu đang chờ")] private GameObject _waitCover;
        [SerializeField] private Text _wait;
        [SerializeField] private Text _name;
        [SerializeField, Tooltip("Mờ đi khi chiêu chưa dùng được")] private CanvasGroup _chips;
        [SerializeField] private GameObject[] _chipRoots;
        [SerializeField] private Image[] _chipIcons;
        [SerializeField] private Text[] _chipTexts;
        [SerializeField, Tooltip("Lý do không dùng được, thay chỗ hiệu ứng")] private Text _reason;

        public void Init(Action onClick, Action<RectTransform> held, Action released)
        {
            _hold.Init(() => held((RectTransform)transform), released);
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(() =>
            {
                if (!_hold.TakeHeldClick()) onClick();
            });
        }

        // reason: vì sao chưa dùng được, "" nếu không có gì để báo (dùng được, đang chờ, hoặc chỉ đang xem).
        public void Show(ChessSkillDefinition skill, int cooldown, bool ready, string reason, bool enemy, bool ultimate)
        {
            gameObject.SetActive(skill != null);
            if (skill == null) return;
            var palette = UiPalette.Current.Chess;
            var waiting = cooldown > 0;
            var off = waiting || reason != "";
            _button.interactable = ready;
            _border.color = enemy ? palette.EnemyFrame : ultimate ? palette.UltimateFrame : palette.PlayerFrame;
            _back.color = off ? palette.SkillWait : ultimate ? palette.SkillUltimate : palette.SkillReady;
            _icon.enabled = skill.Icon != null;
            _icon.sprite = skill.Icon;
            _waitCover.SetActive(waiting);
            _wait.text = waiting ? cooldown.ToString() : "";
            _name.text = skill.DisplayName;
            _reason.text = reason;
            _chips.gameObject.SetActive(reason == "");
            _chips.alpha = off ? palette.SkillOffAlpha : 1f;
            var chips = ChessEffectText.Chips(skill);
            for (var i = 0; i < _chipRoots.Length; i++)
            {
                _chipRoots[i].SetActive(i < chips.Count);
                if (i >= chips.Count) continue;
                _chipIcons[i].sprite = chips[i].Icon;
                _chipTexts[i].text = chips[i].Text;
                _chipTexts[i].color = chips[i].Color;
            }
        }
    }
}
