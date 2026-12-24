using BunDauPeo.Core;
using UnityEngine;

namespace BunDauPeo.Characters
{
    // Bộ hoạt ảnh của một nhân vật trong trận cờ. Hình vẽ quay mặt sang phải; quay trái thì màn hình tự lật.
    [CreateAssetMenu(menuName = "BunDauPeo/Characters/Animation Set")]
    public class CharacterAnimationSet : ScriptableObject
    {
        [SerializeField] private FrameClip _idle;
        [SerializeField] private FrameClip _walk;
        [SerializeField] private FrameClip _attack;
        [SerializeField] private FrameClip _hurt;
        [SerializeField] private FrameClip _cast;
        [SerializeField] private FrameClip _down;
        [SerializeField] private FrameClip _promote;

        public FrameClip Idle => _idle;
        public FrameClip Walk => _walk;
        public FrameClip Attack => _attack;
        public FrameClip Hurt => _hurt;
        public FrameClip Cast => _cast;
        public FrameClip Down => _down;
        public FrameClip Promote => _promote;
    }
}
