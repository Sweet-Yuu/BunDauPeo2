using System;
using BunDauPeo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Hộp Tài khoản ở nút góc (spec 2026-12-16 5.2): dòng trạng thái, Liên kết (chỉ khi chưa liên kết), Đổi tài khoản.
    public sealed class AccountMenuBox : TitleBox
    {
        [SerializeField] private Button _link;
        [SerializeField] private Button _switch;
        [SerializeField] private Text _status;
        [SerializeField] private Color _linkedColor = new(0.16f, 0.42f, 0.24f);
        [SerializeField] private Color _notLinkedColor = new(0.65f, 0.2f, 0.2f);
        // Đã liên kết thì chỉ còn nút Đổi, dời vào giữa.
        [SerializeField] private float _switchY = -400f;
        [SerializeField] private float _switchAloneY = -345f;

        public event Action LinkClicked;
        public event Action SwitchClicked;

        protected override void Awake()
        {
            base.Awake();
            Bind(_link, () => LinkClicked.SafeInvoke());
            Bind(_switch, () => SwitchClicked.SafeInvoke());
        }

        public void Show(bool isLinked, string linkedName)
        {
            var buttons = TitleEntryRule.AccountMenuButtons(isLinked);
            _link.gameObject.SetActive(buttons.Link);
            _switch.gameObject.SetActive(buttons.Switch);
            var switchRect = (RectTransform)_switch.transform;
            switchRect.anchoredPosition = new Vector2(switchRect.anchoredPosition.x, buttons.Link ? _switchY : _switchAloneY);
            _status.text = isLinked ? UiText.Format("account.linked", linkedName) : UiText.Get("account.not_linked");
            _status.color = isLinked ? _linkedColor : _notLinkedColor;
            Show();
        }
    }
}
