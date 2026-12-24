using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Xếp đội hình trận cờ (spec Trận cờ 4.1): nhân vật mẫu trùng id với ChessTestData, thêm một Hậu thứ hai.
    public class FormationServiceTests
    {
        private PlayerSave _save;
        private Roster _roster;
        private GameData _data;
        private FormationService _formation;
        private int _saves;

        [SetUp]
        public void SetUp()
        {
            _data = ChessTestData.Data();
            var queen = _data.Characters.Find(c => c.ChessClass == (int)ChessClass.Queen);
            _data.Characters.Add(new CharacterData { Id = "queen2", ChessClass = queen.ChessClass, Hp = 1, Attack = 1, Skills = queen.Skills, Ultimate = queen.Ultimate });
            _save = new PlayerSave();
            _roster = new Roster(_save, TestData.Catalog(_data.Characters.Select(c => TestData.Character(c.Id)).ToArray()));
            foreach (var c in _data.Characters) _roster.Add(c.Id);
            _saves = 0;
            _formation = New();
        }

        private FormationService New() => new(_save, _roster, _data, () => { _saves++; return true; });

        private static string Id(ChessClass c) => ChessTestData.Id(c);

        private void Put(params (ChessClass Class, int Cell)[] team)
        {
            foreach (var (c, cell) in team) Assert.IsTrue(_formation.Place(Id(c), cell), $"{c} {_formation.Refused}");
        }

        private string Team() => string.Join(" ", _formation.Current.OrderBy(p => p.Cell).Select(p => $"{p.CharacterId}@{p.Cell}"));

        [Test]
        public void Place_OutsideTwoRows_Refused()
        {
            Put((ChessClass.King, 0));

            Assert.IsFalse(_formation.Place(Id(ChessClass.Rook), 2 * ChessBoard.Size));
            Assert.AreEqual(ChessFormationError.BadCell, _formation.Refused);
            Assert.IsFalse(_formation.Place(Id(ChessClass.Rook), -1));
            Assert.AreEqual("king@0", Team());
        }

        [Test]
        public void Place_OccupiedCell_Swaps()
        {
            Put((ChessClass.King, 0), (ChessClass.Rook, 5));

            Assert.IsTrue(_formation.Place(Id(ChessClass.Rook), 0));

            Assert.AreEqual("rook@0 king@5", Team());
        }

        [Test]
        public void Place_FromListOnOccupiedCell_Replaces()
        {
            Put((ChessClass.King, 0), (ChessClass.Rook, 5));

            Assert.IsTrue(_formation.Place(Id(ChessClass.Pawn), 5));

            Assert.AreEqual("king@0 pawn@5", Team());
        }

        [Test]
        public void Place_SecondQueen_Refused()
        {
            Put((ChessClass.King, 0), (ChessClass.Queen, 1));

            Assert.IsFalse(_formation.Place("queen2", 2));

            Assert.AreEqual(ChessFormationError.TooManyQueens, _formation.Refused);
            Assert.AreEqual("king@0 queen@1", Team());
        }

        [Test]
        public void Place_SeventhSlot_Refused()
        {
            Put((ChessClass.King, 0), (ChessClass.Queen, 1), (ChessClass.Rook, 2), (ChessClass.Bishop, 3), (ChessClass.Knight, 4));
            Assert.AreEqual((6, 6), (_formation.SlotsUsed, _formation.SlotLimit));

            Assert.IsFalse(_formation.Place(Id(ChessClass.Pawn), 5));

            Assert.AreEqual(ChessFormationError.TooManySlots, _formation.Refused);
        }

        // Chưa có Vua hay mới một quân vẫn xếp được; chỉ không vào trận được.
        [Test]
        public void Place_Unfinished_Allowed_ErrorSaysWhy()
        {
            Put((ChessClass.Rook, 0));
            Assert.AreEqual(ChessFormationError.NoKing, _formation.Error);
            Put((ChessClass.King, 1));
            Assert.AreEqual(ChessFormationError.None, _formation.Error);
        }

        [Test]
        public void Place_NotOwned_Refused()
        {
            _save.OwnedCharacterIds.Remove("rook");
            _formation = New();

            Assert.IsFalse(_formation.Place("rook", 0));

            Assert.AreEqual(ChessFormationError.UnknownCharacter, _formation.Refused);
        }

        [Test]
        public void Load_UnownedOrInvalid_Dropped_NoError()
        {
            _save.OwnedCharacterIds.Remove("knight");
            foreach (var p in new[] { ("king", 0), ("knight", 1), ("ghost", 2), ("rook", 0), ("pawn", 30), ("queen", 3), ("queen2", 4) })
                _save.Formation.Add(new ChessPlacement { CharacterId = p.Item1, Cell = p.Item2 });
            _save.Formation.Add(null);

            _formation = New();

            Assert.AreEqual("king@0 queen@3", Team());
        }

        [Test]
        public void Save_ThenReload_Keeps_DraftIsDiscarded()
        {
            Put((ChessClass.King, 0), (ChessClass.Rook, 1));
            Assert.IsEmpty(_save.Formation, "a draft never reaches the save");
            Assert.IsTrue(_formation.Save());
            Assert.AreEqual(1, _saves);

            Put((ChessClass.Pawn, 2));
            Assert.IsTrue(_formation.Remove("rook"));
            _formation.Reload();

            Assert.AreEqual("king@0 rook@1", Team());
        }

        // Quân lưu không dính vào bản nháp: sửa nháp sau khi lưu không đổi save.
        [Test]
        public void Save_CopiesThePlacements()
        {
            Put((ChessClass.King, 0), (ChessClass.Rook, 1));
            _formation.Save();

            _formation.Place("king", 7);

            Assert.AreEqual(0, _save.Formation.Find(p => p.CharacterId == "king").Cell);
        }

        [Test]
        public void Filter_ByClass_OwnedFirst()
        {
            CharacterDefinition Cat(string id, ChessClass c)
            {
                var cat = TestData.Character(id);
                TestData.Edit(cat, so => so.FindProperty("_chessClass").intValue = (int)c);
                return cat;
            }

            var cats = new[] { Cat("r1", ChessClass.Rook), Cat("k1", ChessClass.King), Cat("r2", ChessClass.Rook), Cat("none", ChessClass.None) };
            var team = new[] { new ChessPlacement { CharacterId = "k1", Cell = 0 } };

            var all = FormationRows.Build(cats, id => id is "k1" or "r2", team, ChessClass.None);
            var rooks = FormationRows.Build(cats, id => id is "k1" or "r2", team, ChessClass.Rook);

            CollectionAssert.AreEqual(new[] { "k1", "r2", "r1" }, all.Select(r => r.Character.Id));
            CollectionAssert.AreEqual(new[] { true, false, false }, all.Select(r => r.Placed));
            CollectionAssert.AreEqual(new[] { ("r2", true), ("r1", false) }, rooks.Select(r => (r.Character.Id, r.Owned)));
        }

        // Mỗi lý do có chữ riêng, không rơi về tên khoá.
        [Test]
        public void ErrorText_EveryError_Distinct()
        {
            var lines = System.Enum.GetValues(typeof(ChessFormationError)).Cast<ChessFormationError>().Where(e => e != ChessFormationError.None).Select(FormationPage.ErrorText).ToArray();
            CollectionAssert.AllItemsAreUnique(lines);
            Assert.IsFalse(lines.Any(l => l.Contains("formation.")));
        }
    }
}
