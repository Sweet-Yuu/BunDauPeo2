#nullable disable
using System;
using System.Collections.Generic;
using BunDauPeo.Core;

namespace BunDauPeo.Rules
{
    // Seed 0 = không có trận nào.
    [Serializable]
    public class PendingBattle
    {
        public uint Seed;
        public List<ChessPlacement> Team = new();
        // ChessReplay.DataMark lúc vào trận: phân biệt "server lên bản mới giữa trận" với nước đi sai.
        public string DataMark = "";

        public PendingBattle Clone() => new PendingBattle { Seed = Seed, Team = Team.ConvertAll(t => t.Clone()), DataMark = DataMark };
    }

    // Khoá "state" (Protected) của người chơi: mọi thứ server giữ (spec con 4.1, spec Item 6.1). Thứ tự field cố định để test so JSON hai phía.
    [Serializable]
    public class ServerState
    {
        // 2 = Kattery v2 (Item + Inventory). State Version < 2 không đọc, Bootstrap tạo state mới (spec Item 12).
        public const int CurrentVersion = 2;

        public int Version = CurrentVersion;
        public long Revision;
        public long Gem;
        public List<string> OwnedCharacterIds = new();
        public List<StarUpEntry> StarUps = new();
        public List<PityEntry> GachaPity = new();
        public List<GachaHistoryEntry> GachaHistory = new();
        public StaminaState Stamina = new();
        public List<string> ClearedStages = new();
        public MissionState Missions = new();
        public string PendingTicket = "";
        public string PendingStageId = "";
        public string ActiveSessionId = "";
        public string LastRequestId = "";
        public string LastResultJson = "";
        public List<string> ClaimedGiftIds = new();
        // Sao tốt nhất mỗi màn Battle (Combat 2, phương án B); chỉ tăng. Màn đã qua mà chưa có mục: hiển thị 1 sao, không migrate.
        public List<StageStar> StageStars = new();
        public long Coin;
        // Không có mục Count = 0 (InventoryRules xoá mục về 0). Mảnh nhân vật là Item nhóm Fragment.
        public List<ItemCount> Items = new();
        public long PlayerExp;
        public List<CharacterLevelEntry> CharacterLevels = new();
        // Thưởng vượt trần kho, chờ nhận trong Hộp quà (spec Item 6.3); cũ trước, mới sau.
        public List<RewardMail> RewardMails = new();
        // Lệnh tạm ReportRestaurantCoin (spec Item 7.6): lần cộng Coin quán gần nhất.
        public long RestaurantCoinAnchorUtcTicks;
        // Tổng số từng món nội thất đã mua, chỉ tăng (spec Item 7.3). Vị trí đặt và món được tặng do máy giữ.
        public List<ItemCount> FurnitureBought = new();
        // Trận đang đánh của PendingTicket; đội đã điền cấp và sao lúc vào (spec Trận cờ 5.4).
        public PendingBattle PendingBattle = new();
        // Mã kết quả của LastRequestId (CommandCode); khác Ok khi lệnh bị từ chối mà vẫn ghi state.
        public int LastResultCode;
        // RequestId đã chạy trước LastRequestId, cũ trước mới sau (CommandRunner.RememberedRequests).
        public List<string> RecentRequestIds = new();
        // Quán + farm (spec Quán 5.2); state cũ chưa có thì rỗng.
        public CafeState Cafe = new();
        // Bài hướng dẫn đã xong, và dấu đã nhận quà của bài (ServerHandlers.FirstPullMark).
        public List<string> TutorialsDone = new();

        // Sao chép sâu: thêm field List mới mà quên chép thì ServerStateTests.Clone_IsDeep_ForEveryListField đỏ.
        public ServerState Clone()
        {
            var c = (ServerState)MemberwiseClone();
            c.OwnedCharacterIds = new List<string>(OwnedCharacterIds);
            c.StarUps = new List<StarUpEntry>(StarUps);
            c.GachaPity = new List<PityEntry>(GachaPity);
            c.GachaHistory = new List<GachaHistoryEntry>(GachaHistory.Count);
            foreach (var h in GachaHistory)
            {
                var copy = h;
                if (h.CharacterIds != null) copy.CharacterIds = (string[])h.CharacterIds.Clone();
                c.GachaHistory.Add(copy);
            }
            c.Stamina = new StaminaState { Current = Stamina.Current, AnchorUtcTicks = Stamina.AnchorUtcTicks };
            c.ClearedStages = new List<string>(ClearedStages);
            c.Missions = Missions.Clone();
            c.ClaimedGiftIds = new List<string>(ClaimedGiftIds);
            c.StageStars = new List<StageStar>(StageStars);
            c.Items = new List<ItemCount>(Items);
            c.CharacterLevels = new List<CharacterLevelEntry>(CharacterLevels);
            c.RewardMails = RewardMails.ConvertAll(m => m.Clone());
            c.FurnitureBought = new List<ItemCount>(FurnitureBought);
            c.PendingBattle = PendingBattle.Clone();
            c.RecentRequestIds = new List<string>(RecentRequestIds);
            c.Cafe = Cafe.Clone();
            c.TutorialsDone = new List<string>(TutorialsDone);
            return c;
        }

        public static ServerState NewGame(GameData data)
        {
            return new ServerState
            {
                Gem = data.NewGame.StartingGem,
                OwnedCharacterIds = new List<string>(data.NewGame.StarterCharacterIds),
                Stamina = new StaminaState { Current = data.Stamina.Max, AnchorUtcTicks = 0 },
                Coin = data.NewGame.StartingCoin,
                Items = new List<ItemCount>(data.NewGame.StartingItems),
            };
        }
    }
}
