using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Items;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Bấm công trình trên sân: thu và nâng cấp (khung D); đang xây hoặc nâng thì đồng hồ và nút xong ngay bằng Gem, có hỏi lại (khung D2).
    public class BuildingPopup : MonoBehaviour, IHubOverlay
    {
        [Serializable]
        public class NeedRow
        {
            public GameObject Root;
            public Image Mark;
            public Text Label;
            public Text Value;
        }

        [SerializeField] private GameObject _root;
        [SerializeField] private Button[] _closeButtons;
        [SerializeField] private Text _message;
        [Header("Khung D")]
        [SerializeField] private GameObject _idlePanel;
        [SerializeField] private Text _title;
        [SerializeField] private Image _picture;
        [SerializeField] private Text _stockLine;
        [SerializeField] private Image _stockBar;
        [SerializeField] private Button _collectButton;
        [SerializeField] private Text _collectLabel;
        [SerializeField] private Text _upgradeTitle;
        [SerializeField] private GameObject _upgradeGroup;
        [SerializeField] private Text _firstGain;
        [SerializeField] private Text _secondGain;
        [SerializeField] private NeedRow[] _needs;
        [SerializeField] private Text _upgradeNote;
        [SerializeField] private Button _upgradeButton;
        [SerializeField] private Text _upgradeLabel;
        [Header("Ao cá: câu và bán (ở cả khung D và D2, ao đang nâng vẫn câu được)")]
        [SerializeField] private GameObject _pondNote;
        [SerializeField] private Button[] _fishButtons;
        [SerializeField] private Text[] _fishLabels;
        [SerializeField] private Button[] _sellButtons;
        [SerializeField] private GameObject _fishNewDot;
        [SerializeField] private FishingScreen _fishing;
        [SerializeField] private FishSellPopup _fishSell;
        [Header("Khung D2")]
        [SerializeField] private GameObject _busyPanel;
        [SerializeField] private Text _busyTitle;
        [SerializeField] private Image _busyBar;
        [SerializeField] private Text _busyLeft;
        [SerializeField] private Button _speedUpButton;
        [SerializeField] private Text _speedUpLabel;
        [SerializeField] private GameObject _confirmPanel;
        [SerializeField] private Text _confirmText;
        [SerializeField] private Button _confirmYes;
        [SerializeField] private Button _confirmNo;

        private CafeService _cafe;
        private CafeConfig _config;
        private ItemLookup _items;
        private Inventory _inventory;
        private Wallet _wallet;
        private PlayerLevelService _player;
        private string _id;
        private long _confirmGem;
        private bool _sending;

        public bool IsOpen => PopupMotion.IsShown(_root);

        private void OnEnable()
        {
            if (!ServiceLocator.TryGet(out _cafe) || !ServiceLocator.TryGet(out _config) || !ServiceLocator.TryGet(out _wallet)
                || !ServiceLocator.TryGet(out _inventory) || !ServiceLocator.TryGet(out _player))
            {
                _cafe = null;
                return;
            }

            ServiceLocator.TryGet(out _items);
            foreach (var button in _closeButtons) button.onClick.AddListener(Close);
            _collectButton.onClick.AddListener(Collect);
            _upgradeButton.onClick.AddListener(Upgrade);
            _speedUpButton.onClick.AddListener(AskSpeedUp);
            _confirmYes.onClick.AddListener(SpeedUp);
            _confirmNo.onClick.AddListener(HideConfirm);
            foreach (var button in _fishButtons) button.onClick.AddListener(Fish);
            foreach (var button in _sellButtons) button.onClick.AddListener(_fishSell.Open);
            _cafe.Changed += Refresh;
        }

        private void OnDisable()
        {
            if (_cafe == null) return;
            foreach (var button in _closeButtons) button.onClick.RemoveListener(Close);
            _collectButton.onClick.RemoveListener(Collect);
            _upgradeButton.onClick.RemoveListener(Upgrade);
            _speedUpButton.onClick.RemoveListener(AskSpeedUp);
            _confirmYes.onClick.RemoveListener(SpeedUp);
            _confirmNo.onClick.RemoveListener(HideConfirm);
            foreach (var button in _fishButtons) button.onClick.RemoveListener(Fish);
            foreach (var button in _sellButtons) button.onClick.RemoveListener(_fishSell.Open);
            _cafe.Changed -= Refresh;
            _cafe = null;
        }

        public void Open(string buildingId, string message = "")
        {
            if (_cafe == null || _cafe.Building(buildingId) == null) return;
            _id = buildingId;
            _confirmPanel.SetActive(false);
            _message.text = message;
            PopupMotion.Open(_root);
            Refresh();
        }

        public void Close() => PopupMotion.Close(_root);

        private void Refresh()
        {
            if (!IsOpen) return;
            var state = _cafe.Building(_id);
            // Reset hoặc đổi tài khoản lúc popup đang mở.
            if (state == null)
            {
                Close();
                return;
            }

            var definition = _config.Building(_id);
            var busy = state.JobTargetLevel > 0;
            _busyPanel.SetActive(busy);
            _idlePanel.SetActive(!busy);
            RefreshPond(state);
            if (busy)
            {
                RefreshBusy(definition, state);
                return;
            }

            _confirmPanel.SetActive(false);
            RefreshIdle(definition, state);
        }

        private void RefreshPond(BuildingState state)
        {
            var pond = _id == CafeRules.FishPondId && state.Level > 0;
            var locked = pond ? FeatureGate.LockedHint(FeatureRules.Fishing) : "";
            var canFish = locked == "" && (_cafe.FishTurnsLeft > 0 || !_cafe.State.FishedEver) && !_sending;
            _pondNote.SetActive(pond);
            for (var i = 0; i < _fishButtons.Length; i++)
            {
                _fishButtons[i].gameObject.SetActive(pond);
                _sellButtons[i].gameObject.SetActive(pond);
                if (!pond) continue;
                _fishLabels[i].text = locked != "" ? locked : UiText.Format("cafe.fish_go", _cafe.FishTurnsLeft, _cafe.Data.FishTurnsPerDay);
                _fishButtons[i].interactable = canFish;
                _sellButtons[i].interactable = locked == "";
            }

            _fishNewDot.SetActive(pond && ServiceLocator.TryGet(out FeatureGate gate) && gate.IsNew(FeatureRules.Fishing));
        }

        private void Fish()
        {
            if (ServiceLocator.TryGet(out FeatureGate gate)) gate.MarkSeen(FeatureRules.Fishing);
            Send(_fishing.CastAsync);
        }

        private void RefreshBusy(BuildingDefinition definition, BuildingState state)
        {
            _busyTitle.text = state.Level == 0
                ? UiText.Format("cafe.building_now", definition.DisplayName)
                : UiText.Format("cafe.upgrading_now", definition.DisplayName, state.JobTargetLevel);
            var left = Math.Max(0, state.JobEndUtcTicks - _cafe.UtcNow.Ticks) / (double)TimeSpan.TicksPerSecond;
            var total = definition.Levels[state.JobTargetLevel - 1].Seconds;
            _busyBar.fillAmount = total <= 0 ? 1f : Mathf.Clamp01(1f - (float)(left / total));
            _busyLeft.text = UiText.Format("cafe.left", CafeViewText.Duration(left));
            _speedUpLabel.text = UiText.Format("cafe.speed_up", CafeViewText.Number(_cafe.SpeedUpGem(_id)));
            _speedUpButton.interactable = !_sending;
        }

        private void RefreshIdle(BuildingDefinition definition, BuildingState state)
        {
            var kitchen = definition.Kind == BuildingKind.Kitchen;
            var level = definition.Levels[state.Level - 1];
            _title.text = UiText.Format("cafe.popup_title", definition.DisplayName, state.Level);
            _picture.sprite = definition.ImageOf(state.Level);
            var ready = _cafe.Ready(_id);
            _collectButton.gameObject.SetActive(!kitchen);
            if (kitchen)
            {
                var counter = CounterTotal(_cafe);
                _stockLine.text = UiText.Format("cafe.kitchen_line", level.Portions, counter, level.CounterCap);
                _stockBar.fillAmount = Fill(counter, level.CounterCap);
            }
            else
            {
                var item = ItemName(definition.ItemId);
                _stockLine.text = ready >= level.Capacity
                    ? UiText.Format("cafe.stock_full", ready, level.Capacity, item)
                    : UiText.Format("cafe.stock_line", ready, level.Capacity, item, CafeViewText.Duration(SecondsToFull(state, level)));
                _stockBar.fillAmount = Fill(ready, level.Capacity);
                _collectLabel.text = ready > 0 ? UiText.Format("cafe.collect", ready, item) : UiText.Get("cafe.collect_none");
                _collectButton.interactable = ready > 0 && !_sending;
            }

            var hasNext = state.Level < definition.Levels.Count;
            _upgradeGroup.SetActive(hasNext);
            _upgradeTitle.text = hasNext ? UiText.Format("cafe.upgrade_title", state.Level + 1) : UiText.Get("cafe.max_level");
            if (hasNext) RefreshUpgrade(definition, level, definition.Levels[state.Level], ready, kitchen);
        }

        private void RefreshUpgrade(BuildingDefinition definition, BuildingLevelData level, BuildingLevelData next, long ready, bool kitchen)
        {
            var time = CafeViewText.Duration(next.Seconds);
            List<UpgradeNeed> needs;
            if (kitchen)
            {
                _firstGain.text = UiText.Format("cafe.portions", level.Portions, next.Portions);
                _secondGain.text = UiText.Format("cafe.counter_cap", level.CounterCap, next.CounterCap);
                _upgradeNote.text = UiText.Format("cafe.upgrade_note_kitchen", time);
                var cooking = _cafe.State.CookSlots.Exists(s => s.DishId != "");
                needs = Needs(next, UiText.Get("cafe.need_idle"), UiText.Get(cooking ? "cafe.cooking" : "cafe.enough"), cooking);
            }
            else
            {
                _firstGain.text = UiText.Format("cafe.rate", CafeViewText.PerHour(level), CafeViewText.PerHour(next));
                _secondGain.text = UiText.Format("cafe.capacity", level.Capacity, next.Capacity);
                _upgradeNote.text = UiText.Format("cafe.upgrade_note", time, ItemName(definition.ItemId));
                // Bấm Nâng thì thu trước, nên kho phải còn chỗ cho phần đang chờ.
                var missing = ready - Math.Max(0, _inventory.IngredientCap - _inventory.IngredientsUsed);
                needs = Needs(next, UiText.Get("cafe.need_room"), missing > 0 ? UiText.Format("cafe.short", missing) : UiText.Get("cafe.enough"), missing > 0);
            }

            var palette = UiPalette.Current.Cafe;
            for (var i = 0; i < _needs.Length; i++)
            {
                var row = _needs[i];
                row.Root.SetActive(i < needs.Count);
                if (i >= needs.Count) continue;
                row.Label.text = needs[i].Label;
                row.Value.text = needs[i].Value;
                row.Mark.color = row.Value.color = needs[i].Ok ? palette.NeedMet : palette.NeedMissing;
            }

            _upgradeLabel.text = UiText.Format("cafe.upgrade", CafeViewText.Number(next.Coin));
            _upgradeButton.interactable = CafeViewText.AllMet(needs) && !_sending;
        }

        private List<UpgradeNeed> Needs(BuildingLevelData next, string blockedLabel, string blockedValue, bool blocked) =>
            CafeViewText.Needs(next, _player.Level, _inventory.Count(next.BlueprintId), ItemName(next.BlueprintId), _wallet.Get(CurrencyType.Coin),
                blockedLabel, blockedValue, blocked);

        private string ItemName(string id) => InventoryText.NameOf(_items?.Find(id), id);

        internal static long CounterTotal(CafeService cafe)
        {
            long total = 0;
            foreach (var line in cafe.State.Counter) total += line.Count;
            return total;
        }

        private double SecondsToFull(BuildingState state, BuildingLevelData level)
        {
            var end = state.AnchorUtcTicks + (level.Capacity - state.Stored) * level.SecondsPerUnit * TimeSpan.TicksPerSecond;
            return (end - _cafe.UtcNow.Ticks) / (double)TimeSpan.TicksPerSecond;
        }

        private static float Fill(long value, long max) => max <= 0 ? 0f : Mathf.Clamp01(value / (float)max);

        private void Collect() => Send(() => _cafe.CollectBuilding(_id));

        private void Upgrade()
        {
            var state = _cafe.Building(_id);
            if (state != null) Send(() => _cafe.UpgradeBuilding(_id, state.Level + 1));
        }

        private void AskSpeedUp()
        {
            _confirmGem = _cafe.SpeedUpGem(_id);
            _confirmText.text = UiText.Format("cafe.speed_confirm", CafeViewText.Number(_confirmGem));
            _confirmPanel.SetActive(true);
        }

        private void HideConfirm() => _confirmPanel.SetActive(false);

        private void SpeedUp()
        {
            HideConfirm();
            Send(() => _cafe.SpeedUpBuilding(_id, _confirmGem));
        }

        private async void Send(Func<Task<CommandCode?>> command)
        {
            if (_sending) return;
            _sending = true;
            _message.text = "";
            try
            {
                var code = await command();
                if (this != null && code is { } refused && refused is not (CommandCode.Ok or CommandCode.AlreadyDone)) _message.text = CafeViewText.ErrorLine(refused);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }

            _sending = false;
            if (this != null && _cafe != null) Refresh();
        }
    }
}
