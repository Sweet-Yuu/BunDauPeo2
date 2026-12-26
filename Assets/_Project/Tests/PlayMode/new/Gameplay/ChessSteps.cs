using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Boot;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BunDauPeo.PlayModeTests
{
    // Các bước trận cờ dùng chung của test PlayMode: xếp đội từ mèo đang có, đánh hết trận (qua màn hình hoặc chỉ bằng luật).
    internal static class ChessSteps
    {
        public const string PrepareButton = "PrepareButton_PH_500x130";
        public const string StartButton = "StartButton_PH_460x110";
        public const string PauseButton = "PauseButton_PH_104x72";
        public const string LeaveButton = "LeaveButton_PH_340x110";
        // Bỏ trận dở thì hỏi lại.
        public const string LeaveYesButton = "LeaveYesButton_PH_340x110";
        // Màn Thắng và màn Thua (Task 12).
        public const string WinMapButton = "WinMapButton_PH_420x110", WinNextButton = "WinNextButton_PH_420x110",
            LoseMapButton = "LoseMapButton_PH_380x110", LoseFormationButton = "LoseFormationButton_PH_380x110",
            LoseRetryButton = "LoseRetryButton_PH_380x110", TipGoButton = "TipGoButton_PH_170x90";

        // Tài khoản mới còn khoá gần hết nút (spec hành trình 3.3). Test không nói về mở khoá thì mở sẵn; server Local dùng chung GameData này.
        public static void OpenFeatures()
        {
            foreach (var feature in ServiceLocator.Get<GameData>().Features)
            {
                feature.PlayerLevel = 0;
                feature.StageId = "";
            }

            ServiceLocator.Get<FeatureGate>().NotifyStateApplied();
        }

        // Năm mèo của tài khoản cũ, nâng sao được. Cát và nữ chính của tài khoản mới thì không.
        public static void OldCats()
        {
            var server = (LocalGameServer)ServiceLocator.Get<IGameServer>();
            server.State.OwnedCharacterIds = new List<string> { "char_nem_chua", "char_cha_com", "char_dau_phu", "char_long_doi", "char_mam_tom" };
            Object.FindFirstObjectByType<GameBootstrap>().Session.ApplyServerState(server.State);
        }

        // Coin thưởng của các cấp người chơi đạt được từ sau fromLevel tới giờ.
        public static long LevelUpCoin(int fromLevel)
        {
            var sum = 0L;
            for (var level = fromLevel + 1; level <= ServiceLocator.Get<PlayerLevelService>().Level; level++)
                sum += ServiceLocator.Get<GameData>().Leveling.LevelUpRewardCoinPerLevel * level;
            return sum;
        }

        // Vua trước, rồi mèo nào còn vừa ô và số suất thì vào.
        public static FormationService SaveTeam()
        {
            var formation = ServiceLocator.Get<FormationService>();
            formation.Reload();
            var cell = 0;
            foreach (var cat in ServiceLocator.Get<Roster>().GetOwned().OrderByDescending(c => c.ChessClass == ChessClass.King))
                if (cell < 2 * ChessBoard.Size && formation.Current.All(p => p.CharacterId != cat.Id) && formation.Place(cat.Id, cell)) cell++;
            Assert.AreEqual(ChessFormationError.None, formation.Error, "đội xếp từ mèo khởi đầu phải vào trận được");
            Assert.IsTrue(formation.Save());
            return formation;
        }

        // Test vòng chơi không kiểm cân bằng: nâng cấp mèo ở server để chắc thắng màn đầu.
        public static void LiftTeam(int level = 30)
        {
            var server = (LocalGameServer)ServiceLocator.Get<IGameServer>();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            server.State.CharacterLevels.Clear();
            foreach (var id in session.Save.OwnedCharacterIds) server.State.CharacterLevels.Add(new CharacterLevelEntry { CharacterId = id, Level = level });
            session.ApplyServerState(server.State);
        }

        public static void Win(ChessBattle battle)
        {
            while (!battle.IsOver)
            {
                if (battle.IsPlayerTurn) battle.Play(ChessAi.Choose(battle.Data, battle.State, (int)ChessAiLevel.Normal));
                else battle.PlayEnemy();
            }

            Assert.AreEqual((int)ChessResult.Won, battle.State.Result, "thua trận cần thắng");
        }

        // Đánh hết trận bằng cách bấm trên màn. Hoạt cảnh rút còn một phần trăm; test gọi RestoreTuning ở TearDown.
        public static IEnumerator WinOnScreen(float timeout)
        {
            var view = Object.FindFirstObjectByType<ChessBattleView>();
            FastBattle();
            var deadline = Time.realtimeSinceStartup + timeout;
            while (!view.Ended)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, $"trận không kết thúc, lượt {view.Battle.State.TurnsUsed}");
                if (view.WaitingForPlayer) yield return ChessBattlePlayTests.Do(view, ChessAi.Choose(view.Battle.Data, view.Battle.State, (int)ChessAiLevel.Normal));
                yield return null;
            }

            Assert.AreEqual((int)ChessResult.Won, view.Battle.State.Result, "thua trận cần thắng");
        }

        private static float? _pace;

        // Cả trận nhanh gấp 100 lần; trả lại bằng RestoreTuning.
        public static void FastBattle()
        {
            var feel = UiTuning.Current.ChessFeel;
            _pace ??= feel.Pace;
            feel.Pace = 0.01f;
        }

        public static void RestoreTuning()
        {
            if (_pace == null) return;
            UiTuning.Current.ChessFeel.Pace = _pace.Value;
            _pace = null;
        }
    }
}
