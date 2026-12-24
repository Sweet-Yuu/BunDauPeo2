using BunDauPeo.Core;
using BunDauPeo.Rules;
using BunDauPeo.Tests;
using Newtonsoft.Json;

namespace BunDauPeoServer.Tests;

// Vào trận, chơi lại, quét trên đường chạy thật của module (kho giả, JSON Newtonsoft); ca chi tiết ở HandlerStageTests trong Unity.
public class StageCommandTests
{
    static readonly DateTime Now = new(2026, 12, 24, 10, 0, 0, DateTimeKind.Utc);

    static GameData Data()
    {
        var data = ChessTestData.Data();
        data.Stamina = new StaminaData { Max = 100, RegenSeconds = 300 };
        data.Items.Add(new ItemData { Id = ServerHandlers.SweepTicketId, Group = (int)ItemGroup.SweepTicket });
        var stage = ChessTestData.EasyStage("s1");
        stage.StaminaCost = 10;
        stage.Repeat = new RewardData { Gem = 10 };
        stage.FirstClear = new RewardData { Gem = 100, Items = { new ItemCount(ServerHandlers.SweepTicketId, 1) } };
        data.Stages.Add(stage);
        return data;
    }

    static FakeStore Store(GameData data) => new()
    {
        State = new ServerState
        {
            ActiveSessionId = "sess", OwnedCharacterIds = { "king", "queen", "knight" }, Stamina = new StaminaState { Current = 100, AnchorUtcTicks = Now.Ticks },
        },
    };

    static Task<CommandResponse> Send(FakeStore store, string id, Func<ServerState, ServerContext, HandlerOutcome> handler) =>
        ServerModule.Execute(store, new ServerRequest { ProtocolVersion = ServerProtocol.Version, SessionId = "sess", RequestId = id },
            s => handler(s, ServerModule.NewContext(Now)), () => Now);

    static Task<CommandResponse> Enter(FakeStore store, GameData data, string id = "enter", string? mark = null) =>
        Send(store, id, (s, c) => ServerHandlers.EnterStage(s, data, c, "s1", ChessTestData.Team(), mark ?? ChessReplay.DataMark(data)));

    // Máy dựng trận từ kết quả vào màn (qua JSON) rồi gửi nước đi (qua JSON), như khi chạy thật.
    static List<ChessMove> Play(GameData data, CommandResponse entered)
    {
        var payload = JsonConvert.DeserializeObject<EnterStagePayload>(entered.ResultJson)!;
        var game = ChessTestData.PlayOut(data, data.Stages[0], payload.Team, payload.Seed);
        Assert.That(game.Final.Result, Is.EqualTo((int)ChessResult.Won), "setup");
        return JsonConvert.DeserializeObject<List<ChessMove>>(JsonConvert.SerializeObject(game.PlayerMoves))!;
    }

    [Test]
    public async Task Enter_BadMarkOrFormation_NothingWritten()
    {
        var data = Data();
        var store = Store(data);
        Assert.That((await Enter(store, data, mark: "old")).Code, Is.EqualTo((int)CommandCode.DataMismatch));
        var alone = await Send(store, "r", (s, c) =>
            ServerHandlers.EnterStage(s, data, c, "s1", ChessTestData.Team().GetRange(0, 1), ChessReplay.DataMark(data)));
        Assert.That(alone.Code, Is.EqualTo((int)CommandCode.BadFormation));
        Assert.That((store.Saves, store.State!.Stamina.Current), Is.EqualTo((0, 100)));
    }

