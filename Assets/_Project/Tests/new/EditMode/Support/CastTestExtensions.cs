using System.Linq;
using BunDauPeo.Characters;

namespace BunDauPeo.Tests
{
    internal static class CastTestExtensions
    {
        // Thêm một nhân vật đã có vào cast; cast chưa tuỳ chỉnh thì bắt đầu từ rỗng (không phải danh sách tự lấy).
        public static bool AddToCast(this Roster roster, string id)
        {
            var ids = roster.CastCustomized ? roster.GetCast(int.MaxValue).Select(c => c.Id).ToList() : new System.Collections.Generic.List<string>();
            if (!roster.IsOwned(id) || ids.Contains(id)) return false;
            ids.Add(id);
            roster.SetCast(ids);
            return roster.GetCast(int.MaxValue).Any(c => c.Id == id);
        }
    }
}
