using System;

namespace BunDauPeo.Core
{
    // Máy này đã có tiến độ (bản đệm save) chưa? Tiêu đề dùng để cảnh báo trước khi đăng nhập tài khoản khác,
    // và để biết có hiện hộp lần đầu không (FirstRunPending: save có dấu Reset, spec 5.7).
    public sealed class LocalProgress
    {
        private readonly Func<bool> _exists;
        private readonly Func<bool> _firstRunPending;

        public LocalProgress(Func<bool> exists, Func<bool> firstRunPending = null)
        {
            _exists = exists ?? throw new ArgumentNullException(nameof(exists));
            _firstRunPending = firstRunPending;
        }

        public bool Exists => _exists();

        public bool FirstRunPending => _firstRunPending != null && _firstRunPending();
    }
}
