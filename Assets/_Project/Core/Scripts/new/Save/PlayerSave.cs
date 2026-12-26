using System;
using System.Collections.Generic;
using BunDauPeo.Rules;

namespace BunDauPeo.Core
{
    // Chỉ để JsonUtility đọc save cũ; Roster di trú sang RestaurantCast rồi để rỗng. Xoá sau khi user xác nhận không còn save cũ.
    [Obsolete("Khái niệm nhân viên đã bỏ; dùng PlayerSave.RestaurantCast.")]
    [Serializable]
    public struct StaffAssignment
    {
        public string CharacterId;
        public StationRole Role;
    }

    // JsonUtility không đọc được Dictionary nên mọi tập hợp là List; field mới phải có giá trị khởi tạo để save cũ vẫn đọc được.
    [Serializable]
    public class PlayerSave
    {
        // 2 = Kattery v2: Coin, Gem, Item, thư thưởng, EXP và cấp nhân vật chỉ là bản chép của ServerState (spec Item 8.1).
        public int Version = 2;
        public List<CurrencyAmount> Balances = new();
        // Bản chép ServerState.Items / RewardMails; đọc qua Inventory.
        public List<ItemCount> Items = new();
        public List<RewardMail> RewardMails = new();
        public List<string> OwnedCharacterIds = new();
        public List<string> BattleTeam = new();
        // Đội hình trận cờ; chỉ dùng CharacterId và Cell, cấp và sao luôn lấy lúc cần. Đọc qua FormationService.
        public List<ChessPlacement> Formation = new();
        // Chỉ thuộc máy này, không đẩy lên server.
        public UnsentWin UnsentWin = new();
#pragma warning disable CS0618
        // Obsolete: chỉ đọc save cũ, Roster di trú sang RestaurantCast ngay khi dựng.
        public List<StaffAssignment> Staff = new();
#pragma warning restore CS0618
        // Nhân vật trong quán (người chơi chọn ở popup Xếp nhân vật). Customized = false thì tự lấy theo thứ tự nhận. Reset ghi đè về mặc định.
        public List<string> RestaurantCast = new();
        public bool RestaurantCastCustomized = false;
        public List<PityEntry> GachaPity = new();
        public List<GachaHistoryEntry> GachaHistory = new();
        public List<UpgradeLevel> Upgrades = new();
        // Tối đa 8 mục: 7 ngày trọn vẹn và hôm nay.
        public List<DailyPresenceEntry> DailyPresence = new();
        // Phục vụ nhanh (spec redesign 4.5): tối đa 20 số gần nhất, mỗi số = chờ món / kiên nhẫn gốc của một khách (cũ → mới). Reset ghi đè rỗng.
        public List<float> RecentServe = new();
        // Độ bẩn D ∈ [0, 100] (spec redesign 4.4); 0 là sạch. Khởi đầu 20; Reset về 20.
        public float RestaurantDirt = 20f;
        // Thân thiết khách quen (spec redesign 6.3, 13); khách đang ngồi, đếm ngược, sự kiện, ván mini game không lưu. Reset ghi đè rỗng.
        public List<AffinityEntry> Affinity = new();
        // Id các màn đã thắng lần đầu; id lạ (màn đã bị xoá khỏi catalog) được giữ nguyên.
        public List<string> ClearedStages = new();
        // Sao tốt nhất mỗi màn: bản chép của ServerState.StageStars (server là bản chính, D-005); save cũ thiếu field thì rỗng.
        public List<StageStar> StageStars = new();
        // Id màn đã xem đoạn cốt truyện (client giữ, D-020); id lạ giữ nguyên. Reset xoá cùng cả save.
        public List<string> StageStorySeen = new();
        // Đã hiện popup cấp tối đa của bản demo một lần.
        public bool DemoCapNoticeSeen;
        public StaminaState Stamina = new();
        // "vi" / "en"; "" = chưa chọn, tiếng Anh.
        public string Language = "";
        // Số lần đã nâng sao của từng nhân vật (không phải số sao); id lạ được giữ nguyên.
        public List<StarUpEntry> StarUps = new();
        // Hồ sơ (UI hub C): "" = chưa đặt tên (hiện tên mặc định); JSON ghi null thì người đọc cũng coi như "".
        public string PlayerName = "";
        // Id nhân vật làm avatar; "" = chưa chọn (avatar xám). Id không còn sở hữu hay không có trong catalog cũng coi như chưa chọn.
        public string AvatarCharacterId = "";
        // Ticks UTC lần đổi tên gần nhất (NameChangeRule); 0 = chưa từng, được đổi miễn phí.
        public long NameChangedUtcTicks = 0;
        // Tăng mỗi lần đẩy khoá save lên server thành công (spec 5.3); chỉ để ghi log và kiểm đồng bộ.
        public long SaveRevision = 0;
        // Tiến độ nhiệm vụ: server là bản chính (chép từ ServerState, không đi lên server qua khoá save; spec đợt 3 5.2).
        public MissionState Missions = new();
        // Id thư đã đọc (Hộp thư, Task 11).
        public List<string> MailRead = new();
        // Tổng EXP người chơi, bản chép ServerState.PlayerExp; cấp suy ra từ đây.
        public long PlayerExp = 0;
        // Cấp từng nhân vật, bản chép ServerState.CharacterLevels; không có mục = cấp 1.
        public List<CharacterLevelEntry> CharacterLevels = new();
        // Id thư quà đã nhận và bị Xoá đã đọc (spec đợt 4 5.3); thư trong danh sách này không dựng lại. Reset ghi đè rỗng.
        public List<string> MailDeleted = new();
        // Mưa và bộ đếm chơi liên tục (spec Thời tiết 6.2); do máy giữ, không lên ServerState. Save cũ thiếu field = trời quang.
        public WeatherState Weather = new();
        // Nội thất đã mua và vị trí (spec Nội thất 7.2); do máy giữ. Save cũ thiếu field = bố cục mặc định, kho trống.
        public FurnitureState Furniture = new();
        // Quán mới (spec Quán 5.2): Cafe là bản chép ServerState.Cafe; Home (vị trí đồ, công trình) do máy giữ. Save cũ thiếu field = quán trống.
        public CafeState Cafe = new();
        public HomeState Home = new();
        // Bản chép ServerState.TutorialsDone: bài hướng dẫn đã xong, quà của bài đã nhận.
        public List<string> TutorialsDone = new();
        // Tính năng đã mở mà người chơi đã xem (hết chấm đỏ); do máy giữ, đọc qua FeatureGate.
        public List<string> SeenFeatures = new();
        // false = save cũ hoặc vừa Reset: FeatureGate coi mọi thứ đang mở là đã xem.
        public bool SeenFeaturesReady = false;
        // Sắp xếp/lọc/thông tin hiện trên icon ở danh sách nhân vật (spec 2026-12-04 Việc 3); do máy giữ. Save cũ thiếu field = mặc định.
        public CharacterListPrefs CharacterListPrefs = new();
        // Âm thanh (spec 2026-12-10-audio-fx 2): bật tiếng, Nhạc 0,6, Hiệu ứng 0,8. Save cũ thiếu field = mặc định; Reset ghi đè new PlayerSave().
        public AudioPrefs Audio = new();
        // Hộp lần đầu ở Tiêu đề (D-022 bước 2): Reset bật, chọn xong ở Tiêu đề thì tắt. Save cũ thiếu field = false, không bị hỏi lại.
        public bool ShowFirstRunBox = false;
        // Tuỳ chọn Trận cờ, đi qua BattleSettings. Save cũ thiếu trường thì lấy mặc định ở đây.
        public bool BattleFast = false;
        public bool BattleAuto = false;
        public bool BattleShake = true;
        public CutsceneMode CutsceneMode = CutsceneMode.OncePerDay;
        public List<CutsceneDay> CutsceneDays = new();
    }
}
