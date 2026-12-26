using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using static BunDauPeo.EditorTools.GachaSceneBuilder;

namespace BunDauPeo.EditorTools
{
    // Phần chơi của quán mới (kế hoạch Quán Task 8-11): chế độ Xây, tầng 2, mèo và bong bóng, câu cá, bán cá, mèo khách, màn truyện, viền độ hiếm của thẻ Item.
    public static partial class CafeBuilder
    {
        private const string BuildLayerName = "CafeBuildLayer";
        // Dấu chân lớn nhất: công trình 4×4.
        private const int OverlayCells = BuildingDefinition.Size * BuildingDefinition.Size;
        private const float GuestScale = 0.16f;

        private static readonly Color BarBrown = new(0.23f, 0.165f, 0.11f, 0.93f);
        private static readonly Color OkGreen = new(0.79f, 0.97f, 0.83f, 1f);
        private static readonly Color CancelPink = new(1f, 0.83f, 0.81f, 1f);
        private static readonly Color SpeakerGold = new(1f, 0.886f, 0.604f, 1f);
        private static readonly Color GridInk = new(0.25f, 0.4f, 0.16f, 0.9f);

        // ---------- thế giới: tầng 2, đồ trang trí, lưới, mèo ----------

        // Phòng tầng 2 dùng chung sàn và tường; nền tối che sân, thang riêng và ba ô chân thang cấm đặt.
        private static GameObject BuildSecondFloor(Transform world)
        {
            var o = CafeLayout.FloorOrigin;
            var group = Group(world, "SecondFloor");
            var back = Put(group, "Floor2Back", Art("BarFill"), CenterOf(new RectInt(o.x, o.y, CafeLayout.FloorSize, CafeLayout.FloorSize)), CafeSorting.Ground + 2, 800f);
            back.color = new Color(0.3f, 0.24f, 0.2f, 1f);
            BuildStairs(group, "Floor2Stairs");
            var foot = CafeLayout.StairsFoot;
            var cells = new RectInt(o.x + foot.x, o.y + foot.y, foot.width, foot.height);
            var stripes = Art("StairsFoot");
            Put(group, "StairsFoot", stripes, CafeSorting.SpriteCenter(cells, stripes), CafeSorting.Ground + 6);
            group.gameObject.SetActive(false);
            return group.gameObject;
        }

        private static void BuildStairs(Transform parent, string name)
        {
            var stairs = CafeLayout.Stairs;
            var o = CafeLayout.FloorOrigin;
            for (var i = 0; i < stairs.height; i++)
                Piece(parent, $"{name}{i + 1}", $"Stairs{i + 1}", new RectInt(o.x + stairs.x, o.y + stairs.y + i, stairs.width, 1),
                    new Vector2(o.x + stairs.x + stairs.width * 0.5f, o.y + stairs.y + i + 0.5f));
        }

        private static DecorLayer BuildDecor(Transform world)
        {
            var group = Group(world, "Decor");
            // Mẫu cũng là hình của món chưa có tranh.
            var template = Put(group, "DecorPiece", Art("Decor_towel_tray"), Vector2.zero, 0);
            template.gameObject.SetActive(false);
            var layer = group.gameObject.AddComponent<DecorLayer>();
            Set(layer, ("_template", template));
            return layer;
        }

        private static BuildOverlay BuildGrid(Transform world, CafeSkin skin)
        {
            var root = Group(world, "BuildOverlay");
            var order = CafeSorting.Ground + 7;
            const int size = CafeLayout.YardSize;
            var o = CafeLayout.FloorOrigin;
            GameObject Area(string name, Sprite mask, Vector2 center, float maskScale, int cells)
            {
                var group = Group(root, name);
                var clip = new GameObject("GridMask").AddComponent<SpriteMask>();
                clip.transform.SetParent(group, false);
                clip.transform.position = center;
                clip.transform.localScale = Vector3.one * maskScale;
                clip.sprite = mask;
                // Lẻ ô ngang (như nền cỏ) để nét thoi khớp ô lưới của sân; số ô của sàn chẵn nửa đơn vị nên cũng lẻ.
                var grid = Put(group, "GridCells", Art("GridCell"), center, order);
                grid.drawMode = SpriteDrawMode.Tiled;
                grid.size = new Vector2(cells + 1, cells * 0.5f);
                grid.color = GridInk;
                grid.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                return group.gameObject;
            }

            var yard = Area("YardGrid", Art("YardArea"), CafeLayout.ToWorld(size * 0.5f, size * 0.5f), YardScale, size);
            var floorCells = new RectInt(o.x, o.y, CafeLayout.FloorSize, CafeLayout.FloorSize);
            var floor = Area("FloorGrid", skin.Floor, CenterOf(floorCells), 1f, CafeLayout.FloorSize);
            // Vùng đỏ: vành cấm quanh quán (ảnh nửa cỡ) và lối khách.
            Put(yard.transform, "KeepOutRing", Art("KeepOutRing"), CenterOf(floorCells), order + 1, 2f);
            Put(yard.transform, "KeepOutLane", Art("GuestLane"), CenterOf(CafeLayout.GuestLane), order + 1).color = new Color(1f, 0.3f, 0.25f, 0.75f);

            var tints = Group(root, "HeldCells");
            var views = new SpriteRenderer[OverlayCells];
            for (var i = 0; i < views.Length; i++)
            {
                views[i] = Put(tints, $"HeldCell{i}", Art("CellTint"), Vector2.zero, order + 2);
                views[i].gameObject.SetActive(false);
            }

            var ring = Put(tints, "SelectRing", Art("SelectRing"), Vector2.zero, order + 3);
            ring.gameObject.SetActive(false);
            var overlay = root.gameObject.AddComponent<BuildOverlay>();
            Set(overlay, ("_yardParts", yard), ("_floorParts", floor), ("_ring", ring));
            ProjectSetup.Apply(overlay, so => ProjectSetup.SetObjects(so.FindProperty("_cells"), views));
            root.gameObject.SetActive(false);
            return overlay;
        }

