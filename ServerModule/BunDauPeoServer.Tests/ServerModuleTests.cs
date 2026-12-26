using BunDauPeo.Rules;
using BunDauPeoServer;
using Newtonsoft.Json;

namespace BunDauPeoServer.Tests;

// Kho giả trong bộ nhớ: đếm write lock như Cloud Save, cho phép chèn xung đột và ghi của "máy khác".
public class FakeStore : IStateStore
{
    public ServerState? State;
    public int Lock;
    public int Saves;
    public int DeleteAllCalls;
    public int ConflictsToInject;
    public Action? OnConflict;   // chạy khi chèn xung đột: giả lập lượt khác ghi trước

    public Task<(ServerState? state, string? writeLock)> LoadAsync() =>
        Task.FromResult((State?.Clone(), State == null ? null : Lock.ToString()));

    public Task<string?> SaveAsync(ServerState state, string? writeLock)
    {
        if (ConflictsToInject > 0)
        {
            ConflictsToInject--;
            OnConflict?.Invoke();
            throw new LockConflictException();
        }
        if (State != null && writeLock != Lock.ToString()) throw new LockConflictException();
        State = state.Clone();
        Saves++;
        Lock++;
        return Task.FromResult<string?>(Lock.ToString());
    }

    public IReadOnlyCollection<string>? LastKeep;

    public Task DeleteAllAsync(IReadOnlyCollection<string>? keepKeys = null)
    {
        DeleteAllCalls++;
        LastKeep = keepKeys;
        State = null;
        return Task.CompletedTask;
    }
}

public class ServerModuleTests
{
    static readonly DateTime Now = new(2026, 11, 16, 10, 0, 0, DateTimeKind.Utc);

    static ServerRequest Req(string id, int version = ServerProtocol.Version, string session = "sess") =>
        new() { ProtocolVersion = version, SessionId = session, RequestId = id };

    static FakeStore StoreWithGem(long gem) =>
        new() { State = new ServerState { ActiveSessionId = "sess", Gem = gem } };

    static HandlerOutcome Spend10(ServerState s)
    {
        s.Gem -= 10;
        return HandlerOutcome.Ok(s);
    }

    [Test]
    public void GameData_EmbeddedLoads_HashMatchesFile()
    {
        var file = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../BunDauPeoServer/GameData.json"));

        Assert.That(GameDataSource.Json, Is.EqualTo(file));
        Assert.That(GameDataSource.Hash, Is.EqualTo(DataHash.Of(file)));
        Assert.That(GameDataSource.Data.Banners, Is.Not.Empty);
    }

    [Test]
    public void Bootstrap_VersionMissingOrOld_Throws_ClientTooOld()
    {
        foreach (var v in new[] { 0, 1 })
        {
            var store = new FakeStore();
            var ex = Assert.ThrowsAsync<ClientTooOldException>(() => ServerModule.BootstrapAsync(store, v, () => Now));
            Assert.That(ex!.Message, Does.StartWith(ServerProtocol.ClientTooOldTag));
            Assert.That(store.Saves, Is.EqualTo(0), "v=" + v);
        }
    }

    [Test]
    public async Task Bootstrap_NewGame_ThenKeepsStateWithNewSession()
    {
        var store = new FakeStore();

        var first = await ServerModule.BootstrapAsync(store, ServerProtocol.Version, () => Now);
        store.State!.Gem += 7;
        var second = await ServerModule.BootstrapAsync(store, ServerProtocol.Version, () => Now);

        Assert.That(first.State!.Gem, Is.EqualTo(GameDataSource.Data.NewGame.StartingGem));
        Assert.That(first.DataHash, Is.EqualTo(GameDataSource.Hash));
        Assert.That(second.State!.Gem, Is.EqualTo(GameDataSource.Data.NewGame.StartingGem + 7));
        Assert.That(second.SessionId, Is.Not.EqualTo(first.SessionId).And.Not.Empty);
        Assert.That(second.State.Revision, Is.EqualTo(first.State.Revision + 1));
        Assert.That(second.ServerUtcTicks, Is.EqualTo(Now.Ticks));
    }

