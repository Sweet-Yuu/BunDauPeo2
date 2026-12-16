using System.Globalization;
using BunDauPeo.Core;

namespace BunDauPeo.UI
{
    // Chữ người chơi thấy, đọc từ String Table "UI" (Localization Tables).
    public static class UiText
    {
        public static string Get(string key) => GameText.Get(GameText.TableUi, key);

        public static string Format(string key, params object[] args) =>
            string.Format(CultureInfo.InvariantCulture, Get(key), args);

        // Vi dùng dấu phẩy thập phân (giữ như trước), En dùng dấu chấm.
        public static string Decimal(double value, string format)
        {
            var text = value.ToString(format, CultureInfo.InvariantCulture);
            return GameLanguage.Current == Language.Vi ? text.Replace('.', ',') : text;
        }
    }
}
