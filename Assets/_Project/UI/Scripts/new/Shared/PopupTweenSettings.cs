using DG.Tweening;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Thông số hiện/ẩn hộp (spec 5.6, user duyệt); chỉnh trong asset Resources/PopupTween. Mức mờ của nền nằm ở màu Image của nền.
    [CreateAssetMenu(menuName = "BunDauPeo/Popup Tween Settings", fileName = "PopupTween")]
    public sealed class PopupTweenSettings : ScriptableObject
    {
        public const string ResourcePath = "new/PopupTween";

        [SerializeField] private float _dimFadeIn = 0.2f;
        [SerializeField] private Ease _dimEase = Ease.Linear;
        [SerializeField] private float _showDuration = 0.25f;
        [SerializeField] private float _showFromScale = 0.85f;
        [SerializeField] private Ease _showEase = Ease.OutBack;
        [SerializeField] private float _hideDuration = 0.15f;
        [SerializeField] private float _hideToScale = 0.9f;
        [SerializeField] private Ease _hideEase = Ease.InQuad;
        [SerializeField] private float _pressScale = 0.95f;
        [SerializeField] private float _pressDuration = 0.08f;

        public float DimFadeIn => _dimFadeIn;
        public Ease DimEase => _dimEase;
        public float ShowDuration => _showDuration;
        public float ShowFromScale => _showFromScale;
        public Ease ShowEase => _showEase;
        public float HideDuration => _hideDuration;
        public float HideToScale => _hideToScale;
        public Ease HideEase => _hideEase;
        public float PressScale => _pressScale;
        public float PressDuration => _pressDuration;

        public static PopupTweenSettings Load()
        {
            var settings = Resources.Load<PopupTweenSettings>(ResourcePath);
            if (settings != null) return settings;
            Debug.LogError($"Missing Resources/{ResourcePath} (PopupTweenSettings); using defaults.");
            return CreateInstance<PopupTweenSettings>();
        }
    }
}
