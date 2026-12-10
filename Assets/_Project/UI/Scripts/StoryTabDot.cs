using System;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Chấm đỏ ở ô Cốt truyện của thanh dưới: bật khi còn đoạn cốt truyện đã mở mà chưa xem (spec redesign 8.1). Đổi theo AffinityService.Changed.
    public class StoryTabDot : MonoBehaviour
    {
        [SerializeField] private GameObject _dot;

        private AffinityService _affinity;

        private void OnEnable()
        {
            if (_dot == null)
            {
                Debug.LogError($"{nameof(StoryTabDot)}: reference is not assigned.", this);
                return;
            }
            try
            {
                _affinity = ServiceLocator.Get<RestaurantService>().Affinity;
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"{nameof(StoryTabDot)}: {e.Message}", this);
                _dot.SetActive(false);
                return;
            }
            if (_affinity == null)
            {
                _dot.SetActive(false);
                return;
            }
            _affinity.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (_affinity != null) _affinity.Changed -= Refresh;
            _affinity = null;
        }

        private void Refresh() => _dot.SetActive(_affinity.UnseenTotal() > 0);
    }
}
