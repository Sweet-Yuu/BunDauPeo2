using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Items;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Màn Kho đồ (spec Item 9.2): 5 tab, lưới thẻ Item (chỉ Count > 0), khung thông tin bên phải, đếm trần ở đáy.
    // Đọc Inventory (bản chép của server) và vẽ lại khi nó đổi; không có nút Bán/Dùng, không hiện Coin/Gem. Thẻ nhân từ mẫu ItemCard_PH_150x170 trong prefab.
    public class InventoryPanelView : MonoBehaviour
    {
        private static InventoryPalette Palette => UiPalette.Current.Inventory;

        [SerializeField] private GameObject _content;
        [SerializeField] private Button _dimButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button[] _tabs;
        [SerializeField] private Text[] _tabLabels;
        [SerializeField] private Image[] _tabBacks;
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private RectTransform _grid;
        [SerializeField] private ItemCardView _cardTemplate;
        [SerializeField] private GameObject _emptyText;
        [SerializeField] private GameObject _info;
        [SerializeField] private Image _infoIcon;
        [SerializeField] private Text _infoName;
        [SerializeField] private Text _infoGroup;
        [SerializeField] private Text _infoDesc;
        [SerializeField] private Text _infoHave;
        [SerializeField] private Text _infoSource;
        [SerializeField] private Text _capText;
        [SerializeField] private GameObject _fullLine;

        private readonly List<ItemCardView> _cards = new();
        private Inventory _inventory;
        private ItemLookup _lookup;
        private InventoryTab _tab;
        private string _selectedId = "";
        private bool _hooked;

        public GameObject Content => _content;
        public Button DimButton => _dimButton;
        public Button CloseButton => _closeButton;
        public Button[] Tabs => _tabs;
        public bool IsShown => _content != null && _content.activeSelf;
        public InventoryTab Tab => _tab;
        public string SelectedId => _selectedId;
        public IReadOnlyList<ItemCardView> Cards => _cards;
        public bool InfoVisible => _info != null && _info.activeSelf;
        public bool EmptyVisible => _emptyText != null && _emptyText.activeSelf;
        public Text CapText => _capText;
        public bool FullLineVisible => _fullLine != null && _fullLine.activeSelf;
        public Text InfoName => _infoName;
        public Image InfoIcon => _infoIcon;

        private void OnEnable()
        {
            if (!HasAllReferences()) return;

            _dimButton.onClick.AddListener(Hide);
            _closeButton.onClick.AddListener(Hide);
            for (var i = 0; i < _tabs.Length; i++)
            {
                var tab = (InventoryTab)i;
                _tabs[i].onClick.AddListener(() => SelectTab(tab));
            }

            _hooked = true;
            ServiceLocator.TryGet(out _inventory);
            ServiceLocator.TryGet(out _lookup);
            if (_inventory != null) _inventory.Changed += OnInventoryChanged;
        }

        private void OnDisable()
        {
            if (_hooked)
            {
                _hooked = false;
                _dimButton.onClick.RemoveListener(Hide);
                _closeButton.onClick.RemoveListener(Hide);
                foreach (var tab in _tabs) tab.onClick.RemoveAllListeners();
            }

            if (_inventory != null) _inventory.Changed -= OnInventoryChanged;
            _inventory = null;
            _lookup = null;
        }

        public void Show()
        {
            if (_content == null) return;
            _content.SetActive(true);
            _tab = InventoryTab.All;
            _selectedId = "";
            Redraw();
        }

        public void Hide()
        {
            if (_content != null) _content.SetActive(false);
        }

        // Cho test EditMode (OnEnable thật phủ bằng PlayMode, L-029): đặt nguồn dữ liệu rồi vẽ.
        public void Render(Inventory inventory, ItemLookup lookup)
        {
            _inventory = inventory;
            _lookup = lookup;
            Redraw();
        }

        public void SelectTab(InventoryTab tab)
        {
            _tab = tab;
            _selectedId = "";
            Redraw();
            if (_scroll != null) _scroll.verticalNormalizedPosition = 1f;
        }

        public void Select(string id)
        {
            _selectedId = id;
            Redraw();
        }

        private void OnInventoryChanged()
        {
            if (IsShown) Redraw();
        }

        private void Redraw()
        {
            if (_inventory == null) return;

            var entries = InventoryListing.Build(_inventory.All, _lookup, _tab);
            while (_cards.Count < entries.Count) _cards.Add(Instantiate(_cardTemplate, _grid));

            // Mặc định chọn thẻ đầu; thẻ đang chọn hết hàng (vừa nhận thư) thì chọn lại thẻ đầu.
            InventoryEntry selected = null;
            foreach (var entry in entries)
                if (entry.Id == _selectedId) selected = entry;
            selected ??= entries.Count > 0 ? entries[0] : null;
            _selectedId = selected?.Id ?? "";

            for (var i = 0; i < _cards.Count; i++)
            {
                var show = i < entries.Count;
                _cards[i].gameObject.SetActive(show);
                if (!show) continue;
                _cards[i].Bind(entries[i], OnCardClicked);
                _cards[i].SetSelected(entries[i].Id == _selectedId);
            }

            for (var i = 0; i < _tabs.Length; i++)
            {
                _tabBacks[i].color = i == (int)_tab ? Palette.TabOn : Palette.TabOff;
                _tabLabels[i].color = i == (int)_tab ? Palette.TabLabelOn : Palette.TabOn;
            }

            _emptyText.SetActive(entries.Count == 0);
            _info.SetActive(selected != null);
            if (selected != null) ShowInfo(selected);

            var full = _inventory.IsFull;
            _capText.text = InventoryText.CapLine(_inventory.IngredientsUsed, _inventory.IngredientCap);
            _capText.color = full ? Palette.CapFull : Palette.CapNormal;
            _fullLine.SetActive(full);
        }

        private void ShowInfo(InventoryEntry entry)
        {
            ItemCardView.Paint(_infoIcon, entry);
            _infoName.text = InventoryText.NameOf(entry);
            _infoGroup.text = InventoryText.GroupLine(entry);
            _infoDesc.text = InventoryText.DescOf(entry);
            _infoHave.text = InventoryText.HaveLine(entry.Count);
            _infoSource.text = InventoryText.SourceOf(entry);
        }

        private void OnCardClicked(ItemCardView card) => Select(card.Entry.Id);

        private bool HasAllReferences()
        {
            var ok = _content != null && _dimButton != null && _closeButton != null && _scroll != null && _grid != null && _cardTemplate != null
                     && _emptyText != null && _info != null && _infoIcon != null && _infoName != null && _infoGroup != null && _infoDesc != null
                     && _infoHave != null && _infoSource != null && _capText != null && _fullLine != null
                     && _tabs != null && _tabs.Length == 5 && Array.TrueForAll(_tabs, t => t != null)
                     && _tabLabels != null && _tabLabels.Length == 5 && Array.TrueForAll(_tabLabels, t => t != null)
                     && _tabBacks != null && _tabBacks.Length == 5 && Array.TrueForAll(_tabBacks, t => t != null);
            if (!ok) Debug.LogError($"{nameof(InventoryPanelView)}: references are not assigned.", this);
            return ok;
        }
    }
}
