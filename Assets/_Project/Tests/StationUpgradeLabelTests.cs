using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEditor;

namespace BunDauPeo.Tests
{
    // Nâng cấp "ô" theo vai không còn nghĩa (nhân viên tự xếp trạm): nhãn phải nói "số trạm", cả tiếng Việt và tiếng Anh.
    public class StationUpgradeLabelTests
    {
        private readonly System.Collections.Generic.List<UnityEngine.Object> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in _created) UnityEngine.Object.DestroyImmediate(asset);
            _created.Clear();
        }

        private SerializedObject Upgrade(string vi, string en)
        {
            var asset = UnityEngine.ScriptableObject.CreateInstance<UpgradeDefinition>();
            _created.Add(asset);
            var so = new SerializedObject(asset);
            so.FindProperty("_displayName").stringValue = vi;
            so.FindProperty("_displayNameEn").stringValue = en;
            so.ApplyModifiedPropertiesWithoutUndo();
            return so;
        }

        [Test]
        public void RelabelIfOld_ChangesBothNames_WhenBothAreOld()
        {
            var so = Upgrade("Ô đầu bếp", "Cook Slots");
            Assert.IsTrue(BunDauPeo.EditorTools.ProjectSetup.RelabelIfOld(so, "Ô đầu bếp", "Cook Slots", "Số trạm bếp", "Cook Stations"));
            Assert.AreEqual("Số trạm bếp", so.FindProperty("_displayName").stringValue);
            Assert.AreEqual("Cook Stations", so.FindProperty("_displayNameEn").stringValue);
        }

        [TestCase("Bếp của tôi", "Cook Slots")]
        [TestCase("Ô đầu bếp", "My Kitchen")]
        public void RelabelIfOld_LeavesBothNames_WhenUserEditedEither(string vi, string en)
        {
            var so = Upgrade(vi, en);
            Assert.IsFalse(BunDauPeo.EditorTools.ProjectSetup.RelabelIfOld(so, "Ô đầu bếp", "Cook Slots", "Số trạm bếp", "Cook Stations"));
            Assert.AreEqual(vi, so.FindProperty("_displayName").stringValue);
            Assert.AreEqual(en, so.FindProperty("_displayNameEn").stringValue);
        }

        [TestCase("up_cook_slots", "Số trạm bếp", "Cook Stations")]
        [TestCase("up_serve_slots", "Số trạm phục vụ", "Server Stations")]
        [TestCase("up_cashier_slots", "Số trạm thu ngân", "Cashier Stations")]
        public void SlotUpgrades_AreLabelledAsStations(string id, string vi, string en)
        {
            var asset = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>($"Assets/_Project/Restaurant/Data/Upgrade_{id}.asset");
            Assert.IsNotNull(asset, id);

            GameLanguage.Current = Language.Vi;
            Assert.AreEqual(vi, asset.DisplayName);
            GameLanguage.Current = Language.En;
            try { Assert.AreEqual(en, asset.DisplayName); }
            finally { GameLanguage.Current = Language.Vi; }
        }
    }
}
