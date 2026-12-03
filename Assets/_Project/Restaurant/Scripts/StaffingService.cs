using System;
using BunDauPeo.Characters;
using BunDauPeo.Core;

namespace BunDauPeo.Restaurant
{
    public enum StaffAssignResult { Success, NotOwned, StaffFull, AlreadyStaff }

    // Người chơi chỉ thêm/gỡ nhân viên (tối đa MaxStaff); vai do RestaurantProfile tự xếp.
    public sealed class StaffingService
    {
        private readonly Roster _roster;
        private readonly RestaurantConfig _config;

        public StaffingService(Roster roster, RestaurantConfig config)
        {
            _roster = roster ?? throw new ArgumentNullException(nameof(roster));
            _config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public int Count => _roster.GetStaff().Count;

        public StaffAssignResult TryAdd(string characterId)
        {
            if (!IsOwned(characterId)) return StaffAssignResult.NotOwned;
            foreach (var staff in _roster.GetStaff())
                if (staff.Id == characterId) return StaffAssignResult.AlreadyStaff;
            if (Count >= _config.MaxStaff) return StaffAssignResult.StaffFull;

            // Role chỉ để save cũ đọc được; giá trị cố định vì người chơi không chọn vai nữa.
            _roster.AssignStaff(characterId, StaffRole.Cook);
            return StaffAssignResult.Success;
        }

        public bool Remove(string characterId) => _roster.RemoveStaff(characterId);

        // Roster.IsOwned chỉ xét save; GetOwned bỏ qua Id không có trong catalog, nên AssignStaff không thể từ chối vì lý do đó.
        private bool IsOwned(string characterId)
        {
            foreach (var character in _roster.GetOwned())
                if (character.Id == characterId) return true;
            return false;
        }
    }
}
