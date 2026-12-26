using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Restaurant
{
    // Mèo khách quen (spec Quán 3.5). Chữ ở bảng Names theo tên file: .name, .quest_<1..5>, .line_<1..5>, .quest_hidden, .line_hidden.
    [CreateAssetMenu(menuName = "BunDauPeo/Cafe/Guest")]
    public class GuestDefinition : GameDefinition
    {
        public const int QuestCount = 5;

        [SerializeField] private int _playerLevel = 1;
        [Tooltip("Kind: Deliver giao Needs, Battle thắng ải Stage Id (ải có cờ Off Chapter).")]
        [SerializeField] private QuestData[] _quests = Array.Empty<QuestData>();
        [SerializeField] private QuestData _hidden = new();
        [SerializeField] private Sprite _portrait;
        [Tooltip("Mẩu truyện mở sau từng nhiệm vụ, cùng thứ tự.")]
        [SerializeField] private StoryScript[] _stories = Array.Empty<StoryScript>();
        [SerializeField] private StoryScript _hiddenStory;

        public string DisplayName => GameText.Name(this);
        // index = số nhiệm vụ thường: nhiệm vụ ẩn.
        public string QuestTitle(int index) => GameText.Name(this, "quest_" + QuestKey(index));
        public string QuestLine(int index) => GameText.Name(this, "line_" + QuestKey(index));
        private string QuestKey(int index) => index < _quests.Length ? (index + 1).ToString() : "hidden";
        public int PlayerLevel => _playerLevel;
        public IReadOnlyList<QuestData> Quests => _quests;
        public QuestData Hidden => _hidden;
        public Sprite Portrait => _portrait;
        public IReadOnlyList<StoryScript> Stories => _stories;
        public StoryScript HiddenStory => _hiddenStory;

        public GuestData ToData() => new() { Id = Id, PlayerLevel = _playerLevel, Quests = new List<QuestData>(_quests), Hidden = _hidden };
    }
}
