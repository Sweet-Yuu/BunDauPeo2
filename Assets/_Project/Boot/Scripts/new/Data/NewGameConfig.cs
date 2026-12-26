using System;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Gacha;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Boot
{
    [CreateAssetMenu(menuName = "BunDauPeo/Boot/New Game Config")]
    public class NewGameConfig : ScriptableObject
    {
        [SerializeField] private CurrencyAmount[] _startingCurrency = Array.Empty<CurrencyAmount>();
        [SerializeField] private CharacterDefinition[] _starterCharacters = Array.Empty<CharacterDefinition>();
        // Item khởi đầu (spec Item 5.2): rỗng ở phần này; spec Quán thêm nguyên liệu cho hướng dẫn nấu đầu tiên.
        [SerializeField] private ItemCount[] _startingItems = Array.Empty<ItemCount>();

        [Header("Lượt gacha của bài hướng dẫn (spec hành trình 5.1)")]
        [Tooltip("Luôn ra con này.")]
        [SerializeField] private CharacterDefinition _firstPullCharacter;
        [Tooltip("Lịch sử gacha ghi theo banner này.")]
        [SerializeField] private GachaBannerDefinition _firstPullBanner;

        public CurrencyAmount[] StartingCurrency => _startingCurrency;
        public CharacterDefinition[] StarterCharacters => _starterCharacters;
        public ItemCount[] StartingItems => _startingItems;
        public CharacterDefinition FirstPullCharacter => _firstPullCharacter;
        public GachaBannerDefinition FirstPullBanner => _firstPullBanner;
    }
}
