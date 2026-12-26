using System;
using System.Linq;
using BunDauPeo.Boot;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Gacha;
using BunDauPeo.Items;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BunDauPeo.EditorTools
{
    // Số của bản demo Kattery (spec hành trình 3, 5, 8.1). Khác các hàm Ensure: GHI ĐÈ số đang có, nên chỉ chạy một lần; mỗi số bị đổi in giá trị cũ ra Console.
    // `unity run . -- -executeMethod BunDauPeo.EditorTools.DemoDataSetup.Apply` (Editor đóng).
    public static class DemoDataSetup
    {
        public const string Cat = "char_cat", Heroine = "char_heroine", OldKing = "char_long_doi";
        private const string CafeData = "Assets/_Project/Restaurant/Data/new/Cafe";

        // LookOf: mèo cho mượn hình tạm tới khi user vẽ. Skills: 3 Kĩ năng rồi Ulti.
        private static readonly (string Id, ChessClass Class, int Hp, int Attack, int Crit, float WindUp, float Lunge, string Skills, string LookOf, string Vi, string En)[] StoryCharacters =
        {
            (Cat, ChessClass.King, 70, 18, 10, 0.16f, 0.06f, "rally fortress step_back command", "char_nem_chua", "Cát", "Sandy"),
            (Heroine, ChessClass.Knight, 118, 33, 25, 0.12f, 0.05f, "stomp stalk knight_dash final_pounce", "char_cha_com", "Nữ chính", "Heroine"),
        };

        private const string FromBattles = "Nhận từ: thắng trận, lên cấp người chơi", FromBattlesEn = "From: winning battles and leveling up";

        private static readonly (string Id, ItemGroup Group, int Exp, string Icon, string Vi, string En, string DescVi, string DescEn, string SourceVi, string SourceEn)[] ItemTable =
        {
            ("item_exp_s", ItemGroup.ExpPotion, 20, "ExpSmall", "Lọ EXP nhỏ", "Small EXP Potion", "Cho một mèo 20 EXP.", "Gives a cat 20 EXP.", FromBattles, FromBattlesEn),
            ("item_exp_m", ItemGroup.ExpPotion, 100, "ExpMedium", "Lọ EXP vừa", "Medium EXP Potion", "Cho một mèo 100 EXP.", "Gives a cat 100 EXP.", FromBattles, FromBattlesEn),
            ("item_exp_l", ItemGroup.ExpPotion, 500, "ExpLarge", "Lọ EXP lớn", "Large EXP Potion", "Cho một mèo 500 EXP.", "Gives a cat 500 EXP.", FromBattles, FromBattlesEn),
            ("item_ascension_02", ItemGroup.AscensionMaterial, 0, "AscensionStone2", "Đá thăng cấp II", "Ascension Stone II", "Dùng để thăng cấp mèo lần thứ hai.", "Used for a cat's second ascension.", "Nhận từ: thắng màn 2-10", "From: winning stage 2-10"),
            ("item_ascension_03", ItemGroup.AscensionMaterial, 0, "AscensionStone3", "Đá thăng cấp III", "Ascension Stone III", "Dùng để thăng cấp mèo lần thứ ba.", "Used for a cat's third ascension.", "Nhận từ: màn Khó", "From: Hard stages"),
        };

        private static readonly (string File, int[] PlayerLevels)[] BuildingLevels =
        {
            ("building_kitchen", new[] { 4, 14, 22 }), ("building_fish_pond", new[] { 5, 15, 24 }),
            ("building_milk_farm", new[] { 6, 16, 26 }), ("building_tea_garden", new[] { 7, 17, 28 }),
        };

        private static readonly (string Id, int Level, string Stage)[] FeatureTable =
        {
            (FeatureRules.Characters, 2, ""), (FeatureRules.Inventory, 2, ""), (FeatureRules.Story, 2, ""),
            (FeatureRules.Gacha, 3, ""), (FeatureRules.Formation, 3, ""), (FeatureRules.AutoArrange, 3, ""),
            (FeatureRules.Build, 4, ""), (FeatureRules.Hot, 4, ""), (FeatureRules.Missions, 4, ""), (FeatureRules.Shop, 4, ""),
            (FeatureRules.Fishing, 9, ""), (FeatureRules.Trend, 10, ""), (FeatureRules.Decor, 11, ""), (FeatureRules.Floor2, 12, ""),
            (FeatureRules.Ascend, 0, "st_1_10"), (FeatureRules.Hard, 0, "st_2_10"),
        };

        private static readonly (string Key, string Vi, string En)[] UiTexts =
        {
            ("gate.level", "Mở ở cấp {0}", "Unlocks at level {0}"),
            ("gate.stage", "Thắng {0} để mở", "Win {0} to unlock"),
            ("level.up_item", " · +{0} {1}", " · +{0} {1}"),
            ("level.up_open", "Mở: {0}", "Unlocked: {0}"),
            ("level.up_building", "{0} cấp {1}", "{0} Lv {1}"),
            ("feature.characters", "Nhân vật", "Characters"), ("feature.inventory", "Kho đồ", "Inventory"), ("feature.story", "Cốt truyện", "Story"),
            ("feature.gacha", "Gacha", "Gacha"), ("feature.formation", "Đội hình", "Formation"), ("feature.auto_arrange", "Tự xếp", "Auto arrange"),
            ("feature.build", "Xây dựng", "Build"), ("feature.hot", "Món hot", "Hot dishes"), ("feature.missions", "Nhiệm vụ", "Missions"),
            ("feature.shop", "Shop", "Shop"), ("feature.fishing", "Câu cá", "Fishing"), ("feature.trend", "Món trend", "Trend dishes"),
            ("feature.decor", "Trang trí", "Decor"), ("feature.floor2", "Tầng 2", "Second floor"),
            ("characters.level_reason_potion", "Chưa đủ lọ EXP", "Not enough EXP potions"),
            ("mail.source_build", "Quà xây công trình", "Building gift"),
        };

        public static void Apply()
        {
            foreach (var (key, vi, en) in UiTexts) ProjectSetup.AddTextRow("UI", key, vi, en);
            CreateItems();
            CreateStoryCharacters();
            ChessDataSetup.Rename("Names", $"{Heroine}.name", "Nữ chính [TẠM]", "Heroine [TEMP]", "Nữ chính", "Heroine");
            WriteNewGameAndBanner();
            WriteCafe();
            WriteFeatures();
            // LevelConfig đổi bộ field: số demo nằm ở field initializer, ghi lại để file .asset có đủ field mới và bỏ field cũ.
            EditorUtility.SetDirty(Load<LevelConfig>(ProjectSetup.LevelConfigPath));
            AssetDatabase.SaveAssets();
            ProjectSetup.WireBootScene();
            ServerDataExport.Export();
            Debug.Log("DemoDataSetup: done.");
        }

        private static void CreateItems()
        {
            var items = ItemTable.Select(row =>
            {
                ProjectSetup.AddTextRow("UI", $"item.{row.Id}.name", row.Vi, row.En);
                ProjectSetup.AddTextRow("UI", $"item.{row.Id}.desc", row.DescVi, row.DescEn);
                ProjectSetup.AddTextRow("UI", $"item.{row.Id}.source", row.SourceVi, row.SourceEn);
                var item = ProjectSetup.CreateItem($"{ProjectSetup.ItemsFolder}/{row.Id}.asset", row.Id, row.Group, "", ProjectSetup.LoadItemIcon(row.Icon));
                Write(item, ("_expValue", row.Exp));
                return (Object)item;
            }).ToList();
            ProjectSetup.AddMissingObjects(Load<ItemCatalog>(ProjectSetup.ItemCatalogPath), "_items", items);
        }

        // Chỉ điền con chưa có class: chỉ số, chiêu, hình user đã chỉnh trong Inspector không bị đè. ProjectSetup.Run cũng gọi.
        internal static void CreateStoryCharacters()
        {
            var characters = StoryCharacters.Select(row =>
            {
                ProjectSetup.AddTextRow("Names", $"{row.Id}.name", row.Vi, row.En);
                var character = ProjectSetup.CreateCharacter(row.Id);
                if (character.ChessClass != ChessClass.None) return (Object)character;
                var look = LoadCharacter(row.LookOf);
                ProjectSetup.Apply(character, so =>
                {
                    so.FindProperty("_storyOnly").boolValue = true;
                    ChessDataSetup.WriteStats(so, row.Class, row.Hp, row.Attack, row.Crit);
                    ChessDataSetup.WriteSkills(so, row.Skills);
                    so.FindProperty("_attackWindUp").floatValue = row.WindUp;
                    so.FindProperty("_attackLunge").floatValue = row.Lunge;
                    so.FindProperty("_portrait").objectReferenceValue = look.Portrait;
                    so.FindProperty("_battleSprite").objectReferenceValue = look.BattleSprite;
                    so.FindProperty("_animations").objectReferenceValue = look.Animations;
                    so.FindProperty("_ultimateCutscene").objectReferenceValue = look.UltimateCutscene;
                });
                EditorUtility.SetDirty(character);
                return character;
            }).ToList();
            ProjectSetup.AddMissingObjects(Load<CharacterCatalog>(ProjectSetup.CatalogPath), "_items", characters);
        }

        private static void WriteNewGameAndBanner()
        {
            var banner = Load<GachaBannerDefinition>(ProjectSetup.BannerPath);
            WriteList(banner, "_characters", banner.Characters.Where(c => c != null && c.Id != OldKing).ToArray<Object>());
            var config = Load<NewGameConfig>(ProjectSetup.NewGameConfigPath);
            WriteList(config, "_starterCharacters", LoadCharacter(Cat), LoadCharacter(Heroine));
            Write(config, ("_firstPullCharacter", LoadCharacter("char_mam_tom")), ("_firstPullBanner", banner));
        }

        private static void WriteCafe()
        {
            foreach (var (file, levels) in BuildingLevels)
            {
                var building = Load<BuildingDefinition>($"{CafeData}/{file}.asset");
                for (var i = 0; i < levels.Length; i++) Write(building, ($"_levels.Array.data[{i}].PlayerLevel", levels[i]));
                // Bếp đầu tiên xong gần như ngay cho bài hướng dẫn; farm đầu tiên có sẵn 10 nguyên liệu để dạy thu hoạch.
                if (building.Kind == BuildingKind.Kitchen) Write(building, ("_levels.Array.data[0].Seconds", 3));
                else Write(building, ("_firstBuildGift", 10));
            }

            Write(Load<GuestDefinition>($"{CafeData}/guest_01.asset"), ("_playerLevel", 8));
            Write(Load<CafeConfig>(CafeDataSetup.ConfigPath), ("_firstCookSeconds", 10));
            EditorUtility.SetDirty(Load<CafeConfig>(CafeDataSetup.ConfigPath));
        }

        private static void WriteFeatures()
        {
            var config = ProjectSetup.GetOrCreateAsset<FeatureUnlockConfig>(ProjectSetup.FeatureConfigPath, null);
            Write(config, ("_features.Array.size", FeatureTable.Length));
            for (var i = 0; i < FeatureTable.Length; i++)
            {
                var (id, level, stage) = FeatureTable[i];
                var line = $"_features.Array.data[{i}].";
                Write(config, (line + "Id", id), (line + "PlayerLevel", level),
                    (line + "Stage", stage == "" ? null : Load<GameDefinition>($"{ChessDataSetup.StagesFolder}/{stage}.asset")));
            }
        }

        private static void WriteList(Object asset, string field, params Object[] values)
        {
            var array = new SerializedObject(asset).FindProperty(field);
            var old = Enumerable.Range(0, array.arraySize).Select(i => array.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
            if (old.SequenceEqual(values)) return;
            Debug.Log($"DemoDataSetup: {asset.name}.{field}: [{string.Join(", ", old.Select(Show))}] -> [{string.Join(", ", values.Select(Show))}]");
            ProjectSetup.Apply(asset, so => ProjectSetup.SetObjects(so.FindProperty(field), values));
            EditorUtility.SetDirty(asset);
        }

        // Ghi từng field và in giá trị cũ của field nào thật sự đổi.
        private static void Write(Object asset, params (string Path, object Value)[] rows)
        {
            var so = new SerializedObject(asset);
            foreach (var (path, value) in rows)
            {
                var property = so.FindProperty(path) ?? throw new InvalidOperationException($"{asset.name}: no field {path}");
                var old = property.propertyType == SerializedPropertyType.ObjectReference ? property.objectReferenceValue : property.boxedValue;
                var wanted = value is Object or null ? value : Convert.ChangeType(value, old.GetType());
                if (value is Object or null ? (Object)old == (Object)value : old.Equals(wanted)) continue;
                Debug.Log($"DemoDataSetup: {asset.name}.{path}: {Show(old)} -> {Show(wanted)}");
                if (value is Object or null) property.objectReferenceValue = (Object)value;
                else property.boxedValue = wanted;
            }

            if (so.ApplyModifiedPropertiesWithoutUndo()) EditorUtility.SetDirty(asset);
        }

        private static string Show(object value) => value is Object o && o != null ? o.name : value?.ToString() ?? "null";

        private static CharacterDefinition LoadCharacter(string id) => Load<CharacterDefinition>(ProjectSetup.CharacterPath(id));

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new System.IO.FileNotFoundException($"DemoDataSetup: missing {typeof(T).Name} at {path}");
        }
    }
}
