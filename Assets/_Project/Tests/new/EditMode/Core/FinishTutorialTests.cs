using System;
using System.Collections.Generic;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Dấu đã xong bài hướng dẫn, và hai mèo truyện của tài khoản mới (spec hành trình 5.1, 7.1, 8.4).
    public class FinishTutorialTests
    {
        static readonly DateTime Now = new DateTime(2026, 12, 26, 9, 0, 0, DateTimeKind.Utc);

        static GameData Data() => new GameData
        {
            TutorialIds = { "intro", "home" },
            MaxStars = 5, StarCosts = { 1, 1, 1, 1 },
            Characters = { new CharacterData { Id = "cat", BaseStars = 1, StoryOnly = true }, new CharacterData { Id = "heroine", BaseStars = 1, StoryOnly = true } },
            NewGame = new NewGameData { StarterCharacterIds = { "cat", "heroine" } },
        };

        static ServerContext Ctx() => new ServerContext { NowUtc = Now, NewId = () => "id", Random = new Random(1) };

        [Test]
        public void Adds_Once()
        {
            var s = new ServerState();
            foreach (var id in new[] { "home", "intro", "home" })
                Assert.AreEqual(CommandCode.Ok, ServerHandlers.FinishTutorial(s, Data(), id).Code, id);
            CollectionAssert.AreEqual(new[] { "home", "intro" }, s.TutorialsDone);
        }

        // first_pull là dấu của lệnh khác: máy không được tự ghi.
        [Test]
        public void UnknownId_Invalid()
        {
            var s = new ServerState();
            foreach (var id in new[] { "ghost", "", null, ServerHandlers.FirstPullMark })
                Assert.AreEqual(CommandCode.Invalid, ServerHandlers.FinishTutorial(s, Data(), id).Code, id ?? "null");
            CollectionAssert.IsEmpty(s.TutorialsDone);
        }

        [Test]
        public void StoryOnly_StarUp_Rejected_Locked()
        {
            var data = Data();
            data.Items.Add(new ItemData { Id = "frag", Group = (int)ItemGroup.Fragment, CharacterId = "cat" });
            var s = new ServerState { OwnedCharacterIds = { "cat" }, Items = { new ItemCount("frag", 99) } };
            Assert.AreEqual(CommandCode.Locked, ServerHandlers.StarUp(s, data, "cat").Code);
            Assert.AreEqual((99L, 0), (InventoryRules.Count(s, "frag"), s.StarUps.Count));
        }

        [Test]
        public void Reset_ClearsTutorials()
        {
            var s = new ServerState { TutorialsDone = { "intro", ServerHandlers.FirstPullMark } };
            CollectionAssert.IsEmpty(ServerHandlers.ResetState(Data(), "sess", Now, s).TutorialsDone);
        }

        [Test]
        public void Bootstrap_OldAccount_KeepsFiveCats_GetsTwoNew()
        {
            var five = new[] { "char_long_doi", "char_cha_com", "char_mam_tom", "char_nem_chua", "char_tra_da" };
            var old = new ServerState { OwnedCharacterIds = new List<string>(five) };
            var s = ServerHandlers.Bootstrap(old, Data(), Ctx()).State;
            CollectionAssert.AreEqual(new List<string>(five) { "cat", "heroine" }, s.OwnedCharacterIds);
            CollectionAssert.AreEqual(s.OwnedCharacterIds, ServerHandlers.Bootstrap(s, Data(), Ctx()).State.OwnedCharacterIds, "a second start adds nothing");
        }
    }
}
