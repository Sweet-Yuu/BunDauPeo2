using System.Collections;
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

        // Đánh hết trận bằng cách bấm trên màn. Hoạt cảnh rút về 0 giây; test gọi RestoreTuning ở TearDown.
        public static IEnumerator WinOnScreen(float timeout)
        {
            var view = Object.FindFirstObjectByType<ChessBattleView>();
            var tuning = UiTuning.Current.Chess;
            _tuning ??= JsonUtility.ToJson(tuning);
            tuning.EnemyDelay = tuning.MoveSeconds = tuning.StrikeSeconds = tuning.SkillSeconds = tuning.DeathSeconds = tuning.NoticeSeconds = tuning.FloatSeconds = 0f;
            tuning.DuelSeconds = tuning.DuelZoomSeconds = tuning.DuelHitSeconds = tuning.DuelCounterSeconds = tuning.UltimateSeconds = tuning.UltimateSlideSeconds = 0f;
            var deadline = Time.realtimeSinceStartup + timeout;
            while (!view.Ended)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, $"trận không kết thúc, lượt {view.Battle.State.TurnsUsed}");
                if (view.WaitingForPlayer) yield return ChessBattlePlayTests.Do(view, ChessAi.Choose(view.Battle.Data, view.Battle.State, (int)ChessAiLevel.Normal));
                yield return null;
            }

            Assert.AreEqual((int)ChessResult.Won, view.Battle.State.Result, "thua trận cần thắng");
        }

        private static string _tuning;

        public static void RestoreTuning()
        {
            if (_tuning == null) return;
            JsonUtility.FromJsonOverwrite(_tuning, UiTuning.Current.Chess);
            _tuning = null;
        }
    }
}
