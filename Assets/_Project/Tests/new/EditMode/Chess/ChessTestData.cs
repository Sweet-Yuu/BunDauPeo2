#nullable disable
using System.Collections.Generic;
using BunDauPeo.Rules;

namespace BunDauPeo.Tests
{
    // Dữ liệu trận cờ mẫu. Không dùng Unity hay NUnit: BunDauPeoServer.Tests biên dịch chung file này.
    public static class ChessTestData
    {
        private const string Letters = ".KQRBNP";

        public static GameData Data()
        {
            var data = new GameData
            {
                Chess = new ChessRulesData
                {
                    TurnLimit = 50, CritPercent = 150, UltimateStartCooldown = 2, SlotLimit = 6, PercentPerLevel = 2, PercentPerStar = 10,
                    Classes = new List<ChessClassData>
                    {
                        Class(ChessClass.King, 1, 1), Class(ChessClass.Queen, 2, 1), Class(ChessClass.Rook, 1, 0),
                        Class(ChessClass.Bishop, 1, 0), Class(ChessClass.Knight, 1, 0), Class(ChessClass.Pawn, 1, 0),
                    },
                },
            };
            // Bảng chiêu spec 3.2, thứ tự trong mỗi nhân vật: 3 Kĩ năng rồi Ulti.
            data.Characters.Add(Character(ChessClass.King, 300, 15, 0,
                Skill("rally", 3, ChessTarget.Ally, ChessRange.Any, 2, ChessArea.Single, Ally(ChessEffectKind.AttackPercent, 150, 2)),
                Skill("fortress", 4, ChessTarget.Around, ChessRange.Any, 0, ChessArea.Square3, Ally(ChessEffectKind.TakenPercent, 60, 2)),
                Dash("step_back", 3, ChessClass.Knight, 0),
                Skill("command", 6, ChessTarget.AllyOther, ChessRange.Any, 0, ChessArea.Single, Ally(ChessEffectKind.ReduceCooldown, 3))));
            data.Characters.Add(Character(ChessClass.Queen, 150, 40, 20,
                Skill("pierce", 3, ChessTarget.Enemy, ChessRange.Line, 3, ChessArea.Single, Foe(ChessEffectKind.Damage, 60)),
                Skill("momentum", 4, ChessTarget.Self, ChessRange.Any, 0, ChessArea.Single, Ally(ChessEffectKind.AttackPercent, 150, 2)),
                Skill("double_dash", 4, ChessTarget.Move, ChessRange.Any, 0, ChessArea.Single, Foe(ChessEffectKind.DoubleMove, 0)),
                Skill("blade_storm", 7, ChessTarget.Cell, ChessRange.Any, 3, ChessArea.Cross, Foe(ChessEffectKind.Damage, 90))));
            data.Characters.Add(Character(ChessClass.Rook, 170, 29, 8,
                Skill("shelter", 4, ChessTarget.Ally, ChessRange.SameRowColumn, 0, ChessArea.Single, Ally(ChessEffectKind.TakenPercent, 50, 2)),
                Skill("ram", 5, ChessTarget.Enemy, ChessRange.Any, 1, ChessArea.Single, Foe(ChessEffectKind.Damage, 50), Foe(ChessEffectKind.Stun, 0, 1)),
                Dash("diagonal_glide", 3, ChessClass.Bishop, 2),
                Skill("sweep", 7, ChessTarget.Around, ChessRange.Any, 0, ChessArea.RowColumn, Foe(ChessEffectKind.Damage, 60))));
            data.Characters.Add(Character(ChessClass.Bishop, 100, 25, 12,
                Skill("mend", 4, ChessTarget.Ally, ChessRange.Any, 2, ChessArea.Single, Ally(ChessEffectKind.Heal, 15)),
                Skill("curse", 4, ChessTarget.Enemy, ChessRange.Diagonal, 4, ChessArea.Single, Foe(ChessEffectKind.TakenPercent, 150, 2)),
                Dash("straight_glide", 3, ChessClass.Rook, 2),
                Skill("smite", 7, ChessTarget.Cell, ChessRange.Any, 4, ChessArea.Square3, Ally(ChessEffectKind.Heal, 40))));
            data.Characters.Add(Character(ChessClass.Knight, 118, 33, 25,
                Skill("stomp", 3, ChessTarget.Enemy, ChessRange.Any, 1, ChessArea.Single, Foe(ChessEffectKind.Damage, 80)),
                Skill("stalk", 4, ChessTarget.Self, ChessRange.Any, 0, ChessArea.Single, Ally(ChessEffectKind.CritBonus, 50, 2)),
                Dash("knight_dash", 3, ChessClass.Rook, 3, true),
                Skill("final_pounce", 7, ChessTarget.Enemy, ChessRange.KnightJump, 0, ChessArea.Single,
                    Foe(ChessEffectKind.Damage, 150), Foe(ChessEffectKind.ExtraMoveOnKill, 0))));
            data.Characters.Add(Character(ChessClass.Pawn, 70, 18, 10,
                Skill("guard", 4, ChessTarget.Self, ChessRange.Any, 0, ChessArea.Single, Ally(ChessEffectKind.TakenPercent, 50, 2)),
                Skill("jab", 3, ChessTarget.Enemy, ChessRange.Any, 1, ChessArea.Single, Foe(ChessEffectKind.Damage, 90)),
                Dash("side_step", 3, ChessClass.King, 1),
                Skill("never_give_up", 6, ChessTarget.Self, ChessRange.Any, 0, ChessArea.Single,
                    Ally(ChessEffectKind.Heal, 50), Ally(ChessEffectKind.TakenPercent, 40, 2))));
            data.Characters[5].Promotion = new ChessPromotionData
            {
                Class = (int)ChessClass.Queen, HpPercent = 150, AttackPercent = 150, HealPercent = 50,
                Ultimate = Skill("crowned_wrath", 3, ChessTarget.Around, ChessRange.Any, 0, ChessArea.RowColumnDiagonals, Foe(ChessEffectKind.Damage, 80)),
            };
            return data;
        }

