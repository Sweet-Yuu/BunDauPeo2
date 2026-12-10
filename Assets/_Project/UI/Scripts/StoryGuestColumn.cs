using System;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Cột của một khách ở trang Khách quen: chân dung, tên, mức, thanh điểm và 4 đoạn.
    public class StoryGuestColumn : MonoBehaviour
    {
        [SerializeField] private Image _portrait;
        [SerializeField] private Text _nameText;
        [SerializeField] private Text _levelText;
        [SerializeField] private Image _bar;
        [SerializeField] private StoryRowView[] _rows;

        public Image Portrait => _portrait;
        public Text NameText => _nameText;
        public Text LevelText => _levelText;
        public Image Bar => _bar;
        public StoryRowView[] Rows => _rows;

        public bool HasAllReferences => _portrait != null && _nameText != null && _levelText != null && _bar != null && _rows != null
                                         && Array.TrueForAll(_rows, r => r != null && r.HasAllReferences);
    }
}
