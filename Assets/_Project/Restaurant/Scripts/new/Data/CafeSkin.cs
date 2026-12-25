using UnityEngine;

namespace BunDauPeo.Restaurant
{
    // Bộ nền của quán: đổi cả bộ là đổi sàn, hai tường sau và cửa sổ, không đụng bố cục (spec Quán 3.6).
    [CreateAssetMenu(menuName = "BunDauPeo/Cafe/Skin")]
    public class CafeSkin : ScriptableObject
    {
        [SerializeField] private Sprite _floor;
        [SerializeField] private Sprite _wallLeft;
        [SerializeField] private Sprite _wallRight;
        [SerializeField] private Sprite _window;

        public Sprite Floor => _floor;
        public Sprite WallLeft => _wallLeft;
        public Sprite WallRight => _wallRight;
        public Sprite Window => _window;
    }
}
