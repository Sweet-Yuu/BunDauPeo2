using System;
using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Tiếng tạm của trận cờ (spec Trận cờ 6): mỗi chiêu có hình và tiếng, các cue chung có clip trong bảng âm.
    public class ChessAudioTests
    {
        private static ChessSkillDefinition[] Skills() => AssetDatabase.FindAssets("t:ChessSkillDefinition", new[] { "Assets/_Project/Characters/Data/new/ChessSkills" })
            .Select(guid => AssetDatabase.LoadAssetAtPath<ChessSkillDefinition>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();

        [Test]
        public void EverySkill_HasEffectAndSound()
        {
            var skills = Skills();
            Assert.AreEqual(25, skills.Length, "24 chiêu của 6 mèo và Ulti của Tốt phong cấp");
            foreach (var skill in skills)
            {
                Assert.IsNotNull(skill.Effect, $"{skill.name}: thiếu hiệu ứng");
                Assert.IsNotNull(skill.Sound, $"{skill.name}: thiếu tiếng");
                Assert.AreEqual(1, skill.Sound.channels, skill.name);
                Assert.LessOrEqual(skill.Sound.length, 1.0f, $"{skill.name}: tiếng chiêu tối đa 1 giây");
            }

            Assert.AreEqual(skills.Length, skills.Select(s => s.Sound).Distinct().Count(), "mỗi chiêu một tiếng riêng");
        }

        [Test]
        public void Bank_ChessCues_AreLastInEnum_AndHaveClips()
        {
            var bank = AudioBuilder.EnsureBank();
            var cues = Enum.GetValues(typeof(SoundCue)).Cast<SoundCue>().ToArray();
            var chess = cues.Where(c => c.ToString().StartsWith("Chess")).ToArray();
            Assert.AreEqual(8, chess.Length);
            CollectionAssert.AreEqual(chess, cues.Skip(cues.Length - chess.Length), "cue mới chỉ thêm ở cuối enum");
            foreach (var cue in chess)
            {
                var slot = bank.Find(cue);
                Assert.IsNotNull(slot, cue.ToString());
                Assert.IsTrue(slot.Clips.Length > 0 && slot.Clips[0] != null, $"{cue}: thiếu clip");
            }

            Assert.IsTrue(bank.Find(SoundCue.ChessWin).Duck && bank.Find(SoundCue.ChessLose).Duck, "thắng, thua hạ nhạc nền như trận cũ");
        }
    }
}
