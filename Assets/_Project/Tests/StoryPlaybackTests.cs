using BunDauPeo.Core;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Trình phát visual novel dùng chung: đi từng dòng, bỏ qua, kịch bản rỗng.
    public class StoryPlaybackTests
    {
        private static StoryScript Script(params string[] texts)
        {
            var script = ScriptableObject.CreateInstance<StoryScript>();
            TestData.Edit(script, so =>
            {
                var lines = so.FindProperty("_lines");
                lines.arraySize = texts.Length;
                for (var i = 0; i < texts.Length; i++)
                {
                    var line = lines.GetArrayElementAtIndex(i);
                    line.FindPropertyRelative("SpeakerVi").stringValue = "Mai";
                    line.FindPropertyRelative("TextVi").stringValue = texts[i];
                    line.FindPropertyRelative("TextEn").stringValue = texts[i] + " (en)";
                }
            });
            return script;
        }

        [Test]
        public void Advance_WalksLinesThenFinishes()
        {
            var playback = new StoryPlayback(Script("a", "b"));
            Assert.AreEqual(0, playback.Index);
            Assert.IsFalse(playback.Advance());
            Assert.AreEqual(1, playback.Index);
            Assert.IsTrue(playback.Advance());
            Assert.IsTrue(playback.Finished);
            Assert.IsNull(playback.Current);
            Assert.IsTrue(playback.Advance(), "stays finished");
        }

        [Test]
        public void Skip_FinishesAtOnce()
        {
            var playback = new StoryPlayback(Script("a", "b", "c"));
            playback.Skip();
            Assert.IsTrue(playback.Finished);
        }

        [Test]
        public void EmptyScript_IsFinishedFromTheStart() => Assert.IsTrue(new StoryPlayback(Script()).Finished);

        [Test]
        public void Line_PicksTheCurrentLanguage()
        {
            var line = Script("xin chào")[0];
            Assert.AreEqual("Mai", line.Speaker);
            Assert.IsNotEmpty(line.Text);
        }
    }
}
