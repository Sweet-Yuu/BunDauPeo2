using System;
using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Items;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Popup lên cấp người chơi. Cấp đã báo nằm ở static để lần lên cấp xảy ra lúc vào trận (đổi sang scene Battle) vẫn được báo khi về Lobby;
    // gắn với instance service nên Play/Reset mới bắt đầu lại từ cấp hiện có.
    public class LevelUpPopupView : MonoBehaviour
    {
        private static PlayerLevelService _owner;
        private static int _shownLevel;

        [SerializeField] private GameObject _root;
        [SerializeField] private Text _bodyText;
        [SerializeField] private Button _okButton;

        private PlayerLevelService _service;
        private Wallet _wallet;
        private LevelConfig _config;

        public bool IsOpen => PopupMotion.IsShown(_root);

        private void OnEnable()
        {
            if (_root == null || _bodyText == null || _okButton == null) return;
            try
            {
                _service = ServiceLocator.Get<PlayerLevelService>();
                _config = ServiceLocator.Get<LevelConfig>();
                _wallet = ServiceLocator.Get<Wallet>();
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"{nameof(LevelUpPopupView)}: {e.Message}", this);
                _service = null;
                return;
            }

            _root.SetActive(false);
            _okButton.onClick.AddListener(Close);
            _service.Changed += Check;
            _wallet.Changed += Check; // Reset hạ cấp: báo qua ví
            if (_owner != _service)
            {
                _owner = _service;
                _shownLevel = _service.Level;
            }
            else
            {
                Check();
            }
        }

        private void OnDisable()
        {
            if (_service == null) return;
            _service.Changed -= Check;
            _wallet.Changed -= Check;
            _okButton.onClick.RemoveListener(Close);
            _service = null;
        }

        private void Check()
        {
            var level = _service.Level;
            if (level <= _shownLevel)
            {
                // Hạ cấp (Reset) hoặc không đổi: không còn gì để báo.
                _shownLevel = level;
                PopupMotion.Close(_root);
                return;
            }

            // _shownLevel chỉ đổi khi người chơi đóng popup: lên cấp lúc vào trận (đổi sang Battle) vẫn được báo khi về Lobby.
            _bodyText.text = Body(_shownLevel, level);
            PopupMotion.Open(_root);
        }

        private string Body(int from, int to)
        {
            var body = UiText.Format("level.up_body", to, _service.LevelRewardBetween(from, to));
            if (ServiceLocator.TryGet(out ItemLookup items))
                foreach (var potion in _service.PotionsBetween(from, to))
                    if (items.Find(potion.Id) is { } item) body += UiText.Format("level.up_item", potion.Count, UiText.Get(item.NameKey));
            if (!ServiceLocator.TryGet(out GameData data)) return body;
            ServiceLocator.TryGet(out CafeConfig cafe);
            var names = FeatureRules.UnlockedBetween(data, from, to).Select(u => NameOf(u.Id, u.Level, data, cafe)).ToList();
            return names.Count == 0 ? body : body + "\n" + UiText.Format("level.up_open", string.Join(", ", names));
        }

        private static string NameOf(string id, int level, GameData data, CafeConfig cafe)
        {
            if (data.Features.Exists(f => f.Id == id)) return UiText.Get("feature." + id);
            GameDefinition thing = level > 0 ? cafe?.Building(id) : cafe?.Guests.FirstOrDefault(g => g.Id == id);
            var name = GameText.Name(thing);
            return level > 1 ? UiText.Format("level.up_building", name, level) : name;
        }

        public void Close()
        {
            if (_service != null) _shownLevel = _service.Level;
            PopupMotion.Close(_root);
        }
    }
}
