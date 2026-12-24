using BunDauPeo.Characters;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Thông tin một mèo ở màn Đội hình (spec Trận cờ 6, khung A2): chỉ số ở cấp đang có, cách đi, bốn chiêu. Đóng bằng ✕ hoặc chạm ra ngoài.
    public sealed class UnitInfoPanel : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private Image _frame;
        [SerializeField] private Image _picture;
        [SerializeField] private Text _name;
        [SerializeField] private Text _classLine;
        [SerializeField] private Text _statLine;
        [SerializeField] private Text _moveLine;
        [SerializeField, Tooltip("4 dòng: 3 Kĩ năng rồi Ulti")] private Image[] _skillIcons;
        [SerializeField] private Text[] _skillNames;
        [SerializeField] private Text[] _skillLines;
        [SerializeField] private Button _closeButton;
        [SerializeField, Tooltip("Vùng chạm ngoài hộp")] private Button _outsideButton;

        public bool IsOpen => _root.activeSelf;

        public void Show(ChessPiece piece, CharacterDefinition character, int level)
        {
            if (piece == null || character == null) return;
            var palette = UiPalette.Current.Chess;
            var enemy = piece.Side == (int)ChessSide.Enemy;
            _frame.color = enemy ? palette.EnemyFrame : palette.PlayerFrame;
            _picture.sprite = ChessUnitCard.PictureOf(character);
            _picture.color = enemy ? palette.EnemyCat : palette.PlayerCat;
            _name.text = UiText.Format(enemy ? "chess.enemy_name" : "formation.name_level", character.DisplayName, level);
            _classLine.text = ChessViewText.ClassLine(piece);
            _statLine.text = ChessViewText.StatLine(piece);
            _moveLine.text = UiText.Get($"formation.move_{((ChessClass)piece.Class).ToString().ToLowerInvariant()}");
            for (var i = 0; i < _skillNames.Length; i++)
            {
                var skill = ChessViewText.SkillAt(character, false, i);
                _skillIcons[i].enabled = skill != null && skill.Icon != null;
                _skillIcons[i].sprite = skill != null ? skill.Icon : null;
                _skillNames[i].text = skill != null ? skill.DisplayName : "";
                _skillLines[i].text = skill != null ? skill.Description : "";
            }

            _root.SetActive(true);
        }

        public void Close() => _root.SetActive(false);

        private void OnEnable()
        {
            _closeButton.onClick.AddListener(Close);
            _outsideButton.onClick.AddListener(Close);
        }

        private void OnDisable()
        {
            _closeButton.onClick.RemoveListener(Close);
            _outsideButton.onClick.RemoveListener(Close);
        }
    }
}
