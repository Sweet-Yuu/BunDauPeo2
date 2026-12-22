using System.Collections.Generic;
using BunDauPeo.Core;
using UnityEngine;

namespace BunDauPeo.Characters
{
    [CreateAssetMenu(menuName = "BunDauPeo/Characters/Character")]
    public class CharacterDefinition : GameDefinition
    {
        [SerializeField] private Rarity _rarity;
        // Số sao khởi điểm, không phải luật nâng sao. 0 = chưa đặt: Unity điền 0 cho asset cũ thiếu field, ProjectSetup dựa vào đó để điền theo độ hiếm.
        [SerializeField] private int _stars;
        // Unset = chưa đặt: Unity điền 0 cho asset cũ thiếu field, ProjectSetup điền theo bảng mẫu.
        [SerializeField] private CharacterClass _class;
        [SerializeField] private Sprite _portrait;
        [SerializeField] private Sprite _battleSprite;
        [SerializeField] private CombatStats _combatStats;
        [SerializeField] private RestaurantStats _restaurantStats;
        [SerializeField] private SkillDefinition _basicAttack;
        [SerializeField] private SkillDefinition _skill;
        [SerializeField] private SkillDefinition _ultimate;
        // Aura (Energy) tối đa của riêng nhân vật; khởi điểm 100 (spec Combat 2 mục 4). Asset cũ thiếu field thì lấy số này.
        [SerializeField] private int _auraMax = 100;
        // Rỗng = không bonus. Tên và mô tả ở bảng Names: <file>.passive, <file>.passive_desc.
        [SerializeField] private PassiveDefinition _passive;

        public string DisplayName => GameText.Name(this);
        public Rarity Rarity => _rarity;
        // Sao khởi điểm; sao hiện tại ở StarService.GetStars.
        public int Stars => _stars;
        public CharacterClass Class => _class;
        public Sprite Portrait => _portrait;
        public Sprite BattleSprite => _battleSprite;
        public CombatStats CombatStats => _combatStats;
        public RestaurantStats RestaurantStats => _restaurantStats;
        public SkillDefinition BasicAttack => _basicAttack;
        public SkillDefinition Skill => _skill;
        public SkillDefinition Ultimate => _ultimate;
        public int AuraMax => _auraMax;
        public PassiveDefinition Passive => _passive;
        public string PassiveName => GameText.Name(this, "passive");
        public string PassiveDescription => GameText.Name(this, "passive_desc");

        public List<string> Validate()
        {
            var errors = new List<string>();
            CheckSkill(errors, "BasicAttack", _basicAttack, SkillKind.Basic);
            CheckSkill(errors, "Skill", _skill, SkillKind.Skill);
            CheckSkill(errors, "Ultimate", _ultimate, SkillKind.Ultimate);
            if (_stars < 1 || _stars > 5) errors.Add($"Stars: must be 1..5, found {_stars}");
            if (_class == CharacterClass.Unset) errors.Add("Class: must be set");
            if (_auraMax < 1) errors.Add($"AuraMax: must be >= 1, found {_auraMax}");
            _passive.Validate(errors);
            return errors;
        }

        private static void CheckSkill(List<string> errors, string slot, SkillDefinition skill, SkillKind expected)
        {
            if (skill == null) errors.Add($"{slot}: missing skill");
            else if (skill.Kind != expected) errors.Add($"{slot}: must be Kind {expected}, found {skill.Kind}");
        }

        private void OnValidate()
        {
            foreach (var error in Validate()) Debug.LogWarning($"{name} - {error}", this);
        }
    }
}
