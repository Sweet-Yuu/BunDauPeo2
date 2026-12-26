using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Chấm đỏ của quán mới (spec Quán 3.8): nút Xây khi có công trình xây hoặc nâng được ngay, nút Hot khi sang ngày mới chưa xem. Tính năng còn khoá thì không chấm.
    public class CafeDots : MonoBehaviour
    {
        [SerializeField] private GameObject _build;
        [SerializeField] private GameObject _hot;

        public static bool Build(CafeService cafe, string lockedHint) => lockedHint == "" && cafe.CanBuildOrUpgrade();

        public static bool Hot(CafeService cafe, string lockedHint) => lockedHint == "" && cafe.HotDishes.Count > 0 && cafe.Home.HotSeenDay != cafe.State.DishDay;

        public void Refresh(CafeService cafe)
        {
            Show(_build, Build(cafe, FeatureGate.LockedHint(FeatureRules.Build)));
            Show(_hot, Hot(cafe, FeatureGate.LockedHint(FeatureRules.Hot)));
        }

        // Vừa mở bảng Hot.
        public static void MarkHotSeen(CafeService cafe)
        {
            if (cafe.Home.HotSeenDay == cafe.State.DishDay) return;
            cafe.Home.HotSeenDay = cafe.State.DishDay;
            cafe.SaveHome();
        }

        private static void Show(GameObject dot, bool on)
        {
            if (dot.activeSelf != on) dot.SetActive(on);
        }
    }
}
