using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Missions;
using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

namespace BunDauPeo.EditorTools
{
    // Dọn Material, thuốc EXP, AFK, 6 nâng cấp quán khỏi dữ liệu, chữ, prefab và scene đang có (Kattery v2, spec Item 8.3 và 10).
    // Vá tại chỗ (L-079), chạy lại được: `unity run . -- -executeMethod BunDauPeo.EditorTools.KatteryCleanup.Run` (Editor đóng).
    public static class KatteryCleanup
    {
        private const string PrefabsNew = "Assets/_Project/UI/Prefabs/new";
        private const string PrefabsOld = "Assets/_Project/UI/Prefabs/old";

        // Chữ còn nhắc thứ đã bỏ: chỉ thay khi chữ đang có còn khớp Dead, nên chữ user đã sửa lại sau đó được giữ (L-047).
        private const string Dead = "potion|thuốc|material|\\{2\\}|= player level|= cấp người chơi";
        private static readonly (string Key, string Dead, string Vi, string En)[] Texts =
        {
            ("restaurant.upgrade_not_enough", Dead, "Không đủ Coin.", "Not enough Coin."),
            ("quality.effect_body", "\\{3\\}", "Khách đến ×{0}\nKiên nhẫn khách thường ×{1}\nBonus Coin +{2}%", "Arrivals ×{0}\nRegular patience ×{1}\nCoin bonus +{2}%"),
            ("level.up_body", Dead, "Cấp người chơi: {0}\nThưởng: {1} Coin", "Player level: {0}\nReward: {1} Coin"),
            ("characters.level_cap", Dead, "Trần cấp  {0}", "Level cap  {0}"),
            ("characters.level_up_btn", Dead, "Nâng cấp ({0} Coin)", "Level up ({0} Coin)"),
            ("iconic.reward_line", Dead, "Thưởng: {0} Coin", "Reward: {0} Coin"),
            ("iconic.win_line", Dead, "Nhận {0} Coin", "Got {0} Coin"),
        };

        public static void Run()
        {
            CleanTexts();
            CleanData();
            CleanCharactersPanel();
            CleanRestaurantScene();
            MoveToOld($"{PrefabsNew}/Restaurant/Popups/AfkPopup.prefab", $"{PrefabsOld}/Restaurant/Popups");
            MoveToOld($"{PrefabsNew}/Items/Item_Material.prefab", $"{PrefabsOld}/Items");
            MoveToOld($"{PrefabsNew}/Items/Item_ExpPotion.prefab", $"{PrefabsOld}/Items");
            AssetDatabase.SaveAssets();
            Debug.Log("KatteryCleanup: done");
        }

        // Trận cờ thay combat cũ (kế hoạch Trận cờ, Task 13). Chạy MoveOldBattle trước rồi mới sửa code trong new/, sau đó CleanOldBattle.
        public static void MoveOldBattle()
        {
            const string root = "Assets/_Project";
            MoveToOld($"{root}/Combat/Scripts/new/Battle", $"{root}/Combat/Scripts/old");
            foreach (var file in new[] { "WaveDefinition", "EnemyDefinition" }) MoveToOld($"{root}/Combat/Scripts/new/Data/{file}.cs", $"{root}/Combat/Scripts/old/Data");
            foreach (var file in new[] { "SkillDefinition", "PassiveDefinition" }) MoveToOld($"{root}/Characters/Scripts/new/Data/{file}.cs", $"{root}/Characters/Scripts/old/Data");
            foreach (var file in new[]
                     {
                         "BattleActionPanel", "BattleCardView", "BattleLayout", "BattlePausePopup", "BattleResultView", "BattleUnitView", "BattleView",
                         "TeamCardView", "TeamSelectPopup", "TeamSelectRows",
                     }) MoveToOld($"{root}/UI/Scripts/new/Combat/{file}.cs", $"{root}/UI/Scripts/old/Combat");
            MoveToOld($"{root}/Editor/new/SceneBuilders/BattleSceneBuilder.cs", $"{root}/Editor/old/SceneBuilders");
            foreach (var file in new[]
                     {
                         "AuraBattle", "AuraData", "AutoPolicy", "BattleActionPanel", "BattleFloat", "BattleFormation", "BattleLayout", "BattleScene", "BattleSession",
                         "BattleSkill", "BattleUnit", "CombatSkillRules", "DamageCalculator", "EnemyDefinition", "PassiveBattle", "SampleBattle", "TeamSelectRows",
                     }) MoveToOld($"{root}/Tests/new/EditMode/Combat/{file}Tests.cs", $"{root}/Tests/old/EditMode/Combat");
            MoveToOld($"{root}/Tests/new/EditMode/EditorBuild/BalanceSimulationTests.cs", $"{root}/Tests/old/EditMode/EditorBuild");
            MoveToOld($"{root}/Combat/Data/new/Enemies", $"{root}/Combat/Data/old");
            MoveToOld($"{root}/Combat/Data/new/Skills", $"{root}/Combat/Data/old");
            MoveToOld($"{root}/Characters/Data/new/Skills", $"{root}/Characters/Data/old");
            MoveToOld($"{root}/_Scenes/Battle.unity", $"{root}/_Scenes/old");
            AssetDatabase.SaveAssets();
            Debug.Log("KatteryCleanup: old battle moved");
        }

