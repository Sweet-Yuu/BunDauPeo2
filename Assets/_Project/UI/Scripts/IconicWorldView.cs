using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.Rendering;

namespace BunDauPeo.UI
{
    // Vẽ khách quen và khách sự kiện trên quán (spec redesign 6, mockup 3) và báo cho RestaurantService khi người chơi đang nhìn quán.
    // Khách quen ngồi đúng bàn đã giữ (Iconic.Guests[i].TableIndex) với chip nổi "Giúp" + vòng đếm; khách sự kiện đứng ở cửa.
    // Không giữ luật: mọi thay đổi đi qua IconicDirector/EventDirector.
    public class IconicWorldView : MonoBehaviour
    {
        // Cùng thang với RestaurantView: người vẽ sau món cùng độ sâu.
        private const float OrderPerWorldY = -40f;
        private const float ChipLift = 0.95f;

        [SerializeField] private Camera _camera;
        [SerializeField] private FurnitureWorldView _furniture;
        [SerializeField] private Transform _actors;
        [SerializeField] private Transform _customerTemplate;
        [SerializeField] private RectTransform _chipLayer;
        [SerializeField] private IconicChip _chipTemplate;
        [SerializeField] private IconicIntroPopup _intro;
        [SerializeField] private MemoryGameScreen _game;
        [SerializeField] private Color _guestTint = new(1f, 0.82f, 0.35f);
        [SerializeField] private Color _eventTint = new(0.80f, 0.45f, 0.45f);

        private sealed class Entry
        {
            public IconicGuest Guest;
            public Transform Body;
            public SortingGroup Group;
            public IconicChip Chip;
        }

        private readonly List<Entry> _entries = new();
        private readonly List<Entry> _gone = new();
        private RestaurantService _service;
        private HubNav _hub;
        private Transform _eventBody;

        private void OnEnable()
        {
            if (!HasAllReferences()) return;
            try
            {
                _service = ServiceLocator.Get<RestaurantService>();
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"{nameof(IconicWorldView)}: {e.Message}", this);
                _service = null;
                return;
            }
            // Một lần: Update không được Find* (code-style). Mở scene không có hub (test) thì luôn coi là đang nhìn quán.
            _hub = FindFirstObjectByType<HubNav>(FindObjectsInactive.Include);
            _chipTemplate.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            if (_service == null) return;
            _service.SetAttention(true);
            _service = null;
            foreach (var entry in _entries) DestroyEntry(entry);
            _entries.Clear();
            if (_eventBody != null) Destroy(_eventBody.gameObject);
            _eventBody = null;
        }

        private bool HasAllReferences()
        {
            var ok = _camera != null && _furniture != null && _actors != null && _customerTemplate != null && _chipLayer != null
                     && _chipTemplate != null && _intro != null && _game != null;
            if (!ok) Debug.LogError($"{nameof(IconicWorldView)}: a serialized reference is not assigned.", this);
            return ok;
        }

        private void Update()
        {
            if (_service == null) return;
            // Chỉ đếm ngược khi người chơi đang nhìn quán: tab Quán, không trang toàn màn, không đang chơi mini game (spec 6.2.2).
            var watching = !_game.IsOpen && (_hub == null || (_hub.State.Current == HubTab.Restaurant && !_hub.State.MenuOpen && !_hub.AnyPageOpen));
            _service.SetAttention(watching);
            SyncGuests();
            SyncEvent();
        }

        private void SyncGuests()
        {
            var iconic = _service.Iconic;
            if (iconic == null) return;
            var guests = iconic.Guests;
            for (var i = 0; i < guests.Count; i++)
            {
                var guest = guests[i];
                var entry = Find(guest) ?? Add(guest);
                var spot = _furniture.Spots.Table(Mathf.Max(0, guest.TableIndex)) + new Vector2(0f, 0.1f);
                entry.Body.position = new Vector3(spot.x, spot.y, 0f);
                var order = Mathf.RoundToInt(spot.y * OrderPerWorldY) + 1;
                if (entry.Group.sortingOrder != order) entry.Group.sortingOrder = order;
                var chipOn = guest.State == IconicGuestState.Waiting && _actors.gameObject.activeInHierarchy;
                if (entry.Chip.gameObject.activeSelf != chipOn) entry.Chip.gameObject.SetActive(chipOn);
                if (!chipOn) continue;
                entry.Chip.Show(guest.WaitRemaining, _service.Config.Iconic.WaitSeconds);
                var screen = _camera.WorldToScreenPoint(new Vector3(spot.x, spot.y + ChipLift, 0f));
                entry.Chip.transform.position = new Vector3(screen.x, screen.y, 0f);
            }

            _gone.Clear();
            foreach (var entry in _entries)
                if (!iconic.IsSeated(entry.Guest)) _gone.Add(entry);
            foreach (var entry in _gone)
            {
                _entries.Remove(entry);
                DestroyEntry(entry);
            }
        }

        // Vòng thường, không lambda: chạy mỗi khung (performance.md).
        private Entry Find(IconicGuest guest)
        {
            for (var i = 0; i < _entries.Count; i++)
                if (_entries[i].Guest == guest) return _entries[i];
            return null;
        }

        private Entry Add(IconicGuest guest)
        {
            var body = Instantiate(_customerTemplate.gameObject, _actors, false);
            body.SetActive(true);
            body.name = $"Iconic_{guest.Definition.Id}";
            Tint(body.transform, _guestTint);
            var chip = Instantiate(_chipTemplate, _chipLayer, false);
            chip.Bind(guest);
            chip.HelpButton.onClick.AddListener(() => _intro.Show(guest));
            var entry = new Entry { Guest = guest, Body = body.transform, Group = body.GetComponent<SortingGroup>(), Chip = chip };
            _entries.Add(entry);
            return entry;
        }

        private static void DestroyEntry(Entry entry)
        {
            if (entry.Body != null) Destroy(entry.Body.gameObject);
            if (entry.Chip != null) Destroy(entry.Chip.gameObject);
        }

        // Khách sự kiện đứng ở cổng trong lúc popup mở (không chiếm bàn).
        private void SyncEvent()
        {
            var events = _service.Events;
            var show = events != null && events.Active != null;
            if (show && _eventBody == null)
            {
                var body = Instantiate(_customerTemplate.gameObject, _actors, false);
                body.SetActive(true);
                body.name = "EventGuest";
                Tint(body.transform, _eventTint);
                var door = RestaurantSpots.DoorSpot;
                body.transform.position = new Vector3(door.x, door.y, 0f);
                var group = body.GetComponent<SortingGroup>();
                if (group != null) group.sortingOrder = Mathf.RoundToInt(door.y * OrderPerWorldY) + 1;
                _eventBody = body.transform;
            }
            else if (!show && _eventBody != null)
            {
                Destroy(_eventBody.gameObject);
                _eventBody = null;
            }
        }

        private static void Tint(Transform body, Color color)
        {
            var sprite = body.Find("Figure/Body");
            if (sprite != null && sprite.TryGetComponent<SpriteRenderer>(out var renderer)) renderer.color = color;
        }
    }
}
