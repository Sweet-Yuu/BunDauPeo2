using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Tham chiếu của prefab Resources/WaitOverlay (dựng bằng OverlayPrefabBuilder).
    public class WaitOverlayView : MonoBehaviour
    {
        [SerializeField] private GameObject _blocker;
        [SerializeField] private GameObject _spinner;
        [SerializeField] private GameObject _label;
        [SerializeField] private Text _text;

        public GameObject Blocker => _blocker;
        public GameObject Spinner => _spinner;
        public GameObject Label => _label;
        public Text Text => _text;
    }
}
