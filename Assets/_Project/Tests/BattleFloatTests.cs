using System.Reflection;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Review D-022 bước 3+4: FloatLifeFactor = 0 làm UiTween.Alpha trả null, số bay bật mãi và không bao giờ được dùng lại.
    public class BattleFloatTests
    {
        private GameObject _root;

        [TearDown]
        public void Cleanup()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            typeof(UiTuning).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null);
        }

        [Test]
        public void SpawnFloat_ZeroLife_LeavesEntryHiddenAndReusable()
        {
            var tuning = ScriptableObject.CreateInstance<UiTuning>();
            tuning.Battle.FloatLifeFactor = 0f;
            typeof(UiTuning).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, tuning);

            _root = new GameObject("FloatRoot", typeof(RectTransform));
            var template = new GameObject("Template", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            template.transform.SetParent(_root.transform, false);
            var view = _root.AddComponent<BattleView>();
            typeof(BattleView).GetField("_floatTemplate", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(view, template);
            var spawn = typeof(BattleView).GetMethod("SpawnFloat", BindingFlags.Instance | BindingFlags.NonPublic);

            spawn.Invoke(view, new object[] { Vector2.zero, "-5", Color.white });
            spawn.Invoke(view, new object[] { Vector2.zero, "-6", Color.white });

            var floats = (System.Collections.Generic.List<Text>)typeof(BattleView)
                .GetField("_floats", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(view);
            Assert.AreEqual(1, floats.Count, "second hit reuses the first Text");
            Assert.IsFalse(floats[0].gameObject.activeSelf, "life 0 must not leave the number on screen");
        }
    }
}