        private static CafeCrowd BuildCrowd(Transform world, CafeConfig config, Transform fixtures)
        {
            var actors = Group(world, "Actors");
            CustomerView Cat(string name, bool active, float bubbleY = 1.12f)
            {
                var root = RestaurantSceneBuilder.BuildPerson(name, actors, ActorSize);
                // Bong bóng xếp ở gốc chứ không theo con mèo: đồ đứng trước không che được chữ.
                var bubble = Put(root, "Bubble", Art("BubbleDish"), new Vector2(0f, bubbleY), 0, 0.7f);
                var group = bubble.gameObject.AddComponent<SortingGroup>();
                group.sortAtRoot = true;
                group.sortingOrder = CustomerView.BubbleOrder;
                var dish = Put(bubble.transform, "BubbleIcon", config.Dishes[0].Image, new Vector2(0f, 0.06f), 1, 0.15f);
                bubble.gameObject.SetActive(false);
                var view = root.gameObject.AddComponent<CustomerView>();
                Set(view, ("_group", root.GetComponent<SortingGroup>()), ("_figure", root.Find("Figure")), ("_body", root.Find("Figure/Body").GetComponent<SpriteRenderer>()),
                    ("_bubble", bubble), ("_dish", dish), ("_dishBubble", Art("BubbleDish")), ("_noDishBubble", Art("BubbleNoDish")), ("_lostBubble", Art("BubbleLost")),
                    ("_markBubble", Art("BubbleMark")));
                root.gameObject.SetActive(active);
                return view;
            }

            var customers = Enumerable.Range(0, config.MaxCustomers).Select(i => Cat($"Customer{i}", false)).ToArray();
            var cashier = Cat("Cashier", true);
            var foot = CafeLayout.FloorToWorld(CafeLayout.CashierCell);
            cashier.transform.position = foot;
            cashier.GetComponent<SortingGroup>().sortingOrder = CafeSorting.OrderOf(foot);
            var guests = config.Guests.Select((guest, i) =>
            {
                var height = guest.Portrait.bounds.size.y * GuestScale;
                var view = Cat($"Guest{i}", false, height + 0.32f);
                var body = view.transform.Find("Figure/Body");
                body.GetComponent<SpriteRenderer>().sprite = guest.Portrait;
                body.localScale = Vector3.one * GuestScale;
                body.localPosition = new Vector3(0f, height * 0.5f, 0f);
                return view;
            }).ToArray();

            var crowd = actors.gameObject.AddComponent<CafeCrowd>();
            Set(crowd, ("_cashier", cashier));
            ProjectSetup.Apply(crowd, so =>
            {
                ProjectSetup.SetObjects(so.FindProperty("_customers"), customers);
                ProjectSetup.SetObjects(so.FindProperty("_guests"), guests);
                ProjectSetup.SetObjects(so.FindProperty("_cats"), new[] { "Cat_Mush", "Cat_Bunny", "Cat_Cow", "Cat_Siamese" }.Select(RestaurantSceneBuilder.Art).ToArray());
                var covers = so.FindProperty("_fixed");
                var pieces = fixtures.GetComponentsInChildren<SpriteRenderer>(true);
                covers.arraySize = pieces.Length;
                for (var i = 0; i < pieces.Length; i++)
                {
                    covers.GetArrayElementAtIndex(i).FindPropertyRelative("Renderer").objectReferenceValue = pieces[i];
                    covers.GetArrayElementAtIndex(i).FindPropertyRelative("Owner").intValue = OwnerOf(pieces[i].name);
                }
            });
            return crowd;
        }

        // Bàn thứ mấy ("Table3Back" → 3), quầy, hay đồ không của ai (thang).
        internal static int OwnerOf(string fixture)
        {
            if (fixture.StartsWith("Counter")) return CoverFade.CounterOwner;
            var table = new string(fixture.SkipWhile(c => !char.IsDigit(c)).TakeWhile(char.IsDigit).ToArray());
            return fixture.StartsWith("Table") ? int.Parse(table) : CoverFade.NoOwner;
        }

