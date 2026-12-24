using System;
using System.Collections.Generic;
using UnityEngine;

namespace BunDauPeo.Core
{
    // Hoạt ảnh là danh sách ảnh khung. Thay hình = kéo ảnh khác vào Frames.
    [CreateAssetMenu(menuName = "BunDauPeo/Core/Frame Clip")]
    public class FrameClip : ScriptableObject
    {
        [SerializeField] private Sprite[] _frames = Array.Empty<Sprite>();
        [SerializeField, Min(0.1f)] private float _framesPerSecond = 8f;
        [SerializeField] private bool _loop;

        public IReadOnlyList<Sprite> Frames => _frames;
        public float FramesPerSecond => _framesPerSecond;
        public bool Loop => _loop;
    }
}
