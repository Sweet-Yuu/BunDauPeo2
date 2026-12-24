using System.Collections;
using System.Linq;
using BunDauPeo.Core;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BunDauPeo.PlayModeTests
{
    // Tiếng riêng của chiêu đi qua AudioPlayer.PlayClip: theo mute và âm lượng Sfx, clip trống thì im lặng.
    public class AudioPlayClipPlayTests
    {
        private AudioPlayer _player;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_player != null) Object.Destroy(_player.gameObject);
            yield return null;
            ServiceLocator.Clear();
        }

        [UnityTest]
        public IEnumerator AudioPlayer_PlayClip_RespectsMuteAndVolume()
        {
            ServiceLocator.Clear();
            var settings = new SoundSettings(new PlayerSave(), () => true);
            ServiceLocator.Register(settings);
            // Player của test trước (DontDestroyOnLoad) giữ SoundSettings cũ: dựng cái mới.
            var stale = Object.FindFirstObjectByType<AudioPlayer>();
            if (stale != null) Object.Destroy(stale.gameObject);
            yield return null;
            _player = AudioPlayer.Ensure(null);
            yield return null;
            var early = AudioClip.Create("early", 4410, 1, 44100, false);
            var loud = AudioClip.Create("loud", 4410, 1, 44100, false);
            var muted = AudioClip.Create("muted", 4410, 1, 44100, false);

            _player.PlayClip(early);
            Assert.IsNull(Voice(early), "chưa có thao tác đầu của người chơi thì trình duyệt chặn, chưa phát");

            _player.Unlock();
            settings.SetVolume(AudioBus.Sfx, 0.5f);
            _player.PlayClip(loud);
            Assert.AreEqual(0.5f, Voice(loud).volume, 1e-5f);

            settings.SetMuted(true);
            _player.PlayClip(muted);
            Assert.AreEqual(0f, Voice(muted).volume, 1e-5f);

            Assert.DoesNotThrow(() => _player.PlayClip(null), "chiêu chưa có tiếng thì im lặng");
        }

        private AudioSource Voice(AudioClip clip) => _player.GetComponents<AudioSource>().FirstOrDefault(s => s.clip == clip);
    }
}