        public static string Id(ChessClass c) => c.ToString().ToLowerInvariant();

        public static ChessPlacement Place(ChessClass c, int column, int row, int level = 1, int starUps = 0) =>
            new ChessPlacement { CharacterId = Id(c), Cell = ChessBoard.Cell(column, row), Level = level, StarUps = starUps };

        // Số của địch gõ thẳng ở màn (spec 3.1). Mặc định: số gốc của nhân vật thêm 2% mỗi cấp, để các trận mẫu giữ nguyên số liệu.
        public static ChessEnemyData Enemy(ChessClass c, int column, int row, int level = 1)
        {
            var percent = 100 + 2 * (level - 1);
            var character = Base.Characters.Find(x => x.Id == Id(c));
            int Grow(int value) => (int)(((long)value * percent + 50) / 100);
            return EnemyWith(c, column, row, level, Grow(character.Hp), Grow(character.Attack), character.CritPercent);
        }

        public static ChessEnemyData EnemyWith(ChessClass c, int column, int row, int level, int hp, int attack, int crit) =>
            new ChessEnemyData { CharacterId = Id(c), Column = column, Row = row, Level = level, Hp = hp, Attack = attack, CritPercent = crit };

        private static readonly GameData Base = Data();

        // 6 hàng cách nhau bằng '/', hàng 5 (phía địch) viết trước như nhìn trên màn. Hoa = mình, thường = địch.
        // Mọi chiêu sẵn sàng và không chí mạng, để test nào cần thì tự đổi. Id tăng theo ô, bắt đầu từ 1.
        public static ChessState Board(GameData data, string rows)
        {
            var lines = rows.Split('/');
            var s = new ChessState { Random = 1, NoCrit = true };
            for (var cell = 0; cell < ChessBoard.Cells; cell++)
            {
                var letter = lines[5 - ChessBoard.Row(cell)][ChessBoard.Column(cell)];
                if (letter == '.') continue;
                var c = data.Characters[Letters.IndexOf(char.ToUpperInvariant(letter)) - 1];
                s.Pieces.Add(new ChessPiece
                {
                    Id = s.Pieces.Count + 1, Class = c.ChessClass, Side = (int)(char.IsUpper(letter) ? ChessSide.Player : ChessSide.Enemy),
                    Cell = cell, Hp = c.Hp, MaxHp = c.Hp, Attack = c.Attack, Crit = c.CritPercent, CharacterId = c.Id, Cooldowns = new int[4],
                });
            }
            return s;
        }

