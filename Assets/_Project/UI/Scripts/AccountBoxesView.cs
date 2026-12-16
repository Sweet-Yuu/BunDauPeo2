using System;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Tham chiếu các ô, nút và hộp con của prefab Resources/AccountBoxes (spec 5.5). Luật nằm ở AccountBoxes.
    // Prefab dựng một lần bằng AccountBoxesPrefabBuilder; từ đó chỉnh màu, cỡ, chữ trong Inspector.
    public sealed class AccountBoxesView : MonoBehaviour
    {
        [Serializable]
        public struct LabelKey
        {
            public Text Text;
            public string Key;
        }

        [Serializable]
        public sealed class ItchBox
        {
            public RectTransform Root;
            public Text Title, Body, Note, PrimaryLabel;
            public Button Primary, Cancel;
            // Chỉ hộp dán mã có ô nhập và nút Xác nhận.
            public InputField Input;
            public Button Confirm;
        }

        [SerializeField] private PopupTweenSettings _tween;
        [SerializeField] private CanvasGroup _dim;

        [SerializeField] private RectTransform _choose;
        [SerializeField] private Text _chooseTitle, _chooseNote;
        [SerializeField] private Button _google, _userPass, _chooseCancel;

        [SerializeField] private RectTransform _credential;
        [SerializeField] private Text _credTitle, _credError, _credHint, _credActionLabel;
        [SerializeField] private InputField _user, _pass;
        [SerializeField] private Button _credAction, _credCancel;

        [SerializeField] private RectTransform _confirm;
        [SerializeField] private Button _confirmOk, _confirmCancel;

        [SerializeField] private RectTransform _conflict;
        [SerializeField] private Text _conflictBody;
        [SerializeField] private Button _conflictSwitch, _conflictCancel;

        [SerializeField] private ItchBox _itchShort = new(), _itchPaste = new();

        // Chữ cố định: AccountBoxes gán lại mỗi lần mở để đổi ngôn ngữ không để lại chữ cũ.
        [SerializeField] private LabelKey[] _labels = Array.Empty<LabelKey>();

        public PopupTweenSettings Tween => _tween;
        public CanvasGroup Dim => _dim;
        public RectTransform Choose => _choose;
        public Text ChooseTitle => _chooseTitle;
        public Text ChooseNote => _chooseNote;
        public Button Google => _google;
        public Button UserPass => _userPass;
        public Button ChooseCancel => _chooseCancel;
        public RectTransform Credential => _credential;
        public Text CredTitle => _credTitle;
        public Text CredError => _credError;
        public Text CredHint => _credHint;
        public Text CredActionLabel => _credActionLabel;
        public InputField User => _user;
        public InputField Pass => _pass;
        public Button CredAction => _credAction;
        public Button CredCancel => _credCancel;
        public RectTransform Confirm => _confirm;
        public Button ConfirmOk => _confirmOk;
        public Button ConfirmCancel => _confirmCancel;
        public RectTransform Conflict => _conflict;
        public Text ConflictBody => _conflictBody;
        public Button ConflictSwitch => _conflictSwitch;
        public Button ConflictCancel => _conflictCancel;
        public ItchBox ItchShort => _itchShort;
        public ItchBox ItchPaste => _itchPaste;
        public LabelKey[] Labels => _labels;
    }
}
