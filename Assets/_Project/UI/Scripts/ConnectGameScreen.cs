using System;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Màn Nối cặp (spec redesign 9, mockup 5): lưới 8×6 ô hình món (Image, không chữ). Chọn hai ô cùng hình nối được thì cùng biến mất.
    // View chỉ vẽ ConnectGame; khung chung (thanh trên, thoát, kết quả) là MiniGameFrame. Hình món lấy từ _tiles, thay được qua Inspector.
    public class ConnectGameScreen : MiniGameScreen
    {
        [SerializeField] private MiniGameFrame _frame;
        // 48 ô theo thứ tự hàng; mỗi ô là Button trên Image nền, con "Face" là hình món.
        [SerializeField] private Button[] _cells;
        [SerializeField] private Image[] _faces;
        // Mẫu hình món (Dish_*_PH_96x96): id n lấy sprite và màu của mẫu n.
        [SerializeField] private Image[] _tiles;

        private static Color IdleColor => UiPalette.Current.MiniGames.ConnectIdle;
        private static Color SelectedColor => UiPalette.Current.MiniGames.ConnectSelected;

        private ConnectGame _game;
        private bool _subscribed;

        public override bool IsOpen => _frame != null && _frame.IsOpen;

        private void OnEnable()
        {
            if (_frame == null || _cells == null || _faces == null || _tiles == null || _cells.Length != _faces.Length
                || Array.Exists(_cells, c => c == null) || Array.Exists(_faces, f => f == null) || Array.Exists(_tiles, t => t == null))
            {
                Debug.LogError($"{nameof(ConnectGameScreen)}: a serialized reference is not assigned.", this);
                return;
            }
            for (var i = 0; i < _cells.Length; i++)
            {
                var index = i;
                _cells[i].onClick.AddListener(() => OnCell(index));
            }
            _frame.Refresh += Redraw;
            _subscribed = true;
        }

        private void OnDisable()
        {
            if (!_subscribed) return;
            _frame.Refresh -= Redraw;
            foreach (var cell in _cells) cell.onClick.RemoveAllListeners();
            _subscribed = false;
        }

        public override void Open(IconicGuest guest)
        {
            var service = _frame != null ? _frame.Service : null;
            if (service == null || guest == null) return;
            _game = ConnectGame.ForLevel(service.Config.Iconic, service.Affinity.Level(guest.Definition.Id), Environment.TickCount);
            if (_game.CellCount != _cells.Length)
            {
                Debug.LogError($"{nameof(ConnectGameScreen)}: {_cells.Length} cell slots for {_game.CellCount} cells.", this);
                service.Iconic.CancelGame(guest);
                return;
            }
            _frame.Begin(guest, _game);
            _frame.CheckResult();
            Redraw();
        }

        private void OnCell(int index)
        {
            if (_game == null || _frame.InputBlocked) return;
            var pairs = _game.PairsLeft;
            var shuffles = _game.ShufflesLeft;
            _game.Tap(index);
            var cue = MiniGameCues.Connect(pairs, _game.PairsLeft, shuffles, _game.ShufflesLeft, _game.IsSelected(index));
            if (cue.HasValue) AudioPlayer.Sound.Play(cue.Value);
            Redraw();
            _frame.CheckResult();
        }

        private void Redraw()
        {
            if (_game == null) return;
            _frame.InfoText.text = UiText.Format("iconic.shuffles", _game.ShufflesLeft);
            for (var i = 0; i < _cells.Length; i++)
            {
                var id = _game.CellId(i);
                var present = id >= 0;
                if (_cells[i].gameObject.activeSelf != present) _cells[i].gameObject.SetActive(present);
                if (!present) continue;
                var tile = _tiles[id % _tiles.Length];
                _faces[i].sprite = tile.sprite;
                _faces[i].color = tile.color;
                ((Image)_cells[i].targetGraphic).color = _game.IsSelected(i) ? SelectedColor : IdleColor;
            }
        }
    }
}
