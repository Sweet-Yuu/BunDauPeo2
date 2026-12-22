using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Core;
using UnityEngine;

namespace BunDauPeo.Characters
{
    // Nơi duy nhất sửa danh sách nhân vật, đội và nhân vật trong quán (cast); thao tác thẳng trên PlayerSave như Wallet.
    public sealed class Roster
    {
        public const int MaxBattleTeamSize = 5;

        private readonly PlayerSave _save;
        private readonly CharacterCatalog _catalog;

        public event Action Changed;

        public Roster(PlayerSave save, CharacterCatalog catalog)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));

            // Id lạ được giữ nguyên trong save để khôi phục khi SO quay lại, nên chỉ cảnh báo, không xoá.
            var warned = new HashSet<string>();
            foreach (var id in _save.OwnedCharacterIds) WarnIfUnknown(id, warned);
            foreach (var id in _save.BattleTeam) WarnIfUnknown(id, warned);

            // Di trú một lần: save cũ có Staff thì chép sang cast rồi xoá Staff. Không cắt theo MaxCast ở đây (không mất id); GetCast cắt lúc đọc.
#pragma warning disable CS0618
            if (_save.Staff.Count > 0)
            {
                _save.RestaurantCast = _save.Staff.Select(s => s.CharacterId).Distinct().ToList();
                _save.RestaurantCastCustomized = true;
                _save.Staff = new List<StaffAssignment>();
            }
#pragma warning restore CS0618
            foreach (var id in _save.RestaurantCast) WarnIfUnknown(id, warned);
        }

        // Gọi khi save bị thay từ bên ngoài (reset), để view nghe Changed vẽ lại.
        public void NotifyChanged() => Changed.SafeInvoke();

        public bool IsOwned(string id) => id != null && _save.OwnedCharacterIds.Contains(id);

        // internal: server giữ danh sách này; code game không được ghi thẳng (chỉ ServerStateApplier và test).
        internal bool Add(string id)
        {
            if (!_catalog.TryGet(id, out _) || IsOwned(id)) return false;
            _save.OwnedCharacterIds.Add(id);
            Changed.SafeInvoke();
            return true;
        }

        internal bool AddFragments(string id, long count)
        {
            if (count <= 0 || !IsOwned(id) || !_catalog.TryGet(id, out _)) return false;

            var index = _save.Fragments.FindIndex(f => f.CharacterId == id);
            if (index < 0)
            {
                _save.Fragments.Add(new FragmentCount { CharacterId = id, Count = count });
            }
            else
            {
                var current = _save.Fragments[index].Count;
                var updated = current > long.MaxValue - count ? long.MaxValue : current + count;
                _save.Fragments[index] = new FragmentCount { CharacterId = id, Count = updated };
            }

            Changed.SafeInvoke();
            return true;
        }

        // Như Add: chỉ test.
        internal bool SpendFragments(string id, long count)
        {
            if (count <= 0 || id == null) return false;

            var index = _save.Fragments.FindIndex(f => f.CharacterId == id);
            if (index < 0 || _save.Fragments[index].Count < count) return false;

            _save.Fragments[index] = new FragmentCount { CharacterId = id, Count = _save.Fragments[index].Count - count };
            Changed.SafeInvoke();
            return true;
        }

        public long GetFragments(string id)
        {
            if (id == null) return 0;
            var index = _save.Fragments.FindIndex(f => f.CharacterId == id);
            return index < 0 ? 0 : _save.Fragments[index].Count;
        }

        public bool AddToTeam(string id)
        {
            // Vừa ở đội vừa ở quán được (user 2026-12-03): không gỡ khỏi cast.
            if (!IsOwned(id) || !_catalog.TryGet(id, out _)) return false;
            if (_save.BattleTeam.Contains(id) || _save.BattleTeam.Count >= MaxBattleTeamSize) return false;

            _save.BattleTeam.Add(id);
            Changed.SafeInvoke();
            return true;
        }

        public bool RemoveFromTeam(string id)
        {
            if (_save.BattleTeam.RemoveAll(x => x == id) == 0) return false;
            Changed.SafeInvoke();
            return true;
        }

        // Chọn đội dở rồi Huỷ: trả đội về như lúc mở.
        public TeamSnapshot SnapshotTeam() => new(_save.BattleTeam.ToArray());

        public void RestoreTeam(TeamSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));

            // Save có thể đã bị ghi đè từ lúc chụp (Reset): id không còn sở hữu không được quay lại (D-005).
            var team = snapshot.Team.Where(IsOwned).ToList();
            if (team.SequenceEqual(_save.BattleTeam)) return;

            _save.BattleTeam.Clear();
            _save.BattleTeam.AddRange(team);
            Changed.SafeInvoke();
        }

        public sealed class TeamSnapshot
        {
            internal TeamSnapshot(string[] team) => Team = team;

            internal string[] Team { get; }
        }

        // Test cần biết cast đã tuỳ chỉnh chưa (chưa thì SetCast/AddToCast bắt đầu từ danh sách rỗng).
        internal bool CastCustomized => _save.RestaurantCastCustomized;

        // Chưa từng chọn (Customized = false): tự lấy các nhân vật sở hữu đầu tiên theo thứ tự nhận. Id lạ hoặc không còn sở hữu bị bỏ qua khi đọc.
        private List<string> CastIds => _save.RestaurantCastCustomized ? _save.RestaurantCast : _save.OwnedCharacterIds;

        // Tối đa max nhân vật, theo thứ tự đã chọn.
        public IReadOnlyList<CharacterDefinition> GetCast(int max)
        {
            var result = new List<CharacterDefinition>();
            foreach (var id in CastIds)
            {
                if (result.Count >= max) break;
                if (IsOwned(id) && _catalog.TryGet(id, out var definition)) result.Add(definition);
            }

            return result;
        }

        // Như GetCast nhưng không cấp phát: dùng được ở đường chạy mỗi khung.
        public int CastCount(int max)
        {
            var ids = CastIds;
            var count = 0;
            for (var i = 0; i < ids.Count && count < max; i++)
                if (IsOwned(ids[i]) && _catalog.TryGet(ids[i], out _)) count++;
            return count;
        }

        // Popup Xếp nhân vật: ghi đúng danh sách người chơi chọn (lọc id lạ/chưa sở hữu, bỏ trùng) và đánh dấu đã tuỳ chỉnh.
        public void SetCast(IEnumerable<string> ids)
        {
            _save.RestaurantCast = ids.Where(id => IsOwned(id) && _catalog.TryGet(id, out _)).Distinct().ToList();
            _save.RestaurantCastCustomized = true;
            Changed.SafeInvoke();
        }

        public IReadOnlyList<CharacterDefinition> GetOwned() => Resolve(_save.OwnedCharacterIds);

        public IReadOnlyList<CharacterDefinition> GetBattleTeam() => Resolve(_save.BattleTeam);

        private List<CharacterDefinition> Resolve(List<string> ids)
        {
            var result = new List<CharacterDefinition>(ids.Count);
            foreach (var id in ids)
                if (_catalog.TryGet(id, out var definition)) result.Add(definition);
            return result;
        }

        private void WarnIfUnknown(string id, HashSet<string> warned)
        {
            if (!_catalog.TryGet(id, out _) && warned.Add(id ?? string.Empty))
                Debug.LogWarning($"Roster: id '{id}' is not in the catalog; kept in save but ignored.");
        }
    }
}
