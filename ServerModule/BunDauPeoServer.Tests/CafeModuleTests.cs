using System.Text.RegularExpressions;
using BunDauPeo.Rules;
using BunDauPeo.Tests;
using Newtonsoft.Json;
using static BunDauPeo.Tests.CafeTestData;

namespace BunDauPeoServer.Tests;

// Lệnh quán trên đường chạy thật của module (kho giả, JSON Newtonsoft); ca chi tiết ở CafeCommandTests và các test luật trong Unity.
public class CafeModuleTests
{
    static readonly GameData Cafe = Data();
    static readonly int HotDay = DayWithHot(Cafe, MilkTea);

    DateTime _now;
    FakeStore _store = null!;
    int _requests;

    [SetUp]
    public void SetUp()
    {
        _now = At(HotDay, 9, 0);
        _store = new FakeStore { State = State(20, 50_000) };
        _requests = 0;
    }

    ServerState S => _store.State!;

    Task<CommandResponse> Send(Func<ServerState, ServerContext, HandlerOutcome> handler)
    {
        var request = new ServerRequest { ProtocolVersion = ServerProtocol.Version, SessionId = "sess", RequestId = "r" + ++_requests };
        return ServerModule.Execute(_store, request, s => handler(s, ServerModule.NewContext(_now)), () => _now);
    }

    async Task<T> Ok<T>(Func<ServerState, ServerContext, HandlerOutcome> handler)
    {
        var response = await Send(handler);
        Assert.That(response.Code, Is.EqualTo((int)CommandCode.Ok));
        return JsonConvert.DeserializeObject<T>(response.ResultJson)!;
    }

    [Test]
    public async Task Building_BuildCollectUpgradeSpeedUp()
    {
        Give(S, Blueprint2, 1);
        S.Gem = 100;
        await Ok<object>((s, c) => ServerHandlers.BuildBuilding(s, Cafe, c, Pond));
        _now = _now.AddMinutes(1 + 5 * 12);
        Assert.That((await Ok<CollectPayload>((s, c) => ServerHandlers.CollectBuilding(s, Cafe, c, Pond))).Taken, Is.EqualTo(5));
        await Ok<object>((s, c) => ServerHandlers.UpgradeBuilding(s, Cafe, c, Pond, 2));
        var saves = _store.Saves;
        Assert.That((await Send((s, c) => ServerHandlers.SpeedUpBuilding(s, Cafe, c, Pond, 79))).Code, Is.EqualTo((int)CommandCode.Invalid));
        Assert.That(_store.Saves, Is.EqualTo(saves), "a rejected command writes nothing");
        await Ok<object>((s, c) => ServerHandlers.SpeedUpBuilding(s, Cafe, c, Pond, 80));
        Assert.That((S.Cafe.Buildings[0].Level, S.Gem, S.Coin, InventoryRules.Count(S, Fish)), Is.EqualTo((2, 20L, 48_000L, 5L)));
    }

    [Test]
    public async Task Kitchen_CookSell_LeftoversMailed()
    {
        AddBuilding(S, Kitchen, 1, _now);
        Give(S, Milk, 10);
        Give(S, Tea, 10);
        await Ok<object>((s, c) => ServerHandlers.CookDish(s, Cafe, c, 0, MilkTea, 10));
        _now = _now.AddMinutes(30);
        Assert.That((await Ok<SellDishesPayload>((s, c) => ServerHandlers.SellDishes(s, Cafe, c, [new ItemCount(MilkTea, 4)]))).Coin, Is.EqualTo(120));
        Assert.That((await Ok<SellDishesPayload>((s, c) => ServerHandlers.SellDishes(s, Cafe, c, null!))).Coin, Is.EqualTo(0));

        _now = _now.AddDays(1);
        await Ok<object>((s, c) => ServerHandlers.UnlockFloor(s, Cafe, c, 2));
        Assert.That((S.RewardMails.Count, S.RewardMails[0].Coin, S.RewardMails[0].Dishes[0].Count, S.Cafe.UnlockedFloors), Is.EqualTo((1, 126L, 6L, 1)));
        Assert.That((await Ok<RewardMailClaimPayload>((s, c) => ServerHandlers.ClaimAllRewardMails(s, Cafe))).Coin, Is.EqualTo(126));
    }

