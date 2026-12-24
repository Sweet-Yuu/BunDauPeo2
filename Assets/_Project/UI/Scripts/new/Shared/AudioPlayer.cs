using System.Collections.Generic;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Missions;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Cài ISoundPlayer bằng hồ chứa AudioSource; sống qua đổi scene. Tạo ở Tiêu đề (TitleView) với SoundBank trong scene.
    public class AudioPlayer : MonoBehaviour, ISoundPlayer
    {
        public const int SfxVoices = 12; // số tạm theo spec mục 6; chốt sau khi đo bản web
        public const float CrossfadeSeconds = 0.8f;
        public const float DuckFactor = 0.4f;

        public static AudioPlayer Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        // ISoundPlayer cho mọi nơi gọi; chưa có AudioPlayer (test, Boot) thì im lặng.
        public static ISoundPlayer Sound => Current != null ? Current : NullSoundPlayer.Instance;

        public static AudioPlayer Ensure(SoundBank bank)
        {
            if (Current != null)
            {
                if (bank != null) Current._bank = bank;
                return Current;
            }

            var go = new GameObject(nameof(AudioPlayer));
            if (Application.isPlaying) DontDestroyOnLoad(go); // EditMode test không được gọi
            Current = go.AddComponent<AudioPlayer>();
            Current._bank = bank;
            return Current;
        }

        private SoundBank _bank;
        private SoundSettings _settings;
        private AudioSource[] _sfx;
        private AudioSource[] _music;
        private int _liveMusic;
        private MusicTrack _wanted;
        private MusicTrack _playing;
        private float _fade = 1f;
        private float _duckUntil;
        private bool _unlocked;
        private RestaurantService _attachedTo;
        private readonly Dictionary<SoundCue, float> _lastPlay = new();
        private readonly Dictionary<SoundCue, AudioSource> _loops = new();

        public bool Unlocked => _unlocked;

        // Thao tác đầu của người dùng mở khoá âm; test gọi thẳng vì không có chuột thật.
        public void Unlock() => _unlocked = true;
        public MusicTrack Wanted => _wanted;

        private void Awake()
        {
            _sfx = new AudioSource[SfxVoices];
            for (var i = 0; i < _sfx.Length; i++) _sfx[i] = NewSource();
            _music = new[] { NewSource(), NewSource() };
            foreach (var m in _music) m.loop = true;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        // Nhạc theo scene: Tiêu đề, quán (cả hub), trận. Mini game đổi nhạc ở MiniGameFrame.
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            switch (scene.name)
            {
                case "Title": PlayMusic(MusicTrack.Title); break;
                case "Restaurant": PlayMusic(MusicTrack.Restaurant); break;
                case "Battle":
                case ChessBattleView.SceneName: PlayMusic(MusicTrack.Battle); Play(SoundCue.BattleStart); break;
            }
        }

        private AudioSource NewSource()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            return s;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Current == this) Current = null;
        }

        // Trình duyệt chặn âm trước thao tác đầu: chưa mở khoá thì chỉ nhớ bài cần phát (spec mục 6).
        private void Update()
        {
            if (!_unlocked && (Pointer.current?.press.wasPressedThisFrame == true || Keyboard.current?.anyKey.wasPressedThisFrame == true))
                _unlocked = true;

            if (_settings == null && ServiceLocator.TryGet<SoundSettings>(out var s)) _settings = s;
            // Session dựng lại (đăng nhập lại, xoá tài khoản) thì RestaurantService mới: nối lại một lần, service cũ đã bị bỏ.
            if (ServiceLocator.TryGet<RestaurantService>(out var r) && r != _attachedTo)
            {
                _attachedTo = r;
                ServiceLocator.TryGet<PlayerLevelService>(out var level);
                ServiceLocator.TryGet<MissionService>(out var missions);
                ServiceLocator.TryGet<GiftService>(out var gifts);
                SoundTriggers.Attach(this, r, level, missions, gifts);
            }
            if (_unlocked) RouteButtonSound();
            UpdateMusic();
        }

        // Một bộ định tuyến chung cho mọi Button (không sửa tay từng nút): cue theo tên nút (SoundRoute), Button tắt = ui_deny kèm rung nút.
        private void RouteButtonSound()
        {
            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame || EventSystem.current == null) return;
            var data = new PointerEventData(EventSystem.current) { position = pointer.position.ReadValue() };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            foreach (var hit in hits)
            {
                var b = hit.gameObject.GetComponentInParent<Button>();
                if (b == null) continue;
                var cue = SoundRoute.ForButton(b.gameObject.name, b.IsInteractable());
                Play(cue);
                if (cue == SoundCue.UiDeny) Fx.Shake((RectTransform)b.transform, UiTuning.Current.Shake.Deny);
                return;
            }
        }

        private float Volume(AudioBus bus)
        {
            if (_settings == null) ServiceLocator.TryGet(out _settings);
            return _settings != null ? _settings.Effective(bus) : new AudioPrefs().Effective(bus);
        }

        public void Play(SoundCue cue)
        {
            if (!_unlocked || _bank == null) return;
            var slot = _bank.Find(cue);
            if (slot == null || slot.Clips == null || slot.Clips.Length == 0) return;
            var now = Time.unscaledTime;
            if (slot.CooldownMs > 0 && _lastPlay.TryGetValue(cue, out var last) && now - last < slot.CooldownMs / 1000f) return;
            var clip = slot.Clips[Random.Range(0, slot.Clips.Length)];
            if (clip == null) return;
            _lastPlay[cue] = now;
            var src = FreeVoice();
            src.clip = clip;
            src.loop = slot.Loop;
            src.pitch = 1f + Random.Range(-slot.PitchJitter, slot.PitchJitter);
            src.volume = slot.Volume * Volume(AudioBus.Sfx);
            src.Play();
            if (slot.Loop) _loops[cue] = src;
            if (slot.Duck) _duckUntil = Mathf.Max(_duckUntil, now + clip.length);
        }

        // Tiếng riêng của chiêu: không có bảng cue nên không có cooldown, jitter hay duck; clip trống thì im lặng.
        public void PlayClip(AudioClip clip)
        {
            if (!_unlocked || clip == null) return;
            var src = FreeVoice();
            src.clip = clip;
            src.loop = false;
            src.pitch = 1f;
            src.volume = Volume(AudioBus.Sfx);
            src.Play();
        }

        public void StopLoop(SoundCue cue)
        {
            if (_loops.TryGetValue(cue, out var s) && s != null) s.Stop();
            _loops.Remove(cue);
        }

        public void PlayMusic(MusicTrack track) => _wanted = track;

        private AudioSource FreeVoice()
        {
            foreach (var s in _sfx) if (!s.isPlaying) return s;
            return _sfx[0]; // đầy giọng: cắt giọng cũ nhất thay vì bỏ tiếng mới
        }

        private void UpdateMusic()
        {
            if (!_unlocked || _bank == null) return;
            if (_wanted != _playing)
            {
                var slot = _wanted == MusicTrack.None ? null : _bank.Find(_wanted);
                var next = _music[1 - _liveMusic];
                next.clip = slot?.Clip;
                if (next.clip != null) next.Play(); else next.Stop();
                _liveMusic = 1 - _liveMusic;
                _playing = _wanted;
                _fade = 0f;
            }

            _fade = Mathf.Min(1f, _fade + Time.unscaledDeltaTime / CrossfadeSeconds);
            var duck = Time.unscaledTime < _duckUntil ? DuckFactor : 1f;
            var trackVol = _bank.Find(_playing)?.Volume ?? 1f;
            var master = Volume(AudioBus.Music) * duck * trackVol;
            _music[_liveMusic].volume = master * _fade;
            var old = _music[1 - _liveMusic];
            old.volume = master * (1f - _fade);
            if (_fade >= 1f && old.isPlaying) old.Stop();
        }

        // Tab ẩn / mất focus: dừng âm, về thì tiếp (AFK tab nền vẫn chạy logic).
        private void OnApplicationFocus(bool focus) => AudioListener.pause = !focus;
    }
}
