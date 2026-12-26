using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Mọi con mèo trong quán: khách, thu ngân, mèo khách quen; và đồ che chúng thì mờ đi (CoverFade). Hình lấy từ kho có sẵn trong scene.
    public class CafeCrowd : MonoBehaviour
    {
        // Đồ cố định có thể che mèo. Owner: xem CoverFade.Add.
        [Serializable]
        public struct Cover
        {
            public SpriteRenderer Renderer;
            public int Owner;
        }

        // Mặt ghế cao bấy nhiêu đơn vị thế giới.
        private const float SeatLift = 0.2f;
        // Khung H: mèo khách đứng giữa quán; con sau đứng cách ra bên trái.
        private static readonly Vector2Int GuestCell = new(12, 8);
        private const int GuestStep = 3;

        [SerializeField] private CustomerView[] _customers;
        [SerializeField] private CustomerView _cashier;
        // Cùng thứ tự CafeConfig.Guests.
        [SerializeField] private CustomerView[] _guests;
        [SerializeField] private Sprite[] _cats;
        [SerializeField] private Cover[] _fixed;

        private CafeConfig _config;
        private CoverFade _fade;

        public void Prepare(CafeConfig config)
        {
            _config = config;
            _fade = new CoverFade(config.FadeAlpha);
        }

        public void Clear()
        {
            foreach (var customer in _customers) customer.Release();
            foreach (var guest in _guests) guest.gameObject.SetActive(false);
            _cashier.Stand(CafeLayout.FloorToWorld(CafeLayout.CashierCell));
        }

        // Đồ trong quán vừa đổi: tính lại món nào có thể che, và chỗ đứng của mèo khách.
        public void Arrange(HomeState home, FurnitureCatalog catalog, DecorLayer decor)
        {
            _fade.Clear();
            foreach (var cover in _fixed) _fade.Add(cover.Renderer, cover.Owner);
            for (var i = 0; i < decor.Count; i++) _fade.Add(decor.Piece(i));
            for (var i = 0; i < _guests.Length; i++)
                _guests[i].Stand(CafeLayout.FloorToWorld(CafeLayout.Nearest(home, CafeArea.Floor1, Vector2Int.one, GuestCell - new Vector2Int(i * GuestStep, 0), catalog)));
        }

        public void ShowGuest(int index, bool here, bool mark, bool hidden)
        {
            var guest = _guests[index];
            if (guest.gameObject.activeSelf != here) guest.gameObject.SetActive(here);
            if (here) guest.Mark(mark, hidden);
        }

        // Mèo khách dưới điểm chạm, -1 khi không có.
        public int GuestAt(Vector2 world)
        {
            for (var i = 0; i < _guests.Length; i++)
                if (_guests[i].gameObject.activeInHierarchy && _guests[i].Hit(world)) return i;
            return -1;
        }

        public void Draw(IReadOnlyList<CafeCustomer> customers, float dt, float time)
        {
            for (var i = 0; i < _customers.Length; i++)
                if (_customers[i].CustomerId != 0 && Find(customers, _customers[i].CustomerId) == null) _customers[i].Release();

            for (var i = 0; i < customers.Count; i++)
            {
                var customer = customers[i];
                var view = ViewOf(customer.Id);
                if (view == null) continue;
                view.Stand(CafeLayout.FloorToWorld(customer.Cell));
                view.Face(customer.Facing);
                view.Pose(customer.State == CafeCustomerState.Sitting ? SeatLift : 0f, customer.Walking, time + customer.Id * 0.37f);
                view.Say(customer, _config);
            }

            _cashier.Pose(0f, false, time);
            for (var i = 0; i < _guests.Length; i++)
                if (_guests[i].gameObject.activeSelf) _guests[i].Pose(0f, false, time + i + 0.5f);
            Fade(customers, dt);
        }

        private void Fade(IReadOnlyList<CafeCustomer> customers, float dt)
        {
            if (_fade.Due(dt))
            {
                for (var i = 0; i < customers.Count; i++)
                {
                    var view = ViewOf(customers[i].Id);
                    // Ngồi thì không tính bộ bàn của chính mình.
                    if (view != null) _fade.Cat(view.Bounds, view.Order, customers[i].State == CafeCustomerState.Sitting ? customers[i].Table : CoverFade.NoOwner);
                }

                _fade.Cat(_cashier.Bounds, _cashier.Order, CoverFade.CounterOwner);
                for (var i = 0; i < _guests.Length; i++)
                    if (_guests[i].gameObject.activeSelf) _fade.Cat(_guests[i].Bounds, _guests[i].Order);
            }

            _fade.Animate(dt);
        }

        private static CafeCustomer Find(IReadOnlyList<CafeCustomer> customers, int id)
        {
            for (var i = 0; i < customers.Count; i++)
                if (customers[i].Id == id) return customers[i];
            return null;
        }

        // Hình đang giữ khách này, hoặc hình trống đầu tiên.
        private CustomerView ViewOf(int id)
        {
            CustomerView free = null;
            foreach (var view in _customers)
            {
                if (view.CustomerId == id) return view;
                if (free == null && view.CustomerId == 0) free = view;
            }

            if (free != null) free.Take(id, _cats[id % _cats.Length]);
            return free;
        }
    }
}
