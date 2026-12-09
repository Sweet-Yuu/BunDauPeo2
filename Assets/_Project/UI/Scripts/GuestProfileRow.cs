using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Một hàng của Hồ sơ khách quen; GuestProfilePage nhân bản từ hàng mẫu.
    public class GuestProfileRow : MonoBehaviour
    {
        [SerializeField] private Text _nameText;
        [SerializeField] private Text _levelText;
        [SerializeField] private Text _pointsText;
        [SerializeField] private Image _bar;
        [SerializeField] private Text _storyText;

        public Text NameText => _nameText;
        public Text LevelText => _levelText;
        public Text PointsText => _pointsText;
        public Image Bar => _bar;
        public Text StoryText => _storyText;
    }
}
