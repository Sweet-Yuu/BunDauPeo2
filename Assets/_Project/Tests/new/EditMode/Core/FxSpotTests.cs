using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // D-023 mục 8.2: FxSpot chạy/dừng mọi hiệu ứng con. OnEnable/OnDisable thật phủ bằng PlayMode (FxSpotPlayTests; L-029, L-034).
    public class FxSpotTests
    {
        private GameObject _canvas;

        [TearDown]
        public void TearDown()
        {
            if (_canvas != null) Object.DestroyImmediate(_canvas);
        }

        private RectTransform Spot()
        {
            _canvas = new GameObject("canvas", typeof(RectTransform), typeof(Canvas));
            _canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var spot = new GameObject("FxTestSpot", typeof(RectTransform), typeof(FxSpot)).GetComponent<RectTransform>();
            spot.SetParent(_canvas.transform, false);
            return spot;
        }

        private static UiFxBurst Burst(Transform parent, int parts = 3)
        {
            var root = new GameObject("burst", typeof(RectTransform), typeof(UiFxBurst));
            root.transform.SetParent(parent, false);
            var so = new SerializedObject(root.GetComponent<UiFxBurst>());
            var prop = so.FindProperty("_parts");
            prop.arraySize = parts;
            for (var i = 0; i < parts; i++)
            {
                var part = new GameObject("p" + i, typeof(RectTransform), typeof(Image));
                part.transform.SetParent(root.transform, false);
                prop.GetArrayElementAtIndex(i).objectReferenceValue = part.transform;
            }
            so.FindProperty("_lifetime").floatValue = 1f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return root.GetComponent<UiFxBurst>();
        }

        [Test]
        public void PlayChildren_StartsBurstAndParticles()
        {
            var spot = Spot();
            var burst = Burst(spot);
            var ps = new GameObject("ps", typeof(ParticleSystem)).GetComponent<ParticleSystem>();
            ps.transform.SetParent(spot, false);
            FxSpot.PlayChildren(spot);
            Assert.IsTrue(burst.IsPlaying, "burst");
            Assert.IsTrue(ps.isPlaying, "particle");
        }

        [Test]
        public void StopChildren_StopsAll_AndReplayStartsFresh()
        {
            var spot = Spot();
            var burst = Burst(spot);
            var ps = new GameObject("ps", typeof(ParticleSystem)).GetComponent<ParticleSystem>();
            ps.transform.SetParent(spot, false);
            FxSpot.PlayChildren(spot);
            burst.Advance(0.5f);
            FxSpot.StopChildren(spot);
            Assert.IsFalse(burst.IsPlaying, "burst stopped");
            Assert.IsFalse(ps.isPlaying, "particle stopped");

            FxSpot.PlayChildren(spot);
            burst.Advance(0.6f); // tuổi chưa về 0 thì 0.5 + 0.6 > đời 1 s và hiệu ứng đã tắt
            Assert.IsTrue(burst.IsPlaying, "replay starts from age 0");
            Assert.IsTrue(ps.isPlaying, "particle replays");
        }

        [Test]
        public void PlayAt_MovesSpotToScreenPoint()
        {
            var spot = Spot();
            var parent = (RectTransform)spot.parent;
            var point = new Vector2(300, 200);
            Assert.IsTrue(RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, point, null, out var expected));
            spot.gameObject.GetComponent<FxSpot>().PlayAt(point);
            Assert.AreEqual(expected.x, spot.anchoredPosition.x, 0.01f);
            Assert.AreEqual(expected.y, spot.anchoredPosition.y, 0.01f);
        }
    }
}
