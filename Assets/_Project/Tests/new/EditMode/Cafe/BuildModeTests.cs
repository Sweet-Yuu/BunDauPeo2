using System.Linq;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Chế độ Xây (spec Quán 3.6), chạy trên server giả với luật thật.
    public class BuildModeTests
    {
        private CafeRig _rig;
        private CafeConfig _config;
        private BuildMode _mode;

        [SetUp]
        public void SetUp()
        {
            _config = AssetDatabase.LoadAssetAtPath<CafeConfig>(CafeDataSetup.ConfigPath);
            _rig = new CafeRig(1);
            _rig.Save.Furniture.Owned.Add(new FurnitureOwned { DefId = "plant", Count = 1 });
            _mode = new BuildMode(_rig.Cafe, _config, RestaurantTestData.FurnitureCatalog());
            _mode.Open();
        }

        private string[] Cards() => _mode.Cards().Select(c => c.Id).ToArray();

        private void PlacePlant(int x = 7, int y = 7)
        {
            _mode.ShowArea(CafeArea.Floor1);
            _mode.Pick("plant");
            Assert.IsTrue(_mode.Drag(new Vector2Int(x, y)));
            Assert.IsTrue(_mode.Confirm());
        }

        private void BuildKitchen()
        {
            _mode.Pick(CafeTestData.Kitchen);
            Assert.IsFalse(_mode.Confirm());
            Assert.IsTrue(_mode.Confirm());
            _mode.Building.Sync();
        }

        [Test]
        public void BuildingList_OnlyUnbuilt()
        {
            CollectionAssert.Contains(Cards(), CafeTestData.Kitchen);
            BuildKitchen();
            Assert.IsNotNull(_rig.Cafe.Building(CafeTestData.Kitchen));
            CollectionAssert.DoesNotContain(Cards(), CafeTestData.Kitchen);
        }

        [Test]
        public void Building_NoRotateNoStore()
        {
            _mode.Pick(CafeTestData.Kitchen);
            Assert.IsTrue(_mode.Holding);
            Assert.IsFalse(_mode.CanRotate);
            Assert.IsFalse(_mode.CanStore);
        }

        [Test]
        public void Decor_Place_CardMinusOne_ZeroHidesCard()
        {
            _mode.ShowTab(BuildTab.Indoor);
            Assert.AreEqual(1, _mode.Cards().Single().Count);
            PlacePlant();
            Assert.AreEqual(1, _rig.Save.Home.Placed.Count);
            CollectionAssert.IsEmpty(Cards());
        }

        [Test]
        public void Decor_Store_CardPlusOne()
        {
            PlacePlant();
            _mode.Select(0);
            Assert.IsTrue(_mode.CanStore);
            _mode.Store();
            Assert.AreEqual(0, _rig.Save.Home.Placed.Count);
            Assert.AreEqual(1, _mode.Cards().Single().Count);
        }

        [Test]
        public void Cancel_RestoresOldCell()
        {
            PlacePlant();
            _mode.Select(0);
            _mode.Drag(new Vector2Int(8, 10));
            _mode.Cancel();
            Assert.IsFalse(_mode.Holding);
            Assert.AreEqual(new Vector2Int(7, 7), new Vector2Int(_rig.Save.Home.Placed[0].Col, _rig.Save.Home.Placed[0].Row));
        }

        [Test]
        public void Confirm_InvalidCell_Rejected()
        {
            _mode.ShowArea(CafeArea.Floor1);
            _mode.Pick("plant");
            Assert.IsFalse(_mode.Drag(new Vector2Int(1, 6)), "quầy");
            Assert.IsFalse(_mode.Confirm());
            Assert.AreEqual(0, _rig.Save.Home.Placed.Count);
        }

        [Test]
        public void Building_ConfirmAsksFirst()
        {
            _mode.Pick(CafeTestData.Kitchen);
            Assert.IsFalse(_mode.Confirm());
            Assert.IsTrue(_mode.Asking);
            Assert.IsNull(_rig.Cafe.Building(CafeTestData.Kitchen));
            _mode.Cancel();
            Assert.IsFalse(_mode.Asking);
            Assert.IsTrue(_mode.Holding, "thôi hỏi, vẫn cầm món");
        }

        [Test]
        public void BuildFails_OnServer_SpotRemoved()
        {
            // Vườn trà cần cấp 2, tài khoản mới ở cấp 1.
            _mode.Pick(CafeTestData.TeaGarden);
            _mode.Confirm();
            _mode.Confirm();
            _mode.Building.Sync();
            Assert.IsNull(_rig.Cafe.Building(CafeTestData.TeaGarden));
            Assert.IsNotNull(_mode.Refused);
            Assert.IsFalse(_rig.Save.Home.Buildings.Exists(s => s.BuildingId == CafeTestData.TeaGarden));
        }

        [Test]
        public void MoveBuilding_SavedLocally_NoCommand()
        {
            BuildKitchen();
            _mode.SelectBuilding(CafeTestData.Kitchen);
            _rig.Server.FailNext(OnlineStatus.NetworkError);
            Assert.IsTrue(_mode.Drag(new Vector2Int(2, 2)));
            Assert.IsTrue(_mode.Confirm(), "dời thì không hỏi lại");
            var spot = _rig.Save.Home.Buildings.Single(s => s.BuildingId == CafeTestData.Kitchen);
            Assert.AreEqual(new Vector2Int(2, 2), new Vector2Int(spot.Col, spot.Row));
            Assert.IsFalse(_mode.Sending);
            Assert.AreEqual(OnlineStatus.NetworkError, _rig.Server.BootstrapAsync().Sync().Status, "lỗi mạng đặt sẵn còn nguyên = chưa có lệnh nào được gửi");
        }

        // Tắt game lúc đang gửi lệnh xây: chỗ đã ghi mà server không xây thì mở chế độ Xây sẽ bỏ.
        [Test]
        public void Open_DropsSpotOfUnbuiltBuilding()
        {
            _rig.Save.Home.Buildings.Add(new BuildingSpot { BuildingId = CafeTestData.TeaGarden, Col = 2, Row = 2 });
            _mode.Open();
            Assert.IsFalse(_rig.Save.Home.Buildings.Exists(s => s.BuildingId == CafeTestData.TeaGarden));
        }

        [Test]
        public void Floor2_Locked_ShowsUnlockBox()
        {
            var go = new GameObject("floors");
            try
            {
                var box = new GameObject("box");
                box.transform.SetParent(go.transform);
                box.SetActive(false);
                Text Label(string name)
                {
                    var text = new GameObject(name).AddComponent<Text>();
                    text.transform.SetParent(go.transform);
                    return text;
                }

                var (price, message) = (Label("price"), Label("message"));
                var floors = go.AddComponent<FloorSwitch>();
                TestData.Edit(floors, so =>
                {
                    so.FindProperty("_unlockRoot").objectReferenceValue = box;
                    so.FindProperty("_unlockLabel").objectReferenceValue = price;
                    so.FindProperty("_message").objectReferenceValue = message;
                });
                CafeArea? picked = null;
                floors.Picked += area => picked = area;

                floors.Pick(CafeArea.Floor2, _rig.Cafe.State, _rig.Data.Cafe);
                Assert.IsTrue(box.activeSelf);
                Assert.IsNull(picked, "chưa mua thì chưa lên");
                StringAssert.Contains(CafeViewText.Number(10_000), price.text);

                box.SetActive(false);
                _rig.Seed(s => s.Cafe.UnlockedFloors = 1);
                floors.Pick(CafeArea.Floor2, _rig.Cafe.State, _rig.Data.Cafe);
                Assert.IsFalse(box.activeSelf);
                Assert.AreEqual(CafeArea.Floor2, picked);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Drag_NearEdge_CameraPans()
        {
            Assert.AreEqual(Vector2.zero, CafeCamera.EdgePan(new Vector2(0.5f, 0.5f)));
            Assert.Greater(CafeCamera.EdgePan(new Vector2(1f, 0.5f)).x, 0f);
            Assert.Less(CafeCamera.EdgePan(new Vector2(0f, 0.5f)).x, 0f);
            Assert.Less(CafeCamera.EdgePan(new Vector2(0.5f, 0.25f), 0.25f).y, 0f, "mép trên của thanh danh sách");
        }
    }
}
