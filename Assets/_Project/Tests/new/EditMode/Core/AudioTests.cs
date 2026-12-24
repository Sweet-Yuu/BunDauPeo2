using System.Collections.Generic;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Âm thanh Âm-1/Âm-2 (spec 2026-12-10-audio-fx-design.md mục 9): logic thuần, save, bảng clip, điểm gắn sự kiện.
    public class AudioTests
    {
        private sealed class FakePlayer : ISoundPlayer
        {
            public readonly List<SoundCue> Cues = new();
            public void Play(SoundCue cue) => Cues.Add(cue);
            public void PlayClip(AudioClip clip) { }
            public void PlayMusic(MusicTrack track) { }
            public void StopLoop(SoundCue cue) { }
        }

        [Test]
        public void Prefs_DefaultsAreOnMusic06Sfx08()
        {
            var p = new AudioPrefs();
            Assert.IsFalse(p.Muted);
            Assert.AreEqual(0.6f, p.Effective(AudioBus.Music), 1e-5f);
            Assert.AreEqual(0.8f, p.Effective(AudioBus.Sfx), 1e-5f);
        }

        [Test]
        public void Prefs_MutedIsZero_AndVolumesAreClamped()
        {
            var p = new AudioPrefs { MusicVolume = 2f, SfxVolume = -1f };
            Assert.AreEqual(1f, p.Effective(AudioBus.Music));
            Assert.AreEqual(0f, p.Effective(AudioBus.Sfx));
            p.Muted = true;
            Assert.AreEqual(0f, p.Effective(AudioBus.Music));
            Assert.AreEqual(0f, new AudioPrefs { MusicVolume = float.NaN }.Effective(AudioBus.Music));
        }

        [Test]
        public void Save_OldJsonWithoutAudio_ReadsDefaults()
        {
            var save = JsonUtility.FromJson<PlayerSave>("{\"Version\":1}");
            Assert.IsNotNull(save.Audio);
            Assert.AreEqual(0.6f, save.Audio.MusicVolume, 1e-5f);
            Assert.IsFalse(save.Audio.Muted);
        }

        [Test]
        public void Save_RoundTripsAudio()
        {
            var save = new PlayerSave();
            save.Audio.Muted = true;
            save.Audio.MusicVolume = 0.25f;
            var back = JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(save));
            Assert.IsTrue(back.Audio.Muted);
            Assert.AreEqual(0.25f, back.Audio.MusicVolume, 1e-5f);
        }

        [Test]
        public void Reset_OverwriteWithNewSave_RestoresAudioDefaults()
        {
            var save = new PlayerSave();
            var settings = new SoundSettings(save, () => true);
            settings.SetMuted(true);
            settings.SetVolume(AudioBus.Sfx, 0.1f);
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new PlayerSave()), save); // đúng cách GameSession.ResetToDefaults làm
            Assert.IsFalse(settings.Muted);
            Assert.AreEqual(0.8f, settings.Volume(AudioBus.Sfx), 1e-5f);
        }

        [Test]
        public void Settings_NullAudioInSave_IsSafe()
        {
            var save = new PlayerSave { Audio = null };
            var settings = new SoundSettings(save, () => true);
            Assert.IsFalse(settings.Muted);
            settings.SetMuted(true);
            Assert.IsTrue(save.Audio.Muted);
        }

        [Test]
        public void Settings_SetRaisesChangedWithoutSaving_CommitSaves()
        {
            var saves = 0;
            var changes = 0;
            var settings = new SoundSettings(new PlayerSave(), () => { saves++; return true; });
            settings.Changed += () => changes++;
            settings.SetVolume(AudioBus.Music, 0.3f);
            settings.SetVolume(AudioBus.Music, 0.35f);
            Assert.AreEqual(2, changes);
            Assert.AreEqual(0, saves, "kéo thanh không lưu");
            settings.Commit();
            Assert.AreEqual(1, saves);
        }

        [Test]
        public void Settings_CommitWithoutChange_DoesNotWrite_AndUnbindDropsSave()
        {
            var saves = 0;
            var settings = new SoundSettings(new PlayerSave(), () => { saves++; return true; });
            settings.Commit();
            Assert.AreEqual(0, saves);
            settings.SetMuted(true);
            settings.Unbind();
            settings.SetMuted(false);
            Assert.IsTrue(settings.Commit());
            Assert.AreEqual(0, saves, "sau Unbind không ghi vào save cũ");
        }

        [Test]
        public void Settings_TitleChangeBeforeSession_WinsOnBind()
        {
            var title = new SoundSettings(null, null);
            title.SetMuted(true);
            var session = new PlayerSave();
            var saves = 0;
            title.Bind(session, () => { saves++; return true; });
            Assert.IsTrue(session.Audio.Muted);
            Assert.AreEqual(1, saves);
        }

        [Test]
        public void Settings_BindWithoutChange_TakesSaveValues()
        {
            var title = new SoundSettings(null, null);
            var session = new PlayerSave();
            session.Audio.Muted = true;
            title.Bind(session, () => true);
            Assert.IsTrue(title.Muted);
        }

        [Test]
        public void Bank_EnsureSlots_CoversEveryCueAndTrack_Once_AndKeepsClips()
        {
            var bank = ScriptableObject.CreateInstance<SoundBank>();
            Assert.IsTrue(bank.EnsureSlots());
            Assert.IsFalse(bank.EnsureSlots(), "chạy lại không thêm gì");
            Assert.IsFalse(bank.HasDuplicates());
            foreach (var cue in System.Enum.GetValues(typeof(SoundCue))) Assert.IsNotNull(bank.Find((SoundCue)cue), cue.ToString());
            Assert.IsNotNull(bank.Find(MusicTrack.Battle));
            Assert.IsNull(bank.Find(MusicTrack.None));

            var clip = AudioClip.Create("c", 10, 1, 8000, false);
            bank.Find(SoundCue.UiClick).Clips = new[] { clip };
            bank.EnsureSlots();
            Assert.AreSame(clip, bank.Find(SoundCue.UiClick).Clips[0]);
            Object.DestroyImmediate(clip);
            Object.DestroyImmediate(bank);
        }

        [Test]
        public void Bank_DuplicateIdsAreDetected()
        {
            var bank = ScriptableObject.CreateInstance<SoundBank>();
            bank.EnsureSlots();
            var so = new UnityEditor.SerializedObject(bank);
            var cues = so.FindProperty("_cues");
            cues.InsertArrayElementAtIndex(0);
            cues.GetArrayElementAtIndex(0).FindPropertyRelative("Cue").enumValueIndex = cues.GetArrayElementAtIndex(1).FindPropertyRelative("Cue").enumValueIndex;
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsTrue(bank.HasDuplicates());
            Object.DestroyImmediate(bank);
        }

        [Test]
        public void Player_EmptyClipsAndNoDevice_NeverThrow()
        {
            var bank = ScriptableObject.CreateInstance<SoundBank>();
            bank.EnsureSlots();
            var player = AudioPlayer.Ensure(bank);
            try
            {
                foreach (SoundCue cue in System.Enum.GetValues(typeof(SoundCue))) player.Play(cue);
                foreach (MusicTrack t in System.Enum.GetValues(typeof(MusicTrack))) player.PlayMusic(t);
                player.StopLoop(SoundCue.RainLoop);
                Assert.IsFalse(player.Unlocked, "chưa có thao tác đầu thì chưa mở khoá");
            }
            finally
            {
                Object.DestroyImmediate(player.gameObject);
                Object.DestroyImmediate(bank);
            }
        }

        [Test]
        public void Triggers_LevelUp_PlaysOnlyWhenLevelRises()
        {
            var save = new PlayerSave();
            var wallet = new Wallet(save);
            var levels = ScriptableObject.CreateInstance<LevelConfig>();
            var level = new PlayerLevelService(save, levels, () => true);
            var restaurant = new RestaurantService(RestaurantTestData.Config(), save, wallet,
                new Roster(save, TestData.Catalog(RestaurantTestData.Worker("cook0", 0, 0, 0))), new ScriptedRandom(0.0), new FakeClock(), levels, () => true);
            var fake = new FakePlayer();
            SoundTriggers.Attach(fake, restaurant, level);

            level.GainExp(save, 1);
            Assert.IsEmpty(fake.Cues, "EXP chưa đủ lên cấp thì im");
            level.GainExp(save, 5000);
            Assert.Contains(SoundCue.LevelUp, fake.Cues);
            Object.DestroyImmediate(levels);
        }
    }
}
