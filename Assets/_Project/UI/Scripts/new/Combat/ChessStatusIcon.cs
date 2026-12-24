using System;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Một trạng thái ở ô thông tin: hình, số lượt còn lại ở góc; giữ để xem nghĩa.
    public sealed class ChessStatusIcon : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [SerializeField] private Text _count;
        [SerializeField] private HoldPress _hold;

        private ChessStatus _status;

        public void Init(Action<ChessStatus, RectTransform> held, Action released) =>
            _hold.Init(() => held(_status, (RectTransform)transform), released);

        public void Show(ChessStatus? status)
        {
            gameObject.SetActive(status != null);
            if (status == null) return;
            _status = status.Value;
            _icon.sprite = UiPalette.Current.Chess.Effect((ChessEffectKind)_status.Kind, _status.Value).Icon;
            _count.text = _status.TurnsLeft.ToString();
        }
    }
}
