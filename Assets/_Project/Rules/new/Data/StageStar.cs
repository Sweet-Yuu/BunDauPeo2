using System;

namespace BunDauPeo.Core
{
    // Sao tốt nhất của một màn (Combat 2, phương án B): server giữ, PlayerSave chỉ chép. JsonUtility không có Dictionary nên dùng List.
    [Serializable]
    public struct StageStar
    {
        public string Id;
        public int Stars;
    }
}
