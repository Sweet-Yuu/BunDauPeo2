using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BunDauPeo.Boot;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Gacha;
using BunDauPeo.Items;
using BunDauPeo.Missions;
using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using ItemGroup = BunDauPeo.Rules.ItemGroup;

namespace BunDauPeo.EditorTools
{
    // Chạy lại được: asset đã có thì giữ nguyên, để không ghi đè số bạn đã chỉnh trong Inspector.
    public static class ProjectSetup
    {
        public const string BootScenePath = "Assets/_Project/_Scenes/Boot.unity";
        public const string CatalogPath = "Assets/_Project/Characters/Data/new/CharacterCatalog.asset";
        public const string NewGameConfigPath = "Assets/_Project/Boot/Data/new/NewGameConfig.asset";
        public const string TitleScenePath = "Assets/_Project/_Scenes/Title.unity";
        public const string RestaurantScenePath = "Assets/_Project/_Scenes/Restaurant.unity";
        public const string BattleScenePath = "Assets/_Project/_Scenes/Battle.unity";
        // Chỉ để vá scene chưa có giá trị; số đang dùng nằm trong Boot.unity, chỉnh ở Inspector.
        private const float DefaultTextLoadTimeoutSeconds = 15f;
        // Ba scene cũ đã thành panel trong Restaurant.unity (UI hub); Run xoá chúng bằng AssetDatabase.DeleteAsset khi còn.
        public static readonly string[] RemovedScenePaths =
        {
            "Assets/_Project/_Scenes/Gacha.unity", "Assets/_Project/_Scenes/Characters.unity", "Assets/_Project/_Scenes/StageSelect.unity",
        };
        public const string BannerPath ="Assets/_Project/Gacha/Data/new/banner_standard.asset";
        public const string BannerCatalogPath = "Assets/_Project/Gacha/Data/new/GachaBannerCatalog.asset";
        public const string RestaurantConfigPath = "Assets/_Project/Restaurant/Data/new/RestaurantConfig.asset";
        public const string UpgradeCatalogPath = "Assets/_Project/Restaurant/Data/new/UpgradeCatalog.asset";
        public const string FurnitureCatalogPath = "Assets/_Project/Restaurant/Data/new/FurnitureCatalog.asset";
        public const string CombatConfigPath = "Assets/_Project/Combat/Data/new/CombatConfig.asset";
        public const string StageCatalogPath = "Assets/_Project/Combat/Data/new/StageCatalog.asset";
        public const string ChapterCatalogPath = "Assets/_Project/Combat/Data/new/ChapterCatalog.asset";
        public const string MissionCatalogPath = "Assets/_Project/Missions/Data/new/MissionCatalog.asset";
        private const string MissionsFolder = "Assets/_Project/Missions/Data/new/Missions";
        public const string StarConfigPath = "Assets/_Project/Characters/Data/new/StarConfig.asset";
        public const string ChessBattleScenePath = "Assets/_Project/_Scenes/ChessBattle.unity";
        public const string ChessConfigPath = "Assets/_Project/Characters/Data/new/ChessConfig.asset";
        public const string LevelConfigPath = "Assets/_Project/Characters/Data/new/LevelConfig.asset";
        public const string ItemCatalogPath = "Assets/_Project/Items/Data/new/ItemCatalog.asset";
        // Catalog thử chỉ cho Editor/dev (spec Item 5.4), không gán vào Boot, không xuất ra server.
        public const string DevItemCatalogPath = "Assets/_Project/Items/Data/new/ItemCatalog_Dev_PH.asset";
        private const string ItemsFolder = "Assets/_Project/Items/Data/new/Items";
        private const string DevItemsFolder = "Assets/_Project/Items/Data/new/Dev";

        private const string CharacterData = "Assets/_Project/Characters/Data/new";
        private const string SkillsFolder = CharacterData + "/Skills";
        private const string CharactersFolder = CharacterData + "/Characters";
        private const string PortraitSprite = "UI/Skin/UISprite.psd";
        private const string IconSprite = "UI/Skin/Knob.psd";

        private static readonly (string File, SkillKind Kind, SkillTarget Target, SkillEffect Effect, float Power, int Cooldown, int Energy)[] SkillTable =
        {
            ("BasicStrike", SkillKind.Basic, SkillTarget.SingleEnemy, SkillEffect.Damage, 1.0f, 0, 0),
            ("PowerStrike", SkillKind.Skill, SkillTarget.SingleEnemy, SkillEffect.Damage, 1.8f, 3, 0),
            ("Heal", SkillKind.Skill, SkillTarget.SingleAlly, SkillEffect.Heal, 1.2f, 4, 0),
            ("Finisher", SkillKind.Ultimate, SkillTarget.AllEnemies, SkillEffect.Damage, 2.5f, 0, 100),
        };

        private static readonly (string Id, Rarity Rarity, CharacterClass Class, int Hp, int Atk, int Def, int Spd, int Cook, int Serve, int Cashier, string Skill)[] CharacterTable =
        {
            ("char_nem_chua", Rarity.R, CharacterClass.Fighter, 800, 80, 40, 100, 30, 20, 10, "PowerStrike"),
            ("char_cha_com", Rarity.R, CharacterClass.Marksman, 900, 70, 50, 95, 20, 30, 10, "PowerStrike"),
            ("char_dau_phu", Rarity.R, CharacterClass.Support, 1000, 60, 60, 90, 10, 20, 30, "Heal"),
            ("char_mam_tom", Rarity.SR, CharacterClass.Mage, 1000, 110, 50, 110, 50, 30, 20, "PowerStrike"),
            ("char_long_doi", Rarity.SR, CharacterClass.Tank, 1200, 90, 70, 100, 30, 50, 20, "Heal"),
            ("char_bun_la", Rarity.SSR, CharacterClass.Fighter, 1400, 130, 80, 120, 60, 50, 50, "PowerStrike"),
        };

        private const string RestaurantData = "Assets/_Project/Restaurant/Data/new";

        // Số mẫu của spec Restaurant 3.2 (món, khách, sự cố) và 3.4 (nâng cấp).
        private static readonly (string File, long Price, float CookSeconds)[] DishTable =
        {
            ("Dish_BunDauMamTom", 20, 6f),
            ("Dish_ChaCom", 15, 4f),
            ("Dish_NemChuaRan", 25, 5f),
            // Ba món mở bằng nâng cấp Thực đơn mở món ở Lv6/12/18 (spec redesign 5.1; giá và giây nấu CHỜ USER DUYỆT).
            ("Dish_DoiSun", 30, 7f),
            ("Dish_ThitChanGioLuoc", 40, 8f),
            ("Dish_LongLuoc", 35, 6f),
        };

        private static readonly (string File, float Weight, float Patience, float Pay)[] CustomerTable =
        {
            ("Customer_Normal", 6f, 40f, 1.0f),
            ("Customer_Gourmet", 3f, 30f, 1.5f),
            ("Customer_Hurry", 1f, 20f, 1.2f),
        };

        private static readonly (string Id, UpgradeEffect Effect, float[] Values, long[] Coins, int[] Gates)[] UpgradeTable =
        {
            ("up_tables", UpgradeEffect.Tables, new[] { 4f, 5f, 6f, 7f, 8f }, new[] { 300L, 600, 1200, 2400, 4800 }, new[] { 2, 6, 10, 14, 18 }),
            ("up_cook_slots", UpgradeEffect.CookSlots, new[] { 2f, 3f }, new[] { 500L, 1500 }, new[] { 6, 14 }),
            ("up_serve_slots", UpgradeEffect.ServeSlots, new[] { 2f, 3f }, new[] { 500L, 1500 }, new[] { 6, 14 }),
            ("up_cashier_slots", UpgradeEffect.CashierSlots, new[] { 2f, 3f }, new[] { 500L, 1500 }, new[] { 6, 14 }),
            ("up_arrivals", UpgradeEffect.ArrivalInterval, new[] { 0.9f, 0.81f, 0.73f, 0.66f, 0.59f }, new[] { 300L, 600, 1200, 2400, 4800 }, new[] { 2, 6, 10, 14, 18 }),
            ("up_prices", UpgradeEffect.DishPrice, new[] { 1.1f, 1.2f, 1.3f, 1.4f, 1.5f }, new[] { 400L, 800, 1600, 3200, 6400 }, new[] { 2, 6, 10, 14, 18 }),
            // Spec redesign 5.1: chi phí Coin ≈ 300 × 2^(n−1); cổng cấp người chơi Lv 2/6/10/14/18.
            ("up_cook_speed", UpgradeEffect.CookSpeed, new[] { 0.9f, 0.8f, 0.7f, 0.6f, 0.5f }, new[] { 300L, 600, 1200, 2400, 4800 }, new[] { 2, 6, 10, 14, 18 }),
            ("up_serve_speed", UpgradeEffect.ServeSpeed, new[] { 0.9f, 0.8f, 0.7f, 0.6f, 0.5f }, new[] { 300L, 600, 1200, 2400, 4800 }, new[] { 2, 6, 10, 14, 18 }),
            ("up_cashier_speed", UpgradeEffect.CashierSpeed, new[] { 0.9f, 0.8f, 0.7f, 0.6f, 0.5f }, new[] { 300L, 600, 1200, 2400, 4800 }, new[] { 2, 6, 10, 14, 18 }),
            ("up_waiting_line", UpgradeEffect.WaitingLine, new[] { 6f, 8f, 10f, 12f, 14f }, new[] { 300L, 600, 1200, 2400, 4800 }, new[] { 2, 6, 10, 14, 18 }),
            // Thực đơn mở món: món 4, 5, 6 ở Lv6/12/18; chi phí CHỜ USER DUYỆT.
            ("up_menu_dishes", UpgradeEffect.MenuDishes, new[] { 4f, 5f, 6f }, new[] { 600L, 1200, 2400 }, new[] { 6, 12, 18 }),
        };

        // Số khởi điểm nội thất (spec Nội thất 2, 3): mua tối đa 5 lần, chậu 3 điểm 200 Coin, kệ 5 điểm 450 Coin; món chức năng không bán.
        private static readonly (string Id, FurnitureKind Kind, int W, int H, int Points, long Cost, int Max, Color Tint, Vector2[] Spots, Vector2[] ServeSpots)[] FurnitureTable =
        {
            ("table", FurnitureKind.Table, 2, 1, 0, 0L, 0, new Color(0.65f, 0.45f, 0.25f), new Vector2[0], new Vector2[0]),
            ("kitchen", FurnitureKind.Kitchen, 3, 1, 0, 0L, 0, new Color(0.55f, 0.55f, 0.6f),
                new[] { new Vector2(0.5f, 1.5f), new Vector2(1.5f, 1.5f), new Vector2(2.5f, 1.5f) },
                new[] { new Vector2(1.5f, 2.5f), new Vector2(2.5f, 2.5f), new Vector2(0.5f, 2.5f) }),
            ("cashier", FurnitureKind.Cashier, 2, 1, 0, 0L, 0, new Color(0.8f, 0.65f, 0.2f),
                new[] { new Vector2(0.5f, 1.5f), new Vector2(1.5f, 1.5f), new Vector2(1f, 2.5f) }, new Vector2[0]),
            ("plant", FurnitureKind.Decor, 1, 1, 3, 200L, 5, new Color(0.3f, 0.7f, 0.35f), new Vector2[0], new Vector2[0]),
            ("shelf", FurnitureKind.Decor, 2, 1, 5, 450L, 5, new Color(0.6f, 0.4f, 0.3f), new Vector2[0], new Vector2[0]),
        };