        // Quân đầu tiên theo Id khớp chữ; null nếu đã chết.
        public static ChessPiece Find(ChessState s, char letter) =>
            s.Pieces.Find(p => p.Class == Letters.IndexOf(char.ToUpperInvariant(letter)) && p.Side == (int)(char.IsUpper(letter) ? ChessSide.Player : ChessSide.Enemy));

        // ---- Trận tự đánh ----

        public class Game
        {
            public uint Seed;
            public StageData Stage;
            public List<ChessPlacement> Team;
            public List<ChessMove> PlayerMoves = new List<ChessMove>();
            public ChessState Final;
        }

        private const int ParityGames = 200;
        public const uint ParityExpected = 955987618;
        public const string ParityHelp = "Luật, AI hoặc dữ liệu mẫu đã đổi. Nếu cố ý: sửa ChessTestData.ParityExpected, tăng ChessReplay.RulesVersion nếu đổi luật hoặc AI, rồi chạy cả EditMode lẫn dotnet test.";

        // 200 ván, bên mình AI Vừa, địch xen kẽ Dễ và Vừa (AI Dễ có nhánh nhiễu riêng); gộp trạng thái cuối mọi ván thành một số.
        public static uint ParityChecksum()
        {
            var data = Data();
            uint sum = 0;
            for (uint seed = 1; seed <= ParityGames; seed++)
                sum = unchecked(sum * 31 + Play(data, seed, (int)ChessAiLevel.Normal, (int)(seed % 2 == 0 ? ChessAiLevel.Easy : ChessAiLevel.Normal)).Final.Checksum());
            return sum;
        }

        public const uint HardParityExpected = 2298959940;
        public const string HardParityHelp = "AI Khó (nút Auto) chọn nước khác trước. Nếu cố ý: sửa ChessTestData.HardParityExpected rồi chạy cả EditMode lẫn dotnet test. Không cần tăng RulesVersion: server không tính lại nước của Auto.";

        // 10 ván Auto (Khó) gặp địch Vừa: máy nào cũng phải chọn cùng một nước.
        public static uint HardParityChecksum()
        {
            var data = Data();
            uint sum = 0;
            for (uint seed = 1; seed <= 10; seed++)
                sum = unchecked(sum * 31 + Play(data, seed, (int)ChessAiLevel.Hard, (int)ChessAiLevel.Normal).Final.Checksum());
            return sum;
        }

        // Người chơi do AI cầm; địch luôn do AI mức enemyLevel cầm, đúng như ChessReplay sẽ làm.
        public static Game Play(GameData data, uint seed, int playerLevel, int enemyLevel)
        {
            var game = Setup(seed);
            game.Stage.AiLevel = enemyLevel;
            return PlayOut(data, game, playerLevel);
        }

        // Trận vừa vào từ server (PendingBattle hoặc EnterStagePayload): PlayerMoves là thứ máy sẽ gửi ở CompleteStage.
        public static Game PlayOut(GameData data, StageData stage, List<ChessPlacement> team, uint seed) =>
            PlayOut(data, new Game { Seed = seed, Stage = stage, Team = team }, (int)ChessAiLevel.Normal);

        // Màn chắc thắng: địch chỉ có một Vua cấp 1, đội của Team() gặp nó.
        public static StageData EasyStage(string id) => new StageData { Id = id, Enemies = { Enemy(ChessClass.King, 0, 5) } };

        // Vua, Hậu, Mã ở hàng đầu.
        public static List<ChessPlacement> Team() =>
            new List<ChessPlacement> { Place(ChessClass.King, 0, 0), Place(ChessClass.Queen, 2, 0), Place(ChessClass.Knight, 3, 0) };

        private static Game PlayOut(GameData data, Game game, int playerLevel)
        {
            var s = game.Final = ChessRules.Create(data, game.Stage, game.Team, game.Seed);
            while (s.Result == (int)ChessResult.None)
            {
                var isPlayer = s.Side == (int)ChessSide.Player;
                var move = ChessAi.Choose(data, s, isPlayer ? playerLevel : game.Stage.AiLevel);
                if (isPlayer) game.PlayerMoves.Add(move);
                ChessRules.Apply(data, s, move, null);
            }
            return game;
        }

