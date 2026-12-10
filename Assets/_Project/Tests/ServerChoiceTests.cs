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
        public void Web_AlwaysLocal_AndHidesAccountUi()
        {
            foreach (var isEditor in new[] { false, true })
                foreach (var isDev in new[] { false, true })
                    Assert.IsNull(ServerChoice.Create(isEditor, true, isDev, true), $"web, editor = {isEditor}, dev = {isDev}");

            Assert.IsFalse(WebDemo.AccountUiVisible(true));
            Assert.IsTrue(WebDemo.AccountUiVisible(false));
            Assert.AreEqual(!WebDemo.IsWeb, WebDemo.AccountUiVisible(), "mặc định theo nền tảng đang build");
        }
    }
}
