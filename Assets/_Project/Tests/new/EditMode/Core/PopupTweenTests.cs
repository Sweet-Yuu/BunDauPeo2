using BunDauPeo.UI;
using DG.Tweening;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BunDauPeo.Tests
{
    public class PopupTweenTests
    {
        private GameObject _dim;
        private PopupTweenSettings _zero;

        [TearDown]
        public void TearDown()
        {
            if (_dim != null) Object.DestroyImmediate(_dim);
            if (_zero != null) Object.DestroyImmediate(_zero);
        }

        [Test]
        public void Asset_ExistsWithApprovedNumbers()
        {
            Assert.IsNotNull(Resources.Load<PopupTweenSettings>(PopupTweenSettings.ResourcePath), "thiếu asset Resources/PopupTween");
            var s = PopupTweenSettings.Load();
            Assert.AreEqual(0.2f, s.DimFadeIn);
            Assert.AreEqual(Ease.Linear, s.DimEase);
            Assert.AreEqual(0.25f, s.ShowDuration);
            Assert.AreEqual(0.85f, s.ShowFromScale);
            Assert.AreEqual(Ease.OutBack, s.ShowEase);
            Assert.AreEqual(0.15f, s.HideDuration);
            Assert.AreEqual(0.9f, s.HideToScale);
            Assert.AreEqual(Ease.InQuad, s.HideEase);
            Assert.AreEqual(0.95f, s.PressScale);
            Assert.AreEqual(0.08f, s.PressDuration);
        }

        [Test]
        public void Hide_ZeroDuration_CallsDoneAndDeactivates()
        {
            _zero = ScriptableObject.CreateInstance<PopupTweenSettings>();
            var so = new SerializedObject(_zero);
            foreach (var name in new[] { "_dimFadeIn", "_showDuration", "_hideDuration", "_pressDuration" })
                so.FindProperty(name).floatValue = 0f;
            so.ApplyModifiedPropertiesWithoutUndo();

            _dim = new GameObject("Dim", typeof(RectTransform), typeof(CanvasGroup));
            var box = new GameObject("Box", typeof(RectTransform)).GetComponent<RectTransform>();
            box.SetParent(_dim.transform, false);
            _dim.SetActive(false);
            box.gameObject.SetActive(false);
            var dim = _dim.GetComponent<CanvasGroup>();

            PopupTween.Show(box, dim, _zero);
            Assert.IsTrue(_dim.activeSelf && box.gameObject.activeSelf, "Show bật cả nền và hộp");
            Assert.AreEqual(1f, dim.alpha);
            Assert.AreEqual(Vector3.one, box.localScale);

            var called = false;
            PopupTween.Hide(box, dim, _zero, () => called = true);
            Assert.IsTrue(called);
            Assert.IsFalse(box.gameObject.activeSelf);
            Assert.IsFalse(_dim.activeSelf);
            Assert.AreEqual(0f, dim.alpha);
        }
    }
}