        // Nội thất chất lượng (spec redesign 4.2): mỗi mục 2 món rẻ nhất, điểm 40/60 (Thời tiết xấu 50/50). Giá Coin CHỜ USER DUYỆT.
        // Cleaning: độ bẩn giảm mỗi giây (spec 4.4). Mua tối đa 1 mỗi món; hình tạm là khối màu (_PH sau).
        private static readonly (string Id, QualityCategory Category, int Points, long Cost, int Level, float Cleaning, int W, int H, Color Tint)[] QualityFurnitureTable =
        {
            ("broom", QualityCategory.Hygiene, 40, 200L, 2, 0.05f, 1, 1, new Color(0.55f, 0.75f, 0.85f)),
            ("robot_vacuum", QualityCategory.Hygiene, 60, 3000L, 10, 0.15f, 1, 1, new Color(0.7f, 0.85f, 0.95f)),
            ("alarm_bell", QualityCategory.Safety, 40, 400L, 4, 0f, 1, 1, new Color(0.85f, 0.35f, 0.3f)),
            ("camera", QualityCategory.Safety, 60, 900L, 5, 0f, 1, 1, new Color(0.45f, 0.45f, 0.5f)),
            ("waiting_chairs", QualityCategory.Waiting, 40, 500L, 5, 0f, 2, 1, new Color(0.75f, 0.55f, 0.35f)),
            ("toilet", QualityCategory.Waiting, 60, 2000L, 10, 0f, 2, 1, new Color(0.85f, 0.85f, 0.9f)),
            ("water_cooler", QualityCategory.Drinks, 40, 300L, 2, 0f, 1, 1, new Color(0.4f, 0.65f, 0.9f)),
            ("cold_bar", QualityCategory.Drinks, 60, 3500L, 14, 0f, 2, 1, new Color(0.3f, 0.55f, 0.8f)),
            ("tv_speaker", QualityCategory.Entertainment, 40, 1000L, 7, 0f, 1, 1, new Color(0.25f, 0.25f, 0.3f)),
            ("karaoke", QualityCategory.Entertainment, 60, 4000L, 12, 0f, 2, 1, new Color(0.7f, 0.35f, 0.7f)),
            ("umbrella_stand", QualityCategory.BadWeather, 50, 250L, 3, 0f, 1, 1, new Color(0.35f, 0.5f, 0.75f)),
            ("towel_tray", QualityCategory.BadWeather, 50, 350L, 4, 0f, 1, 1, new Color(0.9f, 0.9f, 0.8f)),
        };

        // Quà nội thất mức 4 của khách quen (Phiên 5d): không bán, MaxOwned 1, vào Kho khi mở đoạn 4. Điểm Trang trí 8 là số TẠM chờ user duyệt; hình tạm là khối màu (đổi qua FurnitureArt).
        private static readonly (string Id, int Points, Color Tint, string Customer)[] StoryGiftTable =
        {
            ("gift_flower_pot", 8, new Color(0.95f, 0.55f, 0.65f), "Iconic_CoMai"),
            ("gift_helmet", 8, new Color(0.85f, 0.35f, 0.25f), "Iconic_ChuTu"),
            ("gift_word_board", 8, new Color(0.35f, 0.45f, 0.35f), "Iconic_ThayKhoa"),
        };

        private const string CombatData = "Assets/_Project/Combat/Data/new";

        // Số mẫu của spec Combat 3.5. Đánh thường của quái dùng lại Skill_BasicStrike của nhân vật.
        private static readonly (string File, SkillKind Kind, SkillTarget Target, SkillEffect Effect, float Power, int Cooldown, int Energy)[] EnemySkillTable =
        {
            ("Claw", SkillKind.Skill, SkillTarget.SingleEnemy, SkillEffect.Damage, 1.8f, 3, 0),
            ("Roar", SkillKind.Skill, SkillTarget.AllEnemies, SkillEffect.Damage, 1.0f, 3, 0),
        };

        private static readonly (string File, int Hp, int Atk, int Def, int Spd, string Skill, bool Boss)[] EnemyTable =
        {
            ("Enemy_Fly", 500, 60, 30, 90, null, false),
            ("Enemy_Rat", 900, 85, 45, 100, null, false),
            ("Enemy_Roach", 1300, 110, 60, 85, "Claw", false),
            ("Enemy_RoachElite", 2200, 150, 85, 95, "Claw", false),
            ("Enemy_RatChief", 2600, 110, 50, 100, "Claw", true),
            ("Enemy_RatKing", 7000, 135, 70, 105, "Roar", true),
        };

        // Đợt là danh sách file quái; thưởng là Gem.
        // Demo (D-020, spec demo-stop-points mục 2): 2 chương × 10 màn đánh, màn 10 là thủ lĩnh. Số đợt/quái/thưởng là SỐ TẠM, chốt bằng mô phỏng cân bằng.
        private static readonly (string Id, StageKind Kind, string[][] Waves, int Stamina, long FirstGem, long RepeatGem)[] StageTable =
        {
            Battle("st_1_1", 150, "Fly Fly"),
            Battle("st_1_2", 150, "Fly Fly", "Fly Fly Fly"),
            Battle("st_1_3", 150, "Fly Rat", "Rat Rat", "Fly Rat Rat"),
            Battle("st_1_4", 150, "Fly Fly Rat", "Rat Rat"),
            Battle("st_1_5", 200, "Rat Rat", "Fly Rat Rat"),
            Battle("st_1_6", 200, "Fly Rat", "Rat Rat"),
            Battle("st_1_7", 200, "Rat Rat", "Roach Rat"),
            Battle("st_1_8", 200, "Roach Rat", "Rat Rat Rat"),
            Battle("st_1_9", 200, "Roach Rat", "Roach Rat Rat"),
            Battle("st_1_10", 500, "Rat Rat", "Roach Rat", "RatChief"),
            Battle("st_2_1", 250, "Roach RoachElite RoachElite", "RoachElite RoachElite RoachElite"),
            Battle("st_2_2", 250, "RoachElite RoachElite RoachElite Rat", "Roach RoachElite RoachElite Roach"),
            Battle("st_2_3", 250, "Roach RoachElite RoachElite Rat", "RoachElite RoachElite RoachElite"),
            Battle("st_2_4", 250, "RoachElite RoachElite Roach Roach", "RoachElite RoachElite RoachElite"),
            Battle("st_2_5", 250, "RoachElite RoachElite Roach Roach", "RoachElite RoachElite RoachElite"),
            Battle("st_2_6", 250, "RoachElite RoachElite RoachElite Roach", "RoachElite RoachElite Roach Roach Roach"),
            Battle("st_2_7", 250, "RoachElite RoachElite RoachElite Roach", "RoachElite RoachElite RoachElite Roach Roach"),
            Battle("st_2_8", 250, "RoachElite RoachElite RoachElite", "RoachElite RoachElite Roach Roach", "RoachElite RoachElite RoachElite Roach"),
            Battle("st_2_9", 250, "RoachElite RoachElite RoachElite", "RoachElite RoachElite Roach Roach", "RoachElite RoachElite RoachElite Roach"),
            Battle("st_2_10", 500, "RoachElite RoachElite RoachElite", "RoachElite RoachElite RoachElite RoachElite", "RatKing"),
        };

        // "Fly Rat" = một đợt gồm Enemy_Fly và Enemy_Rat. Đánh lại = thưởng gốc, Gem 1/5 (làm tròn lên 30).
        private static (string, StageKind, string[][], int, long, long) Battle(string id, long gem, params string[] waves) =>
            (id, StageKind.Battle, waves.Select(w => w.Split(' ').Select(e => "Enemy_" + e).ToArray()).ToArray(), 10, gem, Math.Max(30, gem / 5));

        // Bảng chapter tạm (spec Nhiều chương mục 8): thứ tự dòng và thứ tự màn trong dòng ghép thành StageCatalog phẳng, nên
        // phải khớp thứ tự StageTable (Cốt truyện sửa bảng này, không sửa code). Màn thủ lĩnh: màn đánh cuối của mỗi chương.
        private static readonly (string Id, int Part, int Number, Color Tint, string[] Stages)[] ChapterTable =
        {
            ("ch0_1", 0, 1, new Color(0.30f, 0.45f, 0.35f), StageIds(1)),
            ("ch0_2", 0, 2, new Color(0.45f, 0.38f, 0.28f), StageIds(2)),
        };

        private static string[] StageIds(int chapter) => Enumerable.Range(1, 10).Select(i => $"st_{chapter}_{i}").ToArray();

        private static readonly string[] BossStageIds = { "st_1_10", "st_2_10" };

        private static readonly string[] StarterIds = { "char_nem_chua", "char_cha_com", "char_dau_phu", "char_long_doi", "char_mam_tom" };

        [MenuItem("Tools/BunDauPeo/Setup Project")]
        public static void Run()
        {
            EnsureFolderPath(CharacterData);
            EnsureFolderPath($"{CharacterData}/Skills");
            EnsureFolderPath($"{CharacterData}/Characters");

            var skills = SkillTable.ToDictionary(row => row.File, row => CreateSkill(row, $"{SkillsFolder}/Skill_{row.File}.asset"));
            var characters = CharacterTable.Select(row => CreateCharacter(row, skills)).ToArray();
            // Asset đã có từ trước field _stars không được init lại, nên điền riêng; số user đã chỉnh (khác 0) giữ nguyên.
            FillMissingStars(characters);
            FillMissingClass(characters);

            GetOrCreateAsset<CharacterCatalog>(CatalogPath, asset =>
                Apply(asset, so => SetObjects(so.FindProperty("_items"), characters)));

            GetOrCreateAsset<NewGameConfig>(NewGameConfigPath, asset => Apply(asset, so =>
            {
                // Tính trong init để asset đã có không bị ảnh hưởng khi Id nhân vật mẫu đã được đổi.
                var starters = StarterIds.Select(id => characters.Single(c => c.Id == id)).ToArray();
                var money = so.FindProperty("_startingCurrency");
                var lines = new[] { new CurrencyAmount(CurrencyType.Coin, 500), new CurrencyAmount(CurrencyType.Gem, 1500) };
                money.arraySize = lines.Length;
                for (var i = 0; i < lines.Length; i++)
                {
                    var element = money.GetArrayElementAtIndex(i);
                    element.FindPropertyRelative("Type").enumValueIndex = (int)lines[i].Type;
                    element.FindPropertyRelative("Amount").longValue = lines[i].Amount;
                }

                SetObjects(so.FindProperty("_starterCharacters"), starters);
            }));

            EnsureFolderPath("Assets/_Project/Gacha/Data/new");
            var banner = GetOrCreateBanner(BannerPath, characters);
            GetOrCreateAsset<GachaBannerCatalog>(BannerCatalogPath, asset =>
                Apply(asset, so => SetObjects(so.FindProperty("_items"), new Object[] { banner })));

            // Số khởi điểm nằm ở field initializer của StarConfig; asset đã có thì giữ số bạn đã chỉnh.
            GetOrCreateAsset<StarConfig>(StarConfigPath, null);
            GetOrCreateAsset<LevelConfig>(LevelConfigPath, null);
            EnsureUiTuning();
            EnsureUiPalette();
            EnsureHardcodedTextKeys();
            EnsureFurnitureTextKeys();
            EnsureCombat2Data();
            CreateItemData();

            CreateRestaurantData();
            CreateCombatData();
            ChessDataSetup.Ensure();
            CreateMissionData();

            CreateBootScene();
            CreateTitleScene();
            CreateRestaurantScene();
            DeleteRemovedScenes();
            CreateBattleScene();
            CreateChessBattleScene();
            WireBootScene();
            ApplyBuildSettings();
            Debug.Log("ProjectSetup: done.");
        }

