using BunDauPeo.Core;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Items
{
    // Một Item (spec Item 5.1). Id dạng item_<tên>, không đổi sau khi phát hành (server và save dùng).
    // Chữ ở bảng UI: NameKey, DescKey, SourceKey (dòng "Nhận từ"). Icon chỉ máy dùng.
    [CreateAssetMenu(menuName = "BunDauPeo/Items/Item Definition")]
    public class ItemDefinition : GameDefinition
    {
        [SerializeField] private ItemGroup _group;
        [SerializeField] private ItemRarity _rarity;
        [SerializeField] private string _nameKey = "";
        [SerializeField] private string _descKey = "";
        [SerializeField] private string _sourceKey = "";
        [SerializeField] private Sprite _icon;
        // Chỉ nhóm Fragment: nhân vật mà mảnh thuộc về.
        [SerializeField] private string _characterId = "";
        [Tooltip("Chỉ nhóm Exp Potion: EXP một lọ cho mèo.")]
        [SerializeField] private int _expValue;

        public ItemGroup Group => _group;
        public ItemRarity Rarity => _rarity;
        public string NameKey => _nameKey;
        public string DescKey => _descKey;
        public string SourceKey => _sourceKey;
        public Sprite Icon => _icon;
        public string CharacterId => _characterId;
        public int ExpValue => _expValue;
    }
}
