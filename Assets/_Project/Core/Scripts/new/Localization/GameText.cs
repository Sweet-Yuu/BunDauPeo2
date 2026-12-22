using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace BunDauPeo.Core
{
    // Đọc chữ từ String Table của Unity Localization theo GameLanguage (spec localization 6.3). Boot nạp sẵn, sau đó mọi lần đọc đồng bộ.
    public static class GameText
    {
        public const string TableUi = "UI";
        public const string TableNames = "Names";
        public const string TableStory = "Story";

        private static readonly Dictionary<(string Table, Language Language), StringTable> Tables = new();
        private static readonly HashSet<string> Reported = new();
        // Test đặt chữ cho SO dựng bằng CreateInstance (không có dòng trong bảng). Bản chơi luôn rỗng.
        internal static readonly Dictionary<(UnityEngine.Object Asset, string Field), string> Stubs = new();

        // Số lần đọc phải tự nạp đồng bộ (WebGL không làm được): tới Tiêu đề mà khác 0 là Boot nạp sai thứ tự.
        internal static int SyncLoads;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetCache()
        {
            Tables.Clear();
            Reported.Clear();
            Stubs.Clear();
            SyncLoads = 0;
            // Thoát Play lúc đang nạp thì `finally` của InitializeAsync không chạy: gỡ khi thoát để selector không nằm lại trong asset.
            Application.quitting -= RemoveStartupLocales;
            Application.quitting += RemoveStartupLocales;
        }

        // Nạp cả hai ngôn ngữ ngay từ đầu nên đổi ngôn ngữ không phải chờ, kể cả trên WebGL.
        public static async Task InitializeAsync()
        {
            var selector = AddStartupLocale();
            try
            {
                await Done(LocalizationSettings.InitializationOperation);
            }
            finally
            {
                LocalizationSettings.StartupLocaleSelectors.Remove(selector);
            }

            foreach (var table in new[] { TableUi, TableNames, TableStory })
            foreach (var language in new[] { Language.Vi, Language.En })
                Tables[(table, language)] = await Done(LocalizationSettings.StringDatabase.GetTableAsync(table, LocaleOf(language)));
        }

        public static string Get(string table, string key)
        {
            if (!string.IsNullOrEmpty(key))
            {
                var vi = Find(table, Language.Vi, key);
                var text = Pick(vi, GameLanguage.Current == Language.En ? Find(table, Language.En, key) : null);
                if (text != null) return text;
            }

            // Lỗi chữ không đáng làm chết màn, nhưng phải thấy ngay trên màn và trong log.
            if (Reported.Add($"{table}/{key}")) Debug.LogError($"[GameText] missing {table}/{key}");
            return "#" + key;
        }

        public static string Name(UnityEngine.Object asset, string field = "name") =>
            asset == null ? "" : Stubs.TryGetValue((asset, field), out var stub) ? stub : Get(TableNames, $"{asset.name}.{field}");

        // Bản tiếng Anh rỗng thì lùi về tiếng Việt để màn không trống chữ.
        internal static string Pick(string vi, string en) =>
            GameLanguage.Current == Language.En && !string.IsNullOrEmpty(en) ? en : vi;

        // null = không có dòng; dòng để trống (lời dẫn không người nói) trả "".
        private static string Find(string table, Language language, string key)
        {
            var entry = Table(table, language)?.GetEntry(key);
            return entry == null ? null : entry.Value ?? "";
        }

        internal static StringTable Table(string name, Language language)
        {
            if (Tables.TryGetValue((name, language), out var table) && table != null) return table;
#if !UNITY_WEBGL || UNITY_EDITOR
            // Chỉ Editor (test, builder) và Android: WebGL không chờ đồng bộ được, ở đó Boot phải nạp trước.
            SyncLoads++;
            var selector = AddStartupLocale();
            try
            {
                LocalizationSettings.InitializationOperation.WaitForCompletion();
            }
            finally
            {
                LocalizationSettings.StartupLocaleSelectors.Remove(selector);
            }

            table = LocalizationSettings.StringDatabase.GetTableAsync(name, LocaleOf(language)).WaitForCompletion();
            Tables[(name, language)] = table;
            return table;
#else
            return null;
#endif
        }

        private static Locale LocaleOf(Language language) =>
            LocalizationSettings.AvailableLocales.GetLocale(GameLanguage.Code(language));

        // Lúc khởi tạo package bắt buộc chọn được một locale, không thì LogError. Selector chỉ gắn tạm rồi gỡ:
        // asset cài đặt không lưu gì, GameLanguage vẫn là nguồn duy nhất của ngôn ngữ.
        internal static IStartupLocaleSelector AddStartupLocale()
        {
            var selector = new CurrentLanguageSelector();
            LocalizationSettings.StartupLocaleSelectors.Add(selector);
            return selector;
        }

        internal static void RemoveStartupLocales()
        {
            if (LocalizationSettings.HasSettings) LocalizationSettings.StartupLocaleSelectors.RemoveAll(s => s is CurrentLanguageSelector);
        }

        private sealed class CurrentLanguageSelector : IStartupLocaleSelector
        {
            public Locale GetStartupLocale(ILocalesProvider locales) => locales.GetLocale(GameLanguage.Code(GameLanguage.Current));
        }

        // AsyncOperationHandle.Task không dùng được trên WebGL.
        private static Task<T> Done<T>(AsyncOperationHandle<T> handle)
        {
            var done = new TaskCompletionSource<T>();
            handle.Completed += h =>
            {
                if (h.Status == AsyncOperationStatus.Succeeded) done.SetResult(h.Result);
                else done.SetException(h.OperationException ?? new InvalidOperationException(h.DebugName));
            };
            return done.Task;
        }
    }
}
