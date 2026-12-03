using System.Linq;
using BunDauPeo.EditorTools;
using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEditor;

namespace BunDauPeo.Tests
{
    // ProjectSetup.EnsureFurnitureConfig: vá RestaurantConfig cũ (L-047) mà không đè số user đã chỉnh (L-016).
    public class FurnitureConfigSetupTests
    {
        private static RestaurantConfig Make(float attendance, float incident, float decor)
        {
            var config = RestaurantTestData.Config();
            TestData.Edit(config, so =>
            {
                so.FindProperty("_attendanceMax").floatValue = attendance;
                so.FindProperty("_incidentMax").floatValue = incident;
                so.FindProperty("_decorMax").floatValue = decor;
            });
            return config;
        }

        private static void Run(RestaurantConfig config) =>
            ProjectSetup.EnsureFurnitureConfig(config, config.Furniture, config.Furniture.Items.ToArray());

        private static float[] Parts(RestaurantConfig config) => new[] { config.AttendanceMax, config.IncidentMax, config.DecorMax };

        // Tai thỏ: không vẽ vào vùng khuyết (ProjectSetup.ApplyAndroidSafeArea đã chạy).
        [Test]
        public void Android_DoesNotRenderOutsideSafeArea() => Assert.IsFalse(UnityEditor.PlayerSettings.Android.renderOutsideSafeArea);

        [Test]
        public void Old5050WithDecor20_IsPatchedTo404020()
        {
            var config = Make(50f, 50f, 20f);
            Run(config);
            Assert.AreEqual(new[] { 40f, 40f, 20f }, Parts(config));
        }

        [Test]
        public void UserTuned5050WithDecor0_IsKept()
        {
            var config = Make(50f, 50f, 0f);
            Run(config);
            Assert.AreEqual(new[] { 50f, 50f, 0f }, Parts(config));
        }

        [Test]
        public void OldCameraSize34_IsPatchedTo39_UserValueKept()
        {
            var config = Make(40f, 40f, 20f);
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
            var config = Make(50f, 50f, 20f);
            Run(config);
            Run(config);
            Assert.AreEqual(new[] { 40f, 40f, 20f }, Parts(config));
        }
    }
}
