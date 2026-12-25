namespace BunDauPeo.Characters
{
    // Giá trị số từng được lưu trong asset. Đỡ đòn, Đấu sĩ, Hỗ trợ, Xạ thủ, Pháp sư, Sát thủ.
    public enum CharacterClass { Unset = 0, Tank = 1, Fighter = 2, Support = 3, Marksman = 4, Mage = 5, Assassin = 6 }

    public enum SkillKind { Basic, Skill, Ultimate }

    public enum SkillTarget { SingleEnemy, AllEnemies, SingleAlly, AllAllies, Self }

    public enum SkillEffect { Damage, Heal }
}
