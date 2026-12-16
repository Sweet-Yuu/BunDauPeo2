using System.Collections.Generic;
using BunDauPeo.Core;

namespace BunDauPeo.UI
{
    // Tiêu đề hiện gì (spec 5.8); TitleView chỉ đọc kết quả rồi bật/tắt object.
    public static class TitleEntryRule
    {
        // Web không bao giờ có UserPass/Google (D-021), nên đây cũng là "không phải web".
        public static bool HasPhoneMethods(IReadOnlyList<AccountMethod> available)
        {
            if (available == null) return false;
            for (var i = 0; i < available.Count; i++)
                if (available[i] == AccountMethod.UserPass || available[i] == AccountMethod.Google) return true;
            return false;
        }

        public static bool ItchOnly(IReadOnlyList<AccountMethod> available) =>
            available != null && available.Count == 1 && available[0] == AccountMethod.Itch;

        public static bool ShowFirstRunBox(bool hasPhoneMethods, bool hasSave, bool resetPending) =>
            hasPhoneMethods && (!hasSave || resetPending);

        public static bool ShowAccountCorner(bool firstRun, int methodsCount, bool busy) =>
            !firstRun && methodsCount > 0 && !busy;

        public static (bool Link, bool Switch) AccountMenuButtons(bool isLinked) => (!isLinked, true);
    }
}
