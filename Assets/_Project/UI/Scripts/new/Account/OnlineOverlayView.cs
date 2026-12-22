using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Tham chiếu của prefab Resources/OnlineOverlay (dựng bằng OverlayPrefabBuilder). Bố cục chữ hai kiểu: có nút và không nút (Cần cập nhật).
    public class OnlineOverlayView : MonoBehaviour
    {
        [SerializeField] private GameObject _dim;
        [SerializeField] private Text _title;
        [SerializeField] private Text _body;
        [SerializeField] private Button _button;
        [SerializeField] private Text _buttonLabel;
        [SerializeField] private Vector2 _bodyPosWithButton;
        [SerializeField] private Vector2 _bodySizeWithButton;
        [SerializeField] private Vector2 _bodyPosNoButton;
        [SerializeField] private Vector2 _bodySizeNoButton;

        public GameObject Dim => _dim;
        public Text Title => _title;
        public Text Body => _body;
        public Button Button => _button;
        public Text ButtonLabel => _buttonLabel;

        public void LayoutBody(bool withButton)
        {
            _body.rectTransform.anchoredPosition = withButton ? _bodyPosWithButton : _bodyPosNoButton;
            _body.rectTransform.sizeDelta = withButton ? _bodySizeWithButton : _bodySizeNoButton;
        }
    }
}