    [Test]
    public async Task Execute_LockConflict_RetriesThenReplays()
    {
        // Lượt đầu ghi bị xung đột, nhưng giữa chừng lượt "cùng RequestId" của chính máy đã ghi xong: đọc lại thấy trùng, trả kết quả cũ.
        var store = StoreWithGem(100);
        var calls = 0;
        store.ConflictsToInject = 1;
        store.OnConflict = () =>
        {
            var landed = store.State!.Clone();
            landed.Gem -= 10;
            landed.Revision++;
            landed.LastRequestId = "r1";
            landed.LastResultJson = "{\"x\":1}";
            store.State = landed;
            store.Lock++;
        };

        var response = await ServerModule.Execute(store, Req("r1"), s => { calls++; return Spend10(s); }, () => Now);

        Assert.That(response.Code, Is.EqualTo((int)CommandCode.Ok));
        Assert.That(response.ResultJson, Is.EqualTo("{\"x\":1}"));
        Assert.That(store.State!.Gem, Is.EqualTo(90), "Gem trừ đúng một lần");
        Assert.That(store.Saves, Is.EqualTo(0), "lượt chạy lại không ghi nữa");
        Assert.That(calls, Is.EqualTo(1));
    }

    [Test]
    public async Task Execute_OneConflict_NoLandedWrite_RetriesAndSucceeds()
    {
        var store = StoreWithGem(100);
        store.ConflictsToInject = 1;

        var response = await ServerModule.Execute(store, Req("r1"), Spend10, () => Now);

        Assert.That(response.Code, Is.EqualTo((int)CommandCode.Ok));
        Assert.That(store.State!.Gem, Is.EqualTo(90));
        Assert.That(store.Saves, Is.EqualTo(1));
    }

    [Test]
    public void Execute_ThreeConflicts_Throws()
    {
        var store = StoreWithGem(100);
        store.ConflictsToInject = 3;

        Assert.ThrowsAsync<InvalidOperationException>(() => ServerModule.Execute(store, Req("r1"), Spend10, () => Now));
        Assert.That(store.State!.Gem, Is.EqualTo(100));
    }

    [Test]
    public async Task ResetPlayer_DeletesDefaultAndProtected_RecreateKeepsSession()
    {
        var store = StoreWithGem(5);
        store.State!.OwnedCharacterIds.Add("x");

        var response = await ServerModule.ResetAsync(store, ServerProtocol.Version, "sess", true, GameDataSource.Data, () => Now);

        Assert.That(store.DeleteAllCalls, Is.EqualTo(1));
        Assert.That(store.State!.ActiveSessionId, Is.EqualTo("sess"));
        Assert.That(store.State.Gem, Is.EqualTo(GameDataSource.Data.NewGame.StartingGem));
        Assert.That(store.State.OwnedCharacterIds, Is.EqualTo(GameDataSource.Data.NewGame.StarterCharacterIds));
        Assert.That(response.State!.ActiveSessionId, Is.EqualTo("sess"));
    }

    [Test]
    public async Task ResetPlayer_RecreateFalse_LeavesNoState()
    {
        var store = StoreWithGem(5);

        var response = await ServerModule.ResetAsync(store, ServerProtocol.Version, "sess", false, GameDataSource.Data, () => Now);

        Assert.That(store.DeleteAllCalls, Is.EqualTo(1));
        Assert.That(store.State, Is.Null);
        Assert.That(response.State, Is.Null);
        Assert.That(response.Code, Is.EqualTo((int)CommandCode.Ok));
    }

    [Test]
    public async Task ResetPlayer_OtherSession_RefusedWithoutDeleting()
    {
        var store = StoreWithGem(5);

        var response = await ServerModule.ResetAsync(store, ServerProtocol.Version, "other", true, GameDataSource.Data, () => Now);

        Assert.That(response.Code, Is.EqualTo((int)CommandCode.OtherDevice));
        Assert.That(store.DeleteAllCalls, Is.EqualTo(0));
        Assert.That(store.State!.Gem, Is.EqualTo(5));
    }

    [Test]
    public async Task ResetPlayer_NoStateYet_StillDeletes()
    {
        var store = new FakeStore();

        await ServerModule.ResetAsync(store, ServerProtocol.Version, "sess", true, GameDataSource.Data, () => Now);

        Assert.That(store.DeleteAllCalls, Is.EqualTo(1));
        Assert.That(store.State!.ActiveSessionId, Is.EqualTo("sess"));
    }

    [Test]
    public async Task DevAddGem_OutsideDevelopment_DevOnly()
    {
        foreach (var env in new string?[] { "production", null, "Development" })
        {
            var store = StoreWithGem(100);
            var response = await ServerModule.ExecuteDev(store, env, Req("r1"), Spend10, () => Now);

            Assert.That(response.Code, Is.EqualTo((int)CommandCode.DevOnly), env);
            Assert.That(store.State!.Gem, Is.EqualTo(100), env);
        }

        var dev = StoreWithGem(100);
        var ok = await ServerModule.ExecuteDev(dev, "development", Req("r1"), Spend10, () => Now);
        Assert.That(ok.Code, Is.EqualTo((int)CommandCode.Ok));
        Assert.That(dev.State!.Gem, Is.EqualTo(90));
    }

