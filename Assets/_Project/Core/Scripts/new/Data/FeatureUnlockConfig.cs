using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Core
{
    [Serializable]
    public struct FeatureUnlock
    {
        [Tooltip("Id ở FeatureRules, không đổi sau khi phát hành.")]
        public string Id;
        [Tooltip("0 = không đòi cấp.")]
        public int PlayerLevel;
        // Kiểu cha vì Core không thấy StageDefinition; GameDataBuilder.Validate kiểm đây đúng là một màn.
        [Tooltip("Phải thắng màn này; trống = không đòi màn.")]
        public GameDefinition Stage;
    }

    // Tính năng nào mở lúc nào (spec hành trình 3.1). Tính năng không có dòng ở đây thì luôn mở.
    [CreateAssetMenu(menuName = "BunDauPeo/Core/Feature Unlock Config")]
    public class FeatureUnlockConfig : ScriptableObject
    {
        [SerializeField] private FeatureUnlock[] _features = Array.Empty<FeatureUnlock>();

        public IReadOnlyList<FeatureUnlock> Features => _features;

        public List<FeatureUnlockData> ToData() => _features
            .Select(f => new FeatureUnlockData { Id = f.Id ?? "", PlayerLevel = f.PlayerLevel, StageId = f.Stage != null ? f.Stage.Id : "" }).ToList();
    }
}
