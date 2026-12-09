using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Thẻ một khách ở cột trái Hồ sơ khách quen (mockup 6): hình, tên, mức. Bấm để xem chi tiết; viền vàng khi đang chọn.
    public class GuestProfileRow : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _portrait;
        [SerializeField] private Image _frame;
        [SerializeField] private Text _nameText;
        [SerializeField] private Text _levelText;

        public Button Button => _button;
        public Image Portrait => _portrait;
        public Image Frame => _frame;
        public Text NameText => _nameText;
        public Text LevelText => _levelText;
    }
}
