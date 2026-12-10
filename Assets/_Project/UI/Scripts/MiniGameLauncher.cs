using BunDauPeo.Restaurant;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Cầu nối giữa popup giới thiệu / view quán và ba màn trò: Open theo id trò, IsOpen khi bất kỳ màn nào đang mở.
    public class MiniGameLauncher : MonoBehaviour
    {
        // Phần tử i là màn của trò có id _ids[i] ("memory", "connect", "wordle").
        [SerializeField] private string[] _ids;
        [SerializeField] private MiniGameScreen[] _screens;

        public bool IsOpen
        {
            get
            {
                if (_screens == null) return false;
                foreach (var screen in _screens) if (screen != null && screen.IsOpen) return true;
                return false;
            }
        }

        // false nếu không có màn cho id (khách phải được trả về trạng thái chờ ở nơi gọi).
        public bool Open(IconicGuest guest)
        {
            if (_ids == null || _screens == null || guest == null) return false;
            var id = guest.Definition.MiniGameId;
            for (var i = 0; i < _ids.Length && i < _screens.Length; i++)
            {
                if (_ids[i] != id || _screens[i] == null) continue;
                _screens[i].Open(guest);
                return true;
            }
            Debug.LogError($"{nameof(MiniGameLauncher)}: no screen for mini game '{id}'.", this);
            return false;
        }
    }
}
