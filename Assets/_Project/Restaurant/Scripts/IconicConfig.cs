using System;
using System.Collections.Generic;
using UnityEngine;

namespace BunDauPeo.Restaurant
{
    public enum EventKind { Debt = 0, Complaint = 1, Impostor = 2 }

    // Paid: tốn Coin theo phút thu nhập. Free: miễn phí, mở khi mục chất lượng đủ ngưỡng. Ignore: mặc kệ, là lựa chọn khi hết giờ.
    public enum EventChoiceKind { Paid = 0, Free = 1, Ignore = 2 }

    // PatienceSlow: kiên nhẫn khách thường nhân PatienceFactor. ArrivalSlow: khách đến thưa hơn (khoảng cách nhân ArrivalFactor).
    public enum EventEffect { None = 0, PatienceSlow = 1, ArrivalSlow = 2 }

    [Serializable]
    public class EventChoice
    {
        public EventChoiceKind Kind;
        // Phút thu nhập lý thuyết phải trả / được thưởng.
        public float CostMinutes;
        public float RewardMinutes;
        // Độ bẩn cộng (+) hoặc trừ (−) ngay.
        public float DirtDelta;
        // Hiệu ứng tạm sau khi chọn (EventEffectSeconds).
        public EventEffect Effect;
    }

    [Serializable]
    public class EventDefinition
    {
        public EventKind Kind;
        // Mục chất lượng mở lựa chọn miễn phí.
        public QualityCategory Category;
        // Lựa chọn cuối là mặc định khi hết giờ (Ignore).
        public EventChoice[] Choices;
    }

    // Số cân bằng của khách iconic, thân thiết, sự kiện và Lật hình (spec redesign 6, 9). TẤT CẢ là số đề xuất, CHỜ USER DUYỆT (Q-F, Q-G).
    [CreateAssetMenu(menuName = "BunDauPeo/Restaurant/Iconic Config")]
    public class IconicConfig : ScriptableObject
    {
        [SerializeField] private IconicCustomerDefinition[] _customers = Array.Empty<IconicCustomerDefinition>();

        [Header("Thân thiết (spec 6.3)")]
        // Điểm tối thiểu và hệ số thưởng của mức 0..4 (Lạ, Quen, Thân, Thân thiết, Tri kỷ).
        [SerializeField] private int[] _affinityThresholds = { 0, 30, 80, 160, 280 };
        [SerializeField] private float[] _affinityMultipliers = { 1f, 1.2f, 1.5f, 2f, 2.5f };
        [SerializeField] private int _winPoints = 10;
        [SerializeField] private int _losePoints = 8;

        [Header("Khách iconic (spec 6.2)")]
        // Xác suất mỗi lần kiểm (≈ mỗi khách đến) và khoảng kiểm.
        [SerializeField] private float _spawnChance = 0.08f;
        [SerializeField] private float _spawnCheckSeconds = 15f;
        // Tối thiểu mỗi ngần này giây ở quán có một iconic nếu chưa có ai ngồi.
        [SerializeField] private float _minSpawnSeconds = 300f;
        // Hạn bắt đầu ván: giờ thật, chỉ chạy khi ở màn quán.
        [SerializeField] private float _waitSeconds = 300f;
        [SerializeField] private float _eatSeconds = 8f;

        [Header("Khách sự kiện (spec 6.4)")]
        [SerializeField] private float _eventMinSeconds = 240f;
        [SerializeField] private float _eventMaxSeconds = 480f;
        [SerializeField] private float _eventGapAfterIconicSeconds = 60f;
        [SerializeField] private float _eventChoiceSeconds = 90f;
        [SerializeField] private float _eventEffectSeconds = 180f;
        [SerializeField] private float _freeChoiceThreshold = 50f;
        [SerializeField] private float _patienceFactor = 0.8f;
        [SerializeField] private float _arrivalFactor = 1.25f;
        [SerializeField] private EventDefinition[] _events =
        {
            new()
            {
                Kind = EventKind.Debt, Category = QualityCategory.Safety, Choices = new[]
                {
                    new EventChoice { Kind = EventChoiceKind.Paid, CostMinutes = 3f },
                    new EventChoice { Kind = EventChoiceKind.Free },
                    new EventChoice { Kind = EventChoiceKind.Ignore, DirtDelta = 10f, Effect = EventEffect.PatienceSlow },
                },
            },
            new()
            {
                Kind = EventKind.Complaint, Category = QualityCategory.Hygiene, Choices = new[]
                {
                    new EventChoice { Kind = EventChoiceKind.Paid, CostMinutes = 1f },
                    new EventChoice { Kind = EventChoiceKind.Free, DirtDelta = -20f },
                    new EventChoice { Kind = EventChoiceKind.Ignore, Effect = EventEffect.ArrivalSlow },
                },
            },
            new()
            {
                Kind = EventKind.Impostor, Category = QualityCategory.FastService, Choices = new[]
                {
                    new EventChoice { Kind = EventChoiceKind.Paid, CostMinutes = 2f },
                    new EventChoice { Kind = EventChoiceKind.Free, RewardMinutes = 1f },
                    new EventChoice { Kind = EventChoiceKind.Ignore, Effect = EventEffect.PatienceSlow },
                },
            },
        };