    [Test]
    public async Task Complete_Won_RewardOnce_SamePayloadOnRetry()
    {
        var data = Data();
        var store = Store(data);
        var moves = Play(data, await Enter(store, data));
        var ticket = store.State!.PendingTicket;
        Task<CommandResponse> Complete() => Send(store, "win", (s, c) => ServerHandlers.CompleteStage(s, data, c, ticket, moves));

        var first = await Complete();
        var retry = await Complete();

        Assert.That(first.Code, Is.EqualTo((int)CommandCode.Ok));
        Assert.That((retry.Code, retry.ResultJson), Is.EqualTo((first.Code, first.ResultJson)));
        Assert.That((store.State!.Gem, InventoryRules.Count(store.State, ServerHandlers.SweepTicketId)), Is.EqualTo((110L, 1L)));
        Assert.That(store.State.ClearedStages, Is.EqualTo(new[] { "s1" }));
    }

    [Test]
    public async Task Complete_Cheated_RejectedAndTicketGone()
    {
        var data = Data();
        var store = Store(data);
        var moves = Play(data, await Enter(store, data));
        var ticket = store.State!.PendingTicket;

        var cheat = await Send(store, "r1", (s, c) => ServerHandlers.CompleteStage(s, data, c, ticket, new List<ChessMove>()));
        Assert.That(cheat.Code, Is.EqualTo((int)CommandCode.BattleRejected));
        var retry = await Send(store, "r1", (s, c) => ServerHandlers.CompleteStage(s, data, c, ticket, moves));
        Assert.That(retry.Code, Is.EqualTo((int)CommandCode.BattleRejected), "the same request keeps its answer");
        var again = await Send(store, "r2", (s, c) => ServerHandlers.CompleteStage(s, data, c, ticket, moves));
        Assert.That(again.Code, Is.EqualTo((int)CommandCode.TicketMismatch));
        Assert.That((store.State!.Gem, store.State.ClearedStages.Count, store.State.PendingTicket), Is.EqualTo((0L, 0, "")));
    }

    [Test]
    public async Task Complete_DataDeployedMidBattle_StaminaBack()
    {
        var data = Data();
        var store = Store(data);
        var moves = Play(data, await Enter(store, data));
        Assert.That(store.State!.Stamina.Current, Is.EqualTo(90), "setup: paid");
        var deployed = Data();
        deployed.Stages[0].Enemies[0].Level = 5000;

        var r = await Send(store, "r1", (s, c) => ServerHandlers.CompleteStage(s, deployed, c, s.PendingTicket, moves));

        Assert.That(r.Code, Is.EqualTo((int)CommandCode.BattleOutdated));
        Assert.That((store.State!.Stamina.Current, store.State.Gem, store.State.PendingTicket), Is.EqualTo((100, 0L, "")));
    }

    [Test]
    public async Task Sweep_TakesTicketAndStamina_LateCopyNotRunAgain()
    {
        var data = Data();
        var store = Store(data);
        store.State!.ClearedStages.Add("s1");
        Task<CommandResponse> Sweep(string id) => Send(store, id, (s, c) => ServerHandlers.SweepStage(s, data, c, "s1"));
        Assert.That((await Sweep("r0")).Code, Is.EqualTo((int)CommandCode.NotEnoughTickets));

        store.State!.Items.Add(new ItemCount(ServerHandlers.SweepTicketId, 5));
        await Sweep("a");
        await Sweep("b");
        var late = await Sweep("a");

        Assert.That(late.Code, Is.EqualTo((int)CommandCode.AlreadyDone));
        Assert.That((store.State!.Gem, store.State.Stamina.Current, InventoryRules.Count(store.State, ServerHandlers.SweepTicketId)), Is.EqualTo((20L, 80, 3L)));
    }

    [Test]
    public async Task Reset_KeepsOldRequestIds_LateCommandRefused()
    {
        var data = Data();
        var store = Store(data);
        await Enter(store, data, "a");
        await Enter(store, data, "b");

        await ServerModule.ResetAsync(store, ServerProtocol.Version, "sess", true, data, () => Now);

        Assert.That((await Enter(store, data, "a")).Code, Is.EqualTo((int)CommandCode.AlreadyDone));
        Assert.That((await Enter(store, data, "b")).Code, Is.EqualTo((int)CommandCode.AlreadyDone));
        Assert.That(store.State!.PendingTicket, Is.EqualTo(""));
    }
}
