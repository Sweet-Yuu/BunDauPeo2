using System.Linq;
using BunDauPeo.EditorTools;
using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEditor;

namespace BunDauPeo.Tests
{
    // ProjectSetup.EnsureFurnitureConfig: vá RestaurantConfig cũ (L-047)
    public class FurnitureConfigSetupTests
    {
        private static RestaurantConfig Make() => RestaurantTestData.Config();

        private static void Run(RestaurantConfig config) =>
            ProjectSetup.EnsureFurnitureConfig(config, config.Furniture, config.Furniture.Items.ToArray());

        // Tai thỏ: không vẽ vào vùng khuyết (ProjectSetup.ApplyAndroidSafeArea đã chạy).
        [Test]
        public void Android_DoesNotRenderOutsideSafeArea() => Assert.IsFalse(UnityEditor.PlayerSettings.Android.renderOutsideSafeArea);

        [Test]
        public void OldCameraSize34_IsPatchedTo39_UserValueKept()
        {
            var config = Make();
            TestData.Edit(config, so => so.FindProperty("_cameraSize").floatValue = 3.4f);
            Run(config);
            Assert.AreEqual(3.9f, config.CameraSize, 1e-4f);
            TestData.Edit(config, so => so.FindProperty("_cameraSize").floatValue = 4.2f);
            Run(config);
            Assert.AreEqual(4.2f, config.CameraSize, 1e-4f);
        }

        [Test]
        public void Run_Twice_ChangesNothingMore()
        {
            var config = Make();
            TestData.Edit(config, so => so.FindProperty("_cameraSize").floatValue = 3.4f);
            Run(config);
            Run(config);
            Assert.AreEqual(3.9f, config.CameraSize, 1e-4f);
        }
    }
}
