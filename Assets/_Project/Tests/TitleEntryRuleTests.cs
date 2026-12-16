using System;
using BunDauPeo.Core;
using BunDauPeo.UI;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    public class TitleEntryRuleTests
    {
        [Test]
        public void FirstRunBox_PhoneNoSave_Shows()
        {
            Assert.IsTrue(TitleEntryRule.ShowFirstRunBox(true, false, false));
            Assert.IsTrue(TitleEntryRule.HasPhoneMethods(new[] { AccountMethod.UserPass }));
            Assert.IsTrue(TitleEntryRule.HasPhoneMethods(new[] { AccountMethod.Google, AccountMethod.Itch }));
        }

        [Test]
        public void FirstRunBox_PhoneWithSave_Hidden_UnlessResetPending()
        {
            Assert.IsFalse(TitleEntryRule.ShowFirstRunBox(true, true, false));
            Assert.IsTrue(TitleEntryRule.ShowFirstRunBox(true, true, true));
        }

        [Test]
        public void FirstRunBox_Web_NeverShows()
        {
            Assert.IsFalse(TitleEntryRule.HasPhoneMethods(new[] { AccountMethod.Itch }));
            Assert.IsFalse(TitleEntryRule.HasPhoneMethods(Array.Empty<AccountMethod>()));
            Assert.IsFalse(TitleEntryRule.ShowFirstRunBox(false, false, true));
            Assert.IsFalse(TitleEntryRule.ShowFirstRunBox(false, false, false));
        }

        [Test]
        public void Corner_HiddenOnFirstRun_NoMethods_Busy()
        {
            Assert.IsFalse(TitleEntryRule.ShowAccountCorner(true, 1, false), "lần đầu");
            Assert.IsFalse(TitleEntryRule.ShowAccountCorner(false, 0, false), "không có cách nào");
            Assert.IsFalse(TitleEntryRule.ShowAccountCorner(false, 1, true), "đang kết nối");
            Assert.IsTrue(TitleEntryRule.ShowAccountCorner(false, 1, false));
        }

        [Test]
        public void ItchOnly_OnlyWhenSingleItch()
        {
            Assert.IsTrue(TitleEntryRule.ItchOnly(new[] { AccountMethod.Itch }));
            Assert.IsFalse(TitleEntryRule.ItchOnly(new[] { AccountMethod.UserPass, AccountMethod.Itch }));
            Assert.IsFalse(TitleEntryRule.ItchOnly(Array.Empty<AccountMethod>()));
            Assert.IsFalse(TitleEntryRule.ItchOnly(new[] { AccountMethod.UserPass }));
        }

        [Test]
        public void AccountMenu_LinkedHidesLink()
        {
            Assert.AreEqual((true, true), TitleEntryRule.AccountMenuButtons(false));
            Assert.AreEqual((false, true), TitleEntryRule.AccountMenuButtons(true));
        }
    }
}
