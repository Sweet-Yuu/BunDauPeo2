namespace BunDauPeo.Characters
{
    public enum LevelUpStatus { Success, InvalidConfig, Unknown, NotOwned, MaxLevel, NotEnoughCoin, Offline, NotEnoughItems }

    public struct LevelUpResult
    {
        public LevelUpStatus Status;
        public int LevelAfter;
        public bool Saved;
    }
}
