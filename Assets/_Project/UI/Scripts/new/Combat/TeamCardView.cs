using BunDauPeo.Characters;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Thẻ một nhân vật trong lưới chọn đội: chân dung ô vuông, tên, độ hiếm kèm sao, nhãn "Quán: <vai>"; dấu tích khi đã trong đội.
    public class TeamCardView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _frame;
        [SerializeField] private Image _portrait;
        [SerializeField] private Text _name;
        [SerializeField] private Text _info;
        [SerializeField] private GameObject _check;

        public Button Button => _button;
        public TeamSelectRow Row { get; private set; }
        public bool HasRow { get; private set; }

        public void Bind(TeamSelectRow row)
        {
            Row = row;
            HasRow = true;
            var character = row.Character;
            gameObject.SetActive(true);
            _name.text = string.IsNullOrEmpty(character.DisplayName) ? character.Id : character.DisplayName;
            _info.text = $"{character.Rarity} {new string('★', row.Stars)}";
            _check.SetActive(row.InTeam);
        }

        public void Hide()
        {
            HasRow = false;
            gameObject.SetActive(false);
        }
    }
}
