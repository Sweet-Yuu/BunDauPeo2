using UnityEngine;
namespace BunDauPeo.UI
{
    // Nằm trên panel kín màn (rect đổi theo canvas nên nhận được OnRectTransformDimensionsChange); đặt cỡ và vị trí cho khung nội dung `Content`
    // dựng theo 1920 px bề ngang, neo trên-trái, pivot trên-trái. Màn hẹp hơn 16:9 (canvas khớp chiều cao nên rộng dưới 1920) thì co đều để không mất cột phải;
    // màn rộng hơn 16:9 giữ cỡ và canh giữa theo chiều ngang. Không đặt lên chính khung neo điểm: nó không bao giờ nhận sự kiện đổi cỡ.
    public class FitWidthScale : MonoBehaviour
    {
        public const float DesignWidth = 1920f;
        public RectTransform Content;
        // Chiều cao khung nội dung; > 0 thì co thêm theo chiều cao để khung không chui xuống dưới (màn dài đã phóng HUD hạ chiều cao tham chiếu xuống 900).
        public float DesignHeight;
        // Bật thì khung cao đúng bằng cha chia tỉ lệ (16:9 vẫn 1080), con neo kéo giãn/neo đáy sẽ lấp phần chiều cao dư.
        public bool FillHeight;
        // Bề ngang thiết kế của khung (mặc định 1920); khung hẹp hơn thì co/canh giữa theo đúng bề ngang của nó.
        public float FrameWidth = DesignWidth;
        // Bật thì khung (cao DesignHeight) canh giữa theo chiều dọc trong vùng cha thay vì dính mép trên.
        public bool CenterVertically;
        public static float FillHeightFor(float parentHeight, float scale) => scale <= 0f ? parentHeight : parentHeight / scale;
        public static float ScaleFor(float parentWidth) => parentWidth <= 0f ? 1f : Mathf.Min(1f, parentWidth / DesignWidth);
        // Độ dời x của khung sau khi co: 0 khi màn hẹp hơn hoặc bằng 16:9, nửa phần dư khi rộng hơn.
        public static float OffsetFor(float parentWidth) => OffsetFor(parentWidth, ScaleFor(parentWidth));
        public static float OffsetFor(float parentWidth, float scale, float designWidth = DesignWidth) => parentWidth <= 0f ? 0f : (parentWidth - designWidth * scale) / 2f;
        public static float ScaleFor(float parentWidth, float parentHeight, float designHeight, float designWidth = DesignWidth)
        {
            var byWidth = parentWidth <= 0f ? 1f : Mathf.Min(1f, parentWidth / designWidth);
            return designHeight <= 0f || parentHeight <= 0f ? byWidth : Mathf.Min(byWidth, parentHeight / designHeight);
        }
        // Độ dời y (âm = xuống) khi canh giữa khung theo chiều dọc trong vùng cha; 0 khi khung kín chiều cao.
        public static float VerticalOffsetFor(float parentHeight, float scale, float designHeight) =>
            parentHeight <= 0f || designHeight <= 0f ? 0f : -Mathf.Max(0f, parentHeight - designHeight * scale) / 2f;
        private void OnEnable() => Apply();
        private void OnRectTransformDimensionsChange() => Apply();
        private void Apply()
        {
            if (Content == null || transform is not RectTransform self) return;
            var width = self.rect.width;
            var scale = ScaleFor(width, self.rect.height, DesignHeight, FrameWidth);
            Content.localScale = new Vector3(scale, scale, 1f);
            var y = CenterVertically && !FillHeight ? VerticalOffsetFor(self.rect.height, scale, DesignHeight) : 0f;
            Content.anchoredPosition = new Vector2(OffsetFor(width, scale, FrameWidth), y);
            if (FillHeight && self.rect.height > 0f) Content.sizeDelta = new Vector2(DesignWidth, FillHeightFor(self.rect.height, scale));
        }
    }
}