        // ---------- chế độ Xây và nút tầng ----------

        private static RectTransform BuildBuildLayer(RectTransform hud, Transform canvas, CafeCamera camera, out FloorSwitch floors, out BuildBar bar)
        {
            var layer = NewRect(BuildLayerName, hud);
            Stretch(layer);
            layer.SetSiblingIndex(hud.Find("LobbyHud").GetSiblingIndex() + 1);
            bar = BuildBuildBar(layer, canvas, camera);
            floors = BuildFloors(layer, canvas.GetComponentInChildren<HubNav>(true));
            layer.gameObject.SetActive(false);
            return layer;
        }

        private static FloorSwitch BuildFloors(RectTransform layer, HubNav hub)
        {
            var (view, root, box, dim) = Popup<FloorSwitch>("UnlockFloorBox_PH_760x340", 760, 340);
            var holder = (RectTransform)view.transform;
            holder.SetParent(layer, false);
            Button Floor(string name, string key, float y)
            {
                var button = Localized(Action(holder, name, Color.white, 16, y, 96, 64).Button, key);
                button.GetComponentInChildren<Text>().color = Ink;
                button.gameObject.AddComponent<UiArtKeepTint>();
                return button;
            }

            // Dưới khung avatar, trên bảng Hot hôm nay.
            var second = Floor("FloorButton2_PH_96x64", "cafe.floor_2", 144);
            var first = Floor("FloorButton1_PH_96x64", "cafe.floor_1", 212);
            var yard = Floor("FloorButtonYard_PH_96x64", "cafe.floor_yard", 280);
            // Hộp mở tầng nằm trên các nút.
            root.SetAsLastSibling();
            Label(box, "TitleText", "cafe.floor_ask", 42, TextAnchor.MiddleCenter, Ink, 40, 24, 680, 64);
            Label(box, "BodyText", "cafe.floor_body", 28, TextAnchor.MiddleCenter, Soft, 40, 92, 680, 60);
            var later = Localized(Action(box, "UnlockLater_PH_300x100", Grey, 60, 208, 300, 100).Button, "cafe.floor_later");
            var (unlock, label) = Action(box, "UnlockButton_PH_300x100", Orange, 400, 208, 300, 100);
            var message = Line(box, "MessageText", 24, TextAnchor.MiddleCenter, Red, 40, 158, 680, 42);
            Set(view, ("_secondFloor", second), ("_firstFloor", first), ("_yard", yard), ("_unlockRoot", root.gameObject), ("_unlockButton", unlock), ("_unlockLabel", label),
                ("_message", message), ("_hub", hub));
            ProjectSetup.Apply(view, so => ProjectSetup.SetObjects(so.FindProperty("_closeButtons"), new UnityEngine.Object[] { dim, later }));
            return view;
        }

