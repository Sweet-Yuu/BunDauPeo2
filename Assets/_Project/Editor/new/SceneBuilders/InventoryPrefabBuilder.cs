using System;
using System.Collections.Generic;
using BunDauPeo.UI;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

namespace BunDauPeo.EditorTools
{
    // Dựng Kho đồ: prefab từng tài nguyên UI/Prefabs/Items/Item_*.prefab (icon _PH để user thay ảnh), prefab Resources/InventoryPanel,
    // và gắn nút Kho đồ vào MenuPanel (kèm bố cục Menu gọn lại cho vừa thanh dưới).
    // Chạy lại được nhưng sẽ ghi đè chỉnh tay trong các prefab này. Gọi bằng unity run -executeMethod.
    public static class InventoryPrefabBuilder
    {
        public const string ItemsFolder = "Assets/_Project/UI/Prefabs/new/Items";
        public const string PanelPath = "Assets/_Project/UI/Resources/new/InventoryPanel.prefab";
        public const string MenuPanelPath = "Assets/_Project/UI/Prefabs/new/Restaurant/TopBar/MenuPanel_PH_1920x1080.prefab";

        private static readonly Color Dim = new(0f, 0f, 0f, 0.6f);
        private static readonly Color PanelColor = new(0.13f, 0.16f, 0.22f, 1f);
        private static readonly Color ButtonColor = new(0.30f, 0.50f, 0.90f, 1f);
        private static readonly Color GreyButton = new(0.45f, 0.47f, 0.55f, 1f);
        private static readonly Color Gold = new(1f, 0.85f, 0.4f, 1f);
        private static readonly Color White = new(1f, 1f, 1f, 1f);

        private static readonly Vector2 Center = new(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new(0f, 1f);
        private static readonly Vector2 TopRight = new(1f, 1f);

        private static readonly (InventoryItemKind Kind, string Prefab, string Icon, string Key)[] Definitions =
        {
            (InventoryItemKind.Coin, "Item_Coin", "Coin_PH_128x128", "currency.coin"),
            (InventoryItemKind.Gem, "Item_Gem", "Gem_PH_128x128", "currency.gem"),
            (InventoryItemKind.Material, "Item_Material", "Material_PH_128x128", "currency.material"),
            (InventoryItemKind.ExpPotion, "Item_ExpPotion", "ExpPotion_PH_128x128", "level.potion"),
            (InventoryItemKind.Stamina, "Item_Stamina", "Stamina_PH_128x128", "inventory.stamina"),
        };

        // Không gắn menu: chạy lại sẽ xoá chỉnh tay trong prefab.
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(ItemsFolder)) AssetDatabase.CreateFolder("Assets/_Project/UI/Prefabs/new", "Items");
            EnsureLocalization();

            var font = UiFont.Load();
            var iconSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            var uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            foreach (var def in Definitions) BuildItem(def, font, iconSprite);
            AssetDatabase.SaveAssets();

            BuildPanel(font, uiSprite);
            PatchMenu();
            AssetDatabase.SaveAssets();
        }

        public static string ItemPath(InventoryItemKind kind)
        {
            foreach (var def in Definitions)
                if (def.Kind == kind) return $"{ItemsFolder}/{def.Prefab}.prefab";
            throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
        }

        private static void EnsureLocalization()
        {
            AddTextRow("UI", "inventory.title", "Kho đồ", "Inventory");
            AddTextRow("UI", "inventory.stamina", "Thể lực", "Stamina");
            AddTextRow("UI", "hub.inventory", "Kho đồ", "Inventory");
        }

        private static void AddTextRow(string tableName, string key, string vi, string en)
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(tableName);
            if (collection.SharedData.GetEntry(key) == null) collection.SharedData.AddKey(key);
            foreach (var (code, text) in new[] { ("vi", vi), ("en", en) })
            {
                var table = (StringTable)collection.GetTable(code);
                if (table.GetEntry(key) != null) continue;
                table.AddEntry(key, text);
                EditorUtility.SetDirty(table);
            }

