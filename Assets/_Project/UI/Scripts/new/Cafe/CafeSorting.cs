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

        public static int OrderOf(Vector2 footWorld) => -Mathf.RoundToInt(footWorld.y * PerWorldY) - Mathf.RoundToInt(footWorld.x * PerWorldX);
    }
}
