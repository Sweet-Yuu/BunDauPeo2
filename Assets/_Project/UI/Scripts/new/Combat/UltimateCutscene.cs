using BunDauPeo.Characters;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Gốc của prefab cutscene Ulti. Mỗi mèo một prefab riêng (ô Ultimate Cutscene ở asset nhân vật), không dùng chung ảnh với con khác.
    // Hình vẽ theo mốc thời gian trận đưa vào nên tạm dừng và x2 luôn đúng: ThreeShotCutscene (mẫu ba cảnh) hoặc AnimatorCutscene (tự làm).
    public abstract class UltimateCutscene : MonoBehaviour
    {
        [SerializeField, Min(0.1f), Tooltip("Cutscene dài bao lâu (giây ở x1)")] private float _seconds = 2.4f;
        [SerializeField, Tooltip("Hình mèo, để nhuộm màu khi là quân địch. Để trống nếu không muốn nhuộm")] private Image[] _cats = System.Array.Empty<Image>();
        [SerializeField, Tooltip("Chữ tên mèo; để trống được")] private Text _name;
        [SerializeField, Tooltip("Chữ tên chiêu; để trống được")] private Text _skill;

        public float Seconds => _seconds;

        // Người chơi có bật rung và chớp không: tắt thì cutscene không được chớp trắng.
        protected bool Flash { get; private set; }

        protected Text SkillText => _skill;

        public void Begin(CharacterDefinition character, bool enemy, string skill, bool flash)
        {
            var palette = UiPalette.Current.Chess;
            Flash = flash;
            foreach (var cat in _cats)
                if (cat != null) cat.color = enemy ? palette.EnemyCat : palette.PlayerCat;
            if (_name != null) _name.text = enemy ? UiText.Format("chess.duel_enemy", character.DisplayName) : character.DisplayName;
            if (_skill != null) _skill.text = skill.ToUpperInvariant();
            Draw(0f);
        }

        // time: 0 tới Seconds. Gọi lại với cùng mốc phải ra cùng hình.
        public abstract void Draw(float time);
    }
}
