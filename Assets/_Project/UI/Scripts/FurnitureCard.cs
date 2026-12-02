using System;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Thẻ món của Cửa hàng và Kho: ô dựng sẵn trong scene, panel gán dữ liệu theo thứ tự món trang trí của catalog.
    // Cửa hàng: Primary = Mua cất kho, Secondary = Mua và đặt. Kho: Primary = Đặt (Secondary không dùng).
    [Serializable]
    public class FurnitureCard
    {
        public GameObject Root;
        public Image Icon;
        public Text Name;
        public Text Info;
        public Text Cost;
        public Button Primary;
        public Button Secondary;
    }
}
