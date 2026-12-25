using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Characters
{
    // Class None: nhân vật không phong cấp.
    [Serializable]
    public struct ChessPromotion
    {
        public ChessClass Class;
        [Tooltip("150: máu tối đa thành gấp rưỡi")] public int HpPercent;
        [Tooltip("150: tấn công thành gấp rưỡi")] public int AttackPercent;
        [Tooltip("Hồi bao nhiêu % máu tối đa mới")] public int HealPercent;
        public ChessSkillDefinition Ultimate;
        [Tooltip("Cutscene Ulti sau khi phong cấp: prefab riêng, có UltimateCutscene ở gốc")] public GameObject Cutscene;
    }

    // Nhịp đánh thường của riêng một mèo, giây ở Pace 1 (spec game feel 2.1). Chỉ là trình diễn, không xuất ra GameData.
    public readonly struct AttackPace
    {
        public readonly float WindUp, Lunge;

        public AttackPace(float windUp, float lunge)
        {
            WindUp = windUp;
            Lunge = lunge;
        }
    }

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

        // Số cấp 1 (spec Trận cờ 3). None = chưa đặt: ChessDataSetup điền theo bảng mẫu.
        [Header("Trận cờ")]
        [SerializeField] private ChessClass _chessClass;
        [SerializeField] private int _chessHp;
        [SerializeField] private int _chessAttack;
        [SerializeField, Tooltip("% chí mạng")] private int _chessCrit;
        [SerializeField, Tooltip("Đúng 3 Kĩ năng")] private ChessSkillDefinition[] _chessSkills = Array.Empty<ChessSkillDefinition>();
        [SerializeField] private ChessSkillDefinition _chessUltimate;
        [SerializeField] private ChessPromotion _chessPromotion;
        [SerializeField] private CharacterAnimationSet _animations;
        // shortcut: ảnh cutscene nạp cùng nhân vật; khi nhiều con có tranh lớn thì chuyển sang nạp lúc cần (Addressables).
        [SerializeField, Tooltip("Cutscene Ulti của riêng con này: prefab có UltimateCutscene ở gốc. Để trống là không có cutscene")] private GameObject _ultimateCutscene;
        // 0 = chưa đặt: ChessDataSetup điền theo bảng mẫu.
        [SerializeField, Min(0f), Tooltip("Đánh thường: lấy đà bao lâu (giây). Lớn hơn là con này đánh chậm hơn; không đổi luật chơi")] private float _attackWindUp;
        [SerializeField, Min(0f), Tooltip("Đánh thường: lao tới bao lâu (giây)")] private float _attackLunge;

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

        public ChessClass ChessClass => _chessClass;
        public int ChessHp => _chessHp;
        public int ChessAttack => _chessAttack;
        public int ChessCrit => _chessCrit;
        public IReadOnlyList<ChessSkillDefinition> ChessSkills => _chessSkills;
        public ChessSkillDefinition ChessUltimate => _chessUltimate;
        public ChessPromotion ChessPromotion => _chessPromotion;
        public CharacterAnimationSet Animations => _animations;
        public GameObject UltimateCutscene => _ultimateCutscene;
        public AttackPace AttackPace => new(_attackWindUp, _attackLunge);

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
            if (_chessClass != ChessClass.None) errors.AddRange(ValidateChess());
            return errors;
        }

        // Máu phải dương: AI chia cho máu tối đa.
        public List<string> ValidateChess()
        {
            var errors = new List<string>();
            if (_chessClass == ChessClass.None) errors.Add("ChessClass: must be set");
            if (_chessHp < 1) errors.Add($"ChessHp: must be >= 1, found {_chessHp}");
            if (_chessAttack < 1) errors.Add($"ChessAttack: must be >= 1, found {_chessAttack}");
            if (_chessCrit < 0 || _chessCrit > 100) errors.Add($"ChessCrit: must be 0..100, found {_chessCrit}");
            if (_chessSkills.Length != ChessRules.UltimateIndex) errors.Add($"ChessSkills: needs exactly {ChessRules.UltimateIndex}, found {_chessSkills.Length}");
            for (var i = 0; i < _chessSkills.Length; i++) CheckChessSkill(errors, $"ChessSkills[{i}]", _chessSkills[i]);
            CheckChessSkill(errors, "ChessUltimate", _chessUltimate);
            if (_chessPromotion.Class == ChessClass.None) return errors;

            CheckChessSkill(errors, "ChessPromotion.Ultimate", _chessPromotion.Ultimate);
            if (_chessPromotion.HpPercent < 1 || _chessPromotion.AttackPercent < 1 || _chessPromotion.HealPercent < 0)
                errors.Add("ChessPromotion: HpPercent and AttackPercent must be >= 1, HealPercent >= 0");
            return errors;
        }

        private static void CheckChessSkill(List<string> errors, string slot, ChessSkillDefinition skill)
        {
            if (skill == null) errors.Add($"{slot}: missing skill");
            else foreach (var error in skill.Validate()) errors.Add($"{slot}: {error}");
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
