using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Phần HUD nổi trên một khách quen đang chờ (spec redesign 6.2, mockup 3): huy hiệu (IconicBadge_PH_48x48), tên, nút "Giúp",
    // vòng đếm ngược 5 phút. IconicWorldView đặt vị trí mỗi khung; chip không giữ luật.
    public class IconicChip : MonoBehaviour
    {
        [SerializeField] private Button _helpButton;
        [SerializeField] private Image _ring;
        [SerializeField] private Text _clockText;
        [SerializeField] private Text _nameText;

        public Button HelpButton => _helpButton;
        public IconicGuest Guest { get; private set; }

        public void Bind(IconicGuest guest)
        {
            Guest = guest;
            _nameText.text = guest.Definition.DisplayName;
        }

        public void Show(float remaining, float total)
        {
            _ring.fillAmount = total > 0f ? Mathf.Clamp01(remaining / total) : 0f;
            var seconds = Mathf.CeilToInt(remaining);
            // Chỉ viết chữ khi đổi giây (không cấp phát mỗi khung).
            if (seconds != _shownSeconds)
            {
                _shownSeconds = seconds;
                _clockText.text = IconicText.Clock(remaining);
            }
        }

        private int _shownSeconds = -1;
    }
}