    [Test]
    public async Task ResetKeys_ListsEveryKey()
    {
        // Kho giả trả tối đa một khoá mỗi lần liệt kê, như khi Cloud Save chia trang.
        var keys = new List<string> { "save", "x" };
        var deleted = new List<string>();

        await CloudSaveStateStore.DeleteAllKeysAsync(
            () => Task.FromResult<IReadOnlyList<string>>(keys.Take(1).ToList()),
            key => { keys.Remove(key); deleted.Add(key); return Task.CompletedTask; });

        Assert.That(deleted, Is.EqualTo(new[] { "save", "x" }));
        Assert.That(keys, Is.Empty);
    }

    [Test]
    public void ServerState_NewtonsoftShape_MatchesJsonUtility()
    {
        // Chuỗi JsonUtility ghi sẵn (cùng state mẫu với ServerStateTests.Json_Shape...): hai phía phải cho đúng chuỗi này.
        var state = new ServerState
        {
            Revision = 2,
            Gem = 9_000_000_000,
            OwnedCharacterIds = { "a" },
            StarUps = { new BunDauPeo.Core.StarUpEntry { CharacterId = "a", Count = 1 } },
            GachaPity = { new BunDauPeo.Core.PityEntry { BannerId = "b", Pulls = 4 } },
            GachaHistory = { new BunDauPeo.Core.GachaHistoryEntry { Utc = 5, BannerId = "b", Count = 1, CharacterIds = new[] { "a" } } },
            Stamina = new BunDauPeo.Core.StaminaState { Current = 40, AnchorUtcTicks = 638_700_000_000_000_123 },
            ClearedStages = { "s1" },
            Missions = { DailyDay = 740_000, DailyWins = 2, DailyPulls = 1, DailyClaimed = { "d" }, FreePullDay = 739_999, NewbieClaimed = { "n" } },
            PendingTicket = "t",
            PendingStageId = "s2",
            ActiveSessionId = "sess",
            LastRequestId = "r",
            LastResultJson = "{}",
            ClaimedGiftIds = { "g" },
            StageStars = { new BunDauPeo.Core.StageStar { Id = "s1", Stars = 2 } },
            Coin = 500,
            Items = { new ItemCount("item_frag_a", 3) },
            PlayerExp = 7,
            CharacterLevels = { new BunDauPeo.Core.CharacterLevelEntry { CharacterId = "a", Level = 2, Exp = 3, Ascension = 1 } },
            RewardMails = { new RewardMail { Id = "m", SourceKey = "k", SourceArg = "1-1", CreatedUtcTicks = 9, Items = { new ItemCount("item_b", 3) }, Coin = 462, Dishes = { new ItemCount("dish_a", 6) } } },
            RestaurantCoinAnchorUtcTicks = 11,
            FurnitureBought = { new ItemCount("plant", 2) },
            PendingBattle = { Seed = 4_000_000_000, Team = { new ChessPlacement { CharacterId = "a", Cell = 3, Level = 2, StarUps = 1 } }, DataMark = "m" },
            LastResultCode = 4,
            RecentRequestIds = { "q" },
            Cafe = BunDauPeo.Tests.CafeTestData.SampleCafe(),
            TutorialsDone = { "intro" },
        };

        Assert.That(JsonConvert.SerializeObject(state), Is.EqualTo(ServerStateJsonSample.Expected));
        Assert.That(JsonConvert.DeserializeObject<ServerState>(ServerStateJsonSample.Expected)!.Stamina.AnchorUtcTicks,
            Is.EqualTo(638_700_000_000_000_123));
    }

    [Test]
    public void Missions_NewtonsoftRoundTrip_KeepsDaysAndLists()
    {
        var state = new ServerState { Missions = { DailyDay = 740_000, FreePullDay = 739_999, DailyClaimed = { "d" }, NewbieClaimed = { "n" } } };

        var back = JsonConvert.DeserializeObject<ServerState>(JsonConvert.SerializeObject(state))!;

        Assert.That(back.Missions.DailyDay, Is.EqualTo(740_000));
        Assert.That(back.Missions.FreePullDay, Is.EqualTo(739_999));
        Assert.That(back.Missions.DailyClaimed, Is.EqualTo(new[] { "d" }));
        Assert.That(back.Missions.NewbieClaimed, Is.EqualTo(new[] { "n" }));

        // State đợt 2 (không có Missions) mở bằng bản này: mặc định, không lỗi.
        var old = JsonConvert.DeserializeObject<ServerState>("{\"Version\":1,\"Gem\":5}")!;
        Assert.That(old.Missions, Is.Not.Null);
        Assert.That(old.Missions.DailyDay, Is.EqualTo(0));
        Assert.That(old.Missions.NewbieClaimed, Is.Empty);
    }

