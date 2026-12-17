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
            Fragments = { new BunDauPeo.Core.FragmentCount { CharacterId = "a", Count = 3 } },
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
        Assert.That(ServerProtocol.Version, Is.EqualTo(4));
        Assert.That(ServerProtocol.MinProtocolVersion, Is.EqualTo(3), "the phase-2 client is refused so it cannot overwrite level data");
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
        Func<ServerState, HandlerOutcome> claim = s => ServerHandlers.ClaimGift(s, gifts, ctx, "ok");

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

    // Máy bản 3 gọi CompleteStage không có "stars": tham số phải tuỳ chọn, mặc định 0 (server nâng thắng lên 1 sao).
    [Test]
    public void CompleteStage_StarsOptional_DefaultsToZero()
    {
        var stars = typeof(ServerModule).GetMethod(nameof(ServerModule.CompleteStage))!.GetParameters().Single(p => p.Name == "stars");
        Assert.That(stars.ParameterType, Is.EqualTo(typeof(int)));
        Assert.That(stars.IsOptional, Is.True);
        Assert.That(stars.DefaultValue, Is.EqualTo(0));
    }

    [Test]
    public void ReadsGameDataWithoutExpPotionField_DefaultsToZero()
    {
        var data = JsonConvert.DeserializeObject<GameData>(
            "{\"Stages\":[{\"Id\":\"s1\",\"FirstClear\":{\"Gem\":150,\"Material\":30},\"Repeat\":{\"Gem\":5}}]}")!;
        Assert.That(data.Stages[0].FirstClear.Material, Is.EqualTo(30));
        Assert.That(data.Stages[0].FirstClear.ExpPotion, Is.EqualTo(0));
        Assert.That(data.Stages[0].Repeat.ExpPotion, Is.EqualTo(0));
    }
}

// Giá trị này cũng nằm trong Assets/_Project/Tests/ServerStateTests.cs (Json_Shape_MatchesNewtonsoftSample): đổi một nơi phải đổi cả hai.
public static class ServerStateJsonSample
{
    public const string Expected =
        "{\"Version\":1,\"Revision\":2,\"Gem\":9000000000,\"OwnedCharacterIds\":[\"a\"],"
        + "\"Fragments\":[{\"CharacterId\":\"a\",\"Count\":3}],\"StarUps\":[{\"CharacterId\":\"a\",\"Count\":1}],"
        + "\"GachaPity\":[{\"BannerId\":\"b\",\"Pulls\":4}],"
        + "\"GachaHistory\":[{\"Utc\":5,\"BannerId\":\"b\",\"Count\":1,\"CharacterIds\":[\"a\"]}],"
        + "\"Stamina\":{\"Current\":40,\"AnchorUtcTicks\":638700000000000123},\"ClearedStages\":[\"s1\"],"
        + "\"Missions\":{\"DailyDay\":740000,\"DailyWins\":2,\"DailyPulls\":1,\"DailyClaimed\":[\"d\"],\"FreePullDay\":739999,\"NewbieClaimed\":[\"n\"]},"
        + "\"PendingTicket\":\"t\",\"PendingStageId\":\"s2\",\"ActiveSessionId\":\"sess\",\"LastRequestId\":\"r\",\"LastResultJson\":\"{}\",\"ClaimedGiftIds\":[\"g\"],"
        + "\"StageStars\":[{\"Id\":\"s1\",\"Stars\":2}]}";
}
