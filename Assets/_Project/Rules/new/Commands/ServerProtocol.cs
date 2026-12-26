using System;

namespace BunDauPeo.Rules
{
    // Dùng chung giữa game và module Cloud Code (ServerModule/): không được dùng UnityEngine.
    public static class ServerProtocol
    {
        public const string Module = "BunDauPeoServer";
        public const string Bootstrap = "Bootstrap";
        public const string ResetPlayer = "ResetPlayer";
        public const string SaveKey = "save";
        public const string StateKey = "state";
        public const string ItchKey = "itch";
        public const string ItchLogin = "ItchLogin";

        // Tên lệnh = tên hằng (spec con 6.2).
        public const string GachaPull = "GachaPull";
        public const string EnterStage = "EnterStage";
        public const string CompleteStage = "CompleteStage";
        public const string SweepStage = "SweepStage";
        public const string CompleteStory = "CompleteStory";
        public const string StarUp = "StarUp";
        public const string DevAddGem = "DevAddGem";
        public const string DevRefillStamina = "DevRefillStamina";
        public const string ClaimMission = "ClaimMission";
        public const string ClaimAllMissions = "ClaimAllMissions";
        public const string GachaFreePull = "GachaFreePull";
        public const string DevResetMissions = "DevResetMissions";
        public const string DevAddStamina = "DevAddStamina";
        public const string ListGifts = "ListGifts";
        public const string ClaimGift = "ClaimGift";
        public const string ClaimAllGifts = "ClaimAllGifts";
        // Kattery v2 Item + Inventory (spec Item 7).
        public const string LevelUpCharacter = "LevelUpCharacter";
        public const string AscendCharacter = "AscendCharacter";
        public const string BuyFurniture = "BuyFurniture";
        public const string ClaimRewardMail = "ClaimRewardMail";
        public const string ClaimAllRewardMails = "ClaimAllRewardMails";
        public const string ReportRestaurantCoin = "ReportRestaurantCoin";
        public const string DevAddCoin = "DevAddCoin";
        public const string DevGrantItem = "DevGrantItem";
        // Kattery v2 Quán + farm (spec Quán 5.3).
        public const string BuildBuilding = "BuildBuilding";
        public const string UpgradeBuilding = "UpgradeBuilding";
        public const string SpeedUpBuilding = "SpeedUpBuilding";
        public const string CollectBuilding = "CollectBuilding";
        public const string CookDish = "CookDish";
        public const string SellDishes = "SellDishes";
        public const string FishStart = "FishStart";
        public const string FishFinish = "FishFinish";
        public const string SellFish = "SellFish";
        public const string DeliverQuest = "DeliverQuest";
        public const string UnlockFloor = "UnlockFloor";
        // Bộ hướng dẫn (spec hành trình 7.1).
        public const string TutorialPull = "TutorialPull";
        public const string FinishTutorial = "FinishTutorial";
        public const string DevSkipCafeTime = "DevSkipCafeTime";
        public const string DevAddPlayerLevels = "DevAddPlayerLevels";

        // Máy gửi Version; server từ chối bản dưới MinProtocolVersion (hàng rào bản cũ, spec con 3.3).
        // 5: state v2 (Item + Inventory, spec Item 6.1); không đọc save cũ nên bản 4 trở xuống bị chặn (hộp "Cần cập nhật").
        // 6: trận cờ, server chơi lại (spec Trận cờ 5.4); bản 5 gửi "thắng" nên bị chặn.
        // 7: quán + farm trên server (spec Quán 5.3); bản 6 không biết các lệnh này nên bị chặn.
        // 8: lên cấp mèo gửi kèm lọ EXP, thăng cấp, lệnh hướng dẫn (spec hành trình 7.1); bản 7 không gửi lọ nên bị chặn.
        public const int Version = 8;
        public const int MinProtocolVersion = 8;

        // Message của ClientTooOldException bắt đầu bằng chuỗi này để máy nhận ra qua lỗi Cloud Code.
        public const string ClientTooOldTag = "ClientTooOld";
    }

    // Field công khai, kiểu cơ bản: JsonUtility (game) và Newtonsoft.Json (Cloud Code) cho cùng một chuỗi.
    [Serializable]
    public class BootstrapResponse
    {
        public long ServerUtcTicks;
        public string SessionId = "";
        public string DataHash = "";
        public ServerState State;
    }
}
