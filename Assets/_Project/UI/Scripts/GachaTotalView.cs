using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Gacha;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Trang tổng: icon hiện lần lượt, hai nút Cancel / Pull again. Quyết định bật nút nằm ở GachaViewText.CanRollAgain.
    public class GachaTotalView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private RectTransform _grid;
        [SerializeField] private GameObject _iconTemplate;
        [SerializeField] private Button _cancelButton;
        [SerializeField] private Button _pullAgainButton;
        [SerializeField] private Text _pullAgainLabel;
        [SerializeField] private Text _warningText;

        public event Action CancelClicked;
        public event Action PullAgainClicked;

        private void Awake()
        {
            _iconTemplate.SetActive(false);
            _cancelButton.onClick.AddListener(() => CancelClicked.SafeInvoke());
            _pullAgainButton.onClick.AddListener(() => PullAgainClicked.SafeInvoke());
        }

        private void OnDestroy()
        {
            _cancelButton.onClick.RemoveAllListeners();
            _pullAgainButton.onClick.RemoveAllListeners();
        }

        // Nhãn có giá; thiếu Gem thì nút xám và dòng cảnh báo hiện (needed = tổng Gem của lượt quay).
        public void Show(IReadOnlyList<GachaPullEntry> entries, string pullAgainLabel, bool canPullAgain, long needed)
        {
            _pullAgainLabel.text = pullAgainLabel;
            _pullAgainButton.interactable = canPullAgain;
            _warningText.text = canPullAgain ? "" : GachaViewText.InsufficientGemText(needed);
            DOTween.Kill(this);
            for (var i = _grid.childCount - 1; i >= 0; i--)
            {
                var child = _grid.GetChild(i).gameObject;
                if (child != _iconTemplate) Destroy(child);
            }

            _root.SetActive(true);
            RevealIcons(entries);
        }

        public void Hide()
        {
            DOTween.Kill(this);
            _root.SetActive(false);
        }

        // Icon đầu hiện ngay, các icon sau cách nhau IconInterval (đồng hồ thật).
        private void RevealIcons(IReadOnlyList<GachaPullEntry> entries)
        {
            var interval = UiTuning.Current.Gacha.IconInterval;
            Sequence seq = null;
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (i == 0 || interval <= 0f)
                {
                    AddIcon(entry);
                    continue;
                }

                seq ??= DOTween.Sequence().SetTarget(this).SetLink(gameObject).SetUpdate(true);
                seq.AppendInterval(interval).AppendCallback(() => AddIcon(entry));
            }
        }

        private void AddIcon(GachaPullEntry entry)
        {
            var icon = Instantiate(_iconTemplate, _grid);
            icon.SetActive(true);
            icon.GetComponent<Image>().color = GachaViewText.RarityColor(entry.Character.Rarity);

            var portrait = icon.transform.Find("Portrait").GetComponent<Image>();
            portrait.sprite = entry.Character.Portrait;

            icon.transform.Find("Label").GetComponent<Text>().text = GachaViewText.Describe(entry);
        }
    }
}
