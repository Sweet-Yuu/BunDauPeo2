using UnityEngine;

namespace BunDauPeo.UI
{
    public enum HubNavResult { Changed, ComingSoon, MenuOpened }

    // Ô đang đứng của thanh dưới; thuần C#, không biết panel nào.
    public sealed class HubNavState
    {
        public HubTab Current { get; private set; } = HubTab.Restaurant;
        public bool MenuOpen { get; private set; }
        public HubTab Highlighted => MenuOpen ? HubTab.Menu : Current;

        public HubNavResult Select(HubTab tab)
        {
            switch (tab)
            {
                case HubTab.Menu:
                    MenuOpen = true;
                    return HubNavResult.MenuOpened;
                default:
                    Current = tab;
                    MenuOpen = false;
                    return HubNavResult.Changed;
            }
        }

        public void CloseMenu() => MenuOpen = false;

        // Ô lạ (Menu, ngoài enum) làm ô chờ thì về Restaurant; cờ Menu vẫn giữ.
        public static HubNavState FromPending(HubTab tab, bool menu)
        {
            var valid = tab == HubTab.Restaurant || tab == HubTab.Characters || tab == HubTab.Story || tab == HubTab.Stages || tab == HubTab.Gacha;
            return new HubNavState { Current = valid ? tab : HubTab.Restaurant, MenuOpen = menu };
        }
    }

    public enum StageOpen { None, Info, Formation }

    // Việc mở thêm sau khi nạp lại Lobby từ màn kết quả trận cờ: chi tiết một mèo, hoặc hộp thông tin / đội hình của màn đang chọn
    // (màn lấy từ focusStageId của HubPending). Chỉ có nghĩa với lần nạp kế; HubNav.Awake lấy rồi xoá.
    public static class HubFocus
    {
        private static string _character;
        private static bool _starTab;
        private static StageOpen _stage;

        public static void Character(string id, bool starTab)
        {
            _character = id;
            _starTab = starTab;
        }

        public static void Stage(StageOpen what) => _stage = what;

        public static bool TakeCharacter(out string id, out bool starTab)
        {
            id = _character;
            starTab = _starTab;
            _character = null;
            _starTab = false;
            return id != null;
        }

        public static StageOpen TakeStage()
        {
            var what = _stage;
            _stage = StageOpen.None;
            return what;
        }

        public static void Clear()
        {
            TakeCharacter(out _, out _);
            TakeStage();
        }

        // Tắt domain reload thì static sống qua các lần Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Clear();
    }

    // Ô chờ mở sau khi nạp lại Restaurant (đổi ngôn ngữ, về từ trận). Lấy một lần rồi xoá.
    public static class HubPending
    {
        private static bool _has;
        private static HubTab _tab;
        private static bool _menu;
        private static bool _stageMap;
        private static string _focusStageId;

        // stageMap chỉ có nghĩa khi tab == Stages: mở luôn Bản đồ (về từ trận).
        // focusStageId: Bản đồ mở chapter chứa màn này (về từ trận); null thì chapter mặc định.
        public static void Set(HubTab tab, bool menu, bool stageMap = false, string focusStageId = null)
        {
            _has = true;
            _tab = tab;
            _menu = menu;
            _stageMap = stageMap;
            _focusStageId = focusStageId;
        }

        public static bool TryTake(out HubTab tab, out bool menu, out bool stageMap, out string focusStageId)
        {
            focusStageId = _focusStageId;
            _focusStageId = null;
            tab = _tab;
            menu = _menu;
            stageMap = _stageMap;
            var had = _has;
            _has = false;
            _tab = HubTab.Restaurant;
            _menu = false;
            _stageMap = false;
            return had;
        }

        public static bool TryTake(out HubTab tab, out bool menu, out bool stageMap) => TryTake(out tab, out menu, out stageMap, out _);

        public static bool TryTake(out HubTab tab, out bool menu) => TryTake(out tab, out menu, out _, out _);

        // Tắt domain reload thì static sống qua các lần Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => TryTake(out _, out _, out _, out _);
    }
}
