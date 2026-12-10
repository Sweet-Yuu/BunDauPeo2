using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.UI;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    public class GachaHistoryPagesTests
    {
        static GachaHistoryEntry Entry(long utc, params string[] ids) =>
            new GachaHistoryEntry { Utc = utc, BannerId = "b", Count = ids.Length, CharacterIds = ids };

        static string Name(string id) => id == "?" ? null : "N" + id;

        static Rarity? RarityOf(string id) => id == "?" ? null : id.StartsWith("s") ? Rarity.SSR : Rarity.R;

        static IReadOnlyList<GachaHistoryRow> Rows(params GachaHistoryEntry[] history) => GachaHistoryPages.Build(history, Name, RarityOf);

        // n lượt quay 1, lượt thứ i có id "i" (i càng lớn càng mới).
        static GachaHistoryEntry[] Singles(int n) => Enumerable.Range(0, n).Select(i => Entry(i, i.ToString())).ToArray();

        [Test]
        public void Empty_OneEmptyPage()
        {
            var rows = Rows();
            Assert.AreEqual(0, rows.Count);
            Assert.AreEqual(1, GachaHistoryPages.PageCount(rows.Count));
            Assert.AreEqual(0, GachaHistoryPages.Page(rows, 0).Count);
        }

        [Test]
        public void PageCount_AtTheEdges()
        {
            var expected = new[] { (0, 1), (1, 1), (10, 1), (11, 2), (20, 2), (21, 3), (99, 10), (100, 10) };
            foreach (var (rows, pages) in expected)
                Assert.AreEqual(pages, GachaHistoryPages.PageCount(rows), $"rows = {rows}");
        }

        [Test]
        public void OnePull_OnePageOneRow()
        {
            var rows = Rows(Entry(5, "s1"));
            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual(5L, rows[0].Utc);
            Assert.AreEqual("Ns1", rows[0].Name);
            Assert.AreEqual(Rarity.SSR, rows[0].Rarity);
        }

        [Test]
        public void ExactlyTen_FirstPageFull_NoSecondPage()
        {
            var rows = Rows(Singles(10));
            Assert.AreEqual(1, GachaHistoryPages.PageCount(rows.Count));
            Assert.AreEqual(10, GachaHistoryPages.Page(rows, 0).Count);
        }

        [Test]
        public void Eleven_SecondPageHasTheOldestOne_FirstPageHasNewestTen()
        {
            var rows = Rows(Singles(11));
            Assert.AreEqual(2, GachaHistoryPages.PageCount(rows.Count));
            var first = GachaHistoryPages.Page(rows, 0);
            var second = GachaHistoryPages.Page(rows, 1);
            Assert.AreEqual("N10", first[0].Name, "page 1 starts with the newest");
            Assert.AreEqual("N1", first[9].Name);
            Assert.AreEqual(1, second.Count);
            Assert.AreEqual("N0", second[0].Name);
        }

        [Test]
        public void TenPull_ShowsLastDrawnFirst_NewestEntryBeforeOlder()
        {
            var rows = Rows(Entry(1, "a", "b", "c"), Entry(2, "d", "e"));
            CollectionAssert.AreEqual(new[] { "Ne", "Nd", "Nc", "Nb", "Na" }, rows.Select(r => r.Name).ToArray());
            CollectionAssert.AreEqual(new long[] { 2, 2, 1, 1, 1 }, rows.Select(r => r.Utc).ToArray());
        }

        [Test]
        public void Exactly100_TenPages_Over100_CutToNewest100()
        {
            var rows = Rows(Singles(100));
            Assert.AreEqual(100, rows.Count);
            Assert.AreEqual(10, GachaHistoryPages.PageCount(rows.Count));

            var over = Rows(Singles(130));
            Assert.AreEqual(100, over.Count, "the view never shows more than ten pages");
            Assert.AreEqual("N129", over[0].Name);
            Assert.AreEqual("N30", over[99].Name);
        }

        [Test]
        public void UnknownId_StaysAsRowWithQuestionMark_AndNoRarity()
        {
            var rows = Rows(Entry(1, "a", "?", "b"));
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual("?", rows[1].Name);
            Assert.IsNull(rows[1].Rarity);
        }

        [Test]
        public void EntryWithoutIds_IsSkipped_NotCrashing()
        {
            var rows = Rows(new GachaHistoryEntry { Utc = 1, BannerId = "b", Count = 1 }, Entry(2, "a"));
            Assert.AreEqual(1, rows.Count);
        }

        [Test]
        public void Page_OutOfRange_IsClampedToTheLastPage()
        {
            var rows = Rows(Singles(11));
            Assert.AreEqual("N0", GachaHistoryPages.Page(rows, 99)[0].Name);
            Assert.AreEqual("N10", GachaHistoryPages.Page(rows, -3)[0].Name);
        }

        [Test]
        public void Time_IsLocalTimeWithYear()
        {
            var when = new DateTime(2026, 11, 16, 12, 0, 0, DateTimeKind.Utc);
            Assert.AreEqual(when.ToLocalTime().ToString("HH:mm dd/MM/yyyy"), GachaViewText.HistoryTime(when.Ticks));
        }

        [Test]
        public void RarityLabel_AndColor_UnknownIsDashGrey_OthersUseRarityColor()
        {
            Assert.AreEqual("R", GachaViewText.RarityLabel(Rarity.R));
            Assert.AreEqual("SR", GachaViewText.RarityLabel(Rarity.SR));
            Assert.AreEqual("SSR", GachaViewText.RarityLabel(Rarity.SSR));
            Assert.AreEqual("-", GachaViewText.RarityLabel(null));
            Assert.AreEqual(GachaViewText.RarityColor(Rarity.SSR), GachaViewText.HistoryRarityColor(Rarity.SSR));
            Assert.AreEqual(GachaViewText.RarityColor(Rarity.R), GachaViewText.HistoryRarityColor(null), "unknown reads like R (grey)");
        }

        [Test]
        public void PageText_ShowsPageOfTotal() => StringAssert.Contains("2/10", GachaViewText.PageText(2, 10));
    }
}
