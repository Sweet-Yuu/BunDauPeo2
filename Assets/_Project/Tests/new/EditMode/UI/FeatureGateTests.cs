using System.Collections.Generic;
using System.Reflection;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Nút chưa mở (spec hành trình 3.3).
    public class FeatureGateTests
    {
        private static readonly BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Instance;

        private PlayerSave _save;
        private GameData _data;
        private int _persists;
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _data = new GameData { Leveling = CharacterLevelRulesTests.SpecLeveling() };
            _data.Features.Add(new FeatureUnlockData { Id = "a", PlayerLevel = 2 });
            _data.Features.Add(new FeatureUnlockData { Id = "both", PlayerLevel = 3, StageId = "st_2_10" });
            _data.Features.Add(new FeatureUnlockData { Id = "stage", StageId = "st_2_10" });
            _save = new PlayerSave();
            _persists = 0;
            ServiceLocator.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            ServiceLocator.Clear();
        }

        private FeatureGate Gate() => new FeatureGate(_save, _data, id => id == "st_2_10" ? "2-10" : id, () => { _persists++; return true; });

        private void SetLevel(int level)
        {
            _save.PlayerExp = 0;
            for (var i = 0; i < level - 1; i++) _save.PlayerExp += _data.Leveling.ExpToNext[i];
        }

        private static string Text(string key, object arg) => UiText.Format(key, arg);

        [Test]
        public void Hint_LevelFirst_ThenStage()
        {
            var gate = Gate();
            Assert.AreEqual(Text("gate.level", 2), gate.Hint("a"));
            Assert.AreEqual(Text("gate.level", 3), gate.Hint("both"));
            Assert.AreEqual(Text("gate.stage", "2-10"), gate.Hint("stage"));
            SetLevel(3);
            Assert.AreEqual(Text("gate.stage", "2-10"), gate.Hint("both"), "level reached, the stage is left");
            _save.ClearedStages.Add("st_2_10");
            Assert.AreEqual("", gate.Hint("both"));
            Assert.IsTrue(gate.IsOpen("not_in_the_table"), "a feature without a rule is open");
            Assert.AreEqual("", gate.Hint("not_in_the_table"));
        }

        [Test]
        public void LevelUp_RaisesChanged_Once()
        {
            var gate = Gate();
            var changed = 0;
            gate.Changed += () => changed++;
            gate.NotifyStateApplied();
            Assert.AreEqual(0, changed, "nothing opened");
            SetLevel(2);
            gate.NotifyStateApplied();
            gate.NotifyStateApplied();
            Assert.AreEqual(1, changed);
        }

        [Test]
        public void IsNew_UntilSeen_SurvivesReload()
        {
            var gate = Gate();
            Assert.IsFalse(gate.IsNew("a"), "still locked");
            SetLevel(2);
            gate.NotifyStateApplied();
            Assert.IsTrue(gate.IsNew("a"));
            Reload();
            gate = Gate();
            Assert.IsTrue(gate.IsNew("a"), "unlocked but not opened yet: the dot stays after a restart");
            _persists = 0;
            gate.MarkSeen("a");
            gate.MarkSeen("a");
            Assert.AreEqual(1, _persists, "saved once");
            Reload();
            Assert.IsFalse(Gate().IsNew("a"));
        }

        private void Reload() => _save = JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(_save));

        // Review Focus 5: save trước bản này không có danh sách đã xem.
        [Test]
        public void OldAccount_NothingNewOnFirstOpen()
        {
            SetLevel(20);
            var gate = Gate();
            Assert.IsTrue(gate.IsOpen("a"));
            Assert.IsFalse(gate.IsNew("a"));
            _save.ClearedStages.Add("st_2_10");
            gate.NotifyStateApplied();
            Assert.IsTrue(gate.IsNew("stage"), "opened after the update");
        }

        [Test]
        public void Reset_ForgetsSeen()
        {
            SetLevel(2);
            var gate = Gate();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new PlayerSave()), _save);
            gate.NotifyStateApplied();
            Assert.IsFalse(gate.IsOpen("a"));
            SetLevel(2);
            gate.NotifyStateApplied();
            Assert.IsTrue(gate.IsNew("a"), "a new game shows the dot again");
        }

        private (GateButton Gate, Button Button, Image Icon, GameObject Dot, GameObject Toast, Text ToastText) MakeButton(string feature)
        {
            _root = new GameObject("Root", typeof(RectTransform), typeof(Canvas));
            GameObject Child(string name, Transform parent, params System.Type[] parts)
            {
                var child = new GameObject(name, parts);
                child.transform.SetParent(parent, false);
                return child;
            }

            var soon = Child("Soon", _root.transform, typeof(RectTransform));
            var toast = Child("Toast", _root.transform, typeof(RectTransform));
            toast.SetActive(false);
            var toastText = Child("Label", toast.transform, typeof(Text)).GetComponent<Text>();
            var hubObject = Child("Hub", _root.transform, typeof(RectTransform));
            hubObject.SetActive(false);
            var hub = hubObject.AddComponent<HubNav>();
            TestData.Edit(hub, so =>
            {
                so.FindProperty("_comingSoonToast").objectReferenceValue = soon;
                so.FindProperty("_lockedToast").objectReferenceValue = toast;
                so.FindProperty("_lockedToastText").objectReferenceValue = toastText;
            });

            var button = Child("Button", _root.transform, typeof(Image), typeof(Button));
            button.GetComponent<Button>().targetGraphic = button.GetComponent<Image>();
            var icon = Child("Icon", button.transform, typeof(Image)).GetComponent<Image>();
            var dot = Child("Dot", button.transform, typeof(RectTransform));
            dot.SetActive(false);
            var gate = button.AddComponent<GateButton>();
            TestData.Edit(gate, so =>
            {
                so.FindProperty("_featureId").stringValue = feature;
                so.FindProperty("_hub").objectReferenceValue = hub;
                so.FindProperty("_newDot").objectReferenceValue = dot;
            });
            typeof(GateButton).GetMethod("OnEnable", Any).Invoke(gate, null);
            return (gate, button.GetComponent<Button>(), icon, dot, toast, toastText);
        }

        private static void Tap(Button button) =>
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(null), ExecuteEvents.pointerClickHandler);

        [Test]
        public void GateButton_Locked_DarkNoPadlock_TapShowsHint()
        {
            ServiceLocator.Register(Gate());
            var b = MakeButton("a");
            var opened = 0;
            b.Button.onClick.AddListener(() => opened++);

            Assert.IsFalse(b.Button.interactable);
            Assert.AreEqual(UiPalette.Current.Hub.LockedTint, b.Icon.canvasRenderer.GetColor(), "icon is dark too");
            Assert.AreEqual(UiPalette.Current.Hub.LockedTint, b.Button.colors.disabledColor, "Button must not fade the picture back");
            Assert.IsFalse(b.Dot.activeSelf);

            Tap(b.Button);
            Assert.AreEqual(0, opened, "locked: the tap opens nothing");
            Assert.IsTrue(b.Toast.activeSelf);
            Assert.AreEqual(Text("gate.level", 2), b.ToastText.text);
        }

        [Test]
        public void GateButton_Unlock_LightsUp()
        {
            var gate = Gate();
            ServiceLocator.Register(gate);
            var b = MakeButton("a");
            var opened = 0;
            b.Button.onClick.AddListener(() => opened++);

            SetLevel(2);
            gate.NotifyStateApplied();
            Assert.IsTrue(b.Button.interactable);
            Assert.AreEqual(Color.white, b.Icon.canvasRenderer.GetColor());
            Assert.IsTrue(b.Dot.activeSelf, "red dot until the first tap");

            Tap(b.Button);
            Assert.AreEqual(1, opened);
            Assert.IsFalse(b.Dot.activeSelf);
            Assert.IsFalse(b.Toast.activeSelf);
        }

        // Banner Gacha: onClick tắt cả sảnh trước khi GateButton nhận cú bấm.
        [Test]
        public void GateButton_HiddenByItsOwnClick_StillMarksSeen()
        {
            SetLevel(1);
            var gate = Gate();
            ServiceLocator.Register(gate);
            var b = MakeButton("a");
            SetLevel(2);
            gate.NotifyStateApplied();
            typeof(GateButton).GetMethod("OnDisable", Any).Invoke(b.Gate, null);
            Tap(b.Button);
            Assert.IsFalse(gate.IsNew("a"));
        }

        // Prefab trước bản này có ổ khoá ở mọi ô; prefab đang dùng đã vá nên phải dựng lại (L-107).
        [Test]
        public void ApplyModeTiles_OldPanelWithPadlocks_RunsTwice()
        {
            _root = new GameObject("Panel", typeof(RectTransform));
            var names = new[] { GateBuilder.HardTile, "ModeLockedEvent_PH_440x260", "ModeLockedChallenge_PH_440x260", "ModeLockedArena_PH_440x260" };
            foreach (var name in names)
            {
                var tile = new GameObject(name, typeof(Image), typeof(Button)).transform;
                tile.SetParent(_root.transform, false);
                foreach (var child in new[] { "Lock_PH_40x48", "TileSoon" }) new GameObject(child, typeof(RectTransform)).transform.SetParent(tile, false);
            }

            GateBuilder.ApplyModeTiles(_root.transform);
            GateBuilder.ApplyModeTiles(_root.transform);
            foreach (var name in names) Assert.IsNull(_root.transform.Find(name + "/Lock_PH_40x48"), name);
            var gate = _root.GetComponentsInChildren<GateButton>(true);
            Assert.AreEqual(1, gate.Length);
            Assert.AreEqual((GateBuilder.HardTile, FeatureRules.Hard), (gate[0].name, gate[0].FeatureId));
            Assert.IsFalse(_root.transform.Find(GateBuilder.HardTile + "/TileSoon").gameObject.activeSelf);
        }

        [Test]
        public void UnlockedBetween_FeaturesBuildingsGuests()
        {
            var fish = new BuildingData { Id = "fish", Levels = { new BuildingLevelData { PlayerLevel = 5 }, new BuildingLevelData { PlayerLevel = 15 } } };
            _data.Cafe.Buildings.Add(fish);
            _data.Cafe.Guests.Add(new GuestData { Id = "guest", PlayerLevel = 8 });
            CollectionAssert.AreEqual(new[] { ("a", 0) }, FeatureRules.UnlockedBetween(_data, 1, 3), "'both' still needs its stage");
            CollectionAssert.AreEqual(new[] { ("fish", 1), ("guest", 0) }, FeatureRules.UnlockedBetween(_data, 4, 8), "several levels at once");
            CollectionAssert.AreEqual(new[] { ("fish", 2) }, FeatureRules.UnlockedBetween(_data, 14, 15));
            CollectionAssert.IsEmpty(FeatureRules.UnlockedBetween(_data, 5, 5));
        }
    }
}
