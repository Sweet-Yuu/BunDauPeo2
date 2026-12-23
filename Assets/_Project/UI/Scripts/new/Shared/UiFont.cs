using UnityEngine;

namespace BunDauPeo.UI
{
    // Font chữ của cả game. Không dùng `LegacyRuntime.ttf` có sẵn: nó không chứa glyph, chỉ mượn font hệ điều hành,
    // nên WebGL mất dấu tiếng Việt (L-075). Coiny (user chọn 2026-12-23) thiếu ★ →: LiberationSans và Inter là dự phòng (đặt trong import settings).
    public static class UiFont
    {
        public const string ResourcePath = "new/Fonts/Coiny-Regular";

        public static Font Load() => Resources.Load<Font>(ResourcePath);
    }
}
