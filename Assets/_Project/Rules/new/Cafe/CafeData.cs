#nullable disable
using System;
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    // Số cân bằng của quán + farm (spec Quán mục 3), trong GameData.Cafe. Enum lưu dạng số: chỉ thêm ở cuối.
    public enum BuildingKind { Farm = 0, Kitchen = 1 }

    public enum QuestKind { Deliver = 0, Battle = 1 }

    // Levels[0] là xây lần đầu, Levels[n - 1] là nâng lên cấp n.
    [Serializable]
    public class BuildingData
    {
        public string Id = "";
        public int Kind;
        // Nguyên liệu farm làm ra; Bếp để trống.
        public string ItemId = "";
        // Số ItemId tặng ngay lúc xây lần đầu.
        public int FirstBuildGift;
        public List<BuildingLevelData> Levels = new();
    }

    [Serializable]
    public class BuildingLevelData
    {
        // Điều kiện và giá để lên cấp này; Seconds là thời gian xây hoặc nâng.
        public int PlayerLevel;
        public long Coin;
        public string BlueprintId = "";
        public int BlueprintCount;
        public int Seconds;
        // Farm: số giây ra một nguyên liệu, kho của công trình.
        public int SecondsPerUnit;
        public int Capacity;
        // Bếp: số phần tối đa một mẻ, số phần quầy chứa.
        public int Portions;
        public int CounterCap;
    }

    // Price là giá bán thật một phần. Ingredients tính cho một phần.
    [Serializable]
    public class DishData
    {
        public string Id = "";
        public bool Trend;
        public long Price;
        public List<ItemCount> Ingredients = new();
    }

    // SellCoin 0 = không bán được (Huyền thoại). Độ hiếm nằm ở ItemData.Rarity.
    [Serializable]
    public class FishData
    {
        public string ItemId = "";
        public long SellCoin;
    }

    // Deliver: giao Needs. Battle: đã thắng ải StageId (ải ngoài chương).
    [Serializable]
    public class QuestData
    {
        public int Kind;
        public List<ItemCount> Needs = new();
        public string StageId = "";
        public long RewardGem;
        public List<ItemCount> RewardItems = new();
    }

    // Hidden: nhiệm vụ ẩn sau khi xong hết Quests; không có Needs lẫn StageId = mèo khách này không có.
    [Serializable]
    public class GuestData
    {
        public string Id = "";
        public int PlayerLevel;
        public List<QuestData> Quests = new();
        public QuestData Hidden = new();
    }

    [Serializable]
    public class CafeData
    {
        public List<BuildingData> Buildings = new();
        public List<DishData> Dishes = new();
        public List<FishData> Fish = new();
        public List<GuestData> Guests = new();
        // Tăng tốc: 1 Gem cho mỗi khoảng này, làm tròn lên.
        public int SecondsPerGem;
        // Món thừa lúc 0 giờ đổi thành bấy nhiêu phần trăm Coin.
        public int LeftoverPercent;
        public int CookSlots;
        public int CookSeconds;
        // Mẻ đầu tiên trong đời, để bài hướng dẫn không phải chờ.
        public int FirstCookSeconds;
        public int HotCommons;
        public int HotTrends;
        public int FishTurnsPerDay;
        public int HotFishMultiplier;
        // Trọng số bốc theo thứ tự ItemRarity.
        public int[] FishWeights = Array.Empty<int>();
        // Giá mở tầng 2, 3…
        public List<long> FloorCoinCosts = new();
    }
}