    [Test]
    public void Module_HasEndpointForEveryMissionCommand()
    {
        var names = typeof(ServerModule).GetMethods()
            .SelectMany(m => m.CustomAttributes.Where(a => a.AttributeType.Name == "CloudCodeFunctionAttribute"))
            .Select(a => (string?)a.ConstructorArguments[0].Value)
            .ToList();

        foreach (var expected in new[]
                 {
                     ServerProtocol.ClaimMission, ServerProtocol.ClaimAllMissions, ServerProtocol.GachaFreePull,
                     ServerProtocol.DevResetMissions, ServerProtocol.DevAddStamina,
                     ServerProtocol.ListGifts, ServerProtocol.ClaimGift, ServerProtocol.ClaimAllGifts,
                 })
            Assert.That(names, Does.Contain(expected));
        Assert.That(ServerProtocol.Version, Is.EqualTo(8));
        Assert.That(ServerProtocol.MinProtocolVersion, Is.EqualTo(8), "a client that levels up without potions is refused");
    }

    [Test]
    public async Task DevMissionCommands_OutsideDevelopment_DevOnly()
    {
        foreach (var env in new string?[] { "production", null })
        {
            var store = new FakeStore { State = new ServerState { ActiveSessionId = "sess", Missions = { DailyWins = 3 } } };

            var reset = await ServerModule.ExecuteDev(store, env, Req("r1"), s => ServerHandlers.DevResetMissions(s), () => Now);
            var stamina = await ServerModule.ExecuteDev(store, env, Req("r2"),
                s => ServerHandlers.DevAddStamina(s, GameDataSource.Data, ServerModule.NewContext(Now), 50), () => Now);

            Assert.That(reset.Code, Is.EqualTo((int)CommandCode.DevOnly), env);
            Assert.That(stamina.Code, Is.EqualTo((int)CommandCode.DevOnly), env);
            Assert.That(store.State!.Missions.DailyWins, Is.EqualTo(3), env);
        }
    }


    sealed class FakeGiftSource(Func<IReadOnlyList<GiftData>> load) : IGiftSource
    {
        public Task<IReadOnlyList<GiftData>> LoadAsync() => Task.FromResult(load());
    }

    static string GiftJson(string id, string start = "2026-11-01T00:00:00Z", string end = "2026-12-01T00:00:00Z", string type = "Gem") =>
        $"{{\"id\":\"{id}\",\"titleVi\":\"Qua\",\"titleEn\":\"Gift\",\"rewards\":[{{\"type\":\"{type}\",\"amount\":300}}],\"startUtc\":\"{start}\",\"endUtc\":\"{end}\"}}";

    [Test]
    public void Gifts_CorruptJson_ThrowsInsteadOfEmpty()
    {
        var source = new FakeGiftSource(() => GiftJsonParser.Parse("[{\"id\": oops"));
        Assert.ThrowsAsync<JsonReaderException>(() =>
            ServerModule.ListGiftsAsync(StoreWithGem(0), source, ServerProtocol.Version, "sess", "vi", () => Now));
        Assert.Throws<JsonException>(() => GiftJsonParser.Parse("{\"id\":\"not an array\"}"));
    }

    [Test]
    public async Task Gifts_ValidAndBroken_ListsOnlyValid()
    {
        var json = "[" + GiftJson("ok") + "," + GiftJson("BAD") + "," + GiftJson("badtype", type: "Diamond") + ","
            + GiftJson("later", start: "2026-12-05T00:00:00Z", end: "2026-12-09T00:00:00Z") + ",{\"id\":\"x\",\"rewards\":\"nope\"}]";
        var source = new FakeGiftSource(() => GiftJsonParser.Parse(json));

        var response = await ServerModule.ListGiftsAsync(StoreWithGem(0), source, ServerProtocol.Version, "sess", "vi", () => Now);

        Assert.That(response.Code, Is.EqualTo((int)CommandCode.Ok));
        var rows = JsonConvert.DeserializeObject<GiftListPayload>(response.ResultJson)!.Gifts;
        Assert.That(rows.Select(r => r.Id), Is.EqualTo(new[] { "ok" }));
    }

