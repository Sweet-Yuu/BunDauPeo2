using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.EditorTools;
using NUnit.Framework;
using UnityEditor;

namespace BunDauPeo.Tests
{
    // Không phải cổng: chạy tay (Explicit) để lấy bảng cân bằng 20 màn demo. Ra D:/bdp_BunDauPeo/shots/balance-demo.txt.
    // Mỗi ô = tỉ lệ thắng % (và số vòng trung bình) của đội đồng cấp L, 0 sao, AutoPolicy, 100 seed.
    public class BalanceSimulationTests
    {
        private const int Seeds = 100;
        private static readonly int[] Levels = { 1, 5, 10, 15, 20 };
        private static readonly string[] StarterIds = { "char_nem_chua", "char_cha_com", "char_dau_phu" };
        private static readonly string[] FiveClassIds = { "char_long_doi", "char_bun_la", "char_dau_phu", "char_cha_com", "char_mam_tom" };

        // XOÁ mọi màn rồi dựng lại từ bảng mẫu: mất số user đã chỉnh trong Inspector. Chỉ gọi trong test Explicit;
        // để ở OneTimeSetUp thì NUnit chạy nó trong mọi lượt EditMode (L-096).
        private static void RebuildSeed()
        {
            // Đang chỉnh số boss ch1 trong bảng: xoá asset sinh để Run() tạo lại theo số mới (Unity tự dọn .meta).
            foreach (var file in new[] { "Enemy_RoachElite", "Enemy_RatChief" })
                AssetDatabase.DeleteAsset($"Assets/_Project/Combat/Data/new/Enemies/{file}.asset");
            foreach (var stage in AssetDatabase.FindAssets("t:StageDefinition", new[] { "Assets/_Project/Combat/Data/new/Stages" }))
                AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(stage));
            ProjectSetup.Run();
        }

        [Test, Explicit("Chạy tay để lấy bảng cân bằng")]
        public void Report_WinRateByStageAndLevel()
        {
            RebuildSeed();
            var config = AssetDatabase.LoadAssetAtPath<CombatConfig>(ProjectSetup.CombatConfigPath);
            var levelConfig = AssetDatabase.LoadAssetAtPath<LevelConfig>(ProjectSetup.LevelConfigPath);
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(ProjectSetup.CatalogPath);
            var sb = new StringBuilder();
            foreach (var (label, ids) in new[] { ("3 starters", StarterIds), ("5 classes", FiveClassIds) })
            {
                var team = ids.Select(id => { catalog.TryGet(id, out var c); return c; }).ToArray();
                sb.AppendLine($"== {label}: win% (avg rounds) by character level " + string.Join(" | ", Levels));
                foreach (var stage in config.Stages.Items)
                {
                    sb.Append($"{stage.Id,-8}");
                    foreach (var level in Levels)
                    {
                        int wins = 0, rounds = 0;
                        for (var seed = 0; seed < Seeds; seed++)
                        {
                            var s = new BattleSession(team, stage, config, new Random(seed),
                                c => GrowthStats.Get(c, 0, level, 0, levelConfig.StatPercentPerLevel));
                            for (var i = 0; i < 10000 && s.State != BattleState.Won && s.State != BattleState.Lost; i++)
                            {
                                if (s.State == BattleState.PlayerTurn)
                                {
                                    var choice = AutoPolicy.Choose(s);
                                    s.PlayerAct(choice.Kind, choice.Target);
                                }
                                else s.EnemyAct();
                            }

                            if (s.State == BattleState.Won) wins++;
                            rounds += s.Round;
                        }

                        sb.Append($"  {wins,3}% ({rounds / (float)Seeds,4:F1})");
                    }

                    sb.AppendLine();
                }
            }

            Directory.CreateDirectory("D:/bdp_BunDauPeo/shots");
            File.WriteAllText("D:/bdp_BunDauPeo/shots/balance-demo.txt", sb.ToString());
        }
    }
}
