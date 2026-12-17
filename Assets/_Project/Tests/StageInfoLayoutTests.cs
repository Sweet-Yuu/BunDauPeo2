using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Bố cục StageInfo (user chốt 2026-12-17): chữ/nút không đè nhau ở 16:9 và màn rộng; số dưới ô thưởng không đè nhau ở VI và EN.
    public class StageInfoLayoutTests
    {
        // Hộp nội dung trên thanh: 16:9 (1920×960) và màn 2560×1080 (UI to 1,155 lần → 2217×935, trừ thanh 120).
        private static readonly Vector2[] BoxSizes = { new(1920, 960), new(2217, 815) };

        [TearDown]
        public void TearDown() => GameLanguage.Current = Language.Vi;

        // Rect của con trực tiếp trong hộp cỡ box, gốc ở góc dưới-trái hộp (tính tay, không cần layout chạy).
        private static Rect InBox(RectTransform t, Vector2 box)
        {
            var anchor = Vector2.Scale(t.anchorMin, box);
            var min = anchor + t.anchoredPosition - Vector2.Scale(t.pivot, t.sizeDelta);
            return new Rect(min, t.sizeDelta);
        }

        [Test]
        public void StageInfo_TextAndButtons_NoOverlap_16x9AndWide()
        {
            RestaurantSceneTests.WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                var info = RestaurantSceneTests.All<RectTransform>(scene).Single(t => t.name == "InfoBox");
                // Ô quái và nhãn đợt là một khối mỗi hàng; hàng thưởng có ô riêng nên xét cả khung hàng.
                var children = info.Cast<RectTransform>().Where(c => c.anchorMin == c.anchorMax).ToArray();
                foreach (var box in BoxSizes)
                {
                    var area = new Rect(Vector2.zero, box);
                    var rects = children.Select(c => (c.name, Rect: InBox(c, box))).ToArray();
                    foreach (var (name, rect) in rects)
                        Assert.IsTrue(area.Contains(rect.min) && area.Contains(rect.max), $"hộp {box}: {name} {rect} ra ngoài hộp");
                    for (var i = 0; i < rects.Length; i++)
                    for (var j = i + 1; j < rects.Length; j++)
                        Assert.IsFalse(rects[i].Rect.Overlaps(rects[j].Rect), $"hộp {box}: {rects[i].name} {rects[i].Rect} đè {rects[j].name} {rects[j].Rect}");
                }
            });
        }

        [Test]
        public void RewardRow_Amounts_NoOverlap_ViEn()
        {
            var stages = AssetDatabase.LoadAssetAtPath<StageCatalog>(ProjectSetup.StageCatalogPath).Items;
            var rewards = stages.SelectMany(s => new[] { s.FirstClearReward, s.RepeatReward }).Where(r => r != null && r.Count > 0).ToArray();
            Assert.IsNotEmpty(rewards, "không có màn nào có thưởng");
            foreach (var path in new[] { ProjectSetup.RestaurantScenePath, ProjectSetup.BattleScenePath })
            {
                var wasOpen = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path).isLoaded;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    var row = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<RewardRow>(true)).Single();
                    var cells = Enumerable.Range(0, RewardRow.MaxCells).Select(i => (RectTransform)row.transform.Find($"Cell{i}")).ToArray();
                    var amount = cells[0].Find("Amount").GetComponent<Text>();
                    foreach (var language in new[] { Language.Vi, Language.En })
                    {
                        GameLanguage.Current = language;
                        foreach (var lines in rewards) AssertNoOverlap(path, language, lines, cells, amount);
                    }
                }
                finally
                {
                    if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static void AssertNoOverlap(string path, Language language, IReadOnlyList<CurrencyAmount> lines, RectTransform[] cells, Text amount)
        {
            var settings = amount.GetGenerationSettings(Vector2.zero);
            var generator = amount.cachedTextGeneratorForLayout;
            float Width(int i) => generator.GetPreferredWidth(CombatViewText.CurrencyCell(lines[i]), settings) / amount.pixelsPerUnit;
            float Center(int i) => cells[i].anchoredPosition.x + cells[i].sizeDelta.x / 2;
            for (var i = 0; i + 1 < lines.Count && i + 1 < cells.Length; i++)
            {
                var right = Center(i) + Width(i) / 2;
                var left = Center(i + 1) - Width(i + 1) / 2;
                Assert.Less(right, left, $"{path} {language}: \"{CombatViewText.CurrencyCell(lines[i])}\" đè \"{CombatViewText.CurrencyCell(lines[i + 1])}\"");
            }
        }
    }
}
