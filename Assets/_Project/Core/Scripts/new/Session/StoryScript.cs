using System;
using UnityEngine;

namespace BunDauPeo.Core
{
    // Kịch bản visual novel dùng chung (khách quen, màn đánh): danh sách dòng thoại, chữ ở bảng Story, chân dung sửa trong Inspector.
    [CreateAssetMenu(menuName = "BunDauPeo/Story Script")]
    public class StoryScript : ScriptableObject
    {
        [Serializable]
        public class Line
        {
            // Chân dung bên trái hộp thoại; để trống thì dùng chân dung _PH của popup.
            public Sprite Portrait;
        }

        // Tên đoạn (Hồ sơ, màn Cốt truyện, popup mở khoá) và chữ từng dòng nằm ở bảng Story.
        [SerializeField] private Line[] _lines = Array.Empty<Line>();

        public string Title => GameText.Get(GameText.TableStory, $"{name}.title");
        // Chữ của dòng nằm ở bảng Story theo <tên file>.<số dòng>: đổi tên file hay chèn/xoá dòng phải đổi key theo.
        public string Speaker(int index) => GameText.Get(GameText.TableStory, $"{name}.{index}.speaker");
        public string Text(int index) => GameText.Get(GameText.TableStory, $"{name}.{index}.text");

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

        // Xem lại câu trước.
        public void Back() => Index = Math.Max(0, Index - 1);
    }
}
