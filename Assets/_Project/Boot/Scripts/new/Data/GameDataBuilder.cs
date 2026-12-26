using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Gacha;
using BunDauPeo.Items;
using BunDauPeo.Missions;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Boot
{
    // Dựng GameData (dữ liệu cân bằng server dùng) từ các SO của game; xuất ra GameData.json bằng ServerDataExport.
    public static class GameDataBuilder
    {
        // items/leveling/restaurant null (test cũ) thì phần tương ứng của GameData để mặc định.
        public static GameData Build(CharacterCatalog characters, GachaBannerCatalog banners, StarConfig stars,
            CombatConfig combat, NewGameConfig newGame, MissionCatalog missions = null,
            ItemCatalog items = null, LevelConfig leveling = null, RestaurantConfig restaurant = null, ChessConfig chess = null, CafeConfig cafe = null,
            FeatureUnlockConfig features = null)
        {
            var data = new GameData { MaxStars = StarConfig.MaxStars, MaxTeamSize = Roster.MaxBattleTeamSize };

            foreach (var c in characters.Items)
            {
                var character = new CharacterData
                {
                    Id = c.Id, Rarity = (int)c.Rarity, BaseStars = c.Stars, StoryOnly = c.StoryOnly,
                    ChessClass = (int)c.ChessClass, Hp = c.ChessHp, Attack = c.ChessAttack, CritPercent = c.ChessCrit, Ultimate = Skill(c.ChessUltimate),
                };
                foreach (var skill in c.ChessSkills) character.Skills.Add(Skill(skill));
                var promotion = c.ChessPromotion;
                if (promotion.Class != ChessClass.None)
                    character.Promotion = new ChessPromotionData
                    {
                        Class = (int)promotion.Class, HpPercent = promotion.HpPercent, AttackPercent = promotion.AttackPercent,
                        HealPercent = promotion.HealPercent, Ultimate = Skill(promotion.Ultimate),
                    };
                data.Characters.Add(character);
            }

            if (chess != null) data.Chess = chess.ToData(leveling != null ? leveling.StatPercentPerLevel : 0, stars.StatPercentPerStar);

            foreach (var b in banners.Items)
            {
                var banner = new BannerData
                {
                    Id = b.Id,
                    SingleCostGem = Sum(b.SingleCost, CurrencyType.Gem),
                    TenCostGem = Sum(b.TenCost, CurrencyType.Gem),
                    WeightR = b.RarityWeights.R,
                    WeightSR = b.RarityWeights.SR,
                    WeightSSR = b.RarityWeights.SSR,
                    SsrPityThreshold = b.SsrPityThreshold,
                    GuaranteeSrInTen = b.GuaranteeSrInTen,
                    DupFragmentsR = b.DuplicateFragments.R,
                    DupFragmentsSR = b.DuplicateFragments.SR,
                    DupFragmentsSSR = b.DuplicateFragments.SSR,
                    FreePullDaily = b.FreePullDaily,
                };
                foreach (var c in b.Characters) banner.CharacterIds.Add(c.Id);
                data.Banners.Add(banner);
            }

            // Phần tử i là giá để lên (i + 2) sao.
            for (var target = 2; target <= StarConfig.MaxStars; target++) data.StarCosts.Add(stars.CostToReach(target));

            data.Stamina = new StaminaData { Max = combat.MaxStamina, RegenSeconds = combat.StaminaRegenSeconds, RewardCap = combat.RewardStaminaCap };

            foreach (var s in combat.Stages.Items)
            {
                var stage = new StageData
                {
                    Id = s.Id,
                    Kind = (int)s.Kind,
                    OffChapter = s.OffChapter,
                    UnlockStageId = s.UnlockStage != null ? s.UnlockStage.Id : "",
                    StaminaCost = s.StaminaCost,
                    FirstClear = Reward(s.FirstClearReward, s.FirstClearItems),
                    Repeat = Reward(s.RepeatReward, s.RepeatItems),
                    RecommendedLevel = s.RecommendedLevel,
                    AiLevel = (int)s.AiLevel,
                };
                foreach (var r in s.RandomItems) stage.Repeat.Random.Add(new RandomReward { Id = r.Id, ChancePercent = r.ChancePercent, Min = r.Min, Max = r.Max });
                foreach (var e in s.Enemies)
                    stage.Enemies.Add(new ChessEnemyData { CharacterId = e.Character != null ? e.Character.Id : "", Level = e.Level, Column = e.Column, Row = e.Row, Hp = e.Hp, Attack = e.Attack, CritPercent = e.CritPercent });
                data.Stages.Add(stage);
            }

            if (missions != null)
            {
                foreach (var m in missions.Items)
                {
                    data.Missions.Add(new MissionData
                    {
                        Id = m.Id,
                        Tab = (int)m.Tab,
                        Counter = (int)m.Counter,
                        Target = m.Target,
                        Locked = m.Locked,
                        RewardGem = m.RewardGem,
                        RewardStamina = m.RewardStamina,
                        WindowStartHour = m.WindowStartHour,
                        WindowEndHour = m.WindowEndHour,
                        RewardCoin = m.RewardCoin,
                        RewardItems = new List<ItemCount>(m.RewardItems),
                    });
                }
            }

            data.NewGame.StartingGem = Sum(newGame.StartingCurrency, CurrencyType.Gem);
            data.NewGame.StartingCoin = Sum(newGame.StartingCurrency, CurrencyType.Coin);
            foreach (var c in newGame.StarterCharacters) data.NewGame.StarterCharacterIds.Add(c.Id);
            if (newGame.StartingItems != null) data.NewGame.StartingItems.AddRange(newGame.StartingItems);
            data.NewGame.FirstPullCharacterId = newGame.FirstPullCharacter != null ? newGame.FirstPullCharacter.Id : "";
            data.NewGame.FirstPullBannerId = newGame.FirstPullBanner != null ? newGame.FirstPullBanner.Id : "";

            if (items != null)
            {
                data.IngredientCap = items.IngredientCap;
                data.Items.AddRange(ItemsOf(items));
            }

            if (leveling != null) data.Leveling = leveling.ToData();

            if (restaurant != null)
            {
                data.RestaurantCoinPerMinuteCap = restaurant.CoinPerMinuteCap;
                // Chỉ món bán được (giá >= 1): món chức năng, quà cốt truyện giá 0 không mua qua BuyFurniture.
                if (restaurant.Furniture != null)
                    foreach (var f in restaurant.Furniture.Items)
                        if (f != null && f.CoinCost > 0) data.FurniturePrices.Add(new FurniturePriceData { Id = f.Id, CoinCost = f.CoinCost });
            }

            if (cafe != null) data.Cafe = cafe.ToData();
            if (features != null) data.Features = features.ToData();

            return data;
        }

        public static readonly Regex ItemIdPattern = new("^item_[a-z0-9_]+$");

        // Giá gacha chỉ tính Gem. hasText(key) = khoá có chữ ở cả vi lẫn en (null: không kiểm chữ, như test dựng SO tạm).
        // items null: bỏ các luật của danh mục (test cũ); Item thưởng vẫn phải có trong danh mục.
        public static List<string> Validate(CharacterCatalog characters, GachaBannerCatalog banners, StarConfig stars,
            CombatConfig combat, NewGameConfig newGame, MissionCatalog missions = null,
            ItemCatalog items = null, LevelConfig leveling = null, RestaurantConfig restaurant = null, Func<string, bool> hasText = null, ChessConfig chess = null,
            CafeConfig cafe = null, FeatureUnlockConfig features = null)
        {
            var errors = new List<string>();
            if (chess != null) ValidateChess(errors, characters, combat, chess);
            var known = new Dictionary<string, ItemDefinition>();
            if (items != null) ValidateItems(errors, items, characters, banners, hasText, known);
            if (leveling != null) ValidateLeveling(errors, leveling, items != null ? known : null);
            if (features != null) ValidateFeatures(errors, features, combat);
            if (restaurant != null && restaurant.CoinPerMinuteCap < 1)
                errors.Add($"Restaurant: CoinPerMinuteCap {restaurant.CoinPerMinuteCap} must be >= 1");

            foreach (var b in banners.Items)
            {
                CheckCost(errors, $"Banner {b.Id}: SingleCost", b.SingleCost);
                CheckCost(errors, $"Banner {b.Id}: TenCost", b.TenCost);
                foreach (var c in b.Characters)
                    if (c != null && c.StoryOnly) errors.Add($"Banner {b.Id}: {c.Id} is a story-only character");
            }

            foreach (var s in combat.Stages.Items)
            {
                CheckReward(errors, $"Stage {s.Id}: FirstClearReward", s.FirstClearReward);
                CheckReward(errors, $"Stage {s.Id}: RepeatReward", s.RepeatReward);
                CheckItems(errors, $"Stage {s.Id}: FirstClearItems", s.FirstClearItems, known, true);
                CheckItems(errors, $"Stage {s.Id}: RepeatItems", s.RepeatItems, known, true);
                foreach (var r in s.RandomItems)
                {
                    CheckItems(errors, $"Stage {s.Id}: RandomItems", new[] { new ItemCount(r.Id, r.Min) }, known, true);
                    if (r.ChancePercent < 1 || r.ChancePercent > 100 || r.Max < r.Min) errors.Add($"Stage {s.Id}: RandomItems '{r.Id}' needs ChancePercent 1 to 100 and Max >= Min");
                }

                if (s.UnlockStage != null && !combat.Stages.TryGet(s.UnlockStage.Id, out _)) errors.Add($"Stage {s.Id}: UnlockStage {s.UnlockStage.Id} is not in the StageCatalog");
            }

            if (combat.RewardStaminaCap < combat.MaxStamina)
                errors.Add($"Combat: RewardStaminaCap {combat.RewardStaminaCap} must be >= MaxStamina {combat.MaxStamina}");

            if (missions != null)
            {
                var seen = new HashSet<string>();
                foreach (var m in missions.Items)
                {
                    if (m == null) { errors.Add("Missions: a catalog entry is missing"); continue; }
                    foreach (var e in m.Validate()) errors.Add($"Mission {m.Id}: {e}");
                    if (!seen.Add(m.Id)) errors.Add($"Mission {m.Id}: duplicate id");
                    CheckItems(errors, $"Mission {m.Id}: RewardItems", m.RewardItems, known, true);
                    if (m.RewardStamina > 0 && combat.RewardStaminaCap <= 0)
                        errors.Add($"Mission {m.Id}: gives stamina but RewardStaminaCap is {combat.RewardStaminaCap}");
                }
            }

            if (newGame.StartingCurrency == null) errors.Add("NewGame: StartingCurrency is unreadable");
            else
                foreach (var line in newGame.StartingCurrency)
                    if (!System.Enum.IsDefined(typeof(CurrencyType), line.Type))
                        errors.Add($"NewGame: StartingCurrency has unknown type {(int)line.Type}");
            CheckItems(errors, "NewGame: StartingItems", newGame.StartingItems, known, false);
            // Để trống cả hai = không có lượt gacha hướng dẫn (server trả Invalid).
            if (newGame.FirstPullCharacter != null || newGame.FirstPullBanner != null)
            {
                if (newGame.FirstPullCharacter == null || !characters.TryGet(newGame.FirstPullCharacter.Id, out _)) errors.Add("NewGame: FirstPullCharacter is not in the CharacterCatalog");
                if (newGame.FirstPullBanner == null || !banners.TryGet(newGame.FirstPullBanner.Id, out _)) errors.Add("NewGame: FirstPullBanner is not in the BannerCatalog");
            }

            if (cafe != null) ValidateCafe(errors, cafe, combat, known);

            return errors;
        }

        // known null (test dựng SO tạm không có danh mục Item): không kiểm Id của lọ và nguyên liệu thăng cấp.
        private static void ValidateLeveling(List<string> errors, LevelConfig leveling, Dictionary<string, ItemDefinition> known)
        {
            foreach (var e in leveling.Validate()) errors.Add($"LevelConfig: {e}");
            if (known == null) return;
            foreach (var r in leveling.LevelRewards) CheckGroup(errors, "LevelConfig: LevelRewards", r.ItemId, ItemGroup.ExpPotion, known);
            foreach (var a in leveling.Ascensions) CheckGroup(errors, "LevelConfig: Ascensions", a.ItemId, ItemGroup.AscensionMaterial, known);
        }

        private static void CheckGroup(List<string> errors, string label, string id, ItemGroup group, Dictionary<string, ItemDefinition> known)
        {
            if (!known.TryGetValue(id ?? "", out var item) || item.Group != group) errors.Add($"{label}: item '{id}' is not a {group} in the ItemCatalog");
        }

        private static void ValidateFeatures(List<string> errors, FeatureUnlockConfig features, CombatConfig combat)
        {
            var seen = new HashSet<string>();
            foreach (var f in features.Features)
            {
                if (string.IsNullOrWhiteSpace(f.Id)) errors.Add("Features: Id must not be blank");
                else if (!seen.Add(f.Id)) errors.Add($"Feature {f.Id}: duplicate id");
                if (f.PlayerLevel < 0) errors.Add($"Feature {f.Id}: PlayerLevel must be >= 0");
                if (f.Stage != null && !combat.Stages.TryGet(f.Stage.Id, out _)) errors.Add($"Feature {f.Id}: stage {f.Stage.Id} is not in the StageCatalog");
            }
        }

        // Trận cờ (spec Trận cờ 5.2): mọi nhân vật đủ số liệu, quân địch là nhân vật trong danh mục.
        private static void ValidateChess(List<string> errors, CharacterCatalog characters, CombatConfig combat, ChessConfig chess)
        {
            foreach (var e in chess.Validate()) errors.Add($"ChessConfig: {e}");
            foreach (var c in characters.Items)
                if (c != null) foreach (var e in c.ValidateChess()) errors.Add($"Character {c.Id}: {e}");
            foreach (var s in combat.Stages.Items)
            {
                foreach (var e in s.Validate()) errors.Add($"Stage {s.Id}: {e}");
                foreach (var e in s.Enemies)
                    if (e.Character != null && !characters.TryGet(e.Character.Id, out _)) errors.Add($"Stage {s.Id}: enemy {e.Character.Id} is not in the CharacterCatalog");
            }
        }

        // Quán mới (spec Quán 5.4).
        private static void ValidateCafe(List<string> errors, CafeConfig cafe, CombatConfig combat, Dictionary<string, ItemDefinition> known)
        {
            CheckIds(errors, "Building", cafe.Buildings);
            CheckIds(errors, "Dish", cafe.Dishes);
            CheckIds(errors, "Guest", cafe.Guests);
            var d = cafe.ToData();

            var kitchens = 0;
            foreach (var b in d.Buildings)
            {
                var kitchen = b.Kind == (int)BuildingKind.Kitchen;
                if (kitchen) kitchens++;
                else if (!known.TryGetValue(b.ItemId, out var item) || item.Group != ItemGroup.FarmIngredient)
                    errors.Add($"Building {b.Id}: item '{b.ItemId}' is not a FarmIngredient in the ItemCatalog");
                if (b.Levels.Count < BuildingDefinition.LevelCount) errors.Add($"Building {b.Id}: needs {BuildingDefinition.LevelCount} levels, found {b.Levels.Count}");
                for (var i = 0; i < b.Levels.Count; i++)
                {
                    var level = b.Levels[i];
                    var label = $"Building {b.Id}: level {i + 1}";
                    if (kitchen ? level.Portions < 1 || level.CounterCap < 1 : level.SecondsPerUnit < 1 || level.Capacity < 1)
                        errors.Add($"{label} has no output");
                    if (level.PlayerLevel < 1 || level.Coin < 0 || level.Seconds < 0) errors.Add($"{label} has a bad player level, Coin or time");
                    if (level.BlueprintCount > 0 && (!known.TryGetValue(level.BlueprintId, out var blueprint) || blueprint.Group != ItemGroup.Blueprint))
                        errors.Add($"{label}: '{level.BlueprintId}' is not a Blueprint in the ItemCatalog");
                }
            }

            if (kitchens != 1) errors.Add($"Cafe: needs exactly one Kitchen, found {kitchens}");

            foreach (var dish in d.Dishes)
            {
                if (dish.Ingredients.Count == 0) errors.Add($"Dish {dish.Id}: has no ingredients");
                CheckItems(errors, $"Dish {dish.Id}: Ingredients", dish.Ingredients, known, true);
                if (dish.Price < 1) errors.Add($"Dish {dish.Id}: Price must be >= 1");
            }

            var trends = d.Dishes.FindAll(x => x.Trend).Count;
            if (d.HotCommons < 0 || d.Dishes.Count - trends < Math.Max(2, d.HotCommons)) errors.Add($"Cafe: needs at least {Math.Max(2, d.HotCommons)} common dishes, found {d.Dishes.Count - trends}");
            if (d.HotTrends < 0 || trends < Math.Max(1, d.HotTrends)) errors.Add($"Cafe: needs at least {Math.Max(1, d.HotTrends)} trend dishes, found {trends}");

            foreach (var guest in cafe.Guests)
            {
                if (guest == null) continue;
                if (guest.Quests.Count != GuestDefinition.QuestCount) errors.Add($"Guest {guest.Id}: needs {GuestDefinition.QuestCount} quests, found {guest.Quests.Count}");
                for (var i = 0; i < guest.Quests.Count; i++) CheckQuest(errors, $"Guest {guest.Id}: quest {i + 1}", guest.Quests[i], combat, known);
                CheckQuest(errors, $"Guest {guest.Id}: hidden quest", guest.Hidden, combat, known);
                var stories = 0;
                foreach (var story in guest.Stories) if (story != null) stories++;
                if (stories != GuestDefinition.QuestCount || guest.HiddenStory == null) errors.Add($"Guest {guest.Id}: needs {GuestDefinition.QuestCount} stories and a hidden story");
            }

            if (d.SecondsPerGem < 1 || d.LeftoverPercent < 0 || d.LeftoverPercent > 100 || d.CookSlots < 1 || d.CookSeconds < 0 || d.FloorCoinCosts.Exists(c => c < 0))
                errors.Add("Cafe: a shared number is out of range (SecondsPerGem, LeftoverPercent, CookSlots, CookSeconds or FloorCoinCosts)");
            ValidateFishing(errors, d, known);
        }

        private static void ValidateFishing(List<string> errors, CafeData d, Dictionary<string, ItemDefinition> known)
        {
            if (d.Fish.Count == 0) { errors.Add("Fishing: missing config or no fish"); return; }
            var rarities = new HashSet<int>();
            foreach (var fish in d.Fish)
            {
                if (fish.SellCoin < 0) errors.Add($"Fishing: '{fish.ItemId}' has a negative SellCoin");
                if (!known.TryGetValue(fish.ItemId, out var item) || item.Group != ItemGroup.Fish) errors.Add($"Fishing: '{fish.ItemId}' is not a Fish in the ItemCatalog");
                else rarities.Add((int)item.Rarity);
            }

            // Trọng số bốc xếp theo ItemRarity; độ hiếm có trọng số mà không có cá thì server không bốc được.
            if (d.FishWeights.Length != Enum.GetValues(typeof(ItemRarity)).Length) errors.Add("Fishing: Weights needs one number for each ItemRarity");
            for (var i = 0; i < d.FishWeights.Length; i++)
                if (d.FishWeights[i] < 0 || (d.FishWeights[i] > 0 && !rarities.Contains(i))) errors.Add($"Fishing: weight {i} is negative or has no fish of rarity {(ItemRarity)i}");
            if (d.FishTurnsPerDay < 1 || d.HotFishMultiplier < 1) errors.Add("Fishing: turns and hot multiplier must be >= 1");
        }

        private static void CheckQuest(List<string> errors, string label, QuestData quest, CombatConfig combat, Dictionary<string, ItemDefinition> known)
        {
            if (quest.Kind == (int)QuestKind.Battle)
            {
                if (!combat.Stages.TryGet(quest.StageId, out var stage) || !stage.OffChapter || stage.Enemies.Count == 0)
                    errors.Add($"{label}: stage '{quest.StageId}' must be an off-chapter stage with enemies");
            }
            else
            {
                if (quest.Needs.Count == 0) errors.Add($"{label}: needs no item");
                CheckItems(errors, $"{label}: Needs", quest.Needs, known, true);
            }

            if (quest.RewardGem < 0) errors.Add($"{label}: RewardGem is negative");
            CheckItems(errors, $"{label}: RewardItems", quest.RewardItems, known, true);
        }

        private static void CheckIds<T>(List<string> errors, string label, IReadOnlyList<T> items) where T : GameDefinition
        {
            var seen = new HashSet<string>();
            for (var i = 0; i < items.Count; i++)
            {
                if (items[i] == null) errors.Add($"{label}[{i}]: missing reference");
                else if (string.IsNullOrWhiteSpace(items[i].Id)) errors.Add($"{label}[{i}]: Id must not be blank");
                else if (!seen.Add(items[i].Id)) errors.Add($"{label} {items[i].Id}: duplicate id");
            }
        }

        private static ChessSkillData Skill(ChessSkillDefinition skill) => skill != null ? skill.ToData() : new ChessSkillData();

        // Luật danh mục (spec Item 5.2): Id duy nhất đúng mẫu, đủ chữ, mảnh trỏ đúng nhân vật, mỗi nhân vật banner đúng 1 mảnh, trần >= 1.
        private static void ValidateItems(List<string> errors, ItemCatalog items, CharacterCatalog characters, GachaBannerCatalog banners,
            Func<string, bool> hasText, Dictionary<string, ItemDefinition> known)
        {
            if (items.IngredientCap < 1) errors.Add($"Items: IngredientCap {items.IngredientCap} must be >= 1");
            var fragmentsOf = new Dictionary<string, int>();
            for (var i = 0; i < items.Items.Count; i++)
            {
                var item = items.Items[i];
                if (item == null) { errors.Add($"Items[{i}]: missing reference"); continue; }
                if (item.Id == null || !ItemIdPattern.IsMatch(item.Id)) errors.Add($"Item '{item.Id}': Id must match {ItemIdPattern}");
                else if (known.ContainsKey(item.Id)) errors.Add($"Item {item.Id}: duplicate id");
                else known.Add(item.Id, item);

                foreach (var (field, key) in new[] { ("NameKey", item.NameKey), ("DescKey", item.DescKey), ("SourceKey", item.SourceKey) })
                    if (string.IsNullOrEmpty(key) || (hasText != null && !hasText(key)))
                        errors.Add($"Item {item.Id}: {field} '{key}' needs text in vi and en");

                if (item.Group == ItemGroup.ExpPotion && item.ExpValue < 1) errors.Add($"Item {item.Id}: ExpValue must be >= 1");
                if (item.Group != ItemGroup.Fragment) continue;
                if (string.IsNullOrEmpty(item.CharacterId) || !characters.TryGet(item.CharacterId, out _))
                    errors.Add($"Item {item.Id}: Fragment points to unknown character '{item.CharacterId}'");
                else fragmentsOf[item.CharacterId] = fragmentsOf.TryGetValue(item.CharacterId, out var n) ? n + 1 : 1;
            }

            var bannerCharacters = new HashSet<string>();
            foreach (var b in banners.Items)
                foreach (var c in b.Characters)
                    if (c != null) bannerCharacters.Add(c.Id);
            foreach (var id in bannerCharacters)
            {
                var count = fragmentsOf.TryGetValue(id, out var n) ? n : 0;
                if (count != 1) errors.Add($"Items: banner character {id} needs exactly 1 Fragment item, found {count}");
            }
        }

        // Item thưởng/khởi đầu phải có trong danh mục, số > 0; thưởng không được là món (món chỉ ra từ bếp).
        private static void CheckItems(List<string> errors, string label, IReadOnlyList<ItemCount> lines, Dictionary<string, ItemDefinition> known, bool noDish)
        {
            if (lines == null) return;
            var seen = new HashSet<string>();
            foreach (var line in lines)
            {
                // Hai dòng cùng Id thành hai mục trong state (Count/TryRemove chỉ thấy mục đầu).
                if (!seen.Add(line.Id ?? "")) errors.Add($"{label}: item '{line.Id}' is listed twice");
                if (!known.TryGetValue(line.Id ?? "", out var item)) errors.Add($"{label}: item '{line.Id}' is not in the ItemCatalog");
                else if (noDish && item.Group == ItemGroup.Dish) errors.Add($"{label}: item {line.Id} is a Dish");
                if (line.Count <= 0) errors.Add($"{label}: item '{line.Id}' needs Count > 0");
            }
        }

        public static IEnumerable<ItemData> ItemsOf(ItemCatalog items)
        {
            foreach (var item in items.Items)
                if (item != null) yield return new ItemData { Id = item.Id, Group = (int)item.Group, Rarity = (int)item.Rarity, CharacterId = item.CharacterId ?? "", ExpValue = item.ExpValue };
        }

        public static string ToJson(GameData data) => JsonUtility.ToJson(data);

        private static long Sum(IReadOnlyList<CurrencyAmount> lines, CurrencyType type)
        {
            long total = 0;
            if (lines == null) return total;
            foreach (var line in lines)
                if (line.Type == type) total += line.Amount;
            return total;
        }

        private static RewardData Reward(IReadOnlyList<CurrencyAmount> lines, IReadOnlyList<ItemCount> items) =>
            new()
            {
                Gem = Sum(lines, CurrencyType.Gem),
                Coin = Sum(lines, CurrencyType.Coin),
                Items = items == null ? new List<ItemCount>() : new List<ItemCount>(items),
            };

        private static void CheckCost(List<string> errors, string label, IReadOnlyList<CurrencyAmount> lines)
        {
            foreach (var line in lines)
                if (line.Type != CurrencyType.Gem) errors.Add($"{label} must be Gem only, found {line.Type}");
        }

        private static void CheckReward(List<string> errors, string label, IReadOnlyList<CurrencyAmount> lines)
        {
            foreach (var line in lines)
            {
                if (!System.Enum.IsDefined(typeof(CurrencyType), line.Type))
                    errors.Add($"{label} has unknown type {(int)line.Type}");
                if (line.Amount < 0) errors.Add($"{label} has a negative {line.Type} amount ({line.Amount})");
            }
        }
    }
}
