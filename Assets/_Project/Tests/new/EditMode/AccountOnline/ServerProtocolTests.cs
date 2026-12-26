using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    public class ServerProtocolTests
    {
        // Số 18 chữ số: double làm tròn mất hai chữ số cuối, nên test bắt được nếu JSON đi qua double.
        const long Ticks = 638_700_000_000_000_123;

        // Online O3 đặt Version 3, Min 3 (user chốt 2026-11-25); Combat 2 nâng Version lên 4. Item + Inventory nâng cả hai lên 5
        // (spec Item 7): bản 4 còn tự tiêu Coin ở máy nên phải bị từ chối. Trận cờ nâng cả hai lên 6: bản 5 còn tự báo thắng.
        // Quán nâng cả hai lên 7: bản 6 không biết các lệnh quán. Hành trình demo nâng cả hai lên 8: bản 7 gửi lệnh nâng cấp mèo không kèm lọ EXP.
        [Test]
        public void Version8_MinProtocol8()
        {
            Assert.AreEqual(8, ServerProtocol.Version);
            Assert.AreEqual(8, ServerProtocol.MinProtocolVersion);
        }

        [Test]
        public void BootstrapResponse_JsonUtilityRoundTrip()
        {
            var json = JsonUtility.ToJson(new BootstrapResponse { ServerUtcTicks = Ticks });

            StringAssert.Contains("\"ServerUtcTicks\":638700000000000123", json);
            Assert.AreEqual(Ticks, JsonUtility.FromJson<BootstrapResponse>(json).ServerUtcTicks);
        }
    }
}