        // Run giữ scene Restaurant đã có, không dựng lại (xem ShouldBuildRestaurantScene).
        // Chỉ tạo/vá dữ liệu quán (không đụng scene): `unity run . -- -executeMethod BunDauPeo.EditorTools.ProjectSetup.ApplyRestaurantData`.
        public static void ApplyRestaurantData()
        {
            CreateRestaurantData();
        }

        // Item (Kattery v2 Task 1): danh mục, mảnh của nhân vật banner, catalog thử, chữ; rồi gán ItemCatalog vào Boot. Chạy lại được.
        // `unity run . -- -executeMethod BunDauPeo.EditorTools.ProjectSetup.SetupItems` (Editor đóng).
        public static void SetupItems()
        {
            CreateItemData();
            WireBootScene();
        }

        // shortcut: catalog thử có 1 Item mỗi nhóm (trừ Fragment) để xem màn Kho đồ trước khi Quán/Trận có nội dung; xoá khi spec Quán thêm Item thật.
        private static readonly (string Id, ItemGroup Group, string Vi, string En)[] DevItemTable =
        {
            ("item_dev_farm", ItemGroup.FarmIngredient, "Rau thử", "Test Greens"),
            ("item_dev_rare", ItemGroup.RareIngredient, "Nấm hiếm thử", "Test Rare Mushroom"),
            ("item_dev_dish", ItemGroup.Dish, "Món thử", "Test Dish"),
            ("item_dev_blueprint", ItemGroup.Blueprint, "Bản thiết kế thử", "Test Blueprint"),
            ("item_dev_ascension", ItemGroup.AscensionMaterial, "Đá thăng cấp thử", "Test Ascension Stone"),
            ("item_dev_ticket", ItemGroup.SweepTicket, "Vé quét thử", "Test Sweep Ticket"),
        };

        // Item của trận cờ (spec Trận cờ 8). Tên và hình là tạm, user đổi ở asset và bảng chữ.
        private static readonly (string Id, ItemGroup Group, string Icon, string Vi, string En, string DescVi, string DescEn, string SourceVi, string SourceEn)[] BattleItemTable =
        {
            ("item_rare_01", ItemGroup.RareIngredient, "RareMushroom", "Nấm rừng quý", "Wild Mushroom", "Nguyên liệu hiếm cho món ngon.", "A rare ingredient for fine dishes.", "Nhận từ: Bản đồ", "From: stages"),
            ("item_rare_02", ItemGroup.RareIngredient, "RareHoney", "Mật ong núi", "Mountain Honey", "Nguyên liệu hiếm cho món ngon.", "A rare ingredient for fine dishes.", "Nhận từ: Bản đồ", "From: stages"),
            ("item_ascension_01", ItemGroup.AscensionMaterial, "AscensionStone", "Đá thăng cấp", "Ascension Stone", "Dùng để thăng cấp nhân vật.", "Used to ascend characters.", "Nhận từ: thắng màn 1-10", "From: winning stage 1-10"),
            ("item_sweep_ticket", ItemGroup.SweepTicket, "SweepTicket", "Vé quét", "Sweep Ticket", "Nhận thưởng cố định của một màn đã thắng mà không cần đánh.", "Claims the every-win reward of a stage you have won, without a battle.", "Nhận từ: thắng màn lần đầu", "From: first wins"),
        };

        private const string ItemIconFolder = "Assets/_Project/Art/new/Items";

        // Mảnh: 1 Item mỗi nhân vật trong banner (item_frag_<id bỏ "char_">, spec Item 5.4). Asset đã có thì giữ (L-047); danh mục chỉ thêm mảnh còn thiếu.
        public static void CreateItemData()
        {
            EnsureFolderPath(ItemsFolder);
            EnsureFolderPath(DevItemsFolder);
            var icon = AssetDatabase.GetBuiltinExtraResource<Sprite>(IconSprite);
            var names = LocalizationEditorSettings.GetStringTableCollection("Names");
            string NameOf(string file, string code) =>
                ((StringTable)names.GetTable(code))?.GetEntry($"{file}.name")?.Value is { Length: > 0 } text ? text : file;

            var fragments = new List<Object>();
            var banner = AssetDatabase.LoadAssetAtPath<GachaBannerDefinition>(BannerPath);
            foreach (var character in banner != null ? banner.Characters : (IReadOnlyList<CharacterDefinition>)Array.Empty<CharacterDefinition>())
            {
                if (character == null) continue;
                // Theo tên file, không theo Id: Id Item nằm trong state người chơi nên đổi Id nhân vật không được sinh thêm mảnh thứ hai.
                var file = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(character));
                var id = "item_frag_" + (file.StartsWith("char_") ? file.Substring("char_".Length) : file);
                fragments.Add(CreateItem($"{ItemsFolder}/{id}.asset", id, ItemGroup.Fragment, character.Id, icon));
                var vi = NameOf(file, "vi");
                var en = NameOf(file, "en");
                AddTextRow("UI", $"item.{id}.name", $"Mảnh {vi}", $"{en} Fragment");
                AddTextRow("UI", $"item.{id}.desc", $"Dùng để nâng sao {vi}.", $"Used to raise {en}'s stars.");
                AddTextRow("UI", $"item.{id}.source", "Nhận từ: quay trùng nhân vật", "From: duplicate summons");
            }

            foreach (var row in BattleItemTable)
            {
                fragments.Add(CreateItem($"{ItemsFolder}/{row.Id}.asset", row.Id, row.Group, "", LoadItemIcon(row.Icon)));
                AddTextRow("UI", $"item.{row.Id}.name", row.Vi, row.En);
                AddTextRow("UI", $"item.{row.Id}.desc", row.DescVi, row.DescEn);
                AddTextRow("UI", $"item.{row.Id}.source", row.SourceVi, row.SourceEn);
            }

            AddMissingObjects(GetOrCreateAsset<ItemCatalog>(ItemCatalogPath, null), "_items", fragments);

            var devItems = new List<Object>();
            foreach (var row in DevItemTable)
            {
                devItems.Add(CreateItem($"{DevItemsFolder}/{row.Id}.asset", row.Id, row.Group, "", icon));
                AddTextRow("UI", $"item.{row.Id}.name", row.Vi, row.En);
                AddTextRow("UI", $"item.{row.Id}.desc", "Item thử cho Editor.", "Test item for the Editor.");
                AddTextRow("UI", $"item.{row.Id}.source", "Nhận từ: nút DEV", "From: DEV button");
            }

            AddMissingObjects(GetOrCreateAsset<ItemCatalog>(DevItemCatalogPath, null), "_items", devItems);
            AssetDatabase.SaveAssets();
        }