    [Test]
    public async Task Fishing_StartFinishSell()
    {
        AddBuilding(S, Pond, 1, _now);
        var start = await Ok<FishStartPayload>((s, c) => ServerHandlers.FishStart(s, Cafe, c));
        Assert.That((S.Cafe.FishTicket, S.Cafe.FishItemId), Is.EqualTo((start.Ticket, start.ItemId)));
        await Ok<object>((s, c) => ServerHandlers.FishFinish(s, Cafe, c, start.Ticket, true));
        Assert.That(InventoryRules.Count(S, start.ItemId), Is.EqualTo(1));

        Give(S, Koi, 2);
        var coin = S.Coin;
        var sold = await Ok<SellFishPayload>((s, c) => ServerHandlers.SellFish(s, Cafe, c, Koi, 1));
        Assert.That((sold.Coin, sold.Coin), Is.EqualTo((S.Coin - coin, MenuRules.HotFish(Cafe.Cafe, S.Cafe.DishDay) == Koi ? 180L : 60L)));
    }

    [Test]
    public async Task Guest_DeliverQuest()
    {
        Give(S, Milk, 10);
        await Ok<object>((s, c) => ServerHandlers.DeliverQuest(s, Cafe, c, Guest, 0));
        Assert.That((S.Cafe.Guests[0].QuestsDone, S.Gem, InventoryRules.Count(S, Ticket)), Is.EqualTo((1, 100L, 3L)));
    }

    [Test]
    public async Task Bootstrap_SettlesCafeWithRealData()
    {
        var boot = await ServerModule.BootstrapAsync(new FakeStore(), ServerProtocol.Version, () => _now);
        Assert.That(boot.State!.Cafe.DishDay, Is.EqualTo(MissionRules.DayIndex(_now)));
    }

    [Test]
    public async Task DevSkipCafeTime_OutsideDevelopment_DevOnly()
    {
        AddBuilding(S, Pond, 1, _now);
        foreach (var (env, code) in new[] { ("production", CommandCode.DevOnly), (null, CommandCode.DevOnly), ("development", CommandCode.Ok) })
        {
            var request = new ServerRequest { ProtocolVersion = ServerProtocol.Version, SessionId = "sess", RequestId = "dev" + env };
            var response = await ServerModule.ExecuteDev(_store, env, request, s => ServerHandlers.DevSkipCafeTime(s, Cafe, ServerModule.NewContext(_now), 3600), () => _now);
            Assert.That(response.Code, Is.EqualTo((int)code), env);
            Assert.That(S.Cafe.Buildings[0].AnchorUtcTicks, Is.EqualTo(_now.AddHours(code == CommandCode.Ok ? -1 : 0).Ticks), env);
        }
    }

    [Test]
    public void Json_CafeState_RoundTrip_SameAsUnity()
    {
        Assert.That(JsonConvert.SerializeObject(SampleCafe()), Is.EqualTo(SampleCafeJson));
        Assert.That(JsonConvert.SerializeObject(JsonConvert.DeserializeObject<CafeState>(SampleCafeJson)), Is.EqualTo(SampleCafeJson));

        // State trước Quán: không có Cafe, mở ra quán trống.
        var old = JsonConvert.DeserializeObject<ServerState>("{\"Version\":2,\"Gem\":5}")!;
        Assert.That((old.Cafe.Buildings.Count, old.Cafe.CookSlots.Count, old.Cafe.DishDay), Is.EqualTo((0, 0, 0L)));
    }

    // Cloud Code gắn tham số theo tên: máy gửi sai tên thì lệnh nhận giá trị mặc định mà không báo lỗi.
    [Test]
    public void Module_ParameterNames_MatchWhatTheClientSends()
    {
        var client = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/_Project/Online/Scripts/new/Cloud/UgsGameServer.cs"));
        var sent = Regex.Matches(client, @"Command\(ServerProtocol\.(\w+), requestId(.*)\);")
            .ToDictionary(m => m.Groups[1].Value, m => Regex.Matches(m.Groups[2].Value, @"\(""(\w+)"",").Select(a => a.Groups[1].Value).ToArray());
        Assert.That(sent, Has.Count.GreaterThan(30));
        foreach (var (name, args) in sent)
        {
            var method = typeof(ServerModule).GetMethod(name);
            Assert.That(method, Is.Not.Null, name);
            Assert.That(method!.GetParameters().Select(p => p.Name).Skip(5), Is.EqualTo(args), name);
        }
    }
}
