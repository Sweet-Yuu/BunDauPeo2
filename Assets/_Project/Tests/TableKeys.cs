using System.Collections.Generic;
using System.Linq;
using UnityEditor.Localization;

namespace BunDauPeo.Tests
{
    // Key đang có trong String Table, cho các test kiểm "key này có trong bảng".
    internal static class TableKeys
    {
        internal static HashSet<string> Ui => Of("UI");

        internal static HashSet<string> Of(string table) =>
            LocalizationEditorSettings.GetStringTableCollection(table).SharedData.Entries.Select(e => e.Key).ToHashSet();
    }
}