        // Chạy sau khi code trong new/ đã thôi dùng combat cũ: gỡ popup Chọn đội cũ, dòng Thủ và Tốc độ; ghi lại asset để field đã bỏ rời khỏi file.
        public static void CleanOldBattle()
        {
            EditPrefab($"{PrefabsNew}/Restaurant/Pages/StageMapPanel_PH_1920x1080.prefab", root => Remove(root, "TeamSelectPopup"));
            EditPrefab($"{PrefabsNew}/Restaurant/Pages/CharactersPanel_PH_1920x1080.prefab", root => Remove(root, "DefenseText") | Remove(root, "SpeedText"));

            var scene = EditorSceneManager.OpenScene(ProjectSetup.RestaurantScenePath, OpenSceneMode.Single);
            var hub = new SerializedObject(scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HubNav>(true)).Single());
            RemoveMissing(hub.FindProperty("_pages"));
            if (hub.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            foreach (var asset in All<Characters.CharacterDefinition>().Cast<ScriptableObject>().Concat(All<StageDefinition>()).Concat(All<CombatConfig>())) EditorUtility.SetDirty(asset);
            ProjectSetup.ApplyBuildSettings();
            Debug.Log("KatteryCleanup: old battle cleaned");
        }

        private static bool Remove(GameObject root, string name)
        {
            var target = Find(root, name);
            if (target == null) return false;
            UnityEngine.Object.DestroyImmediate(target.gameObject);
            return true;
        }

        private static void CleanTexts()
        {
            ProjectSetup.AddTextRow("UI", "characters.level_reason_max", "Đã đạt cấp tối đa", "Max level reached");
            ProjectSetup.AddTextRow("UI", "restaurant.upgrade_unavailable", "Tạm ngừng bán nâng cấp.", "Upgrades are unavailable for now.");
            var collection = LocalizationEditorSettings.GetStringTableCollection("UI");
            foreach (var (key, dead, vi, en) in Texts)
            {
                foreach (var (code, text) in new[] { ("vi", vi), ("en", en) })
                {
                    var table = (StringTable)collection.GetTable(code);
                    var entry = table.GetEntry(key);
                    if (entry != null && !Regex.IsMatch(entry.Value ?? "", dead, RegexOptions.IgnoreCase)) continue;
                    table.AddEntry(key, text);
                    EditorUtility.SetDirty(table);
                }
            }
        }

        private static void CleanData()
        {
            foreach (var stage in All<StageDefinition>())
                Edit(stage, so =>
                {
                    RemoveUnknown(so.FindProperty("_firstClearReward"));
                    RemoveUnknown(so.FindProperty("_repeatReward"));
                });

            foreach (var upgrade in All<UpgradeDefinition>())
                Edit(upgrade, so =>
                {
                    var levels = so.FindProperty("_levels");
                    for (var i = 0; i < levels.arraySize; i++) RemoveUnknown(levels.GetArrayElementAtIndex(i).FindPropertyRelative("Cost"));
                });

            // Quà theo mức: chỉ số = mức nên đổi dòng cũ thành "không có quà", không rút ngắn mảng.
            foreach (var customer in All<IconicCustomerDefinition>())
                Edit(customer, so =>
                {
                    var gifts = so.FindProperty("_levelGifts");
                    for (var i = 0; i < gifts.arraySize; i++)
                    {
                        var line = gifts.GetArrayElementAtIndex(i);
                        if (IsKnown(line)) continue;
                        line.FindPropertyRelative("Type").intValue = (int)CurrencyType.Coin;
                        line.FindPropertyRelative("Amount").longValue = 0;
                    }
                });

            foreach (var mission in All<MissionDefinition>().Where(m => m.Id is "new_afk" or "new_upgrade")) ProjectSetup.SetBool(mission, "_locked", true);

            // Ghi lại để field đã bỏ khỏi class không còn nằm trong file.
            foreach (var asset in All<RestaurantConfig>().Cast<ScriptableObject>().Concat(All<Characters.LevelConfig>()).Concat(All<UiPalette>())) EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
        }

