using System.Diagnostics;
using BunDauPeo.Rules;
using BunDauPeo.Tests;

namespace BunDauPeoServer.Tests;

// Trận cờ chạy trên .NET của server phải ra đúng kết quả như trong Unity (spec Trận cờ 5.4, 11).
public class ChessParityTests
{
    // Cùng hằng số với ChessReplayTests.ChessParity_200Games_ChecksumMatches trong Unity.
    [Test]
    public void ChessParity_200Games_ChecksumMatches() =>
        Assert.That(ChessTestData.ParityChecksum(), Is.EqualTo(ChessTestData.ParityExpected), ChessTestData.ParityHelp);

    // Auto chạy trên máy người chơi, nhưng nước nó chọn phải giống nhau trên mọi nền tảng .NET.
    [Test]
    public void HardParity_10Games_ChecksumMatches() =>
        Assert.That(ChessTestData.HardParityChecksum(), Is.EqualTo(ChessTestData.HardParityExpected), ChessTestData.HardParityHelp);

    [Test]
    public void Replay_RecordedGame_MatchesClient()
    {
        var data = ChessTestData.Data();
        var game = ChessTestData.Play(data, 1, (int)ChessAiLevel.Normal, (int)ChessAiLevel.Easy);
        var result = ChessReplay.Run(data, game.Stage, game.Team, game.Seed, game.PlayerMoves);
        Assert.That((result.Checksum, result.TurnsUsed), Is.EqualTo((game.Final.Checksum(), game.Final.TurnsUsed)));
    }

    // Trận nặng nhất: 50 lượt, 5 quân gặp 8 quân, máu ×20 nên gần như không ai chết. Chỉ ghi thời gian, không đặt ngưỡng (máy chạy test nhanh chậm khác nhau).
    [Test]
    public void Replay_LongestGame_ReportsTime()
    {
        var data = ChessTestData.Data();
        foreach (var c in data.Characters) c.Hp *= 20;
        var stage = new StageData { AiLevel = (int)ChessAiLevel.Normal };
        var enemies = new[]
        {
            ChessClass.King, ChessClass.Queen, ChessClass.Rook, ChessClass.Rook, ChessClass.Bishop, ChessClass.Bishop, ChessClass.Knight, ChessClass.Knight,
        };
        for (var i = 0; i < enemies.Length; i++) stage.Enemies.Add(ChessTestData.Enemy(enemies[i], i % 6, 5 - i / 6));
        foreach (var e in stage.Enemies) e.Hp *= 20;   // số địch gõ ở màn, không theo máu nhân vật
        var team = new[]
        {
            ChessTestData.Place(ChessClass.King, 3, 0), ChessTestData.Place(ChessClass.Queen, 2, 0), ChessTestData.Place(ChessClass.Rook, 0, 0),
            ChessTestData.Place(ChessClass.Bishop, 4, 0), ChessTestData.Place(ChessClass.Knight, 1, 0),
        };

        var s = ChessRules.Create(data, stage, team, 1);
        var moves = new List<ChessMove>();
        while (s.Result == (int)ChessResult.None)
        {
            var move = ChessAi.Choose(data, s, (int)ChessAiLevel.Normal);
            if (s.Side == (int)ChessSide.Player) moves.Add(move);
            ChessRules.Apply(data, s, move, null);
        }
        Assert.That((s.Result, s.TurnsUsed), Is.EqualTo(((int)ChessResult.Lost, 50)), "mẫu đo phải là trận đủ 50 lượt");

        var times = new List<double>();
        for (var i = 0; i < 20; i++)
        {
            var watch = Stopwatch.StartNew();
            Assert.That(ChessReplay.Run(data, stage, team, 1, moves).Checksum, Is.EqualTo(s.Checksum()));
            times.Add(watch.Elapsed.TotalMilliseconds);
        }
        var first = times[0];
        times.Sort();
        TestContext.Out.WriteLine($"Chơi lại 50 lượt, {s.Pieces.Count} quân còn sống lúc cuối: giữa {times[10]:F1} ms, chậm nhất {times[^1]:F1} ms, lần đầu {first:F1} ms");
    }
}
