using System;
using System.Linq;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static BunDauPeo.EditorTools.GachaSceneBuilder;
using Object = UnityEngine.Object;

namespace BunDauPeo.EditorTools
{
    // Gắn GateButton vào các nút mở dần (spec hành trình 3.3), dòng báo cách mở, và bỏ ổ khoá cũ. Vá Restaurant.unity tại chỗ, không dựng lại nút nào;
    // chạy lại được. Gọi khi Editor đóng, sau DemoDataSetup.Apply: unity run . -- -executeMethod BunDauPeo.EditorTools.GateBuilder.Build
    public static class GateBuilder
    {
        public const string ToastName = "LockedToast_PH_500x84", DotName = "NewDot_PH_24x24", HardTile = "ModeLockedHard_PH_440x260";
        private const string ModePanel = "ModeSelectPanel_PH_1920x1080";
        private static readonly string[] SoonTiles = { "ModeLockedEvent_PH_440x260", "ModeLockedChallenge_PH_440x260", "ModeLockedArena_PH_440x260" };

        // Bảng "Hot" trên sân mở cùng popup với nút Hot; banner mở cùng màn với ô Gacha: khoá cùng nhau, không thì bấm vòng được.
        public static readonly (string Button, string Feature)[] Buttons =
        {
            ("NavTabCharacters_PH_320x120", FeatureRules.Characters), ("NavTabStory_PH_320x120", FeatureRules.Story), ("NavTabGacha_PH_320x120", FeatureRules.Gacha),
            ("BannerGacha_PH_360x200", FeatureRules.Gacha), (InventoryPrefabBuilder.EntryButtonName, FeatureRules.Inventory),
            (FormationPrefabBuilder.EntryName, FeatureRules.Formation), ("BuildButton", FeatureRules.Build), ("HotButton_PH_110x110", FeatureRules.Hot),
            ("TrendBoard_PH_300x240", FeatureRules.Hot), ("HubRoundBtnMissions_PH_110x110", FeatureRules.Missions), ("HubRoundBtnShop_PH_110x110", FeatureRules.Shop),
            (HardTile, FeatureRules.Hard),
            ("BuildButton_PH_110x110", FeatureRules.Build), ("BuildTabYard_PH_252x60", FeatureRules.Decor), ("BuildTabIndoor_PH_252x60", FeatureRules.Decor),
            ("FloorButton2_PH_96x64", FeatureRules.Floor2),
        };

        public static void Build()
        {
            EditPrefab(RestaurantHierarchy.PrefabPath("Pages", ModePanel), root => ApplyModeTiles(root.transform));
            EditPrefab(RestaurantHierarchy.PrefabPath("Popups", "LevelUpPopup"), root => FitBody(root.GetComponentsInChildren<Text>(true).Single(t => t.name == "BodyText")));

            var scene = EditorSceneManager.OpenScene(ProjectSetup.RestaurantScenePath, OpenSceneMode.Single);
            Attach(RestaurantHierarchy.CanvasOf(scene));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        internal static void EditPrefab(string path, Action<GameObject> edit)
        {
            var contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                edit(contents);
                PrefabUtility.SaveAsPrefabAsset(contents, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        // Nút chưa có trong canvas (quán mới dựng sau) thì bỏ qua; CafeBuilder gọi lại sau khi dựng CafeHud.
        internal static void Attach(Transform canvas)
        {
            var all = canvas.GetComponentsInChildren<Transform>(true);
            var hub = canvas.GetComponentInChildren<HubNav>(true);
            EnsureToast(all, hub);
            var shopLock = all.FirstOrDefault(t => t.name == "ShopLock_PH_40x48");
            if (shopLock != null) Object.DestroyImmediate(shopLock.gameObject);
            foreach (var (name, feature) in Buttons)
            {
                var button = all.FirstOrDefault(t => t != null && t.name == name);
                if (button != null) Gate((RectTransform)button, feature, hub);
            }
        }

        // Ô Khó mở theo tính năng "hard"; ba ô còn lại tối và ghi "Sắp có". Không vẽ ổ khoá.
        internal static void ApplyModeTiles(Transform panel)
        {
            var all = panel.GetComponentsInChildren<Transform>(true);
            foreach (var name in SoonTiles.Append(HardTile))
            {
                var tile = (RectTransform)all.Single(t => t != null && t.name == name);
                var padlock = tile.Find("Lock_PH_40x48");
                if (padlock != null) Object.DestroyImmediate(padlock.gameObject);
                if (name == HardTile)
                {
                    tile.Find("TileSoon").gameObject.SetActive(false);
                    Gate(tile, FeatureRules.Hard, null);
                }
                else
                {
                    tile.GetComponent<Image>().color = UiPalette.Current.Hub.LockedTint;
                }
            }
        }

        // Nhiều dòng (thưởng, lọ, thứ vừa mở) co chữ cho vừa hộp.
        internal static void FitBody(Text body)
        {
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.resizeTextForBestFit = true;
            body.resizeTextMinSize = 22;
            body.resizeTextMaxSize = body.fontSize;
        }

        private static void Gate(RectTransform button, string feature, HubNav hub)
        {
            var dot = button.Find(DotName) as RectTransform;
            if (dot == null)
            {
                dot = NewRect(DotName, button);
                Place(dot, Vector2.one, Vector2.one, new Vector2(-6, -6), new Vector2(24, 24));
                AddImage(dot, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"), NavBarBuilder.NotifyDotColor, raycast: false);
                dot.gameObject.SetActive(false);
            }

            var gate = button.TryGetComponent<GateButton>(out var existing) ? existing : button.gameObject.AddComponent<GateButton>();
            ProjectSetup.Apply(gate, so =>
            {
                so.FindProperty("_featureId").stringValue = feature;
                so.FindProperty("_newDot").objectReferenceValue = dot.gameObject;
                if (hub != null) so.FindProperty("_hub").objectReferenceValue = hub;
            });
        }

        // Chép dòng "Sắp có" để cùng hình và chỗ đứng.
        private static void EnsureToast(Transform[] all, HubNav hub)
        {
            if (all.Any(t => t.name == ToastName)) return;
            var soon = all.Single(t => t.name == "ComingSoonToast");
            var toast = (RectTransform)Object.Instantiate(soon.gameObject, soon.parent).transform;
            toast.name = ToastName;
            toast.SetSiblingIndex(soon.GetSiblingIndex() + 1);
            toast.sizeDelta = new Vector2(500, 84);
            var label = toast.GetComponentInChildren<Text>(true);
            Object.DestroyImmediate(label.GetComponent<LocalizedText>());
            label.text = "";
            FitBody(label);
            toast.gameObject.SetActive(false);
            ProjectSetup.Apply(hub, so =>
            {
                so.FindProperty("_lockedToast").objectReferenceValue = toast.gameObject;
                so.FindProperty("_lockedToastText").objectReferenceValue = label;
            });
        }
    }
}
