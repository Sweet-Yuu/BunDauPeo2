using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Bảng cue/bài nhạc → clip. Clip để trống = im lặng, không lỗi (user tự làm/mua âm, thả vào Inspector; không sinh clip bằng code).
    [CreateAssetMenu(menuName = "BunDauPeo/Sound Bank")]
    public class SoundBank : ScriptableObject
    {
        [Serializable]
        public class CueSlot
        {
            // Nhãn hiện ở Inspector (ui_click_PH); chỉ để đọc.
            public string Label;
            public SoundCue Cue;
            public AudioClip[] Clips = Array.Empty<AudioClip>();
            [Range(0f, 1f)] public float Volume = 1f;
            [Range(0f, 0.5f)] public float PitchJitter = 0f;
            public int CooldownMs = 0;
            public bool Loop;
            // Phát thì hạ nhạc nền còn 40% trong lúc đó (nhạc ngắn: lên cấp, thắng/thua, mở khoá truyện).
            public bool Duck;
        }

        [Serializable]
        public class TrackSlot
        {
            public string Label;
            public MusicTrack Track;
            public AudioClip Clip;
            [Range(0f, 1f)] public float Volume = 1f;
        }

        [SerializeField] private List<CueSlot> _cues = new();
        [SerializeField] private List<TrackSlot> _tracks = new();

        public IReadOnlyList<CueSlot> Cues => _cues;
        public IReadOnlyList<TrackSlot> Tracks => _tracks;

        public CueSlot Find(SoundCue cue)
        {
            foreach (var c in _cues) if (c.Cue == cue) return c;
            return null;
        }

        public TrackSlot Find(MusicTrack track)
        {
            foreach (var t in _tracks) if (t.Track == track) return t;
            return null;
        }

        // Cue hoặc bài trùng id: slot sau không bao giờ được dùng.
        public bool HasDuplicates()
        {
            var cues = new HashSet<SoundCue>();
            foreach (var c in _cues) if (!cues.Add(c.Cue)) return true;
            var tracks = new HashSet<MusicTrack>();
            foreach (var t in _tracks) if (!tracks.Add(t.Track)) return true;
            return false;
        }

        // Thêm slot còn thiếu cho mọi giá trị enum, giữ nguyên clip user đã gán. Gọi từ Editor builder.
        public bool EnsureSlots()
        {
            var changed = false;
            foreach (SoundCue cue in Enum.GetValues(typeof(SoundCue)))
            {
                if (Find(cue) != null) continue;
                _cues.Add(new CueSlot { Cue = cue, Label = Snake(cue.ToString()) + "_PH", Loop = cue == SoundCue.RainLoop, Duck = IsJingle(cue) });
                changed = true;
            }

            foreach (MusicTrack track in Enum.GetValues(typeof(MusicTrack)))
            {
                if (track == MusicTrack.None || Find(track) != null) continue;
                _tracks.Add(new TrackSlot { Track = track, Label = "bgm_" + Snake(track.ToString()) + "_PH" });
                changed = true;
            }

            return changed;
        }

        private static bool IsJingle(SoundCue c) =>
            c is SoundCue.LevelUp or SoundCue.MgWin or SoundCue.MgLose or SoundCue.BattleWin or SoundCue.BattleLose or SoundCue.StoryUnlock
                or SoundCue.ChessWin or SoundCue.ChessLose;

        private static string Snake(string pascal)
        {
            var sb = new System.Text.StringBuilder();
            for (var i = 0; i < pascal.Length; i++)
            {
                if (i > 0 && char.IsUpper(pascal[i])) sb.Append('_');
                sb.Append(char.ToLowerInvariant(pascal[i]));
            }
            return sb.ToString();
        }
    }
}
