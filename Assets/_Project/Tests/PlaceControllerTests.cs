using System.Linq;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Luật chế độ đặt (PlaceMode) và phần nối vào màn (PlaceController), con trỏ giả lập bằng toạ độ thế giới.
    public class PlaceControllerTests
    {
        private FurnitureUiRig _rig;
        private PlaceMode _mode;

        [SetUp]
        public void SetUp()
        {
            _rig = new FurnitureUiRig();
            _mode = new PlaceMode(_rig.Furniture, _rig.Service.Config);
        }

        [TearDown]
        public void TearDown() => _rig.Dispose();

        // Mua và đặt một chậu, vào chế độ đặt với chậu đó được chọn.
        private PlacedFurniture PlacePlant()
        {
            Assert.AreEqual(FurnitureStatus.Success, _rig.Furniture.Buy("plant", place: true).Status);
            _mode.EnterSelectingNewest("plant");
            return _rig.Find("plant");
        }

        [Test]
        public void Tap_SelectsPieceUnderPointer_EmptyFloorMovesIt_OutsideDoesNothing()
        {
            var plant = PlacePlant();
            _mode.Tap(FurnitureUiRig.CenterOf(_rig.Find("kitchen")));
            Assert.IsTrue(_mode.TryGetSelected(out var selected, out _));
            Assert.AreEqual("kitchen", selected.Def.Id, "tapping another piece selects it");

            _mode.Tap(FurnitureUiRig.CenterOf(plant));
            Assert.IsTrue(_mode.TryGetSelected(out selected, out _));
            Assert.AreEqual("plant", selected.Def.Id);

            // Chạm ô trống trong sàn: món đang chọn đi theo vào ô đó, vẫn được chọn.
            var free = _rig.FreeCell();
            _mode.Tap(FurnitureUiRig.CenterOfCell(free.x, free.y));
            var moved = _rig.Find("plant");
            Assert.AreEqual(free, new Vector2Int(moved.Col, moved.Row), "the selected plant follows the tap");
            Assert.IsTrue(_mode.TryGetSelected(out selected, out _));
            Assert.AreEqual("plant", selected.Def.Id);

            // Chạm ngoài sàn: không tác động gì (giữ lựa chọn).
            _mode.Tap(FurnitureUiRig.CenterOfCell(-4, -4));
            Assert.IsTrue(_mode.HasSelection, "outside the floor does nothing");
            Assert.IsTrue(_mode.Active, "still in place mode");
        }

        [Test]
        public void Tap_BlockedEmptyCell_ShowsRed_AndKeepsPiece()
        {
            var plant = PlacePlant();
            var door = _rig.Service.Config.DoorLobby[0];

            _mode.Tap(FurnitureUiRig.CenterOfCell(door.x, door.y));

            var after = _rig.Find("plant");
            Assert.AreEqual(new Vector2Int(plant.Col, plant.Row), new Vector2Int(after.Col, after.Row), "the plant stays");
            Assert.IsFalse(_mode.PreviewValid, "red");
            Assert.AreEqual(door, _mode.PreviewCell, "the red cell is the tapped one");
            Assert.IsTrue(_mode.HasSelection);
        }

        // Không kéo món ra khỏi sàn: ô xem trước bị kẹp trong 0..Size-1.
        [Test]
        public void Drag_FarOutsideFloor_IsClampedInsideFloor()
        {
            var plant = PlacePlant();
            Assert.IsTrue(_mode.BeginDrag(FurnitureUiRig.CenterOf(plant)));

            _mode.Drag(FurnitureUiRig.CenterOfCell(40, 40));
            Assert.AreEqual(new Vector2Int(FurnitureLayout.Size - 1, FurnitureLayout.Size - 1), _mode.PreviewCell);

            _mode.Drag(FurnitureUiRig.CenterOfCell(-40, -40));
            Assert.AreEqual(Vector2Int.zero, _mode.PreviewCell);
        }

        [Test]
        public void ClampZoom_KeepsBetweenHalfAndOnePointTwoTimesDefault()
        {
            Assert.AreEqual(2.5f, RestaurantCamera.ClampZoom(1f, 5f), 1e-5);
            Assert.AreEqual(6f, RestaurantCamera.ClampZoom(100f, 5f), 1e-5, "zoom-out stops at x1.2");
            Assert.AreEqual(4f, RestaurantCamera.ClampZoom(4f, 5f), 1e-5);
        }

        [Test]
        public void Camera_ZoomBy_ZoomsInAndStopsAtLimit()
        {
            _rig.MakePlace();
            var camera = _rig.WorldCamera;
            var unity = camera.Camera;
            var start = unity.orthographicSize;

            camera.ZoomBy(2f);
            Assert.AreEqual(start / 2f, unity.orthographicSize, 1e-4);
            camera.ZoomBy(10f);
            Assert.AreEqual(start * RestaurantCamera.ZoomInFactor, unity.orthographicSize, 1e-4, "stops at the zoom-in limit");
            camera.ZoomBy(0.01f);
            Assert.AreEqual(start * RestaurantCamera.ZoomOutFactor, unity.orthographicSize, 1e-4, "and does not zoom out past x1.2");
        }

        // Chế độ xây dựng: vào từ mục Xây dựng, không chọn món nào, ẩn người và khách; Xong thì trả lại.
        [Test]
        public void BuildButton_EntersPlaceMode_HidesActors_UntilDone()
        {
            var controller = _rig.MakePlace();
            Assert.IsFalse(_rig.View.ActorsHidden);

            _rig.BuildButton.onClick.Invoke();

            Assert.IsTrue(controller.Active);
            Assert.IsFalse(controller.Mode.HasSelection);
            Assert.IsTrue(_rig.View.ActorsHidden);

            controller.Exit();
            Assert.IsFalse(_rig.View.ActorsHidden);
        }

        // Nút mắt (spec 1e): ẩn/hiện mọi root HUD bằng cơ chế _hud của Xây dựng; tắt lúc xây dựng; không lưu qua OnDisable.
        [Test]
        public void HudToggle_HidesAndShowsEveryHudRoot_OffWhileBuilding_ResetsOnDisable()
        {
            var controller = _rig.MakePlace();
            FurnitureUiRig.Call(controller, "OnDisable");
            var groups = new[] { _rig.Child("HudA"), _rig.Child("HudB"), _rig.Child("HudC") }.Select(g => g.AddComponent<CanvasGroup>()).ToArray();
            var so = new SerializedObject(controller);
            var array = so.FindProperty("_hud");
            array.arraySize = groups.Length;
            for (var i = 0; i < groups.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = groups[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            var toggle = _rig.NewButton("Eye");
            FurnitureUiRig.Set(controller, "_hudToggle", toggle);
            FurnitureUiRig.Call(controller, "OnEnable");

            Assert.IsTrue(groups.All(g => g.alpha == 1f && g.interactable && g.blocksRaycasts), "HUD shows at start");
            Assert.IsTrue(toggle.gameObject.activeSelf);

            toggle.onClick.Invoke();
            Assert.IsTrue(groups.All(g => g.alpha == 0f && !g.interactable && !g.blocksRaycasts), "every root hides");
            Assert.IsTrue(toggle.gameObject.activeSelf, "the eye stays");
            Assert.AreEqual(0.6f, toggle.targetGraphic.canvasRenderer.GetAlpha(), 0.01f, "dimmed 60% while hidden");

            toggle.onClick.Invoke();
            Assert.IsTrue(groups.All(g => g.alpha == 1f && g.interactable && g.blocksRaycasts), "shows again as before");
            Assert.AreEqual(1f, toggle.targetGraphic.canvasRenderer.GetAlpha(), 0.01f);

            _rig.BuildButton.onClick.Invoke();
            Assert.IsFalse(toggle.gameObject.activeSelf, "off in build mode");
            controller.Exit();
            Assert.IsTrue(toggle.gameObject.activeSelf);
            Assert.IsTrue(groups.All(g => g.alpha == 1f), "leaving build mode shows the HUD");

            toggle.onClick.Invoke();
            FurnitureUiRig.Call(controller, "OnDisable");
            Assert.IsTrue(groups.All(g => g.alpha == 1f), "scene change shows the HUD again");
            Assert.IsFalse(toggle.gameObject.activeSelf, "no dead eye floating over full-screen pages");
            FurnitureUiRig.Call(controller, "OnEnable");
            Assert.IsTrue(toggle.gameObject.activeSelf, "eye returns with the lobby");
            Assert.AreEqual(UnityEngine.UI.Selectable.Transition.None, toggle.transition, "press tint must not override the 60% dim");
            Assert.IsTrue(groups.All(g => g.alpha == 1f), "and it is not remembered");
        }

        // "!" của sự cố nằm trong WorldDrag, không thuộc root nào bị ẩn nên vẫn bấm được khi HUD ẩn (scene test kiểm cha của nó).
        // Spec §2: chạm một món khi chưa ở chế độ đặt thì vào chế độ đặt và chọn nó.
        // Chạm thường ngoài chế độ đặt không làm gì; phải giữ tay mới vào.
        [Test]
        public void Tap_WhenNotActive_DoesNothing()
        {
            _rig.Furniture.Buy("plant", place: true);
            _mode.Tap(FurnitureUiRig.CenterOf(_rig.Find("plant")));
            Assert.IsFalse(_mode.Active);
            Assert.IsFalse(_mode.HasSelection);
        }

        [Test]
        public void LongPress_OnPiece_EntersPlaceMode_AndSelectsIt()
        {
            _rig.Furniture.Buy("plant", place: true);
            _mode.LongPress(FurnitureUiRig.CenterOf(_rig.Find("plant")));
            Assert.IsTrue(_mode.Active);
            Assert.IsTrue(_mode.TryGetSelected(out var selected, out _));
            Assert.AreEqual("plant", selected.Def.Id);
        }

        [Test]
        public void LongPress_OnEmptyFloor_StaysOut()
        {
            var free = _rig.FreeCell();
            _mode.LongPress(FurnitureUiRig.CenterOfCell(free.x, free.y));
            Assert.IsFalse(_mode.Active);
        }

        [Test]
        public void Tap_OutsideFloor_KeepsSelection()
        {
            PlacePlant();
            _mode.Tap(FurnitureUiRig.CenterOfCell(-6, -6));
            Assert.IsTrue(_mode.HasSelection, "outside the floor does nothing");
        }

        [Test]
        public void Camera_LongPress_FiresOnce_AfterHoldingStill_AndSuppressesTap()
        {
            _rig.MakePlace();
            var camera = _rig.WorldCamera;
            var pointer = new FakePointer();
            camera.Pointer = pointer;
            var down = new UnityEngine.EventSystems.PointerEventData(null) { position = new Vector2(100, 100) };

            camera.OnPointerDown(down);
            camera.TickLongPress(Time.unscaledTime + RestaurantCamera.LongPressSeconds * 0.5f);
            Assert.AreEqual(0, pointer.LongPresses, "too early");
            camera.TickLongPress(Time.unscaledTime + RestaurantCamera.LongPressSeconds + 0.1f);
            camera.TickLongPress(Time.unscaledTime + RestaurantCamera.LongPressSeconds + 0.2f);
            Assert.AreEqual(1, pointer.LongPresses, "exactly once");
        }

        [Test]
        public void Camera_LongPress_CancelledByDrag()
        {
            _rig.MakePlace();
            var camera = _rig.WorldCamera;
            var pointer = new FakePointer();
            camera.Pointer = pointer;
            var e = new UnityEngine.EventSystems.PointerEventData(null) { position = new Vector2(100, 100) };

            camera.OnPointerDown(e);
            camera.OnBeginDrag(e);
            camera.TickLongPress(Time.unscaledTime + 5f);
            Assert.AreEqual(0, pointer.LongPresses);
        }

        [Test]
        public void HudScale_ReferenceHeight_ZoomsOnTallPhones_AndNeverCutsTheDesignWidth()
        {
            Assert.AreEqual(900f, HudScale.ReferenceHeight(2400f / 1080f), 1e-3, "20:9 phone zooms 1.2x");
            Assert.AreEqual(1080f, HudScale.ReferenceHeight(16f / 9f), 1e-3, "16:9 keeps the design size");
            Assert.AreEqual(1080f, HudScale.ReferenceHeight(4f / 3f), 1e-3);
            Assert.GreaterOrEqual(HudScale.ReferenceHeight(2f) * 2f, HudScale.DesignWidth - 1e-2f, "virtual width never below 1920");
        }

        [Test]
        public void Tap_WhenNotActive_OnEmptyFloor_StaysOut()
        {
            var free = _rig.FreeCell();
            _mode.Tap(FurnitureUiRig.CenterOfCell(free.x, free.y));
            Assert.IsFalse(_mode.Active);
        }

        // Quyết định "Cả sàn": không cần mua gì (hay hết Coin) vẫn dời được bếp.
        [Test]
        public void Kitchen_CanBeMoved_WithNothingBought_AndNoCoin()
        {
            _rig.Wallet.TrySpend(new CurrencyAmount(CurrencyType.Coin, _rig.Wallet.Get(CurrencyType.Coin)));
            var kitchen = _rig.Find("kitchen");

            _mode.LongPress(FurnitureUiRig.CenterOf(kitchen));

            Assert.IsTrue(_mode.Active, "holding the kitchen enters place mode with nothing bought");
            Assert.IsTrue(_mode.TryGetSelected(out var selected, out _));
            Assert.AreEqual("kitchen", selected.Def.Id);
            Assert.IsTrue(_mode.BeginDrag(FurnitureUiRig.CenterOf(kitchen)), "and it can be dragged");
            _mode.EndDrag(FurnitureUiRig.CenterOf(kitchen));
            Assert.IsFalse(_mode.Dragging);
        }

        // Review B1: chế độ đặt chặn sinh sự cố như trang Nhân viên (dấu "!" ẩn thì không được phạt Missed).
        [Test]
        public void PlaceMode_BlocksIncidentSpawn_UntilExit()
        {
            var controller = _rig.MakePlace();
            _rig.Service.Incidents.SetPresent(true);
            _rig.Furniture.Buy("plant", place: true);
            controller.BeginPlace("plant");

            _rig.Service.Incidents.Update(200f);
            Assert.IsFalse(_rig.Service.Incidents.Active.HasValue, "no incident while placing");

            controller.Exit();
            _rig.Service.Incidents.Update(0.1f);
            Assert.IsTrue(_rig.Service.Incidents.Active.HasValue, "spawning resumes after Done");
        }

        [Test]
        public void PlaceMode_DisabledWhilePlacing_ReleasesIncidentSpawn()
        {
            var controller = _rig.MakePlace();
            _rig.Service.Incidents.SetPresent(true);
            _rig.Furniture.Buy("plant", place: true);
            controller.BeginPlace("plant");
            FurnitureUiRig.Call(controller, "OnDisable");

            _rig.Service.Incidents.Update(200f);
            _rig.Service.Incidents.Update(0.1f);
            Assert.IsTrue(_rig.Service.Incidents.Active.HasValue);
        }

        // Spec §3: xoay không hợp lệ giữ món nguyên và hiện ô đỏ.
        [Test]
        public void Rotate_Invalid_LeavesPiece_AndMarksPreviewRed()
        {
            Assert.AreEqual(FurnitureStatus.Success, _rig.Furniture.Buy("shelf", place: true).Status);
            var shelf = _rig.Find("shelf");
            Assert.AreEqual(FurnitureStatus.Success, _rig.Furniture.Move(IndexOf(shelf), 0, FurnitureLayout.Size - 1).Status);
            _mode.EnterSelectingNewest("shelf");

            var result = _mode.Rotate();

            Assert.AreEqual(FurnitureStatus.InvalidPlacement, result.Status);
            Assert.AreEqual(0, _rig.Find("shelf").Rotation);
            Assert.IsFalse(_mode.PreviewValid);
        }

        private int IndexOf(PlacedFurniture piece)
        {
            var layout = _rig.Furniture.Layout();
            for (var i = 0; i < layout.Count; i++)
                if (layout[i].Def.Id == piece.Def.Id && layout[i].Index == piece.Index) return i;
            return -1;
        }

        private sealed class FakePointer : RestaurantCamera.IWorldPointer
        {
            public int Drags;
            public int Ends;
            public int LongPresses;
            public void Tap(Vector2 world) { }
            public void LongPress(Vector2 world) => LongPresses++;
            public bool BeginDrag(Vector2 world) => true;
            public void Drag(Vector2 world) => Drags++;
            public void EndDrag(Vector2 world) => Ends++;
        }

        // Review S1: chỉ ngón đã bắt đầu kéo món được dời món; ngón khác bị bỏ qua (không giật món, không kéo camera).
        [Test]
        public void Camera_PieceDrag_OnlyFollowsItsOwnPointer()
        {
            _rig.MakePlace();
            var camera = _rig.WorldCamera;
            var pointer = new FakePointer();
            camera.Pointer = pointer;
            var first = new UnityEngine.EventSystems.PointerEventData(null) { pointerId = 0, pressPosition = Vector2.zero };
            var second = new UnityEngine.EventSystems.PointerEventData(null) { pointerId = 1, delta = new Vector2(30f, 30f) };

            camera.OnBeginDrag(first);
            var center = camera.Center;
            camera.OnDrag(second);
            camera.OnEndDrag(second);
            Assert.AreEqual(0, pointer.Drags, "another finger does not move the piece");
            Assert.AreEqual(0, pointer.Ends);
            Assert.AreEqual(center, camera.Center, "and does not pan the camera");

            camera.OnDrag(first);
            camera.OnEndDrag(first);
            Assert.AreEqual(1, pointer.Drags);
            Assert.AreEqual(1, pointer.Ends);
        }

        // Review S1: hub tắt LobbyHud (Pointer = null) giữa cú kéo thì không ném lỗi.
        [Test]
        public void Camera_PointerRemovedMidDrag_DoesNotThrow()
        {
            _rig.MakePlace();
            var camera = _rig.WorldCamera;
            camera.Pointer = new FakePointer();
            var e = new UnityEngine.EventSystems.PointerEventData(null) { pointerId = 0 };
            camera.OnBeginDrag(e);

            camera.Pointer = null;

            Assert.DoesNotThrow(() => { camera.OnDrag(e); camera.OnEndDrag(e); });
        }

        [Test]
        public void Drag_SnapsToGridCell_AndMarksOccupiedCellInvalid()
        {
            var plant = PlacePlant();
            var free = _rig.FreeCell(skip: 3);
            var occupied = _rig.OccupiedCell();

            Assert.IsTrue(_mode.BeginDrag(FurnitureUiRig.CenterOf(plant)));
            // Lệch trong ô vẫn bám đúng ô.
            _mode.Drag(FurnitureUiRig.CenterOfCell(free.x, free.y) + new Vector2(0.1f, 0.02f));
            Assert.AreEqual(free, _mode.PreviewCell);
            Assert.IsTrue(_mode.PreviewValid);

            _mode.Drag(FurnitureUiRig.CenterOfCell(occupied.x, occupied.y));
            Assert.AreEqual(occupied, _mode.PreviewCell);
            Assert.IsFalse(_mode.PreviewValid, "cell under the kitchen is red");
        }

        [Test]
        public void Drop_OnValidCell_SavesMove()
        {
            var plant = PlacePlant();
            var free = _rig.FreeCell(skip: 5);
            var persists = _rig.Persists;

            _mode.BeginDrag(FurnitureUiRig.CenterOf(plant));
            var result = _mode.EndDrag(FurnitureUiRig.CenterOfCell(free.x, free.y));

            Assert.AreEqual(FurnitureStatus.Success, result.Status);
            var moved = _rig.Find("plant");
            Assert.AreEqual(free, new Vector2Int(moved.Col, moved.Row));
            Assert.AreEqual(persists + 1, _rig.Persists, "saved at once");
            Assert.IsFalse(_mode.Dragging);
            Assert.IsTrue(_mode.HasSelection);
        }

        [Test]
        public void Drop_OnInvalidCell_GoesBackToOldCell_AndSavesNothing()
        {
            var plant = PlacePlant();
            var occupied = _rig.OccupiedCell();
            var persists = _rig.Persists;

            _mode.BeginDrag(FurnitureUiRig.CenterOf(plant));
            var result = _mode.EndDrag(FurnitureUiRig.CenterOfCell(occupied.x, occupied.y));

            Assert.IsNull(result, "nothing was written");
            var after = _rig.Find("plant");
            Assert.AreEqual(new Vector2Int(plant.Col, plant.Row), new Vector2Int(after.Col, after.Row));
            Assert.AreEqual(persists, _rig.Persists);
            Assert.AreEqual(new Vector2Int(plant.Col, plant.Row), _mode.PreviewCell, "preview snaps back");
            Assert.IsTrue(_mode.PreviewValid);
        }

        [Test]
        public void Drop_OutsideTheFloor_LandsClampedOnTheEdge_NeverOffFloor()
        {
            var plant = PlacePlant();
            _mode.BeginDrag(FurnitureUiRig.CenterOf(plant));
            _mode.EndDrag(FurnitureUiRig.CenterOfCell(-3, 20));

            var after = _rig.Find("plant");
            Assert.AreEqual(new Vector2Int(0, FurnitureLayout.Size - 1), new Vector2Int(after.Col, after.Row), "clamped to the nearest floor corner cell");
        }

        [Test]
        public void BeginDrag_OutsideSelectedPiece_ReturnsFalse_SoCameraPansInstead()
        {
            PlacePlant();
            var free = _rig.FreeCell(skip: 4);
            Assert.IsFalse(_mode.BeginDrag(FurnitureUiRig.CenterOfCell(free.x, free.y)));
            Assert.IsFalse(_mode.Dragging);
        }

        [Test]
        public void BeginDrag_WithNothingSelected_ReturnsFalse()
        {
            _mode.Enter();
            Assert.IsFalse(_mode.BeginDrag(FurnitureUiRig.CenterOf(_rig.Find("kitchen"))));
        }

        [Test]
        public void Rotate_TogglesRotation_AndSaves()
        {
            PlacePlant();
            var persists = _rig.Persists;

            Assert.AreEqual(FurnitureStatus.Success, _mode.Rotate().Status);
            Assert.AreEqual(1, _rig.Find("plant").Rotation);
            Assert.AreEqual(persists + 1, _rig.Persists);
            _mode.Rotate();
            Assert.AreEqual(0, _rig.Find("plant").Rotation);
        }

        [Test]
        public void Store_SendsDecorBackToStorage_AndLeavesSelectionEmpty()
        {
            PlacePlant();
            Assert.IsTrue(_mode.CanStore);

            Assert.AreEqual(FurnitureStatus.Success, _mode.Store().Status);
            Assert.AreEqual(0, _rig.Furniture.PlacedCount("plant"));
            Assert.AreEqual(1, _rig.Furniture.StorageCount("plant"));
            Assert.IsFalse(_mode.HasSelection);
            Assert.IsTrue(_mode.Active, "Store keeps place mode, Done leaves it");
        }

        [Test]
        public void Store_IsHiddenForFunctionalPieces_AndDoesNothing()
        {
            PlacePlant();
            _mode.Tap(FurnitureUiRig.CenterOf(_rig.Find("kitchen")));

            Assert.IsFalse(_mode.CanStore);
            Assert.AreEqual(FurnitureStatus.Functional, _mode.Store().Status);
            Assert.IsNotNull(_rig.Find("kitchen"));
        }

        [Test]
        public void FunctionalPieces_CanBeMoved_ButNotOntoOtherPieces()
        {
            PlacePlant();
            var kitchen = _rig.Find("kitchen");
            _mode.Tap(FurnitureUiRig.CenterOf(kitchen));
            Assert.IsTrue(_mode.BeginDrag(FurnitureUiRig.CenterOf(kitchen)));
            _mode.Drag(FurnitureUiRig.CenterOf(_rig.Find("plant")));
            Assert.IsFalse(_mode.PreviewValid);
        }

        [Test]
        public void Exit_ClearsSelection_AndLeavesPlaceMode()
        {
            PlacePlant();
            _mode.Exit();
            Assert.IsFalse(_mode.Active);
            Assert.IsFalse(_mode.HasSelection);
        }

        [Test]
        public void EnterSelectingNewest_SelectsTheLastPieceOfThatKind()
        {
            _rig.Furniture.Buy("plant", place: true);
            _rig.Furniture.Buy("plant", place: true);

            _mode.EnterSelectingNewest("plant");

            Assert.IsTrue(_mode.TryGetSelected(out var piece, out _));
            Assert.AreEqual(1, piece.Index, "the second plant");
        }

        [Test]
        public void EnterSelectingNewest_WithNoPieceOfThatKind_SelectsNothing()
        {
            _mode.EnterSelectingNewest("shelf");
            Assert.IsTrue(_mode.Active);
            Assert.IsFalse(_mode.HasSelection);
        }

        [Test]
        public void Controller_BeginPlace_ShowsBuildRowAndGrid_HidesIncidentBang_ThenExitRestores()
        {
            var controller = _rig.MakePlace();
            _rig.Furniture.Buy("plant", place: true);
            Assert.IsFalse(_rig.BuildRow.activeSelf, "the build row starts hidden");
            Assert.IsFalse(_rig.Grid.activeSelf, "the grid starts hidden");

            controller.BeginPlace("plant");

            Assert.IsTrue(controller.Active);
            Assert.IsTrue(_rig.BuildRow.activeSelf, "the bottom row shows");
            Assert.IsTrue(_rig.Grid.activeSelf, "the grid shows");
            Assert.IsTrue(_rig.View.IncidentHidden, "the '!' is hidden");
            Assert.IsFalse(_rig.HudInfoBar.activeSelf, "InfoBar is replaced");
            Assert.IsTrue(_rig.PlaceInfo.activeSelf, "the decor bar shows");

            controller.Exit();

            Assert.IsFalse(controller.Active);
            Assert.IsFalse(_rig.BuildRow.activeSelf);
            Assert.IsFalse(_rig.Grid.activeSelf);
            Assert.IsFalse(_rig.View.IncidentHidden);
            Assert.IsTrue(_rig.HudInfoBar.activeSelf);
            Assert.IsFalse(_rig.PlaceInfo.activeSelf);
        }

        [Test]
        public void Controller_Disabled_LeavesPlaceMode()
        {
            var controller = _rig.MakePlace();
            _rig.Furniture.Buy("plant", place: true);
            controller.BeginPlace("plant");

            FurnitureUiRig.Call(controller, "OnDisable");

            Assert.IsFalse(_rig.BuildRow.activeSelf, "another page opening ends place mode and restores the HUD");
            Assert.IsFalse(_rig.View.IncidentHidden);
        }

        [Test]
        public void Controller_ResetSaveData_LeavesPlaceMode_AndFurnitureBackToDefault()
        {
            var controller = _rig.MakePlace();
            _rig.Furniture.Buy("plant", place: true);
            controller.BeginPlace("plant");

            _rig.Save.Furniture = new FurnitureState();
            _rig.Service.ResetRuntime();

            Assert.IsFalse(controller.Active);
            Assert.AreEqual(0, _rig.Furniture.OwnedCount("plant"));
            Assert.AreEqual(0, _rig.Furniture.PlacedCount("plant"));
            Assert.IsFalse(_rig.BuildRow.activeSelf);
        }

        [Test]
        public void Controller_HidesStoreButton_ForFunctionalPiece()
        {
            var controller = _rig.MakePlace();
            _rig.Furniture.Buy("plant", place: true);
            controller.BeginPlace("plant");
            var store = (UnityEngine.UI.Button)new UnityEditor.SerializedObject(controller).FindProperty("_storeButton").objectReferenceValue;
            Assert.IsTrue(store.gameObject.activeSelf);

            controller.Tap(FurnitureUiRig.CenterOf(_rig.Find("kitchen")));

            Assert.IsFalse(store.gameObject.activeSelf, "Cất kho is hidden for functional pieces");
        }
    }
}