        private static BuildBar BuildBuildBar(RectTransform layer, Transform canvas, CafeCamera camera)
        {
            var holder = NewRect("BuildBar", layer);
            Stretch(holder);
            var root = NewRect("BuildBarRoot", holder);
            Stretch(root);
            var done = Localized(Action(root, "BuildDone_PH_260x80", Orange, 16, 16, 260, 80).Button, "cafe.build_done");

            var back = NewRect("BuildList_PH_1920x270", root);
            back.anchorMin = Vector2.zero;
            back.anchorMax = new Vector2(1f, 0f);
            back.pivot = BottomCenter;
            back.sizeDelta = new Vector2(0f, 270f);
            AddImage(back, null, BarBrown, raycast: true);
            var tabs = new[] { ("BuildTabBuildings_PH_252x60", "cafe.tab_buildings"), ("BuildTabYard_PH_252x60", "cafe.tab_yard"), ("BuildTabIndoor_PH_252x60", "cafe.tab_indoor") }
                .Select((tab, i) =>
                {
                    var button = Localized(Action(back, tab.Item1, Color.white, 24 + i * 264, 12, 252, 60).Button, tab.Item2);
                    button.GetComponentInChildren<Text>().color = Ink;
                    button.gameObject.AddComponent<UiArtKeepTint>();
                    return button;
                }).ToArray();

            var viewport = NewRect("CardScroll", back);
            Stretch(viewport);
            viewport.offsetMin = new Vector2(0f, 10f);
            viewport.offsetMax = new Vector2(0f, -80f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var list = NewRect("CardList", viewport);
            list.anchorMin = Vector2.zero;
            list.anchorMax = new Vector2(0f, 1f);
            list.pivot = new Vector2(0f, 0.5f);
            list.sizeDelta = Vector2.zero;
            var layout = Layout<HorizontalLayoutGroup>(list, 16);
            layout.padding = new RectOffset(24, 24, 4, 4);
            layout.childControlWidth = layout.childControlHeight = false;
            list.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = list;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            ConfigureScroll(scroll);

            var (cardButton, frame, card) = Tile(list, "BuildCard_PH_360x172", 0, 0, 360, 172);
            var cardView = cardButton.gameObject.AddComponent<BuildCardView>();
            Set(cardView, ("_button", cardButton), ("_frame", frame), ("_icon", Picture(card, 8, 20, 120, 120)),
                ("_name", Line(card, "CardName", 28, TextAnchor.MiddleLeft, Ink, 140, 22, 200, 64)), ("_info", Line(card, "CardInfo", 24, TextAnchor.MiddleLeft, Soft, 140, 90, 200, 48)));
            cardButton.gameObject.SetActive(false);
            var buyMore = Localized(Action(list, "BuyMore_PH_360x172", Soft, 0, 0, 360, 172).Button, "cafe.buy_more");
            var empty = Label(back, "EmptyText", "cafe.build_empty", 32, TextAnchor.MiddleLeft, Cream, 40, 130, 1200, 80);

            var controls = NewRect("BuildControls", root);
            Place(controls, Center, BottomCenter, Vector2.zero, new Vector2(470, 84));
            var row = Layout<HorizontalLayoutGroup>(controls, 12);
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = false;
            Button Icon(string name, string art, Color color)
            {
                var button = Action(controls, name, color, 0, 0, 72, 72).Button;
                Remove(button.GetComponentInChildren<Text>().gameObject);
                var icon = Picture((RectTransform)button.transform, 8, 8, 56, 56);
                icon.name = "Icon";
                icon.sprite = Art(art);
                return button;
            }

            var ok = Icon("BuildOk_PH_72x72", "CheckIcon", OkGreen);
            var cancel = Icon("BuildCancel_PH_72x72", "CrossIcon", CancelPink);
            var rotate = Localized(Action(controls, "BuildRotate_PH_120x68", Orange, 0, 0, 120, 68).Button, "cafe.rotate");
            var store = Localized(Action(controls, "BuildStore_PH_132x68", Grey, 0, 0, 132, 68).Button, "cafe.store");
            controls.gameObject.SetActive(false);

            var ask = NewRect("BuildAskPanel", root);
            Stretch(ask);
            AddImage(ask, null, Dim, raycast: true);
            var askBox = NewRect("BuildAskBox_PH_860x380", ask);
            Place(askBox, Center, Center, Vector2.zero, new Vector2(860, 380));
            AddImage(askBox, _sprite, Cream, raycast: true);
            var askText = Line(askBox, "AskText", 34, TextAnchor.MiddleCenter, Ink, 40, 36, 780, 170);
            var yes = Localized(Action(askBox, "AskYes_PH_300x100", Orange, 110, 240, 300, 100).Button, "cafe.build_yes");
            var no = Localized(Action(askBox, "AskNo_PH_300x100", Grey, 450, 240, 300, 100).Button, "cafe.no");
            ask.gameObject.SetActive(false);
            var message = NewText("MessageText", root, _font, "", 30, TextAnchor.MiddleCenter, Cream);
            Place(message.rectTransform, BottomCenter, BottomCenter, new Vector2(0f, 282f), new Vector2(1100, 48));
            Fit(message, 14);
            message.gameObject.AddComponent<Outline>().effectColor = Ink;
            root.gameObject.SetActive(false);

            var view = holder.gameObject.AddComponent<BuildBar>();
            Set(view, ("_root", root.gameObject), ("_doneButton", done), ("_cardList", list), ("_cardTemplate", cardView), ("_buyMore", buyMore), ("_empty", empty.gameObject),
                ("_controls", controls), ("_okButton", ok), ("_cancelButton", cancel), ("_rotateButton", rotate), ("_storeButton", store), ("_askPanel", ask.gameObject),
                ("_askText", askText), ("_askYes", yes), ("_askNo", no), ("_message", message), ("_shop", canvas.GetComponentInChildren<FurnitureShopPanel>(true)), ("_camera", camera));
            var all = canvas.GetComponentsInChildren<Transform>(true);
            ProjectSetup.Apply(view, so =>
            {
                ProjectSetup.SetObjects(so.FindProperty("_tabs"), tabs);
                // Cùng bốn cụm HUD mà chế độ xếp đồ cũ làm mờ.
                ProjectSetup.SetObjects(so.FindProperty("_hud"), new[] { "LobbyHud", "ResourceBar_PH_700x76", "AlertBtn_PH_110x100", "NavBar_PH_1920x120" }
                    .Select(name => all.Single(t => t.name == name).GetComponent<CanvasGroup>()).ToArray());
            });
            return view;
        }

        private static T Layout<T>(RectTransform rect, float spacing) where T : HorizontalOrVerticalLayoutGroup
        {
            var layout = rect.gameObject.AddComponent<T>();
            layout.spacing = spacing;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            return layout;
        }

        private static GameObject Dot(Button button, string name)
        {
            var dot = NewRect(name, button.transform);
            Place(dot, Vector2.one, Vector2.one, new Vector2(-6, -6), new Vector2(24, 24));
            AddImage(dot, _knob, NavBarBuilder.NotifyDotColor, raycast: false).type = Image.Type.Simple;
            dot.gameObject.SetActive(false);
            return dot.gameObject;
        }

        // ---------- Ao cá ----------

        // Hàng nút Thu, Câu, Bán cá: công trình khác chỉ còn nút Thu rộng 460 ở giữa.
        private static (Button Fish, Text Label, Button Sell) BuildPondButtons(RectTransform row)
        {
            var (fish, label) = Action(row, "FishButton_PH_220x100", Green, 0, 0, 220, 100);
            Width(fish, 220, 220);
            var sell = Localized(Action(row, "FishSellButton_PH_208x100", Orange, 0, 0, 208, 100).Button, "cafe.fish_sell");
            Width(sell, 208, 208);
            return (fish, label, sell);
        }

        private static RectTransform ButtonRow(RectTransform parent, float x, float y, float width, float height)
        {
            var row = NewRect("PondRow", parent);
            Place(row, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(width, height));
            var layout = Layout<HorizontalLayoutGroup>(row, 10);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = true;
            return row;
        }

        private static void Width(Component target, float min, float preferred)
        {
            var element = target.gameObject.AddComponent<LayoutElement>();
            element.minWidth = min;
            element.preferredWidth = preferred;
        }

        // Màn kín, trên cả thanh dưới. Ảnh nền là chính gốc màn nên chạm đâu cũng tới view.
        private static (T View, RectTransform Root) FullScreen<T>(string background) where T : MonoBehaviour
        {
            var holder = (RectTransform)new GameObject(typeof(T).Name, typeof(RectTransform)).transform;
            Stretch(holder);
            var root = NewRect(typeof(T).Name + "Root", holder);
            Stretch(root);
            AddImage(root, Art(background), Color.white, raycast: true).type = Image.Type.Simple;
            root.gameObject.AddComponent<UiArtKeepTint>();
            NavBarBuilder.OverBar(root);
            // Dựng ngoài Canvas nên setter của Canvas bỏ qua overrideSorting: ghi thẳng ô đã lưu.
            ProjectSetup.Apply(root.GetComponent<Canvas>(), so =>
            {
                so.FindProperty("m_OverrideSorting").boolValue = true;
                so.FindProperty("m_SortingOrder").intValue = 10;
            });
            root.gameObject.SetActive(false);
            return (holder.gameObject.AddComponent<T>(), root);
        }

        private static GameObject BuildFishingScreen()
        {
            var (view, root) = FullScreen<FishingScreen>("PondBackground");
            var play = NewRect("PlayPanel", root);
            Place(play, Center, Center, Vector2.zero, new Vector2(1920, 1080));
            var cat = Picture(play, 280, 330, 640, 560);
            cat.name = "FishingCat_PH_640x560";
            cat.sprite = Art("FishingCat");
            var turnsBack = Box(play, "TurnsBack_PH_300x76", Cream, 40, 32, 300, 76, false);
            var turns = Line(turnsBack, "TurnsText", 32, TextAnchor.MiddleCenter, Ink, 10, 0, 280, 76);
            var giveUp = Localized(Action(play, "GiveUp_PH_200x76", Grey, 1680, 32, 200, 76).Button, "cafe.fish_give_up");
            var hint = Box(play, "FishHint_PH_600x80", BarBrown, 660, 960, 600, 80, false);
            Label(hint, "HintText", "cafe.fish_hold", 30, TextAnchor.MiddleCenter, Color.white, 10, 0, 580, 80);

            var frame = Box(play, "FishTrack_PH_128x740", Color.white, 1400, 180, 128, 740, false);
            var track = Box(frame, "Track", new Color(0.14f, 0.27f, 0.35f, 1f), 8, 8, 112, 724, false);
            var zone = NewRect("FishZone_PH_104x220", track);
            zone.anchorMin = new Vector2(0f, 0.35f);
            zone.anchorMax = new Vector2(1f, 0.65f);
            zone.offsetMin = zone.offsetMax = Vector2.zero;
            AddImage(zone, _sprite, new Color(0.31f, 0.82f, 0.42f, 1f), raycast: false);
            var fish = NewRect("FishShadow_PH_128x72", track);
            Place(fish, Center, Center, Vector2.zero, new Vector2(96, 54));
            AddImage(fish, Art("FishShadow"), Color.white, raycast: false).type = Image.Type.Simple;
            var progress = Bar(play, "FishProgress", new Color(1f, 0.82f, 0.235f, 1f), 1568, 180, 48, 740);
            progress.fillMethod = Image.FillMethod.Vertical;

            var result = NewRect("ResultPanel", root);
            Place(result, Center, Center, Vector2.zero, new Vector2(1920, 1080));
            var resultFrame = Box(result, "FishResult_PH_760x700", Color.white, 580, 180, 760, 700, true);
            resultFrame.gameObject.AddComponent<UiArtKeepTint>();
            var card = Box(resultFrame, "Card", Cream, 12, 12, 736, 676, false);
            var title = Line(card, "ResultTitle", 52, TextAnchor.MiddleCenter, Orange, 20, 20, 696, 80);
            var picture = Picture(card, 218, 104, 300, 270);
            picture.name = "ResultPicture";
            var name = Line(card, "ResultName", 40, TextAnchor.MiddleCenter, Ink, 20, 380, 696, 64);
            var rarity = Box(card, "RarityTag_PH_320x48", Color.white, 208, 452, 320, 48, false);
            rarity.gameObject.AddComponent<UiArtKeepTint>();
            var rarityText = Line(rarity, "RarityText", 28, TextAnchor.MiddleCenter, Color.white, 0, 0, 320, 48);
            var back = Localized(Action(card, "FishBack_PH_300x96", Grey, 48, 552, 300, 96).Button, "cafe.fish_back");
            var (again, againLabel) = Action(card, "FishAgain_PH_300x96", Orange, 388, 552, 300, 96);
            result.gameObject.SetActive(false);
            Set(view, ("_root", root.gameObject), ("_playPanel", play.gameObject), ("_turnsText", turns), ("_giveUpButton", giveUp), ("_zone", zone), ("_fishMark", fish),
                ("_progress", progress), ("_resultPanel", result.gameObject), ("_resultFrame", resultFrame.GetComponent<Image>()), ("_resultTitle", title), ("_resultPicture", picture),
                ("_resultName", name), ("_rarityBack", rarity.GetComponent<Image>()), ("_rarityText", rarityText), ("_backButton", back), ("_againButton", again), ("_againLabel", againLabel));
            return view.gameObject;
        }

        private static GameObject BuildFishSellPopup()
        {
            var (view, root, box, dim) = Popup<FishSellPopup>("FishSellBox_PH_1240x840", 1240, 840);
            Label(box, "TitleText", "cafe.fish_sell", 46, TextAnchor.MiddleLeft, Orange, 50, 20, 900, 68);
            var close = Close(box, 1240);
            var next = Line(box, "NextLine", 28, TextAnchor.MiddleLeft, Soft, 50, 92, 1100, 44);
            var viewport = NewRect("FishScroll", box);
            Place(viewport, TopLeft, TopLeft, new Vector2(40, -164), new Vector2(1160, 604));
            viewport.gameObject.AddComponent<RectMask2D>();
            var list = NewRect("FishList", viewport);
            list.anchorMin = new Vector2(0f, 1f);
            list.anchorMax = Vector2.one;
            list.pivot = new Vector2(0.5f, 1f);
            list.sizeDelta = Vector2.zero;
            var layout = Layout<VerticalLayoutGroup>(list, 12);
            layout.childControlWidth = layout.childControlHeight = false;
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = list;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            ConfigureScroll(scroll);

            var row = Box(list, "FishRow_PH_1160x100", Card, 0, 0, 1160, 100, false);
            row.gameObject.AddComponent<UiArtKeepTint>();
            var stripe = Box(row, "RarityStripe", Color.white, 0, 0, 14, 100, false).GetComponent<Image>();
            stripe.gameObject.AddComponent<UiArtKeepTint>();
            stripe.sprite = Art("BarFill");
            stripe.type = Image.Type.Simple;
            var icon = Picture(row, 28, 8, 84, 84);
            var rowView = row.gameObject.AddComponent<FishSellRowView>();
            var sell = Localized(Action(row, "SellButton_PH_180x76", Orange, 964, 12, 180, 76).Button, "cafe.fish_sell_go");
            Set(rowView, ("_back", row.GetComponent<Image>()), ("_stripe", stripe), ("_icon", icon), ("_name", Line(row, "FishName", 30, TextAnchor.MiddleLeft, Ink, 130, 6, 250, 50)),
                ("_rarity", Line(row, "Rarity", 22, TextAnchor.MiddleLeft, Soft, 130, 56, 250, 36)), ("_count", Line(row, "Count", 28, TextAnchor.MiddleLeft, Ink, 390, 0, 130, 100)),
                ("_price", Line(row, "Price", 28, TextAnchor.MiddleLeft, Orange, 530, 0, 420, 100)), ("_sellButton", sell));
            row.gameObject.SetActive(false);
            var message = Line(box, "MessageText", 28, TextAnchor.MiddleCenter, Red, 40, 778, 1160, 48);
            Set(view, ("_root", root.gameObject), ("_nextLine", next), ("_list", list), ("_rowTemplate", rowView), ("_message", message));
            ProjectSetup.Apply(view, so => ProjectSetup.SetObjects(so.FindProperty("_closeButtons"), new UnityEngine.Object[] { dim, close }));
            return view.gameObject;
        }

        // ---------- mèo khách ----------

        private static GameObject BuildGuestPopup()
        {
            var (view, root, box, dim) = Popup<GuestQuestPopup>("GuestQuestBox_PH_1480x780", 1480, 780);
            // Hộp là viền (vàng đậm ở nhiệm vụ ẩn), thẻ kem nằm trong.
            var frame = box.GetComponent<Image>();
            box.gameObject.AddComponent<UiArtKeepTint>();
            Box(box, "Card", Cream, 8, 8, 1464, 764, false);
            var portraitBack = Box(box, "PortraitBack_PH_480x680", Color.white, 40, 50, 480, 680, false).GetComponent<Image>();
            portraitBack.gameObject.AddComponent<UiArtKeepTint>();
            var portrait = Picture((RectTransform)portraitBack.transform, 20, 10, 440, 600);
            portrait.name = "GuestPortrait";
            var name = Line((RectTransform)portraitBack.transform, "GuestName", 36, TextAnchor.MiddleCenter, Ink, 10, 614, 460, 60);
            var title = Line(box, "TitleText", 40, TextAnchor.MiddleLeft, Orange, 570, 36, 790, 64);
            var close = Close(box, 1480);
            var line = Line(box, "GuestLine", 28, TextAnchor.UpperLeft, Ink, 570, 108, 860, 88);

            var needs = NewRect("Needs", box);
            Place(needs, TopLeft, TopLeft, new Vector2(570, -204), new Vector2(860, 192));
            var layout = Layout<VerticalLayoutGroup>(needs, 8);
            layout.childControlHeight = layout.childControlWidth = layout.childForceExpandWidth = true;
            var needRows = Enumerable.Range(0, 3).Select(_ =>
            {
                var row = Box(needs, "NeedRow_PH_860x84", Card, 0, 0, 860, 84, false);
                var element = row.gameObject.AddComponent<LayoutElement>();
                element.minHeight = 56;
                element.preferredHeight = 84;
                var icon = Picture(row, 0, 0, 60, 60);
                icon.name = "NeedIcon";
                Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16, 0), new Vector2(52, 52));
                var label = Tall(row, "NeedLabel", TextAnchor.MiddleLeft, 88, 480);
                return (row.gameObject, icon, label, Value: Tall(row, "NeedValue", TextAnchor.MiddleRight, 600, 240));
            }).ToArray();
            var battle = Box(box, "BattleCard_PH_860x180", Card, 570, 210, 860, 180, false);
            var battleText = Line(battle, "BattleText", 30, TextAnchor.MiddleLeft, Ink, 24, 8, 812, 164);

