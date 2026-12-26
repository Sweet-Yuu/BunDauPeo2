using System;

namespace BunDauPeo.Core
{
    // Level là cấp đã lưu (có thể cao hơn cấp hiệu lực); không phải số lần nâng. Exp là phần dư trên thanh; Ascension là số lần đã thăng cấp.
    [Serializable]
    public struct CharacterLevelEntry
    {
        public string CharacterId;
        public int Level;
        public long Exp;
        public int Ascension;
    }
}
