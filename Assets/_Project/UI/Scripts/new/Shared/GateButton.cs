using BunDauPeo.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Gắn cạnh Button của tính năng mở dần (spec hành trình 3.3): chưa mở thì tô tối cả nút và bấm vào chỉ báo cách mở;
    // vừa mở thì có chấm đỏ tới lần bấm đầu. Mở scene không qua Boot thì nút như thường.
    [RequireComponent(typeof(Button))]
    public class GateButton : MonoBehaviour, IPointerClickHandler
    {
        [Tooltip("Id ở FeatureRules.")]
        [SerializeField] private string _featureId = "";
        [SerializeField] private HubNav _hub;
        [SerializeField] private GameObject _newDot;

        private FeatureGate _gate;
        private Button _button;
        private ColorBlock _openColors;

        public string FeatureId => _featureId;

        private void OnEnable()
        {
            if (!ServiceLocator.TryGet(out _gate)) return;
            if (_button == null)
            {
                _button = GetComponent<Button>();
                _openColors = _button.colors;
            }

            _gate.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            // Giữ _gate: nút banner tự tắt cùng sảnh ngay trong cú bấm, OnPointerClick chạy sau vẫn phải ghi đã xem.
            if (_gate != null) _gate.Changed -= Refresh;
        }

        private void Refresh()
        {
            var open = _gate.IsOpen(_featureId);
            var tint = open ? Color.white : UiPalette.Current.Hub.LockedTint;
            var colors = _openColors;
            if (!open) colors.disabledColor = tint;
            _button.colors = colors;
            _button.interactable = open;
            // Nhân màu ở CanvasRenderer: màu gốc của hình và chữ còn nguyên cho script khác và Inspector.
            foreach (var graphic in GetComponentsInChildren<Graphic>(true)) graphic.canvasRenderer.SetColor(tint);
            if (_newDot != null) _newDot.SetActive(_gate.IsNew(_featureId));
        }

        // Nút tắt không bắn onClick nhưng vẫn nhận cú bấm ở đây.
        public void OnPointerClick(PointerEventData eventData)
        {
            if (_gate == null) return;
            if (_gate.IsOpen(_featureId)) _gate.MarkSeen(_featureId);
            else if (_hub != null) _hub.ShowHint(_gate.Hint(_featureId));
        }
    }
}
