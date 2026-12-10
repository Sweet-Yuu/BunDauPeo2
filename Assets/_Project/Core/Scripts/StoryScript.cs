using System;
using UnityEngine;

namespace BunDauPeo.Core
{
    // Kịch bản visual novel dùng chung (khách quen Phiên 5b; stage Story của Combat nối sau): danh sách dòng thoại vi/en, sửa trong Inspector.
    [CreateAssetMenu(menuName = "BunDauPeo/Story Script")]
    public class StoryScript : ScriptableObject
    {
        [Serializable]
        public class Line
        {
            public string SpeakerVi;
            public string SpeakerEn;
            [TextArea] public string TextVi;
            [TextArea] public string TextEn;
            // Chân dung bên trái hộp thoại; để trống thì dùng chân dung _PH của popup.
            public Sprite Portrait;

            public string Speaker => GameLanguage.Pick(SpeakerVi, SpeakerEn);
            public string Text => GameLanguage.Pick(TextVi, TextEn);
        }

        // Tên đoạn hiện ở danh sách (Hồ sơ, màn Cốt truyện, popup mở khoá).
        [SerializeField] private string _titleVi;
        [SerializeField] private string _titleEn;
        [SerializeField] private Line[] _lines = Array.Empty<Line>();

        public string Title => GameLanguage.Pick(_titleVi, _titleEn);

        public int Count => _lines?.Length ?? 0;
        public Line this[int index] => _lines[index];
    }

    // Trạng thái phát: dòng hiện tại, chạm để sang dòng kế, bỏ qua. Không phụ thuộc UI nên test được.
    public sealed class StoryPlayback
    {
        private readonly StoryScript _script;

        public StoryPlayback(StoryScript script) => _script = script ?? throw new ArgumentNullException(nameof(script));

        public int Index { get; private set; }
        public bool Finished => Index >= _script.Count;
        public StoryScript.Line Current => Finished ? null : _script[Index];

        // Sang dòng kế; true khi vừa hết kịch bản.
        public bool Advance()
        {
            if (!Finished) Index++;
            return Finished;
        }

        public void Skip() => Index = _script.Count;
    }
}
