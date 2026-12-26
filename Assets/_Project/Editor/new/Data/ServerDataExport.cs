using System.Collections.Generic;
using System.IO;
using System.Text;
using BunDauPeo.Boot;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Gacha;
using BunDauPeo.Items;
using BunDauPeo.Missions;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;

namespace BunDauPeo.EditorTools
{
    // Xuất dữ liệu cân bằng cho server (GameData.json). Test CommittedJson_* so file đã commit với SO thật.
    public static class ServerDataExport
    {
        public const string OutputPath = "ServerModule/BunDauPeoServer/GameData.json";

        public static string FullOutputPath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", OutputPath));

        // Nạp đúng các asset mà ProjectSetup.WireBootScene gán vào GameBootstrap (cùng đường dẫn, không mở scene nên không làm bẩn scene đang mở).
        public static GameData BuildFromProject(out List<string> errors) => BuildFromProject(Load<CafeConfig>(CafeDataSetup.ConfigPath), out errors);

        internal static GameData BuildFromProject(CafeConfig cafe, out List<string> errors)
        {
            var characters = Load<CharacterCatalog>(ProjectSetup.CatalogPath);
            var banners = Load<GachaBannerCatalog>(ProjectSetup.BannerCatalogPath);
            var stars = Load<StarConfig>(ProjectSetup.StarConfigPath);
            var combat = Load<CombatConfig>(ProjectSetup.CombatConfigPath);
            var newGame = Load<NewGameConfig>(ProjectSetup.NewGameConfigPath);
            var missions = Load<MissionCatalog>(ProjectSetup.MissionCatalogPath);
            var items = Load<ItemCatalog>(ProjectSetup.ItemCatalogPath);
            var leveling = Load<LevelConfig>(ProjectSetup.LevelConfigPath);
            var restaurant = Load<RestaurantConfig>(ProjectSetup.RestaurantConfigPath);
            var chess = Load<ChessConfig>(ProjectSetup.ChessConfigPath);
            var features = Load<FeatureUnlockConfig>(ProjectSetup.FeatureConfigPath);
            errors = GameDataBuilder.Validate(characters, banners, stars, combat, newGame, missions, items, leveling, restaurant, HasUiText, chess, cafe, features);
            return GameDataBuilder.Build(characters, banners, stars, combat, newGame, missions, items, leveling, restaurant, chess, cafe, features);
        }

        // Chữ Item nằm ở bảng UI; thiếu dòng hoặc để trống ở vi hay en đều là lỗi (spec Item 5.2).
        public static bool HasUiText(string key)
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection("UI");
            foreach (var code in new[] { "vi", "en" })
            {
                var entry = (collection?.GetTable(code) as UnityEngine.Localization.Tables.StringTable)?.GetEntry(key);
                if (entry == null || string.IsNullOrEmpty(entry.Value)) return false;
            }

            return true;
        }

        [MenuItem("Tools/BunDauPeo/Export Server Data")]
        public static void Export()
        {
            var data = BuildFromProject(out var errors);
            if (errors.Count > 0)
            {
                foreach (var error in errors) Debug.LogError($"ServerDataExport: {error}");
                return;
            }

            // UTF-8 không BOM, không xuống dòng cuối: test so từng ký tự.
            File.WriteAllText(FullOutputPath, GameDataBuilder.ToJson(data), new UTF8Encoding(false));
            Debug.Log($"ServerDataExport: wrote {OutputPath}");
        }

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new FileNotFoundException($"ServerDataExport: missing {typeof(T).Name} at {path}");
            return asset;
        }
    }
}
