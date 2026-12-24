using BunDauPeo.Characters;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Ô thông tin bên trái: quân đang chọn hoặc địch đang xem. Class ghi bằng chữ ở đây, không vẽ lên mèo (user).
    public sealed class ChessUnitCard : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private Image _frame;
        [SerializeField] private Image _picture;
        [SerializeField] private Text _name;
        [SerializeField] private Image _hpFill;
        [SerializeField] private Text _classLine;
        [SerializeField] private Text _statLine;
        [SerializeField] private Text _statusLine;

        public void Show(ChessPiece piece, CharacterDefinition character, int enemyLevel)
        {
            _root.SetActive(piece != null);
            if (piece == null) return;
            var palette = UiPalette.Current.Chess;
            var enemy = piece.Side == (int)ChessSide.Enemy;
            _frame.color = enemy ? palette.EnemyFrame : palette.PlayerFrame;
            var idle = character.Animations != null ? character.Animations.Idle : null;
            if (idle != null && idle.Frames.Count > 0) _picture.sprite = idle.Frames[0];
            _picture.color = enemy ? palette.EnemyCat : palette.PlayerCat;
            _picture.rectTransform.localScale = new Vector3(enemy ? -1f : 1f, 1f, 1f);
            _name.text = enemy ? UiText.Format("chess.enemy_name", character.DisplayName, enemyLevel) : character.DisplayName;
            _hpFill.fillAmount = (float)piece.Hp / piece.MaxHp;
            _hpFill.color = enemy ? palette.EnemyHp : palette.PlayerHp;
            _classLine.text = ChessViewText.ClassLine(piece);
            _statLine.text = ChessViewText.StatLine(piece);
            _statusLine.text = ChessViewText.StatusLine(piece);
        }
    }
}
