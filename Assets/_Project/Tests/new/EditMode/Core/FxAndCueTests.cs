using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Âm-3: hiệu ứng (UiFxBurst, FxBank, FxLayer), các cue nối thêm (sự kiện chỉ bắn khi thật sự đổi) và bộ định tuyến âm theo tên nút.
    public class FxAndCueTests
    {
        private sealed class FakePlayer : ISoundPlayer
        {
            public readonly List<SoundCue> Cues = new();
            public void Play(SoundCue cue) => Cues.Add(cue);
            public void PlayClip(AudioClip clip) { }
            public void PlayMusic(MusicTrack track) { }
            public void StopLoop(SoundCue cue) { }
        }

        private static UiFxBurst Burst(int parts, bool loop = false)
        {
            var root = new GameObject("burst", typeof(RectTransform), typeof(UiFxBurst));
            var array = new Object[parts];
            for (var i = 0; i < parts; i++)
            {
                var part = new GameObject("p" + i, typeof(RectTransform), typeof(Image));
                part.transform.SetParent(root.transform, false);
                array[i] = part.transform;
            }

            var burst = root.GetComponent<UiFxBurst>();
            var so = new UnityEditor.SerializedObject(burst);
            var prop = so.FindProperty("_parts");
            prop.arraySize = parts;
            for (var i = 0; i < parts; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = array[i];
            so.FindProperty("_lifetime").floatValue = 1f;
            so.FindProperty("_loop").boolValue = loop;
            so.ApplyModifiedPropertiesWithoutUndo();
            return burst;
        }

        // ---- UiFxBurst ----

        [Test]
        public void Burst_PlaysThenStopsAfterLifetime_AndCanReplay()
        {
            var burst = Burst(5);
            burst.Play(new Vector2(10, 20));
            Assert.IsTrue(burst.IsPlaying);
            Assert.AreEqual(new Vector2(10, 20), ((RectTransform)burst.transform).anchoredPosition);

            burst.Advance(0.5f);
            Assert.IsTrue(burst.IsPlaying);
            burst.Advance(0.6f);
            Assert.IsFalse(burst.IsPlaying, "hết đời thì tự tắt");
            Assert.IsFalse(burst.gameObject.activeSelf);

            burst.Play(Vector2.zero);
            Assert.IsTrue(burst.IsPlaying, "hồ chứa dùng lại được");
            Object.DestroyImmediate(burst.gameObject);
        }

        [Test]
        public void Burst_Loop_NeverEnds_UntilStopped()
        {
            var burst = Burst(8, loop: true);
            burst.Play(Vector2.zero);
            for (var i = 0; i < 20; i++) burst.Advance(0.3f);
            Assert.IsTrue(burst.IsPlaying);
            burst.Stop();
            Assert.IsFalse(burst.IsPlaying);
            Object.DestroyImmediate(burst.gameObject);
        }

        [Test]
        public void Burst_WithoutParts_DoesNothing()
        {
            var burst = Burst(0);
            Assert.DoesNotThrow(() => burst.Play(Vector2.zero));
            Assert.IsFalse(burst.IsPlaying);
            Object.DestroyImmediate(burst.gameObject);
        }

        // ---- FxBank / prefab ----

        [Test]
        public void FxBank_EnsureBank_EveryIdHasPrefab_UnderPartCap_NoErrors()
        {
            var bank = FxBuilder.EnsureBank();
            CollectionAssert.IsEmpty(bank.Validate());
            foreach (var slot in bank.Slots)
            {
                Assert.IsNotNull(slot.Prefab, slot.Id.ToString());
                Assert.LessOrEqual(slot.Prefab.PartCount, UiFxBurst.MaxParts, slot.Id.ToString());
                Assert.IsTrue(slot.Prefab.HasAllReferences, slot.Id.ToString());
                StringAssert.EndsWith("_PH", slot.Prefab.name, "prefab tạm phải mang hậu tố _PH");
            }
        }

        [Test]
        public void FxBank_EnsureBank_KeepsPrefabUserAssigned()
        {
            var bank = FxBuilder.EnsureBank();
            var before = bank.Find(FxId.Hit).Prefab;
            FxBuilder.EnsureBank();
            Assert.AreSame(before, bank.Find(FxId.Hit).Prefab);
        }

        [Test]
        public void FxBank_Validate_FlagsDuplicateAndMissing()
        {
            var bank = ScriptableObject.CreateInstance<FxBank>();
            bank.EnsureSlots();
            Assert.IsFalse(bank.EnsureSlots(), "gọi lại không thêm gì");
            CollectionAssert.IsEmpty(bank.Validate());
            var so = new UnityEditor.SerializedObject(bank);
            so.FindProperty("_slots").arraySize = 1;
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsNotEmpty(bank.Validate());
            Object.DestroyImmediate(bank);
        }

        // ---- FxLayer ----

        private static (FxLayer layer, GameObject go) Layer(FxBank bank)
        {
            var canvas = new GameObject("c", typeof(RectTransform), typeof(Canvas));
            var go = new GameObject("layer", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            go.SetActive(false);
            var layer = go.AddComponent<FxLayer>();
            var so = new UnityEditor.SerializedObject(layer);
            so.FindProperty("_bank").objectReferenceValue = bank;
            so.FindProperty("_root").objectReferenceValue = go.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
            go.SetActive(true);
            return (layer, canvas);
        }

        [Test]
        public void FxLayer_CapsSimultaneousBursts_AndReusesPool()
        {
            var bank = FxBuilder.EnsureBank();
            var (layer, canvas) = Layer(bank);
            var played = 0;
            for (var i = 0; i < FxLayer.MaxActive + 4; i++) if (layer.PlayAtScreen(FxId.Hit, new Vector2(100, 100))) played++;
            Assert.AreEqual(FxLayer.MaxActive, played, "tối đa 6 vụ cùng lúc");
            Assert.AreEqual(FxLayer.MaxActive, layer.ActiveCount);

            foreach (var b in canvas.GetComponentsInChildren<UiFxBurst>(true)) b.Advance(5f);
            Assert.AreEqual(0, layer.ActiveCount);
            var children = canvas.GetComponentsInChildren<UiFxBurst>(true).Length;
            layer.PlayAtScreen(FxId.Hit, Vector2.zero);
            Assert.AreEqual(children, canvas.GetComponentsInChildren<UiFxBurst>(true).Length, "dùng lại, không Instantiate thêm");
            Object.DestroyImmediate(canvas);
        }

        [Test]
        public void FxLayer_EmptySlot_PlaysNothing_NoError()
        {
            var bank = ScriptableObject.CreateInstance<FxBank>();
            bank.EnsureSlots();
            var (layer, canvas) = Layer(bank);
            Assert.IsFalse(layer.PlayAtScreen(FxId.Hit, Vector2.zero));
            Object.DestroyImmediate(canvas);
            Object.DestroyImmediate(bank);
        }

        [Test]
        public void Fx_NoLayer_IsSilentNoOp()
        {
            Assert.IsNull(FxLayer.Current);
            Assert.DoesNotThrow(() =>
            {
                Fx.BurstScreenCenter(FxId.Confetti);
                Fx.BurstWorld(FxId.Hit, Vector3.zero);
                Fx.BurstAt(FxId.Hit, null);
                Fx.Shake(null);
            });
        }

        // ---- Cue thuần ----

        [TestCase("StoryBattleBackButton", true, SoundCue.UiBack)]
        [TestCase("CloseButton", true, SoundCue.UiBack)]
        [TestCase("ConfirmNoButton", true, SoundCue.UiBack)]
        [TestCase("ConfirmCancelButton", true, SoundCue.UiBack)]
        [TestCase("ConfirmYesButton", true, SoundCue.UiConfirm)]
        [TestCase("PlaceDoneButton", true, SoundCue.UiConfirm)]
        [TestCase("ConfirmOkButton", true, SoundCue.UiConfirm)]
        [TestCase("NavTabStory_PH_320x120", true, SoundCue.TabSwitch)]
        [TestCase("NotebookButton", true, SoundCue.UiClick)]
        [TestCase("BackpackButton", true, SoundCue.UiClick)]
        [TestCase("StartButton", true, SoundCue.UiClick)]
        [TestCase("CloseButton", false, SoundCue.UiDeny)]
        public void SoundRoute_ByButtonName(string name, bool interactable, SoundCue expected) =>
            Assert.AreEqual(expected, SoundRoute.ForButton(name, interactable));

        [Test]
        public void MiniGameCues_Memory()
        {
            Assert.AreEqual(SoundCue.CardFlip, MiniGameCues.Memory(false, true, 5, 5, false));
            Assert.AreEqual(SoundCue.CardMatch, MiniGameCues.Memory(false, true, 5, 4, true));
            Assert.AreEqual(SoundCue.CardMismatch, MiniGameCues.Memory(false, true, 5, 4, false));
            Assert.IsNull(MiniGameCues.Memory(true, true, 5, 5, false), "chạm lá đã lật: im");
        }

        [Test]
        public void MiniGameCues_Connect()
        {
            Assert.AreEqual(SoundCue.TileConnect, MiniGameCues.Connect(6, 5, 2, 2, false));
            Assert.AreEqual(SoundCue.TileShuffle, MiniGameCues.Connect(6, 6, 2, 1, false));
            Assert.AreEqual(SoundCue.TilePick, MiniGameCues.Connect(6, 6, 2, 2, true));
            Assert.IsNull(MiniGameCues.Connect(6, 6, 2, 2, false));
        }

        [Test]
        public void MiniGameCues_WordleRow_BestMarkWins()
        {
            Assert.AreEqual(SoundCue.LetterHit, MiniGameCues.WordleRow(new[] { LetterMark.Absent, LetterMark.Present, LetterMark.Correct }));
            Assert.AreEqual(SoundCue.LetterNear, MiniGameCues.WordleRow(new[] { LetterMark.Absent, LetterMark.Present }));
            Assert.AreEqual(SoundCue.LetterMiss, MiniGameCues.WordleRow(new[] { LetterMark.Absent, LetterMark.Absent }));
        }

        [Test]
        public void TimerWarning_OncePerSecond_InLastTen_ResetsPerGame()
        {
            var warn = new TimerWarning();
            Assert.IsFalse(warn.Step(30f));
            Assert.IsFalse(warn.Step(10.5f), "10,5 s làm tròn lên 11: chưa báo");
            var fired = new List<bool> { warn.Step(10f), warn.Step(9.9f), warn.Step(9.5f), warn.Step(9.01f), warn.Step(8.5f) };
            CollectionAssert.AreEqual(new[] { true, false, false, false, true }, fired, "mỗi giây nguyên một lần");
            Assert.IsFalse(warn.Step(0f), "hết giờ không báo");
            warn.Reset();
            Assert.IsTrue(warn.Step(3f));
        }

        // ---- Sự kiện chỉ bắn khi thật sự đổi ----

        private static RestaurantService NewRestaurant(PlayerSave save, Wallet wallet, LevelConfig levels)
        {
            var config = RestaurantTestData.Config();
            return new RestaurantService(config, save, wallet,
                new Roster(save, TestData.Catalog(RestaurantTestData.Worker("cook0", 0, 0, 0))), new ScriptedRandom(0.0), new FakeClock(), levels, () => true,
                payFurniture: wallet.PayFrom(config, save));
        }

        [Test]
        public void FurnitureService_Acted_FiresOnRealActions_NotOnRefresh()
        {
            var save = new PlayerSave();
            var wallet = new Wallet(save);
            wallet.Grant(CurrencyType.Coin, 100000);
            var config = RestaurantTestData.Config();
            var service = new FurnitureService(save, wallet, config, () => 3, () => true, pay: wallet.PayFrom(config, save));
            var acts = new List<FurnitureAction>();
            service.Acted += acts.Add;

            service.Refresh();
            Assert.IsEmpty(acts, "làm tươi (đổi số bàn, lên cấp) không phải hành động");

            Assert.AreEqual(FurnitureStatus.Success, service.BuyAsync("plant", place: false).Sync().Status);
            Assert.AreEqual(FurnitureStatus.Success, service.Place("plant").Status);
            var index = service.Layout().FindIndex(p => p.Def.Id == "plant");
            Assert.AreEqual(FurnitureStatus.Success, service.Store(index).Status);
            Assert.AreNotEqual(FurnitureStatus.Success, service.Place("shelf").Status, "không có trong Kho: không có hành động");

            CollectionAssert.AreEqual(new[] { FurnitureAction.Bought, FurnitureAction.Placed, FurnitureAction.PickedUp }, acts);
        }

        [Test]
        public void Triggers_Furniture_MapsActionsToCues_AndSimulationArrival()
        {
            var save = new PlayerSave();
            var wallet = new Wallet(save);
            wallet.Grant(CurrencyType.Coin, 100000);
            var levels = ScriptableObject.CreateInstance<LevelConfig>();
            var restaurant = NewRestaurant(save, wallet, levels);
            var fake = new FakePlayer();
            SoundTriggers.Attach(fake, restaurant, null);

            restaurant.Furniture.BuyAsync("plant", place: false).Sync();
            restaurant.Furniture.Place("plant");
            restaurant.Furniture.Store(restaurant.Furniture.Layout().FindIndex(p => p.Def.Id == "plant"));
            restaurant.Furniture.Refresh();

            CollectionAssert.AreEqual(new[] { SoundCue.FurnitureBuy, SoundCue.FurniturePlace, SoundCue.FurniturePickup }, fake.Cues.Where(c =>
                c == SoundCue.FurnitureBuy || c == SoundCue.FurniturePlace || c == SoundCue.FurniturePickup).ToArray());
            Assert.IsFalse(fake.Cues.Contains(SoundCue.QualityStar) && restaurant.Quality.Stars == 0, "không sao mới thì không có cue sao");
            Object.DestroyImmediate(levels);
        }
    }
}
