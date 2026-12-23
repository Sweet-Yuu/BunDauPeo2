using System;
using System.Reflection;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Dựng bằng tay một RestaurantService thật (catalog mẫu: chậu 1×1 · 3 điểm · 200 Coin, kệ 2×1 · 5 điểm · 450 Coin) cùng các view Cửa hàng/Kho/chế độ đặt
    // trong EditMode; OnEnable gọi bằng reflection (L-029).
    internal sealed class FurnitureUiRig : IDisposable
    {
        public readonly PlayerSave Save = new();
        public readonly Wallet Wallet;
        public readonly RestaurantService Service;
        public readonly GameObject Root = new("FurnitureUiRig");
        public int Persists;
        public bool PersistOk = true;
        public RestaurantCamera WorldCamera;

        public GameObject BuildRow;
        public GameObject Grid;
        public RestaurantView View;
        public GameObject HudInfoBar;
        public GameObject PlaceInfo;
        public PlaceController Place;
        public Button BuildButton;

        public FurnitureUiRig(long coin = 10000, params FurnitureDefinition[] extraFurniture)
        {
            Wallet = new Wallet(Save);
            Wallet.Grant(CurrencyType.Coin, coin);
            var catalog = TestData.Catalog(RestaurantTestData.Worker("cook0", 0, 0, 0));
            var config = RestaurantTestData.Config(null, extraFurniture);
            Service = new RestaurantService(config, Save, Wallet, new Roster(Save, catalog), new ScriptedRandom(0.0), new FakeClock(),
                ScriptableObject.CreateInstance<LevelConfig>(), () => { Persists++; return PersistOk; }, payFurniture: Wallet.PayFrom(config, Save));
            ServiceLocator.Register(Service);
            ServiceLocator.Register(Wallet);
        }

        public FurnitureService Furniture => Service.Furniture;

        public void Dispose()
        {
            UnityEngine.Object.DestroyImmediate(Root);
            ServiceLocator.Clear();
        }

        public static void Call(Component target, string method) =>
            FindMethod(target.GetType(), method).Invoke(target, null);

        private static MethodInfo FindMethod(System.Type type, string method)
        {
            for (; type != null; type = type.BaseType)
            {
                var found = type.GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                if (found != null) return found;
            }

            throw new System.MissingMethodException(method);
        }

        public GameObject Child(string name, GameObject parent = null, bool active = true)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent((parent != null ? parent : Root).transform, false);
            go.SetActive(active);
            return go;
        }

        public Button NewButton(string name, GameObject parent = null)
        {
            var go = Child(name, parent);
            var button = go.AddComponent<Button>();
            button.targetGraphic = go.AddComponent<Image>();
            return button;
        }

        public Text NewText(string name, GameObject parent = null) => Child(name, parent).AddComponent<Text>();

        // Chế độ đặt: mọi tham chiếu là object rỗng; OnEnable chạy ngay.
        public PlaceController MakePlace()
        {
            var cameraObject = Child("Camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            var worldCamera = Child("WorldDrag").AddComponent<RestaurantCamera>();
            WorldCamera = worldCamera;
            Set(worldCamera, "_camera", camera);
            View = Child("View").AddComponent<RestaurantView>();
            Set(View, "_actors", Child("Actors").transform);
            BuildRow = Child("BuildRow", active: false);
            Grid = Child("Grid", active: false);
            HudInfoBar = Child("InfoBar");
            PlaceInfo = Child("PlaceInfo", active: false);
            var controls = Child("Controls");
            var texture = new Texture2D(4, 4);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));

            Place = Child("PlaceController").AddComponent<PlaceController>();
            Set(Place, "_camera", worldCamera);
            Set(Place, "_view", View);
            Set(Place, "_buildRow", BuildRow);
            Set(Place, "_grid", Grid);
            Set(Place, "_hudInfoBar", HudInfoBar);
            Set(Place, "_infoRoot", PlaceInfo);
            Set(Place, "_infoText", NewText("PlaceText", PlaceInfo));
            Set(Place, "_controls", controls.transform);
            Set(Place, "_rotateButton", NewButton("Rotate", controls));
            Set(Place, "_storeButton", NewButton("Store", controls));
            Set(Place, "_doneButton", NewButton("Done", controls));
            Set(Place, "_cancelButton", NewButton("Cancel", controls));
            Set(Place, "_floatDoneButton", NewButton("FloatDone", controls));
            Set(Place, "_ghostRoot", Child("Ghost").transform);
            Set(Place, "_sprite", sprite);
            BuildButton = NewButton("Build");
            Set(Place, "_buildButton", BuildButton);
            Call(Place, "OnEnable");
            return Place;
        }

        // Cửa hàng hoặc Kho với `cardCount` thẻ; trả panel đã OnEnable (hộp đóng).
        public T MakePopup<T>(PlaceController place, int cardCount, bool shop, out GameObject root, out Button open, out FurnitureCard[] cards) where T : FurniturePopupBase
        {
            var panel = Child(typeof(T).Name).AddComponent<T>();
            root = Child("Root", active: false);
            open = NewButton("Open");
            var so = new SerializedObject(panel);
            so.FindProperty("_openButton").objectReferenceValue = open;
            so.FindProperty("_closeButton").objectReferenceValue = NewButton("Close");
            so.FindProperty("_root").objectReferenceValue = root;
            so.FindProperty("_messageText").objectReferenceValue = NewText("Message");
            so.FindProperty("_footerText").objectReferenceValue = NewText("Footer");
            so.FindProperty("_coinText").objectReferenceValue = NewText("Coin");
            so.FindProperty("_place").objectReferenceValue = place;
            if (!shop) so.FindProperty("_emptyNotice").objectReferenceValue = Child("Empty", active: false);
            cards = new FurnitureCard[cardCount];
            var property = so.FindProperty("_cards");
            property.arraySize = cardCount;
            for (var i = 0; i < cardCount; i++)
            {
                var cardRoot = Child($"Card{i}", root);
                cards[i] = new FurnitureCard
                {
                    Root = cardRoot,
                    Icon = cardRoot.AddComponent<Image>(),
                    Name = NewText("Name", cardRoot),
                    Info = NewText("Info", cardRoot),
                    Cost = NewText("Cost", cardRoot),
                    Primary = NewButton("Primary", cardRoot),
                    Secondary = shop ? NewButton("Secondary", cardRoot) : null,
                };
                var item = property.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("Root").objectReferenceValue = cards[i].Root;
                item.FindPropertyRelative("Icon").objectReferenceValue = cards[i].Icon;
                item.FindPropertyRelative("Name").objectReferenceValue = cards[i].Name;
                item.FindPropertyRelative("Info").objectReferenceValue = cards[i].Info;
                item.FindPropertyRelative("Cost").objectReferenceValue = cards[i].Cost;
                item.FindPropertyRelative("Primary").objectReferenceValue = cards[i].Primary;
                item.FindPropertyRelative("Secondary").objectReferenceValue = cards[i].Secondary;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            Call(panel, "OnEnable");
            return panel;
        }

        public static void Set(UnityEngine.Object target, string field, UnityEngine.Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public PlacedFurniture Find(string id, int index = 0)
        {
            foreach (var p in Furniture.Layout())
                if (p.Def.Id == id && p.Index == index) return p;
            throw new InvalidOperationException($"{id} #{index} is not in the layout");
        }

        public static Vector2 CenterOf(PlacedFurniture p) => GridMath.CellToWorld(p.Col + p.Size.x / 2f, p.Row + p.Size.y / 2f);

        public static Vector2 CenterOfCell(int col, int row) => GridMath.CellToWorld(col + 0.5f, row + 0.5f);

        // Ô trống đầu tiên (neo của một chậu 1×1) và ô đang bị món khác chiếm.
        public Vector2Int FreeCell(int skip = 0)
        {
            var plant = Furniture.Catalog.Items[3];
            var layout = Furniture.Layout();
            for (var r = 0; r < FurnitureLayout.Size; r++)
            for (var c = 0; c < FurnitureLayout.Size; c++)
            {
                if (!FurnitureLayout.CanPlace(layout, Service.Config, plant, c, r, 0)) continue;
                if (skip-- == 0) return new Vector2Int(c, r);
            }

            throw new InvalidOperationException("no free cell");
        }

        public Vector2Int OccupiedCell()
        {
            var kitchen = Find("kitchen");
            return new Vector2Int(kitchen.Col, kitchen.Row);
        }
    }
}
