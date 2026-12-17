using System.Collections.Generic;
using System.Linq;
using BunDauPeo.EditorTools;
using NUnit.Framework;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Snapshot cấu trúc dưới Canvas (D-023, spec 6.3): đường chuẩn hoá bỏ nhóm và X đã lồng; dòng theo chiều sâu, đủ giá trị và tham chiếu.
    public class HierarchySnapshotTests
    {
        private static readonly HashSet<string> Groups = new() { "Hud", "Panels" };
        private static readonly Dictionary<string, string> Pairs = new() { ["MailPage"] = "MailPageRoot" };

        private static RectTransform Make(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            if (parent != null) rect.SetParent(parent, false);
            return rect;
        }

        [Test]
        public void Canonical_SkipsGroupAndHolderAncestors()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas)).transform;
            try
            {
                var btn = Make("Btn", Make("LobbyHud", Make("Hud", canvas)));
                var mailPage = Make("MailPage", Make("Panels", canvas));
                var box = Make("Box", Make("MailPageRoot", mailPage));

                Assert.AreEqual("Canvas/LobbyHud/Btn", HierarchySnapshot.Canonical(btn, Groups, Pairs));
                Assert.AreEqual("Canvas/MailPageRoot/Box", HierarchySnapshot.Canonical(box, Groups, Pairs));
                Assert.AreEqual("Canvas/MailPage", HierarchySnapshot.Canonical(mailPage, Groups, Pairs));
                Assert.AreEqual("Canvas/Hud", HierarchySnapshot.Canonical(canvas.Find("Hud"), Groups, Pairs), "an object never skips itself");
            }
            finally
            {
                Object.DestroyImmediate(canvas.gameObject);
            }
        }

        [Test]
        public void Lines_DepthFirst_WithValuesAndReferences()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas)).transform;
            try
            {
                var a = Make("A", canvas);
                Make("A1", a).gameObject.AddComponent<Image>();
                var b = Make("B", canvas);
                var bImage = b.gameObject.AddComponent<Image>();
                a.gameObject.AddComponent<Image>().color = Color.red;
                var button = a.gameObject.AddComponent<Button>();
                button.targetGraphic = bImage;
                UnityEventTools.AddBoolPersistentListener(button.onClick, b.gameObject.SetActive, false);

                var lines = HierarchySnapshot.Lines(canvas, new HashSet<string>(), new Dictionary<string, string>()).ToList();

                CollectionAssert.AreEqual(new[] { "Canvas", "Canvas/A", "Canvas/A/A1", "Canvas/B" }, lines.Where(l => !l.StartsWith(" ")).ToArray(), "depth first");
                var aLines = lines.SkipWhile(l => l != "Canvas/A").Skip(1).TakeWhile(l => l.StartsWith(" ")).ToList();
                CollectionAssert.Contains(aLines, "    m_Color=1,0,0,1");
                CollectionAssert.Contains(aLines, "    m_TargetGraphic=Canvas/B:Image");
                CollectionAssert.Contains(aLines, "    m_OnClick.m_PersistentCalls.m_Calls.Array.data[0].m_Target=Canvas/B:GameObject");
                Assert.IsFalse(lines.Any(l => l.Contains("m_Father") || l.Contains("m_Children")), "parent/child links are left out");
            }
            finally
            {
                Object.DestroyImmediate(canvas.gameObject);
            }
        }
    }
}
