using System;
using BunDauPeo.Characters;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Ô thông tin bên trái: quân đang chọn hoặc địch đang xem. Class ghi bằng chữ ở đây, không vẽ biểu tượng lên mèo (user).
    public sealed class ChessUnitCard : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private Image _frame;
        [SerializeField] private Image _picture;
        [SerializeField] private Text _name;
        [SerializeField] private Text _classText;
        [SerializeField] private Image _hpFill;
        [SerializeField] private Text _hpText;
        [SerializeField] private Text _statLine;
        [SerializeField, Tooltip("Mỗi trạng thái một ô, thừa thì ẩn")] private ChessStatusIcon[] _statuses;
        [SerializeField] private GameObject _noStatus;

        public void Init(Action<ChessStatus, RectTransform> holdStatus, Action release)
        {
            foreach (var icon in _statuses) icon.Init(holdStatus, release);
        }

        public void Show(ChessPiece piece, CharacterDefinition character, int enemyLevel)
        {
            _root.SetActive(piece != null);
            if (piece == null) return;
            var palette = UiPalette.Current.Chess;
            var enemy = piece.Side == (int)ChessSide.Enemy;
            _frame.color = enemy ? palette.EnemyFrame : palette.PlayerFrame;
            _picture.sprite = PictureOf(character);
            _picture.color = enemy ? palette.EnemyCat : palette.PlayerCat;
            _picture.rectTransform.localScale = new Vector3(enemy ? -1f : 1f, 1f, 1f);
            _name.text = enemy ? UiText.Format("chess.enemy_name", character.DisplayName, enemyLevel) : character.DisplayName;
            _classText.text = ChessViewText.ClassName(piece.Class);
            _classText.color = palette.ClassText((ChessClass)piece.Class);
            _hpFill.fillAmount = (float)piece.Hp / piece.MaxHp;
            _hpFill.color = enemy ? palette.EnemyHp : palette.PlayerHp;
            _hpText.text = $"{piece.Hp} / {piece.MaxHp}";
            _statLine.text = UiText.Format("chess.card_stats", piece.Attack, piece.Crit);
            // shortcut: nhiều hơn số ô có sẵn (10) thì chỉ hiện các trạng thái đầu; thêm ô trong builder khi có đội chồng được hơn thế.
            for (var i = 0; i < _statuses.Length; i++) _statuses[i].Show(i < piece.Statuses.Count ? piece.Statuses[i] : null);
            _noStatus.SetActive(piece.Statuses.Count == 0);
        }

        // Khung đứng đầu tiên; mèo chưa có hoạt ảnh thì dùng ảnh chân dung.
        public static Sprite PictureOf(CharacterDefinition character)
        {
            var idle = character.Animations != null ? character.Animations.Idle : null;
            return idle != null && idle.Frames.Count > 0 ? idle.Frames[0] : character.Portrait;
        }
    }
}
