using System;
using System.Linq;
using BunDauPeo.Boot;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.Gacha;
using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace BunDauPeo.Tests
{
    public class ProjectSetupTests
    {
        private const string TempAsset = "Assets/_Project/Tests/_TempSetupTest.asset";
        private const string TempBanner = "Assets/_Project/Tests/_TempBanner.asset";

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(TempAsset);
            AssetDatabase.DeleteAsset(TempBanner);
        }

        // Spec bước 3+4 H3: dựng lại Tiêu đề xoá art user làm tay, nên không còn menu hay hàm làm việc đó.
        [Test]
        public void ProjectSetup_HasNoRebuildTitleSceneMenu()
        {
            var methods = typeof(ProjectSetup).GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.IsFalse(methods.Any(m => m.Name == "RebuildTitleScene"), "còn hàm RebuildTitleScene");
            var menus = methods.SelectMany(m => m.GetCustomAttributes(typeof(MenuItem), false).Cast<MenuItem>()).Select(a => a.menuItem);
            Assert.IsFalse(menus.Any(p => p.Contains("Rebuild Title Scene")), "còn menu Rebuild Title Scene");
        }

        // D-023: scene Quán đã có (đã sắp xếp, user chỉnh) thì Setup Project không được dựng lại để đè.
        [Test]
        public void ShouldBuildRestaurantScene_OnlyWhenSceneMissing()
        {
            Assert.IsTrue(ProjectSetup.ShouldBuildRestaurantScene(false));
            Assert.IsFalse(ProjectSetup.ShouldBuildRestaurantScene(true));
        }

        // Boot không được nạp scene đã xoá: mọi tên scene trong RemovedScenePaths (không chỉ "Gacha") phải được sửa; scene còn sống thì giữ.
        [Test]
        public void IsStaleStartScene_EmptyAndEveryRemovedScene_ButNotLiveOnes()
        {
            Assert.IsTrue(ProjectSetup.IsStaleStartScene(""));
            Assert.IsTrue(ProjectSetup.IsStaleStartScene(null));
            foreach (var path in ProjectSetup.RemovedScenePaths)
            {
                var name = System.IO.Path.GetFileNameWithoutExtension(path);
                Assert.IsTrue(ProjectSetup.IsStaleStartScene(name), name);
            }

            foreach (var live in new[] { "Battle", "Boot", "Title" })
                Assert.IsFalse(ProjectSetup.IsStaleStartScene(live), live);
        }

        // Spec UI hub C 5.1: "Restaurant" là mặc định cũ của đợt A nên cũng đổi sang Tiêu đề; lựa chọn khác của user giữ.
        [Test]
        public void StartScene_StaleOrOldDefaultBecomesTitle_OthersKept()
        {
            foreach (var stale in new[] { "", "Gacha", "Restaurant" })
                Assert.IsTrue(ProjectSetup.IsStaleStartScene(stale), stale);
            foreach (var keep in new[] { "Battle", "Title" })
                Assert.IsFalse(ProjectSetup.IsStaleStartScene(keep), keep);

            try
            {
                foreach (var start in new[] { "", "Gacha", "Restaurant" })
                {
                    SetBootStartScene(start);
                    ProjectSetup.WireBootScene();
                    Assert.AreEqual("Title", ReadBootStartScene(), $"from '{start}'");
                }

                SetBootStartScene("Battle");
                ProjectSetup.WireBootScene();
                Assert.AreEqual("Battle", ReadBootStartScene(), "a deliberate choice is kept");
            }
            finally
            {
                SetBootStartScene("Title");
            }
        }

        private static void SetBootStartScene(string value)
        {
            var wasOpen = SceneManager.GetSceneByPath(ProjectSetup.BootScenePath).isLoaded;
            var scene = EditorSceneManager.OpenScene(ProjectSetup.BootScenePath, OpenSceneMode.Additive);
            try
            {
                var so = new SerializedObject(BootstrapIn(scene));
                so.FindProperty("_startScene").stringValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static string ReadBootStartScene()
        {
            var wasOpen = SceneManager.GetSceneByPath(ProjectSetup.BootScenePath).isLoaded;
            var scene = EditorSceneManager.OpenScene(ProjectSetup.BootScenePath, OpenSceneMode.Additive);
            try
            {
                return new SerializedObject(BootstrapIn(scene)).FindProperty("_startScene").stringValue;
            }
            finally
            {
                if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void GetOrCreateAsset_Existing_KeepsItAndSkipsInit()
        {
            var first = ProjectSetup.GetOrCreateAsset<CharacterCatalog>(TempAsset, _ => { });
            var called = false;
            var second = ProjectSetup.GetOrCreateAsset<CharacterCatalog>(TempAsset, _ => called = true);
            Assert.AreSame(first, second);
            Assert.IsFalse(called);
        }

        [Test]
        public void SampleCatalog_IsValid_AndCoversAllRarities()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(ProjectSetup.CatalogPath);
            Assert.IsNotNull(catalog);
            Assert.GreaterOrEqual(catalog.Items.Count, 6);
            CollectionAssert.IsEmpty(catalog.Validate());
            foreach (var c in catalog.Items)
            {
                CollectionAssert.IsEmpty(c.Validate());
                Assert.IsNotNull(c.Portrait);
            }

            foreach (Rarity r in Enum.GetValues(typeof(Rarity)))
                Assert.IsTrue(catalog.Items.Any(c => c.Rarity == r), r.ToString());
        }

        [Test]
        public void NewGameConfig_StartersAreInCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(ProjectSetup.CatalogPath);
            var config = AssetDatabase.LoadAssetAtPath<NewGameConfig>(ProjectSetup.NewGameConfigPath);
            Assert.IsNotEmpty(config.StarterCharacters);
            foreach (var c in config.StarterCharacters) Assert.IsTrue(catalog.TryGet(c.Id, out _), c.Id);
        }

        [Test]
        public void Stages_AllTwentyHaveOneStoryLine_ViAndEn()
        {
            ProjectSetup.Run();
            var stages = AssetDatabase.FindAssets("t:StageDefinition", new[] { "Assets/_Project/Combat/Data/new/Stages" })
                .Select(g => AssetDatabase.LoadAssetAtPath<StageDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToArray();

            Assert.AreEqual(20, stages.Count(s => s.Story != null));
            foreach (var stage in stages.Where(s => s.Story != null))
            {
                Assert.AreEqual(1, stage.Story.Count, stage.Id);
                Assert.IsFalse(stage.Story.Text(0).StartsWith("#"), stage.Id);
            }
        }

        [Test]
        public void BuildSettings_BootTitleRestaurantBattle_OldScenesGone()
        {
            ProjectSetup.Run();

            // Đọc lại sau Run (L-032): dựng scene bằng NewScene(Single) dỡ mọi asset đã nạp trước đó.
            var scenes = EditorBuildSettings.scenes;
            CollectionAssert.AreEqual(
                new[] { ProjectSetup.BootScenePath, ProjectSetup.TitleScenePath, ProjectSetup.RestaurantScenePath, ProjectSetup.BattleScenePath },
                scenes.Select(s => s.path).ToArray());
            Assert.IsTrue(scenes.All(s => s.enabled));
            foreach (var path in ProjectSetup.RemovedScenePaths)
                Assert.IsNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(path), $"{path} must be deleted");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(ProjectSetup.RestaurantScenePath));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(ProjectSetup.TitleScenePath));
            Assert.AreEqual("Title", ReadBootStartScene(), "Boot opens the title screen");

            // Chạy lại không lỗi và không đổi thứ tự.
            Assert.DoesNotThrow(ProjectSetup.Run);
            CollectionAssert.AreEqual(
                new[] { ProjectSetup.BootScenePath, ProjectSetup.TitleScenePath, ProjectSetup.RestaurantScenePath, ProjectSetup.BattleScenePath },
                EditorBuildSettings.scenes.Select(s => s.path).ToArray());
        }

        [Test]
        public void BootScene_IsFirstInBuild_AndBootstrapIsWired()
        {
            Assert.AreEqual(ProjectSetup.BootScenePath, EditorBuildSettings.scenes[0].path);
            // Scene đang mở sẵn trong Editor thì không được đóng nó khi test xong.
            var wasOpen = SceneManager.GetSceneByPath(ProjectSetup.BootScenePath).isLoaded;
            var scene = EditorSceneManager.OpenScene(ProjectSetup.BootScenePath, OpenSceneMode.Additive);
            try
            {
                var bootstrap = scene.GetRootGameObjects().Select(g => g.GetComponent<GameBootstrap>()).Single(b => b != null);
                var so = new SerializedObject(bootstrap);
                Assert.IsNotNull(so.FindProperty("_catalog").objectReferenceValue);
                Assert.IsNotNull(so.FindProperty("_newGameConfig").objectReferenceValue);
                Assert.IsNotNull(so.FindProperty("_bannerCatalog").objectReferenceValue);
            }
            finally
            {
                if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void SampleBanner_IsValid_AndInSampleCharacterCatalog()
        {
            var banner = AssetDatabase.LoadAssetAtPath<GachaBannerDefinition>(ProjectSetup.BannerPath);
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(ProjectSetup.CatalogPath);
            Assert.IsNotNull(banner);
            CollectionAssert.IsEmpty(banner.Validate());
            Assert.IsNotEmpty(banner.Id);
            foreach (var c in banner.Characters) Assert.IsTrue(catalog.TryGet(c.Id, out _), c.Id);
            foreach (Rarity r in Enum.GetValues(typeof(Rarity)))
                Assert.IsTrue(banner.Characters.Any(c => c.Rarity == r), r.ToString());
        }

        [Test]
        public void GetOrCreateBanner_NewAsset_HasSpecDefaults()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(ProjectSetup.CatalogPath);
            var banner = ProjectSetup.GetOrCreateBanner(TempBanner, catalog.Items.ToArray());
            Assert.AreEqual("banner_standard", banner.Id);
            Assert.AreEqual(new CurrencyAmount(CurrencyType.Gem, 100), banner.SingleCost.Single());
            Assert.AreEqual(new CurrencyAmount(CurrencyType.Gem, 900), banner.TenCost.Single());
            Assert.AreEqual(70f, banner.RarityWeights.R);
            Assert.AreEqual(25f, banner.RarityWeights.SR);
            Assert.AreEqual(5f, banner.RarityWeights.SSR);
            Assert.AreEqual(50, banner.SsrPityThreshold);
            Assert.IsTrue(banner.GuaranteeSrInTen);
            Assert.AreEqual(1, banner.DuplicateFragments.R);
            Assert.AreEqual(1, banner.DuplicateFragments.SR);
            Assert.AreEqual(1, banner.DuplicateFragments.SSR);
        }

        [Test]
        public void BannerCatalog_ContainsSampleBanner()
        {
            var banner = AssetDatabase.LoadAssetAtPath<GachaBannerDefinition>(ProjectSetup.BannerPath);
            var catalog = AssetDatabase.LoadAssetAtPath<GachaBannerCatalog>(ProjectSetup.BannerCatalogPath);
            Assert.IsNotNull(catalog);
            CollectionAssert.IsEmpty(catalog.Validate());
            Assert.IsTrue(catalog.TryGet(banner.Id, out var found));
            Assert.AreSame(banner, found);
        }

        [Test]
        public void StarConfigAsset_ExistsAndValid()
        {
            var config = AssetDatabase.LoadAssetAtPath<StarConfig>(ProjectSetup.StarConfigPath);
            Assert.IsNotNull(config);
            CollectionAssert.IsEmpty(config.Validate());
        }

        [Test]
        public void BootScene_HasStarConfig() => Assert.IsNotNull(ReadBootField("_starConfig"));

        [Test]
        public void CreatesLevelConfigAsset()
        {
            var config = AssetDatabase.LoadAssetAtPath<LevelConfig>(ProjectSetup.LevelConfigPath);
            Assert.IsNotNull(config);
            CollectionAssert.IsEmpty(config.Validate());
        }

        [Test]
        public void BootScene_LevelConfigIsAssigned() => Assert.IsNotNull(ReadBootField("_levelConfig"));

        // 0 = Boot bỏ chờ bảng chữ ngay lập tức.
        [Test]
        public void BootScene_TextLoadTimeoutIsSet()
        {
            var wasOpen = SceneManager.GetSceneByPath(ProjectSetup.BootScenePath).isLoaded;
            var scene = EditorSceneManager.OpenScene(ProjectSetup.BootScenePath, OpenSceneMode.Additive);
            try
            {
                var timeout = new SerializedObject(BootstrapIn(scene)).FindProperty("_textLoadTimeoutSeconds");
                Assert.IsNotNull(timeout);
                Assert.Greater(timeout.floatValue, 0f);
            }
            finally
            {
                if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void BattleStages_HaveExpPotionRewards()
        {
            var stages = AssetDatabase.FindAssets("t:StageDefinition", new[] { "Assets/_Project/Combat/Data/new/Stages" })
                .Select(g => AssetDatabase.LoadAssetAtPath<StageDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            var battles = stages.Where(s => s.Kind == StageKind.Battle).ToArray();
            Assert.AreEqual(20, battles.Length);
            foreach (var s in battles)
            {
                Assert.AreEqual(10, s.FirstClearReward.Single(r => r.Type == CurrencyType.ExpPotion).Amount, s.Id);
                Assert.AreEqual(3, s.RepeatReward.Single(r => r.Type == CurrencyType.ExpPotion).Amount, s.Id);
            }

            foreach (var s in stages.Where(s => s.Kind == StageKind.Story))
                Assert.IsFalse(s.FirstClearReward.Any(r => r.Type == CurrencyType.ExpPotion), s.Id);
        }

        [Test]
        public void WireBootScene_FillsMissingBannerCatalog()
        {
            try
            {
                SetBootBannerCatalog(null);
                ProjectSetup.WireBootScene();
                Assert.IsNotNull(ReadBootBannerCatalog());
            }
            finally
            {
                ProjectSetup.WireBootScene();
            }
        }

        // Mở scene từ đĩa (L-002): nếu scene chưa mở thì giá trị đọc ra là giá trị đã lưu trong file.
        private static void SetBootBannerCatalog(Object value)
        {
            var wasOpen = SceneManager.GetSceneByPath(ProjectSetup.BootScenePath).isLoaded;
            var scene = EditorSceneManager.OpenScene(ProjectSetup.BootScenePath, OpenSceneMode.Additive);
            try
            {
                var so = new SerializedObject(BootstrapIn(scene));
                so.FindProperty("_bannerCatalog").objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static Object ReadBootBannerCatalog() => ReadBootField("_bannerCatalog");

        private static Object ReadBootField(string field)
        {
            var wasOpen = SceneManager.GetSceneByPath(ProjectSetup.BootScenePath).isLoaded;
            var scene = EditorSceneManager.OpenScene(ProjectSetup.BootScenePath, OpenSceneMode.Additive);
            try
            {
                return new SerializedObject(BootstrapIn(scene)).FindProperty(field).objectReferenceValue;
            }
            finally
            {
                if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static GameBootstrap BootstrapIn(Scene scene) =>
            scene.GetRootGameObjects().Select(g => g.GetComponent<GameBootstrap>()).Single(b => b != null);

        [Test]
        public void SampleCharacters_StarsMatchRarity()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(ProjectSetup.CatalogPath);
            // Giá trị cụ thể theo Id, không dùng lại công thức của ProjectSetup nên đổi thứ tự enum sẽ bị bắt.
            var expected = new System.Collections.Generic.Dictionary<string, int>
            {
                ["char_nem_chua"] = 1, ["char_cha_com"] = 1, ["char_dau_phu"] = 1,
                ["char_mam_tom"] = 2, ["char_long_doi"] = 2, ["char_bun_la"] = 3,
            };
            foreach (var pair in expected)
            {
                Assert.IsTrue(catalog.TryGet(pair.Key, out var c), pair.Key);
                Assert.AreEqual(pair.Value, c.Stars, pair.Key);
            }
        }

        [Test]
        public void Run_FillsZeroStars_AndKeepsUserValues()
        {
            const string zeroPath = "Assets/_Project/Characters/Data/new/Characters/char_nem_chua.asset";
            const string keepPath = "Assets/_Project/Characters/Data/new/Characters/char_bun_la.asset";
            SetStars(LoadCharacter(zeroPath), 0);
            SetStars(LoadCharacter(keepPath), 4);
            try
            {
                ProjectSetup.Run();
                // Nạp lại sau Run: Run có thể dựng scene (NewScene Single) và dỡ asset đã nạp trước đó (L-002, L-032).
                Assert.AreEqual(1, LoadCharacter(zeroPath).Stars, "zero stars is filled from rarity");
                Assert.AreEqual(4, LoadCharacter(keepPath).Stars, "a user-set value is never overwritten");
            }
            finally
            {
                SetStars(LoadCharacter(zeroPath), 1);
                SetStars(LoadCharacter(keepPath), 3);
                AssetDatabase.SaveAssets();
            }
        }

        private static CharacterDefinition LoadCharacter(string path) => AssetDatabase.LoadAssetAtPath<CharacterDefinition>(path);

        private static void SetStars(CharacterDefinition c, int stars)
        {
            var so = new SerializedObject(c);
            so.FindProperty("_stars").intValue = stars;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [Test]
        public void SampleCharacters_ClassMatchSpecTable()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(ProjectSetup.CatalogPath);
            // Viết thẳng theo spec Combat 3.2, tra theo Id, không dùng lại bảng của ProjectSetup.
            var expected = new System.Collections.Generic.Dictionary<string, CharacterClass>
            {
                ["char_nem_chua"] = CharacterClass.Fighter, ["char_cha_com"] = CharacterClass.Marksman,
                ["char_dau_phu"] = CharacterClass.Support, ["char_mam_tom"] = CharacterClass.Mage,
                ["char_long_doi"] = CharacterClass.Tank, ["char_bun_la"] = CharacterClass.Fighter,
            };
            foreach (var pair in expected)
            {
                Assert.IsTrue(catalog.TryGet(pair.Key, out var c), pair.Key);
                Assert.AreEqual(pair.Value, c.Class, pair.Key);
            }

            foreach (var cls in new[] { CharacterClass.Tank, CharacterClass.Fighter, CharacterClass.Support, CharacterClass.Marksman, CharacterClass.Mage })
                Assert.Contains(cls, new System.Collections.Generic.List<CharacterClass>(expected.Values), $"no sample character of class {cls}");
        }

        [Test]
        public void Run_FillsUnsetClass_AndKeepsUserValues()
        {
            const string unsetPath = "Assets/_Project/Characters/Data/new/Characters/char_nem_chua.asset";
            const string keepPath = "Assets/_Project/Characters/Data/new/Characters/char_bun_la.asset";
            SetClass(LoadCharacter(unsetPath), CharacterClass.Unset);
            SetClass(LoadCharacter(keepPath), CharacterClass.Mage);
            try
            {
                ProjectSetup.Run();
                Assert.AreEqual(CharacterClass.Fighter, LoadCharacter(unsetPath).Class, "unset class is filled from the sample table");
                Assert.AreEqual(CharacterClass.Mage, LoadCharacter(keepPath).Class, "a user-set class is never overwritten");
            }
            finally
            {
                SetClass(LoadCharacter(unsetPath), CharacterClass.Fighter);
                SetClass(LoadCharacter(keepPath), CharacterClass.Fighter);
                AssetDatabase.SaveAssets();
            }
        }

        private static void SetClass(CharacterDefinition c, CharacterClass cls)
        {
            var so = new SerializedObject(c);
            so.FindProperty("_class").enumValueIndex = (int)cls;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [Test]
        public void Run_AfterSampleIdWasRenamed_DoesNotThrow()
        {
            const string path = "Assets/_Project/Characters/Data/new/Characters/char_nem_chua.asset";
            var original = LoadCharacter(path).Id;
            SetId(LoadCharacter(path), "renamed_by_test");
            try
            {
                Assert.DoesNotThrow(ProjectSetup.Run);
                CollectionAssert.IsEmpty(AssetDatabase.FindAssets("renamed_by_test", new[] { "Assets/_Project/Items" }), "renaming a character must not create a second fragment item");
            }
            finally
            {
                // Nạp lại theo đường dẫn: Run dựng scene có thể đã dỡ asset cũ, khi đó SetId ném lỗi và id sai nằm lại trên đĩa (L-032).
                var asset = LoadCharacter(path);
                SetId(asset, original);
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssets();
            }
        }

        private static void SetId(UnityEngine.Object asset, string id)
        {
            var so = new SerializedObject(asset);
            so.FindProperty("_id").stringValue = id;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [Test]
        public void SampleRestaurantConfig_IsValid()
        {
            var config = AssetDatabase.LoadAssetAtPath<RestaurantConfig>(ProjectSetup.RestaurantConfigPath);
            Assert.IsNotNull(config);
            CollectionAssert.IsEmpty(config.Validate());
            Assert.AreEqual(6, config.Dishes.Count, "3 món gốc + 3 món mở bằng Thực đơn mở món");
            Assert.AreEqual(3, config.BaseMenuDishes);
            Assert.AreEqual(3, config.Customers.Count);
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(ProjectSetup.UpgradeCatalogPath), config.Upgrades);
        }

        // Bảng viết thẳng từ spec 3.4, không dùng lại dữ liệu của ProjectSetup nên sửa nhầm một con số sẽ bị bắt.
        private static readonly (string Id, UpgradeEffect Effect, float[] Values, long[] Coins, long[] Materials, int[] Gates)[] SpecUpgrades =
        {
            ("up_tables", UpgradeEffect.Tables, new[] { 4f, 5f, 6f, 7f, 8f }, new[] { 300L, 600, 1200, 2400, 4800 }, new[] { 5L, 10, 15, 20, 25 }, new[] { 2, 6, 10, 14, 18 }),
            ("up_cook_slots", UpgradeEffect.CookSlots, new[] { 2f, 3f }, new[] { 500L, 1500 }, new[] { 10L, 30 }, new[] { 6, 14 }),
            ("up_serve_slots", UpgradeEffect.ServeSlots, new[] { 2f, 3f }, new[] { 500L, 1500 }, new[] { 10L, 30 }, new[] { 6, 14 }),
            ("up_cashier_slots", UpgradeEffect.CashierSlots, new[] { 2f, 3f }, new[] { 500L, 1500 }, new[] { 10L, 30 }, new[] { 6, 14 }),
            ("up_arrivals", UpgradeEffect.ArrivalInterval, new[] { 0.9f, 0.81f, 0.73f, 0.66f, 0.59f }, new[] { 300L, 600, 1200, 2400, 4800 }, new[] { 5L, 10, 15, 20, 25 }, new[] { 2, 6, 10, 14, 18 }),
            ("up_prices", UpgradeEffect.DishPrice, new[] { 1.1f, 1.2f, 1.3f, 1.4f, 1.5f }, new[] { 400L, 800, 1600, 3200, 6400 }, new[] { 5L, 10, 15, 20, 25 }, new[] { 2, 6, 10, 14, 18 }),
            ("up_cook_speed", UpgradeEffect.CookSpeed, new[] { 0.9f, 0.8f, 0.7f, 0.6f, 0.5f }, new[] { 300L, 600, 1200, 2400, 4800 }, new[] { 5L, 10, 15, 20, 25 }, new[] { 2, 6, 10, 14, 18 }),
            ("up_serve_speed", UpgradeEffect.ServeSpeed, new[] { 0.9f, 0.8f, 0.7f, 0.6f, 0.5f }, new[] { 300L, 600, 1200, 2400, 4800 }, new[] { 5L, 10, 15, 20, 25 }, new[] { 2, 6, 10, 14, 18 }),
            ("up_cashier_speed", UpgradeEffect.CashierSpeed, new[] { 0.9f, 0.8f, 0.7f, 0.6f, 0.5f }, new[] { 300L, 600, 1200, 2400, 4800 }, new[] { 5L, 10, 15, 20, 25 }, new[] { 2, 6, 10, 14, 18 }),
            ("up_waiting_line", UpgradeEffect.WaitingLine, new[] { 6f, 8f, 10f, 12f, 14f }, new[] { 300L, 600, 1200, 2400, 4800 }, new[] { 5L, 10, 15, 20, 25 }, new[] { 2, 6, 10, 14, 18 }),
            ("up_menu_dishes", UpgradeEffect.MenuDishes, new[] { 4f, 5f, 6f }, new[] { 600L, 1200, 2400 }, new[] { 10L, 20, 30 }, new[] { 6, 12, 18 }),
        };

        // Bảng nội thất chất lượng viết thẳng từ spec 4.2 (2 món mỗi mục, điểm 40/60, Thời tiết xấu 50/50): id → mục, điểm, cấp mở.
        private static readonly (string Id, QualityCategory Category, int Points, int Level)[] SpecQualityFurniture =
        {
            ("broom", QualityCategory.Hygiene, 40, 2), ("robot_vacuum", QualityCategory.Hygiene, 60, 10),
            ("alarm_bell", QualityCategory.Safety, 40, 4), ("camera", QualityCategory.Safety, 60, 5),
            ("waiting_chairs", QualityCategory.Waiting, 40, 5), ("toilet", QualityCategory.Waiting, 60, 10),
            ("water_cooler", QualityCategory.Drinks, 40, 2), ("cold_bar", QualityCategory.Drinks, 60, 14),
            ("tv_speaker", QualityCategory.Entertainment, 40, 7), ("karaoke", QualityCategory.Entertainment, 60, 12),
            ("umbrella_stand", QualityCategory.BadWeather, 50, 3), ("towel_tray", QualityCategory.BadWeather, 50, 4),
        };

        [Test]
        public void SampleFurniture_QualityItemsMatchSpecTable_AndEachCategoryReaches100()
        {
            var config = AssetDatabase.LoadAssetAtPath<RestaurantConfig>(ProjectSetup.RestaurantConfigPath);
            var totals = new System.Collections.Generic.Dictionary<QualityCategory, int>();
            foreach (var row in SpecQualityFurniture)
            {
                Assert.IsTrue(config.Furniture.TryGet(row.Id, out var def), row.Id);
                Assert.AreEqual(row.Category, def.Category, row.Id);
                Assert.AreEqual(row.Points, def.QualityPoints, row.Id);
                Assert.AreEqual(row.Level, def.RequiredPlayerLevel, row.Id);
                Assert.AreEqual(1, def.MaxOwned, row.Id);
                CollectionAssert.IsEmpty(def.Validate(), row.Id);
                totals.TryGetValue(row.Category, out var sum);
                totals[row.Category] = sum + row.Points;
            }

            foreach (var pair in totals) Assert.AreEqual(100, pair.Value, $"{pair.Key}: mua đủ 2 món phải đạt 100");
            Assert.AreEqual(6, totals.Count);
        }

        [Test]
        public void SampleFurniture_CleaningRatesMatchSpec()
        {
            var config = AssetDatabase.LoadAssetAtPath<RestaurantConfig>(ProjectSetup.RestaurantConfigPath);
            config.Furniture.TryGet("broom", out var broom);
            config.Furniture.TryGet("robot_vacuum", out var robot);

            Assert.AreEqual(0.05f, broom.CleaningPerSecond, 1e-6f);
            Assert.AreEqual(0.15f, robot.CleaningPerSecond, 1e-6f);
        }

        [Test]
        public void SampleDishes_NewThreeAreAfterTheBaseThree()
        {
            var config = AssetDatabase.LoadAssetAtPath<RestaurantConfig>(ProjectSetup.RestaurantConfigPath);

            Assert.AreEqual("Bún đậu mắm tôm", config.Dishes[0].DisplayName);
            Assert.AreEqual("Dồi sụn", config.Dishes[3].DisplayName);
            Assert.AreEqual("Thịt chân giò luộc", config.Dishes[4].DisplayName);
            Assert.AreEqual("Lòng luộc", config.Dishes[5].DisplayName);
        }

        [Test]
        public void SampleUpgrades_MatchSpecTable()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(ProjectSetup.UpgradeCatalogPath);
            Assert.IsNotNull(catalog);
            Assert.AreEqual(SpecUpgrades.Length, catalog.Items.Count);
            foreach (var row in SpecUpgrades)
            {
                Assert.IsTrue(catalog.TryGet(row.Id, out var upgrade), row.Id);
                Assert.AreEqual(row.Effect, upgrade.Effect, row.Id);
                Assert.AreEqual(row.Values.Length, upgrade.MaxLevel, row.Id);
                for (var i = 0; i < row.Values.Length; i++)
                {
                    Assert.AreEqual(row.Gates[i], upgrade.Levels[i].RequiredPlayerLevel, $"{row.Id} level {i + 1} required player level");
                    Assert.AreEqual(row.Values[i], upgrade.Levels[i].Value, 1e-6f, $"{row.Id} level {i + 1} value");
                    CollectionAssert.AreEqual(
                        new[] { new CurrencyAmount(CurrencyType.Coin, row.Coins[i]), new CurrencyAmount(CurrencyType.Material, row.Materials[i]) },
                        upgrade.Levels[i].Cost, $"{row.Id} level {i + 1} cost");
                }
            }
        }

        [Test]
        public void BootScene_HasRestaurantConfig()
        {
            var config = ReadBootReference("_restaurantConfig");
            Assert.IsNotNull(config);
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<RestaurantConfig>(ProjectSetup.RestaurantConfigPath), config);
        }

        [Test]
        public void BootScene_HasCombatConfig()
        {
            var config = ReadBootReference("_combatConfig");
            Assert.IsNotNull(config);
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<CombatConfig>(ProjectSetup.CombatConfigPath), config);
        }

        [Test]
        public void Setup_RerunKeepsEditedRestaurantValues()
        {
            var original = LoadRestaurantConfig().BaseTables;
            SetBaseTables(LoadRestaurantConfig(), 7);
            try
            {
                ProjectSetup.Run();
                Assert.AreEqual(7, LoadRestaurantConfig().BaseTables);
            }
            finally
            {
                var config = LoadRestaurantConfig();
                SetBaseTables(config, original);
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
            }
        }

        // Nạp lại sau mỗi lần Run(): Run dựng scene bằng NewScene(Single) và dỡ asset đã nạp trước đó (L-002, L-032).
        private static RestaurantConfig LoadRestaurantConfig() =>
            AssetDatabase.LoadAssetAtPath<RestaurantConfig>(ProjectSetup.RestaurantConfigPath);

        private static void SetBaseTables(RestaurantConfig config, int value)
        {
            var so = new SerializedObject(config);
            so.FindProperty("_baseTables").intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static CombatConfig SampleCombatConfig() =>
            AssetDatabase.LoadAssetAtPath<CombatConfig>(ProjectSetup.CombatConfigPath);

        private static EnemyDefinition SampleEnemy(string file) =>
            AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"Assets/_Project/Combat/Data/new/Enemies/{file}.asset");

        [Test]
        public void SampleCombatConfig_IsValid()
        {
            var config = SampleCombatConfig();
            Assert.IsNotNull(config);
            CollectionAssert.IsEmpty(config.Validate());
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<StageCatalog>(ProjectSetup.StageCatalogPath), config.Stages);
            Assert.AreEqual(20, config.Stages.Items.Count);
        }

        [Test]
        public void SampleStages_MatchSpecTable()
        {
            const string F = "Ruồi Bàn", R = "Chuột Bếp", G = "Gián Kho", C = "Thủ lĩnh Chuột", S = "Gián Thép", K = "Chuột Chúa";
            CurrencyAmount M(long n) => new CurrencyAmount(CurrencyType.Material, n);
            CurrencyAmount Gem(long n) => new CurrencyAmount(CurrencyType.Gem, n);
            CurrencyAmount P(long n) => new CurrencyAmount(CurrencyType.ExpPotion, n);
            // Viết thẳng theo spec Combat 3.5, theo đúng thứ tự nút.
            var expected = new (string Id, StageKind Kind, string[][] Waves, int Cost, CurrencyAmount[] First, CurrencyAmount[] Repeat)[]
            {
                ("st_1_1", StageKind.Battle, new[] { new[] { F, F } }, 10, new[] { M(30), Gem(150), P(10) }, new[] { M(30), Gem(30), P(3) }),
                ("st_1_2", StageKind.Battle, new[] { new[] { F, F }, new[] { F, F, F } }, 10, new[] { M(40), Gem(150), P(10) }, new[] { M(40), Gem(30), P(3) }),
                ("st_1_3", StageKind.Battle, new[] { new[] { F, R }, new[] { R, R }, new[] { F, R, R } }, 10, new[] { M(50), Gem(150), P(10) }, new[] { M(50), Gem(30), P(3) }),
                ("st_1_4", StageKind.Battle, new[] { new[] { F, F, R }, new[] { R, R } }, 10, new[] { M(60), Gem(150), P(10) }, new[] { M(60), Gem(30), P(3) }),
                ("st_1_5", StageKind.Battle, new[] { new[] { R, R }, new[] { F, R, R } }, 10, new[] { M(70), Gem(200), P(10) }, new[] { M(70), Gem(40), P(3) }),
                ("st_1_6", StageKind.Battle, new[] { new[] { F, R }, new[] { R, R } }, 10, new[] { M(80), Gem(200), P(10) }, new[] { M(80), Gem(40), P(3) }),
                ("st_1_7", StageKind.Battle, new[] { new[] { R, R }, new[] { G, R } }, 10, new[] { M(90), Gem(200), P(10) }, new[] { M(90), Gem(40), P(3) }),
                ("st_1_8", StageKind.Battle, new[] { new[] { G, R }, new[] { R, R, R } }, 10, new[] { M(100), Gem(200), P(10) }, new[] { M(100), Gem(40), P(3) }),
                ("st_1_9", StageKind.Battle, new[] { new[] { G, R }, new[] { G, R, R } }, 10, new[] { M(110), Gem(200), P(10) }, new[] { M(110), Gem(40), P(3) }),
                ("st_1_10", StageKind.Battle, new[] { new[] { R, R }, new[] { G, R }, new[] { C } }, 10, new[] { M(150), Gem(500), P(10) }, new[] { M(150), Gem(100), P(3) }),
                ("st_2_1", StageKind.Battle, new[] { new[] { G, S, S }, new[] { S, S, S } }, 10, new[] { M(120), Gem(250), P(10) }, new[] { M(120), Gem(50), P(3) }),
                ("st_2_2", StageKind.Battle, new[] { new[] { S, S, S, R }, new[] { G, S, S, G } }, 10, new[] { M(130), Gem(250), P(10) }, new[] { M(130), Gem(50), P(3) }),
                ("st_2_3", StageKind.Battle, new[] { new[] { G, S, S, R }, new[] { S, S, S } }, 10, new[] { M(140), Gem(250), P(10) }, new[] { M(140), Gem(50), P(3) }),
                ("st_2_4", StageKind.Battle, new[] { new[] { S, S, G, G }, new[] { S, S, S } }, 10, new[] { M(150), Gem(250), P(10) }, new[] { M(150), Gem(50), P(3) }),
                ("st_2_5", StageKind.Battle, new[] { new[] { S, S, G, G }, new[] { S, S, S } }, 10, new[] { M(160), Gem(250), P(10) }, new[] { M(160), Gem(50), P(3) }),
                ("st_2_6", StageKind.Battle, new[] { new[] { S, S, S, G }, new[] { S, S, G, G, G } }, 10, new[] { M(170), Gem(250), P(10) }, new[] { M(170), Gem(50), P(3) }),
                ("st_2_7", StageKind.Battle, new[] { new[] { S, S, S, G }, new[] { S, S, S, G, G } }, 10, new[] { M(180), Gem(250), P(10) }, new[] { M(180), Gem(50), P(3) }),
                ("st_2_8", StageKind.Battle, new[] { new[] { S, S, S }, new[] { S, S, G, G }, new[] { S, S, S, G } }, 10, new[] { M(190), Gem(250), P(10) }, new[] { M(190), Gem(50), P(3) }),
                ("st_2_9", StageKind.Battle, new[] { new[] { S, S, S }, new[] { S, S, G, G }, new[] { S, S, S, G } }, 10, new[] { M(200), Gem(250), P(10) }, new[] { M(200), Gem(50), P(3) }),
                ("st_2_10", StageKind.Battle, new[] { new[] { S, S, S }, new[] { S, S, S, S }, new[] { K } }, 10, new[] { M(250), Gem(500), P(10) }, new[] { M(250), Gem(100), P(3) }),
            };

            var items = SampleCombatConfig().Stages.Items;
            Assert.AreEqual(expected.Length, items.Count);
            for (var i = 0; i < expected.Length; i++)
            {
                var (id, kind, waves, cost, first, repeat) = expected[i];
                var stage = items[i];
                Assert.AreEqual(id, stage.Id, $"order {i}");
                Assert.AreEqual(kind, stage.Kind, id);
                Assert.AreEqual(cost, stage.StaminaCost, id);
                Assert.AreEqual(waves.Length, stage.Waves.Count, $"{id} waves");
                for (var w = 0; w < waves.Length; w++)
                    CollectionAssert.AreEqual(waves[w], stage.Waves[w].Enemies.Select(e => e.DisplayName).ToArray(), $"{id} wave {w}");
                CollectionAssert.AreEqual(first.Select(a => (a.Type, a.Amount)).ToArray(), stage.FirstClearReward.Select(a => (a.Type, a.Amount)).ToArray(), $"{id} first");
                CollectionAssert.AreEqual(repeat.Select(a => (a.Type, a.Amount)).ToArray(), stage.RepeatReward.Select(a => (a.Type, a.Amount)).ToArray(), $"{id} repeat");
            }
        }

        [Test]
        public void SampleEnemies_MatchSpecTable()
        {
            // (file, name, hp, attack, defense, speed, boss, skill: Target, Power, Cooldown hoặc null)
            var expected = new (string File, string Name, int Hp, int Atk, int Def, int Spd, bool Boss, (SkillTarget Target, float Power, int Cooldown)? Skill)[]
            {
                ("Enemy_Fly", "Ruồi Bàn", 500, 60, 30, 90, false, null),
                ("Enemy_Rat", "Chuột Bếp", 900, 85, 45, 100, false, null),
                ("Enemy_Roach", "Gián Kho", 1300, 110, 60, 85, false, (SkillTarget.SingleEnemy, 1.8f, 3)),
                ("Enemy_RatKing", "Chuột Chúa", 7000, 135, 70, 105, true, (SkillTarget.AllEnemies, 1.0f, 3)),
            };
            var basic = AssetDatabase.LoadAssetAtPath<SkillDefinition>("Assets/_Project/Characters/Data/new/Skills/Skill_BasicStrike.asset");
            foreach (var row in expected)
            {
                var e = SampleEnemy(row.File);
                Assert.IsNotNull(e, row.File);
                Assert.AreEqual(row.Name, e.DisplayName, row.File);
                Assert.AreEqual((row.Hp, row.Atk, row.Def, row.Spd), (e.Stats.HP, e.Stats.Attack, e.Stats.Defense, e.Stats.Speed), row.File);
                Assert.AreEqual(row.Boss, e.IsBoss, row.File);
                Assert.AreSame(basic, e.BasicAttack, row.File);
                if (row.Skill == null)
                {
                    Assert.IsNull(e.Skill, row.File);
                    continue;
                }

                Assert.IsNotNull(e.Skill, row.File);
                Assert.AreEqual(SkillKind.Skill, e.Skill.Kind, row.File);
                Assert.AreEqual(SkillEffect.Damage, e.Skill.Effect, row.File);
                Assert.AreEqual(row.Skill.Value.Target, e.Skill.Target, row.File);
                Assert.AreEqual(row.Skill.Value.Power, e.Skill.Power, 0.0001f, row.File);
                Assert.AreEqual(row.Skill.Value.Cooldown, e.Skill.Cooldown, row.File);
            }
        }

        [Test]
        public void Setup_RerunKeepsEditedCombatValues()
        {
            var original = SampleCombatConfig().MaxRounds;
            SetMaxRounds(SampleCombatConfig(), 61);
            try
            {
                ProjectSetup.Run();
                Assert.AreEqual(61, SampleCombatConfig().MaxRounds);
            }
            finally
            {
                var config = SampleCombatConfig();
                SetMaxRounds(config, original);
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
            }
        }

        private static void SetMaxRounds(CombatConfig config, int value)
        {
            var so = new SerializedObject(config);
            so.FindProperty("_maxRounds").intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Object ReadBootReference(string field)
        {
            var wasOpen = SceneManager.GetSceneByPath(ProjectSetup.BootScenePath).isLoaded;
            var scene = EditorSceneManager.OpenScene(ProjectSetup.BootScenePath, OpenSceneMode.Additive);
            try
            {
                return new SerializedObject(BootstrapIn(scene)).FindProperty(field).objectReferenceValue;
            }
            finally
            {
                if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void PlayerSettings_LandscapeOnly()
        {
            Assert.AreEqual(UIOrientation.AutoRotation, PlayerSettings.defaultInterfaceOrientation);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortrait);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortraitUpsideDown);
            Assert.IsTrue(PlayerSettings.allowedAutorotateToLandscapeLeft);
            Assert.IsTrue(PlayerSettings.allowedAutorotateToLandscapeRight);
            Assert.IsFalse(ProjectSetup.GetUseOsAutorotation(), "xoay theo cảm biến, không theo công tắc Auto-rotate của OS");
        }

        [Test]
        public void PlayerSettings_Identity()
        {
            // Đường dẫn save phụ thuộc hai tên này; đổi sau khi có save thật thì save cũ bị bỏ lại.
            Assert.AreEqual("Sweet-Yuu", PlayerSettings.companyName);
            Assert.AreEqual("BunDauPeo", PlayerSettings.productName);
        }

        // Asset sinh theo luật thể lực cũ (tối đa 60, boss 15) được chuyển, giá trị đã sửa tay thì giữ nguyên.
        [Test]
        public void Run_MigratesOldStaminaRule_KeepsEditedValues()
        {
            // Nạp lại sau mỗi lần Run() (L-002, L-032).
            StageDefinition Boss() => AssetDatabase.LoadAssetAtPath<StageDefinition>("Assets/_Project/Combat/Data/new/Stages/st_1_5.asset");
            // Trả đúng số đang có (người chơi có thể đã chỉnh cân bằng), không phải số mặc định.
            var originalMax = SampleCombatConfig().MaxStamina;
            var originalCost = Boss().StaminaCost;
            try
            {
                SetInt(SampleCombatConfig(), "_maxStamina", 60);
                SetInt(Boss(), "_staminaCost", 15);
                ProjectSetup.Run();
                Assert.AreEqual((100, 10), (SampleCombatConfig().MaxStamina, Boss().StaminaCost), "the old rule's own numbers move to the new rule");

                SetInt(SampleCombatConfig(), "_maxStamina", 80);
                SetInt(Boss(), "_staminaCost", 12);
                ProjectSetup.Run();
                Assert.AreEqual((80, 12), (SampleCombatConfig().MaxStamina, Boss().StaminaCost), "edited values are left alone");
            }
            finally
            {
                SetInt(SampleCombatConfig(), "_maxStamina", originalMax);
                SetInt(Boss(), "_staminaCost", originalCost);
                AssetDatabase.SaveAssets();
            }
        }

        private static void SetInt(Object asset, string field, int value)
        {
            var so = new SerializedObject(asset);
            so.FindProperty(field).intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }
    }
}