        private static IEnumerable<T> All<T>() where T : ScriptableObject =>
            AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { "Assets/_Project" }).Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => !p.Contains("/old/")).Select(AssetDatabase.LoadAssetAtPath<T>).Where(a => a != null);

        private static void Edit(ScriptableObject asset, Action<SerializedObject> edit)
        {
            var so = new SerializedObject(asset);
            edit(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static bool IsKnown(SerializedProperty line) => Enum.IsDefined(typeof(CurrencyType), line.FindPropertyRelative("Type").intValue);

        private static void RemoveUnknown(SerializedProperty lines)
        {
            for (var i = lines.arraySize - 1; i >= 0; i--)
                if (!IsKnown(lines.GetArrayElementAtIndex(i))) lines.DeleteArrayElementAtIndex(i);
        }

        private static void CleanCharactersPanel()
        {
            EditPrefab($"{PrefabsNew}/Restaurant/Pages/CharactersPanel_PH_1920x1080.prefab", root =>
            {
                var potion = Find(root, "PotionText");
                if (potion == null) return false;
                ((RectTransform)Find(root, "CoinText")).anchoredPosition = ((RectTransform)potion).anchoredPosition;
                UnityEngine.Object.DestroyImmediate(potion.gameObject);
                return true;
            });
        }

        // Bỏ hộp Thu AFK, ô Vật liệu của thanh tài nguyên; ẩn mục Nâng cấp của Menu quán. Không dựng lại scene.
        private static void CleanRestaurantScene()
        {
            var scene = EditorSceneManager.OpenScene(ProjectSetup.RestaurantScenePath, OpenSceneMode.Single);
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();

            var afk = all.SingleOrDefault(t => t.name == "AfkPopup");
            if (afk != null) UnityEngine.Object.DestroyImmediate(afk.gameObject);

            var material = all.SingleOrDefault(t => t != null && t.name == "ResMaterial_PH_175x76");
            if (material != null)
            {
                UnityEngine.Object.DestroyImmediate(material.gameObject);
                var so = new SerializedObject(all.Single(t => t != null && t.name == "ResourceBarView").GetComponent<ResourceBarView>());
                RemoveMissing(so.FindProperty("_slots"));
                RemoveMissing(so.FindProperty("_slotTexts"));
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            RestaurantSceneBuilder.HideUpgradeItem((RectTransform)all.Single(t => t != null && t.name == "MenuList_PH_300x420"));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void RemoveMissing(SerializedProperty array)
        {
            for (var i = array.arraySize - 1; i >= 0; i--)
            {
                if (array.GetArrayElementAtIndex(i).objectReferenceValue != null) continue;
                var size = array.arraySize;
                array.DeleteArrayElementAtIndex(i);
                // Phần tử tham chiếu: lần xoá đầu có thể chỉ đặt về null.
                if (array.arraySize == size) array.DeleteArrayElementAtIndex(i);
            }
        }

        private static Transform Find(GameObject root, string name) => root.GetComponentsInChildren<Transform>(true).SingleOrDefault(t => t.name == name);

        private static void EditPrefab(string path, Func<GameObject, bool> edit)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (edit(root)) PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void MoveToOld(string path, string folder)
        {
            if (AssetDatabase.LoadMainAssetAtPath(path) == null) return;
            ProjectSetup.EnsureFolderPath(folder);
            var error = AssetDatabase.MoveAsset(path, $"{folder}/{System.IO.Path.GetFileName(path)}");
            if (error != "") throw new InvalidOperationException(error);
        }
    }
}
