using System.Linq;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    public class TitleBoxesPrefabTests
    {
        private static T Load<T>(string path) where T : Component
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, path);
            var box = prefab.GetComponent<T>();
            Assert.IsNotNull(box, typeof(T).Name);
            return box;
        }

        private static Transform Named(Component root, string name) =>
            root.GetComponentsInChildren<Transform>(true).Single(t => t.name == name);

        private static void AssertBox(Component root, params string[] buttons)
        {
            foreach (var name in buttons) Assert.IsNotNull(Named(root, name).GetComponent<Button>(), name);
            var dim = Named(root, "BoxDim");
            Assert.IsTrue(dim.GetComponent<Image>().raycastTarget, "dim blocks touches");
            Assert.AreEqual(Vector2.zero, ((RectTransform)dim).anchorMin);
            Assert.AreEqual(Vector2.one, ((RectTransform)dim).anchorMax);
            Assert.AreEqual(new Vector2(920, 600), ((RectTransform)Named(root, "BoxPanel")).sizeDelta);
        }

        private static string[] Keys(Component root) =>
            root.GetComponentsInChildren<LocalizedText>(true).Select(t => t.Key).ToArray();

        [Test]
        public void FirstRunBox_Prefab()
        {
            var box = Load<FirstRunBox>(TitleFirstRunSetup.FirstRunBoxPath);
            AssertBox(box, "FirstRunSignInBtn_PH_480x90", "FirstRunGuestBtn_PH_480x90", "BoxCloseBtn_PH_100x100");
            CollectionAssert.IsSubsetOf(new[] { "account.signin_btn", "account.guestplay_btn" }, Keys(box));
            RestaurantSceneTests.AssertAllReferencesAssigned(box);
        }

        [Test]
        public void AccountMenuBox_Prefab()
        {
            var box = Load<AccountMenuBox>(TitleFirstRunSetup.AccountMenuBoxPath);
            AssertBox(box, "AccountMenuLinkBtn_PH_480x90", "AccountMenuSwitchBtn_PH_480x90", "BoxCloseBtn_PH_100x100");
            CollectionAssert.IsSubsetOf(new[] { "account.row", "account.link_btn", "account.switch_btn" }, Keys(box));
            Assert.IsNull(Named(box, "AccountMenuStatus").GetComponent<LocalizedText>(), "the box writes the status");
            RestaurantSceneTests.AssertAllReferencesAssigned(box, "_linkedColor", "_notLinkedColor", "_switchY", "_switchAloneY");

            Assert.IsTrue(TableKeys.Ui.Contains("account.switch_btn"));
            var language = GameLanguage.Current;
            try
            {
                GameLanguage.Current = Language.Vi;
                Assert.AreEqual("Đổi tài khoản", UiText.Get("account.switch_btn"));
                GameLanguage.Current = Language.En;
                Assert.AreEqual("Switch account", UiText.Get("account.switch_btn"));
            }
            finally
            {
                GameLanguage.Current = language;
            }
        }
    }
}
