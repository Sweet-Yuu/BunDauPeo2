using BunDauPeo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Một thẻ ở lưới trái màn Nhân vật. Chỉ vẽ; luật ở CharacterListRows / CharactersViewText.
    public class CharacterCardView : MonoBehaviour
    {
        private static readonly Color SelectedFrame = new(1f, 0.82f, 0.25f);
        // Chưa có chân dung thì ảnh là ô xám (hình tạm).
        private static readonly Color NoPortrait = new(0.54f, 0.56f, 0.61f);

        [SerializeField] private Button _button;
        [SerializeField] private Image _frame;
        [SerializeField] private Image _portrait;
        [SerializeField] private Text _name;
        // Chấm đỏ: nâng sao hoặc nâng cấp được (CharacterListRow.CanUpgrade).
        [SerializeField] private GameObject _upgradeDot;

        public Button Button => _button;

        public void Bind(CharacterListRow row, bool selected, CharacterIconInfo info)
        {
            var character = row.Character;
            gameObject.SetActive(true);
            // Viền: vàng khi đang chọn, còn lại màu độ hiếm (như ảnh mô phỏng).
            _frame.color = selected ? SelectedFrame : GachaViewText.RarityColor(character.Rarity);
            _portrait.sprite = character.Portrait;
            _portrait.color = character.Portrait != null ? Color.white : NoPortrait;
            _name.text = CharactersViewText.CardInfo(row, info);
            _upgradeDot.SetActive(row.CanUpgrade);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
