using System;
using System.Collections.Generic;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Màn Thắng của trận cờ (spec Trận cờ 6, khung G): bảng sát thương, thưởng, MVP, hai nút. Hiện ngay khi thắng;
    // vùng thưởng chờ tới lúc server trả lời (ShowReward). Nằm ở object gốc của màn này, ChessBattleView bật tắt nó.
    public sealed class ChessWinView : MonoBehaviour
    {
        public const int ColumnCount = 4;

        [SerializeField] private Text _line;
        [SerializeField] private GameObject[] _rows;
        [SerializeField] private Image[] _rowPictures;
        [SerializeField] private Text[] _rowNames;
        // Mỗi hàng ColumnCount ô liền nhau: sát thương gây, sát thương nhận, hồi máu, quân hạ.
        [SerializeField] private Text[] _rowValues;
        [SerializeField] private GameObject _fixedPanel;
        [SerializeField] private Text _fixedText;
        [SerializeField] private GameObject _oncePanel;
        [SerializeField] private Text _onceText;
        [SerializeField] private Text _status;
        [SerializeField] private GameObject _mvpRoot;
        [SerializeField] private Image _mvpPicture;
        [SerializeField] private Text _mvpName;
        [SerializeField] private Text _mvpLine;
        [SerializeField] private Button _mapButton;
        [SerializeField] private Button _nextButton;

        public Button NextButton => _nextButton;

        public void Init(Action toMap, Action toNext)
        {
            _mapButton.onClick.AddListener(() => toMap());
            _nextButton.onClick.AddListener(() => toNext());
        }

        public void Show(string line, IReadOnlyList<BattleStatRow> rows, BattleStatRow mvp, Func<string, CharacterDefinition> character, bool hasNext)
        {
            _line.text = line;
            for (var i = 0; i < _rows.Length; i++)
            {
                var on = i < rows.Count;
                _rows[i].SetActive(on);
                if (!on) continue;
                var row = rows[i];
                var who = character(row.CharacterId);
                _rowNames[i].text = who != null ? who.DisplayName : row.CharacterId;
                _rowPictures[i].sprite = who != null ? ChessUnitCard.PictureOf(who) : null;
                _rowPictures[i].enabled = _rowPictures[i].sprite != null;
                _rowValues[i * ColumnCount].text = GiftFormat.Amount(row.Dealt);
                _rowValues[i * ColumnCount + 1].text = GiftFormat.Amount(row.Taken);
                _rowValues[i * ColumnCount + 2].text = GiftFormat.Amount(row.Healed);
                _rowValues[i * ColumnCount + 3].text = row.Kills.ToString();
            }

            var mvpCharacter = mvp != null ? character(mvp.CharacterId) : null;
            _mvpRoot.SetActive(mvp != null);
            if (mvp != null)
            {
                _mvpName.text = mvpCharacter != null ? mvpCharacter.DisplayName : mvp.CharacterId;
                _mvpLine.text = UiText.Format("chess.mvp_line", GiftFormat.Amount(mvp.Dealt), mvp.Kills);
                _mvpPicture.sprite = mvpCharacter != null ? ChessUnitCard.PictureOf(mvpCharacter) : null;
                _mvpPicture.enabled = _mvpPicture.sprite != null;
            }

            _nextButton.gameObject.SetActive(hasNext);
            ShowReward(ChessResultText.Reward(null));
            gameObject.SetActive(true);
        }

        public void ShowReward(ChessResultText.WinReward reward)
        {
            _fixedPanel.SetActive(reward.Fixed != "");
            _fixedText.text = reward.Fixed;
            _oncePanel.SetActive(reward.Once != "");
            _onceText.text = reward.Once;
            _status.text = reward.Status;
        }
    }
}