        public static ChessState Start(GameData data, uint seed)
        {
            var game = Setup(seed);
            return ChessRules.Create(data, game.Stage, game.Team, seed);
        }

        // Đội và quân địch đổi theo seed: đủ 6 class ở cả hai bên, cấp và ô đứng khác nhau.
        private static Game Setup(uint seed)
        {
            var random = seed * 2654435761;
            var game = new Game { Seed = seed, Stage = new StageData { Id = "test" }, Team = new List<ChessPlacement>() };
            var cells = new List<int>();
            for (var cell = 0; cell < 2 * ChessBoard.Size; cell++) cells.Add(cell);
            var classes = new List<ChessClass> { ChessClass.Queen, ChessClass.Rook, ChessClass.Bishop, ChessClass.Knight, ChessClass.Pawn };
            // Bỏ một quân: bỏ Hậu thì còn 5 chỗ, bỏ quân khác thì đúng 6 chỗ.
            classes.RemoveAt(ChessRandom.Next(ref random, classes.Count));
            classes.Insert(0, ChessClass.King);
            foreach (var c in classes)
            {
                var cell = Take(cells, ref random);
                game.Team.Add(Place(c, ChessBoard.Column(cell), ChessBoard.Row(cell), 1 + ChessRandom.Next(ref random, 10), ChessRandom.Next(ref random, 2)));
            }

            cells.Clear();
            for (var cell = 3 * ChessBoard.Size; cell < ChessBoard.Cells; cell++) cells.Add(cell);
            var count = 1 + ChessRandom.Next(ref random, 7);
            for (var i = 0; i <= count; i++)
            {
                var c = i == 0 ? ChessClass.King : (ChessClass)(2 + ChessRandom.Next(ref random, 5));
                var cell = Take(cells, ref random);
                game.Stage.Enemies.Add(Enemy(c, ChessBoard.Column(cell), ChessBoard.Row(cell), 1 + ChessRandom.Next(ref random, 10)));
            }
            return game;
        }

        private static int Take(List<int> cells, ref uint random)
        {
            var index = ChessRandom.Next(ref random, cells.Count);
            var cell = cells[index];
            cells.RemoveAt(index);
            return cell;
        }

        private static ChessClassData Class(ChessClass c, int slots, int max) => new ChessClassData { Class = (int)c, Slots = slots, MaxCount = max };

        private static CharacterData Character(ChessClass c, int hp, int attack, int crit, ChessSkillData a, ChessSkillData b, ChessSkillData d, ChessSkillData ultimate) =>
            new CharacterData
            {
                Id = Id(c), ChessClass = (int)c, Hp = hp, Attack = attack, CritPercent = crit, Skills = new List<ChessSkillData> { a, b, d }, Ultimate = ultimate,
            };

        private static ChessSkillData Skill(string id, int cooldown, ChessTarget target, ChessRange range, int rangeCells, ChessArea area, params ChessEffectData[] effects) =>
            new ChessSkillData
            {
                Id = id, Cooldown = cooldown, Target = (int)target, Range = (int)range, RangeCells = rangeCells, Area = (int)area, Effects = new List<ChessEffectData>(effects),
            };

        private static ChessSkillData Dash(string id, int cooldown, ChessClass moveClass, int limit, bool ignoreBlockers = false) =>
            Skill(id, cooldown, ChessTarget.Move, ChessRange.Any, 0, ChessArea.Single,
                new ChessEffectData { Kind = (int)ChessEffectKind.MoveAs, MoveClass = (int)moveClass, MoveLimit = limit, IgnoreBlockers = ignoreBlockers });

        private static ChessEffectData Foe(ChessEffectKind kind, int value, int turns = 0) => new ChessEffectData { Kind = (int)kind, Value = value, Turns = turns };

        private static ChessEffectData Ally(ChessEffectKind kind, int value, int turns = 0) =>
            new ChessEffectData { Kind = (int)kind, Value = value, Turns = turns, OnAllies = true };
    }
}
