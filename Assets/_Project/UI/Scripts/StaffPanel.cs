using System;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Tối đa 5 ô nhân viên, không chọn vai (quán tự xếp trạm). Bấm ô trống mở danh sách nhân vật đã có; mọi tính toán nằm ở StaffPanelRows.
    public class StaffPanel : MonoBehaviour, IHubPage
    {
        // Số ô dựng sẵn trong giao diện; số ô dùng được là RestaurantConfig.MaxStaff.
        private const int SlotCount = 5;
        private static readonly Color OccupiedColor = new(0.30f, 0.50f, 0.90f);
        private static readonly Color EmptyColor = new(0.24f, 0.38f, 0.68f);

        [SerializeField] private Button _openButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private GameObject _root;
        [SerializeField] private Text _messageText;
        [SerializeField] private Button[] _slotButtons;
        [SerializeField] private Text[] _slotTexts;
        // Dòng phụ "SR ★★★" và hình tròn màu theo độ hiếm, chỉ hiện ở ô có người.
        [SerializeField] private Text[] _slotInfoTexts;
        [SerializeField] private Image[] _portraits;
        [SerializeField] private Button[] _removeButtons;
        [SerializeField] private GameObject _listRoot;
        [SerializeField] private Text _listTitle;
        [SerializeField] private RectTransform _listContent;
        [SerializeField] private Button _rowTemplate;
        [SerializeField] private Button _listCloseButton;

        private RestaurantService _service;
        private Roster _roster;
        private StarService _stars;

        public bool IsOpen => _root != null && _root.activeSelf;

        private void OnEnable()
        {
            if (!HasAllReferences()) return;

            try
            {
                _service = ServiceLocator.Get<RestaurantService>();
                _roster = ServiceLocator.Get<Roster>();
                _stars = ServiceLocator.Get<StarService>();
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"{nameof(StaffPanel)}: {e.Message}", this);
                _service = null;
                return;
            }

            _openButton.onClick.AddListener(Open);
            _closeButton.onClick.AddListener(Close);
            _listCloseButton.onClick.AddListener(CloseList);
            for (var s = 0; s < SlotCount; s++)
            {
                var slot = s;
                _slotButtons[s].onClick.AddListener(() => OpenList(slot));
                _removeButtons[s].onClick.AddListener(() => RemoveFromSlot(slot));
            }

            _service.ProfileChanged += Redraw;
            _root.SetActive(false);
        }

        private void OnDisable()
        {
            if (_service == null) return;
            _service.Incidents.SetSpawnBlocked(this, false);
            _service.ProfileChanged -= Redraw;
            _openButton.onClick.RemoveListener(Open);
            _closeButton.onClick.RemoveListener(Close);
            _listCloseButton.onClick.RemoveListener(CloseList);
            foreach (var button in _slotButtons) button.onClick.RemoveAllListeners();
            foreach (var button in _removeButtons) button.onClick.RemoveAllListeners();
            _service = null;
        }

        private bool HasAllReferences()
        {
            var ok = _openButton != null && _closeButton != null && _root != null && _messageText != null
                     && Has(_slotButtons, SlotCount) && Has(_slotTexts, SlotCount) && Has(_removeButtons, SlotCount)
                     && Has(_slotInfoTexts, SlotCount) && Has(_portraits, SlotCount)
                     && _listRoot != null && _listTitle != null && _listContent != null && _rowTemplate != null
                     && _listCloseButton != null;
            if (!ok) Debug.LogError($"{nameof(StaffPanel)}: a serialized reference is not assigned.", this);
            return ok;
        }

        private static bool Has<T>(T[] items, int count) where T : UnityEngine.Object
        {
            if (items == null || items.Length != count) return false;
            foreach (var item in items)
                if (item == null) return false;
            return true;
        }

        public void Open()
        {
            // Panel che "!" nên không sinh sự cố mới; sự cố đang chạy vẫn đếm để nhân viên tự xử lý.
            _service.Incidents.SetSpawnBlocked(this, true);
            _root.SetActive(true);
            _listRoot.SetActive(false);
            _messageText.text = "";
            Redraw();
        }

        public void Close()
        {
            _service.Incidents.SetSpawnBlocked(this, false);
            _root.SetActive(false);
            _listRoot.SetActive(false);
        }

        private void Redraw()
        {
            if (!_root.activeSelf) return;

            var staff = _roster.GetStaff();
            // Số ô thật theo cấu hình (MaxStaff); ô thừa của giao diện ẩn đi.
            var max = Mathf.Min(SlotCount, _service.Config.MaxStaff);
            for (var s = 0; s < SlotCount; s++)
            {
                _slotButtons[s].gameObject.SetActive(s < max);
                if (s >= max) continue;

                var occupied = s < staff.Count;
                // Quán đủ 5 người thì không còn ô trống; ô trống luôn bấm được để thêm.
                _slotButtons[s].interactable = !occupied;
                ((Image)_slotButtons[s].targetGraphic).color = occupied ? OccupiedColor : EmptyColor;
                var outline = _slotButtons[s].GetComponent<Outline>();
                if (outline != null) outline.enabled = !occupied;
                _removeButtons[s].gameObject.SetActive(occupied);
                _portraits[s].gameObject.SetActive(occupied);
                _slotInfoTexts[s].gameObject.SetActive(occupied);
                _slotTexts[s].text = occupied ? StaffPanelRows.SlotLabel(staff[s]) : UiText.Get("restaurant.slot_empty");
                if (!occupied) continue;

                _slotInfoTexts[s].text = StaffPanelRows.SlotInfo(staff[s], _stars.GetStars(staff[s].Id));
                _portraits[s].color = GachaViewText.RarityColor(staff[s].Rarity);
            }
        }

        private void OpenList(int slot)
        {
            if (!_service.IsRunning)
            {
                _messageText.text = RestaurantViewText.InvalidConfigLine();
                return;
            }

            _messageText.text = "";
            _listTitle.text = UiText.Get("restaurant.pick_title");

            // Dọn hàng cũ trước khi dựng lại, nếu không mỗi lần mở lại cộng dồn thêm hàng.
            for (var i = _listContent.childCount - 1; i >= 0; i--)
            {
                var old = _listContent.GetChild(i);
                old.SetParent(null, false);
                Destroy(old.gameObject);
            }

            foreach (var row in StaffPanelRows.Candidates(_roster))
            {
                var button = Instantiate(_rowTemplate, _listContent, false);
                button.gameObject.SetActive(true);
                button.GetComponentInChildren<Text>().text = StaffPanelRows.RowLabel(row);
                // Người đã là nhân viên rồi thì không có gì để thêm.
                button.interactable = !row.IsStaff;
                var id = row.Character.Id;
                button.onClick.AddListener(() => Add(id));
            }

            _listRoot.SetActive(true);
        }

        private void CloseList() => _listRoot.SetActive(false);

        private void Add(string id)
        {
            var result = _service.Staffing.TryAdd(id);
            if (result == StaffAssignResult.Success)
            {
                _messageText.text = "";
                CloseList();
                Redraw();
                return;
            }

            _messageText.text = result == StaffAssignResult.StaffFull ? UiText.Get("restaurant.staff_full") : UiText.Get("restaurant.pick_failed");
        }

        private void RemoveFromSlot(int slot)
        {
            var staff = _roster.GetStaff();
            if (slot < staff.Count) _service.Staffing.Remove(staff[slot].Id);
        }
    }
}
