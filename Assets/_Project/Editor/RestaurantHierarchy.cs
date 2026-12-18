using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BunDauPeo.EditorTools
{
    // D-023: sắp xếp Canvas của Restaurant.unity tại chỗ (không dựng lại, L-079). Mỗi bước chạy lại được: lần hai trả "OK nothing to do".
    // Bảng lấy đúng spec 2026-12-17-restaurant-hierarchy-design mục 4.2 (thứ tự vẽ cũ 1–61, FxLayer 62 đứng ngoài nhóm).
    public static class RestaurantHierarchy
    {
        public const string ScenePath = "Assets/_Project/Scenes/Restaurant.unity";

        public static readonly (string Group, string[] Children)[] Groups =
        {
            ("Hud", new[] { "WorldDrag", "FloatLayer", "RestaurantView", "WeatherTint_PH", "LobbyHud", "WeatherView", "RestaurantHud", "BuildRow_PH_660x110" }),
            ("Panels", new[]
            {
                "CastPanelRoot", "CastPanel", "UpgradePanelRoot", "UpgradeTestPanel", "StoryPlayerRoot", "StoryPlayerPopup", "GuestProfileRoot", "GuestProfilePage",
                "MissionsPageRoot", "MissionsPage", "MailPageRoot", "MailPage", "QualityPopupRoot", "QualityPopup",
            }),
            ("Build", new[]
            {
                "PlaceInfoPanel_PH_380x240", "PlaceControls_PH", "HudToggleButton_PH_90x90", "FurnitureShopRoot", "FurnitureShopPanel", "FurnitureStorageRoot", "FurnitureStoragePanel",
            }),
            ("Pages", new[] { "CharactersPanel_PH_1920x1080", "ModeSelectPanel_PH_1920x1080", "StageMapPanel_PH_1920x1080", "GachaPanel_PH_1920x1080", "StoryPanel" }),
            ("TopBar", new[] { "ResourceBarView", "ResourceBar_PH_700x76", "MenuPanel_PH_1920x1080", "NotifyBtn_PH_110x100", "HubNav", "NavBar_PH_1920x120", "ComingSoonToast" }),
            ("Popups", new[] { "NotifyPopup", "ProfilePopup", "AfkPopupRoot", "AfkPopup", "LevelUpPopupRoot", "LevelUpPopup" }),
            ("MiniGames", new[] { "MemoryGameRoot", "MemoryGameScreen", "ConnectGameScreen", "ConnectGameRoot", "WordleGameScreen", "WordleGameRoot", "MiniGameLauncher" }),
            ("Alerts", new[] { "IconicIntroRoot", "IconicIntroPopup", "EventPopupRoot", "EventPopup", "IconicWorldView", "StoryUnlockRoot", "StoryUnlockPresenter" }),
        };

        public const string FxLayer = "FxLayer";

        // X (script, luôn bật) → XRoot (hình, tắt khi màn đóng). Spec 6.1 bước 2: 17 màn ★ + ResourceBar + NavBar.
        public static readonly IReadOnlyDictionary<string, string> HolderToRoot = new Dictionary<string, string>
        {
            ["CastPanel"] = "CastPanelRoot", ["UpgradeTestPanel"] = "UpgradePanelRoot", ["StoryPlayerPopup"] = "StoryPlayerRoot",
            ["GuestProfilePage"] = "GuestProfileRoot", ["MissionsPage"] = "MissionsPageRoot", ["MailPage"] = "MailPageRoot", ["QualityPopup"] = "QualityPopupRoot",
            ["FurnitureShopPanel"] = "FurnitureShopRoot", ["FurnitureStoragePanel"] = "FurnitureStorageRoot",
            ["ResourceBarView"] = "ResourceBar_PH_700x76", ["HubNav"] = "NavBar_PH_1920x120",
            ["AfkPopup"] = "AfkPopupRoot", ["LevelUpPopup"] = "LevelUpPopupRoot",
            ["MemoryGameScreen"] = "MemoryGameRoot", ["ConnectGameScreen"] = "ConnectGameRoot", ["WordleGameScreen"] = "WordleGameRoot",
            ["IconicIntroPopup"] = "IconicIntroRoot", ["EventPopup"] = "EventPopupRoot", ["StoryUnlockPresenter"] = "StoryUnlockRoot",
        };

        // Spec 4.3: 25 màn thành prefab, gốc trùng tên file, ở UI/Prefabs/Restaurant/<Nhóm>/. Còn lại ở scene.
        public static readonly (string Group, string[] Names)[] Prefabs =
        {
            ("Panels", new[] { "CastPanel", "UpgradeTestPanel", "StoryPlayerPopup", "GuestProfilePage", "MissionsPage", "MailPage", "QualityPopup" }),
            ("Build", new[] { "FurnitureShopPanel", "FurnitureStoragePanel" }),
            ("Pages", new[] { "CharactersPanel_PH_1920x1080", "ModeSelectPanel_PH_1920x1080", "StageMapPanel_PH_1920x1080", "GachaPanel_PH_1920x1080", "StoryPanel" }),
            ("TopBar", new[] { "MenuPanel_PH_1920x1080" }),
            ("Popups", new[] { "NotifyPopup", "ProfilePopup", "AfkPopup", "LevelUpPopup" }),
            ("MiniGames", new[] { "MemoryGameScreen", "ConnectGameScreen", "WordleGameScreen" }),
            ("Alerts", new[] { "IconicIntroPopup", "EventPopup", "StoryUnlockPresenter" }),
        };

        public const string PrefabRoot = "Assets/_Project/UI/Prefabs/Restaurant";

        public static string PrefabPath(string group, string name) => $"{PrefabRoot}/{group}/{name}.prefab";

        public static readonly ISet<string> GroupNames = new HashSet<string>(Groups.Select(g => g.Group));

        // Batch, Editor đóng: unity run . -- -executeMethod BunDauPeo.EditorTools.RestaurantHierarchy.RunFromCommandLine -hierarchyStep group|nest
        // hoặc -hierarchyStep prefab -prefabGroups Panels,Build
        public static void RunFromCommandLine()
        {
            var step = Arg("-hierarchyStep");
            var result = step switch
            {
                "group" => Group(),
                "nest" => NestPairs(),
                "prefab" => string.Join(" | ", (Arg("-prefabGroups") ?? "").Split(',').Select(MakePrefabs)),
                _ => "ERROR: -hierarchyStep must be group, nest or prefab",
            };
            Debug.Log("RestaurantHierarchy: " + result);
            if (result.Contains("ERROR")) EditorApplication.Exit(1);
        }

        private static string Arg(string name)
        {
            var args = System.Environment.GetCommandLineArgs();
            var i = System.Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        // Bước 1: tạo nhóm còn thiếu, chuyển con của Canvas vào nhóm theo bảng (giá trị cục bộ giữ nguyên vì nhóm phủ kín).
        public static string Group()
        {
            if (!TryOpen(out var scene, out var error)) return error;
            var canvas = CanvasOf(scene);
            var expected = new HashSet<string>(Groups.SelectMany(g => g.Children)) { FxLayer };
            expected.UnionWith(GroupNames);
            var direct = canvas.Cast<Transform>().Select(t => t.name).ToList();
            var nested = Groups.SelectMany(g => g.Children).Where(c => canvas.Find(c) == null && FindInGroup(canvas, c) == null).ToList();
            var stray = direct.Where(n => !expected.Contains(n)).ToList();
            if (stray.Count > 0 || nested.Count > 0 || canvas.Find(FxLayer) == null)
                return $"ERROR: canvas children do not match the table. Unknown: [{string.Join(", ", stray)}]. Missing: [{string.Join(", ", nested)}]" +
                       (canvas.Find(FxLayer) == null ? $" [{FxLayer}]" : "");

            var changed = false;
            for (var i = 0; i < Groups.Length; i++)
            {
                var (name, children) = Groups[i];
                var group = canvas.Find(name) as RectTransform;
                if (group == null)
                {
                    group = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                    group.SetParent(canvas, false);
                    FullStretch(group);
                    changed = true;
                }
                if (group.GetSiblingIndex() != i)
                {
                    group.SetSiblingIndex(i);
                    changed = true;
                }
                foreach (var child in children)
                {
                    var t = canvas.Find(child);
                    if (t == null) continue; // đã nằm trong nhóm
                    t.SetParent(group, false);
                    changed = true;
                }
            }
            return Save(scene, canvas, changed);
        }

        // Bước 2: X phủ kín, đứng ở chỗ của cặp trong nhóm, XRoot thành con duy nhất của X (giữ giá trị RectTransform cũ).
        public static string NestPairs()
        {
            if (!TryOpen(out var scene, out var error)) return error;
            var canvas = CanvasOf(scene);
            var changed = false;
            foreach (var (holderName, rootName) in HolderToRoot)
            {
                var holder = FindInGroup(canvas, holderName) as RectTransform;
                if (holder == null) return $"ERROR: {holderName} is not directly inside a group; run Group() first.";
                var root = holder.Find(rootName) ?? FindInGroup(canvas, rootName);
                if (root == null) return $"ERROR: {rootName} not found next to {holderName}.";
                if (root.parent == holder) continue;
                if (root.parent != holder.parent) return $"ERROR: {rootName} and {holderName} are in different groups.";
                if (holder.childCount != 0) return $"ERROR: {holderName} already has children.";

                FullStretch(holder);
                holder.SetSiblingIndex(Mathf.Min(holder.GetSiblingIndex(), root.GetSiblingIndex()));
                root.SetParent(holder, false);
                changed = true;
            }
            return Save(scene, canvas, changed);
        }

        // Bước 3: màn chưa là prefab instance thì lưu thành prefab và nối lại. Ô trỏ ra ngoài màn ở lại làm ghi đè của instance (spec 6.2).
        public static string MakePrefabs(string group)
        {
            var names = Prefabs.FirstOrDefault(p => p.Group == group).Names;
            if (names == null) return $"ERROR: unknown prefab group '{group}'.";
            if (!TryOpen(out var scene, out var error)) return error;
            var canvas = CanvasOf(scene);
            var made = new List<string>();
            foreach (var name in names)
            {
                var go = canvas.Find($"{group}/{name}")?.gameObject;
                if (go == null) { error = $"ERROR: {group}/{name} not found; run Group() and NestPairs() first."; break; }
                if (PrefabUtility.IsOutermostPrefabInstanceRoot(go)) continue;
                var path = PrefabPath(group, name);
                if (AssetDatabase.LoadMainAssetAtPath(path) != null) { error = $"ERROR: {path} exists but {name} is not its instance."; break; }
                EnsureFolder($"{PrefabRoot}/{group}");
                PrefabUtility.SaveAsPrefabAssetAndConnect(go, path, InteractionMode.AutomatedAction, out var ok);
                if (!ok) { error = $"ERROR: saving {path} failed."; break; }
                made.Add(name);
            }
            // Đã tạo prefab nào thì lưu scene cả khi lỗi giữa chừng, để file prefab và instance không lệch nhau.
            if (made.Count > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            return error ?? (made.Count == 0 ? $"OK {group}: nothing to do" : $"OK {group} prefabs: {string.Join(", ", made)}");
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            var parent = folder.Substring(0, folder.LastIndexOf('/'));
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder.Substring(parent.Length + 1));
        }

        internal static void FullStretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
        }

        private static Transform FindInGroup(Transform canvas, string name) =>
            Groups.Select(g => canvas.Find(g.Group)?.Find(name)).FirstOrDefault(t => t != null);

        internal static Transform CanvasOf(Scene scene) => scene.GetRootGameObjects().Single(g => g.name == "Canvas").transform;

        // Không làm mất phần user đang chỉnh: scene đang mở mà bẩn thì từ chối.
        private static bool TryOpen(out Scene scene, out string error)
        {
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var open = SceneManager.GetSceneAt(i);
                if (open.isDirty)
                {
                    scene = default;
                    error = $"ERROR: scene '{open.path}' has unsaved changes; save or discard them first.";
                    return false;
                }
            }
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            error = null;
            return true;
        }

        private static string Save(Scene scene, Transform canvas, bool changed)
        {
            if (!changed) return "OK nothing to do";
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"OK canvas children: {string.Join(", ", canvas.Cast<Transform>().Select(t => t.name))}";
        }
    }
}
