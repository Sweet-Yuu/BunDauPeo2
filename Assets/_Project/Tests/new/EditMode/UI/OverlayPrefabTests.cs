using System.IO;
using System.Linq;
using BunDauPeo.EditorTools;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Prefab Resources/OnlineOverlay, Resources/WaitOverlay (spec bước 3+4 H1, H2): đủ tham chiếu, không mất script, bố cục như bản dựng bằng code cũ.
    public class OverlayPrefabTests
    {
        private static GameObject Load(string path)
        {
            var prefab = Resources.Load<GameObject>(path);
            Assert.IsNotNull(prefab, $"thiếu Resources/{path}.prefab");
            return prefab;
        }

        private static RectTransform Child(GameObject root, string name) =>
            root.GetComponentsInChildren<RectTransform>(true).SingleOrDefault(t => t.name == name);

        private static void AssertNoEmbeddedScript(string path) =>
            StringAssert.DoesNotContain("!u!115", File.ReadAllText(path), $"{path} có script nhúng (L-076)");

        [Test]
        public void OnlineOverlayPrefab_HasReferences_NoMissingScript()
        {
            var prefab = Load(OnlineOverlay.ResourcePath);
            var view = prefab.GetComponent<OnlineOverlayView>();
            Assert.IsNotNull(view, "thiếu OnlineOverlayView");
            Assert.AreEqual(1100, prefab.GetComponent<Canvas>().sortingOrder);
            foreach (var r in new Object[] { view.Dim, view.Title, view.Body, view.Button, view.ButtonLabel }) Assert.IsTrue(r != null, "OnlineOverlayView có ô chưa gán");
            Assert.AreEqual("OnlineDim", view.Dim.name);
            Assert.IsFalse(view.Dim.activeSelf, "hộp ẩn khi nạp");
            Assert.AreEqual("OnlineRetryBtn_PH_340x110", view.Button.name);
            Assert.AreEqual(new Vector2(900, 420), Child(prefab, "OnlineBox_PH_900x420").sizeDelta);
            Assert.AreEqual(new Vector2(0, 95), ((RectTransform)view.Button.transform).anchoredPosition);
            Assert.AreEqual(new Color(0, 0, 0, 0.6f), view.Dim.GetComponent<Image>().color);
            foreach (var text in prefab.GetComponentsInChildren<Text>(true)) Assert.AreEqual(UiFont.Load(), text.font, $"{text.name} không dùng UiFont (L-075)");
            AssertNoEmbeddedScript(OverlayPrefabBuilder.OnlinePath);
            StringAssert.DoesNotContain("new Color(", File.ReadAllText("Assets/_Project/UI/Scripts/new/Account/OnlineOverlay.cs"), "màu nằm trong prefab");
        }

        [Test]
        public void WaitOverlayPrefab_HasReferences_NoMissingScript()
        {
            var prefab = Load(WaitOverlay.ResourcePath);
            var view = prefab.GetComponent<WaitOverlayView>();
            Assert.IsNotNull(view, "thiếu WaitOverlayView");
            Assert.IsNotNull(prefab.GetComponent<WaitDriver>(), "thiếu WaitDriver");
            Assert.AreEqual(1099, prefab.GetComponent<Canvas>().sortingOrder);
            foreach (var r in new Object[] { view.Blocker, view.Spinner, view.Label, view.Text }) Assert.IsTrue(r != null, "WaitOverlayView có ô chưa gán");
            Assert.IsFalse(view.Blocker.activeSelf, "lớp chặn tắt khi nạp");
            Assert.AreEqual(new Vector2(64, 64), ((RectTransform)view.Spinner.transform).sizeDelta);
            Assert.AreEqual(new Vector2(0, -50), ((RectTransform)view.Label.transform).anchoredPosition);
            Assert.AreEqual(UiFont.Load(), view.Text.font, "chữ chờ không dùng UiFont (L-075)");
            AssertNoEmbeddedScript(OverlayPrefabBuilder.WaitPath);
            StringAssert.DoesNotContain("new Color(", File.ReadAllText("Assets/_Project/UI/Scripts/new/Shared/WaitOverlay.cs"), "màu nằm trong prefab");
        }
    }
}
