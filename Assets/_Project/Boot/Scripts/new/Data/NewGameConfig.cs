using System;
using BunDauPeo.Characters;
using BunDauPeo.Core;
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

        public CurrencyAmount[] StartingCurrency => _startingCurrency;
        public CharacterDefinition[] StarterCharacters => _starterCharacters;
        public ItemCount[] StartingItems => _startingItems;
    }
}
