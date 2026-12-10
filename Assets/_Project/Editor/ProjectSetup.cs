using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BunDauPeo.Boot;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Gacha;
using BunDauPeo.Missions;
using BunDauPeo.Restaurant;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace BunDauPeo.EditorTools
{
    // Chạy lại được: asset đã có thì giữ nguyên, để không ghi đè số bạn đã chỉnh trong Inspector.
    public static class ProjectSetup
    {
        public const string BootScenePath = "Assets/_Project/Scenes/Boot.unity";
        public const string CatalogPath = "Assets/_Project/Characters/Data/CharacterCatalog.asset";
        public const string NewGameConfigPath = "Assets/_Project/Boot/Data/NewGameConfig.asset";
        public const string TitleScenePath = "Assets/_Project/Scenes/Title.unity";
        public const string RestaurantScenePath = "Assets/_Project/Scenes/Restaurant.unity";
        public const string BattleScenePath = "Assets/_Project/Scenes/Battle.unity";
        // Ba scene cũ đã thành panel trong Restaurant.unity (UI hub); Run xoá chúng bằng AssetDatabase.DeleteAsset khi còn.
        public static readonly string[] RemovedScenePaths =
        {
            "Assets/_Project/Scenes/Gacha.unity", "Assets/_Project/Scenes/Characters.unity", "Assets/_Project/Scenes/StageSelect.unity",
        };
        public const string BannerPath ="Assets/_Project/Gacha/Data/banner_standard.asset";
        public const string BannerCatalogPath = "Assets/_Project/Gacha/Data/GachaBannerCatalog.asset";
        public const string RestaurantConfigPath = "Assets/_Project/Restaurant/Data/RestaurantConfig.asset";
        public const string UpgradeCatalogPath = "Assets/_Project/Restaurant/Data/UpgradeCatalog.asset";
        public const string FurnitureCatalogPath = "Assets/_Project/Restaurant/Data/FurnitureCatalog.asset";
        public const string CombatConfigPath = "Assets/_Project/Combat/Data/CombatConfig.asset";
        public const string StageCatalogPath = "Assets/_Project/Combat/Data/StageCatalog.asset";
        public const string ChapterCatalogPath = "Assets/_Project/Combat/Data/ChapterCatalog.asset";
        public const string MissionCatalogPath = "Assets/_Project/Missions/Data/MissionCatalog.asset";
        private const string MissionsFolder = "Assets/_Project/Missions/Data/Missions";
        public const string StarConfigPath = "Assets/_Project/Characters/Data/StarConfig.asset";
        public const string LevelConfigPath = "Assets/_Project/Characters/Data/LevelConfig.asset";

        private const string CharacterData = "Assets/_Project/Characters/Data";
        private const string SkillsFolder = CharacterData + "/Skills";
        private const string CharactersFolder = CharacterData + "/Characters";
        private const string PortraitSprite = "UI/Skin/UISprite.psd";
        private const string IconSprite = "UI/Skin/Knob.psd";

        private static readonly (string File, string Display, SkillKind Kind, SkillTarget Target, SkillEffect Effect, float Power, int Cooldown, int Energy)[] SkillTable =
        {
            ("BasicStrike", "Basic Strike", SkillKind.Basic, SkillTarget.SingleEnemy, SkillEffect.Damage, 1.0f, 0, 0),
            ("PowerStrike", "Power Strike", SkillKind.Skill, SkillTarget.SingleEnemy, SkillEffect.Damage, 1.8f, 3, 0),
            ("Heal", "Heal", SkillKind.Skill, SkillTarget.SingleAlly, SkillEffect.Heal, 1.2f, 4, 0),
            ("Finisher", "Finisher", SkillKind.Ultimate, SkillTarget.AllEnemies, SkillEffect.Damage, 2.5f, 0, 100),
        };

        private static readonly (string Id, string Name, Rarity Rarity, CharacterClass Class, int Hp, int Atk, int Def, int Spd, int Cook, int Serve, int Cashier, string Skill)[] CharacterTable =
        {
            ("char_nem_chua", "Nem Chua", Rarity.R, CharacterClass.Fighter, 800, 80, 40, 100, 30, 20, 10, "PowerStrike"),
            ("char_cha_com", "Chả Cốm", Rarity.R, CharacterClass.Marksman, 900, 70, 50, 95, 20, 30, 10, "PowerStrike"),
            ("char_dau_phu", "Đậu Phụ", Rarity.R, CharacterClass.Support, 1000, 60, 60, 90, 10, 20, 30, "Heal"),
            ("char_mam_tom", "Mắm Tôm", Rarity.SR, CharacterClass.Mage, 1000, 110, 50, 110, 50, 30, 20, "PowerStrike"),
            ("char_long_doi", "Lòng Dồi", Rarity.SR, CharacterClass.Tank, 1200, 90, 70, 100, 30, 50, 20, "Heal"),
            ("char_bun_la", "Bún Lá", Rarity.SSR, CharacterClass.Fighter, 1400, 130, 80, 120, 60, 50, 50, "PowerStrike"),
        };

        private const string RestaurantData = "Assets/_Project/Restaurant/Data";

        // Số mẫu của spec Restaurant 3.2 (món, khách, sự cố) và 3.4 (nâng cấp).
        private static readonly (string File, string Name, long Price, float CookSeconds)[] DishTable =
        {
            ("Dish_BunDauMamTom", "Bún đậu mắm tôm", 20, 6f),
            ("Dish_ChaCom", "Chả cốm", 15, 4f),
            ("Dish_NemChuaRan", "Nem chua rán", 25, 5f),
            // Ba món mở bằng nâng cấp Thực đơn mở món ở Lv6/12/18 (spec redesign 5.1; giá và giây nấu CHỜ USER DUYỆT).
            ("Dish_DoiSun", "Dồi sụn", 30, 7f),
            ("Dish_ThitChanGioLuoc", "Thịt chân giò luộc", 40, 8f),
            ("Dish_LongLuoc", "Lòng luộc", 35, 6f),
        };

        private static readonly (string File, string Name, float Weight, float Patience, float Pay)[] CustomerTable =
        {
            ("Customer_Normal", "Khách thường", 6f, 40f, 1.0f),
            ("Customer_Gourmet", "Khách sành ăn", 3f, 30f, 1.5f),
            ("Customer_Hurry", "Khách vội", 1f, 20f, 1.2f),
        };

        private static readonly (string Id, string Name, UpgradeEffect Effect, float[] Values, long[] Coins, long[] Materials, int[] Gates)[] UpgradeTable =
        {
            ("up_tables", "Bàn", UpgradeEffect.Tables, new[] { 4f, 5f, 6f, 7f, 8f }, new[] { 300L, 600, 1200, 2400, 4800 }, new[] { 5L, 10, 15, 20, 25 }, new[] { 2, 6, 10, 14, 18 }),
            ("up_cook_slots", "Số trạm bếp", UpgradeEffect.CookSlots, new[] { 2f, 3f }, new[] { 500L, 1500 }, new[] { 10L, 30 }, new[] { 6, 14 }),
            ("up_serve_slots", "Số trạm phục vụ", UpgradeEffect.ServeSlots, new[] { 2f, 3f }, new[] { 500L, 1500 }, new[] { 10L, 30 }, new[] { 6, 14 }),
            ("up_cashier_slots", "Số trạm thu ngân", UpgradeEffect.CashierSlots, new[] { 2f, 3f }, new[] { 500L, 1500 }, new[] { 10L, 30 }, new[] { 6, 14 }),
            ("up_arrivals", "Biển hiệu", UpgradeEffect.ArrivalInterval, new[] { 0.9f, 0.81f, 0.73f, 0.66f, 0.59f }, new[] { 300L, 600, 1200, 2400, 4800 }, new[] { 5L, 10, 15, 20, 25 }, new[] { 2, 6, 10, 14, 18 }),
            ("up_prices", "Thực đơn", UpgradeEffect.DishPrice, new[] { 1.1f, 1.2f, 1.3f, 1.4f, 1.5f }, new[] { 400L, 800, 1600, 3200, 6400 }, new[] { 5L, 10, 15, 20, 25 }, new[] { 2, 6, 10, 14, 18 }),
            // Spec redesign 5.1: chi phí Coin ≈ 300 × 2^(n−1), Material ≈ 5n; cổng cấp người chơi Lv 2/6/10/14/18.
            ("up_cook_speed", "Tốc độ nấu", UpgradeEffect.CookSpeed, new[] { 0.9f, 0.8f, 0.7f, 0.6f, 0.5f }, new[] { 300L, 600, 1200, 2400, 4800 }, new[] { 5L, 10, 15, 20, 25 }, new[] { 2, 6, 10, 14, 18 }),
            ("up_serve_speed", "Tốc độ bưng", UpgradeEffect.ServeSpeed, new[] { 0.9f, 0.8f, 0.7f, 0.6f, 0.5f }, new[] { 300L, 600, 1200, 2400, 4800 }, new[] { 5L, 10, 15, 20, 25 }, new[] { 2, 6, 10, 14, 18 }),
            ("up_cashier_speed", "Tốc độ thu tiền", UpgradeEffect.CashierSpeed, new[] { 0.9f, 0.8f, 0.7f, 0.6f, 0.5f }, new[] { 300L, 600, 1200, 2400, 4800 }, new[] { 5L, 10, 15, 20, 25 }, new[] { 2, 6, 10, 14, 18 }),
            ("up_waiting_line", "Khu chờ", UpgradeEffect.WaitingLine, new[] { 6f, 8f, 10f, 12f, 14f }, new[] { 300L, 600, 1200, 2400, 4800 }, new[] { 5L, 10, 15, 20, 25 }, new[] { 2, 6, 10, 14, 18 }),
            // Thực đơn mở món: món 4, 5, 6 ở Lv6/12/18; chi phí CHỜ USER DUYỆT.
            ("up_menu_dishes", "Thực đơn mở món", UpgradeEffect.MenuDishes, new[] { 4f, 5f, 6f }, new[] { 600L, 1200, 2400 }, new[] { 10L, 20, 30 }, new[] { 6, 12, 18 }),
        };

        // Số khởi điểm nội thất (spec Nội thất 2, 3): mua tối đa 5 lần, chậu 3 điểm 200 Coin, kệ 5 điểm 450 Coin; món chức năng không bán.
        private static readonly (string Id, string Name, string NameEn, FurnitureKind Kind, int W, int H, int Points, long Cost, int Max, Color Tint, Vector2[] Spots, Vector2[] ServeSpots)[] FurnitureTable =
        {
            ("table", "Bàn", "Table", FurnitureKind.Table, 2, 1, 0, 0L, 0, new Color(0.65f, 0.45f, 0.25f), new Vector2[0], new Vector2[0]),
            ("kitchen", "Bếp", "Kitchen", FurnitureKind.Kitchen, 3, 1, 0, 0L, 0, new Color(0.55f, 0.55f, 0.6f),
                new[] { new Vector2(0.5f, 1.5f), new Vector2(1.5f, 1.5f), new Vector2(2.5f, 1.5f) },
                new[] { new Vector2(1.5f, 2.5f), new Vector2(2.5f, 2.5f), new Vector2(0.5f, 2.5f) }),
            ("cashier", "Thu ngân", "Cashier", FurnitureKind.Cashier, 2, 1, 0, 0L, 0, new Color(0.8f, 0.65f, 0.2f),
                new[] { new Vector2(0.5f, 1.5f), new Vector2(1.5f, 1.5f), new Vector2(1f, 2.5f) }, new Vector2[0]),
            ("plant", "Chậu cây", "Plant", FurnitureKind.Decor, 1, 1, 3, 200L, 5, new Color(0.3f, 0.7f, 0.35f), new Vector2[0], new Vector2[0]),
            ("shelf", "Kệ", "Shelf", FurnitureKind.Decor, 2, 1, 5, 450L, 5, new Color(0.6f, 0.4f, 0.3f), new Vector2[0], new Vector2[0]),
        };

        // Nội thất chất lượng (spec redesign 4.2): mỗi mục 2 món rẻ nhất, điểm 40/60 (Thời tiết xấu 50/50). Giá Coin CHỜ USER DUYỆT.
        // Cleaning: độ bẩn giảm mỗi giây (spec 4.4). Mua tối đa 1 mỗi món; hình tạm là khối màu (_PH sau).
        private static readonly (string Id, string Name, string NameEn, QualityCategory Category, int Points, long Cost, int Level, float Cleaning, int W, int H, Color Tint)[] QualityFurnitureTable =
        {
            ("broom", "Chổi và thùng rác", "Broom and bin", QualityCategory.Hygiene, 40, 200L, 2, 0.05f, 1, 1, new Color(0.55f, 0.75f, 0.85f)),
            ("robot_vacuum", "Robot hút bụi", "Robot vacuum", QualityCategory.Hygiene, 60, 3000L, 10, 0.15f, 1, 1, new Color(0.7f, 0.85f, 0.95f)),
            ("alarm_bell", "Chuông báo động", "Alarm bell", QualityCategory.Safety, 40, 400L, 4, 0f, 1, 1, new Color(0.85f, 0.35f, 0.3f)),
            ("camera", "Camera an ninh", "Security camera", QualityCategory.Safety, 60, 900L, 5, 0f, 1, 1, new Color(0.45f, 0.45f, 0.5f)),
            ("waiting_chairs", "Ghế chờ", "Waiting chairs", QualityCategory.Waiting, 40, 500L, 5, 0f, 2, 1, new Color(0.75f, 0.55f, 0.35f)),
            ("toilet", "Nhà vệ sinh", "Restroom", QualityCategory.Waiting, 60, 2000L, 10, 0f, 2, 1, new Color(0.85f, 0.85f, 0.9f)),
            ("water_cooler", "Tủ nước", "Water cooler", QualityCategory.Drinks, 40, 300L, 2, 0f, 1, 1, new Color(0.4f, 0.65f, 0.9f)),
            ("cold_bar", "Quầy nước lạnh", "Cold drinks bar", QualityCategory.Drinks, 60, 3500L, 14, 0f, 2, 1, new Color(0.3f, 0.55f, 0.8f)),
            ("tv_speaker", "Loa và TV", "Speaker and TV", QualityCategory.Entertainment, 40, 1000L, 7, 0f, 1, 1, new Color(0.25f, 0.25f, 0.3f)),
            ("karaoke", "Karaoke", "Karaoke", QualityCategory.Entertainment, 60, 4000L, 12, 0f, 2, 1, new Color(0.7f, 0.35f, 0.7f)),
            ("umbrella_stand", "Chỗ để ô", "Umbrella stand", QualityCategory.BadWeather, 50, 250L, 3, 0f, 1, 1, new Color(0.35f, 0.5f, 0.75f)),
            ("towel_tray", "Khay lau khăn", "Towel tray", QualityCategory.BadWeather, 50, 350L, 4, 0f, 1, 1, new Color(0.9f, 0.9f, 0.8f)),
        };

        // Quà nội thất mức 4 của khách quen (Phiên 5d): không bán, MaxOwned 1, vào Kho khi mở đoạn 4. Điểm Trang trí 8 là số TẠM chờ user duyệt; hình tạm là khối màu (đổi qua FurnitureArt).
        private static readonly (string Id, string Name, string NameEn, int Points, Color Tint, string Customer)[] StoryGiftTable =
        {
            ("gift_flower_pot", "Chậu hoa của Cô Mai", "Co Mai's flower pot", 8, new Color(0.95f, 0.55f, 0.65f), "Iconic_CoMai"),
            ("gift_helmet", "Mũ bảo hiểm của Chú Tư", "Chu Tu's helmet", 8, new Color(0.85f, 0.35f, 0.25f), "Iconic_ChuTu"),
            ("gift_word_board", "Bảng chữ của Thầy Khoa", "Teacher Khoa's word board", 8, new Color(0.35f, 0.45f, 0.35f), "Iconic_ThayKhoa"),
        };

        private const string CombatData = "Assets/_Project/Combat/Data";

        // Số mẫu của spec Combat 3.5. Đánh thường của quái dùng lại Skill_BasicStrike của nhân vật.
        private static readonly (string File, string Display, SkillKind Kind, SkillTarget Target, SkillEffect Effect, float Power, int Cooldown, int Energy)[] EnemySkillTable =
        {
            ("Claw", "Cào mạnh", SkillKind.Skill, SkillTarget.SingleEnemy, SkillEffect.Damage, 1.8f, 3, 0),
            ("Roar", "Gầm", SkillKind.Skill, SkillTarget.AllEnemies, SkillEffect.Damage, 1.0f, 3, 0),
        };

        private static readonly (string File, string Name, int Hp, int Atk, int Def, int Spd, string Skill, bool Boss)[] EnemyTable =
        {
            ("Enemy_Fly", "Ruồi Bàn", 500, 60, 30, 90, null, false),
            ("Enemy_Rat", "Chuột Bếp", 900, 85, 45, 100, null, false),
            ("Enemy_Roach", "Gián Kho", 1300, 110, 60, 85, "Claw", false),
            ("Enemy_RoachElite", "Gián Thép", 2200, 150, 85, 95, "Claw", false),
            ("Enemy_RatChief", "Thủ lĩnh Chuột", 2600, 110, 50, 100, "Claw", true),
            ("Enemy_RatKing", "Chuột Chúa", 7000, 135, 70, 105, "Roar", true),
        };

        // Đợt là danh sách file quái; thưởng theo thứ tự Material rồi Gem.
        // Demo (D-020, spec demo-stop-points mục 2): 2 chương × 10 màn đánh, màn 10 là thủ lĩnh. Số đợt/quái/thưởng là SỐ TẠM, chốt bằng mô phỏng cân bằng.
        private static readonly (string Id, string Name, StageKind Kind, string[][] Waves, int Stamina, long FirstMaterial, long FirstGem, long RepeatMaterial, long RepeatGem)[] StageTable =
        {
            Battle("st_1_1", "1-1", 30, 150, "Fly Fly"),
            Battle("st_1_2", "1-2", 40, 150, "Fly Fly", "Fly Fly Fly"),
            Battle("st_1_3", "1-3", 50, 150, "Fly Rat", "Rat Rat", "Fly Rat Rat"),
            Battle("st_1_4", "1-4", 60, 150, "Fly Fly Rat", "Rat Rat"),
            Battle("st_1_5", "1-5", 70, 200, "Rat Rat", "Fly Rat Rat"),
            Battle("st_1_6", "1-6", 80, 200, "Fly Rat", "Rat Rat"),
            Battle("st_1_7", "1-7", 90, 200, "Rat Rat", "Roach Rat"),
            Battle("st_1_8", "1-8", 100, 200, "Roach Rat", "Rat Rat Rat"),
            Battle("st_1_9", "1-9", 110, 200, "Roach Rat", "Roach Rat Rat"),
            Battle("st_1_10", "1-10", 150, 500, "Rat Rat", "Roach Rat", "RatChief"),
            Battle("st_2_1", "2-1", 120, 250, "Roach RoachElite RoachElite", "RoachElite RoachElite RoachElite"),
            Battle("st_2_2", "2-2", 130, 250, "RoachElite RoachElite RoachElite Rat", "Roach RoachElite RoachElite Roach"),
            Battle("st_2_3", "2-3", 140, 250, "Roach RoachElite RoachElite Rat", "RoachElite RoachElite RoachElite"),
            Battle("st_2_4", "2-4", 150, 250, "RoachElite RoachElite Roach Roach", "RoachElite RoachElite RoachElite"),
            Battle("st_2_5", "2-5", 160, 250, "RoachElite RoachElite Roach Roach", "RoachElite RoachElite RoachElite"),
            Battle("st_2_6", "2-6", 170, 250, "RoachElite RoachElite RoachElite Roach", "RoachElite RoachElite Roach Roach Roach"),
            Battle("st_2_7", "2-7", 180, 250, "RoachElite RoachElite RoachElite Roach", "RoachElite RoachElite RoachElite Roach Roach"),
            Battle("st_2_8", "2-8", 190, 250, "RoachElite RoachElite RoachElite", "RoachElite RoachElite Roach Roach", "RoachElite RoachElite RoachElite Roach"),
            Battle("st_2_9", "2-9", 200, 250, "RoachElite RoachElite RoachElite", "RoachElite RoachElite Roach Roach", "RoachElite RoachElite RoachElite Roach"),
            Battle("st_2_10", "2-10", 250, 500, "RoachElite RoachElite RoachElite", "RoachElite RoachElite RoachElite RoachElite", "RatKing"),
        };

        // "Fly Rat" = một đợt gồm Enemy_Fly và Enemy_Rat. Đánh lại = thưởng gốc, Gem 1/5 (làm tròn lên 30).
        private static (string, string, StageKind, string[][], int, long, long, long, long) Battle(string id, string name, long material, long gem, params string[] waves) =>
            (id, name, StageKind.Battle, waves.Select(w => w.Split(' ').Select(e => "Enemy_" + e).ToArray()).ToArray(), 10, material, gem, material, Math.Max(30, gem / 5));

        // Bảng chapter tạm (spec Nhiều chương mục 8): thứ tự dòng và thứ tự màn trong dòng ghép thành StageCatalog phẳng, nên
        // phải khớp thứ tự StageTable (Cốt truyện sửa bảng này, không sửa code). Màn thủ lĩnh: màn đánh cuối của mỗi chương.
        private static readonly (string Id, int Part, int Number, string Title, string TitleEn, Color Tint, string[] Stages)[] ChapterTable =
        {
            ("ch0_1", 0, 1, "Tỉnh dậy ở Threat City", "Waking up in Threat City", new Color(0.30f, 0.45f, 0.35f), StageIds(1)),
            ("ch0_2", 0, 2, "Kho mắm có khách lạ", "A stranger in the fish-sauce store", new Color(0.45f, 0.38f, 0.28f), StageIds(2)),
        };

        private static string[] StageIds(int chapter) => Enumerable.Range(1, 10).Select(i => $"st_{chapter}_{i}").ToArray();

        private static readonly string[] BossStageIds = { "st_1_10", "st_2_10" };

        private static readonly string[] StarterIds = { "char_nem_chua", "char_cha_com", "char_dau_phu" };

        [MenuItem("Tools/BunDauPeo/Setup Project")]
        public static void Run()
        {
            EnsureFolder(CharacterData, "Skills");
            EnsureFolder(CharacterData, "Characters");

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

            EnsureFolder("Assets/_Project/Gacha", "Data");
            var banner = GetOrCreateBanner(BannerPath, characters);
            GetOrCreateAsset<GachaBannerCatalog>(BannerCatalogPath, asset =>
                Apply(asset, so => SetObjects(so.FindProperty("_items"), new Object[] { banner })));

            // Số khởi điểm nằm ở field initializer của StarConfig; asset đã có thì giữ số bạn đã chỉnh.
            GetOrCreateAsset<StarConfig>(StarConfigPath, null);
            GetOrCreateAsset<LevelConfig>(LevelConfigPath, null);

            CreateRestaurantData();
            CreateCombatData();
            CreateMissionData();
            FillEnglishNames();

            CreateBootScene();
            CreateTitleScene();
            CreateRestaurantScene();
            DeleteRemovedScenes();
            CreateBattleScene();
            WireBootScene();
            ApplyBuildSettings();
            Debug.Log("ProjectSetup: done.");
        }

        // Run giữ scene Restaurant đã có; lệnh này dựng lại từ builder (ghi đè cùng đường dẫn nên GUID và Build Settings không đổi).
        // Chỉ tạo/vá dữ liệu quán (không đụng scene): `unity run . -- -executeMethod BunDauPeo.EditorTools.ProjectSetup.ApplyRestaurantData`.
        public static void ApplyRestaurantData()
        {
            CreateRestaurantData();
            FillEnglishNames();
        }

        [MenuItem("Tools/BunDauPeo/Rebuild Restaurant Scene")]
        public static void RebuildRestaurantScene() => RestaurantSceneBuilder.Create(RestaurantScenePath);

        [MenuItem("Tools/BunDauPeo/Rebuild Title Scene")]
        public static void RebuildTitleScene() => TitleSceneBuilder.Create(TitleScenePath);

        [MenuItem("Tools/BunDauPeo/Rebuild Battle Scene")]
        public static void RebuildBattleScene() => BattleSceneBuilder.Create(BattleScenePath);

        public static T GetOrCreateAsset<T>(string path, Action<T> init) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;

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
                so.FindProperty("_displayName").stringValue = row.Name;
                so.FindProperty("_icon").objectReferenceValue = icon;
                so.FindProperty("_basePrice").longValue = row.Price;
                so.FindProperty("_cookSeconds").floatValue = row.CookSeconds;
            }))).ToArray();

            var customers = CustomerTable.Select(row => GetOrCreateAsset<CustomerDefinition>($"{RestaurantData}/{row.File}.asset", asset => Apply(asset, so =>
            {
                so.FindProperty("_displayName").stringValue = row.Name;
                so.FindProperty("_sprite").objectReferenceValue = icon;
                so.FindProperty("_spawnWeight").floatValue = row.Weight;
                so.FindProperty("_patienceSeconds").floatValue = row.Patience;
                so.FindProperty("_payMultiplier").floatValue = row.Pay;
            }))).ToArray();

            var upgrades = UpgradeTable.Select(row => GetOrCreateAsset<UpgradeDefinition>($"{RestaurantData}/Upgrade_{row.Id}.asset", asset => Apply(asset, so =>
            {
                so.FindProperty("_id").stringValue = row.Id;
                so.FindProperty("_displayName").stringValue = row.Name;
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
                    cost.arraySize = 2;
                    SetCost(cost.GetArrayElementAtIndex(0), CurrencyType.Coin, row.Coins[i]);
                    SetCost(cost.GetArrayElementAtIndex(1), CurrencyType.Material, row.Materials[i]);
                }
            }))).ToArray();

            var catalog = GetOrCreateAsset<UpgradeCatalog>(UpgradeCatalogPath, asset =>
                Apply(asset, so => SetObjects(so.FindProperty("_items"), upgrades)));

            var furniture = FurnitureTable.Select(row => GetOrCreateAsset<FurnitureDefinition>($"{RestaurantData}/Furniture_{row.Id}.asset", asset => Apply(asset, so =>
            {
                so.FindProperty("_id").stringValue = row.Id;
                so.FindProperty("_displayName").stringValue = row.Name;
                so.FindProperty("_displayNameEn").stringValue = row.NameEn;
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
                so.FindProperty("_displayName").stringValue = row.Name;
                so.FindProperty("_displayNameEn").stringValue = row.NameEn;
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
                so.FindProperty("_displayName").stringValue = "Cô Mai";
                so.FindProperty("_displayNameEn").stringValue = "Co Mai";
                so.FindProperty("_miniGameId").stringValue = "memory";
            }));
            var tu = GetOrCreateAsset<IconicCustomerDefinition>($"{RestaurantData}/Iconic_ChuTu.asset", asset => Apply(asset, so =>
            {
                so.FindProperty("_id").stringValue = "chu_tu";
                so.FindProperty("_displayName").stringValue = "Chú Tư";
                so.FindProperty("_displayNameEn").stringValue = "Chu Tu";
                so.FindProperty("_miniGameId").stringValue = "connect";
            }));
            var khoa = GetOrCreateAsset<IconicCustomerDefinition>($"{RestaurantData}/Iconic_ThayKhoa.asset", asset => Apply(asset, so =>
            {
                so.FindProperty("_id").stringValue = "thay_khoa";
                so.FindProperty("_displayName").stringValue = "Thầy Khoa";
                so.FindProperty("_displayNameEn").stringValue = "Teacher Khoa";
                so.FindProperty("_miniGameId").stringValue = "wordle";
            }));
            EnsureStories(mai, "mai", "Cô Mai", "Co Mai", new[]
            {
                    "Ôi, cô để quên ví ở sạp hoa rồi! Cho cô ghi sổ nhé, mai cô trả, cô hứa đấy.",
                    "Hôm nay cô lại quên mình gọi món gì. Chỉ nhớ mang máng cái mùi mắm tôm hồi nhỏ thôi.",
                    "Hồi xưa mẹ cô bán bún đậu ngay góc phố này. Ngồi ở đây là cô nhớ mẹ.",
                    "Cô có chậu hoa nhỏ muốn tặng quán. Cảm ơn con vì lúc nào cũng nhớ giùm cô.",
            }, new[]
            {
                    "Oh, I left my purse at the flower stall! Put it on my tab, I'll pay tomorrow, I promise.",
                    "I forgot what I ordered again. I only vaguely remember the smell of shrimp paste from my childhood.",
                    "My mother used to sell bun dau right on this corner. Sitting here, I miss her.",
                    "I have a little flower pot for the shop. Thank you for always remembering for me.",
            }, new[] { "Quên ví", "Mùi mắm tôm", "Góc phố của mẹ", "Chậu hoa tặng quán" }, new[] { "Forgotten purse", "Smell of shrimp paste", "Mother's street corner", "A flower pot for the shop" });
            EnsureStories(tu, "tu", "Chú Tư", "Chu Tu", new[]
            {
                    "Quán có mẹt nào to nhất không? Chú thách ăn hết, ăn không hết chú trả gấp đôi!",
                    "Chạy xe ôm ban đêm thấy đủ chuyện, nhưng chú chỉ kể cho ai nghe tới khuya thôi nhé.",
                    "Hồi mới tới thành phố, chú chở một đứa nhỏ lạc đường về tận nhà. Nó cứ nhìn quanh như chưa từng thấy phố.",
                    "Cái mũ bảo hiểm này chú đội mười năm rồi. Tặng quán, coi như chú gửi lại chỗ ngồi quen.",
            }, new[]
            {
                    "What's the biggest platter you have? I dare myself to finish it, or I pay double!",
                    "A night motorbike taxi sees everything, but I only tell it to someone who listens until late.",
                    "When I was new in the city, I drove a lost kid all the way home. He kept looking around like he had never seen a street.",
                    "I've worn this helmet for ten years. It's yours now, so I always have my usual seat.",
            }, new[] { "Thách ăn hết mẹt", "Chuyện chở khách đêm", "Chuyến xe đầu tiên", "Mũ bảo hiểm" }, new[] { "Eat the whole platter", "Night rides", "The first ride", "The helmet" });
            EnsureStories(khoa, "khoa", "Thầy Khoa", "Teacher Khoa", new[]
            {
                    "Mỗi lần ăn bún đậu, thầy đố một chữ. Trả lời được thì thầy khao thêm miếng chả.",
                    "Học trò cũ của thầy giờ đi khắp nơi, chẳng ai ghé thăm. Thầy tiếc, nhưng thầy không trách.",
                    "Thầy giữ một cuốn sổ từ vựng từ hồi trẻ. Trang nào cũng có chữ thầy chưa dám đố ai.",
                    "Thầy tặng quán tấm bảng nhỏ này. Hôm nào quán đông, cứ viết món ăn lên đó cho thầy xem.",
            }, new[]
            {
                    "Every time I eat bun dau, I set a word puzzle. Answer it and I'll treat you to an extra cha slice.",
                    "My old students travel everywhere now and none visit. I miss them, but I don't blame them.",
                    "I've kept a vocabulary notebook since I was young. Every page has a word I never dared to ask anyone.",
                    "I give the shop this little board. When it's busy, write the dishes on it for me to see.",
            }, new[] { "Chữ đố mỗi bữa", "Tiếc học trò cũ", "Cuốn sổ từ vựng", "Bảng chữ" }, new[] { "A word each meal", "Missing old students", "The vocabulary notebook", "The word board" });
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

        // 4 kịch bản StoryScript cho một khách (Stories/Story_<khách>_<n>.asset, 1 dòng thoại vi+en, sửa trong Inspector); idempotent: chỉ nối vào ô còn trống.
        private static void EnsureStories(IconicCustomerDefinition customer, string key, string nameVi, string nameEn, string[] textsVi, string[] textsEn, string[] titlesVi, string[] titlesEn)
        {
            if (!AssetDatabase.IsValidFolder($"{RestaurantData}/Stories")) AssetDatabase.CreateFolder(RestaurantData, "Stories");
            var so = new SerializedObject(customer);
            var array = so.FindProperty("_stories");
            if (array.arraySize != textsVi.Length) array.arraySize = textsVi.Length;
            var changed = false;
            for (var i = 0; i < textsVi.Length; i++)
            {
                var element = array.GetArrayElementAtIndex(i);
                if (element.objectReferenceValue != null) continue;
                var vi = textsVi[i];
                var en = textsEn[i];
                element.objectReferenceValue = GetOrCreateAsset<StoryScript>($"{RestaurantData}/Stories/Story_{key}_{i + 1}.asset", asset => Apply(asset, s =>
                {
                    var lines = s.FindProperty("_lines");
                    lines.arraySize = 1;
                    var line = lines.GetArrayElementAtIndex(0);
                    line.FindPropertyRelative("SpeakerVi").stringValue = nameVi;
                    line.FindPropertyRelative("SpeakerEn").stringValue = nameEn;
                    line.FindPropertyRelative("TextVi").stringValue = vi;
                    line.FindPropertyRelative("TextEn").stringValue = en;
                }));
                changed = true;
            }
            if (changed)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(customer);
            }
            // Tên đoạn (Phiên 5c): chỉ điền khi còn trống, không ghi đè bản user sửa.
            for (var i = 0; i < titlesVi.Length; i++)
            {
                if (array.GetArrayElementAtIndex(i).objectReferenceValue is not StoryScript script) continue;
                var scriptSo = new SerializedObject(script);
                var titleVi = scriptSo.FindProperty("_titleVi");
                if (!string.IsNullOrEmpty(titleVi.stringValue)) continue;
                titleVi.stringValue = titlesVi[i];
                scriptSo.FindProperty("_titleEn").stringValue = titlesEn[i];
                scriptSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(script);
            }
        }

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
                so.FindProperty("_displayName").stringValue = row.Name;
                so.FindProperty("_displayNameEn").stringValue = row.NameEn;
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

        // 20 đoạn cốt truyện màn tạm (D-020), nguồn chữ: docs/superpowers/specs/2026-12-10-battle-story-lines-draft.md. Sẽ thay hoàn toàn bằng cốt truyện thật.
        // Chỉ tạo asset còn thiếu: chữ user đã sửa trong Inspector được giữ.
        private static readonly (string StageId, string Vi, string En)[] StageStoryTable =
        {
            ("st_1_1", "Bạn tỉnh dậy giữa một thành phố lạ, mùi bún đậu mắm tôm thoang thoảng đâu đây.", "You wake up in a strange city, the smell of bun dau mam tom drifting in the air."),
            ("st_1_2", "Lũ ruồi vo ve quanh con hẻm, chúng không muốn bạn đi tiếp.", "Flies buzz around the alley, as if they do not want you to go on."),
            ("st_1_3", "Một tấm bảng cũ ghi \"Threat City\": nơi bữa ăn nào cũng phải giành lấy.", "An old sign reads \"Threat City\": a place where every meal has to be fought for."),
            ("st_1_4", "Tiếng bụng réo dẫn bạn tới quán ăn ở cuối phố.", "A rumbling stomach leads you to the eatery at the end of the street."),
            ("st_1_5", "Chủ quán ở lại một mình và nhờ bạn đuổi lũ chuột khỏi bếp.", "The owner is all alone and asks you to drive the rats out of the kitchen."),
            ("st_1_6", "Trong bếp, bạn gặp những người bạn đầu tiên, cũng lạc tới thành phố này.", "In the kitchen you meet your first friends, who also got lost in this city."),
            ("st_1_7", "Mỗi món ăn giữ một ký ức, và bạn bắt đầu nhớ mình từng là ai.", "Every dish holds a memory, and you begin to remember who you were."),
            ("st_1_8", "Gián kéo đến theo mùi mắm, nhưng cả nhóm đứng vững.", "Roaches follow the smell of fish sauce, but the group holds its ground."),
            ("st_1_9", "Có ai đó phía sau đang điều khiển lũ quái, chúng ngày một đông.", "Someone behind the scenes is steering the pests, and there are more every day."),
            ("st_1_10", "Thủ lĩnh của lũ chuột chặn đường; hạ nó thì con hẻm mới yên.", "The rats' leader blocks the way; beat it and the alley will finally be quiet."),
            ("st_2_1", "Quán đã yên, nhưng kho mắm cuối phố bỗng sáng đèn giữa đêm.", "The eatery is calm again, but the fish-sauce store down the street lights up at night."),
            ("st_2_2", "Bạn lần theo mùi mắm nồng tới cánh cửa kho khép hờ.", "You follow the strong smell of fish sauce to the half-open door of the store."),
            ("st_2_3", "Bên trong có một vị khách lạ, không ăn gì mà chỉ nhìn bạn.", "Inside sits a stranger who eats nothing and only watches you."),
            ("st_2_4", "Vị khách nói kho mắm giữ một bí mật của cả thành phố.", "The stranger says the store keeps a secret of the whole city."),
            ("st_2_5", "Chuột trong kho không giống chuột ngoài phố: chúng canh giữ thứ gì đó.", "The rats in the store are not like the ones outside: they guard something."),
            ("st_2_6", "Mỗi thùng mắm mở ra lại thêm một manh mối nhỏ.", "Every barrel you open gives one more small clue."),
            ("st_2_7", "Gián và chuột bắt tay nhau, hẳn có kẻ đã dạy chúng phối hợp.", "Roaches and rats team up; someone must have taught them to work together."),
            ("st_2_8", "Người bạn đồng hành nhớ ra giọng nói đã gọi mình tới đây.", "A companion remembers the voice that called them here."),
            ("st_2_9", "Cửa tầng hầm hé mở, hơi lạnh phả ra mùi giáp xác.", "The cellar door creaks open and a cold breath smelling of shells drifts out."),
            ("st_2_10", "Chuột Chúa chắn lối; thắng nó thì kho mắm mới chịu nói ra bí mật.", "The Rat King bars the way; beat it and the store will give up its secret."),
        };

        private const string StoriesFolder = CombatData + "/Stories";

        private static StoryScript[] CreateStageStories() =>
            StageStoryTable.Select(row => GetOrCreateAsset<StoryScript>($"{StoriesFolder}/StageStory_{row.StageId}.asset", asset => Apply(asset, so =>
            {
                var label = row.StageId.Substring(3).Replace('_', '-');
                so.FindProperty("_titleVi").stringValue = "Màn " + label;
                so.FindProperty("_titleEn").stringValue = "Stage " + label;
                var lines = so.FindProperty("_lines");
                lines.arraySize = 1;
                var line = lines.GetArrayElementAtIndex(0);
                line.FindPropertyRelative("TextVi").stringValue = row.Vi;
                line.FindPropertyRelative("TextEn").stringValue = row.En;
            }))).ToArray();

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
            EnsureFolder("Assets/_Project/Combat", "Data");
            foreach (var folder in new[] { "Skills", "Enemies", "Stages", "Chapters", "Stories" }) EnsureFolder(CombatData, folder);

            MigrateDemoStages();
            var basic = AssetDatabase.LoadAssetAtPath<SkillDefinition>($"{SkillsFolder}/Skill_BasicStrike.asset");
            var enemySkills = EnemySkillTable.ToDictionary(row => row.File,
                row => CreateSkill(row, $"{CombatData}/Skills/EnemySkill_{row.File}.asset"));

            var enemies = EnemyTable.ToDictionary(row => row.File, row =>
                GetOrCreateAsset<EnemyDefinition>($"{CombatData}/Enemies/{row.File}.asset", asset => Apply(asset, so =>
                {
                    so.FindProperty("_displayName").stringValue = row.Name;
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
                    so.FindProperty("_displayName").stringValue = row.Name;
                    so.FindProperty("_kind").enumValueIndex = (int)row.Kind;
                    so.FindProperty("_staminaCost").intValue = row.Stamina;

                    var waves = so.FindProperty("_waves");
                    waves.arraySize = row.Waves.Length;
                    for (var i = 0; i < row.Waves.Length; i++)
                        SetObjects(waves.GetArrayElementAtIndex(i).FindPropertyRelative("_enemies"),
                            row.Waves[i].Select(file => (Object)enemies[file]).ToArray());

                    if (row.Kind == StageKind.Story) return;
                    SetRewards(so.FindProperty("_firstClearReward"), row.FirstMaterial, row.FirstGem);
                    SetRewards(so.FindProperty("_repeatReward"), row.RepeatMaterial, row.RepeatGem);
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

            EnsureExpPotionRewards(stages);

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
                    so.FindProperty("_title").stringValue = row.Title;
                    so.FindProperty("_titleEn").stringValue = row.TitleEn;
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
            ("new_upgrade", MissionTab.Newbie, MissionCounter.ClientFlag, 1, false, 50, 0, 0, 0),
            ("new_afk", MissionTab.Newbie, MissionCounter.ClientFlag, 1, false, 50, 0, 0, 0),
            ("new_star_up", MissionTab.Newbie, MissionCounter.StarUpEver, 1, false, 100, 0, 0, 0),
            ("new_win_10", MissionTab.Newbie, MissionCounter.BattleStagesCleared, 10, false, 200, 0, 0, 0),
        };

        // Tạo MissionCatalog + 13 MissionDefinition nếu chưa có; asset đã có thì giữ số user đã chỉnh.
        // Lần tạo catalog đầu tiên cũng đặt banner hiện tại thành "quay miễn phí mỗi ngày" (spec 5.3).
        public static void CreateMissionData()
        {
            EnsureFolder("Assets/_Project", "Missions");
            EnsureFolder("Assets/_Project/Missions", "Data");
            EnsureFolder("Assets/_Project/Missions/Data", "Missions");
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

        // Tên tiếng Anh theo tên tiếng Việt của asset. Nhân vật và món: bỏ dấu, viết hoa chữ đầu; tên khác dịch nghĩa.
        private static readonly Dictionary<string, string> EnglishNames = new()
        {
            ["Nem Chua"] = "Nem Chua", ["Chả Cốm"] = "Cha Com", ["Đậu Phụ"] = "Dau Phu", ["Mắm Tôm"] = "Mam Tom",
            ["Lòng Dồi"] = "Long Doi", ["Bún Lá"] = "Bun La",
            ["Bún đậu mắm tôm"] = "Bun Dau Mam Tom", ["Chả cốm"] = "Cha Com", ["Nem chua rán"] = "Nem Chua Ran", ["Dồi sụn"] = "Doi Sun", ["Thịt chân giò luộc"] = "Boiled Pork Knuckle", ["Lòng luộc"] = "Boiled Offal",
            ["Cào mạnh"] = "Savage Claw", ["Gầm"] = "Roar",
            ["Khách thường"] = "Regular Customer", ["Khách sành ăn"] = "Gourmet Customer", ["Khách vội"] = "Hurried Customer",
            ["Bếp tắc ga"] = "Blocked Stove", ["Khách làm đổ đồ"] = "Spilled Food", ["Máy tính tiền treo"] = "Frozen Register",
            ["Bàn"] = "Tables", ["Số trạm bếp"] = "Cook Stations", ["Số trạm phục vụ"] = "Server Stations", ["Số trạm thu ngân"] = "Cashier Stations",
            ["Biển hiệu"] = "Signboard", ["Thực đơn"] = "Menu",
            ["Tốc độ nấu"] = "Cook Speed", ["Tốc độ bưng"] = "Serve Speed", ["Tốc độ thu tiền"] = "Cashier Speed",
            ["Khu chờ"] = "Waiting Area", ["Thực đơn mở món"] = "Menu Unlock",
            ["Ruồi Bàn"] = "Table Fly", ["Chuột Bếp"] = "Kitchen Rat", ["Gián Kho"] = "Storeroom Roach", ["Chuột Chúa"] = "Rat King", ["Thủ lĩnh Chuột"] = "Rat Chief", ["Gián Thép"] = "Steel Roach",
            ["Cốt truyện 1"] = "Story 1", ["Cốt truyện 2"] = "Story 2", ["Banner Thường"] = "Standard Banner",
        };

        private static readonly Type[] NamedTypes =
        {
            typeof(CharacterDefinition), typeof(SkillDefinition), typeof(GachaBannerDefinition), typeof(DishDefinition),
            typeof(CustomerDefinition), typeof(UpgradeDefinition), typeof(EnemyDefinition), typeof(StageDefinition),
        };

        // Ba nâng cấp "Ô ..." nay là số TRẠM (nhân viên tự xếp, không còn ô theo vai; user 2026-12-03). Asset đã sinh không bị Setup ghi đè nên đổi riêng,
        // và chỉ đổi khi tên còn đúng bản cũ nguyên văn: tên user đã sửa tay giữ nguyên. Chạy: `unity run . -- -executeMethod BunDauPeo.EditorTools.ProjectSetup.RelabelStationUpgrades`.
        public static void RelabelStationUpgrades()
        {
            var renames = new[]
            {
                ("up_cook_slots", "Ô đầu bếp", "Cook Slots", "Số trạm bếp", "Cook Stations"),
                ("up_serve_slots", "Ô phục vụ", "Server Slots", "Số trạm phục vụ", "Server Stations"),
                ("up_cashier_slots", "Ô thu ngân", "Cashier Slots", "Số trạm thu ngân", "Cashier Stations"),
            };
            foreach (var (id, oldVi, oldEn, newVi, newEn) in renames)
            {
                var asset = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>($"{RestaurantData}/Upgrade_{id}.asset");
                if (asset == null) { Debug.LogWarning($"ProjectSetup: Upgrade_{id} not found."); continue; }

                if (RelabelIfOld(new SerializedObject(asset), oldVi, oldEn, newVi, newEn)) EditorUtility.SetDirty(asset);
            }

            AssetDatabase.SaveAssets();
        }

        // Chỉ đổi cặp tên khi CẢ tên Việt lẫn Anh còn bản cũ (Anh rỗng cũng tính cũ): user đã sửa tay một trong hai thì giữ nguyên cả hai. Trả true nếu có đổi.
        public static bool RelabelIfOld(SerializedObject so, string oldVi, string oldEn, string newVi, string newEn)
        {
            var vi = so.FindProperty("_displayName");
            var en = so.FindProperty("_displayNameEn");
            var enIsOld = en.stringValue == oldEn || string.IsNullOrWhiteSpace(en.stringValue);
            if (vi.stringValue != oldVi || !enIsOld) return false;

            vi.stringValue = newVi;
            en.stringValue = newEn;
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        // Chỉ điền ô _displayNameEn đang rỗng, không đè bản user đã sửa. Tên không dấu sẵn (Basic Strike, 1-1) dùng lại nguyên văn.
        internal static void FillEnglishNames()
        {
            foreach (var type in NamedTypes)
            foreach (var guid in AssetDatabase.FindAssets($"t:{type.Name}", new[] { "Assets/_Project" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath(path, type);
                var so = new SerializedObject(asset);
                var english = so.FindProperty("_displayNameEn");
                if (!string.IsNullOrWhiteSpace(english.stringValue)) continue;

                var vi = so.FindProperty("_displayName").stringValue;
                if (!EnglishNames.TryGetValue(vi, out var en))
                {
                    if (System.Text.RegularExpressions.Regex.IsMatch(vi, "[À-ỹĐđ]")) { Debug.LogWarning($"ProjectSetup: no English name for '{vi}' ({path})."); continue; }
                    en = vi;
                }

                english.stringValue = en;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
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

        // Gán lại danh sách theo bảng chỉ khi asset còn thiếu phần tử của bảng (mẫu EnsureExpPotionRewards: không đè bản user đã chỉnh).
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

        private static void SetBool(Object asset, string field, bool value)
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

        // Khởi điểm cấp nhân vật: thắng lần đầu 10 thuốc, đánh lại 3. Asset đã có chỉ thêm dòng còn thiếu, giữ số user đã chỉnh.
        public const long FirstClearExpPotion = 10;
        public const long RepeatExpPotion = 3;

        private static void EnsureExpPotionRewards(StageDefinition[] stages)
        {
            foreach (var stage in stages)
            {
                var so = new SerializedObject(stage);
                if (so.FindProperty("_kind").enumValueIndex != (int)StageKind.Battle) continue;
                var changed = AddPotionLine(so.FindProperty("_firstClearReward"), FirstClearExpPotion);
                changed |= AddPotionLine(so.FindProperty("_repeatReward"), RepeatExpPotion);
                if (!changed) continue;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(stage);
            }

            AssetDatabase.SaveAssets();
        }

        private static bool AddPotionLine(SerializedProperty array, long amount)
        {
            for (var i = 0; i < array.arraySize; i++)
                if (array.GetArrayElementAtIndex(i).FindPropertyRelative("Type").enumValueIndex == (int)CurrencyType.ExpPotion) return false;
            array.arraySize++;
            SetCost(array.GetArrayElementAtIndex(array.arraySize - 1), CurrencyType.ExpPotion, amount);
            return true;
        }

        private static void SetRewards(SerializedProperty array, long material, long gem)
        {
            array.arraySize = 2;
            SetCost(array.GetArrayElementAtIndex(0), CurrencyType.Material, material);
            SetCost(array.GetArrayElementAtIndex(1), CurrencyType.Gem, gem);
        }

        private static void SetCost(SerializedProperty line, CurrencyType type, long amount)
        {
            line.FindPropertyRelative("Type").enumValueIndex = (int)type;
            line.FindPropertyRelative("Amount").longValue = amount;
        }

        private static SkillDefinition CreateSkill(
            (string File, string Display, SkillKind Kind, SkillTarget Target, SkillEffect Effect, float Power, int Cooldown, int Energy) row,
            string path) =>
            GetOrCreateAsset<SkillDefinition>(path, asset => Apply(asset, so =>
            {
                so.FindProperty("_displayName").stringValue = row.Display;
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
            (string Id, string Name, Rarity Rarity, CharacterClass Class, int Hp, int Atk, int Def, int Spd, int Cook, int Serve, int Cashier, string Skill) row,
            Dictionary<string, SkillDefinition> skills) =>
            GetOrCreateAsset<CharacterDefinition>($"{CharactersFolder}/{row.Id}.asset", asset => Apply(asset, so =>
            {
                so.FindProperty("_id").stringValue = row.Id;
                so.FindProperty("_displayName").stringValue = row.Name;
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

        // Dựng khi chưa có, và dựng lại một lần khi còn scene cũ (Run đầu tiên sau UI hub): Restaurant.unity cũ chưa có panel,
        // xoá 3 scene trước khi dựng lại thì mất đường lui. Sau khi scene cũ biến mất thì Run giữ scene hiện có như trước.
        private static void CreateRestaurantScene()
        {
            var migrating = RemovedScenePaths.Any(path => AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null);
            if (migrating || AssetDatabase.LoadAssetAtPath<SceneAsset>(RestaurantScenePath) == null) RestaurantSceneBuilder.Create(RestaurantScenePath);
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

        // Boot luôn đầu tiên (nạp trước mọi scene), rồi Title, Restaurant (Lobby) và Battle.
        private static void PutScenesInBuildOrder()
        {
            var ordered = new[] { BootScenePath, TitleScenePath, RestaurantScenePath, BattleScenePath };
            // Scene ngoài Assets/_Project/Scenes/ (SampleScene) bị bỏ khỏi build; file scene giữ nguyên. Ba scene cũ đã xoá thì cũng bỏ.
            var rest = EditorBuildSettings.scenes.Where(s => !ordered.Contains(s.path) && !RemovedScenePaths.Contains(s.path)
                                                             && s.path.StartsWith("Assets/_Project/Scenes/"));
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

        private static void SetObjects(SerializedProperty array, Object[] values)
        {
            array.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        // Gán field private qua SerializedObject, cùng cách với TestData, để không thêm setter vào code game.
        private static void Apply(Object target, Action<SerializedObject> set)
        {
            var so = new SerializedObject(target);
            set(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
