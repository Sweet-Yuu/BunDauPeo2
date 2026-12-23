using System;
using System.Collections.Generic;
using BunDauPeo.Rules;

namespace BunDauPeo.Core
{
    // Bản chép Item và thư thưởng của server để UI đọc (spec Item 8.2). Đọc thẳng PlayerSave nên Reset và áp state không để lại số cũ.
    public sealed class Inventory
    {
        private readonly PlayerSave _save;
        private readonly Func<string, ItemGroup?> _groupOf;

        // groupOf trả null cho Id lạ (server mới hơn máy): vẫn hiện được, không tính trần.
        public Inventory(PlayerSave save, Func<string, ItemGroup?> groupOf, int ingredientCap)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _groupOf = groupOf ?? throw new ArgumentNullException(nameof(groupOf));
            IngredientCap = ingredientCap;
        }

        public event Action Changed;

        public int IngredientCap { get; }
        public IReadOnlyList<ItemCount> All => _save.Items;
        public IReadOnlyList<RewardMail> Mails => _save.RewardMails;
        public bool IsFull => IngredientsUsed >= IngredientCap;

        public long IngredientsUsed
        {
            get
            {
                long used = 0;
                foreach (var line in _save.Items)
                    if (_groupOf(line.Id) is { } group && ItemGroups.CountsTowardCap(group)) used += line.Count;
                return used;
            }
        }

        public long Count(string id)
        {
            foreach (var line in _save.Items)
                if (line.Id == id) return line.Count;
            return 0;
        }

        public void NotifyChanged() => Changed.SafeInvoke();
    }
}
