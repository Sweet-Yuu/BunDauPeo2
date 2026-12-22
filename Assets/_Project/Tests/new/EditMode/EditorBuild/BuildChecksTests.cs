using BunDauPeo.EditorTools;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    public class BuildChecksTests
    {
        // Quên đóng gói Addressables thì bản build không có chữ (spec localization 6.1).
        [Test]
        public void BuildChecks_AddressablesBuiltWithPlayer() => Assert.IsNull(BuildChecks.AddressablesProblem());
    }
}
