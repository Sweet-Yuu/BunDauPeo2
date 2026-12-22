using System.IO;
using System.Linq;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Prefab Resources/AccountBoxes (spec 2026-12-16 5.5). Đọc asset, không Instantiate vào scene đang mở.
    public class AccountBoxesPrefabTests
    {
        private static readonly string[] Names =
        {
            "AccountDim", "AccountBox_PH_900x600", "AccountGoogleBtn_PH_700x90", "AccountUserPassBtn_PH_700x90", "AccountCancelBtn_PH_300x80",
            "CredentialBox_PH_900x620", "CredentialUser_PH_700x80", "CredentialPass_PH_700x80", "CredentialActionBtn_PH_380x90", "CredentialCancelBtn_PH_300x90",
            "ConfirmLoseBox_PH_900x420", "ConfirmOkBtn_PH_340x100", "ConfirmCancelBtn_PH_340x100",
            "ConflictBox_PH_900x420", "ConflictSwitchBtn_PH_340x100", "ConflictCancelBtn_PH_340x100",
            "ItchBox_PH_900x520", "ItchPrimaryBtn_PH_380x90", "ItchCancelBtn_PH_300x90",
            "ItchBox_PH_900x700", "ItchReopenBtn_PH_270x90", "ItchPasteBtn_PH_270x90", "ItchPasteCancelBtn_PH_270x90", "ItchPasteInput_PH_700x80",
        };

        private static GameObject LoadPrefab()
        {
            var prefab = Resources.Load<GameObject>(AccountBoxes.ResourcePath);
            Assert.IsNotNull(prefab, "thiếu Resources/AccountBoxes.prefab");
            return prefab;
        }

        private static RectTransform Child(GameObject root, string name) =>
            root.GetComponentsInChildren<RectTransform>(true).SingleOrDefault(t => t.name == name);

        [Test]
        public void Prefab_HasAllBoxesAndButtons()
        {
            var prefab = LoadPrefab();
            var view = prefab.GetComponent<AccountBoxesView>();
            Assert.IsNotNull(view);
            foreach (var name in Names) Assert.IsNotNull(Child(prefab, name), $"thiếu {name}");

            Assert.AreEqual(new Vector2(900, 600), Child(prefab, "AccountBox_PH_900x600").sizeDelta);
            Assert.IsFalse(Child(prefab, "AccountDim").gameObject.activeSelf, "hộp ẩn khi nạp");
            Assert.AreEqual(AccountBoxes.SortingOrder, prefab.GetComponent<Canvas>().sortingOrder);
            Assert.IsNotNull(view.Tween, "chưa gán PopupTweenSettings");
            Assert.IsNotNull(view.Dim);

            // Mọi ô tham chiếu của view đều có (bắt builder quên gán).
            foreach (var b in new Object[]
                     {
                         view.Choose, view.ChooseTitle, view.ChooseNote, view.Google, view.UserPass, view.ChooseCancel,
                         view.Credential, view.CredTitle, view.CredError, view.CredHint, view.CredActionLabel, view.User, view.Pass, view.CredAction, view.CredCancel,
                         view.Confirm, view.ConfirmOk, view.ConfirmCancel, view.Conflict, view.ConflictBody, view.ConflictSwitch, view.ConflictCancel,
                         view.ItchShort.Root, view.ItchShort.Title, view.ItchShort.Body, view.ItchShort.Note, view.ItchShort.PrimaryLabel, view.ItchShort.Primary, view.ItchShort.Cancel,
                         view.ItchPaste.Root, view.ItchPaste.Title, view.ItchPaste.Body, view.ItchPaste.Note, view.ItchPaste.PrimaryLabel, view.ItchPaste.Primary,
                         view.ItchPaste.Cancel, view.ItchPaste.Input, view.ItchPaste.Confirm,
                     })
                Assert.IsTrue(b != null, "AccountBoxesView có ô chưa gán");
            Assert.AreEqual("AccountCancelBtn_PH_300x80", view.ChooseCancel.name);
            Assert.AreEqual("ItchPasteBtn_PH_270x90", view.ItchPaste.Confirm.name);
            Assert.IsTrue(view.Labels.Length > 0 && view.Labels.All(l => l.Text != null && !string.IsNullOrEmpty(l.Key)));

            var font = UiFont.Load();
            foreach (var text in prefab.GetComponentsInChildren<Text>(true))
                Assert.AreEqual(font, text.font, $"{text.transform.parent.name}/{text.name} không dùng UiFont (L-075)");

            var code = File.ReadAllText("Assets/_Project/UI/Scripts/new/Account/AccountBoxes.cs");
            StringAssert.DoesNotContain("new Color(", code, "màu nằm trong prefab, không trong code");
        }

        [Test]
        public void ChooseBox_WithGoogle_NoOverlap()
        {
            var prefab = LoadPrefab();
            var box = Child(prefab, "AccountBox_PH_900x600");
            Rect InBox(string name)
            {
                var t = Child(prefab, name);
                Assert.AreEqual(box, t.parent, $"{name} phải nằm thẳng trong hộp chọn cách");
                return new Rect((Vector2)t.localPosition + t.rect.position, t.rect.size);
            }

            var area = new Rect(box.rect.position, box.rect.size);
            var rects = new[] { "AccountGoogleBtn_PH_700x90", "AccountUserPassBtn_PH_700x90", "AccountCancelBtn_PH_300x80" }
                .Select(n => (Name: n, Rect: InBox(n))).ToArray();
            foreach (var (name, rect) in rects)
                Assert.IsTrue(area.Contains(rect.min) && area.Contains(rect.max), $"{name} {rect} ra ngoài hộp {area}");
            for (var i = 0; i < rects.Length; i++)
            for (var j = i + 1; j < rects.Length; j++)
                Assert.IsFalse(rects[i].Rect.Overlaps(rects[j].Rect), $"{rects[i].Name} {rects[i].Rect} đè {rects[j].Name} {rects[j].Rect}");
        }
    }
}
