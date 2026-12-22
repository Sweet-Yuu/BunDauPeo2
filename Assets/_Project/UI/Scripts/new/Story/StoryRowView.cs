using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Một đoạn cốt truyện trong cột khách (trang Khách quen của màn Cốt truyện): tên đoạn, nút Xem / Xem lại, dấu Mới, ghi chú mức cần đạt.
    public class StoryRowView : MonoBehaviour
    {
        [SerializeField] private Image _back;
        [SerializeField] private Text _partText;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _statusText;
        [SerializeField] private Button _playButton;
        [SerializeField] private Text _playLabel;
        [SerializeField] private GameObject _newBadge;

        public Image Back => _back;
        public Text PartText => _partText;
        public Text TitleText => _titleText;
        public Text StatusText => _statusText;
        public Button PlayButton => _playButton;
        public Text PlayLabel => _playLabel;
        public GameObject NewBadge => _newBadge;

        public bool HasAllReferences => _back != null && _partText != null && _titleText != null && _statusText != null && _playButton != null
                                         && _playLabel != null && _newBadge != null;
    }
}
