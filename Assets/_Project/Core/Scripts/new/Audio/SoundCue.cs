using UnityEngine;

namespace BunDauPeo.Core
{
    // Tên cue theo spec 2026-12-10-audio-fx-design.md mục 3; thứ tự không quan trọng (SoundBank tìm theo giá trị enum).
    public enum SoundCue
    {
        UiClick, UiDeny, UiBack, UiConfirm, TabSwitch, PopupOpen, PopupClose, NotifyNew,
        CustomerArrive, CoinPay, ServeGood, ServeBad, IconicArrive, IconicLeave, EventGuest, RainLoop,
        UpgradeBuy, FurnitureBuy, FurniturePlace, FurniturePickup, LevelUp, QualityStar, AfkReport, RewardClaim,
        StoryUnlock, AffinityUp,
        MgStart, MgWin, MgLose, MgTimerWarn, CardFlip, CardMatch, CardMismatch,
        TilePick, TileConnect, TileShuffle, KeyTap, RowSubmit, LetterHit, LetterNear, LetterMiss,
        BattleStart, BattleWin, BattleLose, HitLight, HitHeavy, Heal, UnitDown, BossRoar, AutoToggle,
        GachaPull, GachaRevealLow, GachaRevealMid, GachaRevealTop,
        // Trận cờ (spec Trận cờ 6): thêm ở cuối để số enum cũ không đổi. Tiếng riêng của từng chiêu nằm ở ChessSkillDefinition.Sound.
        ChessStep, ChessSwing, ChessHit, ChessCrit, ChessDown, ChessPromote, ChessWin, ChessLose,
    }

    public enum MusicTrack { None, Title, Restaurant, MiniGame, Battle }

    // Mọi âm đi qua đây (không gọi AudioSource rải rác trong view).
    public interface ISoundPlayer
    {
        void Play(SoundCue cue);
        // Phát một clip không qua bảng cue (tiếng riêng của chiêu), vẫn theo mute và âm lượng Sfx.
        void PlayClip(AudioClip clip);
        void PlayMusic(MusicTrack track);
        void StopLoop(SoundCue cue);
    }

    public sealed class NullSoundPlayer : ISoundPlayer
    {
        public static readonly NullSoundPlayer Instance = new();
        public void Play(SoundCue cue) { }
        public void PlayClip(AudioClip clip) { }
        public void PlayMusic(MusicTrack track) { }
        public void StopLoop(SoundCue cue) { }
    }
}
