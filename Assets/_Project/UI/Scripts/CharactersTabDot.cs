using System;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Chấm đỏ ở ô Nhân vật của thanh dưới: bật khi có ít nhất một nhân vật đủ mảnh nâng sao (spec UI đợt 2 Việc 5). Đổi theo Roster.Changed, không poll.
    public class CharactersTabDot : MonoBehaviour
    {
        [SerializeField] private GameObject _dot;

        private Roster _roster;
        private StarService _stars;

        private void OnEnable()
        {
            if (_dot == null)
            {
                Debug.LogError($"{nameof(CharactersTabDot)}: reference is not assigned.", this);
                return;
            }

            try
            {
                _roster = ServiceLocator.Get<Roster>();
                _stars = ServiceLocator.Get<StarService>();
            }
            catch (InvalidOperationException e)
            {
                // Mở không qua Boot: chấm tắt.
                Debug.LogError($"{nameof(CharactersTabDot)}: {e.Message}", this);
                _dot.SetActive(false);
                return;
            }

            _roster.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (_roster != null) _roster.Changed -= Refresh;
            _roster = null;
            _stars = null;
        }

        private void Refresh() => _dot.SetActive(CharacterListRows.AnyCanStarUp(_roster, _stars));
    }
}
