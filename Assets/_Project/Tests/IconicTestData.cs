using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEditor;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Dựng SO khách quen cho test; số cân bằng của IconicConfig lấy từ field initializer (đúng bảng spec redesign 6.3, 6.4).
    internal static class IconicTestData
    {
        public static IconicCustomerDefinition Def(string id, long rewardCoin = 100, int rewardPotion = 1, long payCoin = 60, string game = "memory", string giftId = null)
        {
            var def = ScriptableObject.CreateInstance<IconicCustomerDefinition>();
            TestData.Label(def, "Khách quen");
            TestData.Edit(def, so =>
            {
                so.FindProperty("_id").stringValue = id;
                so.FindProperty("_miniGameId").stringValue = game;
                so.FindProperty("_rewardCoin").longValue = rewardCoin;
                so.FindProperty("_rewardPotion").intValue = rewardPotion;
                so.FindProperty("_payCoin").longValue = payCoin;
                so.FindProperty("_giftFurnitureId").stringValue = giftId;
            });
            return def;
        }

        public static IconicConfig Config(params IconicCustomerDefinition[] defs)
        {
            var config = ScriptableObject.CreateInstance<IconicConfig>();
            TestData.Edit(config, so =>
            {
                var array = so.FindProperty("_customers");
                array.arraySize = defs.Length;
                for (var i = 0; i < defs.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = defs[i];
            });
            return config;
        }

        public static void SetFloat(IconicConfig config, string field, float value) =>
            TestData.Edit(config, so => so.FindProperty(field).floatValue = value);
    }

    // Bàn giả: Free bàn trống; ReserveTable trả chỉ số tăng dần.
    internal sealed class FakeSeats : IIconicSeats
    {
        private int _next;
        public int Free { get; set; } = 3;
        public int FreeTables => Free;
        public int Released { get; private set; }

        public int ReserveTable()
        {
            Free--;
            return _next++;
        }

        public void ReleaseTable(int index)
        {
            Free++;
            Released++;
        }
    }
}
