using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Phóng HUD của Lobby ~1,2 lần trên màn dài (điện thoại 20:9): canvas khớp chiều cao, nên hạ chiều cao tham chiếu từ 1080 xuống 900.
    // Bố cục dựng theo 1920 px bề ngang, nên chiều cao tham chiếu không bao giờ thấp hơn 1920 / tỉ lệ màn (màn 16:9 giữ nguyên 1080).
    public class HudScale : MonoBehaviour
    {
        public const float Zoom = 1.2f;
        public const float DesignWidth = 1920f;
        public const float DesignHeight = 1080f;

        public static float ReferenceHeight(float aspect) =>
            aspect <= 0f ? DesignHeight : Mathf.Min(DesignHeight, Mathf.Max(DesignHeight / Zoom, DesignWidth / aspect));

        private void OnEnable()
        {
            var scaler = GetComponent<CanvasScaler>();
            if (scaler == null || Screen.height <= 0) return;

            scaler.referenceResolution = new Vector2(DesignWidth, ReferenceHeight((float)Screen.width / Screen.height));
        }
    }
}
