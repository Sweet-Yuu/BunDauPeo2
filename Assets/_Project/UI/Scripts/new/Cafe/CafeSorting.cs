using BunDauPeo.Restaurant;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Thứ tự đè của quán mới (spec Quán 3.3): chỗ duy nhất tính, cho mèo, đồ và công trình. Hàng thấp hơn trên màn hình đè lên hàng cao hơn;
    // cùng hàng thì bên trái đè bên phải.
    public static class CafeSorting
    {
        // Sàn, sân, tường luôn nằm dưới mọi thứ có chân.
        public const int Ground = -30000;

        // Hai hàng ô cách nhau 0,25 đơn vị = 100 bậc; cả sân ngang 48 đơn vị chỉ chiếm 96 bậc nên không lấn sang hàng khác.
        private const float PerWorldY = 400f, PerWorldX = 2f;

        // Ảnh tạm vẽ chừa 2 px dưới góc trước của dấu chân (tools/gen_cafe_art.py, 96 px = 1 đơn vị).
        public const float FootMargin = 2f / 96f;

        // Tâm dấu chân, ô tính theo sân.
        public static Vector2 CenterOf(RectInt cells) => CafeLayout.ToWorld(cells.x + cells.width * 0.5f, cells.y + cells.height * 0.5f);

        // Tâm ảnh theo quy ước vẽ: giữa ảnh = giữa dấu chân, đáy ảnh = góc trước của dấu chân.
        public static Vector2 SpriteCenter(RectInt cells, Sprite sprite) =>
            new(CenterOf(cells).x, CafeLayout.ToWorld(cells.xMax, cells.yMax).y - FootMargin + sprite.bounds.extents.y);

        public static int OrderOf(Vector2 footWorld) => -Mathf.RoundToInt(footWorld.y * PerWorldY) - Mathf.RoundToInt(footWorld.x * PerWorldX);
    }
}