    [Test]
    public async Task ClaimGift_ThroughExecute_Once_ReplayStored_OtherSessionRefused()
    {
        var gifts = GiftJsonParser.Parse("[" + GiftJson("ok") + "]");
        var store = StoreWithGem(5);
        var ctx = ServerModule.NewContext(Now);
        Func<ServerState, HandlerOutcome> claim = s => ServerHandlers.ClaimGift(s, GameDataSource.Data, gifts, ctx, "ok");

        var first = await ServerModule.Execute(store, Req("r1"), claim, () => Now);
        var replay = await ServerModule.Execute(store, Req("r1"), claim, () => Now);
        var again = await ServerModule.Execute(store, Req("r2"), claim, () => Now);
        var other = await ServerModule.Execute(store, Req("r3", session: "other"), claim, () => Now);

        Assert.That(first.Code, Is.EqualTo((int)CommandCode.Ok));
        Assert.That(replay.ResultJson, Is.EqualTo(first.ResultJson));
        Assert.That(again.Code, Is.EqualTo((int)CommandCode.AlreadyClaimed));
        Assert.That(other.Code, Is.EqualTo((int)CommandCode.OtherDevice));
        Assert.That(store.State!.Gem, Is.EqualTo(305));
        Assert.That(store.Saves, Is.EqualTo(1));
    }
    [Test]
    public async Task ClaimMission_ThroughExecute_WritesOnce_ReplayReturnsStoredResult()
    {
        var data = new GameData();
        data.Missions.Add(new MissionData { Id = "m", Tab = 1, Counter = MissionRules.CounterClientFlag, Target = 1, RewardGem = 100 });
        var store = StoreWithGem(5);
        var ctx = ServerModule.NewContext(Now);

        var first = await ServerModule.Execute(store, Req("r1"),
            s => ServerHandlers.ClaimMission(s, data, ctx, "m", new List<string> { "m" }), () => Now);
        var replay = await ServerModule.Execute(store, Req("r1"),
            s => ServerHandlers.ClaimMission(s, data, ctx, "m", new List<string> { "m" }), () => Now);

        Assert.That(first.Code, Is.EqualTo((int)CommandCode.Ok));
        Assert.That(replay.Code, Is.EqualTo((int)CommandCode.Ok), "the same requestId is not AlreadyClaimed");
        Assert.That(replay.ResultJson, Is.EqualTo(first.ResultJson));
        Assert.That(store.State!.Gem, Is.EqualTo(105));
        Assert.That(store.Saves, Is.EqualTo(1));
    }

    [Test]
    public void GameData_Embedded_HasMissionsAndRewardCap()
    {
        Assert.That(GameDataSource.Data.Missions, Has.Count.EqualTo(13));
        Assert.That(GameDataSource.Data.Missions.First().Id, Is.EqualTo("daily_win_5"));
        Assert.That(GameDataSource.Data.Stamina.RewardCap, Is.EqualTo(999));
        Assert.That(GameDataSource.Data.Banners.Any(b => b.FreePullDaily), Is.True);
    }

    // Cloud Code gán tham số theo tên: đổi tên ở đây là máy đang chơi gửi vào chỗ trống. Tên phải khớp UgsGameServer.
    [Test]
    public void StageEndpoints_ParameterNames()
    {
        string[] Names(string method) => typeof(ServerModule).GetMethod(method)!.GetParameters().Skip(2).Select(p => p.Name!).ToArray();
        Assert.That(Names(nameof(ServerModule.EnterStage)), Is.EqualTo(new[] { "protocolVersion", "sessionId", "requestId", "stageId", "team", "dataMark" }));
        Assert.That(Names(nameof(ServerModule.CompleteStage)), Is.EqualTo(new[] { "protocolVersion", "sessionId", "requestId", "ticket", "moves" }));
        Assert.That(Names(nameof(ServerModule.SweepStage)), Is.EqualTo(new[] { "protocolVersion", "sessionId", "requestId", "stageId" }));
    }

    [Test]
    public void ReadsOldGameDataWithMaterial_IgnoresIt_ItemsEmpty()
    {
        var data = JsonConvert.DeserializeObject<GameData>(
            "{\"Stages\":[{\"Id\":\"s1\",\"FirstClear\":{\"Gem\":150,\"Material\":30,\"ExpPotion\":3},\"Repeat\":{\"Gem\":5}}]}")!;
        Assert.That(data.Stages[0].FirstClear.Gem, Is.EqualTo(150));
        Assert.That(data.Stages[0].FirstClear.Coin, Is.EqualTo(0));
        Assert.That(data.Stages[0].FirstClear.Items, Is.Empty);
        Assert.That(data.Stages[0].Repeat.Items, Is.Empty);
    }

