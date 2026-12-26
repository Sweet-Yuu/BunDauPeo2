using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Boot;
using BunDauPeo.EditorTools;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using DG.Tweening;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BunDauPeo.Tests
{
    // Số chỉnh, nhịp riêng và chuyển động của Trận cờ (spec 2026-12-25 game feel).
    public class ChessFeelTests
    {
        private static T Data<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>($"Assets/_Project/Characters/Data/new/{path}.asset");

        [Test]
        public void ChessFeel_Defaults_MatchSpec()
        {
            var feel = new ChessFeelTuning();
            var styles = new[] { feel.Normal, feel.Crit, feel.Kill, feel.King };
            var spec = new[]
            {
                new[] { 0.07f, 5f, 0.15f, 44f, 1.5f, 76f },
                new[] { 0.11f, 14f, 0.22f, 78f, 1.83f, 100f },
                new[] { 0.14f, 20f, 0.28f, 170f, 2.16f, 100f },
                new[] { 0.20f, 28f, 0.40f, 150f, 2.49f, 104f },
            };
            for (var i = 0; i < 4; i++)
                CollectionAssert.AreEqual(spec[i],
                    new[] { styles[i].Stop, styles[i].ShakePx, styles[i].ShakeSeconds, styles[i].KnockPx, styles[i].FxScale, styles[i].NumberSize }, $"bậc {i}");
            Assert.AreEqual(1f, feel.Pace);
        }

        [Test]
        public void Characters_AttackPace_MatchSpec()
        {
            foreach (var (id, windUp, lunge) in new[]
                     {
                         ("char_cha_com", 0.12f, 0.05f), ("char_nem_chua", 0.16f, 0.06f), ("char_bun_la", 0.20f, 0.07f),
                         ("char_dau_phu", 0.22f, 0.08f), ("char_mam_tom", 0.26f, 0.09f), ("char_long_doi", 0.28f, 0.10f),
                     })
            {
                var pace = Data<CharacterDefinition>("Characters/" + id).AttackPace;
                Assert.AreEqual((windUp, lunge), (pace.WindUp, pace.Lunge), id);
            }
        }

        [Test]
        public void Skills_Cast_MatchSpec()
        {
            var spec = new[]
            {
                ("step_back", 0.20f), ("double_dash", 0.20f), ("diagonal_glide", 0.20f), ("straight_glide", 0.20f),
                ("knight_dash", 0.20f), ("side_step", 0.20f), ("jab", 0.25f), ("pierce", 0.30f), ("stomp", 0.30f),
                ("ram", 0.40f), ("stalk", 0.30f), ("guard", 0.30f), ("momentum", 0.35f), ("shelter", 0.40f),
                ("rally", 0.45f), ("mend", 0.45f), ("fortress", 0.50f), ("curse", 0.50f),
                ("final_pounce", 0.25f), ("never_give_up", 0.45f), ("command", 0.45f), ("blade_storm", 0.50f),
                ("sweep", 0.60f), ("crowned_wrath", 0.60f), ("smite", 0.70f),
            };
            Assert.AreEqual(25, spec.Length);
            foreach (var (id, cast) in spec)
            {
                var skill = Data<ChessSkillDefinition>("ChessSkills/ChessSkill_" + id);
                Assert.AreEqual(cast, skill.CastSeconds, id);
            }
        }

        [Test]
        public void Pace_NotInGameData()
        {
            var json = GameDataBuilder.ToJson(ServerDataExport.BuildFromProject(out _)).ToLowerInvariant();
            foreach (var word in new[] { "windup", "lunge", "cast", "strip" }) StringAssert.DoesNotContain(word, json);
        }

        [Test]
        public void UiTween_Value_ZeroSeconds_PosesEnd()
        {
            var target = new GameObject("t", typeof(RectTransform));
            try
            {
                var k = -1f;
                Assert.IsNull(UiTween.Value(target.transform, 0f, Ease.Linear, x => k = x, true));
                Assert.AreEqual(1f, k);
                UiTween.Value(target.transform, 1f, Ease.Linear, x => k = x, true);
                Assert.AreEqual(0f, k, "đặt tư thế đầu ngay");
                DOTween.ManualUpdate(0.5f, 0.5f);
                Assert.AreEqual(0.5f, k, 0.001f);
            }
            finally
            {
                target.transform.DOKill();
                Object.DestroyImmediate(target);
            }
        }

        private static void WithPlayer(Action<FramePlayer, Image, FrameClip> test)
        {
            var player = new GameObject("p", typeof(Image)).AddComponent<FramePlayer>();
            var clip = Data<CharacterDefinition>("Characters/char_bun_la").Animations.Idle;
            var so = new SerializedObject(player);
            so.FindProperty("_image").objectReferenceValue = player.GetComponent<Image>();
            so.ApplyModifiedPropertiesWithoutUndo();
            try
            {
                test(player, player.GetComponent<Image>(), clip);
            }
            finally
            {
                FramePlayer.Paused = false;
                Object.DestroyImmediate(player.gameObject);
            }
        }

        [Test]
        public void FramePlayer_Paused_KeepsFrame() => WithPlayer((player, image, clip) =>
        {
            player.Play(clip, 1f);
            var time = typeof(FramePlayer).GetField("_time", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            FramePlayer.Paused = true;
            player.Tick(1f / clip.FramesPerSecond);
            Assert.AreEqual(0f, time.GetValue(player));
            Assert.AreEqual(clip.Frames[0], image.sprite);
            FramePlayer.Paused = false;
            player.Tick(1f / clip.FramesPerSecond);
            Assert.AreEqual(clip.Frames[1], image.sprite);
        });

        [Test]
        public void FramePlayer_StartAt_OffsetsFrame() => WithPlayer((player, image, clip) =>
        {
            player.Play(clip, 1f, null, 1.5f / clip.FramesPerSecond);
            Assert.AreEqual(clip.Frames[1], image.sprite);
        });

        // ---- Bàn cờ, chiêu, Ulti: trận thật, sự kiện tự dựng, thời gian đưa vào bằng tay ----

        private sealed class Rig
        {
            public ChessBattleView View;
            public ChessEventPlayer Player;
            public bool Shake = true;
            public bool Cutscene = true;

            public List<ChessPiece> Side(ChessSide side) => View.Battle.State.Pieces.Where(p => p.Side == (int)side).ToList();
            public ChessPiece Queen => Side(ChessSide.Player).Find(p => p.Class == (int)ChessClass.Queen);
            public ChessPieceView Piece(ChessPiece p) => View.Board.Piece(p.Id);
            public RectTransform Picture(ChessPiece p) => Piece(p).GetComponentsInChildren<Image>(true).Single(i => i.name == "CatPicture_PH_130x114").rectTransform;
            public GameObject Find(string name) => View.transform.root.GetComponentsInChildren<Transform>(true).Single(t => t.name == name).gameObject;
            public bool BoardMoved => Vector2.Distance(((RectTransform)View.Board.transform).anchoredPosition, new Vector2(510f, -130f)) > 0.001f;

            public ChessEvent Use(ChessPiece by, int skill, int to) => new() { Kind = (int)ChessEventKind.SkillUsed, PieceId = by.Id, Skill = skill, From = by.Cell, To = to };
            public ChessEvent Hit(ChessPiece by, ChessPiece to, int value, int skill, bool crit = false) =>
                new() { Kind = (int)ChessEventKind.Struck, PieceId = by.Id, OtherId = to.Id, From = by.Cell, To = to.Cell, Value = value, Skill = skill, Crit = crit };
            public ChessEvent Heal(ChessPiece by, ChessPiece to, int value, int skill) =>
                new() { Kind = (int)ChessEventKind.Healed, PieceId = to.Id, OtherId = by.Id, From = by.Cell, To = to.Cell, Value = value, Skill = skill };
            public ChessEvent Died(ChessPiece p) => new() { Kind = (int)ChessEventKind.Died, PieceId = p.Id };
            public ChessEvent Moved(ChessPiece p, int from, int to) => new() { Kind = (int)ChessEventKind.Moved, PieceId = p.Id, From = from, To = to };

            public void Play(params ChessEvent[] events)
            {
                Player.Play(events, View.Battle.State, _ => { }, () => { });
                Player.Tick(0f, 1f);
            }

            // Như ChessBattleView.Step, từng khung 0,01 giây.
            public void Run(float seconds)
            {
                for (var i = 0; i < Mathf.RoundToInt(seconds / 0.01f); i++)
                {
                    DOTween.ManualUpdate(0.01f, 0.01f);
                    Player.Tick(0.01f, 1f);
                }
            }

            public float RunToEnd()
            {
                var seconds = 0f;
                for (; Player.Playing && seconds < 20f; seconds += 0.01f) Run(0.01f);
                return seconds;
            }

            public void AssertUndistorted(ChessPiece p)
            {
                var rect = Picture(p);
                Assert.AreEqual(Vector2.zero, rect.anchoredPosition);
                Assert.AreEqual((1f, 1f), (Mathf.Abs(rect.localScale.x), rect.localScale.y));
            }

            public void AssertClean()
            {
                foreach (var name in new[] { "BoardTint_PH_900x900", "HitFlash_PH_1920x1080", "UltiRoot", "TotalText_PH_400x80", "SkillName_PH_300x56" })
                    Assert.IsFalse(Find(name).activeSelf, name);
            }
        }

        private static void WithRig(Action<Rig> test) => ChessBattleTests.WithScene(view =>
        {
            DOTween.KillAll();
            view.Begin(ChessBattleUiTests.RealBattle());
            var rig = new Rig { View = view, Player = view.transform.root.GetComponentInChildren<ChessEventPlayer>(true) };
            rig.Player.Init(_ => rig.Cutscene, () => rig.Shake);
            rig.Run(0.5f);
            test(rig);
        });

        [Test]
        public void Move_HopsAndLands_BackToRest() => WithRig(rig =>
        {
            var (a, b) = (rig.Side(ChessSide.Player)[0], rig.Side(ChessSide.Player)[1]);
            var chess = UiTuning.Current.Chess;
            int to = ChessBoard.Cell(2, 2), next = ChessBoard.Cell(3, 2);
            rig.Play(rig.Moved(a, a.Cell, to), rig.Moved(b, b.Cell, next));
            rig.Run(chess.MoveSeconds / 2f);
            Assert.AreEqual(26f, rig.Picture(a).anchoredPosition.y, 0.5f);
            Assert.AreNotEqual(next, rig.Piece(b).Cell);
            rig.Run(chess.MoveSeconds / 2f + 0.01f);
            Assert.AreEqual(next, rig.Piece(b).Cell, "nhịp sau không chờ phần nhún");
            Assert.AreEqual(rig.View.Board.Position(to), rig.Piece(a).Rect.anchoredPosition);
            Assert.Less(rig.Picture(a).localScale.y, 0.95f, "đang bẹp vì vừa đáp");
            rig.Run(UiTuning.Current.ChessFeel.LandSeconds + 0.02f);
            rig.AssertUndistorted(a);
        });

        // Review Focus 3.
        [Test]
        public void Move_TwiceQuickly_And_SelectSpam_EndsUndistorted() => WithRig(rig =>
        {
            var p = rig.Queen;
            int left = ChessBoard.Cell(1, 2), right = ChessBoard.Cell(4, 2);
            rig.Play(rig.Moved(p, right, left), rig.Moved(p, left, right));
            for (var i = 0; i < 12; i++)
            {
                rig.Run(0.05f);
                rig.Piece(p).Select();
            }

            rig.Run(1f);
            rig.AssertUndistorted(p);
            Assert.IsTrue(rig.Piece(p).FacingRight);
            Assert.AreEqual(rig.View.Board.Position(right), rig.Piece(p).Rect.anchoredPosition);
            Assert.AreEqual(Vector3.one, rig.Piece(p).GetComponentsInChildren<Image>(true).Single(i => i.name == "PieceBase_PH_138x36").rectTransform.localScale);
        });

        [Test]
        public void Idle_PiecesOutOfPhase() => WithRig(rig =>
        {
            T Field<T>(ChessPiece p, string name) => (T)typeof(FramePlayer).GetField(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .GetValue(rig.Piece(p).GetComponentInChildren<FramePlayer>(true));
            var pieces = rig.View.Battle.State.Pieces;
            Assert.AreEqual(pieces.Count, pieces.Select(p => Mathf.RoundToInt(Field<float>(p, "_time") * 1000f)).Distinct().Count(), "mỗi quân một nhịp");
            var clip = rig.Piece(pieces[0]).Character.Animations.Idle;
            Assert.AreEqual(2.5f, Field<float>(pieces[0], "_speed") * clip.FramesPerSecond, 0.001f);
        });

        [Test]
        public void Skill_HitLandsAtCastSeconds_NameShown() => WithRig(rig =>
        {
            var (by, to) = (rig.Queen, rig.Side(ChessSide.Enemy)[0]);
            var skill = rig.Piece(by).SkillAt(0);
            var hp = rig.Piece(to).Hp;
            rig.Play(rig.Use(by, 0, to.Cell), rig.Hit(by, to, 3, 0));
            var bubble = rig.Find("SkillName_PH_300x56");
            Assert.IsTrue(bubble.activeSelf);
            Assert.AreEqual(skill.DisplayName, bubble.GetComponentInChildren<Text>().text);
            rig.Run(skill.CastSeconds - 0.01f);
            Assert.AreEqual(hp, rig.Piece(to).Hp);
            Assert.AreEqual(Vector2.zero, rig.Picture(to).anchoredPosition);
            rig.Run(0.02f);
            Assert.AreEqual(hp - 3, rig.Piece(to).Hp);
            Assert.AreNotEqual(Vector2.zero, rig.Picture(to).anchoredPosition, "bật lùi cùng lúc trừ máu");
            rig.RunToEnd();
            rig.Run(0.5f);
            rig.AssertClean();
            rig.AssertUndistorted(by);
            rig.AssertUndistorted(to);
        });

        [Test]
        public void Ultimate_ThreeTargets_QuickHitsThenTotal() => WithRig(rig =>
        {
            var by = rig.Queen;
            var foes = rig.Side(ChessSide.Enemy);
            var skill = rig.Piece(by).SkillAt(ChessRules.UltimateIndex);
            const int U = ChessRules.UltimateIndex;
            rig.Play(rig.Use(by, U, foes[0].Cell), rig.Hit(by, foes[0], 2, U), rig.Hit(by, foes[1], 3, U, crit: true), rig.Hit(by, foes[2], 1, U));
            rig.Run(rig.Piece(by).Cutscene.Seconds - 0.05f);
            Assert.Greater(rig.Find("BoardTint_PH_900x900").GetComponent<Image>().color.a, 0.7f, "bàn tối trước khi dải tan");
            rig.Run(0.06f);
            Assert.IsTrue(rig.Find("HitFlash_PH_1920x1080").activeSelf);
            rig.Run(skill.CastSeconds + 0.2f);
            var total = rig.Find("TotalText_PH_400x80");
            Assert.AreEqual((true, "Tổng 6"), (total.activeSelf, total.GetComponent<Text>().text));
            var rest = rig.RunToEnd();
            // Màn "Càn quét" của spec: cutscene 2,4 + 0,60 + 0,10 + 0,10 + 0,45 = 3,65.
            var spent = rig.Piece(by).Cutscene.Seconds + 0.01f + skill.CastSeconds + 0.2f + rest;
            Assert.AreEqual(rig.Piece(by).Cutscene.Seconds + skill.CastSeconds + 0.65f, spent, 0.021f);
            rig.Run(1f);
            rig.AssertClean();
            Assert.IsFalse(rig.BoardMoved);

            rig.Play(rig.Use(by, U, foes[0].Cell), rig.Hit(by, foes[0], 1, U));
            rig.Run(rig.Piece(by).Cutscene.Seconds + skill.CastSeconds + 0.1f);
            Assert.IsFalse(total.activeSelf, "trúng một quân thì không có Tổng");
        });

        // Ba cảnh theo video tham khảo: lấy đà, cận mặt, tung chiêu; tên chiêu chỉ hiện ở cảnh cuối.
        [Test]
        public void Ultimate_Cutscene_ThreeShots() => WithRig(rig =>
        {
            var by = rig.Queen;
            const int U = ChessRules.UltimateIndex;
            var scene = (ThreeShotCutscene)rig.Piece(by).Cutscene;
            var seconds = scene.Seconds;
            rig.Play(rig.Use(by, U, rig.Side(ChessSide.Enemy)[0].Cell));
            var cat = rig.Find("UltiPortrait_PH_512x512").transform;
            var band = rig.Find("UltiNameBand_PH_1120x250").GetComponent<CanvasGroup>();
            var lines = rig.Find("UltiLines");
            var flash = rig.Find("UltiFlash_PH_1920x1080").GetComponent<Image>();
            rig.Run(seconds * 0.2f);
            Assert.AreEqual((0f, false, false), (band.alpha, lines.activeSelf, flash.enabled), "lấy đà");
            Assert.Less(cat.localScale.x, 2f);
            rig.Run(seconds * (scene.FaceAt - 0.2f) + 0.02f);
            Assert.IsTrue(flash.enabled, "chớp lúc cắt cảnh");
            rig.Run(seconds * 0.15f);
            Assert.AreEqual((0f, true, false), (band.alpha, lines.activeSelf, flash.enabled), "cận mặt");
            Assert.Greater(cat.localScale.x, 4f);
            rig.Run(seconds * 0.3f);
            Assert.AreEqual((1f, true), (band.alpha, lines.activeSelf), "tung chiêu");
            Assert.Less(cat.localScale.x, 2.2f);
            Assert.AreEqual(rig.Piece(by).SkillAt(U).DisplayName.ToUpperInvariant(), rig.Find("UltiSkill").GetComponent<Text>().text);
            rig.RunToEnd();
            Assert.IsFalse(rig.Find("UltiRoot").activeSelf);
        });

        // User 2026-12-25: mỗi con một chất riêng, thay hình của con này không được đụng con khác.
        [Test]
        public void Cutscenes_OnePerCat_ShareNoPicture()
        {
            var owners = new Dictionary<string, string>();
            var count = 0;
            foreach (var path in AssetDatabase.FindAssets("t:CharacterDefinition").Select(AssetDatabase.GUIDToAssetPath))
            {
                var character = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(path);
                foreach (var (skill, prefab) in new[] { (character.ChessUltimate, character.UltimateCutscene), (character.ChessPromotion.Ultimate, character.ChessPromotion.Cutscene) })
                {
                    if (skill == null) continue;
                    Assert.IsNotNull(prefab, $"{character.name} thiếu cutscene cho {skill.name}");
                    Assert.IsNotNull(prefab.GetComponent<UltimateCutscene>(), prefab.name);
                    foreach (var text in prefab.GetComponentsInChildren<Text>(true)) Assert.IsNotNull(text.font, $"{prefab.name}/{text.name} thiếu font");
                    // Hai mèo truyện mượn hình tạm của mèo cũ tới khi user có tranh (kế hoạch hành trình, Task 4).
                    if (character.StoryOnly) continue;
                    count++;
                    var prefabPath = AssetDatabase.GetAssetPath(prefab);
                    foreach (var file in AssetDatabase.GetDependencies(prefabPath).Where(f => f == prefabPath || f.EndsWith(".png")))
                    {
                        Assert.IsFalse(owners.TryGetValue(file, out var other), $"{file} dùng chung giữa {other} và {prefab.name}");
                        owners[file] = prefab.name;
                    }
                }
            }

            Assert.AreEqual(7, count);
        }

        // Cutscene tự làm bằng Animator: kéo clip theo giờ trận, không tự chạy.
        [Test]
        public void AnimatorCutscene_FollowsBattleTime()
        {
            var go = new GameObject("Custom", typeof(RectTransform), typeof(Animator));
            var clip = new AnimationClip();
            try
            {
                clip.SetCurve("", typeof(Transform), "localPosition.x", AnimationCurve.Linear(0f, 0f, 1f, 100f));
                var controller = new UnityEditor.Animations.AnimatorController();
                controller.AddLayer("Base");
                controller.AddMotion(clip);
                var animator = go.GetComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                var scene = go.AddComponent<AnimatorCutscene>();
                TestData.SetRef(scene, "_animator", animator);
                foreach (var part in new[] { 0.5f, 0.25f, 0.5f })
                {
                    scene.Draw(scene.Seconds * part);
                    Assert.AreEqual(100f * part, go.transform.localPosition.x, 1f);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void Ultimate_KillsInMiddle_DoesNotWaitDeath() => WithRig(rig =>
        {
            var by = rig.Queen;
            var foes = rig.Side(ChessSide.Enemy);
            const int U = ChessRules.UltimateIndex;
            rig.Cutscene = false;
            var hp = rig.Piece(foes[1]).Hp;
            rig.Play(rig.Use(by, U, foes[0].Cell), rig.Hit(by, foes[0], 999, U), rig.Died(foes[0]), rig.Hit(by, foes[1], 2, U));
            rig.Run(rig.Piece(by).SkillAt(U).CastSeconds + 0.09f);
            Assert.AreEqual((0, hp), (rig.Piece(foes[0]).Hp, rig.Piece(foes[1]).Hp));
            rig.Run(0.02f);
            Assert.AreEqual(hp - 2, rig.Piece(foes[1]).Hp);
        });

        // Review Focus 1.
        [Test]
        public void Ultimate_KingDies_BoardClean() => WithRig(rig =>
        {
            var by = rig.Queen;
            var foes = rig.Side(ChessSide.Enemy);
            var king = foes.Find(p => p.Class == (int)ChessClass.King);
            var other = foes.Find(p => p.Class != (int)ChessClass.King);
            const int U = ChessRules.UltimateIndex;
            rig.Play(rig.Use(by, U, king.Cell), rig.Hit(by, other, 1, U), rig.Hit(by, king, 999, U, crit: true), rig.Died(king), new ChessEvent { Kind = (int)ChessEventKind.Finished });
            rig.RunToEnd();
            Assert.IsFalse(rig.Player.Playing);
            rig.AssertClean();
            Assert.IsFalse(rig.BoardMoved);
        });

        [Test]
        public void Ultimate_CutsceneOff_NoStripNoFlash_StillDims() => WithRig(rig =>
        {
            var (by, foe) = (rig.Queen, rig.Side(ChessSide.Enemy)[0]);
            rig.Cutscene = false;
            rig.Play(rig.Use(by, ChessRules.UltimateIndex, foe.Cell), rig.Hit(by, foe, 1, ChessRules.UltimateIndex));
            for (var i = 0; i < 25; i++)
            {
                rig.Run(0.01f);
                Assert.IsFalse(rig.Find("UltiRoot").activeSelf || rig.Find("HitFlash_PH_1920x1080").activeSelf);
            }

            Assert.Greater(rig.Find("BoardTint_PH_900x900").GetComponent<Image>().color.a, 0.7f);
        });

        [Test]
        public void Ultimate_ShakeOff_BoardNeverMoves()
        {
            foreach (var shake in new[] { true, false })
                WithRig(rig =>
                {
                    var (by, foe) = (rig.Queen, rig.Side(ChessSide.Enemy)[0]);
                    rig.Shake = shake;
                    rig.Play(rig.Use(by, ChessRules.UltimateIndex, foe.Cell), rig.Hit(by, foe, 1, ChessRules.UltimateIndex));
                    bool moved = false, flashed = false;
                    while (rig.Player.Playing)
                    {
                        rig.Run(0.01f);
                        moved |= rig.BoardMoved;
                        flashed |= rig.Find("HitFlash_PH_1920x1080").activeSelf;
                    }

                    Assert.AreEqual((shake, shake), (moved, flashed));
                });
        }

        [Test]
        public void HealMany_StaggeredNoTotal() => WithRig(rig =>
        {
            var by = rig.Queen;
            var team = rig.Side(ChessSide.Player);
            rig.Cutscene = false;
            foreach (var p in team) rig.Piece(p).SetHp(1, 100);
            const int U = ChessRules.UltimateIndex;
            rig.Play(rig.Use(by, U, by.Cell), rig.Heal(by, team[0], 5, U), rig.Heal(by, team[1], 5, U));
            rig.Run(rig.Piece(by).SkillAt(U).CastSeconds + 0.05f);
            Assert.AreEqual((6, 1), (rig.Piece(team[0]).Hp, rig.Piece(team[1]).Hp));
            rig.Run(0.06f);
            Assert.AreEqual(6, rig.Piece(team[1]).Hp);
            Assert.IsFalse(rig.Find("TotalText_PH_400x80").activeSelf);
            Assert.IsFalse(rig.BoardMoved, "hồi máu không rung");
        });

        // ---- Hộp tạm dừng ----

        private static Button ButtonIn(ChessBattleView view, string name) => view.transform.root.GetComponentsInChildren<Button>(true).Single(b => b.name == name);

        [Test]
        public void PauseBox_ShakeButton_TogglesAndSaves()
        {
            var save = new PlayerSave();
            var saved = 0;
            ServiceLocator.Register(new BattleSettings(save, () => ++saved > 0, () => DateTime.UtcNow));
            try
            {
                ChessBattleTests.WithScene(view =>
                {
                    view.Begin(ChessBattleUiTests.RealBattle());
                    ButtonIn(view, "PauseButton_PH_104x72").onClick.Invoke();
                    var button = ButtonIn(view, "ShakeButton_PH_740x90");
                    var label = button.GetComponentInChildren<Text>(true);
                    Assert.AreEqual((true, "Rung và chớp: Bật"), (button.gameObject.activeSelf, label.text));
                    button.onClick.Invoke();
                    Assert.AreEqual(("Rung và chớp: Tắt", false, 1), (label.text, save.BattleShake, saved));
                    button.onClick.Invoke();
                    Assert.AreEqual(("Rung và chớp: Bật", true, 2), (label.text, save.BattleShake, saved));
                });
                ChessBattleTests.WithScene(view =>
                {
                    view.Begin(null);
                    Assert.IsFalse(ButtonIn(view, "ShakeButton_PH_740x90").gameObject.activeSelf, "hộp không phải tạm dừng thì không có nút này");
                });
            }
            finally
            {
                FramePlayer.Paused = false;
                ServiceLocator.Clear();
            }
        }

        // Review Focus 2.
        [Test]
        public void Pause_StopsFrames_LeavingResets()
        {
            try
            {
                ChessBattleTests.WithScene(view =>
                {
                    view.Begin(ChessBattleUiTests.RealBattle());
                    ButtonIn(view, "PauseButton_PH_104x72").onClick.Invoke();
                    Assert.IsTrue(FramePlayer.Paused);
                    ButtonIn(view, "ContinueButton_PH_340x110").onClick.Invoke();
                    Assert.IsFalse(FramePlayer.Paused);
                    ButtonIn(view, "PauseButton_PH_104x72").onClick.Invoke();
                    // EditMode không tự gọi OnDisable (L-034).
                    typeof(ChessBattleView).GetMethod("OnDisable", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(view, null);
                    Assert.IsFalse(FramePlayer.Paused, "rời trận lúc tạm dừng");
                });
            }
            finally
            {
                FramePlayer.Paused = false;
            }
        }
    }
}
