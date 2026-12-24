using BunDauPeo.Boot;
using BunDauPeo.Core;
using BunDauPeo.Online;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    public class ServerChoiceTests
    {
        private static string EnvironmentOf(bool isEditor, bool useUgsInEditor, bool isDevelopmentBuild) =>
            ((UgsGameServer)ServerChoice.Create(isEditor, useUgsInEditor, isDevelopmentBuild, false)).Environment;

        private static string WebEnvironmentOf(bool isEditor, bool useUgsInEditor, bool isDevelopmentBuild) =>
            ((UgsGameServer)ServerChoice.Create(isEditor, useUgsInEditor, isDevelopmentBuild, true)).Environment;

        // isWeb truyền tường minh: mặc định theo target đang bật của Editor (sau build WebGL là true).
        // Chỉ dựng đối tượng, không gọi mạng.
        [Test]
        public void EditorDefaultsLocal_BuildsUseUgs()
        {
            Assert.IsNull(ServerChoice.Create(true, false, true, false), "Editor in Local mode uses LocalGameServer");
            Assert.IsNull(ServerChoice.Create(true, false, false, false));
            Assert.AreEqual(ServerChoice.Development, EnvironmentOf(true, true, false), "Editor in UGS mode always uses development");

            foreach (var useUgs in new[] { false, true })
            {
                Assert.AreEqual(ServerChoice.Development, EnvironmentOf(false, useUgs, true), $"dev build, useUgs = {useUgs}");
                Assert.AreEqual(ServerChoice.Production, EnvironmentOf(false, useUgs, false), $"release build, useUgs = {useUgs}");
            }

            Assert.AreEqual("development", ServerChoice.Development);
            Assert.AreEqual("production", ServerChoice.Production);
        }

        [Test]
        public void Web_ReleaseUsesDemo_DevelopmentUsesDevelopment_EditorStaysDevelopment()
        {
            foreach (var useUgs in new[] { false, true })
            {
                Assert.AreEqual(ServerChoice.Demo, WebEnvironmentOf(false, useUgs, false), $"web release build, useUgs = {useUgs}");
                Assert.AreEqual(ServerChoice.Development, WebEnvironmentOf(false, useUgs, true), $"web development build, useUgs = {useUgs}");
            }

            Assert.AreEqual(ServerChoice.Development, WebEnvironmentOf(true, true, false), "Editor with WebGL target still uses development (D-013)");
            Assert.IsNull(ServerChoice.Create(true, false, false, true), "Editor in Local mode stays Local even with WebGL target");
            Assert.AreEqual("demo", ServerChoice.Demo);
        }

        [Test]
        public void Web_AccountsLinkable_GoogleAbsent()
        {
            // D-021: bản web dựng UgsAccountService(allowUserPass: false) (GameBootstrap): không còn cách liên kết nào.
            Assert.IsEmpty(new UgsAccountService(ServerChoice.Demo, allowUserPass: false).Available);
            // Điện thoại giữ tên + mật khẩu như cũ.
            CollectionAssert.AreEqual(new[] { AccountMethod.UserPass }, new UgsAccountService(ServerChoice.Demo, allowUserPass: true).Available);
        }
    }
}