            EditorUtility.SetDirty(collection.SharedData);
        }

        private static void BuildItem((InventoryItemKind Kind, string Prefab, string Icon, string Key) def, Font font, Sprite iconSprite)
        {
            var root = new GameObject(def.Prefab, typeof(RectTransform));
            try
            {
                var rect = (RectTransform)root.transform;
                rect.anchorMin = Center;
                rect.anchorMax = Center;
                rect.pivot = Center;
                rect.sizeDelta = new Vector2(200, 230);

                var view = root.AddComponent<InventoryItemView>();
                var iconRect = NewRect(def.Icon, root.transform, Center, Center, new Vector2(0, 30), new Vector2(128, 128));
                var icon = iconRect.gameObject.AddComponent<Image>();
                icon.sprite = iconSprite;
                icon.color = White;
                icon.raycastTarget = false;
                icon.preserveAspect = true;

                var name = NewText("Name", root.transform, font, 30, White, Center, new Vector2(0, -58), new Vector2(190, 40), TextAnchor.MiddleCenter);
                var localized = name.gameObject.AddComponent<LocalizedText>();
                localized.SetKey(def.Key);
                name.text = UiText.Get(def.Key);
                var amount = NewText("Amount", root.transform, font, 30, White, Center, new Vector2(0, -98), new Vector2(190, 40), TextAnchor.MiddleCenter);
                amount.fontStyle = FontStyle.Bold;

                var so = new SerializedObject(view);
                so.FindProperty("_kind").enumValueIndex = (int)def.Kind;
                Set(so, "_icon", icon);
                Set(so, "_name", name);
                Set(so, "_amount", amount);
                so.ApplyModifiedPropertiesWithoutUndo();

                UiArt.Apply(root.GetComponentsInChildren<Image>(true));
                PrefabUtility.SaveAsPrefabAsset(root, ItemPath(def.Kind));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BuildPanel(Font font, Sprite uiSprite)
        {
            var root = new GameObject("InventoryPanel", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            try
            {
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = InventoryOverlay.SortingOrder;
                var scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 1f;

                var view = root.AddComponent<InventoryPanelView>();
                var content = NewRect("InventoryContent", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var dimRect = NewRect("InventoryDim", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var dimImage = dimRect.gameObject.AddComponent<Image>();
                dimImage.color = Dim;
                dimImage.raycastTarget = true;
                var dimButton = dimRect.gameObject.AddComponent<Button>();
                dimButton.targetGraphic = dimImage;

                var box = NewRect("InventoryBox_PH_1160x560", content, Center, Center, Vector2.zero, new Vector2(1160, 560));
                var boxImage = box.gameObject.AddComponent<Image>();
                boxImage.sprite = uiSprite;
                boxImage.type = Image.Type.Sliced;
                boxImage.color = PanelColor;
                boxImage.raycastTarget = true;

                var title = NewText("InventoryTitle", box, font, 52, Gold, TopLeft, new Vector2(40, -24), new Vector2(600, 70), TextAnchor.MiddleLeft);
                title.fontStyle = FontStyle.Bold;
                var titleLocalized = title.gameObject.AddComponent<LocalizedText>();
                titleLocalized.SetKey("inventory.title");
                title.text = UiText.Get("inventory.title");

                var close = NewButton("InventoryCloseBtn_PH_240x80", box, uiSprite, font, "common.close", GreyButton, TopRight, new Vector2(-28, -28), new Vector2(240, 80));

                var items = new List<InventoryItemView>();
                for (var i = 0; i < Definitions.Length; i++)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ItemPath(Definitions[i].Kind));
                    if (prefab == null) throw new InvalidOperationException($"Missing item prefab {Definitions[i].Kind}.");
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, box);
                    var rect = (RectTransform)instance.transform;
                    rect.anchorMin = Center;
                    rect.anchorMax = Center;
                    rect.pivot = Center;
                    rect.anchoredPosition = new Vector2(-440 + i * 220, -35);
                    var item = instance.GetComponent<InventoryItemView>() ?? throw new InvalidOperationException($"{instance.name} has no InventoryItemView.");
                    items.Add(item);
                }

                var so = new SerializedObject(view);
                Set(so, "_content", content.gameObject);
                Set(so, "_dimButton", dimButton);
                Set(so, "_closeButton", close);
                var itemsProp = so.FindProperty("_items") ?? throw new InvalidOperationException("InventoryPanelView has no _items");
                itemsProp.arraySize = items.Count;
                for (var i = 0; i < items.Count; i++) itemsProp.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
                so.ApplyModifiedPropertiesWithoutUndo();

                content.gameObject.SetActive(false);
                UiArt.Apply(root.GetComponentsInChildren<Image>(true));
                PrefabUtility.SaveAsPrefabAsset(root, PanelPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void PatchMenu()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(MenuPanelPath) == null)
                throw new InvalidOperationException($"Missing {MenuPanelPath}.");

            var contents = PrefabUtility.LoadPrefabContents(MenuPanelPath);
            try
            {
                var frame = contents.transform.Find("MenuFrameOuter/MenuFrame")
                            ?? contents.transform.Find("MenuFrame")
                            ?? throw new InvalidOperationException("MenuFrame not found.");
                Layout(frame, "MenuTitle", new Vector2(0, -6), new Vector2(800, 76));
                Layout(frame, "MenuLanguageBtn_PH_700x100", new Vector2(0, 364), new Vector2(700, 100));
                Layout(frame, "AudioSection_PH_700x210", new Vector2(0, 101), new Vector2(700, 210));
                Layout(frame, "MenuResetBtn_PH_700x100", new Vector2(0, -58), new Vector2(700, 100));
                Layout(frame, "MenuDeleteAccountBtn_PH_700x100", new Vector2(0, -162), new Vector2(700, 100));
                Layout(frame, "MenuItchLogoutBtn_PH_700x100", new Vector2(0, -266), new Vector2(700, 100));
                Layout(frame, "MenuDevBtn_PH_700x100", new Vector2(0, -266), new Vector2(700, 100));
                Layout(frame, "MenuStatus", new Vector2(0, -340), new Vector2(1000, 40));
                Layout(frame, "MenuCloseBtn_PH_300x90", new Vector2(0, -409), new Vector2(300, 90));

                var inventory = frame.Find("MenuInventoryBtn_PH_700x100")?.gameObject;
                if (inventory == null)
                {
                    // Mẫu nút xanh cùng cỡ 700x100 (chữ Ngôn ngữ do MenuView ghi lúc chạy; nút mới tự gắn LocalizedText).
                    var template = (RectTransform)frame.Find("MenuLanguageBtn_PH_700x100")
                                   ?? throw new InvalidOperationException("MenuLanguageBtn_PH_700x100 not found.");
                    inventory = UnityEngine.Object.Instantiate(template.gameObject, frame);
                    inventory.name = "MenuInventoryBtn_PH_700x100";
                    inventory.transform.SetSiblingIndex(template.GetSiblingIndex() + 1);
                }

                Layout(frame, "MenuInventoryBtn_PH_700x100", new Vector2(0, 260), new Vector2(700, 100));
                var label = inventory.GetComponentInChildren<Text>(true) ?? throw new InvalidOperationException("MenuInventoryBtn has no Text.");
                var localized = label.GetComponent<LocalizedText>() ?? label.gameObject.AddComponent<LocalizedText>();
                localized.SetKey("hub.inventory");
                label.text = UiText.Get("hub.inventory");
                EditorUtility.SetDirty(localized);

                var menuView = contents.GetComponent<MenuView>() ?? throw new InvalidOperationException("MenuView not found.");
                var so = new SerializedObject(menuView);
                var inventoryProp = so.FindProperty("_inventoryButton") ?? throw new InvalidOperationException("MenuView has no _inventoryButton.");
                inventoryProp.objectReferenceValue = inventory.GetComponent<Button>();
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(menuView);
                EditorUtility.SetDirty(contents);

                PrefabUtility.SaveAsPrefabAsset(contents, MenuPanelPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static void Layout(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var rect = parent.Find(name) as RectTransform ?? throw new InvalidOperationException($"{name} not found under {parent.name}.");
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static RectTransform NewRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = anchorMin == anchorMax ? anchorMin : new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Text NewText(string name, Transform parent, Font font, int size, Color color, Vector2 anchor, Vector2 position, Vector2 box, TextAnchor align)
        {
            var text = NewRect(name, parent, anchor, anchor, position, box).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.raycastTarget = false;
            return text;
        }

        private static Button NewButton(string name, Transform parent, Sprite sprite, Font font, string key, Color color, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = NewRect(name, parent, anchor, anchor, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var label = NewText("Label", rect, font, 36, White, Center, Vector2.zero, size, TextAnchor.MiddleCenter);
            var localized = label.gameObject.AddComponent<LocalizedText>();
            localized.SetKey(key);
            label.text = UiText.Get(key);
            return button;
        }

        private static void Set(SerializedObject so, string property, UnityEngine.Object value)
        {
            var p = so.FindProperty(property) ?? throw new InvalidOperationException($"{so.targetObject.GetType().Name} has no {property}");
            p.objectReferenceValue = value;
        }
    }
}