        [Header("Lật hình (spec 9)")]
        [SerializeField] private int _memoryPairs = 6;
        [SerializeField] private int _memoryBaseTurns = 14;
        [SerializeField] private int _memoryTurnsPerLevel = 2;
        [SerializeField] private float _memoryTimeSeconds = 40f;
        [SerializeField] private float _memoryFlipBackSeconds = 0.7f;

        [Header("Nối cặp (spec 9)")]
        [SerializeField] private int _connectKinds = 6;
        [SerializeField] private float _connectTimeSeconds = 60f;
        [SerializeField] private float _connectTimePerLevel = 6f;
        [SerializeField] private int _connectShuffles = 2;

        [Header("Wordle (spec 9)")]
        [SerializeField] private int _wordleGuesses = 6;
        [SerializeField] private float _wordleTimeSeconds = 90f;
        [SerializeField] private float _wordleTimePerLevel = 10f;
        // Mỗi dòng một từ 5 chữ: đáp án (30 từ chủ đề quán, user duyệt) và từ hợp lệ khi đoán.
        [SerializeField] private TextAsset _wordleAnswers;
        [SerializeField] private TextAsset _wordleValid;

        public IReadOnlyList<IconicCustomerDefinition> Customers => _customers;
        public IReadOnlyList<int> AffinityThresholds => _affinityThresholds;
        public IReadOnlyList<float> AffinityMultipliers => _affinityMultipliers;
        public int WinPoints => _winPoints;
        public int LosePoints => _losePoints;
        public float SpawnChance => _spawnChance;
        public float SpawnCheckSeconds => _spawnCheckSeconds;
        public float MinSpawnSeconds => _minSpawnSeconds;
        public float WaitSeconds => _waitSeconds;
        public float EatSeconds => _eatSeconds;
        public float EventMinSeconds => _eventMinSeconds;
        public float EventMaxSeconds => _eventMaxSeconds;
        public float EventGapAfterIconicSeconds => _eventGapAfterIconicSeconds;
        public float EventChoiceSeconds => _eventChoiceSeconds;
        public float EventEffectSeconds => _eventEffectSeconds;
        public float FreeChoiceThreshold => _freeChoiceThreshold;
        public float PatienceFactor => _patienceFactor;
        public float ArrivalFactor => _arrivalFactor;
        public IReadOnlyList<EventDefinition> Events => _events;
        public int MemoryPairs => _memoryPairs;
        public int MemoryBaseTurns => _memoryBaseTurns;
        public int MemoryTurnsPerLevel => _memoryTurnsPerLevel;
        public float MemoryTimeSeconds => _memoryTimeSeconds;
        public float MemoryFlipBackSeconds => _memoryFlipBackSeconds;
        public int ConnectKinds => _connectKinds;
        public float ConnectTimeSeconds => _connectTimeSeconds;
        public float ConnectTimePerLevel => _connectTimePerLevel;
        public int ConnectShuffles => _connectShuffles;
        public int WordleGuesses => _wordleGuesses;
        public float WordleTimeSeconds => _wordleTimeSeconds;
        public float WordleTimePerLevel => _wordleTimePerLevel;
        public TextAsset WordleAnswers => _wordleAnswers;
        public TextAsset WordleValid => _wordleValid;
        public int MaxLevel => _affinityThresholds.Length - 1;

        public IconicCustomerDefinition Find(string id)
        {
            foreach (var customer in _customers)
                if (customer != null && customer.Id == id) return customer;
            return null;
        }

