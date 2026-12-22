using BunDauPeo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Một thẻ ở lưới trái màn Nhân vật. Chỉ vẽ; luật ở CharacterListRows / CharactersViewText.
    public class CharacterCardView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _frame;
        [SerializeField] private Image _portrait;
        [SerializeField] private Text _name;
        // Chấm đỏ: chỉ khi đủ mảnh nâng sao (CharacterListRow.CanStarUp).
        [SerializeField] private GameObject _upgradeDot;

        public Button Button => _button;

        public void Bind(CharacterListRow row, bool selected, CharacterIconInfo info)
        {
            var character = row.Character;
            gameObject.SetActive(true);
            _portrait.sprite = character.Portrait;
            _name.text = CharactersViewText.CardInfo(row, info);
            _upgradeDot.SetActive(row.CanStarUp);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
