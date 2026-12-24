using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Màn Thua của trận cờ (spec Trận cờ 6, khung H): lý do thua, tối đa 4 gợi ý tăng sức mạnh kèm nút Đi, ba nút. Nằm ở object gốc của màn này.
    public sealed class ChessLoseView : MonoBehaviour
    {
        public const int TipCount = 4;

        [SerializeField] private Text _reason;
        [SerializeField] private Image _picture;
        [SerializeField] private GameObject[] _tipRows;
        [SerializeField] private Text[] _tipTitles;
        [SerializeField] private Text[] _tipDetails;
        [SerializeField] private Button[] _tipGoButtons;
        [SerializeField] private Text _noTips;
        [SerializeField] private Button _mapButton;
        [SerializeField] private Button _formationButton;
        [SerializeField] private Button _retryButton;
        [SerializeField] private Text _retryNote;

        public void Init(Action toMap, Action toFormation, Action retry, Action<int> go)
        {
            _mapButton.onClick.AddListener(() => toMap());
            _formationButton.onClick.AddListener(() => toFormation());
            _retryButton.onClick.AddListener(() => retry());
            for (var i = 0; i < _tipGoButtons.Length; i++)
            {
                var index = i;
                _tipGoButtons[i].onClick.AddListener(() => go(index));
            }
        }

        // canRetry false (trận thử, không đủ thể lực): nút Đánh lại mờ, dòng dưới nói vì sao.
        public void Show(string reason, Sprite picture, IReadOnlyList<(string Title, string Detail)> tips, bool canRetry, bool canFormation, string retryNote)
        {
            _reason.text = reason;
            _picture.sprite = picture;
            _picture.enabled = picture != null;
            for (var i = 0; i < _tipRows.Length; i++)
            {
                var on = i < tips.Count;
                _tipRows[i].SetActive(on);
                if (!on) continue;
                _tipTitles[i].text = tips[i].Title;
                _tipDetails[i].text = tips[i].Detail;
            }

            _noTips.gameObject.SetActive(tips.Count == 0);
            _formationButton.gameObject.SetActive(canFormation);
            _retryButton.interactable = canRetry;
            _retryNote.text = retryNote;
            gameObject.SetActive(true);
        }

        public void SetRetryNote(string text) => _retryNote.text = text;
    }
}