            var rewardTitle = Label(box, "RewardTitle", "cafe.quest_reward", 30, TextAnchor.MiddleLeft, Soft, 570, 404, 860, 46);
            var chips = NewRect("Rewards", box);
            Place(chips, TopLeft, TopLeft, new Vector2(570, -456), new Vector2(860, 124));
            var chipRow = Layout<HorizontalLayoutGroup>(chips, 16);
            chipRow.childControlWidth = chipRow.childControlHeight = false;
            var rewards = Enumerable.Range(0, 4).Select(_ =>
            {
                var chip = Box(chips, "RewardChip_PH_164x124", Card, 0, 0, 164, 124, false);
                var icon = Picture(chip, 50, 8, 64, 64);
                icon.name = "RewardIcon";
                return (chip.gameObject, icon, Text: Line(chip, "RewardText", 24, TextAnchor.MiddleCenter, Ink, 6, 72, 152, 48));
            }).ToArray();
            var message = Line(box, "MessageText", 26, TextAnchor.MiddleCenter, Red, 570, 584, 860, 42);
            var replay = Localized(Action(box, "ReplayStory_PH_400x100", Grey, 570, 632, 400, 100).Button, "cafe.quest_replay");
            var (main, mainLabel) = Action(box, "QuestMain_PH_420x100", Orange, 1010, 632, 420, 100);
            Set(view, ("_root", root.gameObject), ("_frame", frame), ("_portraitBack", portraitBack), ("_portrait", portrait), ("_name", name), ("_title", title), ("_line", line),
                ("_battleCard", battle.gameObject), ("_battleText", battleText), ("_rewardTitle", rewardTitle.gameObject), ("_replayButton", replay), ("_mainButton", main),
                ("_mainLabel", mainLabel), ("_message", message));
            ProjectSetup.Apply(view, so =>
            {
                ProjectSetup.SetObjects(so.FindProperty("_closeButtons"), new UnityEngine.Object[] { dim, close });
                var needArray = so.FindProperty("_needs");
                needArray.arraySize = needRows.Length;
                for (var i = 0; i < needRows.Length; i++)
                    Fill(needArray.GetArrayElementAtIndex(i), ("Root", needRows[i].gameObject), ("Icon", needRows[i].icon), ("Label", needRows[i].label), ("Value", needRows[i].Value));
                var rewardArray = so.FindProperty("_rewards");
                rewardArray.arraySize = rewards.Length;
                for (var i = 0; i < rewards.Length; i++)
                    Fill(rewardArray.GetArrayElementAtIndex(i), ("Root", rewards[i].gameObject), ("Icon", rewards[i].icon), ("Text", rewards[i].Text));
            });
            return view.gameObject;
        }

