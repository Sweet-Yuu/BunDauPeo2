using BunDauPeo.Core;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Một con mèo trong cảnh phóng to: tên ở trên, máu ở dưới, số sát thương ở bên ngoài.
    public sealed class DuelSideView : MonoBehaviour
    {
        [SerializeField] private Image _cat;
        [SerializeField] private FramePlayer _frames;
        [SerializeField] private Text _name;
        [SerializeField] private Image _hpFill;
        [SerializeField] private Text _hpText;
        [SerializeField] private FramePlayer _fx;
        [SerializeField] private Text _damage;
        [SerializeField] private GameObject _crit;

        private ChessPieceView _piece;
        private int _hp;

        public void Show(ChessPieceView piece)
        {
            var palette = UiPalette.Current.Chess;
            _piece = piece;
            _hp = piece.Hp;
            _cat.sprite = ChessUnitCard.PictureOf(piece.Character);
            _cat.color = piece.Enemy ? palette.EnemyCat : palette.PlayerCat;
            _name.text = piece.Enemy ? UiText.Format("chess.duel_enemy", piece.Character.DisplayName) : piece.Character.DisplayName;
            _hpFill.color = piece.Enemy ? palette.EnemyHp : palette.PlayerHp;
            ShowHp();
            _fx.gameObject.SetActive(false);
            _damage.gameObject.SetActive(false);
            _crit.SetActive(false);
            Idle();
        }

        public void Attack(float speed)
        {
            var clips = _piece.Character.Animations;
            if (clips != null) _frames.Play(clips.Attack, speed, Idle);
        }

        public void Hurt(ChessEvent hit, FrameClip fx, float speed)
        {
            _hp = Mathf.Max(0, _hp - hit.Value);
            ShowHp();
            _damage.text = $"−{hit.Value}";
            _damage.gameObject.SetActive(true);
            _crit.SetActive(hit.Crit);
            var clips = _piece.Character.Animations;
            if (clips != null) _frames.Play(clips.Hurt, speed, Idle);
            _fx.gameObject.SetActive(true);
            _fx.Play(fx, speed, () => _fx.gameObject.SetActive(false));
        }

        private void Idle()
        {
            var clips = _piece.Character.Animations;
            if (clips != null) _frames.Play(clips.Idle, 1f);
        }

        private void ShowHp()
        {
            _hpFill.fillAmount = (float)_hp / _piece.MaxHp;
            _hpText.text = $"{_hp}/{_piece.MaxHp}";
        }
    }
}
