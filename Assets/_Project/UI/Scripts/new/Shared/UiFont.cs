using UnityEngine;

namespace BunDauPeo.UI
{
    // Font chữ của cả game. Không dùng `LegacyRuntime.ttf` có sẵn: nó không chứa glyph, chỉ mượn font hệ điều hành,
    // nên WebGL mất dấu tiếng Việt (L-075). LiberationSans rộng đúng bằng Arial; Inter là dự phòng cho ★ (đặt trong import settings).
    public static class UiFont
    {
        public const string ResourcePath = "new/Fonts/LiberationSans";

        public static Font Load() => Resources.Load<Font>(ResourcePath);
    }
}