    // ---- Item + Inventory (Task 5) ----

    [Test]
    public void Module_HasEndpointForEveryItemCommand()
    {
        var names = typeof(ServerModule).GetMethods()
            .SelectMany(m => m.CustomAttributes.Where(a => a.AttributeType.Name == "CloudCodeFunctionAttribute"))
            .Select(a => (string?)a.ConstructorArguments[0].Value)
            .ToList();

        foreach (var expected in new[]
                 {
                     ServerProtocol.LevelUpCharacter, ServerProtocol.AscendCharacter, ServerProtocol.TutorialPull, ServerProtocol.FinishTutorial, ServerProtocol.BuyFurniture, ServerProtocol.ClaimRewardMail,
                     ServerProtocol.ClaimAllRewardMails, ServerProtocol.ReportRestaurantCoin, ServerProtocol.DevAddCoin,
                     ServerProtocol.DevGrantItem,
                 })
            Assert.That(names, Does.Contain(expected));
    }

    [Test]
    public void GameData_Items_HasOneFragmentPerBannerCharacter()
    {
        var data = GameDataSource.Data;
        Assert.That(data.Items, Is.Not.Empty);
        Assert.That(data.IngredientCap, Is.GreaterThan(0));
        Assert.That(data.Leveling, Is.Not.Null);
        Assert.That(data.Leveling.CharacterLevelCaps, Is.EqualTo(new[] { 20, 30, 40 }));
        foreach (var id in data.Banners.SelectMany(b => b.CharacterIds).Distinct())
            Assert.That(data.Items.Count(i => i.Group == (int)ItemGroup.Fragment && i.CharacterId == id), Is.EqualTo(1), id);
    }

    [Test]
    public void ItemCommand_Protocol4_ClientTooOld()
    {
        var store = StoreWithGem(0);
        store.State!.Coin = 1000;
        Assert.ThrowsAsync<ClientTooOldException>(() =>
            ServerModule.Execute(store, Req("r1", version: 4), s => ServerHandlers.DevAddCoin(s, 5), () => Now));
        Assert.ThrowsAsync<ClientTooOldException>(() =>
            ServerModule.ExecuteDev(store, "development", Req("r2", version: 4), s => ServerHandlers.DevAddCoin(s, 5), () => Now));
        Assert.That(store.Saves, Is.EqualTo(0));
    }

    static GameData ItemData() => new()
    {
        Characters = { new CharacterData { Id = "a" } },
        Items =
        {
            new ItemData { Id = "item_a", Group = (int)ItemGroup.FarmIngredient },
            new ItemData { Id = "potion", Group = (int)ItemGroup.ExpPotion, ExpValue = 40 },
        },
        IngredientCap = 10,
        Leveling = new LevelingData { CharacterLevelCaps = { 20 }, ExpPerTargetLevel = 20, CoinPerExp = 5 },
        FurniturePrices = { new FurniturePriceData { Id = "f1", CoinCost = 300 } },
        RestaurantCoinPerMinuteCap = 60,
    };

    [Test]
    public async Task LevelUpAndBuyFurniture_ThroughExecute_SpendCoinOnce()
    {
        var data = ItemData();
        var store = StoreWithGem(0);
        store.State!.Coin = 1000;
        store.State.OwnedCharacterIds.Add("a");
        store.State.Items.Add(new ItemCount("potion", 2));
        var potions = new List<ItemCount> { new("potion", 1) };

        var level = await ServerModule.Execute(store, Req("r1"), s => ServerHandlers.LevelUpCharacter(s, data, "a", potions), () => Now);
        var replay = await ServerModule.Execute(store, Req("r1"), s => ServerHandlers.LevelUpCharacter(s, data, "a", potions), () => Now);
        var buy = await ServerModule.Execute(store, Req("r2"), s => ServerHandlers.BuyFurniture(s, data, "f1"), () => Now);

        Assert.That(level.Code, Is.EqualTo((int)CommandCode.Ok));
        Assert.That(replay.ResultJson, Is.EqualTo(level.ResultJson));
        Assert.That(buy.Code, Is.EqualTo((int)CommandCode.Ok));
        Assert.That(store.State!.Coin, Is.EqualTo(1000 - 200 - 300));
        Assert.That(InventoryRules.Count(store.State, "potion"), Is.EqualTo(1));
        Assert.That(store.Saves, Is.EqualTo(2));
    }

