using System.Linq;
using BunDauPeo.EditorTools;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // D-022 bước 3+4 spec 5.2: 18 hộp ở Quán có PopupMotion + CanvasGroup; hộp kín màn chỉ mờ (_box trống), còn lại _box là con của gốc.
    public class PopupMotionTests
    {
        private static readonly string[] Roots =
        {
            "ResetConfirmRoot", "DeleteAccountRoot", "ItchLogoutRoot", "EventPopupRoot", "NotifyPopup",
            "IconicIntroRoot", "StoryUnlockRoot", "LevelUpPopupRoot", "ProfilePopup", "StaminaCapConfirmRoot", "HistoryPopup",
            "StoryPlayerRoot", "MemoryGameRoot", "WordleGameRoot", "ConnectGameRoot",
            "BuildingPopupRoot", "KitchenPopupRoot", "TrendPopupRoot", "GuestQuestPopupRoot", "FishSellPopupRoot", "FishingScreenRoot", "FloorSwitchRoot",
        };

        private static readonly string[] FullScreen = { "StoryPlayerRoot", "MemoryGameRoot", "WordleGameRoot", "ConnectGameRoot", "FishingScreenRoot" };

        [Test]
        public void RestaurantScene_22Roots_HavePopupMotion()
        {
            RestaurantSceneTests.WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                var all = RestaurantSceneTests.All<Transform>(scene);
                foreach (var name in Roots)
                {
                    var matches = all.Where(t => t.name == name).ToArray();
                    Assert.AreEqual(1, matches.Length, $"{name}: đúng một object");
                    var root = matches[0];
                    var motion = root.GetComponent<PopupMotion>();
                    Assert.IsNotNull(motion, $"{name}: thiếu PopupMotion");
                    Assert.IsNotNull(root.GetComponent<CanvasGroup>(), $"{name}: thiếu CanvasGroup");
                    var box = new SerializedObject(motion).FindProperty("_box").objectReferenceValue as RectTransform;
                    if (FullScreen.Contains(name)) Assert.IsNull(box, $"{name}: hộp kín màn chỉ mờ, _box phải trống");
                    else Assert.AreEqual(root, box != null ? box.parent : null, $"{name}: _box phải là con của gốc");
                }

                Assert.AreEqual(Roots.Length, RestaurantSceneTests.All<PopupMotion>(scene).Length, "chỉ 22 gốc có PopupMotion");
            });
        }
    }
}
