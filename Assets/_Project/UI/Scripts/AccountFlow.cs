using System;
using System.Threading.Tasks;
using BunDauPeo.Core;

namespace BunDauPeo.UI
{
    // Luật của các hộp tài khoản (không UI, test được): liên kết, đăng nhập, chuyển tài khoản (spec đợt 3 8.3).
    // Lỗi thì không đổi gì; đăng nhập thành công thì session cũ đã bỏ và afterSwitch đưa về Tiêu đề.
    public sealed class AccountFlow
    {
        private readonly IAccountService _account;
        private readonly AccountSwitcher _switcher;
        private readonly Action _afterSwitch;
        private readonly Func<bool> _hasProgress;

        public AccountFlow(IAccountService account, AccountSwitcher switcher, Action afterSwitch, Func<bool> hasProgress)
        {
            _account = account ?? throw new ArgumentNullException(nameof(account));
            _switcher = switcher ?? throw new ArgumentNullException(nameof(switcher));
            _afterSwitch = afterSwitch ?? throw new ArgumentNullException(nameof(afterSwitch));
            _hasProgress = hasProgress ?? throw new ArgumentNullException(nameof(hasProgress));
        }

        public IAccountService Account => _account;

        // Liên kết ở Tiêu đề xong thì vào game; ở Hồ sơ, Hộp thư thì ở lại.
        public bool FinishAfterLink { get; set; }

        // Đăng nhập thay người chơi: tiến độ ẩn danh chưa liên kết sẽ mất nên phải hỏi trước.
        public bool NeedsLoseWarning => !_account.IsLinked && _hasProgress();

        // Conflict = danh tính đã thuộc người khác: UI hỏi Chuyển hay Huỷ (Huỷ giữ nguyên tiến độ, không gọi gì thêm).
        public Task<AccountResult> LinkAsync(AccountMethod method, string user, string pass) => method switch
        {
            AccountMethod.Google => _account.LinkGoogleAsync(),
            AccountMethod.Itch => LinkItchAsync(),
            _ => _account.LinkUserPassAsync(user, pass),
        };

        // itch.io đã có chủ nhưng máy này chưa có tiến độ (máy mới): chuyển luôn, không hỏi (spec 7.2).
        private async Task<AccountResult> LinkItchAsync()
        {
            var result = await _account.LinkItchAsync();
            if (result.Status != AccountStatus.Conflict || _hasProgress()) return result;
            return await SignInAsync(AccountMethod.Itch, "", "", confirmedLoss: true);
        }

        // Đăng xuất itch.io: giống đổi người chơi (dừng đồng bộ, bỏ session), xong về Tiêu đề.
        public async Task<AccountResult> SignOutItchAsync()
        {
            var result = await _switcher.SwitchAsync(() => _account.SignOutItchAsync());
            if (result.Ok) _afterSwitch();
            return result;
        }

        public void CancelItch() => _account.CancelItch();
        public void SubmitItchCode(string code) => _account.SubmitItchCode(code);

        // Xong liên kết tại chỗ ở Tiêu đề: vào game như chạm (Chuyển thì afterSwitch đã chạy).
        public void Finish() => _afterSwitch();

        // confirmedLoss: người chơi đã bấm xác nhận cảnh báo mất tiến độ (hộp Đăng nhập hay hộp Chuyển tài khoản).
        public async Task<AccountResult> SignInAsync(AccountMethod method, string user, string pass, bool confirmedLoss)
        {
            if (NeedsLoseWarning && !confirmedLoss) return new AccountResult(AccountStatus.Cancelled);

            var result = await _switcher.SwitchAsync(() => method switch
            {
                AccountMethod.Google => _account.SignInGoogleAsync(),
                AccountMethod.Itch => _account.SignInItchAsync(),
                _ => _account.SignInUserPassAsync(user, pass),
            });
            if (result.Ok) _afterSwitch();
            return result;
        }
    }
}