    [Test]
    public async Task TutorialPull_Twice_OneCharacter()
    {
        var data = ItemData();
        data.Banners.Add(new BannerData { Id = "b" });
        data.NewGame = new NewGameData { FirstPullBannerId = "b", FirstPullCharacterId = "a" };
        var store = StoreWithGem(100);
        Task<CommandResponse> Pull(string id) =>
            ServerModule.Execute(store, Req(id), s => ServerHandlers.TutorialPull(s, data, ServerModule.NewContext(Now)), () => Now);

        var first = await Pull("r1");
        var replay = await Pull("r1");
        var again = await Pull("r2");

        Assert.That(first.Code, Is.EqualTo((int)CommandCode.Ok));
        Assert.That(replay.ResultJson, Is.EqualTo(first.ResultJson));
        Assert.That(again.Code, Is.EqualTo((int)CommandCode.AlreadyClaimed));
        Assert.That(store.State!.OwnedCharacterIds, Is.EqualTo(new[] { "a" }));
        Assert.That(store.State.Gem, Is.EqualTo(100));
    }

    [Test]
    public async Task LevelUp_LockedAscend_Rejected()
    {
        var data = ItemData();
        data.Leveling.CharacterLevelCaps.Add(30);
        data.Leveling.Ascensions.Add(new AscensionData { ItemId = "item_a", Count = 1, Coin = 10 });
        data.Features.Add(new FeatureUnlockData { Id = FeatureRules.Ascend, StageId = "st_1_10" });
        var store = StoreWithGem(0);
        store.State!.Coin = 1000;
        store.State.OwnedCharacterIds.Add("a");
        store.State.CharacterLevels.Add(new() { CharacterId = "a", Level = 20 });
        store.State.Items.Add(new ItemCount("potion", 1));
        store.State.Items.Add(new ItemCount("item_a", 1));

        var level = await ServerModule.Execute(store, Req("r1"), s => ServerHandlers.LevelUpCharacter(s, data, "a", new() { new("potion", 1) }), () => Now);
        var locked = await ServerModule.Execute(store, Req("r2"), s => ServerHandlers.AscendCharacter(s, data, "a"), () => Now);
        Assert.That(level.Code, Is.EqualTo((int)CommandCode.MaxLevel));
        Assert.That(locked.Code, Is.EqualTo((int)CommandCode.Locked), "1-10 is not won yet");
        Assert.That(store.Saves, Is.EqualTo(0));

        store.State.ClearedStages.Add("st_1_10");
        var open = await ServerModule.Execute(store, Req("r3"), s => ServerHandlers.AscendCharacter(s, data, "a"), () => Now);
        Assert.That(open.Code, Is.EqualTo((int)CommandCode.Ok));
        Assert.That(store.State!.CharacterLevels[0].Ascension, Is.EqualTo(1));
    }

    [Test]
    public void OldProtocol7_ClientTooOld()
    {
        var store = StoreWithGem(0);
        Assert.ThrowsAsync<ClientTooOldException>(() => ServerModule.BootstrapAsync(store, 7, () => Now));
        Assert.ThrowsAsync<ClientTooOldException>(() => ServerModule.Execute(store, Req("r1", version: 7), Spend10, () => Now));
        Assert.That(store.Saves, Is.EqualTo(0));
    }

    [Test]
    public async Task ClaimRewardMail_ThroughExecute_StoresAndDeletesMail()
    {
        var data = ItemData();
        var store = StoreWithGem(0);
        store.State!.RewardMails.Add(new RewardMail { Id = "m1", Items = { new ItemCount("item_a", 4) } });

        var r = await ServerModule.Execute(store, Req("r1"), s => ServerHandlers.ClaimRewardMail(s, data, "m1"), () => Now);
        var all = await ServerModule.Execute(store, Req("r2"), s => ServerHandlers.ClaimAllRewardMails(s, data), () => Now);

        Assert.That(r.Code, Is.EqualTo((int)CommandCode.Ok));
        Assert.That(all.Code, Is.EqualTo((int)CommandCode.NothingToClaim));
        Assert.That(InventoryRules.Count(store.State!, "item_a"), Is.EqualTo(4));
        Assert.That(store.State.RewardMails, Is.Empty);
    }

