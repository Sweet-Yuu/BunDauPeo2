using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Items;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Nhiệm vụ của mèo khách (khung H, H2, H3): giao đồ hoặc đơn chiến đấu, quà, xem lại truyện. Xong 5 nhiệm vụ mà chưa đủ điều kiện nhiệm vụ ẩn thì chỉ còn truyện.
    public class GuestQuestPopup : MonoBehaviour, IHubOverlay
    {
        [Serializable]
        public class NeedRow
        {
            public GameObject Root;
            public Image Icon;
            public Text Label;
            public Text Value;
        }

        [Serializable]
        public class RewardChip
        {
            public GameObject Root;
            public Image Icon;
            public Text Text;
        }

        [SerializeField] private GameObject _root;
        [SerializeField] private Button[] _closeButtons;
        [SerializeField] private Image _frame;
        [SerializeField] private Image _portraitBack;
        [SerializeField] private Image _portrait;
        [SerializeField] private Text _name;
        [SerializeField] private Text _title;
        [SerializeField] private Text _line;
        [SerializeField] private NeedRow[] _needs;
        [SerializeField] private GameObject _battleCard;
        [SerializeField] private Text _battleText;
        [SerializeField] private GameObject _rewardTitle;
        [SerializeField] private RewardChip[] _rewards;
        [SerializeField] private Button _replayButton;
        [SerializeField] private Button _mainButton;
        [SerializeField] private Text _mainLabel;
        [SerializeField] private Text _message;
        [SerializeField] private StoryPlayerPopup _story;
        [SerializeField] private StageMapView _stageMap;
        [SerializeField] private HubNav _hub;

        private CafeService _cafe;
        private GuestVisits _visits;
        private Inventory _inventory;
        private ItemLookup _items;
        private CombatService _combat;
        private GuestDefinition _guest;
        private bool _sending;

        public bool IsOpen => PopupMotion.IsShown(_root);

        private void OnEnable()
        {
            if (!ServiceLocator.TryGet(out _cafe) || !ServiceLocator.TryGet(out _visits) || !ServiceLocator.TryGet(out _inventory))
            {
                _cafe = null;
                return;
            }

            ServiceLocator.TryGet(out _items);
            ServiceLocator.TryGet(out _combat);
            foreach (var button in _closeButtons) button.onClick.AddListener(Close);
            _mainButton.onClick.AddListener(Main);
            _replayButton.onClick.AddListener(Replay);
            _cafe.Changed += Refresh;
        }

        private void OnDisable()
        {
            if (_cafe == null) return;
            foreach (var button in _closeButtons) button.onClick.RemoveListener(Close);
            _mainButton.onClick.RemoveListener(Main);
            _replayButton.onClick.RemoveListener(Replay);
            _cafe.Changed -= Refresh;
            _cafe = null;
        }

        public void Open(GuestDefinition guest)
        {
            if (_cafe == null || guest == null) return;
            _guest = guest;
            _message.text = "";
            PopupMotion.Open(_root);
            Refresh();
        }

        public void Close() => PopupMotion.Close(_root);

        // "14/10" và đủ hay chưa, từng dòng.
        public static List<UpgradeNeed> NeedLines(QuestData quest, Func<string, long> have, Func<string, string> nameOf) =>
            quest.Needs.Select(n => new UpgradeNeed(nameOf(n.Id), $"{CafeViewText.Number(have(n.Id))}/{CafeViewText.Number(n.Count)}", have(n.Id) >= n.Count)).ToList();

        private void Refresh()
        {
            if (!IsOpen) return;
            var index = _visits.QuestIndex(_guest);
            var hidden = index == _guest.Quests.Count;
            var quest = index < 0 ? null : hidden ? _guest.Hidden : _guest.Quests[index];
            var battle = quest is { Kind: (int)QuestKind.Battle };
            var palette = UiPalette.Current.Cafe;
            _frame.color = hidden ? palette.HiddenQuest : palette.QuestFrame;
            _portraitBack.color = hidden ? palette.HotRow : palette.QuestPortrait;
            _portrait.sprite = _guest.Portrait;
            _name.text = _guest.DisplayName;
            _title.text = quest == null ? UiText.Get("cafe.quest_done") : hidden ? UiText.Get("cafe.quest_hidden")
                : UiText.Format("cafe.quest_title", index + 1, _guest.Quests.Count, _guest.QuestTitle(index));
            _line.text = quest == null ? "" : UiText.Format("cafe.quest_line", _guest.QuestLine(index));

            ShowNeeds(quest == null || battle ? new List<UpgradeNeed>() : NeedLines(quest, _inventory.Count, NameOf), quest);
            _battleCard.SetActive(battle);
            if (battle) _battleText.text = BattleLine(quest.StageId);
            ShowRewards(quest, hidden, index);
            _replayButton.gameObject.SetActive(_visits.Stories(_guest).Count > 0);

            _mainButton.gameObject.SetActive(quest != null);
            if (quest == null) return;
            var ready = battle ? Won(quest) : HasAll(quest);
            _mainLabel.text = UiText.Get(battle && !ready ? "cafe.quest_formation" : hidden ? "cafe.quest_give_fish" : battle ? "cafe.quest_claim" : "cafe.quest_give");
            _mainButton.interactable = (ready || battle) && !_sending;
        }

        private bool HasAll(QuestData quest) => quest.Needs.TrueForAll(n => _inventory.Count(n.Id) >= n.Count);

        private bool Won(QuestData quest) => _combat != null && _combat.Progress.GetStatus(quest.StageId) == StageStatus.Cleared;

        private string NameOf(string id) => InventoryText.NameOf(_items?.Find(id), id);

        private void ShowNeeds(List<UpgradeNeed> lines, QuestData quest)
        {
            var palette = UiPalette.Current.Cafe;
            // shortcut: hộp có chỗ cho 3 dòng cần giao, nới khi user gán nhiệm vụ đòi nhiều thứ hơn.
            for (var i = 0; i < _needs.Length; i++)
            {
                var row = _needs[i];
                row.Root.SetActive(i < lines.Count);
                if (i >= lines.Count) continue;
                ShowIcon(row.Icon, _items?.Find(quest.Needs[i].Id));
                row.Label.text = lines[i].Label;
                row.Value.text = lines[i].Value;
                row.Value.color = lines[i].Ok ? palette.NeedMet : palette.NeedMissing;
            }
        }

        private void ShowRewards(QuestData quest, bool hidden, int index)
        {
            var chips = new List<(ItemDefinition Item, string Text)>();
            if (quest != null)
            {
                if (quest.RewardGem > 0) chips.Add((null, UiText.Format("cafe.quest_gem", CafeViewText.Number(quest.RewardGem))));
                foreach (var item in quest.RewardItems) chips.Add((_items?.Find(item.Id), InventoryText.Line(_items?.Find(item.Id), item.Id, item.Count)));
                if (hidden ? _guest.HiddenStory != null : index < _guest.Stories.Count && _guest.Stories[index] != null)
                    chips.Add((null, hidden ? UiText.Get("cafe.quest_hidden_story") : UiText.Format("cafe.quest_story", index + 1)));
            }

            _rewardTitle.SetActive(chips.Count > 0);
            for (var i = 0; i < _rewards.Length; i++)
            {
                _rewards[i].Root.SetActive(i < chips.Count);
                if (i >= chips.Count) continue;
                ShowIcon(_rewards[i].Icon, chips[i].Item);
                _rewards[i].Text.text = chips[i].Text;
            }
        }

        private static void ShowIcon(Image image, ItemDefinition item)
        {
            image.enabled = item != null && item.Icon != null;
            if (image.enabled) image.sprite = item.Icon;
        }

        private string BattleLine(string stageId)
        {
            var stage = _combat?.Progress.Find(stageId);
            if (stage == null) return "";
            var limit = ServiceLocator.TryGet<GameData>(out var data) ? data.Chess.TurnLimit : 0;
            var enemies = string.Join(", ", stage.Enemies.Where(e => e.Character != null).GroupBy(e => e.Character)
                .Select(g => g.Count() > 1 ? $"{g.Count()} {g.Key.DisplayName}" : g.Key.DisplayName));
            return $"{stage.DisplayName}\n{UiText.Format("stage.info_line", stage.RecommendedLevel, stage.StaminaCost, limit)}\n{UiText.Format("cafe.quest_enemies", enemies)}";
        }

        private void Main()
        {
            var index = _visits.QuestIndex(_guest);
            if (index < 0 || _sending) return;
            var quest = index == _guest.Quests.Count ? _guest.Hidden : _guest.Quests[index];
            if (quest.Kind == (int)QuestKind.Battle && !Won(quest))
            {
                Close();
                _hub.Select(HubTab.Stages);
                _stageMap.Open();
                _stageMap.OpenFormation(quest.StageId);
                return;
            }

            Deliver(index);
        }

        // Truyện mở ở server cùng lúc nhận quà: tắt game giữa lúc đang xem thì vẫn xem lại được.
        private async void Deliver(int index)
        {
            var guest = _guest;
            _sending = true;
            _message.text = "";
            Refresh();
            try
            {
                var code = await _cafe.DeliverQuest(guest.Id, index);
                if (this == null || _cafe == null) return;
                if (code is CommandCode.Ok or CommandCode.AlreadyDone) _story.Play(StoryOf(guest, index), null, guest.Portrait);
                else if (code is { } refused) _message.text = CafeViewText.ErrorLine(refused);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            finally
            {
                _sending = false;
                if (this != null && _cafe != null) Refresh();
            }
        }

        private static StoryScript StoryOf(GuestDefinition guest, int index) =>
            index == guest.Quests.Count ? guest.HiddenStory : index < guest.Stories.Count ? guest.Stories[index] : null;

        // Mọi mẩu đã mở, lần lượt; Bỏ qua thì sang mẩu kế.
        private void Replay() => PlayFrom(_visits.Stories(_guest), 0);

        private void PlayFrom(List<StoryScript> stories, int i)
        {
            if (i < stories.Count) _story.Play(stories[i], () => PlayFrom(stories, i + 1), _guest.Portrait);
        }
    }
}
