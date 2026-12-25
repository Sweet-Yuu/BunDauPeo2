using System;

namespace BunDauPeo.Characters
{
    // Máu và Tấn công của một nhân vật ở trận cờ, đã tính cấp và sao (GrowthStats).
    public struct CombatStats
    {
        public int HP;
        public int Attack;
    }

    [Serializable]
    public struct RestaurantStats
    {
        public int Cooking;
        public int Serving;
        public int Cashier;
    }
}