        // Mỗi lỗi bắt đầu bằng tên field, như RestaurantConfig.Validate.
        public List<string> Validate()
        {
            var errors = new List<string>();
            if (_affinityThresholds == null || _affinityThresholds.Length < 2 || _affinityThresholds[0] != 0)
                errors.Add("AffinityThresholds: needs >= 2 levels starting at 0");
            else
                for (var i = 1; i < _affinityThresholds.Length; i++)
                    if (_affinityThresholds[i] <= _affinityThresholds[i - 1]) errors.Add($"AffinityThresholds[{i}]: must be greater than the previous level");
            if (_affinityMultipliers == null || _affinityThresholds == null || _affinityMultipliers.Length != _affinityThresholds.Length)
                errors.Add("AffinityMultipliers: must match AffinityThresholds in length");
            else
                for (var i = 0; i < _affinityMultipliers.Length; i++)
                    if (!(_affinityMultipliers[i] > 0f)) errors.Add($"AffinityMultipliers[{i}]: must be > 0");
            if (_winPoints < 1) errors.Add("WinPoints: must be >= 1");
            if (_losePoints < 0) errors.Add("LosePoints: must be >= 0");
            if (!(_spawnChance >= 0f && _spawnChance <= 1f)) errors.Add("SpawnChance: must be in [0, 1]");
            Positive(errors, "SpawnCheckSeconds", _spawnCheckSeconds);
            Positive(errors, "MinSpawnSeconds", _minSpawnSeconds);
            Positive(errors, "WaitSeconds", _waitSeconds);
            Positive(errors, "EatSeconds", _eatSeconds);
            Positive(errors, "EventMinSeconds", _eventMinSeconds);
            if (!(_eventMaxSeconds >= _eventMinSeconds)) errors.Add("EventMaxSeconds: must be >= EventMinSeconds");
            if (_eventGapAfterIconicSeconds < 0f) errors.Add("EventGapAfterIconicSeconds: must be >= 0");
            Positive(errors, "EventChoiceSeconds", _eventChoiceSeconds);
            Positive(errors, "EventEffectSeconds", _eventEffectSeconds);
            if (!(_freeChoiceThreshold >= 0f && _freeChoiceThreshold <= 100f)) errors.Add("FreeChoiceThreshold: must be in [0, 100]");
            if (!(_patienceFactor > 0f && _patienceFactor <= 1f)) errors.Add("PatienceFactor: must be in (0, 1]");
            if (!(_arrivalFactor >= 1f)) errors.Add("ArrivalFactor: must be >= 1");
            if (_events == null || _events.Length == 0) errors.Add("Events: must not be empty");
            else
                for (var i = 0; i < _events.Length; i++)
                    if (_events[i] == null || _events[i].Choices == null || _events[i].Choices.Length < 2 || _events[i].Choices.Length > 3
                        || _events[i].Choices[_events[i].Choices.Length - 1].Kind != EventChoiceKind.Ignore)
                        errors.Add($"Events[{i}]: needs 2-3 choices and the last must be Ignore");
            if (_memoryPairs < 1 || _memoryPairs > 6) errors.Add("MemoryPairs: must be in [1, 6]");
            if (_memoryBaseTurns < 1) errors.Add("MemoryBaseTurns: must be >= 1");
            if (_memoryTurnsPerLevel < 0) errors.Add("MemoryTurnsPerLevel: must be >= 0");
            Positive(errors, "MemoryTimeSeconds", _memoryTimeSeconds);
            if (_memoryFlipBackSeconds < 0f) errors.Add("MemoryFlipBackSeconds: must be >= 0");
            if (_connectKinds < 1 || _connectKinds > 12) errors.Add("ConnectKinds: must be in [1, 12]");
            Positive(errors, "ConnectTimeSeconds", _connectTimeSeconds);
            if (_connectTimePerLevel < 0f) errors.Add("ConnectTimePerLevel: must be >= 0");
            if (_connectShuffles < 0) errors.Add("ConnectShuffles: must be >= 0");
            if (_wordleGuesses < 1) errors.Add("WordleGuesses: must be >= 1");
            Positive(errors, "WordleTimeSeconds", _wordleTimeSeconds);
            if (_wordleTimePerLevel < 0f) errors.Add("WordleTimePerLevel: must be >= 0");
            var seen = new HashSet<string>();
            for (var i = 0; i < _customers.Length; i++)
            {
                if (_customers[i] == null) errors.Add($"Customers[{i}]: missing reference");
                else if (string.IsNullOrEmpty(_customers[i].Id) || !seen.Add(_customers[i].Id)) errors.Add($"Customers[{i}].Id: must be unique and not empty");
            }
            return errors;
        }

        private static void Positive(List<string> errors, string field, float value)
        {
            if (!(value > 0f)) errors.Add($"{field}: must be > 0");
        }
    }
}
