using UnityEngine;

namespace BunDauPeo.UI
{
    public enum FloorPartKind { Floor, LeftYard, Grid, PostFront, PostLeft, PostRight, Decor, Dirt, WallBack, WallBackCap, WallLeft, WallLeftCap }

    // Dữ liệu một mảnh của quán do RestaurantSceneBuilder dựng sẵn trong scene (ô sàn, ô lưới Build, trụ rào, đồ trang trí sân, vệt bẩn);
    // RestaurantFloorView bật/tắt và dời chúng theo cỡ sàn. Col/Row là ô; với trụ rào Col là thứ tự trụ; với vệt bẩn Col là số thứ tự (0..2).
    public class FloorPart : MonoBehaviour
    {
        public FloorPartKind Kind;
        public int Col;
        public int Row;
        // Decor: vị trí và thứ tự vẽ lúc dựng (sân 12 = 10 + 2), mỗi ô sân thêm dời theo Shift.
        public Vector2 BasePos;
        public Vector2 ShiftPerEdge;
        // true = đồ sân dời theo số hàng (mép dưới); false = theo số cột (mép phải).
        public bool AlongRows;
        public int BaseOrder;
    }
}
