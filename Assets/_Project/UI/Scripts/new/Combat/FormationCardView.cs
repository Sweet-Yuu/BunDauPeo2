using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Một thẻ mèo ở màn Đội hình. Không vẽ biểu tượng class lên mèo (user): class là một dòng chữ.
    public sealed class FormationCardView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private FormationDrag _drag;
        [SerializeField] private Image _back;
        [SerializeField] private Image _picture;
        [SerializeField] private Text _name;
        [SerializeField] private Text _classText;
        [SerializeField] private GameObject _placedTag;

        public Button Button => _button;
        public FormationDrag Drag => _drag;
        public FormationRow Row { get; private set; }

        public void Bind(FormationRow row, bool selected)
        {
            Row = row;
            var palette = UiPalette.Current.Chess;
            _back.color = selected ? palette.CardSelected : row.Owned ? palette.CardOwned : palette.CardMissing;
            _picture.sprite = ChessUnitCard.PictureOf(row.Character);
            _picture.color = row.Owned ? palette.PlayerCat : palette.CatMissing;
            _name.text = row.Character.DisplayName;
            _classText.text = ChessViewText.ClassName((int)row.Character.ChessClass);
            _placedTag.SetActive(row.Placed);
        }
    }
}
