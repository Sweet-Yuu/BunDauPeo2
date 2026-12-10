using BunDauPeo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Hộp "Lọc / Sắp xếp" của màn Nhân vật (ảnh C): tab 1 sắp xếp + lọc, tab 2 chọn thông tin hiện trên icon.
    // Mỗi lần bấm ghi ngay vào CharacterListSettings (lưu + vẽ lại danh sách phía dưới); Xong hoặc chạm nền chỉ đóng hộp.
    public class CharacterListFilterPopup : MonoBehaviour
    {
        private static readonly Color Active = new(0.30f, 0.50f, 0.90f);
        private static readonly Color Idle = new(0.30f, 0.34f, 0.46f);

        [SerializeField] private GameObject _root;
        // Nền mờ: không phải Button để bố cục không tính nó là nút phủ thanh dưới.
        [SerializeField] private Image _backdrop;
        [SerializeField] private Button _doneButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button _resetButton;
        [SerializeField] private Button _tabSortButton;
        [SerializeField] private Button _tabIconButton;
        [SerializeField] private GameObject _sortGroup;
        [SerializeField] private GameObject _iconGroup;
        // Thứ tự theo CharacterSortKey.
        [SerializeField] private Button[] _sortKeyButtons;
        [SerializeField] private Button _descButton;
        [SerializeField] private Button _ascButton;
        // Thứ tự R, SR, SSR.
        [SerializeField] private Button[] _rarityButtons;
        [SerializeField] private Button _upgradableButton;
        // Thứ tự theo CharacterIconInfo.
        [SerializeField] private Button[] _iconButtons;

        private CharacterListSettings _settings;
        private bool _iconTab;
        private bool _wired;

        public bool IsOpen => _root != null && _root.activeSelf;

        public void Open(CharacterListSettings settings)
        {
            Wire();
            _settings = settings;
            _iconTab = false;
            _root.SetActive(true);
            Refresh();
        }

        public void Close() => _root.SetActive(false);

        private void Wire()
        {
            if (_wired) return;
            _wired = true;
            var tap = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerClick };
            tap.callback.AddListener(_ => Close());
            _backdrop.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>().triggers.Add(tap);
            _doneButton.onClick.AddListener(Close);
            _closeButton.onClick.AddListener(Close);
            _resetButton.onClick.AddListener(() => Edit(p => { p.SortKey = CharacterSortKey.Acquired; p.Descending = false; p.RarityMask = CharacterListPrefs.AllRarities; p.UpgradableOnly = false; p.IconInfo = CharacterIconInfo.Name; }));
            _tabSortButton.onClick.AddListener(() => { _iconTab = false; Refresh(); });
            _tabIconButton.onClick.AddListener(() => { _iconTab = true; Refresh(); });
            for (var i = 0; i < _sortKeyButtons.Length; i++)
            {
                var key = (CharacterSortKey)i;
                _sortKeyButtons[i].onClick.AddListener(() => Edit(p => p.SortKey = key));
            }

            _descButton.onClick.AddListener(() => Edit(p => p.Descending = true));
            _ascButton.onClick.AddListener(() => Edit(p => p.Descending = false));
            for (var i = 0; i < _rarityButtons.Length; i++)
            {
                var bit = 1 << i;
                _rarityButtons[i].onClick.AddListener(() => Edit(p => p.RarityMask ^= bit));
            }

            _upgradableButton.onClick.AddListener(() => Edit(p => p.UpgradableOnly = !p.UpgradableOnly));
            for (var i = 0; i < _iconButtons.Length; i++)
            {
                var info = (CharacterIconInfo)i;
                _iconButtons[i].onClick.AddListener(() => Edit(p => p.IconInfo = info));
            }
        }

        private void Edit(System.Action<CharacterListPrefs> change)
        {
            var prefs = _settings.Prefs;
            change(prefs);
            _settings.Set(prefs);
            Refresh();
        }

        private void Refresh()
        {
            var prefs = _settings.Prefs;
            _sortGroup.SetActive(!_iconTab);
            _iconGroup.SetActive(_iconTab);
            Paint(_tabSortButton, !_iconTab);
            Paint(_tabIconButton, _iconTab);
            for (var i = 0; i < _sortKeyButtons.Length; i++) Paint(_sortKeyButtons[i], (int)prefs.SortKey == i);
            Paint(_descButton, prefs.Descending);
            Paint(_ascButton, !prefs.Descending);
            for (var i = 0; i < _rarityButtons.Length; i++) Paint(_rarityButtons[i], (prefs.RarityMask >> i & 1) != 0);
            Paint(_upgradableButton, prefs.UpgradableOnly);
            for (var i = 0; i < _iconButtons.Length; i++) Paint(_iconButtons[i], (int)prefs.IconInfo == i);
        }

        private static void Paint(Button button, bool on) => button.targetGraphic.color = on ? Active : Idle;
    }
}
