using System.Threading.Tasks;

namespace BunDauPeo.Core
{
    public enum ItchAuthStatus { Ok, Cancelled, Blocked, Timeout }

    // Code + verifier chỉ khi Ok. Máy chỉ gửi hai giá trị này cho server (spec 6.1); không bao giờ log.
    public readonly struct ItchAuthResult
    {
        public ItchAuthResult(ItchAuthStatus status, string code = "", string verifier = "")
        {
            Status = status;
            Code = code ?? "";
            Verifier = verifier ?? "";
        }

        public ItchAuthStatus Status { get; }
        public string Code { get; }
        public string Verifier { get; }
    }

    // Mở cửa sổ itch.io, đợi mã về (D-021). Bản WebGL: cầu nối trình duyệt (Online); Editor/test: giả.
    public interface IItchAuthorizer
    {
        Task<ItchAuthResult> AuthorizeAsync();

        // Mã người chơi dán tay (dự phòng khi cửa sổ không gửi được mã về). Chỉ có tác dụng khi đang chờ; mã sai định dạng thì bỏ.
        void SubmitCode(string code);

        // Đang chờ thì kết thúc ngay với Cancelled (người chơi bấm Huỷ).
        void Cancel();
    }
}
