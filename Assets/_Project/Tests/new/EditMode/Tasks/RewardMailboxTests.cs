using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Items;
using BunDauPeo.Missions;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Hộp quà (spec Item 6.3, 8.3): thư thưởng vượt trần cạnh quà Dashboard, nhận tới trần, Nhận tất cả; chữ Item ở thư và màn kết quả.
    public class RewardMailboxTests
    {
        sealed class Rig
        {
            public LocalGameServer Server;
            public PlayerSave Save = new();
            public CommandGate Gate;
            public GiftService Gifts;
            public RewardMailService Rewards;
            public MailService Mail;
            public int RewardChanged;
        }

        [TearDown]
        public void TearDown() => ServiceLocator.Clear();

        static async Task<Rig> MakeAsync(int cap, IEnumerable<GiftData> gifts = null, params (string id, long count)[] items)
        {
            var data = GachaRulesTests.Data();
            data.IngredientCap = cap;
            data.Items.Add(new ItemData { Id = "farm_a", Group = (int)ItemGroup.FarmIngredient });
            data.Items.Add(new ItemData { Id = "frag_a", Group = (int)ItemGroup.Fragment });
            var rig = new Rig();
            var now = new System.DateTime(2026, 12, 31, 12, 0, 0, System.DateTimeKind.Utc);
            rig.Server = new LocalGameServer(() => now, data);
            await rig.Server.SignInAsync();
            var boot = await rig.Server.BootstrapAsync();
            rig.Server.Gifts = gifts?.ToList() ?? new List<GiftData>();
            foreach (var (id, count) in items) rig.Server.State.Items.Add(new ItemCount(id, count));
            ServerStateApplier.Apply(rig.Save, rig.Server.State.Clone());
            rig.Gate = new CommandGate(_ => new TaskCompletionSource<bool>().Task);
            bool Apply(ServerState state)
            {
                ServerStateApplier.Apply(rig.Save, state);
                return true;
            }

            rig.Gifts = new GiftService(rig.Server, rig.Gate, Apply, () => "en", () => now.Ticks);
            rig.Rewards = new RewardMailService(rig.Server, rig.Gate, Apply);
            rig.Rewards.Changed += () => rig.RewardChanged++;
            rig.Mail = new MailService(rig.Save, () => true,
                new IMailSource[] { new GiftMailSource(rig.Gifts, rig.Save), new RewardMailSource(rig.Save) }, null, rig.Gifts, rig.Rewards);
            Assert.IsTrue(boot.Ok);
            return rig;
        }

        static void AddMail(Rig rig, string id, string source, string arg, params (string id, long count)[] items)
        {
            rig.Server.State.RewardMails.Add(new RewardMail
            {
                Id = id, SourceKey = source, SourceArg = arg, Items = items.Select(i => new ItemCount(i.id, i.count)).ToList(),
            });
            ServerStateApplier.Apply(rig.Save, rig.Server.State.Clone());
        }

        [Test]
        public async Task Mailbox_ListsRewardMails_WithDashboardGifts()
        {
            var start = new System.DateTime(2026, 12, 31, 0, 0, 0, System.DateTimeKind.Utc);
            var gift = new GiftData
            {
                Id = "g1", TitleVi = "Quà", TitleEn = "Gift", StartUtcTicks = start.Ticks, EndUtcTicks = start.AddDays(14).Ticks,
                Rewards = new List<GiftReward> { new() { Type = "Gem", Amount = 100 }, new() { Type = "farm_a", Amount = 5 } },
            };
            ServiceLocator.Register(new ItemLookup(ItemCatalogTests.Catalog(3, InventoryTests.Item("farm_a", ItemGroup.FarmIngredient))));
            var rig = await MakeAsync(10, new[] { gift });
            AddMail(rig, "m1", "mail.source.stage", "st_1_3", ("farm_a", 6));
            await rig.Gifts.RefreshAsync();

            var items = rig.Mail.Items();

            Assert.AreEqual(2, items.Count);
            var giftItem = items.Single(i => i.Action == MailAction.ClaimGift);
            var rewardItem = items.Single(i => i.Action == MailAction.ClaimReward);
            Assert.AreEqual("reward:m1", rewardItem.Id);
            Assert.AreEqual("mail.overflow_title", rewardItem.TitleKey);
            Assert.AreEqual(new[] { new ItemCount("farm_a", 6) }, rewardItem.Items.ToArray());
            CollectionAssert.Contains(GiftFormat.Lines(giftItem.Rewards), UiText.Get("inventory.title") + " ×5", "the Dashboard gift lists its Item line");
            Assert.IsFalse(MailRule.CanDeleteRead(items, rig.Save), "a held reward is not deletable");
            Assert.IsTrue(MailRule.HasRedDot(items, rig.Save, 0), "new reward mail = red dot");
        }

        [Test]
        public async Task Mailbox_ClaimRewardMail_PartialFit_RemainderShown()
        {
            var rig = await MakeAsync(3, null, ("farm_a", 2));
            AddMail(rig, "m1", "mail.source.stage", "st_1_3", ("farm_a", 4));

            var result = await rig.Rewards.ClaimAsync("m1");

            Assert.AreEqual(RewardClaimStatus.Ok, result.Status);
            Assert.AreEqual(new[] { new ItemCount("farm_a", 1) }, result.Stored.ToArray(), "only the room that was left");
            Assert.AreEqual(1, result.MailsLeft);
            var left = rig.Mail.Items().Single();
            Assert.AreEqual(new[] { new ItemCount("farm_a", 3) }, left.Items.ToArray(), "the remainder stays in the mail and is listed");
            Assert.AreEqual(1, rig.RewardChanged, "the mailbox redraws");
            Assert.AreEqual(3, rig.Save.Items.Single(i => i.Id == "farm_a").Count);
        }

        [Test]
        public async Task Mailbox_ClaimRewardMail_InventoryFull_ChangesNothing()
        {
            var rig = await MakeAsync(3, null, ("farm_a", 3));
            AddMail(rig, "m1", "mail.source.gift", "", ("farm_a", 4));

            var result = await rig.Rewards.ClaimAsync("m1");

            Assert.AreEqual(RewardClaimStatus.InventoryFull, result.Status);
            Assert.AreEqual(4, rig.Mail.Items().Single().Items[0].Count);
            Assert.AreEqual((RewardClaimStatus.Invalid), (await rig.Rewards.ClaimAsync("nope")).Status);
        }

        [Test]
        public async Task Mailbox_ClaimAll_IncludesRewardMails()
        {
            var rig = await MakeAsync(10);
            AddMail(rig, "m1", "mail.source.stage", "st_1_3", ("farm_a", 4));
            AddMail(rig, "m2", "mail.source.mission", "", ("farm_a", 2), ("frag_a", 5));

            var result = await rig.Rewards.ClaimAllAsync();

            Assert.AreEqual(RewardClaimStatus.Ok, result.Status);
            Assert.AreEqual(0, result.MailsLeft);
            Assert.AreEqual(0, rig.Mail.Items().Count);
            Assert.AreEqual((6L, 5L), (rig.Save.Items.Single(i => i.Id == "farm_a").Count, rig.Save.Items.Single(i => i.Id == "frag_a").Count));
            Assert.AreEqual(RewardClaimStatus.NothingToClaim, (await rig.Rewards.ClaimAllAsync()).Status);
        }

        [Test]
        public void GiftFormat_ItemLine_IconNameCount()
        {
            // Id lạ: tên = Id. Item có định nghĩa: tên theo khoá chữ; icon của định nghĩa vào ô, Id lạ không có sprite thì xám.
            Assert.AreEqual("farm_a ×6", InventoryText.Line(null, "farm_a", 6));
            Assert.AreEqual("farm_a ×1.000", InventoryText.Line(null, "farm_a", 1000).Replace(",", "."), "thousands separator follows the language");
            var definition = InventoryTests.Item("farm_a", ItemGroup.FarmIngredient);
            Assert.AreEqual(UiText.Get(definition.NameKey) + " ×6", InventoryText.Line(definition, "farm_a", 6));

            var texture = new Texture2D(2, 2);
            var icon = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.zero);
            TestData.Edit(definition, so => so.FindProperty("_icon").objectReferenceValue = icon);
            var image = new GameObject("Icon", typeof(Image)).GetComponent<Image>();
            try
            {
                ItemCardView.Paint(image, new InventoryEntry { Id = "farm_a", Count = 6, Definition = definition });
                Assert.AreSame(icon, image.sprite);
                Assert.AreEqual(Color.white, image.color);
                ItemCardView.Paint(image, new InventoryEntry { Id = "zzz", Count = 1 });
                Assert.AreEqual(ItemCardView.Palette.UnknownIcon, image.color);
            }
            finally
            {
                Object.DestroyImmediate(image.gameObject);
                Object.DestroyImmediate(icon);
                Object.DestroyImmediate(texture);
            }

            Assert.AreEqual("1-3", GiftFormat.SourceLine("mail.source.stage", "st_1_3").Split(' ').Last());
            Assert.AreEqual("mail.source.future", GiftFormat.SourceLine("mail.source.future", ""), "an unknown source key shows as is");
        }

        [Test]
        public void StageResult_ShowsItems_AndOverflowLine()
        {
            var language = GameLanguage.Current;
            try
            {
                GameLanguage.Current = Language.En;
                var items = new[] { new ItemCount("farm_a", 2), new ItemCount("frag_a", 1) };
                var line = CombatViewText.ItemsLine(items);
                StringAssert.Contains("farm_a ×2", line);
                StringAssert.Contains("frag_a ×1", line);
                Assert.AreEqual("", CombatViewText.ItemsLine(new List<ItemCount>()), "no Items: no line");

                var overflow = CombatViewText.OverflowLine(new[] { new ItemCount("farm_a", 3), new ItemCount("frag_a", 2) });
                StringAssert.Contains("5", overflow);
                StringAssert.DoesNotContain("#", overflow, "the key exists in the table");
                Assert.AreEqual("", CombatViewText.OverflowLine(new List<ItemCount>()), "nothing mailed: no line");
            }
            finally
            {
                GameLanguage.Current = language;
            }
        }

        [Test]
        public void Localization_MailAndResultKeysHaveViAndEn()
        {
            var language = GameLanguage.Current;
            try
            {
                foreach (var key in new[]
                         {
                             "mail.overflow_title", "mail.overflow_body", "mail.overflow_source", "mail.overflow_claim", "mail.source_stage", "mail.source_mission",
                             "mail.source_gift", "mail.source_gacha", "mail.source_dev", "mail.reward_got", "mail.reward_left", "mail.reward_full", "mail.gift_overflow",
                             "combat.items_line", "combat.items_overflow",
                         })
                {
                    GameLanguage.Current = Language.Vi;
                    var vi = UiText.Get(key);
                    GameLanguage.Current = Language.En;
                    var en = UiText.Get(key);
                    Assert.AreNotEqual("#" + key, vi, key + " (vi)");
                    Assert.AreNotEqual("#" + key, en, key + " (en)");
                    Assert.AreNotEqual(vi, en, key);
                }
            }
            finally
            {
                GameLanguage.Current = language;
            }
        }
    }
}
