using System.Linq;
using BunDauPeo.EditorTools;
using NUnit.Framework;
using UnityEditor;

namespace BunDauPeo.Tests
{
    public class WebGLBuildTests
    {
        private static WebGLBuild.Config Good() => new WebGLBuild.Config
        {
            Compression = WebGLCompressionFormat.Gzip,
            DecompressionFallback = true,
            Template = WebGLBuild.Template,
            Width = WebGLBuild.Width,
            Height = WebGLBuild.Height,
            Scenes = new[] { ProjectSetup.BootScenePath },
        };

        [Test]
        public void GoodConfig_HasNoProblems() => CollectionAssert.IsEmpty(WebGLBuild.Problems(Good()));

        [Test]
        public void WrongCompression_IsCaught()
        {
            var c = Good();
            c.Compression = WebGLCompressionFormat.Brotli;
            Assert.IsTrue(WebGLBuild.Problems(c).Any(m => m.Contains("Gzip")));
        }

        [Test]
        public void NoFallback_IsCaught()
        {
            var c = Good();
            c.DecompressionFallback = false;
            Assert.IsTrue(WebGLBuild.Problems(c).Any(m => m.Contains("Fallback")));
        }

        [Test]
        public void WrongTemplate_IsCaught()
        {
            var c = Good();
            c.Template = "APPLICATION:Default";
            Assert.IsTrue(WebGLBuild.Problems(c).Any(m => m.Contains("Mẫu trang")));
        }

        [Test]
        public void TemplateFolder_HasAutoSyncOn()
        {
            var line = System.IO.File.ReadLines("Assets/WebGLTemplates/BunDauPeoWeb/index.html")
                .First(l => l.Contains("config.autoSyncPersistentDataPath"));
            StringAssert.StartsWith("config.autoSyncPersistentDataPath = true;", line.Trim());
        }

        [Test]
        public void NotSixteenByNine_IsCaught()
        {
            var c = Good();
            c.Height = 600;
            Assert.IsTrue(WebGLBuild.Problems(c).Any(m => m.Contains("16:9")));
        }

        [Test]
        public void EmptyScenes_OrWrongFirstScene_AreCaught()
        {
            var c = Good();
            c.Scenes = new string[0];
            Assert.IsTrue(WebGLBuild.Problems(c).Any(m => m.Contains("rỗng")));
            c.Scenes = new[] { "Assets/_Project/_Scenes/Lobby.unity" };
            Assert.IsTrue(WebGLBuild.Problems(c).Any(m => m.Contains("Scene đầu tiên")));
        }

        [Test]
        public void OutputPath_FromBuildOutputArg()
        {
            Assert.AreEqual("x", WebGLBuild.OutputPath(new[] { "-buildOutput", "x" }, "d"));
            Assert.AreEqual("d", WebGLBuild.OutputPath(new string[0], "d"));
        }
    }
}
