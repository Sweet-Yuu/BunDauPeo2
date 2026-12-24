using System;
using BunDauPeo.Characters;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Một ô chiêu ở cột phải: hình, tên và dòng mô tả; đang chờ thì xám và hiện số nước còn phải chờ thay cho hình.
    public sealed class ChessSkillButton : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _back;
        [SerializeField] private Image _icon;
        [SerializeField] private Text _wait;
        [SerializeField] private Text _name;
        [SerializeField] private Text _line;

        public void Init(Action onClick)
        {
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(() => onClick());
        }

        // ready: có thể dùng ngay. viewOnly: chiêu của địch, chỉ đọc.
        public void Show(ChessSkillDefinition skill, int cooldown, bool ready, bool viewOnly, bool ultimate)
        {
            gameObject.SetActive(skill != null);
            if (skill == null) return;
            var palette = UiPalette.Current.Chess;
            var waiting = cooldown > 0;
            _button.interactable = ready;
            _back.color = waiting || !ready && !viewOnly ? palette.SkillWait : ultimate ? palette.SkillUltimate : palette.SkillReady;
            _icon.enabled = !waiting && skill.Icon != null;
            _icon.sprite = skill.Icon;
            _wait.text = waiting ? cooldown.ToString() : "";
            _name.text = skill.DisplayName;
            // Chiêu xuất từ chỗ đang đứng không cần mục tiêu.
            var fromCaster = skill.Target is ChessTarget.Self or ChessTarget.Around;
            _line.text = ready || viewOnly || waiting || fromCaster ? ChessViewText.SkillLine(skill, cooldown) : UiText.Get("chess.no_target");
        }
    }
}
