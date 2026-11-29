using BunDauPeo.Core;
using UnityEngine;

namespace BunDauPeo.Combat
{
    // Thứ tự mảng là thứ tự chapter; hợp các chapter phải đúng bằng StageCatalog (CombatConfig.Validate).
    [CreateAssetMenu(menuName = "BunDauPeo/Combat/Chapter Catalog")]
    public class ChapterCatalog : Catalog<ChapterDefinition>
    {
    }
}
