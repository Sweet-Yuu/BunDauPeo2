#nullable disable
using System;
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    // Dữ liệu cân bằng server dùng (spec con mục 5). Rarity: 0 R, 1 SR, 2 SSR; Kind: giá trị StageKind (0 Battle, 1 Story).
    [Serializable]
    public class CharacterData
    {
        public string Id = "";
        public int Rarity;
        public int BaseStars;
        // Mèo của truyện (Cát, nữ chính): không vào banner, chưa nâng sao.
        public bool StoryOnly;
        // Trận cờ (spec Trận cờ 5.2). ChessClass: giá trị enum cùng tên, 0 là chưa có số liệu.
        public int ChessClass;
        public int Hp;
        public int Attack;
        public int CritPercent;
        public List<ChessSkillData> Skills = new();
        public ChessSkillData Ultimate = new();
        public ChessPromotionData Promotion = new();
    }

    [Serializable]
    public class BannerData
    {
        public string Id = "";
        public long SingleCostGem;
        public long TenCostGem;
        public float WeightR;
        public float WeightSR;
        public float WeightSSR;
        public int SsrPityThreshold;
        public bool GuaranteeSrInTen;
        public long DupFragmentsR;
        public long DupFragmentsSR;
        public long DupFragmentsSSR;
        public List<string> CharacterIds = new();
        public bool FreePullDaily;
    }

    // Thưởng màn (spec Item 5.2): Gem, Coin và Item đều do server cộng; Item qua InventoryRules.Grant.
    [Serializable]
    public class RewardData
    {
        public long Gem;
        public long Coin;
        public List<ItemCount> Items = new();
        // Tung riêng từng dòng sau mỗi trận thắng; quét không tung.
        public List<RandomReward> Random = new();
    }

    // Trúng ChancePercent thì được từ Min tới Max cái, chia đều.
    [Serializable]
    public class RandomReward
    {
        public string Id = "";
        public int ChancePercent;
        public int Min;
        public int Max;
    }

    [Serializable]
    public class StageData
    {
        public string Id = "";
        public int Kind;
        // Ải của mèo khách (spec Quán 3.5): không thuộc chương, không chắn màn sau, chỉ mở khi là nhiệm vụ đang làm.
        public bool OffChapter;
        // Mở khi đã thắng màn này; rỗng = màn liền trước trong danh sách.
        public string UnlockStageId = "";
        public int StaminaCost;
        public RewardData FirstClear = new();
        public RewardData Repeat = new();
        public int RecommendedLevel;
        public int AiLevel;
        public List<ChessEnemyData> Enemies = new();
    }

    [Serializable]
    public class StaminaData
    {
        public int Max;
        public int RegenSeconds;
        public int RewardCap = 999;   // trần khi nhận thể lực thưởng (vượt Max được)
    }

    // Counter: 0 Wins, 1 Pulls, 2 LoginWindow, 3 BattleStagesCleared, 4 GachaEver, 5 StarUpEver, 6 ClientFlag, 7 None (spec đợt 3 mục 6.3). Tab: 0 ngày, 1 tân thủ.
    [Serializable]
    public class MissionData
    {
        public string Id = "";
        public int Tab;
        public int Counter;
        public int Target;
        public bool Locked;
        public long RewardGem;
        public int RewardStamina;
        public int WindowStartHour;
        public int WindowEndHour;
        public long RewardCoin;
        public List<ItemCount> RewardItems = new();
    }

    [Serializable]
    public class NewGameData
    {
        public long StartingGem;
        public List<string> StarterCharacterIds = new();
        public long StartingCoin;
        public List<ItemCount> StartingItems = new();
        // Lượt gacha của bài hướng dẫn: luôn ra nhân vật này, ghi lịch sử theo banner này.
        public string FirstPullCharacterId = "";
        public string FirstPullBannerId = "";
    }

    // Lọ EXP tặng khi lên cấp người chơi: cấp mới dùng dòng đầu tiên có UpToLevel >= cấp đó.
    [Serializable]
    public class LevelRewardData
    {
        public int UpToLevel;
        public string ItemId = "";
        public int Count;
    }

    // Một bậc thăng cấp của mèo.
    [Serializable]
    public class AscensionData
    {
        public string ItemId = "";
        public int Count;
        public long Coin;
    }

    // Cấp người chơi và cấp nhân vật (spec hành trình 3.2, 5.2, 5.3); số chuyển từ LevelConfig.
    [Serializable]
    public class LevelingData
    {
        // Phải bằng ExpToNext.Count + 1.
        public int MaxPlayerLevel;
        // Phần tử 0 là EXP từ cấp 1 lên cấp 2.
        public List<long> ExpToNext = new();
        public long LevelUpRewardCoinPerLevel;
        public List<LevelRewardData> LevelRewards = new();
        // Trần cấp nhân vật theo số lần đã thăng cấp: nhiều hơn Ascensions đúng 1 phần tử.
        public List<int> CharacterLevelCaps = new();
        public int ExpPerTargetLevel;
        public int CoinPerExp;
        public List<AscensionData> Ascensions = new();
    }

    // Id ở FeatureRules. PlayerLevel 0 hoặc StageId rỗng = không đòi điều kiện đó; có cả hai thì phải đủ cả hai.
    [Serializable]
    public class FeatureUnlockData
    {
        public string Id = "";
        public int PlayerLevel;
        public string StageId = "";
    }

    [Serializable]
    public class FurniturePriceData
    {
        public string Id = "";
        public long CoinCost;
    }

    [Serializable]
    public class GameData
    {
        public int DataVersion = 1;
        public List<CharacterData> Characters = new();
        public List<BannerData> Banners = new();
        public List<int> StarCosts = new();
        public int MaxStars;
        public StaminaData Stamina = new();
        public int MaxTeamSize;
        public List<StageData> Stages = new();
        public NewGameData NewGame = new();
        public List<MissionData> Missions = new();
        public List<ItemData> Items = new();
        // Trần tổng số nguyên liệu (nhóm tính trần) trong Inventory.
        public int IngredientCap;
        public LevelingData Leveling = new();
        public List<FurniturePriceData> FurniturePrices = new();
        // Lệnh tạm ReportRestaurantCoin (spec Item 7.6).
        public long RestaurantCoinPerMinuteCap;
        public ChessRulesData Chess = new();
        public CafeData Cafe = new();
        // Tính năng không có ở đây thì luôn mở.
        public List<FeatureUnlockData> Features = new();
        // Mã các bài hướng dẫn mà FinishTutorial nhận.
        public List<string> TutorialIds = new();
    }
}