        private static Sprite LoadItemIcon(string name)
        {
            var path = $"{ItemIconFolder}/{name}_PH_128x128.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // Chương 1: thưởng một lần thêm 1 vé quét; 1-10 thưởng cố định thêm 1 nguyên liệu thăng cấp. Coin/Gem giữ nguyên.
        // Chạy tay đúng một lần, không nằm trong Run: sau đó user tự xếp thưởng, Run không được ghi đè.
        // `unity run . -- -executeMethod BunDauPeo.EditorTools.ProjectSetup.AddSampleStageItems` (Editor đóng).
        public static void AddSampleStageItems()
        {
            for (var i = 1; i <= 10; i++)
            {
                var stage = AssetDatabase.LoadAssetAtPath<StageDefinition>($"{ChessDataSetup.StagesFolder}/st_1_{i}.asset");
                if (stage == null) continue;
                Apply(stage, so =>
                {
                    AddItemLine(so.FindProperty("_firstClearItems"), "item_sweep_ticket");
                    if (i == 10) AddItemLine(so.FindProperty("_repeatItems"), "item_ascension_01");
                });
                EditorUtility.SetDirty(stage);
            }

            AssetDatabase.SaveAssets();
        }

        private static void AddItemLine(SerializedProperty lines, string id)
        {
            for (var i = 0; i < lines.arraySize; i++)
                if (lines.GetArrayElementAtIndex(i).FindPropertyRelative("Id").stringValue == id) return;
            lines.arraySize++;
            var line = lines.GetArrayElementAtIndex(lines.arraySize - 1);
            line.FindPropertyRelative("Id").stringValue = id;
            line.FindPropertyRelative("Count").longValue = 1;
        }

        // Chỉ nối thêm phần tử còn thiếu ở cuối: Item user/spec sau thêm vào danh mục không bị xoá khi chạy lại.
        private static void AddMissingObjects(Object asset, string field, List<Object> wanted)
        {
            var so = new SerializedObject(asset);
            var array = so.FindProperty(field);
            var have = new HashSet<Object>();
            for (var i = 0; i < array.arraySize; i++) have.Add(array.GetArrayElementAtIndex(i).objectReferenceValue);
            var added = false;
            foreach (var item in wanted)
            {
                if (have.Contains(item)) continue;
                array.arraySize++;
                array.GetArrayElementAtIndex(array.arraySize - 1).objectReferenceValue = item;
                added = true;
            }

            if (!added) return;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static ItemDefinition CreateItem(string path, string id, ItemGroup group, string characterId, Sprite icon) =>
            GetOrCreateAsset<ItemDefinition>(path, asset => Apply(asset, so =>
            {
                so.FindProperty("_id").stringValue = id;
                so.FindProperty("_group").enumValueIndex = (int)group;
                so.FindProperty("_nameKey").stringValue = $"item.{id}.name";
                so.FindProperty("_descKey").stringValue = $"item.{id}.desc";
                so.FindProperty("_sourceKey").stringValue = $"item.{id}.source";
                so.FindProperty("_icon").objectReferenceValue = icon;
                so.FindProperty("_characterId").stringValue = characterId;
            }));

        // L-075: đặt font dự phòng cho UiFont (Coiny thiếu ★ →) rồi đổi tại chỗ mọi chữ trong prefab và scene sang UiFont.
        // Không dựng lại bằng builder vì scene/prefab có phần user chỉnh tay (art, animation). Chạy lại được.
        // `unity run . -- -executeMethod BunDauPeo.EditorTools.ProjectSetup.ApplyUiFont` (Editor đóng).
        public static void ApplyUiFont()
        {
            // Đặt cả tên lẫn tham chiếu như Inspector làm; setter của importer không tự đánh dấu dirty nên phải SetDirty mới ghi vào .meta.
            var path = AssetDatabase.GetAssetPath(UiFont.Load());
            var folder = Path.GetDirectoryName(path).Replace('\\', '/');
            var fallbacks = new[] { "LiberationSans.ttf", "Inter-Regular.ttf" }.Select(file => AssetDatabase.LoadAssetAtPath<Font>($"{folder}/{file}")).ToArray();
            var importer = (TrueTypeFontImporter)AssetImporter.GetAtPath(path);
            if (importer.fontReferences == null || !importer.fontReferences.SequenceEqual(fallbacks))
            {
                importer.fontNames = new[] { "Coiny", "Liberation Sans", "Inter" };
                importer.fontReferences = fallbacks;
                EditorUtility.SetDirty(importer);
                importer.SaveAndReimport();
            }

            var font = UiFont.Load();
            var prefabPaths = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project" })
                .Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith(".prefab")).ToList();
            // Lượt 1 đổi chữ của chính prefab; lượt 2 chỉ còn chữ trong prefab lồng/variant mà prefab gốc chưa đổi, tránh override thừa.
            foreach (var includeInstances in new[] { false, true })
            {
                foreach (var prefabPath in prefabPaths)
                {
                    var root = PrefabUtility.LoadPrefabContents(prefabPath);
                    if (SetFont(root.GetComponentsInChildren<Text>(true), font, includeInstances)) PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            foreach (var scenePath in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/_Project/_Scenes" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                var roots = scene.GetRootGameObjects();
                var changed = SetFont(roots.SelectMany(root => root.GetComponentsInChildren<Text>(true)), font, true);
                // Chữ trong thế giới (tên quán, chấm món) là TextMesh: vật liệu của renderer phải là vật liệu của font.
                foreach (var mesh in roots.SelectMany(root => root.GetComponentsInChildren<TextMesh>(true)).Where(m => m.font != font))
                {
                    mesh.font = font;
                    mesh.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                    EditorUtility.SetDirty(mesh);
                    EditorUtility.SetDirty(mesh.GetComponent<MeshRenderer>());
                    changed = true;
                }

                if (changed) EditorSceneManager.SaveScene(scene);
            }
        }

        private static bool SetFont(IEnumerable<Text> texts, Font font, bool includeInstances)
        {
            var changed = false;
            foreach (var text in texts.Where(t => t.font != font && (includeInstances || !PrefabUtility.IsPartOfPrefabInstance(t))))
            {
                text.font = font;
                if (PrefabUtility.IsPartOfPrefabInstance(text)) PrefabUtility.RecordPrefabInstancePropertyModifications(text);
                EditorUtility.SetDirty(text);
                changed = true;
            }

            return changed;
        }

        // Thông số hiện/ẩn hộp (spec 5.6). Đã có thì giữ số user chỉnh trong Inspector. Chạy lại được.
        public const string PopupTweenPath = "Assets/_Project/UI/Resources/new/PopupTween.asset";

        public static void EnsurePopupTween()
        {
            GetOrCreateAsset<PopupTweenSettings>(PopupTweenPath, null);
            AssetDatabase.SaveAssets();
        }

        // Thông số hiệu ứng UI và số bố cục (D-022 bước 3+4). Đã có thì giữ số user chỉnh (L-047). Chạy lại được.
        public const string UiTuningPath = "Assets/_Project/UI/Resources/new/UiTuning.asset";

        public static void EnsureUiTuning()
        {
            GetOrCreateAsset<UiTuning>(UiTuningPath, null);
            AssetDatabase.SaveAssets();
        }

        // Bảng màu UI (D-022 bước 3+4, spec 4.3). Đã có thì giữ màu user chỉnh (L-047). Chạy lại được.
        public const string UiPalettePath = "Assets/_Project/UI/Resources/new/UiPalette.asset";

        public static void EnsureUiPalette()
        {
            GetOrCreateAsset<UiPalette>(UiPalettePath, null);
            AssetDatabase.SaveAssets();
        }

        // Chữ Anh trước đây viết cứng (D-022 bước 3+4, spec 4.5). Vi = En = chữ đang hiện; muốn dịch thì sửa trong bảng UI.
        // Key đã có thì giữ chữ đã sửa (L-047). Chạy lại được.
        public static readonly (string Key, string Text)[] HardcodedTextKeys =
        {
            ("combat.skill", "Skill"), ("combat.skill_cd", "Skill ({0})"), ("combat.ultimate", "Ultimate"), ("combat.ultimate_ready", "OK!"),
            ("currency.coin", "Coin"), ("currency.gem", "Gem"),
        };

        public static void EnsureHardcodedTextKeys()
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection("UI");
            foreach (var (key, text) in HardcodedTextKeys)
            {
                if (collection.SharedData.GetEntry(key) == null) collection.SharedData.AddKey(key);
                foreach (var code in new[] { "vi", "en" })
                {
                    var table = (StringTable)collection.GetTable(code);
                    if (table.GetEntry(key) != null) continue;
                    table.AddEntry(key, text);
                    EditorUtility.SetDirty(table);
                }
            }

            EditorUtility.SetDirty(collection.SharedData);
            AssetDatabase.SaveAssets();
        }

        // Combat 2 (Ẩm Chiến) Task 1: chữ tạm hai tiếng + Nội Tại mẫu. Chỉ thêm phần còn thiếu, không ghi đè chữ hay số user đã sửa (L-047, L-069).
        public static readonly (string Table, string Key, string Vi, string En)[] Combat2Text =
        {
            ("UI", "combat.class_assassin", "Sát thủ", "Assassin"),
        };

        // Nội Tại mẫu (dữ liệu tạm, user chỉnh sau): file nhân vật → tên, mô tả, % HP/Atk/Def/Spd. Số điền cùng lúc với dòng chữ, chỉ lần đầu.
        public static readonly (string File, string NameVi, string NameEn, string DescVi, string DescEn, float Hp, float Atk, float Def, float Spd)[] PassiveSamples =
        {
            ("char_nem_chua", "Chua Cay", "Sour Kick", "Tấn công +10%", "Attack +10%", 0, 10, 0, 0),
            ("char_cha_com", "Cốm Thơm", "Fragrant Grain", "Tốc độ +10%", "Speed +10%", 0, 0, 0, 10),
            ("char_dau_phu", "Mềm Lòng", "Soft Heart", "Máu +10%", "HP +10%", 10, 0, 0, 0),
            ("char_mam_tom", "Mùi Nồng", "Pungent", "Tấn công +15%", "Attack +15%", 0, 15, 0, 0),
            ("char_long_doi", "Da Dày", "Thick Skin", "Thủ +15%", "Defense +15%", 0, 0, 15, 0),
            ("char_bun_la", "Lá Mơ", "Herb Leaf", "Máu +10%, Thủ +10%", "HP +10%, Defense +10%", 10, 0, 10, 0),
        };

        public static void EnsureCombat2Data()
        {
            foreach (var (table, key, vi, en) in Combat2Text) AddTextRow(table, key, vi, en);

            foreach (var sample in PassiveSamples)
            {
                var character = AssetDatabase.LoadAssetAtPath<CharacterDefinition>($"{CharactersFolder}/{sample.File}.asset");
                if (character == null) continue;
                var names = LocalizationEditorSettings.GetStringTableCollection("Names");
                // Có dòng chữ rồi nghĩa là đã gieo mẫu: không đụng số user đã sửa.
                if (names.SharedData.GetEntry($"{sample.File}.passive") != null) continue;

                AddTextRow("Names", $"{sample.File}.passive", sample.NameVi, sample.NameEn);
                AddTextRow("Names", $"{sample.File}.passive_desc", sample.DescVi, sample.DescEn);
                Apply(character, so =>
                {
                    var passive = so.FindProperty("_passive");
                    passive.FindPropertyRelative("HpPercent").floatValue = sample.Hp;
                    passive.FindPropertyRelative("AttackPercent").floatValue = sample.Atk;
                    passive.FindPropertyRelative("DefensePercent").floatValue = sample.Def;
                    passive.FindPropertyRelative("SpeedPercent").floatValue = sample.Spd;
                });
                EditorUtility.SetDirty(character);
            }

            AssetDatabase.SaveAssets();
        }

        // 8be3186: thẻ Cửa hàng nội thất báo giá khi chưa mua được (FurnitureShopPanel). Key đã có thì giữ chữ đã sửa (L-047). Chạy lại được.
        public static void EnsureFurnitureTextKeys()
        {
            AddTextRow("UI", "furniture.need_coin", "Cần {0} Coin", "Need {0} Coin");
            AssetDatabase.SaveAssets();
        }

        internal static void AddTextRow(string tableName, string key, string vi, string en)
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

        // Nhãn nút Ultimate trong Battle.unity gắn LocalizedText (spec 4.5 T3). Vá tại chỗ (L-079); chạy lại không đổi gì.
        public static void PatchBattleUltimateLabel()
        {
            EnsureHardcodedTextKeys();
            var scene = EditorSceneManager.OpenScene(BattleScenePath, OpenSceneMode.Single);
            var button = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Button>(true)).Single(b => b.name == "UltimateButton");
            var label = button.GetComponentInChildren<Text>(true);
            if (label.GetComponent<LocalizedText>() != null) return;
            label.gameObject.AddComponent<LocalizedText>().SetKey("combat.ultimate");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // Hiện/ẩn 16 hộp ở Quán (spec bước 3+4 mục 5.2). Vá tại chỗ Restaurant.unity (L-079): chỉ thêm component còn thiếu và đặt _box. Chạy lại được.
        public static readonly string[] PopupMotionRoots =
        {
            "ResetConfirmRoot", "DeleteAccountRoot", "ItchLogoutRoot", "EventPopupRoot", "SmallConfirmRoot", "NotifyPopup",
            "IconicIntroRoot", "StoryUnlockRoot", "LevelUpPopupRoot", "ProfilePopup", "StaminaCapConfirmRoot", "HistoryPopup",
            "StoryPlayerRoot", "MemoryGameRoot", "WordleGameRoot", "ConnectGameRoot",
        };

        public static void EnsurePopupMotion()
        {
            var scene = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Single);
            WirePopupMotion(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // Hộp kín màn chỉ mờ (_box trống); hộp có nền riêng chỉ định tên hộp; còn lại hộp là con duy nhất.
        public static void WirePopupMotion(Scene scene)
        {
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            foreach (var name in PopupMotionRoots)
            {
                var root = all.Single(t => t.name == name).gameObject;
                var box = name switch
                {
                    "StoryPlayerRoot" or "MemoryGameRoot" or "WordleGameRoot" or "ConnectGameRoot" => null,
                    "ProfilePopup" => (RectTransform)root.transform.Find("ProfileBox_PH_1500x800"),
                    "NotifyPopup" => (RectTransform)root.transform.Find("NotifyBox_PH_640x560"),
                    _ => root.transform.childCount == 1
                        ? (RectTransform)root.transform.GetChild(0)
                        : throw new InvalidOperationException($"{name}: expected exactly one child box, found {root.transform.childCount}."),
                };
                if (box == null && name is "ProfilePopup" or "NotifyPopup") throw new InvalidOperationException($"{name}: box child not found.");
                if (root.GetComponent<CanvasGroup>() == null) root.AddComponent<CanvasGroup>();
                var motion = root.GetComponent<PopupMotion>();
                if (motion == null) motion = root.AddComponent<PopupMotion>();
                var so = new SerializedObject(motion);
                var prop = so.FindProperty("_box");
                if (prop.objectReferenceValue == box) continue;
                prop.objectReferenceValue = box;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        [MenuItem("Tools/BunDauPeo/Rebuild Battle Scene")]
        public static void RebuildBattleScene() => BattleSceneBuilder.Create(BattleScenePath);

        public static T GetOrCreateAsset<T>(string path, Action<T> init) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;

            EnsureFolderPath(Path.GetDirectoryName(path));
            var asset = ScriptableObject.CreateInstance<T>();
            init?.Invoke(asset);
            asset.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // Số khởi điểm (chi phí, tỉ lệ, pity, mảnh) nằm ở field initializer của GachaBannerDefinition; ở đây chỉ gán Id và nhân vật.
        public static GachaBannerDefinition GetOrCreateBanner(string path, CharacterDefinition[] characters) =>
            GetOrCreateAsset<GachaBannerDefinition>(path, asset => Apply(asset, so =>
            {
                so.FindProperty("_id").stringValue = "banner_standard";
                SetObjects(so.FindProperty("_characters"), characters);
            }));

        // Boot.unity đã có sẵn nên phải vá chứ không tạo lại: chỉ gán field còn trống, không ghi đè lựa chọn của user.
        public static void WireBootScene()
        {
            var wasOpen = SceneManager.GetSceneByPath(BootScenePath).isLoaded;
            var scene = EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Additive);
            try
            {
                var bootstrap = scene.GetRootGameObjects().Select(g => g.GetComponent<GameBootstrap>()).FirstOrDefault(b => b != null);
                if (bootstrap == null)
                {
                    Debug.LogWarning($"ProjectSetup: no {nameof(GameBootstrap)} in {BootScenePath}; scene not wired.");
                    return;
                }

                var changed = false;
                Apply(bootstrap, so =>
                {
                    // Nạp sau khi mở scene (L-002): không giữ tham chiếu asset từ trước khi đổi scene.
                    var banners = so.FindProperty("_bannerCatalog");
                    if (banners.objectReferenceValue == null)
                    {
                        banners.objectReferenceValue = AssetDatabase.LoadAssetAtPath<GachaBannerCatalog>(BannerCatalogPath);
                        changed = true;
                    }

                    var restaurant = so.FindProperty("_restaurantConfig");
                    if (restaurant.objectReferenceValue == null)
                    {
                        restaurant.objectReferenceValue = AssetDatabase.LoadAssetAtPath<RestaurantConfig>(RestaurantConfigPath);
                        changed = true;
                    }

                    var combat = so.FindProperty("_combatConfig");
                    if (combat.objectReferenceValue == null)
                    {
                        combat.objectReferenceValue = AssetDatabase.LoadAssetAtPath<CombatConfig>(CombatConfigPath);
                        changed = true;
                    }

                    var stars = so.FindProperty("_starConfig");
                    if (stars.objectReferenceValue == null)
                    {
                        stars.objectReferenceValue = AssetDatabase.LoadAssetAtPath<StarConfig>(StarConfigPath);
                        changed = true;
                    }

                    var levels = so.FindProperty("_levelConfig");
                    if (levels.objectReferenceValue == null)
                    {
                        levels.objectReferenceValue = AssetDatabase.LoadAssetAtPath<LevelConfig>(LevelConfigPath);
                        changed = true;
                    }

                    var missions = so.FindProperty("_missionCatalog");
                    if (missions.objectReferenceValue == null)
                    {
                        missions.objectReferenceValue = AssetDatabase.LoadAssetAtPath<MissionCatalog>(MissionCatalogPath);
                        changed = true;
                    }

                    var itemCatalog = so.FindProperty("_itemCatalog");
                    if (itemCatalog.objectReferenceValue == null)
                    {
                        itemCatalog.objectReferenceValue = AssetDatabase.LoadAssetAtPath<ItemCatalog>(ItemCatalogPath);
                        changed = true;
                    }

                    var chess = so.FindProperty("_chessConfig");
                    if (chess.objectReferenceValue == null)
                    {
                        chess.objectReferenceValue = AssetDatabase.LoadAssetAtPath<ChessConfig>(ChessConfigPath);
                        changed = true;
                    }

                    var textTimeout = so.FindProperty("_textLoadTimeoutSeconds");
                    if (textTimeout.floatValue <= 0f)
                    {
                        textTimeout.floatValue = DefaultTextLoadTimeoutSeconds;
                        changed = true;
                    }

                    // Chỉ đổi giá trị trống, scene đã xoá (Gacha) hay mặc định cũ (Restaurant): lựa chọn khác của user được giữ.
                    var start = so.FindProperty("_startScene");
                    if (IsStaleStartScene(start.stringValue))
                    {
                        start.stringValue = Path.GetFileNameWithoutExtension(TitleScenePath);
                        changed = true;
                    }
                });

                if (!changed) return;
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
            }
        }

        // "Restaurant" là mặc định của đợt A; từ đợt C app mở bằng Tiêu đề nên coi nó như giá trị chưa chọn.
        public static bool IsStaleStartScene(string sceneName) =>
            string.IsNullOrEmpty(sceneName) || sceneName == Path.GetFileNameWithoutExtension(RestaurantScenePath)
            || RemovedScenePaths.Any(path => Path.GetFileNameWithoutExtension(path) == sceneName);

        // Chỉ tạo asset còn thiếu; số bạn đã chỉnh trong Inspector được giữ nguyên.
        private static void CreateRestaurantData()
        {
            var icon = AssetDatabase.GetBuiltinExtraResource<Sprite>(IconSprite);

            var dishes = DishTable.Select(row => GetOrCreateAsset<DishDefinition>($"{RestaurantData}/{row.File}.asset", asset => Apply(asset, so =>
            {
                so.FindProperty("_icon").objectReferenceValue = icon;
                so.FindProperty("_basePrice").longValue = row.Price;
                so.FindProperty("_cookSeconds").floatValue = row.CookSeconds;
            }))).ToArray();

            var customers = CustomerTable.Select(row => GetOrCreateAsset<CustomerDefinition>($"{RestaurantData}/{row.File}.asset", asset => Apply(asset, so =>
            {
                so.FindProperty("_sprite").objectReferenceValue = icon;
                so.FindProperty("_spawnWeight").floatValue = row.Weight;
                so.FindProperty("_patienceSeconds").floatValue = row.Patience;
                so.FindProperty("_payMultiplier").floatValue = row.Pay;
            }))).ToArray();

            var upgrades = UpgradeTable.Select(row => GetOrCreateAsset<UpgradeDefinition>($"{RestaurantData}/Upgrade_{row.Id}.asset", asset => Apply(asset, so =>
            {
                so.FindProperty("_id").stringValue = row.Id;
                so.FindProperty("_icon").objectReferenceValue = icon;
                so.FindProperty("_effect").enumValueIndex = (int)row.Effect;
                var levels = so.FindProperty("_levels");
                levels.arraySize = row.Values.Length;
                for (var i = 0; i < row.Values.Length; i++)
                {
                    var level = levels.GetArrayElementAtIndex(i);
                    level.FindPropertyRelative("Value").floatValue = row.Values[i];
                    level.FindPropertyRelative("RequiredPlayerLevel").intValue = row.Gates[i];
                    var cost = level.FindPropertyRelative("Cost");
                    cost.arraySize = 1;
                    SetCost(cost.GetArrayElementAtIndex(0), CurrencyType.Coin, row.Coins[i]);
                }
            }))).ToArray();

            var catalog = GetOrCreateAsset<UpgradeCatalog>(UpgradeCatalogPath, asset =>
                Apply(asset, so => SetObjects(so.FindProperty("_items"), upgrades)));

            var furniture = FurnitureTable.Select(row => GetOrCreateAsset<FurnitureDefinition>($"{RestaurantData}/Furniture_{row.Id}.asset", asset => Apply(asset, so =>
            {
                so.FindProperty("_id").stringValue = row.Id;
                so.FindProperty("_kind").enumValueIndex = (int)row.Kind;
                so.FindProperty("_width").intValue = row.W;
                so.FindProperty("_height").intValue = row.H;
                so.FindProperty("_decorPoints").intValue = row.Points;
                so.FindProperty("_coinCost").longValue = row.Cost;
                so.FindProperty("_maxOwned").intValue = row.Max;
                so.FindProperty("_tint").colorValue = row.Tint;
                SetVectors(so.FindProperty("_spots"), row.Spots);
                SetVectors(so.FindProperty("_serveSpots"), row.ServeSpots);
            }))).ToArray();
            var qualityFurniture = QualityFurnitureTable.Select(row => GetOrCreateAsset<FurnitureDefinition>($"{RestaurantData}/Furniture_{row.Id}.asset", asset => Apply(asset, so =>
            {
                so.FindProperty("_id").stringValue = row.Id;
                so.FindProperty("_kind").enumValueIndex = (int)FurnitureKind.Decor;
                so.FindProperty("_width").intValue = row.W;
                so.FindProperty("_height").intValue = row.H;
                so.FindProperty("_category").enumValueIndex = (int)row.Category;
                so.FindProperty("_qualityPoints").intValue = row.Points;
                so.FindProperty("_requiredPlayerLevel").intValue = row.Level;
                so.FindProperty("_cleaningPerSecond").floatValue = row.Cleaning;
                so.FindProperty("_coinCost").longValue = row.Cost;
                so.FindProperty("_maxOwned").intValue = 1;
                so.FindProperty("_tint").colorValue = row.Tint;
            }))).ToArray();
            furniture = furniture.Concat(qualityFurniture).ToArray();
            var furnitureCatalog = GetOrCreateAsset<FurnitureCatalog>(FurnitureCatalogPath, asset =>
                Apply(asset, so => SetObjects(so.FindProperty("_items"), furniture)));

            var config = GetOrCreateAsset<RestaurantConfig>(RestaurantConfigPath, asset => Apply(asset, so =>
            {
                SetObjects(so.FindProperty("_dishes"), dishes);
                SetObjects(so.FindProperty("_customers"), customers);
                so.FindProperty("_upgrades").objectReferenceValue = catalog;
            }));
            EnsureFurnitureConfig(config, furnitureCatalog, furniture);
            EnsureRedesignData(config, catalog, dishes, upgrades);
            EnsureIconicData(config);
            EnsureStoryGifts(furnitureCatalog);
        }

        // Khách quen (spec redesign 6, Phụ lục A): Cô Mai (Lật hình), Chú Tư (Nối cặp), Thầy Khoa (Wordle). Câu chữ cốt truyện là NHÁP 🎨/🔨 chờ user duyệt (Phụ lục A còn "nháp").
        // Idempotent (L-047): asset có sẵn không bị ghi đè, chỉ nối vào danh sách và vào RestaurantConfig còn trống.
        internal static void EnsureIconicData(RestaurantConfig config)
        {
            var mai = GetOrCreateAsset<IconicCustomerDefinition>($"{RestaurantData}/Iconic_CoMai.asset", asset => Apply(asset, so =>
            {
                so.FindProperty("_id").stringValue = "co_mai";
                so.FindProperty("_miniGameId").stringValue = "memory";
            }));
            var tu = GetOrCreateAsset<IconicCustomerDefinition>($"{RestaurantData}/Iconic_ChuTu.asset", asset => Apply(asset, so =>
            {
                so.FindProperty("_id").stringValue = "chu_tu";
                so.FindProperty("_miniGameId").stringValue = "connect";
            }));
            var khoa = GetOrCreateAsset<IconicCustomerDefinition>($"{RestaurantData}/Iconic_ThayKhoa.asset", asset => Apply(asset, so =>
            {
                so.FindProperty("_id").stringValue = "thay_khoa";
                so.FindProperty("_miniGameId").stringValue = "wordle";
            }));
            EnsureStories(mai, "mai");
            EnsureStories(tu, "tu");
            EnsureStories(khoa, "khoa");
            var iconic = GetOrCreateAsset<IconicConfig>($"{RestaurantData}/IconicConfig.asset", null);
            EnsureObjects(iconic, "_customers", new Object[] { mai, tu, khoa });
            // Bộ từ Wordle: 30 đáp án đã duyệt (spec 9). Bộ từ hợp lệ Wordle_Valid.txt (~670 từ tự soạn, tác phẩm gốc của dự án, user duyệt phương án A) nối ở đây.
            var answers = AssetDatabase.LoadAssetAtPath<TextAsset>($"{RestaurantData}/Wordle_Answers.txt");
            var valid = AssetDatabase.LoadAssetAtPath<TextAsset>($"{RestaurantData}/Wordle_Valid.txt");
            var iconicSo = new SerializedObject(iconic);
            foreach (var (field, asset) in new[] { ("_wordleAnswers", answers), ("_wordleValid", valid) })
            {
                var prop = iconicSo.FindProperty(field);
                if (prop.objectReferenceValue != null || asset == null) continue;
                prop.objectReferenceValue = asset;
                iconicSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(iconic);
            }
            var so2 = new SerializedObject(config);
            var link = so2.FindProperty("_iconic");
            if (link.objectReferenceValue == null)
            {
                link.objectReferenceValue = iconic;
                so2.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(config);
            }

            AssetDatabase.SaveAssets();
        }

        // 4 kịch bản StoryScript cho một khách (Stories/Story_<khách>_<n>.asset, 1 dòng thoại; chữ ở bảng Story); idempotent: chỉ nối vào ô còn trống.
        private static void EnsureStories(IconicCustomerDefinition customer, string key)
        {
            if (!AssetDatabase.IsValidFolder($"{RestaurantData}/Stories")) AssetDatabase.CreateFolder(RestaurantData, "Stories");
            var so = new SerializedObject(customer);
            var array = so.FindProperty("_stories");
            if (array.arraySize != IconicCustomerDefinition.StoryCount) array.arraySize = IconicCustomerDefinition.StoryCount;
            var changed = false;
            for (var i = 0; i < array.arraySize; i++)
            {
                var element = array.GetArrayElementAtIndex(i);
                if (element.objectReferenceValue != null) continue;
                element.objectReferenceValue = NewStory($"{RestaurantData}/Stories/Story_{key}_{i + 1}.asset");
                changed = true;
            }
            if (changed)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(customer);
            }
        }

        private static StoryScript NewStory(string path) =>
            GetOrCreateAsset<StoryScript>(path, asset => Apply(asset, so => so.FindProperty("_lines").arraySize = 1));

        private static void SetStrings(SerializedProperty array, string[] values)
        {
            array.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).stringValue = values[i];
        }

        // Asset đã có thì GetOrCreateAsset không đổi (L-047): thêm món/nâng cấp mới vào danh sách và đặt cổng cấp cho nâng cấp cũ, idempotent.
        internal static void EnsureRedesignData(RestaurantConfig config, UpgradeCatalog catalog, DishDefinition[] dishes, UpgradeDefinition[] upgrades)
        {
            EnsureObjects(config, "_dishes", dishes);
            EnsureObjects(catalog, "_items", upgrades);
            for (var u = 0; u < upgrades.Length; u++)
            {
                var gates = UpgradeTable[u].Gates;
                var so = new SerializedObject(upgrades[u]);
                var levels = so.FindProperty("_levels");
                var anySet = false;
                for (var i = 0; i < levels.arraySize; i++)
                    anySet |= levels.GetArrayElementAtIndex(i).FindPropertyRelative("RequiredPlayerLevel").intValue != 0;
                if (anySet || levels.arraySize != gates.Length) continue;
                for (var i = 0; i < gates.Length; i++)
                    levels.GetArrayElementAtIndex(i).FindPropertyRelative("RequiredPlayerLevel").intValue = gates[i];
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(upgrades[u]);
            }

            AssetDatabase.SaveAssets();
        }

        // Idempotent (L-047): tạo 3 món quà còn thiếu, nối vào catalog và gán id vào khách quen còn trống.
        internal static void EnsureStoryGifts(FurnitureCatalog catalog)
        {
            var gifts = StoryGiftTable.Select(row => GetOrCreateAsset<FurnitureDefinition>($"{RestaurantData}/Furniture_{row.Id}.asset", asset => Apply(asset, so =>
            {
                so.FindProperty("_id").stringValue = row.Id;
                so.FindProperty("_kind").enumValueIndex = (int)FurnitureKind.Decor;
                so.FindProperty("_width").intValue = 1;
                so.FindProperty("_height").intValue = 1;
                so.FindProperty("_decorPoints").intValue = row.Points;
                so.FindProperty("_coinCost").longValue = 0;
                so.FindProperty("_maxOwned").intValue = 1;
                so.FindProperty("_storyGift").boolValue = true;
                so.FindProperty("_tint").colorValue = row.Tint;
            }))).ToArray();
            EnsureObjects(catalog, "_items", catalog.Items.Where(item => item != null).Concat(gifts).Distinct().ToArray());
            for (var i = 0; i < StoryGiftTable.Length; i++)
            {
                var customer = AssetDatabase.LoadAssetAtPath<IconicCustomerDefinition>($"{RestaurantData}/{StoryGiftTable[i].Customer}.asset");
                if (customer == null) continue;
                var so = new SerializedObject(customer);
                var id = so.FindProperty("_giftFurnitureId");
                if (!string.IsNullOrEmpty(id.stringValue)) continue;
                id.stringValue = StoryGiftTable[i].Id;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(customer);
            }

            AssetDatabase.SaveAssets();
        }

        // L-047: GetOrCreateAsset không áp init lên asset đã có, nên RestaurantConfig cũ cần bước vá riêng, idempotent.
        internal static void EnsureFurnitureConfig(RestaurantConfig config, FurnitureCatalog catalog, FurnitureDefinition[] definitions)
        {
            EnsureObjects(catalog, "_items", definitions);

            var so = new SerializedObject(config);
            var changed = false;
            var furniture = so.FindProperty("_furniture");
            if (furniture.objectReferenceValue == null)
            {
                furniture.objectReferenceValue = catalog;
                changed = true;
            }

            // Lưới 8→10: cỡ camera mặc định cũ 3,4 lên 3,9; số user đã chỉnh khác 3,4 giữ nguyên.
            var camera = so.FindProperty("_cameraSize");
            if (Mathf.Approximately(camera.floatValue, 3.4f))
            {
                camera.floatValue = 3.9f;
                changed = true;
            }

            if (!changed) return;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        // Tai thỏ (Xiaomi...): không vẽ vào vùng khuyết của màn hình. Chạy một lần: `unity run . -- -executeMethod BunDauPeo.EditorTools.ProjectSetup.ApplyAndroidSafeArea`.
        public static void ApplyAndroidSafeArea()
        {
            PlayerSettings.Android.renderOutsideSafeArea = false;
            AssetDatabase.SaveAssets();
        }

        private static void SetVectors(SerializedProperty array, Vector2[] values)
        {
            array.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).vector2Value = values[i];
        }

        private const string StoriesFolder = CombatData + "/Stories";

        // Mỗi màn đánh một đoạn truyện (D-020), chữ ở bảng Story. Chỉ tạo asset còn thiếu.
        private static StoryScript[] CreateStageStories() =>
            StageTable.Select(row => NewStory($"{StoriesFolder}/StageStory_{row.Id}.asset")).ToArray();

        // Demo 2 chương × 10 màn (D-020): id st_1_1..st_1_5 đổi nghĩa và màn Cốt truyện/ch0_3 bị bỏ, nên asset kiểu cũ (còn st_1_story1) xoá để dựng lại theo bảng.
        // Chạy một lần: sau khi dựng xong không còn st_1_story1 nên lần sau không xoá số user chỉnh.
        private static void MigrateDemoStages()
        {
            if (AssetDatabase.LoadAssetAtPath<StageDefinition>($"{CombatData}/Stages/st_1_story1.asset") == null) return;

            foreach (var id in new[] { "st_1_story1", "st_1_story2", "st_1_1", "st_1_2", "st_1_3", "st_1_4", "st_1_5" })
                AssetDatabase.DeleteAsset($"{CombatData}/Stages/{id}.asset");
            AssetDatabase.DeleteAsset($"{CombatData}/Chapters/ch0_3.asset");
        }

        // Chỉ tạo asset còn thiếu; số bạn đã chỉnh trong Inspector được giữ nguyên.
        private static void CreateCombatData()
        {
            EnsureFolderPath(CombatData);
            foreach (var folder in new[] { "Skills", "Enemies", "Stages", "Chapters", "Stories" }) EnsureFolder(CombatData, folder);

            MigrateDemoStages();
            var basic = AssetDatabase.LoadAssetAtPath<SkillDefinition>($"{SkillsFolder}/Skill_BasicStrike.asset");
            var enemySkills = EnemySkillTable.ToDictionary(row => row.File,
                row => CreateSkill(row, $"{CombatData}/Skills/EnemySkill_{row.File}.asset"));

            var enemies = EnemyTable.ToDictionary(row => row.File, row =>
                GetOrCreateAsset<EnemyDefinition>($"{CombatData}/Enemies/{row.File}.asset", asset => Apply(asset, so =>
                {
                    var stats = so.FindProperty("_stats");
                    stats.FindPropertyRelative("HP").intValue = row.Hp;
                    stats.FindPropertyRelative("Attack").intValue = row.Atk;
                    stats.FindPropertyRelative("Defense").intValue = row.Def;
                    stats.FindPropertyRelative("Speed").intValue = row.Spd;
                    so.FindProperty("_basicAttack").objectReferenceValue = basic;
                    so.FindProperty("_skill").objectReferenceValue = row.Skill == null ? null : enemySkills[row.Skill];
                    so.FindProperty("_isBoss").boolValue = row.Boss;
                })));

            var stages = StageTable.Select(row =>
                GetOrCreateAsset<StageDefinition>($"{CombatData}/Stages/{row.Id}.asset", asset => Apply(asset, so =>
                {
                    so.FindProperty("_id").stringValue = row.Id;
                    so.FindProperty("_kind").enumValueIndex = (int)row.Kind;
                    so.FindProperty("_staminaCost").intValue = row.Stamina;

                    var waves = so.FindProperty("_waves");
                    waves.arraySize = row.Waves.Length;
                    for (var i = 0; i < row.Waves.Length; i++)
                        SetObjects(waves.GetArrayElementAtIndex(i).FindPropertyRelative("_enemies"),
                            row.Waves[i].Select(file => (Object)enemies[file]).ToArray());

                    if (row.Kind == StageKind.Story) return;
                    SetGemReward(so.FindProperty("_firstClearReward"), row.FirstGem);
                    SetGemReward(so.FindProperty("_repeatReward"), row.RepeatGem);
                }))).ToArray();

            // Mỗi màn đánh một đoạn truyện; chỉ gán khi trống (không đè bản user đã đổi).
            var stories = CreateStageStories();
            foreach (var story in stories)
            {
                var stage = stages.Single(s => s.Id == story.name.Substring("StageStory_".Length));
                var so = new SerializedObject(stage);
                if (so.FindProperty("_story").objectReferenceValue != null) continue;
                so.FindProperty("_story").objectReferenceValue = story;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(stage);
            }

            // Cờ thủ lĩnh gán lại mỗi lần chạy (asset màn đã có không chạy lại init), cả bật lẫn tắt.
            ApplyBossFlags(stages, BossStageIds);

            var tableErrors = CheckChapterTables(StageTable.Select(r => r.Id), ChapterTable.Select(r => r.Stages));
            if (tableErrors.Count > 0) throw new InvalidOperationException("ProjectSetup: " + string.Join("; ", tableErrors));

            var byId = stages.ToDictionary(s => s.Id);
            var chapters = ChapterTable.Select(row =>
            {
                var chapter = GetOrCreateAsset<ChapterDefinition>($"{CombatData}/Chapters/{row.Id}.asset", asset => Apply(asset, so =>
                {
                    so.FindProperty("_id").stringValue = row.Id;
                    so.FindProperty("_part").intValue = row.Part;
                    so.FindProperty("_number").intValue = row.Number;
                    so.FindProperty("_mapTint").colorValue = row.Tint;
                }));
                // Danh sách màn: chỉ gán lại khi thiếu màn trong bảng (giữ thứ tự user đã chỉnh ở Inspector khi đã đủ).
                EnsureObjects(chapter, "_stages", row.Stages.Select(id => (Object)byId[id]).ToArray());
                return chapter;
            }).ToArray();

            var chapterCatalog = GetOrCreateAsset<ChapterCatalog>(ChapterCatalogPath, asset => { });
            EnsureObjects(chapterCatalog, "_items", chapters);

            // StageCatalog ghép từ chapter (một nơi duy nhất quyết thứ tự); asset đã có chỉ gán lại _items.
            var flat = chapterCatalog.Items.SelectMany(c => c.Stages).Select(s => (Object)s).ToArray();
            var catalog = GetOrCreateAsset<StageCatalog>(StageCatalogPath, asset => { });
            Apply(catalog, so => SetObjects(so.FindProperty("_items"), flat));
            EditorUtility.SetDirty(catalog);

            var config = GetOrCreateAsset<CombatConfig>(CombatConfigPath, asset =>
                Apply(asset, so => so.FindProperty("_stages").objectReferenceValue = catalog));
            // Chapter của config chỉ gán khi còn trống: không đè bản user đã đổi.
            if (new SerializedObject(config).FindProperty("_chapters").objectReferenceValue == null)
            {
                Apply(config, so => so.FindProperty("_chapters").objectReferenceValue = chapterCatalog);
                EditorUtility.SetDirty(config);
            }

            AssetDatabase.SaveAssets();

            MigrateStaminaRule();
        }

        // Số khởi điểm theo spec đợt 3 mục 7: Id, Tab, Counter, Target, Locked, Gem, thể lực, giờ bắt đầu, giờ kết thúc.
        private static readonly (string Id, MissionTab Tab, MissionCounter Counter, int Target, bool Locked, long Gem, int Stamina, int From, int To)[] MissionTable =
        {
            ("daily_win_5", MissionTab.Daily, MissionCounter.Wins, 5, false, 20, 0, 0, 0),
            ("daily_pull_1", MissionTab.Daily, MissionCounter.Pulls, 1, false, 20, 0, 0, 0),
            ("daily_level_1", MissionTab.Daily, MissionCounter.None, 0, true, 0, 0, 0, 0),
            ("daily_login_am", MissionTab.Daily, MissionCounter.LoginWindow, 1, false, 0, 100, 0, 12),
            ("daily_login_pm", MissionTab.Daily, MissionCounter.LoginWindow, 1, false, 0, 100, 12, 24),
            ("new_link", MissionTab.Newbie, MissionCounter.ClientFlag, 1, false, 100, 0, 0, 0),
            ("new_name", MissionTab.Newbie, MissionCounter.ClientFlag, 1, false, 50, 0, 0, 0),
            ("new_first_win", MissionTab.Newbie, MissionCounter.BattleStagesCleared, 1, false, 100, 0, 0, 0),
            ("new_first_pull", MissionTab.Newbie, MissionCounter.GachaEver, 1, false, 50, 0, 0, 0),
            // Hai việc khoá từ Kattery v2 (spec Item 8.3): AFK đã bỏ, 6 nâng cấp quán không bán nữa; spec Quán thay.
            ("new_upgrade", MissionTab.Newbie, MissionCounter.ClientFlag, 1, true, 50, 0, 0, 0),
            ("new_afk", MissionTab.Newbie, MissionCounter.ClientFlag, 1, true, 50, 0, 0, 0),
            ("new_star_up", MissionTab.Newbie, MissionCounter.StarUpEver, 1, false, 100, 0, 0, 0),
            ("new_win_10", MissionTab.Newbie, MissionCounter.BattleStagesCleared, 10, false, 200, 0, 0, 0),
        };

        // Tạo MissionCatalog + 13 MissionDefinition nếu chưa có; asset đã có thì giữ số user đã chỉnh.
        // Lần tạo catalog đầu tiên cũng đặt banner hiện tại thành "quay miễn phí mỗi ngày" (spec 5.3).
        public static void CreateMissionData()
        {
            EnsureFolderPath(MissionsFolder);
            var firstTime = AssetDatabase.LoadAssetAtPath<MissionCatalog>(MissionCatalogPath) == null;
            var items = new Object[MissionTable.Length];
            for (var i = 0; i < MissionTable.Length; i++)
            {
                var row = MissionTable[i];
                items[i] = GetOrCreateAsset<MissionDefinition>($"{MissionsFolder}/{row.Id}.asset", asset => Apply(asset, so =>
                {
                    so.FindProperty("_id").stringValue = row.Id;
                    so.FindProperty("_tab").enumValueIndex = (int)row.Tab;
                    so.FindProperty("_counter").enumValueIndex = (int)row.Counter;
                    so.FindProperty("_target").intValue = row.Target;
                    so.FindProperty("_locked").boolValue = row.Locked;
                    so.FindProperty("_rewardGem").longValue = row.Gem;
                    so.FindProperty("_rewardStamina").intValue = row.Stamina;
                    so.FindProperty("_windowStartHour").intValue = row.From;
                    so.FindProperty("_windowEndHour").intValue = row.To;
                }));
            }
            var catalogAsset = GetOrCreateAsset<MissionCatalog>(MissionCatalogPath, asset =>
                Apply(asset, so => SetObjects(so.FindProperty("_items"), items)));
            // Nhiệm vụ đã bỏ (new_staff, 2026-12-04): GetOrCreateAsset không áp lại init lên catalog cũ (L-047), nên ghi lại danh sách và xoá asset thừa bằng Unity.
            Apply(catalogAsset, so => SetObjects(so.FindProperty("_items"), items));
            AssetDatabase.DeleteAsset($"{MissionsFolder}/new_staff.asset");

            var banner = AssetDatabase.LoadAssetAtPath<GachaBannerDefinition>(BannerPath);
            if (firstTime && banner != null)
            {
                var so = new SerializedObject(banner);
                so.FindProperty("_freePullDaily").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(banner);
            }
            AssetDatabase.SaveAssets();
        }

        // Luật thể lực đổi 2026-11-03 (D-008): tối đa 60 → 100, màn 1-5 từ 15 → 10. Setup không ghi đè asset đã sinh nên đổi riêng;
        // chỉ đổi đúng giá trị cũ nguyên văn, số user đã sửa tay giữ nguyên.
        public static void MigrateStaminaRule()
        {
            MigrateInt(AssetDatabase.LoadAssetAtPath<CombatConfig>(CombatConfigPath), "_maxStamina", 60, 100);
            MigrateInt(AssetDatabase.LoadAssetAtPath<StageDefinition>($"{CombatData}/Stages/st_1_5.asset"), "_staminaCost", 15, 10);
        }

        // Bật cờ thủ lĩnh cho id trong bossIds, tắt cho mọi màn khác (đổi màn thủ lĩnh trong bảng thì cờ cũ phải tắt).
        internal static void ApplyBossFlags(IEnumerable<StageDefinition> stages, IReadOnlyCollection<string> bossIds)
        {
            foreach (var stage in stages) SetBool(stage, "_isBoss", bossIds.Contains(stage.Id));
        }

        // Mọi id màn của StageTable phải nằm đúng một lần trong ChapterTable và ngược lại; quên một màn thì StageCatalog ghép từ chapter mất màn.
        internal static List<string> CheckChapterTables(IEnumerable<string> stageIds, IEnumerable<string[]> chapterStages)
        {
            var errors = new List<string>();
            var inChapters = chapterStages.SelectMany(s => s).ToList();
            var known = new HashSet<string>(stageIds);
            foreach (var id in known.Where(id => !inChapters.Contains(id))) errors.Add($"màn '{id}' không thuộc chapter nào trong ChapterTable");
            foreach (var id in inChapters.Where(id => !known.Contains(id)).Distinct()) errors.Add($"ChapterTable có màn '{id}' không có trong StageTable");
            foreach (var id in inChapters.GroupBy(id => id).Where(g => g.Count() > 1).Select(g => g.Key)) errors.Add($"màn '{id}' nằm ở nhiều chapter");
            return errors;
        }

        internal static List<string> CheckSeedTables() => CheckChapterTables(StageTable.Select(r => r.Id), ChapterTable.Select(r => r.Stages));

        // Gán lại danh sách theo bảng chỉ khi asset còn thiếu phần tử của bảng (không đè bản user đã chỉnh).
        internal static bool EnsureObjects(Object asset, string field, Object[] wanted)
        {
            var so = new SerializedObject(asset);
            var array = so.FindProperty(field);
            var have = new HashSet<Object>();
            for (var i = 0; i < array.arraySize; i++) have.Add(array.GetArrayElementAtIndex(i).objectReferenceValue);
            // Phần tử trống (asset bị xoá, như ch0_3 khi bỏ chương) cũng buộc gán lại theo bảng.
            if (!have.Contains(null) && wanted.All(have.Contains)) return false;

            SetObjects(array, wanted);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return true;
        }

        internal static void SetBool(Object asset, string field, bool value)
        {
            var so = new SerializedObject(asset);
            var property = so.FindProperty(field);
            if (property.boolValue == value) return;
            property.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static void MigrateInt(Object asset, string field, int oldValue, int newValue)
        {
            if (asset == null) return;

            var so = new SerializedObject(asset);
            var property = so.FindProperty(field);
            if (property.intValue != oldValue) return;

            property.intValue = newValue;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
        }

        private static void SetGemReward(SerializedProperty array, long gem)
        {
            array.arraySize = 1;
            SetCost(array.GetArrayElementAtIndex(0), CurrencyType.Gem, gem);
        }

        private static void SetCost(SerializedProperty line, CurrencyType type, long amount)
        {
            line.FindPropertyRelative("Type").enumValueIndex = (int)type;
            line.FindPropertyRelative("Amount").longValue = amount;
        }

        private static SkillDefinition CreateSkill(
            (string File, SkillKind Kind, SkillTarget Target, SkillEffect Effect, float Power, int Cooldown, int Energy) row,
            string path) =>
            GetOrCreateAsset<SkillDefinition>(path, asset => Apply(asset, so =>
            {
                so.FindProperty("_icon").objectReferenceValue = AssetDatabase.GetBuiltinExtraResource<Sprite>(IconSprite);
                so.FindProperty("_kind").enumValueIndex = (int)row.Kind;
                so.FindProperty("_target").enumValueIndex = (int)row.Target;
                so.FindProperty("_effect").enumValueIndex = (int)row.Effect;
                so.FindProperty("_power").floatValue = row.Power;
                so.FindProperty("_cooldown").intValue = row.Cooldown;
                so.FindProperty("_energyCost").intValue = row.Energy;
                so.FindProperty("_animationTrigger").stringValue = row.File;
            }));

        private static CharacterDefinition CreateCharacter(
            (string Id, Rarity Rarity, CharacterClass Class, int Hp, int Atk, int Def, int Spd, int Cook, int Serve, int Cashier, string Skill) row,
            Dictionary<string, SkillDefinition> skills) =>
            GetOrCreateAsset<CharacterDefinition>($"{CharactersFolder}/{row.Id}.asset", asset => Apply(asset, so =>
            {
                so.FindProperty("_id").stringValue = row.Id;
                so.FindProperty("_rarity").enumValueIndex = (int)row.Rarity;
                so.FindProperty("_stars").intValue = StarsFor(row.Rarity);
                so.FindProperty("_class").enumValueIndex = (int)row.Class;
                so.FindProperty("_portrait").objectReferenceValue = AssetDatabase.GetBuiltinExtraResource<Sprite>(PortraitSprite);
                so.FindProperty("_battleSprite").objectReferenceValue = AssetDatabase.GetBuiltinExtraResource<Sprite>(IconSprite);

                var combat = so.FindProperty("_combatStats");
                combat.FindPropertyRelative("HP").intValue = row.Hp;
                combat.FindPropertyRelative("Attack").intValue = row.Atk;
                combat.FindPropertyRelative("Defense").intValue = row.Def;
                combat.FindPropertyRelative("Speed").intValue = row.Spd;

                var restaurant = so.FindProperty("_restaurantStats");
                restaurant.FindPropertyRelative("Cooking").intValue = row.Cook;
                restaurant.FindPropertyRelative("Serving").intValue = row.Serve;
                restaurant.FindPropertyRelative("Cashier").intValue = row.Cashier;

                so.FindProperty("_basicAttack").objectReferenceValue = skills["BasicStrike"];
                so.FindProperty("_skill").objectReferenceValue = skills[row.Skill];
                so.FindProperty("_ultimate").objectReferenceValue = skills["Finisher"];
            }));

        private static void CreateBootScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(BootScenePath) != null) return;

            // Additive để không đụng scene bạn đang mở. Batch mode chỉ có scene "Untitled" chưa lưu, và Unity từ chối
            // Additive cạnh nó; ở đó không có gì để mất nên dùng Single.
            var mode = Application.isBatchMode ? NewSceneMode.Single : NewSceneMode.Additive;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, mode);
            var go = new GameObject(nameof(GameBootstrap));
            SceneManager.MoveGameObjectToScene(go, scene);
            var bootstrap = go.AddComponent<GameBootstrap>();
            // Nạp asset sau NewScene: chế độ Single dỡ các asset đang không được scene nào dùng, nên tham chiếu giữ từ trước sẽ thành null.
            Apply(bootstrap, so =>
            {
                so.FindProperty("_catalog").objectReferenceValue = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(CatalogPath);
                so.FindProperty("_newGameConfig").objectReferenceValue = AssetDatabase.LoadAssetAtPath<NewGameConfig>(NewGameConfigPath);
            });

            EditorSceneManager.SaveScene(scene, BootScenePath);
            // Scene duy nhất đang mở thì không đóng được.
            if (mode == NewSceneMode.Additive) EditorSceneManager.CloseScene(scene, true);
        }

