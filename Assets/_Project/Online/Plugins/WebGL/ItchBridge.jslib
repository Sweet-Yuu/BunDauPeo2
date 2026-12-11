// Cầu nối trình duyệt cho đăng nhập itch.io (D-021, spec 8.3). Không thư viện ngoài, không bí mật.
mergeInto(LibraryManager.library, {
  // Mở cửa sổ OAuth (gọi ngay trong cú bấm). Trả 1 = mở được, 0 = bị chặn. Chỉ nhận message từ origin trang trung gian
  // và từ đúng cửa sổ này; kiểm state ở phía C# (ItchAuthorizer).
  ItchBridge_Open: function (urlPtr, originPtr) {
    var s = (window.bdpItch = window.bdpItch || { win: null, q: [], listener: null, origin: '' });
    s.origin = UTF8ToString(originPtr);
    s.q = [];
    if (s.listener) window.removeEventListener('message', s.listener);
    s.listener = function (ev) {
      if (ev.origin !== s.origin || ev.source !== s.win) return;
      var d = ev.data;
      if (!d || d.type !== 'bdp-itch-oauth') return;
      s.q.push(JSON.stringify({ type: d.type, code: String(d.code || ''), state: String(d.state || ''), error: String(d.error || '') }));
    };
    window.addEventListener('message', s.listener);
    var w = null;
    try { w = window.open(UTF8ToString(urlPtr), '_blank'); } catch (e) { w = null; }
    s.win = w || null;
    return w ? 1 : 0;
  },

  // Message kế tiếp (JSON) hoặc chuỗi rỗng.
  ItchBridge_Poll: function () {
    var s = window.bdpItch;
    var str = s && s.q.length ? s.q.shift() : '';
    var size = lengthBytesUTF8(str) + 1;
    var buffer = _malloc(size);
    stringToUTF8(str, buffer, size);
    return buffer;
  },

  ItchBridge_Close: function () {
    var s = window.bdpItch;
    if (!s) return;
    if (s.listener) window.removeEventListener('message', s.listener);
    s.listener = null;
    s.q = [];
    try { if (s.win && !s.win.closed) s.win.close(); } catch (e) { }
    s.win = null;
  },

  // Byte ngẫu nhiên an toàn của trình duyệt (không phụ thuộc RNG của .NET trong WebGL).
  ItchBridge_Random: function (ptr, length) {
    crypto.getRandomValues(HEAPU8.subarray(ptr, ptr + length));
  }
});
