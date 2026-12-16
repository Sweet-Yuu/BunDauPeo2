using BunDauPeo.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BunDauPeo.Tests
{
    public class GameTextTests
    {
        [SetUp]
        public void SetUp() => GameText.ResetCache();

        [TearDown]
        public void TearDown() => GameLanguage.Current = Language.Vi;

        [Test]
        public void Get_FollowsLanguage_EnglishEmptyFallsBack()
        {
            GameLanguage.Current = Language.Vi;
            Assert.AreEqual("Đóng", GameText.Get(GameText.TableUi, "common.close"));
            GameLanguage.Current = Language.En;
            Assert.AreEqual("Close", GameText.Get(GameText.TableUi, "common.close"));
            Assert.AreEqual("Đóng", GameText.Pick("Đóng", ""));
            Assert.AreEqual("Đóng", GameText.Pick("Đóng", null));
            // Dòng cố ý để trống ra "", không ra "#key".
            Assert.AreEqual("", GameText.Get(GameText.TableStory, "StageStory_st_1_1.0.speaker"));
        }

        [Test]
        public void Get_EnglishEmpty_ReturnsVietnamese()
        {
            var entry = GameText.Table(GameText.TableUi, Language.En).GetEntry("common.close");
            var english = entry.Value;
            try
            {
                entry.Value = "";
                GameLanguage.Current = Language.En;
                Assert.AreEqual("Đóng", GameText.Get(GameText.TableUi, "common.close"));
            }
            finally
            {
                // Sửa trong bộ nhớ rồi trả lại: không đánh dấu dirty nên không ghi ra asset.
                entry.Value = english;
            }
        }

        [Test]
        public void RemoveStartupLocales_ClearsSelectorLeftByInterruptedLoad()
        {
            GameText.AddStartupLocale();
            GameText.RemoveStartupLocales();
            Assert.IsEmpty(UnityEngine.Localization.Settings.LocalizationSettings.StartupLocaleSelectors);
        }

        [Test]
        public void Get_UnknownKey_ShowsHash()
        {
            LogAssert.Expect(LogType.Error, "[GameText] missing UI/x.missing");
            Assert.AreEqual("#x.missing", GameText.Get(GameText.TableUi, "x.missing"));
            // Lần hai không log nữa.
            Assert.AreEqual("#x.missing", GameText.Get(GameText.TableUi, "x.missing"));
        }
    }
}
