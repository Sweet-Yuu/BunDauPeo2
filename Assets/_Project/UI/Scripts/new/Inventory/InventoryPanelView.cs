using System;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Panel Kho đồ: năm ô tài nguyên là prefab Item_* lồng trong Resources/InventoryPanel (dựng bằng InventoryPrefabBuilder).
    // View chỉ điền số lượng từ Wallet/StaminaService và đóng/mở lớp phủ; không dựng thêm UI lúc chạy.
    public class InventoryPanelView : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private Button _dimButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private InventoryItemView[] _items;

        private Wallet _wallet;
        private StaminaService _stamina;
        private bool _hooked;
        private int _shownStaminaCurrent = -1;
        private int _shownStaminaMax = -1;

        public GameObject Content => _content;
        public Button DimButton => _dimButton;
        public Button CloseButton => _closeButton;
        public InventoryItemView[] Items => _items;
        public bool IsShown => _content != null && _content.activeSelf;

        private void OnEnable()
        {
            if (!HasAllReferences()) return;

            _dimButton.onClick.AddListener(Hide);
            _closeButton.onClick.AddListener(Hide);
            _hooked = true;

            ServiceLocator.TryGet(out _wallet);
            if (ServiceLocator.TryGet(out CombatService combat)) _stamina = combat.Stamina;
            if (_wallet != null) _wallet.Changed += RefreshAmounts;
        }

        private void OnDisable()
        {
            if (_hooked)
            {
                _hooked = false;
                if (_dimButton != null) _dimButton.onClick.RemoveListener(Hide);
                if (_closeButton != null) _closeButton.onClick.RemoveListener(Hide);
            }

            if (_wallet != null) _wallet.Changed -= RefreshAmounts;
            _wallet = null;
            _stamina = null;
        }

        private void Update()
        {
            if (!IsShown || _stamina == null) return;
            RefreshStamina();
        }

        public void Show()
        {
            if (_content == null) return;
            _content.SetActive(true);
            _shownStaminaCurrent = -1;
            _shownStaminaMax = -1;
            RefreshAmounts();
            RefreshStamina();
        }

        public void Hide()
        {
            if (_content != null) _content.SetActive(false);
        }

        private void RefreshAmounts()
        {
            if (_items == null || _wallet == null) return;
            foreach (var item in _items)
            {
                if (item == null || item.Kind == InventoryItemKind.Stamina) continue;
                item.SetAmount(_wallet.Get(ToCurrency(item.Kind)));
            }
        }

        private void RefreshStamina()
        {
            if (_items == null || _stamina == null) return;
            var current = _stamina.Current;
            var max = _stamina.Max;
            if (current == _shownStaminaCurrent && max == _shownStaminaMax) return;
            _shownStaminaCurrent = current;
            _shownStaminaMax = max;
            foreach (var item in _items)
                if (item != null && item.Kind == InventoryItemKind.Stamina) item.SetAmount(current, max);
        }

        private static CurrencyType ToCurrency(InventoryItemKind kind) => kind switch
        {
            InventoryItemKind.Coin => CurrencyType.Coin,
            InventoryItemKind.Gem => CurrencyType.Gem,
            InventoryItemKind.Material => CurrencyType.Material,
            InventoryItemKind.ExpPotion => CurrencyType.ExpPotion,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };

        private bool HasAllReferences()
        {
            var ok = _content != null && _dimButton != null && _closeButton != null && _items != null && _items.Length > 0
                     && Array.TrueForAll(_items, item => item != null);
            if (!ok) Debug.LogError($"{nameof(InventoryPanelView)}: references are not assigned.", this);
            return ok;
        }
    }
}
