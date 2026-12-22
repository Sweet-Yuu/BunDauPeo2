using BunDauPeo.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Trình phát visual novel dùng chung: đi từng dòng, bỏ qua, kịch bản rỗng.
    public class StoryPlaybackTests
    {
        private static StoryScript Script(int lineCount)
        {
            var script = ScriptableObject.CreateInstance<StoryScript>();
            TestData.Edit(script, so => so.FindProperty("_lines").arraySize = lineCount);
            return script;
        }

        [Test]
        public void Advance_WalksLinesThenFinishes()
        {
            var playback = new StoryPlayback(Script(2));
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
            var playback = new StoryPlayback(Script(3));
            playback.Skip();
            Assert.IsTrue(playback.Finished);
        }

        [Test]
        public void EmptyScript_IsFinishedFromTheStart() => Assert.IsTrue(new StoryPlayback(Script(0)).Finished);

        [Test]
        public void Line_PicksTheCurrentLanguage()
        {
            var script = AssetDatabase.LoadAssetAtPath<StoryScript>("Assets/_Project/Combat/Data/new/Stories/StageStory_st_1_1.asset");
            Assert.IsNotNull(script);
            var vi = script.Text(0);
            GameLanguage.Current = Language.En;
            var en = script.Text(0);
            GameLanguage.Current = Language.Vi;
            Assert.IsNotEmpty(vi);
            Assert.IsNotEmpty(en);
            Assert.AreNotEqual(vi, en);
        }
    }
}
