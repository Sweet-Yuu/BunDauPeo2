using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Items;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Một khung thưởng ở thông tin màn (Cố định hoặc Một lần): tối đa 4 ô, tiền là ô màu, Item có hình. Đã nhận thì cả khung mờ đi.
    public sealed class RewardPanel : MonoBehaviour
    {
        public const int MaxCells = 4;
        private const float ClaimedAlpha = 0.55f;

        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Text _title;
        [SerializeField] private GameObject[] _cells;
        [SerializeField] private Image[] _icons;
        [SerializeField] private Text[] _labels;

        public bool Claimed => _group.alpha < 1f;

        // shortcut: quá 4 món thì chỉ hiện 4 ô đầu; nới khi có màn thưởng nhiều loại hơn.
        public void Show(string title, IReadOnlyList<CurrencyAmount> money, IReadOnlyList<ItemCount> items, bool claimed)
        {
            _group.alpha = claimed ? ClaimedAlpha : 1f;
            _title.text = claimed ? $"{title} · {UiText.Get("stage.reward_claimed")}" : title;
            ServiceLocator.TryGet(out ItemLookup lookup);
            for (var i = 0; i < MaxCells; i++)
            {
                var item = i - money.Count;
                _cells[i].SetActive(item < items.Count);
                if (item >= items.Count) continue;
                if (item < 0)
                {
                    _icons[i].sprite = null;
                    _icons[i].color = CombatViewText.CurrencyColor(money[i].Type);
                    _labels[i].text = $"{CombatViewText.CurrencyName(money[i].Type)} {InventoryText.CountOf(money[i].Amount)}";
                    continue;
                }

                var definition = lookup?.Find(items[item].Id);
                _icons[i].sprite = definition != null ? definition.Icon : null;
                _icons[i].color = Color.white;
                _labels[i].text = InventoryText.Line(definition, items[item].Id, items[item].Count);
            }
        }
    }
}
