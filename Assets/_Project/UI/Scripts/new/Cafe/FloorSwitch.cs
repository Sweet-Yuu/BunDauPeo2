using System;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Nút 2F, 1F và (chỉ trong chế độ Xây) Sân; tầng 2 chưa mua thì hỏi mở bằng Coin (khung J). Khoá theo cấp do GateButton trên nút 2F lo.
    public class FloorSwitch : MonoBehaviour
    {
        [SerializeField] private Button _secondFloor;
        [SerializeField] private Button _firstFloor;
        [SerializeField] private Button _yard;
        [SerializeField] private GameObject _unlockRoot;
        [SerializeField] private Button[] _closeButtons;
        [SerializeField] private Button _unlockButton;
        [SerializeField] private Text _unlockLabel;
        [SerializeField] private Text _message;
        [SerializeField] private HubNav _hub;

        private CafeService _cafe;
        private bool _sending;
        private bool _building;

        // Người chơi chọn khu; CafeView đổi cảnh.
        public event Action<CafeArea> Picked;

        private void OnEnable()
        {
            if (!ServiceLocator.TryGet(out _cafe)) return;
            _secondFloor.onClick.AddListener(PickSecond);
            _firstFloor.onClick.AddListener(PickFirst);
            _yard.onClick.AddListener(PickYard);
            _unlockButton.onClick.AddListener(Unlock);
            foreach (var button in _closeButtons) button.onClick.AddListener(Close);
        }

        private void OnDisable()
        {
            if (_cafe == null) return;
            _secondFloor.onClick.RemoveListener(PickSecond);
            _firstFloor.onClick.RemoveListener(PickFirst);
            _yard.onClick.RemoveListener(PickYard);
            _unlockButton.onClick.RemoveListener(Unlock);
            foreach (var button in _closeButtons) button.onClick.RemoveListener(Close);
            _unlockRoot.SetActive(false);
            _cafe = null;
        }

        public void Show(CafeArea area, bool building)
        {
            Tint(_secondFloor, area == CafeArea.Floor2);
            Tint(_firstFloor, area == CafeArea.Floor1);
            Tint(_yard, area == CafeArea.Yard);
            _yard.gameObject.SetActive(building);
            _building = building;
        }

        private static void Tint(Button button, bool selected)
        {
            var palette = UiPalette.Current.Cafe;
            button.targetGraphic.color = selected ? palette.Selected : palette.Unselected;
        }

        private void PickSecond() => Pick(CafeArea.Floor2);
        private void PickFirst() => Pick(CafeArea.Floor1);
        private void PickYard() => Pick(CafeArea.Yard);

        // Cũng dùng khi bấm cầu thang, nơi không có GateButton.
        public void Pick(CafeArea area)
        {
            var locked = area == CafeArea.Floor2 ? FeatureGate.LockedHint(FeatureRules.Floor2) : "";
            // Trong chế độ Xây, vào một tầng là để đặt nội thất.
            if (locked == "" && _building && area != CafeArea.Yard) locked = FeatureGate.LockedHint(FeatureRules.Decor);
            if (locked != "") _hub.ShowHint(locked);
            else Pick(area, _cafe.State, _cafe.Data);
        }

        // Tầng 2 chưa mua thì hỏi; còn lại đổi khu ngay.
        public void Pick(CafeArea area, CafeState state, CafeData data)
        {
            if (area != CafeArea.Floor2 || state.UnlockedFloors > 0)
            {
                Picked.SafeInvoke(area);
                return;
            }

            _message.text = "";
            _unlockLabel.text = UiText.Format("cafe.coin", CafeViewText.Number(data.FloorCoinCosts[0]));
            PopupMotion.Open(_unlockRoot);
        }

        private void Close() => PopupMotion.Close(_unlockRoot);

        private async void Unlock()
        {
            if (_sending) return;
            _sending = true;
            try
            {
                var code = await _cafe.UnlockFloor(2);
                if (this == null || _cafe == null) return;
                if (_cafe.State.UnlockedFloors > 0)
                {
                    Close();
                    Picked.SafeInvoke(CafeArea.Floor2);
                }
                else if (code is { } refused) _message.text = CafeViewText.ErrorLine(refused);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            finally
            {
                _sending = false;
            }
        }
    }
}
