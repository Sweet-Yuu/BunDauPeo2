using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BunDauPeo.Core
{
    public enum AccountMethod { Google, UserPass, Itch }

    public enum AccountStatus { Ok, Conflict, UsernameTaken, WeakPassword, WrongCredentials, Cancelled, Unavailable, Offline, Blocked, Failed, TimedOut }

    public readonly struct AccountResult
    {
        public AccountResult(AccountStatus status, string detail = "")
        {
            Status = status;
            Detail = detail ?? "";
        }

        public AccountStatus Status { get; }

        // Conflict của itch.io: tên itch.io của chủ danh tính (cho hộp Chuyển tài khoản).
        public string Detail { get; }
        public bool Ok => Status == AccountStatus.Ok;
    }

    // Liên kết danh tính (Google, tên + mật khẩu) vào người chơi ẩn danh và đăng nhập lại bằng danh tính đó (spec đợt 3 8.3).
    // Mọi hàm không ném: lỗi trả bằng AccountStatus. Lỗi thì không đổi gì (không phiên nửa vời).
    public interface IAccountService
    {
        bool IsLinked { get; }

        // Ví dụ "Google", "abc".
        IReadOnlyList<string> LinkedNames { get; }

        IReadOnlyList<AccountMethod> Available { get; }

        // Liên kết hoặc đăng nhập xong (và đổi người chơi) thì bắn.
        event Action Changed;

        // Đọc lại danh tính đã liên kết từ server (sau đăng nhập). Lỗi thì giữ nguyên, không ném.
        Task RefreshAsync();

        // Đăng nhập ẩn danh nếu chưa rồi đọc lại liên kết, không dựng session (Tiêu đề mở hộp Tài khoản, spec 2026-12-16 5.2).
        Task<AccountResult> EnsureSignedInAsync() => Task.FromResult(new AccountResult(AccountStatus.Ok));

        // Conflict khi danh tính đã thuộc người chơi khác; không bao giờ ForceLink (không cướp liên kết của người khác).
        Task<AccountResult> LinkUserPassAsync(string user, string pass);
        Task<AccountResult> LinkGoogleAsync();

        // Đăng xuất người chơi hiện tại rồi đăng nhập bằng danh tính đó. Lỗi thì giữ nguyên người chơi hiện tại.
        Task<AccountResult> SignInUserPassAsync(string user, string pass);
        Task<AccountResult> SignInGoogleAsync();

        // itch.io (D-021, chỉ web). Mặc định "không có" để các dịch vụ cũ/test cũ không phải đổi.
        // Tên itch.io đã liên kết (null = chưa).
        string ItchName => null;

        // Mở OAuth (IItchAuthorizer) rồi nhờ server gắn danh tính. Conflict = itch.io đã thuộc người chơi khác (Detail = tên itch.io),
        // token của chủ được dịch vụ giữ trong bộ nhớ vài phút cho SignInItchAsync; Huỷ thì để hết hạn, không lưu đâu cả.
        Task<AccountResult> LinkItchAsync() => Task.FromResult(new AccountResult(AccountStatus.Unavailable));

        // Hoàn tất Chuyển: đăng nhập bằng token Switch đã giữ (không OAuth lần hai). Không có token thì Failed.
        Task<AccountResult> SignInItchAsync() => Task.FromResult(new AccountResult(AccountStatus.Unavailable));

        // Đăng xuất itch.io: bỏ token phiên, người chơi kế là ẩn danh mới. Tiến độ itch.io còn trên server.
        Task<AccountResult> SignOutItchAsync() => Task.FromResult(new AccountResult(AccountStatus.Unavailable));

        // Hộp itch.io: Huỷ khi đang chờ cửa sổ; dán mã tay.
        void CancelItch() { }
        void SubmitItchCode(string code) { }
    }
}
