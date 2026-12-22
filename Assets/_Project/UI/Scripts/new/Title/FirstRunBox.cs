using System;
using BunDauPeo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Hộp lần đầu (spec 2026-12-16 5.2): Đăng nhập bằng tài khoản / Chơi dưới dạng khách.
    public sealed class FirstRunBox : TitleBox
    {
        [SerializeField] private Button _signIn;
        [SerializeField] private Button _guest;

        public event Action SignInClicked;
        public event Action GuestClicked;

        protected override void Awake()
        {
            base.Awake();
            Bind(_signIn, () => SignInClicked.SafeInvoke());
            Bind(_guest, () => GuestClicked.SafeInvoke());
        }
    }
}
