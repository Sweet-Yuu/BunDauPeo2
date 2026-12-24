using BunDauPeo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Icon Kho đồ ở cột nút phải màn quán (spec Item 9.1): bấm mở Kho đồ; kho đầy thì hiện chấm đỏ.
    public class InventoryEntryButton : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private GameObject _fullDot;

        private Inventory _inventory;

        public Button Button => _button;
        public GameObject FullDot => _fullDot;

        private void OnEnable()
        {
            if (_button == null || _fullDot == null)
            {
                Debug.LogError($"{nameof(InventoryEntryButton)}: references are not assigned.", this);
                return;
            }

            _button.onClick.AddListener(InventoryOverlay.Show);
            if (ServiceLocator.TryGet(out _inventory)) _inventory.Changed += RefreshDot;
            RefreshDot();
        }

        private void OnDisable()
        {
            if (_button != null) _button.onClick.RemoveListener(InventoryOverlay.Show);
            if (_inventory != null) _inventory.Changed -= RefreshDot;
            _inventory = null;
        }

        private void RefreshDot() => _fullDot.SetActive(_inventory != null && _inventory.IsFull);
    }
}
