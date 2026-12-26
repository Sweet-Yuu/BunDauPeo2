using System.Linq;
using BunDauPeo.Boot;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Items;
using BunDauPeo.Missions;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BunDauPeo.EditorTools
{
    // Số khởi điểm của quán mới (spec Quán mục 3). Chỉ tạo asset còn thiếu: số đã chỉnh trong Inspector không bị ghi đè, chạy lại bao nhiêu lần cũng được.
    // `unity run . -- -executeMethod BunDauPeo.EditorTools.CafeDataSetup.Run` (Editor đóng).
    public static class CafeDataSetup
    {
        private const string Data = "Assets/_Project/Restaurant/Data/new/Cafe";
        private const string Art = RestaurantArtImporter.CafeFolder;
        public const string ConfigPath = Data + "/CafeConfig.asset";
        public const string OrderStagePath = ChessDataSetup.StagesFolder + "/st_order_01.asset";

        private const string Fish = "item_fish", Milk = "item_milk", Tea = "item_tea", Matcha = "item_rare_01", Caviar = "item_rare_02";
        private const string Blueprint2 = "item_blueprint_2", Blueprint3 = "item_blueprint_3", Ticket = "item_sweep_ticket";
        private const string FromFishing = "Nhận từ: Câu cá ở Ao cá", FromFishingEn = "From: fishing at the Fish Pond";

        private static readonly (string Id, ItemGroup Group, ItemRarity Rarity, string Icon, int Size, string Vi, string En, string DescVi, string DescEn, string SourceVi, string SourceEn)[] ItemTable =
        {
            (Fish, ItemGroup.FarmIngredient, ItemRarity.Common, "Fish", 128, "Cá", "Fish", "Nguyên liệu nấu món ở Bếp.", "An ingredient for the Kitchen.", "Nhận từ: Ao cá", "From: Fish Pond"),
            (Milk, ItemGroup.FarmIngredient, ItemRarity.Common, "Milk", 128, "Sữa", "Milk", "Nguyên liệu nấu món ở Bếp.", "An ingredient for the Kitchen.", "Nhận từ: Trại sữa", "From: Milk Farm"),
            (Tea, ItemGroup.FarmIngredient, ItemRarity.Common, "Tea", 128, "Trà", "Tea", "Nguyên liệu nấu món ở Bếp.", "An ingredient for the Kitchen.", "Nhận từ: Vườn trà", "From: Tea Garden"),
            (Blueprint2, ItemGroup.Blueprint, ItemRarity.Common, "Blueprint2", 128, "Bản thiết kế cấp 2", "Level 2 Blueprint", "Dùng để nâng công trình lên cấp 2.", "Used to upgrade a building to level 2.", "Nhận từ: thắng màn 1-10", "From: winning stage 1-10"),
            (Blueprint3, ItemGroup.Blueprint, ItemRarity.Common, "Blueprint3", 128, "Bản thiết kế cấp 3", "Level 3 Blueprint", "Dùng để nâng công trình lên cấp 3.", "Used to upgrade a building to level 3.", "Nhận từ: thắng màn 1-10", "From: winning stage 1-10"),
            ("item_catch_silver", ItemGroup.Fish, ItemRarity.Common, "FishSilver", 256, "Cá bạc", "Silver Fish", "Cá thường, bán được Coin.", "A common fish. Sells for Coin.", FromFishing, FromFishingEn),
            ("item_catch_perch", ItemGroup.Fish, ItemRarity.Common, "FishPerch", 256, "Cá rô", "Perch", "Cá thường, bán được Coin.", "A common fish. Sells for Coin.", FromFishing, FromFishingEn),
            ("item_catch_koi", ItemGroup.Fish, ItemRarity.Rare, "FishKoi", 256, "Cá koi", "Koi", "Cá hiếm, bán được nhiều Coin.", "A rare fish. Sells for more Coin.", FromFishing, FromFishingEn),
            ("item_catch_puffer", ItemGroup.Fish, ItemRarity.Rare, "FishPuffer", 256, "Cá nóc", "Pufferfish", "Cá hiếm, bán được nhiều Coin.", "A rare fish. Sells for more Coin.", FromFishing, FromFishingEn),
            ("item_catch_gold", ItemGroup.Fish, ItemRarity.Legendary, "FishGold", 256, "Cá vàng", "Golden Fish", "Cá huyền thoại, không bán. Mèo khách quen rất thích.", "A legendary fish. Not for sale, but the regulars love it.", FromFishing, FromFishingEn),
        };

        // ItemId trống = Bếp. Coin, giây và cấp người chơi theo từng cấp công trình.
        private static readonly (string Id, string ItemId, Vector2Int Cell, string Image, string Vi, string En, BuildingLevelData[] Levels)[] BuildingTable =
        {
            ("building_kitchen", "", new Vector2Int(9, 7), "BuildingKitchen_PH_512x512", "Bếp", "Kitchen", new[]
            {
                Level(1, 0, 30, portions: 10, counter: 40), Level(12, 3000, 14_400, Blueprint2, 1, portions: 15, counter: 60), Level(17, 6000, 28_800, Blueprint3, 2, portions: 20, counter: 80),
            }),
            (CafeRules.FishPondId, Fish, new Vector2Int(15, 9), "BuildingFishPond_PH_512x384", "Ao cá", "Fish Pond", Farm(1, 0, 60, 9, 14)),
            ("building_milk_farm", Milk, new Vector2Int(13, 19), "BuildingMilkFarm_PH_512x512", "Trại sữa", "Milk Farm", Farm(1, 0, 60, 10, 15)),
            ("building_tea_garden", Tea, new Vector2Int(11, 30), "BuildingTeaGarden_PH_512x384", "Vườn trà", "Tea Garden", Farm(2, 200, 300, 11, 16)),
        };

        private static readonly (string Id, bool Trend, string A, string B, string Image, string Vi, string En, string PostVi, string PostEn)[] DishTable =
        {
            ("dish_milk_tea", false, Milk, Tea, "DishMilkTea", "Trà sữa mèo", "Kitty Milk Tea", "1,2 nghìn lượt thích hôm nay", "1.2K likes today"),
            ("dish_fish_soup", false, Fish, Milk, "DishFishSoup", "Súp kem cá", "Creamy Fish Soup", "980 lượt thích hôm nay", "980 likes today"),
            ("dish_tea_fish", false, Fish, Tea, "DishTeaFish", "Cá nướng lá trà", "Tea-leaf Grilled Fish", "1,5 nghìn lượt thích hôm nay", "1.5K likes today"),
            ("dish_matcha_latte", true, Milk, Matcha, "DishMatchaLatte", "Matcha latte triệu view", "Million-view Matcha Latte", "1,1 triệu lượt xem hôm nay", "1.1M views today"),
            ("dish_caviar_sushi", true, Fish, Caviar, "DishCaviarSushi", "Sushi trứng cá muối", "Caviar Sushi", "860 nghìn lượt xem hôm nay", "860K views today"),
            ("dish_matcha_cream", true, Tea, Matcha, "DishMatchaCream", "Trà kem matcha", "Matcha Cream Tea", "920 nghìn lượt xem hôm nay", "920K views today"),
        };

        private static readonly (string Id, long Coin, Color Tint, string Vi, string En)[] YardTable =
        {
            ("yard_flower", 200, new Color(0.96f, 0.63f, 0.77f), "Bụi hoa", "Flower Bush"),
            ("yard_bench", 300, new Color(0.7f, 0.7f, 0.72f), "Ghế đá", "Stone Bench"),
            ("yard_tree", 400, new Color(0.45f, 0.68f, 0.35f), "Cây xanh", "Tree"),
            ("yard_lamp", 600, new Color(0.95f, 0.8f, 0.4f), "Đèn đường", "Street Lamp"),
        };

        // Chữ của màn quán mới. Dòng đã có thì giữ chữ đã sửa.
        private static readonly (string Key, string Vi, string En)[] UiRows =
        {
            // Màn quán mới (Task 7).
            ("cafe.clock_h", "{0}g {1:00}p", "{0}h {1:00}m"),
            ("cafe.time_s", "{0} giây", "{0} sec"),
            ("cafe.time_m", "{0} phút", "{0} min"),
            ("cafe.time_h", "{0} giờ", "{0} h"),
            ("cafe.time_hm", "{0} giờ {1} phút", "{0} h {1} min"),
            ("cafe.coin", "{0} Coin", "{0} Coins"),
            ("cafe.left", "Còn {0}", "{0} left"),
            ("cafe.hot_title", "Hot hôm nay", "Hot today"),
            ("cafe.hot_button", "Hot", "Hot"),
            ("cafe.hot_page", "KatBook · Hot hôm nay", "KatBook · Hot today"),
            ("cafe.trend_short", "×2", "×2"),
            ("cafe.trend", "TREND ×2", "TREND ×2"),
            ("cafe.trend_next", "Đổi món sau {0}", "New dishes in {0}"),
            ("cafe.price", "{0} Coin / phần", "{0} Coins / serving"),
            ("cafe.on_counter", "Có trên quầy: {0}", "On the counter: {0}"),
            ("cafe.cook_go", "Nấu", "Cook"),
            ("cafe.no_kitchen", "Chưa có Bếp", "No kitchen yet"),
            ("cafe.kitchen_busy", "Bếp đang sửa", "Kitchen is busy"),
            ("cafe.popup_title", "{0} · Cấp {1}", "{0} · Level {1}"),
            ("cafe.building_now", "{0} · đang xây", "{0} · under construction"),
            ("cafe.upgrading_now", "{0} · đang nâng lên cấp {1}", "{0} · upgrading to level {1}"),
            ("cafe.speed_up", "Xong ngay · {0} Gem", "Finish now · {0} Gems"),
            ("cafe.speed_confirm", "Dùng {0} Gem để xong ngay?", "Spend {0} Gems to finish now?"),
            ("cafe.yes", "Đồng ý", "Yes"),
            ("cafe.no", "Không", "No"),
            ("cafe.stock_line", "Đang có {0}/{1} {2} · đầy sau {3}", "{0}/{1} {2} ready · full in {3}"),
            ("cafe.stock_full", "Kho đầy: {0}/{1} {2}", "Full: {0}/{1} {2}"),
            ("cafe.collect", "Thu {0} {1}", "Collect {0} {1}"),
            ("cafe.collect_none", "Chưa có gì để thu", "Nothing to collect yet"),
            ("cafe.kitchen_line", "Mỗi mẻ {0} phần · quầy {1}/{2} phần", "{0} servings per batch · counter {1}/{2}"),
            ("cafe.max_level", "Đã đạt cấp cao nhất", "Max level reached"),
            ("cafe.upgrade_go", "Nâng cấp", "Upgrade"),
            ("cafe.upgrade_title", "Nâng lên cấp {0}", "Upgrade to level {0}"),
            ("cafe.upgrade", "Nâng · {0} Coin", "Upgrade · {0} Coins"),
            ("cafe.rate", "Sản lượng: {0}/giờ → {1}/giờ", "Output: {0}/h → {1}/h"),
            ("cafe.capacity", "Kho công trình: {0} → {1}", "Storage: {0} → {1}"),
            ("cafe.portions", "Mỗi mẻ: {0} → {1} phần", "Batch: {0} → {1} servings"),
            ("cafe.counter_cap", "Sức chứa quầy: {0} → {1} phần", "Counter: {0} → {1} servings"),
            ("cafe.need_level", "Cấp người chơi {0}", "Player level {0}"),
            ("cafe.need_coin", "Coin", "Coins"),
            ("cafe.need_room", "Kho còn chỗ để thu đủ", "Room to collect everything"),
            ("cafe.need_idle", "Bếp không có mẻ nào", "No batch in the kitchen"),
            ("cafe.enough", "đủ", "ok"),
            ("cafe.short", "thiếu {0}", "{0} short"),
            ("cafe.cooking", "đang nấu", "cooking"),
            ("cafe.upgrade_note", "Nâng mất {0}, trong lúc đó không ra {1}. Nâng được nhiều công trình cùng lúc.",
                "Takes {0} and makes no {1} meanwhile. You can upgrade several buildings at once."),
            ("cafe.upgrade_note_kitchen", "Nâng mất {0}, trong lúc đó không nấu được. Nâng được nhiều công trình cùng lúc.",
                "Takes {0} and cannot cook meanwhile. You can upgrade several buildings at once."),
            ("cafe.slot_empty", "Chỗ {0}: trống", "Slot {0}: empty"),
            ("cafe.slot_name", "{0} ×{1}", "{0} ×{1}"),
            ("cafe.slot_wait", "Chờ quầy trống", "Waiting for room"),
            ("cafe.slot_busy", "Chỗ này đang nấu", "Slot is cooking"),
            ("cafe.counter", "Quầy: {0}/{1} phần", "Counter: {0}/{1} servings"),
            ("cafe.counter_full", "Quầy: {0}/{1} phần, đầy. Bán bớt thì mẻ chờ tự ra quầy.", "Counter: {0}/{1}, full. Sell some and waiting batches move in."),
            ("cafe.pick_title", "Chọn món cho chỗ {0}", "Pick a dish for slot {0}"),
            ("cafe.pick_busy", "Chỗ {0} đang nấu", "Slot {0} is cooking"),
            ("cafe.needs", "Cần mỗi phần: {0}", "Per serving: {0}"),
            ("cafe.needs_item", "{0} {1} (có {2})", "{0} {1} (have {2})"),
            ("cafe.cook_sum", "Nấu {0} · bán được {1} Coin", "Cooks in {0} · sells for {1} Coins"),
            ("cafe.cook", "Nấu {0} phần", "Cook {0} servings"),
            ("cafe.cook_short", "Thiếu nguyên liệu", "Not enough ingredients"),
            ("cafe.error_gem", "Không đủ Gem", "Not enough Gems"),
            ("cafe.error_full", "Kho nguyên liệu đầy", "Ingredient storage is full"),
            ("cafe.error_other", "Chưa làm được, thử lại nhé", "That did not work, try again"),
            // Chế độ Xây và tầng 2 (Task 8).
            ("cafe.error_coin", "Không đủ Coin", "Not enough Coins"),
            ("cafe.error_items", "Chưa đủ đồ", "Not enough items"),
            ("cafe.error_level", "Chưa đủ cấp người chơi", "Player level too low"),
            ("cafe.error_turns", "Hết lượt câu hôm nay", "No fishing turns left today"),
            ("cafe.build_button", "Xây", "Build"),
            ("cafe.build_done", "Xong", "Done"),
            ("cafe.tab_buildings", "Công trình", "Buildings"),
            ("cafe.tab_yard", "Trang trí sân", "Yard decor"),
            ("cafe.tab_indoor", "Nội thất", "Furniture"),
            ("cafe.buy_more", "Mua thêm", "Buy more"),
            ("cafe.build_empty", "Đã xây hết công trình", "Every building is built"),
            ("cafe.build_cost", "{0} Coin · {1}", "{0} Coins · {1}"),
            ("cafe.build_ask", "Xây {0}?\nTốn {1} Coin, mất {2}. Xây rồi không thu lại được, vẫn đổi chỗ được.", "Build {0}?\nCosts {1} Coins, takes {2}. You cannot take it back, but you can move it."),
            ("cafe.build_yes", "Xây", "Build"),
            ("cafe.rotate", "Xoay", "Rotate"),
            ("cafe.store", "Thu về", "Store"),
            ("cafe.floor_2", "2F", "2F"),
            ("cafe.floor_1", "1F", "1F"),
            ("cafe.floor_yard", "Sân", "Yard"),
            ("cafe.floor_ask", "Mở tầng 2?", "Open floor 2?"),
            ("cafe.floor_body", "Phòng trống 16×16 để bạn tự trang trí.", "An empty 16×16 room for you to decorate."),
            ("cafe.floor_later", "Để sau", "Later"),
            ("cafe.sold_out", "HẾT MÓN", "SOLD OUT"),
            // Câu cá, bán cá (Task 10).
            ("cafe.pond_note", "Cá tự ra để nấu món. Câu cá là việc riêng, không trừ số này.", "The pond makes fish for cooking. Fishing is separate and does not use them up."),
            ("cafe.fish_go", "Câu {0}/{1}", "Fish {0}/{1}"),
            ("cafe.fish_sell", "Bán cá", "Sell fish"),
            ("cafe.fish_sell_go", "Bán", "Sell"),
            ("cafe.fish_turns", "Còn {0}/{1} lượt", "{0}/{1} turns left"),
            ("cafe.fish_give_up", "Bỏ lượt", "Give up"),
            ("cafe.fish_hold", "GIỮ để kéo lên · THẢ để rơi xuống", "HOLD to rise · RELEASE to fall"),
            ("cafe.fish_caught", "Câu được!", "Got one!"),
            ("cafe.fish_lost", "Sổng mất rồi!", "It got away!"),
            ("cafe.fish_lost_line", "Lần sau giữ cá trong vùng xanh nhé", "Keep the fish in the green zone next time"),
            ("cafe.fish_back", "Về ao", "Back"),
            ("cafe.fish_again", "Câu tiếp ({0})", "Again ({0})"),
            ("cafe.fish_next", "Cá được giá đổi sau {0}", "Bonus fish changes in {0}"),
            ("cafe.fish_have", "Có {0}", "Have {0}"),
            ("cafe.fish_hint", "Hình như có vị khách đang tìm con này…", "It seems a guest is looking for this one…"),
            ("cafe.fish_hot_price", "{0} → {1} Coin · được giá ×{2}", "{0} → {1} Coins · bonus ×{2}"),
            ("inventory.rarity_0", "THƯỜNG", "COMMON"),
            ("inventory.rarity_1", "HIẾM", "RARE"),
            ("inventory.rarity_2", "HUYỀN THOẠI", "LEGENDARY"),
            // Mèo khách và màn truyện (Task 11).
            ("cafe.quest_title", "Nhiệm vụ {0}/{1}: {2}", "Quest {0}/{1}: {2}"),
            ("cafe.quest_hidden", "Nhiệm vụ ẩn", "Hidden quest"),
            ("cafe.quest_done", "Đã xong mọi nhiệm vụ", "Every quest is done"),
            ("cafe.quest_line", "“{0}”", "“{0}”"),
            ("cafe.quest_reward", "Quà", "Rewards"),
            ("cafe.quest_gem", "{0} Gem", "{0} Gems"),
            ("cafe.quest_story", "Truyện {0}", "Story {0}"),
            ("cafe.quest_hidden_story", "Chương truyện ẩn", "Hidden chapter"),
            ("cafe.quest_enemies", "Địch: {0}", "Enemies: {0}"),
            ("cafe.quest_replay", "Xem lại truyện", "Replay story"),
            ("cafe.quest_give", "Giao", "Deliver"),
            ("cafe.quest_give_fish", "Giao cá", "Give the fish"),
            ("cafe.quest_claim", "Nhận quà", "Claim"),
            ("cafe.quest_formation", "Xếp đội hình", "Set formation"),
            ("cafe.guest_waiting", "{0} đang đợi ở quán", "{0} is waiting at the restaurant"),
            ("cafe.story_auto", "Tự chạy", "Auto"),
            ("cafe.story_back", "Xem lại câu", "Previous"),
            // Thư món thừa (Task 12).
            ("cafe.leftover_line", "{0} ×{1} · {2} × {1} × {3}% = {4}", "{0} ×{1} · {2} × {1} × {3}% = {4}"),
            ("mail.leftover_title", "Món thừa hôm qua", "Yesterday's leftovers"),
            ("mail.leftover_body", "Mèo đầu bếp đã bán rẻ số món còn lại.", "The chef cat sold the remaining dishes at a discount."),
            ("mail.source_leftover", "Món thừa của quán", "Restaurant leftovers"),
            ("mail.source_guest", "Quà của mèo khách", "Gift from a guest cat"),
        };

        public static void Run()
        {
            Ensure();
            ProjectSetup.WireBootScene();
        }

        public static void Ensure()
        {
            var first = AssetDatabase.LoadAssetAtPath<CafeConfig>(ConfigPath) == null;
            EnsurePictures();
            EnsureItems();
            if (first) MigrateOldAssets();
            EnsureYardDecor();
            EnsureDecorPictures();
            EnsureOrderStage();
            OpenCafeMissions();
            foreach (var (key, vi, en) in UiRows) ProjectSetup.AddTextRow("UI", key, vi, en);

            var buildings = BuildingTable.Select(row =>
            {
                ProjectSetup.AddTextRow("Names", $"{row.Id}.name", row.Vi, row.En);
                return (Object)ProjectSetup.GetOrCreateAsset<BuildingDefinition>($"{Data}/{row.Id}.asset", asset => ProjectSetup.Apply(asset, so =>
                {
                    so.FindProperty("_id").stringValue = row.Id;
                    so.FindProperty("_kind").enumValueIndex = (int)(row.ItemId == "" ? BuildingKind.Kitchen : BuildingKind.Farm);
                    so.FindProperty("_itemId").stringValue = row.ItemId;
                    Fill(so.FindProperty("_levels"), row.Levels);
                    ProjectSetup.SetObjects(so.FindProperty("_images"), new Object[] { Picture(row.Image) });
                    so.FindProperty("_scaffold").objectReferenceValue = Picture("Scaffold_PH_512x512");
                    so.FindProperty("_defaultCell").vector2IntValue = row.Cell;
                }));
            }).ToArray();

            var dishes = DishTable.Select(row =>
            {
                ProjectSetup.AddTextRow("Names", $"{row.Id}.name", row.Vi, row.En);
                ProjectSetup.AddTextRow("Names", $"{row.Id}.post", row.PostVi, row.PostEn);
                return (Object)ProjectSetup.GetOrCreateAsset<MenuDishDefinition>($"{Data}/{row.Id}.asset", asset => ProjectSetup.Apply(asset, so =>
                {
                    so.FindProperty("_id").stringValue = row.Id;
                    so.FindProperty("_trend").boolValue = row.Trend;
                    so.FindProperty("_price").longValue = row.Trend ? 60 : 30;
                    Fill(so.FindProperty("_ingredients"), new[] { new ItemCount(row.A, 1), new ItemCount(row.B, 1) });
                    so.FindProperty("_image").objectReferenceValue = Picture(row.Image + "_PH_400x260");
                }));
            }).ToArray();

            var guest = EnsureGuest("guest_01");
            var fishing = ProjectSetup.GetOrCreateAsset<FishingConfig>($"{Data}/FishingConfig.asset", asset => ProjectSetup.Apply(asset, so =>
                Fill(so.FindProperty("_fish"), ItemTable.Where(i => i.Group == ItemGroup.Fish)
                    .Select(i => new FishData { ItemId = i.Id, SellCoin = i.Rarity switch { ItemRarity.Common => 20, ItemRarity.Rare => 60, _ => 0 } }).ToArray())));
            // Số cũ đầy thanh trong 8 giây; spec 3.3 muốn khoảng 15 giây. Giữ tỉ lệ đầy và cạn.
            Set(fishing, so =>
            {
                var (fill, drain) = (so.FindProperty("_fillPerSecond"), so.FindProperty("_drainPerSecond"));
                if (!Mathf.Approximately(fill.floatValue, 0.06f) || !Mathf.Approximately(drain.floatValue, 0.09f)) return;
                fill.floatValue = 0.034f;
                drain.floatValue = 0.051f;
            });
            var skin = ProjectSetup.GetOrCreateAsset<CafeSkin>($"{Data}/CafeSkin_PH.asset", asset => ProjectSetup.Apply(asset, so =>
            {
                so.FindProperty("_floor").objectReferenceValue = Picture("FloorSkin_PH_1536x768");
                so.FindProperty("_wallLeft").objectReferenceValue = Picture("WallLeftSkin_PH_768x576");
                so.FindProperty("_wallRight").objectReferenceValue = Picture("WallRightSkin_PH_768x576");
                so.FindProperty("_window").objectReferenceValue = Picture("WindowSkin_PH_96x112");
            }));

            // Tạo cuối cùng: có file này nghĩa là các bước chạy một lần ở trên đã xong.
            ProjectSetup.GetOrCreateAsset<CafeConfig>(ConfigPath, asset => ProjectSetup.Apply(asset, so =>
            {
                ProjectSetup.SetObjects(so.FindProperty("_buildings"), buildings);
                ProjectSetup.SetObjects(so.FindProperty("_dishes"), dishes);
                ProjectSetup.SetObjects(so.FindProperty("_guests"), new Object[] { guest });
                so.FindProperty("_fishing").objectReferenceValue = fishing;
                so.FindProperty("_skin").objectReferenceValue = skin;
            }));
            AssetDatabase.SaveAssets();
        }

        // Ảnh vào project cùng lượt với bản sửa RestaurantArtImporter thì bị nhập bằng bản cũ: nhập lại ảnh sai cỡ.
        private static void EnsurePictures()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!Mathf.Approximately(((TextureImporter)AssetImporter.GetAtPath(path)).spritePixelsPerUnit, RestaurantArtImporter.CafePixelsPerUnit))
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
        }

        private static void EnsureItems()
        {
            var items = ItemTable.Select(row =>
            {
                ProjectSetup.AddTextRow("UI", $"item.{row.Id}.name", row.Vi, row.En);
                ProjectSetup.AddTextRow("UI", $"item.{row.Id}.desc", row.DescVi, row.DescEn);
                ProjectSetup.AddTextRow("UI", $"item.{row.Id}.source", row.SourceVi, row.SourceEn);
                return (Object)ProjectSetup.CreateItem($"{ProjectSetup.ItemsFolder}/{row.Id}.asset", row.Id, row.Group, "", ProjectSetup.LoadItemIcon(row.Icon, row.Size), row.Rarity);
            }).ToList();
            ProjectSetup.AddMissingObjects(ProjectSetup.GetOrCreateAsset<ItemCatalog>(ProjectSetup.ItemCatalogPath, null), "_items", items);
        }

        // Chạy đúng một lần, khi chưa có CafeConfig: sau đó mọi số ở đây là của user.
        private static void MigrateOldAssets()
        {
            ProjectSetup.MigrateInt(AssetDatabase.LoadAssetAtPath<ItemCatalog>(ProjectSetup.ItemCatalogPath), "_ingredientCap", 50, 300);
            foreach (var (id, icon, oldVi, oldEn, vi, en) in new[]
                     {
                         (Matcha, "RareMatcha", "Nấm rừng quý", "Wild Mushroom", "Matcha hảo hạng", "Premium Matcha"),
                         (Caviar, "RareCaviar", "Mật ong núi", "Mountain Honey", "Trứng cá muối", "Caviar"),
                     })
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>($"{ProjectSetup.ItemsFolder}/{id}.asset");
                Set(item, so =>
                {
                    so.FindProperty("_rarity").enumValueIndex = (int)ItemRarity.Rare;
                    so.FindProperty("_icon").objectReferenceValue = ProjectSetup.LoadItemIcon(icon);
                });
                ChessDataSetup.Rename("UI", $"item.{id}.name", oldVi, oldEn, vi, en);
            }

            Set(AssetDatabase.LoadAssetAtPath<NewGameConfig>(ProjectSetup.NewGameConfigPath), so =>
            {
                var starting = so.FindProperty("_startingItems");
                if (starting.arraySize == 0) Fill(starting, new[] { new ItemCount(Fish, 10), new ItemCount(Milk, 10), new ItemCount(Tea, 10) });
            });
            Set(AssetDatabase.LoadAssetAtPath<StageDefinition>($"{ChessDataSetup.StagesFolder}/st_1_10.asset"), so =>
            {
                ProjectSetup.AddItemLine(so.FindProperty("_repeatItems"), Blueprint2);
                ProjectSetup.AddItemLine(so.FindProperty("_repeatItems"), Blueprint3);
            });

            // Danh mục Item thử hết việc khi quán có Item thật (spec Quán 6).
            AssetDatabase.DeleteAsset("Assets/_Project/Items/Data/new/ItemCatalog_Dev_PH.asset");
            AssetDatabase.DeleteAsset("Assets/_Project/Items/Data/new/Dev");
            var ui = LocalizationEditorSettings.GetStringTableCollection("UI");
            foreach (var entry in ui.SharedData.Entries.Where(e => e.Key.StartsWith("item.item_dev_")).ToList()) ui.RemoveEntry(entry.Key);
            EditorUtility.SetDirty(ui.SharedData);
            foreach (var table in ui.StringTables) EditorUtility.SetDirty(table);
        }

        private static void EnsureYardDecor()
        {
            var items = YardTable.Select(row =>
            {
                ProjectSetup.AddTextRow("Names", $"{row.Id}.name", row.Vi, row.En);
                return (Object)ProjectSetup.GetOrCreateAsset<FurnitureDefinition>($"{Data}/{row.Id}.asset", asset => ProjectSetup.Apply(asset, so =>
                {
                    so.FindProperty("_id").stringValue = row.Id;
                    so.FindProperty("_kind").enumValueIndex = (int)FurnitureKind.Decor;
                    so.FindProperty("_place").enumValueIndex = (int)FurniturePlace.Yard;
                    so.FindProperty("_coinCost").longValue = row.Coin;
                    so.FindProperty("_maxOwned").intValue = 100;
                    so.FindProperty("_tint").colorValue = row.Tint;
                }));
            }).ToList();
            ProjectSetup.AddMissingObjects(AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(ProjectSetup.FurnitureCatalogPath), "_items", items);
        }

        // Tranh nhìn chéo cho quán mới; món user đã gán tranh thì giữ.
        private static void EnsureDecorPictures()
        {
            foreach (var item in AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(ProjectSetup.FurnitureCatalogPath).Items.Where(i => i.Picture == null))
                if (ArtLookup.Load(Art, "Decor_" + item.Id) is { } picture)
                    Set(item, so => so.FindProperty("_picture").objectReferenceValue = picture);
        }

        // Hai nhiệm vụ tân thủ khoá từ đợt dọn Kattery, giờ đếm theo quán mới (kế hoạch Quán Task 12). Chỉ đổi khi còn là nhiệm vụ cũ.
        private static void OpenCafeMissions()
        {
            foreach (var (id, counter, oldVi, oldEn, vi, en) in new[]
                     {
                         ("new_afk", MissionCounter.CookEver, "Thu tiền AFK lần đầu", "Collect idle coins for the first time", "Nấu mẻ món đầu tiên", "Cook your first batch"),
                         ("new_upgrade", MissionCounter.BuildingUpgradeEver, "Mua nâng cấp quán đầu tiên", "Buy your first restaurant upgrade", "Nâng cấp một công trình", "Upgrade a building"),
                     })
            {
                Set(AssetDatabase.LoadAssetAtPath<MissionDefinition>($"{ProjectSetup.MissionsFolder}/{id}.asset"), so =>
                {
                    if (so.FindProperty("_counter").intValue != (int)MissionCounter.ClientFlag) return;
                    so.FindProperty("_counter").intValue = (int)counter;
                    so.FindProperty("_locked").boolValue = false;
                });
                ChessDataSetup.Rename("UI", $"missions.{id}", oldVi, oldEn, vi, en);
            }
        }

        // Ải đơn làm sẵn cho nhiệm vụ chiến đấu của mèo khách (spec 3.5): chưa mèo khách nào dùng nên luôn khoá. Địch và thưởng chép từ màn 1-5, SỐ TẠM.
        private static void EnsureOrderStage()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<StageCatalog>(ProjectSetup.StageCatalogPath);
            var model = AssetDatabase.LoadAssetAtPath<StageDefinition>($"{ChessDataSetup.StagesFolder}/st_1_5.asset");
            ProjectSetup.AddTextRow("Names", "st_order_01.name", "Ải của mèo khách 1", "Guest Battle 1");
            var stage = ProjectSetup.GetOrCreateAsset<StageDefinition>(OrderStagePath, asset =>
            {
                EditorUtility.CopySerialized(model, asset);
                ProjectSetup.Apply(asset, so =>
                {
                    so.FindProperty("_id").stringValue = "st_order_01";
                    so.FindProperty("_offChapter").boolValue = true;
                    so.FindProperty("_story").objectReferenceValue = null;
                });
            });
            ProjectSetup.AddMissingObjects(catalog, "_items", new System.Collections.Generic.List<Object> { stage });
        }

        private static GuestDefinition EnsureGuest(string id)
        {
            ProjectSetup.AddTextRow("Names", $"{id}.name", "Mèo khách 1", "Guest 1");
            StoryScript Story(string suffix, string titleVi, string titleEn)
            {
                var file = $"Story_{id}_{suffix}";
                ProjectSetup.AddTextRow("Story", $"{file}.title", titleVi, titleEn);
                ProjectSetup.AddTextRow("Story", $"{file}.0.speaker", "Mèo khách 1", "Guest 1");
                ProjectSetup.AddTextRow("Story", $"{file}.0.text", "(Chữ giữ chỗ: user viết mẩu truyện này.)", "(Placeholder: story text to be written.)");
                return ProjectSetup.NewStory($"{Data}/Stories/{file}.asset");
            }

            var stories = new Object[GuestDefinition.QuestCount];
            for (var i = 1; i <= stories.Length; i++)
            {
                ProjectSetup.AddTextRow("Names", $"{id}.quest_{i}", $"Nhiệm vụ {i}", $"Quest {i}");
                ProjectSetup.AddTextRow("Names", $"{id}.line_{i}", "Cho mình xin ít Sữa nhé!", "Could you spare some Milk?");
                stories[i - 1] = Story(i.ToString(), $"Mẩu truyện {i}", $"Story {i}");
            }

            ProjectSetup.AddTextRow("Names", $"{id}.quest_hidden", "Nhiệm vụ ẩn", "Hidden quest");
            ProjectSetup.AddTextRow("Names", $"{id}.line_hidden", "Ôi, Cá vàng kìa! Cho mình được không?", "Oh, a Golden Fish! May I have it?");
            var hidden = Story("hidden", "Mẩu truyện ẩn", "Hidden story");
            QuestData Deliver(string item, long count) => new()
            {
                Kind = (int)QuestKind.Deliver, Needs = { new ItemCount(item, count) }, RewardGem = 100, RewardItems = { new ItemCount(Ticket, 3) },
            };
            return ProjectSetup.GetOrCreateAsset<GuestDefinition>($"{Data}/{id}.asset", asset => ProjectSetup.Apply(asset, so =>
            {
                so.FindProperty("_id").stringValue = id;
                so.FindProperty("_playerLevel").intValue = 5;
                Fill(so.FindProperty("_quests"), Enumerable.Range(0, GuestDefinition.QuestCount).Select(_ => Deliver(Milk, 10)).ToArray());
                so.FindProperty("_hidden").boxedValue = Deliver("item_catch_gold", 1);
                so.FindProperty("_portrait").objectReferenceValue = Picture("GuestPortrait_PH_480x680");
                ProjectSetup.SetObjects(so.FindProperty("_stories"), stories);
                so.FindProperty("_hiddenStory").objectReferenceValue = hidden;
            }));
        }

        private static Sprite Picture(string file) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{file}.png") is { } sprite ? sprite
                : throw new System.IO.FileNotFoundException($"CafeDataSetup: missing {Art}/{file}.png (python tools/gen_cafe_art.py)");

        private static void Fill<T>(SerializedProperty array, T[] values)
        {
            array.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).boxedValue = values[i];
        }

        private static void Set(Object asset, System.Action<SerializedObject> change)
        {
            if (asset == null) return;
            ProjectSetup.Apply(asset, change);
            EditorUtility.SetDirty(asset);
        }

        private static BuildingLevelData Level(int playerLevel, long coin, int seconds, string blueprint = "", int count = 0, int perUnit = 0, int capacity = 0, int portions = 0, int counter = 0) =>
            new()
            {
                PlayerLevel = playerLevel, Coin = coin, Seconds = seconds, BlueprintId = blueprint, BlueprintCount = count,
                SecondsPerUnit = perUnit, Capacity = capacity, Portions = portions, CounterCap = counter,
            };

        private static BuildingLevelData[] Farm(int playerLevel, long coin, int seconds, int level2, int level3) => new[]
        {
            Level(playerLevel, coin, seconds, perUnit: 720, capacity: 20),
            Level(level2, 2000, 14_400, Blueprint2, 1, perUnit: 480, capacity: 30),
            Level(level3, 4000, 28_800, Blueprint3, 2, perUnit: 360, capacity: 40),
        };
    }
}
