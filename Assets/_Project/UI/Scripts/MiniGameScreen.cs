using BunDauPeo.Restaurant;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Màn của một mini game: mở cho một khách iconic; MiniGameLauncher chọn màn theo MiniGameId của khách.
    public abstract class MiniGameScreen : MonoBehaviour
    {
        public abstract bool IsOpen { get; }
        public abstract void Open(IconicGuest guest);
    }
}
