using BunDauPeo.Core;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Web chỉ có itch.io (D-021): nút tài khoản của Tiêu đề/Hồ sơ đổi chữ thành "Đăng nhập itch.io". Điện thoại giữ chữ cũ.
    public static class AccountButtonLabel
    {
        public static void Apply(Button button)
        {
            if (!ServiceLocator.TryGet<IAccountService>(out var account)) return;
            var itchOnly = account.Available.Count == 1 && account.Available[0] == AccountMethod.Itch;
            var label = button.GetComponentInChildren<LocalizedText>(true);
            if (!itchOnly || label == null) return;
            // SetKey không vẽ lại (OnEnable mới vẽ), nên ghi chữ ngay; đổi ngôn ngữ thì OnEnable vẽ theo key mới.
            label.SetKey("account.itch_btn");
            label.GetComponent<Text>().text = UiText.Get("account.itch_btn");
        }
    }
}
