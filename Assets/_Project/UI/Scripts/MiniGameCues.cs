using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Chọn cue âm cho mini game từ trạng thái trước/sau một chạm (thuần, test được); màn con chỉ gọi Play(kết quả).
    public static class MiniGameCues
    {
        // Lật hình: lượt tính (TurnsLeft giảm) = vừa lật lá thứ hai: khớp hoặc sai; còn lại là lật lá mới.
        public static SoundCue? Memory(bool wasUp, bool nowUp, int turnsBefore, int turnsAfter, bool matchedNow)
        {
            if (turnsAfter < turnsBefore) return matchedNow ? SoundCue.CardMatch : SoundCue.CardMismatch;
            return !wasUp && nowUp ? SoundCue.CardFlip : null;
        }

        // Nối cặp: nối xong (PairsLeft giảm) > xáo (ShufflesLeft giảm) > chọn ô mới.
        public static SoundCue? Connect(int pairsBefore, int pairsAfter, int shufflesBefore, int shufflesAfter, bool pickedNow)
        {
            if (pairsAfter < pairsBefore) return SoundCue.TileConnect;
            if (shufflesAfter < shufflesBefore) return SoundCue.TileShuffle;
            return pickedNow ? SoundCue.TilePick : null;
        }

        // Wordle: cả hàng chỉ phát một cue theo dấu tốt nhất (bản demo không lật từng ô lần lượt).
        public static SoundCue WordleRow(IEnumerable<LetterMark> marks)
        {
            var best = SoundCue.LetterMiss;
            foreach (var m in marks)
            {
                if (m == LetterMark.Correct) return SoundCue.LetterHit;
                if (m == LetterMark.Present) best = SoundCue.LetterNear;
            }

            return best;
        }
    }

    // 10 giây cuối: báo một lần mỗi giây (cue MgTimerWarn). Reset mỗi ván.
    public sealed class TimerWarning
    {
        public const int Seconds = 10;
        private int _last = int.MaxValue;

        public void Reset() => _last = int.MaxValue;

        public bool Step(float timeLeft)
        {
            var s = Mathf.CeilToInt(Mathf.Max(0f, timeLeft));
            if (s < 1 || s > Seconds || s >= _last) return false;
            _last = s;
            return true;
        }
    }
}