    [Test]
    public async Task ReportRestaurantCoin_ThroughExecute_CappedByElapsedTime()
    {
        var data = ItemData();
        var store = StoreWithGem(0);
        store.State!.RestaurantCoinAnchorUtcTicks = Now.AddMinutes(-2).Ticks;
        var ctx = ServerModule.NewContext(Now);

        var r = await ServerModule.Execute(store, Req("r1"), s => ServerHandlers.ReportRestaurantCoin(s, data, ctx, 1000), () => Now);

        Assert.That(r.Code, Is.EqualTo((int)CommandCode.Ok));
        Assert.That(JsonConvert.DeserializeObject<ReportRestaurantCoinPayload>(r.ResultJson)!.Accepted, Is.EqualTo(120));
        Assert.That(store.State!.Coin, Is.EqualTo(120));
        Assert.That(store.State.RestaurantCoinAnchorUtcTicks, Is.EqualTo(Now.Ticks));
    }

    [Test]
    public async Task DevItemCommands_OnlyInDevelopment()
    {
        var data = ItemData();
        foreach (var env in new string?[] { "production", null })
        {
            var store = StoreWithGem(0);
            var coin = await ServerModule.ExecuteDev(store, env, Req("r1"), s => ServerHandlers.DevAddCoin(s, 50), () => Now);
            var item = await ServerModule.ExecuteDev(store, env, Req("r2"),
                s => ServerHandlers.DevGrantItem(s, data, ServerModule.NewContext(Now), "item_a", 2), () => Now);
            Assert.That(coin.Code, Is.EqualTo((int)CommandCode.DevOnly), env);
            Assert.That(item.Code, Is.EqualTo((int)CommandCode.DevOnly), env);
            Assert.That(store.Saves, Is.EqualTo(0), env);
        }

        var dev = StoreWithGem(0);
        var ok = await ServerModule.ExecuteDev(dev, "development", Req("r1"),
            s => ServerHandlers.DevGrantItem(s, data, ServerModule.NewContext(Now), "item_a", 2), () => Now);
        Assert.That(ok.Code, Is.EqualTo((int)CommandCode.Ok));
        Assert.That(InventoryRules.Count(dev.State!, "item_a"), Is.EqualTo(2));
    }
}

// Giá trị này cũng nằm trong Assets/_Project/Tests/ServerStateTests.cs (Json_Shape_MatchesNewtonsoftSample): đổi một nơi phải đổi cả hai.
public static class ServerStateJsonSample
{
    public const string Expected =
        "{\"Version\":2,\"Revision\":2,\"Gem\":9000000000,\"OwnedCharacterIds\":[\"a\"],"
        + "\"StarUps\":[{\"CharacterId\":\"a\",\"Count\":1}],"
        + "\"GachaPity\":[{\"BannerId\":\"b\",\"Pulls\":4}],"
        + "\"GachaHistory\":[{\"Utc\":5,\"BannerId\":\"b\",\"Count\":1,\"CharacterIds\":[\"a\"]}],"
        + "\"Stamina\":{\"Current\":40,\"AnchorUtcTicks\":638700000000000123},\"ClearedStages\":[\"s1\"],"
        + "\"Missions\":{\"DailyDay\":740000,\"DailyWins\":2,\"DailyPulls\":1,\"DailyClaimed\":[\"d\"],\"FreePullDay\":739999,\"NewbieClaimed\":[\"n\"]},"
        + "\"PendingTicket\":\"t\",\"PendingStageId\":\"s2\",\"ActiveSessionId\":\"sess\",\"LastRequestId\":\"r\",\"LastResultJson\":\"{}\",\"ClaimedGiftIds\":[\"g\"],"
        + "\"StageStars\":[{\"Id\":\"s1\",\"Stars\":2}],\"Coin\":500,\"Items\":[{\"Id\":\"item_frag_a\",\"Count\":3}],\"PlayerExp\":7,"
        + "\"CharacterLevels\":[{\"CharacterId\":\"a\",\"Level\":2,\"Exp\":3,\"Ascension\":1}],"
        + "\"RewardMails\":[{\"Id\":\"m\",\"SourceKey\":\"k\",\"SourceArg\":\"1-1\",\"CreatedUtcTicks\":9,\"Items\":[{\"Id\":\"item_b\",\"Count\":3}],\"Coin\":462,\"Dishes\":[{\"Id\":\"dish_a\",\"Count\":6}]}],"
        + "\"RestaurantCoinAnchorUtcTicks\":11,\"FurnitureBought\":[{\"Id\":\"plant\",\"Count\":2}],"
        + "\"PendingBattle\":{\"Seed\":4000000000,\"Team\":[{\"CharacterId\":\"a\",\"Cell\":3,\"Level\":2,\"StarUps\":1}],\"DataMark\":\"m\"},\"LastResultCode\":4,\"RecentRequestIds\":[\"q\"],\"Cafe\":" + BunDauPeo.Tests.CafeTestData.SampleCafeJson + ",\"TutorialsDone\":[\"intro\"]}";
}
