using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEditor;

namespace BunDauPeo.Tests
{
    // Nâng cấp "ô" theo vai không còn nghĩa (nhân viên tự xếp trạm): nhãn phải nói "số trạm", cả tiếng Việt và tiếng Anh.
    public class StationUpgradeLabelTests
    {
        [TestCase("up_cook_slots", "Số trạm bếp", "Cook Stations")]
        [TestCase("up_serve_slots", "Số trạm phục vụ", "Server Stations")]
        [TestCase("up_cashier_slots", "Số trạm thu ngân", "Cashier Stations")]
        public void SlotUpgrades_AreLabelledAsStations(string id, string vi, string en)
        {
            var asset = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>($"Assets/_Project/Restaurant/Data/new/Upgrade_{id}.asset");
            Assert.IsNotNull(asset, id);

            GameLanguage.Current = Language.Vi;
            Assert.AreEqual(vi, asset.DisplayName);
            GameLanguage.Current = Language.En;
            try { Assert.AreEqual(en, asset.DisplayName); }
            finally { GameLanguage.Current = Language.Vi; }
        }
    }
}
