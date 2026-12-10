using System;
using System.Collections.Generic;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Lịch sử quay theo trang: 10 dòng/trang, tối đa 10 trang (GachaHistoryPages). Mỗi dòng giờ + rarity (màu rarity) + tên.
    public class GachaHistoryPopup : MonoBehaviour, IHubPage
    {
        [Serializable]
        private class RowView
        {
            public GameObject Root;
            public Text Time;
            public Text Rarity;
            public Text Name;
        }

        [SerializeField] private GameObject _root;
        [SerializeField] private RowView[] _rows;
        [SerializeField] private Text _emptyText;
        [SerializeField] private Text _pageText;
        [SerializeField] private Button _prevButton;
        [SerializeField] private Button _nextButton;
        [SerializeField] private Button _closeButton;

        private IReadOnlyList<GachaHistoryRow> _all = Array.Empty<GachaHistoryRow>();
        private int _page;

        public event Action CloseClicked;

        private void Awake()
        {
            _closeButton.onClick.AddListener(() => CloseClicked.SafeInvoke());
            _prevButton.onClick.AddListener(() => Show(_page - 1));
            _nextButton.onClick.AddListener(() => Show(_page + 1));
        }

        private void OnDestroy()
        {
            _closeButton.onClick.RemoveAllListeners();
            _prevButton.onClick.RemoveAllListeners();
            _nextButton.onClick.RemoveAllListeners();
        }

        // Luôn mở ở trang 1 (mới nhất). nameOf trả null cho id lạ.
        public void Open(IReadOnlyList<GachaHistoryEntry> history, Func<string, string> nameOf, Func<string, Rarity?> rarityOf)
        {
            _all = GachaHistoryPages.Build(history, nameOf, rarityOf);
            Show(0);
            _root.SetActive(true);
        }

        private void Show(int page)
        {
            var pages = GachaHistoryPages.PageCount(_all.Count);
            _page = Math.Min(Math.Max(page, 0), pages - 1);
            var rows = GachaHistoryPages.Page(_all, _page);
            for (var i = 0; i < _rows.Length; i++)
            {
                var view = _rows[i];
                view.Root.SetActive(i < rows.Count);
                if (i >= rows.Count) continue;
                view.Time.text = GachaViewText.HistoryTime(rows[i].Utc);
                view.Rarity.text = GachaViewText.RarityLabel(rows[i].Rarity);
                view.Rarity.color = GachaViewText.HistoryRarityColor(rows[i].Rarity);
                view.Name.text = rows[i].Name;
            }

            _emptyText.text = UiText.Get("gacha.history_empty");
            _emptyText.gameObject.SetActive(_all.Count == 0);
            _pageText.text = GachaViewText.PageText(_page + 1, pages);
            _prevButton.interactable = _page > 0;
            _nextButton.interactable = _page < pages - 1;
        }

        public bool IsOpen => _root != null && _root.activeSelf;

        public void Close() => _root.SetActive(false);
    }
}
