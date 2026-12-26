using System;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Restaurant
{
    public enum FishingResult { Playing, Caught, Lost }

    // Trò "giữ dây" (spec Quán 3.4, khung D3): giữ tay thì vùng xanh bị kéo lên, thả thì rơi; cá nằm trong vùng thì thanh vàng đầy dần, ra ngoài thì cạn.
    // Thanh dài 1. Tính theo bước cố định nên máy 30 hay 60 khung/giây ra cùng một ván.
    public sealed class FishingGame
    {
        private const float StepSeconds = 1f / 120f;
        // Cá không bơi sát hai đầu thanh, để vùng xanh luôn với tới.
        private const float FishMargin = 0.06f;

        private readonly FishingConfig _config;
        private readonly System.Random _random;
        private readonly float _fishSpeed;
        private float _velocity;
        private float _target;
        private float _pending;

        public FishingGame(FishingConfig config, ItemRarity rarity, System.Random random)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            var speeds = config.FishSpeed;
            _fishSpeed = speeds.Count == 0 ? 0f : speeds[Mathf.Clamp((int)rarity, 0, speeds.Count - 1)];
            ZonePosition = FishPosition = _target = 0.5f;
            Progress = 0.5f;
        }

        // Tâm của vùng xanh và của con cá, 0 là đáy thanh.
        public float ZonePosition { get; private set; }
        public float FishPosition { get; private set; }
        public float Progress { get; private set; }
        public FishingResult Result { get; private set; }

        public void Step(float dt, bool holding)
        {
            _pending += dt;
            // Nửa bước dư: cộng dồn số lẻ không làm hụt một bước.
            while (_pending >= StepSeconds * 0.5f && Result == FishingResult.Playing)
            {
                _pending -= StepSeconds;
                Advance(holding);
            }
        }

        private void Advance(bool holding)
        {
            _velocity += (holding ? _config.Pull : -_config.Gravity) * StepSeconds;
            var half = _config.ZoneSize * 0.5f;
            var zone = ZonePosition + _velocity * StepSeconds;
            ZonePosition = Mathf.Clamp(zone, half, 1f - half);
            // Chạm đầu thanh thì dừng, không dồn tốc độ.
            if (ZonePosition != zone) _velocity = 0f;

            if (FishPosition == _target) _target = Mathf.Lerp(FishMargin, 1f - FishMargin, (float)_random.NextDouble());
            FishPosition = Mathf.MoveTowards(FishPosition, _target, _fishSpeed * StepSeconds);

            var inside = Mathf.Abs(FishPosition - ZonePosition) <= half;
            Progress = Mathf.Clamp01(Progress + (inside ? _config.FillPerSecond : -_config.DrainPerSecond) * StepSeconds);
            if (Progress >= 1f) Result = FishingResult.Caught;
            else if (Progress <= 0f) Result = FishingResult.Lost;
        }
    }
}
