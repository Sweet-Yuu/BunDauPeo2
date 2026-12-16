using System;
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
            Bind(_signIn, () => SignInClicked?.Invoke());
            Bind(_guest, () => GuestClicked?.Invoke());
        }
    }
}