        // Chỉ dựng khi chưa có file. Scene đã có thì không bao giờ dựng lại, kể cả khi còn scene cũ: bản dựng phẳng sẽ đè nhóm Canvas,
        // prefab màn, FxSpot và phần user chỉnh (D-023). Vẫn dọn scene cũ ở DeleteRemovedScenes.
        public static bool ShouldBuildRestaurantScene(bool sceneExists) => !sceneExists;

        private static void CreateRestaurantScene()
        {
            var exists = AssetDatabase.LoadAssetAtPath<SceneAsset>(RestaurantScenePath) != null;
            if (ShouldBuildRestaurantScene(exists))
            {
                RestaurantSceneBuilder.Create(RestaurantScenePath);
                return;
            }

            if (RemovedScenePaths.Any(path => AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null))
                Debug.LogError($"ProjectSetup: {RestaurantScenePath} đã có nên KHÔNG dựng lại (giữ phần đã sắp xếp/chỉnh); chỉ dọn scene cũ. Muốn dựng lại thì xoá file scene tay rồi chạy lại.");
        }

        // Chỉ qua AssetDatabase.DeleteAsset (xoá kèm .meta); gọi sau khi Restaurant.unity đã dựng xong.
        private static void DeleteRemovedScenes()
        {
            foreach (var path in RemovedScenePaths)
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null && !AssetDatabase.DeleteAsset(path))
                    Debug.LogError($"ProjectSetup: could not delete {path}.");
        }

        private static void CreateTitleScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TitleScenePath) == null) TitleSceneBuilder.Create(TitleScenePath);
        }

        private static void CreateBattleScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(BattleScenePath) == null) BattleSceneBuilder.Create(BattleScenePath);
        }

        // Trận cờ nằm scene riêng tới khi thay hẳn trận cũ (kế hoạch Trận cờ Task 13).
        private static void CreateChessBattleScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ChessBattleScenePath) == null) ChessBattleBuilder.Create(ChessBattleScenePath);
        }

        // Boot luôn đầu tiên (nạp trước mọi scene), rồi Title, Restaurant (Lobby), Battle và ChessBattle.
        private static void PutScenesInBuildOrder()
        {
            var ordered = new[] { BootScenePath, TitleScenePath, RestaurantScenePath, BattleScenePath, ChessBattleScenePath };
            // Scene ngoài Assets/_Project/_Scenes/ (SampleScene) bị bỏ khỏi build; file scene giữ nguyên. Ba scene cũ đã xoá thì cũng bỏ.
            var rest = EditorBuildSettings.scenes.Where(s => !ordered.Contains(s.path) && !RemovedScenePaths.Contains(s.path)
                                                             && s.path.StartsWith("Assets/_Project/_Scenes/"));
            EditorBuildSettings.scenes = ordered
                .Select(path => new EditorBuildSettingsScene(path, true))
                .Concat(rest)
                .ToArray();
        }

        // Tách khỏi Run để chạy riêng ở batch mode mà không phải chạy cả Setup Project.
        public static void ApplyBuildSettings()
        {
            PutScenesInBuildOrder();
            ApplyPlayerSettings();
            AssetDatabase.SaveAssets();
        }

        private static void ApplyPlayerSettings()
        {
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, AndroidBuild.PackageName);

            // Hai tên này quyết định thư mục persistentDataPath chứa save; không đụng Bundle Identifier.
            PlayerSettings.companyName = "Sweet-Yuu";
            PlayerSettings.productName = "BunDauPeo";

            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)AndroidBuild.TargetSdk;
            PlayerSettings.Android.bundleVersionCode = AndroidBuild.VersionCode;

            // Web (D-018): Gzip chạy được cả khi máy chủ gửi sai header; khung 16:9.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.template = WebGLBuild.Template;
            PlayerSettings.defaultWebScreenWidth = WebGLBuild.Width;
            PlayerSettings.defaultWebScreenHeight = WebGLBuild.Height;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            // Xoay theo cảm biến kể cả khi công tắc Auto-rotate của OS tắt (ImmersiveMode ép thêm SENSOR_LANDSCAPE lúc chạy).
            SetUseOsAutorotation(false);
        }

        // PlayerSettings không có API công khai cho "Use OS Auto-rotation": ghi qua SerializedObject của ProjectSettings.asset.
        internal static bool GetUseOsAutorotation() => OsAutorotationProperty(out _).boolValue;

        private static void SetUseOsAutorotation(bool value)
        {
            var property = OsAutorotationProperty(out var so);
            property.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty OsAutorotationProperty(out SerializedObject so)
        {
            so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            return so.FindProperty("useOSAutorotation");
        }

        // Số sao khởi điểm: R = 1, SR = 2, SSR = 3. Chỉ là giá trị mẫu, user chỉnh riêng từng nhân vật.
        private static int StarsFor(Rarity rarity) => (int)rarity + 1;

        private static void FillMissingStars(CharacterDefinition[] characters)
        {
            foreach (var character in characters)
            {
                var so = new SerializedObject(character);
                var stars = so.FindProperty("_stars");
                if (stars.intValue != 0) continue;
                stars.intValue = StarsFor(character.Rarity);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // Cùng khuôn FillMissingStars: chỉ điền khi còn Unset; Id lạ (đã đổi tên) thì bỏ qua.
        private static void FillMissingClass(CharacterDefinition[] characters)
        {
            foreach (var character in characters)
            {
                var so = new SerializedObject(character);
                var cls = so.FindProperty("_class");
                if (cls.enumValueIndex != (int)CharacterClass.Unset) continue;
                var row = CharacterTable.FirstOrDefault(r => r.Id == character.Id);
                if (row.Id == null) continue;
                cls.enumValueIndex = (int)row.Class;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
        }

        internal static void EnsureFolderPath(string folder)
        {
            if (string.IsNullOrEmpty(folder)) return;
            folder = folder.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(folder)) return;
            var parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            var name = Path.GetFileName(folder);
            if (!string.IsNullOrEmpty(parent)) EnsureFolderPath(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        internal static void SetObjects(SerializedProperty array, Object[] values)
        {
            array.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        // Gán field private qua SerializedObject, cùng cách với TestData, để không thêm setter vào code game.
        internal static void Apply(Object target, Action<SerializedObject> set)
        {
            var so = new SerializedObject(target);
            set(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
