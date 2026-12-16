using System;

namespace BunDauPeo.Core
{
    // Máy này đã có tiến độ (bản đệm save) chưa? Tiêu đề dùng để cảnh báo trước khi đăng nhập tài khoản khác,
    // và để biết có hiện hộp lần đầu không (FirstRunPending: save có dấu Reset, spec 5.7).
    public sealed class LocalProgress
    {
        private readonly Func<bool> _exists;
        private readonly Func<bool> _firstRunPending;

        private readonly Action _clearFirstRun;

        public LocalProgress(Func<bool> exists, Func<bool> firstRunPending = null, Action clearFirstRun = null)
        {
            _clearFirstRun = clearFirstRun;
            _exists = exists ?? throw new ArgumentNullException(nameof(exists));
            _firstRunPending = firstRunPending;
        }

        public bool Exists => _exists();

        public bool FirstRunPending => _firstRunPending != null && _firstRunPending();

        // Đã vào game từ Tiêu đề: tắt dấu Reset (UI không tham chiếu Boot nên đi qua đây).
        public void ClearFirstRun() => _clearFirstRun?.Invoke();
    }
}