        // Chữ cao theo dòng cha (dòng co lại khi có nhiều dòng).
        private static Text Tall(RectTransform parent, string name, TextAnchor align, float x, float width)
        {
            var text = NewText(name, parent, _font, "", 30, align, Ink);
            PlaceTall(text.rectTransform, 0f, x, width, 0f, 0f);
            Fit(text, 14);
            return text;
        }

        // ---------- màn truyện (khung I) ----------

        // Sửa prefab tại chỗ: trang Khách quen, hồ sơ khách và màn Cốt truyện đang trỏ vào object cũ của nó. Chạy lại được.
        private static void EditStoryPlayer()
        {
            GateBuilder.EditPrefab(RestaurantHierarchy.PrefabPath("Panels", "StoryPlayerPopup"),
                contents => StageStory((RectTransform)contents.transform.Find("StoryPlayerRoot"), contents.GetComponent<StoryPlayerPopup>(), UiFont.Load(),
                    AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd")));
        }

        internal static void StageStory(RectTransform root, StoryPlayerPopup popup, Font font, Sprite sprite)
        {
            foreach (var name in new[] { "StoryOther_PH_720x720", "StoryAutoButton", "StoryBackButton" })
                if (root.Find(name) is { } old) Remove(old.gameObject);

            var back = root.GetComponent<Image>();
            back.sprite = Art("StoryBackground");
            back.type = Image.Type.Simple;
            back.color = Color.white;
            var portrait = (RectTransform)root.Cast<Transform>().First(t => t.name.StartsWith("StoryPortrait"));
            portrait.name = "StoryPortrait_PH_800x800";
            Place(portrait, TopLeft, TopLeft, new Vector2(140, -140), new Vector2(800, 800));
            var other = NewRect("StoryOther_PH_720x720", root);
            other.SetSiblingIndex(0);
            Place(other, Vector2.one, Vector2.one, new Vector2(-160, -220), new Vector2(720, 720));
            var otherImage = AddImage(other, Art("GuestPortrait"), new Color(1f, 1f, 1f, 0.55f), raycast: false);
            var image = portrait.GetComponent<Image>();
            image.sprite = Art("GuestPortrait");
            image.color = Color.white;
            foreach (var picture in new[] { image, otherImage })
            {
                picture.type = Image.Type.Simple;
                picture.preserveAspect = true;
            }

            var box = (RectTransform)root.Find("StoryBox");
            box.anchorMin = Vector2.zero;
            box.anchorMax = new Vector2(1f, 0f);
            box.pivot = BottomCenter;
            box.anchoredPosition = Vector2.zero;
            box.sizeDelta = new Vector2(0f, 300f);
            var boxImage = box.GetComponent<Image>();
            boxImage.sprite = null;
            boxImage.color = new Color(0.1f, 0.07f, 0.06f, 0.86f);
            var speaker = box.Find("SpeakerText").GetComponent<Text>();
            speaker.color = SpeakerGold;
            speaker.fontStyle = FontStyle.Normal;
            Place(speaker.rectTransform, TopLeft, TopLeft, new Vector2(120, -14), new Vector2(900, 62));
            var body = box.Find("BodyText").GetComponent<Text>();
            body.color = Color.white;
            body.rectTransform.anchorMin = new Vector2(0f, 1f);
            body.rectTransform.anchorMax = Vector2.one;
            body.rectTransform.pivot = new Vector2(0.5f, 1f);
            body.rectTransform.anchoredPosition = new Vector2(0f, -80f);
            body.rectTransform.sizeDelta = new Vector2(-240f, 170f);

            var topRight = Vector2.one;
            var skip = (RectTransform)root.Find("StorySkipButton");
            Place(skip, topRight, topRight, new Vector2(-28, -28), new Vector2(160, 72));
            Button Top(string name, string key, float x) =>
                LabelButton(name, root, sprite, font, key, new Color(0.2f, 0.16f, 0.14f, 0.8f), topRight, new Vector2(x, -28), new Vector2(160, 72));
            var again = Top("StoryBackButton", "cafe.story_back", -204);
            var auto = Top("StoryAutoButton", "cafe.story_auto", -380);
            foreach (var button in new[] { skip.GetComponent<Button>(), again, auto })
            {
                var label = button.GetComponentInChildren<Text>();
                label.fontSize = 28;
                Fit(label, 14);
            }

            Set(popup, ("_autoButton", auto), ("_backButton", again), ("_otherPortrait", otherImage));
        }

        // ---------- thẻ Item ----------

        internal static void AddRarityBorder(GameObject card)
        {
            const string name = "ItemRarity_PH_150x170";
            if (card.transform.Find(name) != null) return;
            var rect = NewRect(name, card.transform);
            rect.SetSiblingIndex(card.transform.Find("ItemCardBack_PH_150x170").GetSiblingIndex() + 1);
            Place(rect, Center, Center, Vector2.zero, new Vector2(150, 170));
            // Chỉ vẽ viền: ruột của ảnh cắt chín bỏ trống.
            var border = AddImage(rect, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"), Color.white, raycast: false);
            border.fillCenter = false;
            border.pixelsPerUnitMultiplier = 2f;
            rect.gameObject.AddComponent<UiArtKeepTint>();
            Set(card.GetComponent<ItemCardView>(), ("_border", border));
        }
    }
}
