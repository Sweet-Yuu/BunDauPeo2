using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Màn Wordle tiếng Anh (spec redesign 9, mockup 5): 6 hàng × 5 ô chữ, bàn phím chữ trên màn. Ô chữ là nội dung trò nên dùng Text.
    // Đáp án lấy từ TextAsset trong IconicConfig, không trùng lượt gần nhất; từ hợp lệ = bộ từ hợp lệ (nếu có) + đáp án.
    public class WordleGameScreen : MiniGameScreen
    {
        [SerializeField] private MiniGameFrame _frame;
        // 30 ô theo thứ tự hàng: mỗi ô một Image nền và một Text chữ.
        [SerializeField] private Image[] _tileBacks;
        [SerializeField] private Text[] _tileLetters;
        // 26 phím A..Z, rồi phím Enter và Xoá.
        [SerializeField] private Button[] _letterKeys;
        [SerializeField] private Button _enterKey;
        [SerializeField] private Button _backKey;
        [SerializeField] private Text _messageText;

        private static Color EmptyColor => UiPalette.Current.MiniGames.WordleEmpty;
        private static Color TypingColor => UiPalette.Current.MiniGames.WordleTyping;
        private static Color AbsentColor => UiPalette.Current.MiniGames.WordleAbsent;
        private static Color PresentColor => UiPalette.Current.MiniGames.WordlePresent;
        private static Color CorrectColor => UiPalette.Current.MiniGames.WordleCorrect;
        private static Color KeyColor => UiPalette.Current.MiniGames.WordleKey;
        private static Color DarkText => UiPalette.Current.MiniGames.WordleDarkText;

        // Đáp án của ván trước, để lượt này không trùng (không lưu vào save).
        private static string s_last;

        private WordleGame _game;
        private bool _subscribed;

        public override bool IsOpen => _frame != null && _frame.IsOpen;

        private void OnEnable()
        {
            if (_frame == null || _tileBacks == null || _tileLetters == null || _tileBacks.Length != _tileLetters.Length || _letterKeys == null
                || _letterKeys.Length != 26 || _enterKey == null || _backKey == null || _messageText == null
                || Array.Exists(_tileBacks, t => t == null) || Array.Exists(_tileLetters, t => t == null) || Array.Exists(_letterKeys, k => k == null))
            {
                Debug.LogError($"{nameof(WordleGameScreen)}: a serialized reference is not assigned.", this);
                return;
            }
            for (var i = 0; i < _letterKeys.Length; i++)
            {
                var letter = (char)('A' + i);
                _letterKeys[i].onClick.AddListener(() => OnLetter(letter));
            }
            _enterKey.onClick.AddListener(OnEnter);
            _backKey.onClick.AddListener(OnBack);
            _frame.Refresh += Redraw;
            _subscribed = true;
        }

        private void OnDisable()
        {
            if (!_subscribed) return;
            _frame.Refresh -= Redraw;
            foreach (var key in _letterKeys) key.onClick.RemoveAllListeners();
            _enterKey.onClick.RemoveListener(OnEnter);
            _backKey.onClick.RemoveListener(OnBack);
            _subscribed = false;
        }

        public override void Open(IconicGuest guest)
        {
            var service = _frame != null ? _frame.Service : null;
            if (service == null || guest == null) return;
            var config = service.Config.Iconic;
            var answers = WordleWords.Parse(config.WordleAnswers != null ? config.WordleAnswers.text : "");
            if (answers.Count == 0 || _tileBacks.Length != config.WordleGuesses * WordleGame.WordLength)
            {
                Debug.LogError($"{nameof(WordleGameScreen)}: needs answers and {config.WordleGuesses * WordleGame.WordLength} tiles.", this);
                service.Iconic.CancelGame(guest);
                return;
            }
            var valid = WordleWords.Parse(config.WordleValid != null ? config.WordleValid.text : "");
            valid.UnionWith(answers);
            var list = new List<string>(answers);
            list.Sort(StringComparer.Ordinal);
            var answer = WordleWords.Pick(list, s_last, new System.Random(Environment.TickCount));
            s_last = answer;
            _game = WordleGame.ForLevel(config, service.Affinity.Level(guest.Definition.Id), answer, valid);
            _messageText.text = "";
            _frame.Begin(guest, _game);
            Redraw();
        }

        private void OnLetter(char letter)
        {
            if (_game == null || _frame.InputBlocked) return;
            _messageText.text = "";
            var typed = _game.Typed.Length;
            _game.Type(letter);
            if (_game.Typed.Length > typed) AudioPlayer.Sound.Play(SoundCue.KeyTap);
            Redraw();
        }

        private void OnBack()
        {
            if (_game == null || _frame.InputBlocked) return;
            _messageText.text = "";
            _game.Backspace();
            Redraw();
        }

        private void OnEnter()
        {
            if (_game == null || _frame.InputBlocked) return;
            var guesses = _game.GuessCount;
            var result = _game.Enter();
            if (_game.GuessCount > guesses)
            {
                AudioPlayer.Sound.Play(SoundCue.RowSubmit);
                var marks = new List<LetterMark>();
                for (var c = 0; c < WordleGame.WordLength; c++) marks.Add(_game.Mark(guesses, c));
                AudioPlayer.Sound.Play(MiniGameCues.WordleRow(marks));
            }
            _messageText.text = result switch
            {
                WordleSubmit.WrongLength => UiText.Get("iconic.wordle_short"),
                WordleSubmit.NotInList => UiText.Get("iconic.wordle_not_in_list"),
                _ => "",
            };
            Redraw();
            // Thua thì cho người chơi thấy đáp án trước khi bảng kết quả che lên.
            if (_game.State == MiniGameState.Lose) _messageText.text = UiText.Format("iconic.wordle_answer", _game.Answer);
            _frame.CheckResult();
        }

        private void Redraw()
        {
            if (_game == null) return;
            _frame.InfoText.text = UiText.Format("iconic.guesses", _game.GuessCount, _game.MaxGuesses);
            var cols = WordleGame.WordLength;
            for (var r = 0; r < _game.MaxGuesses; r++)
            {
                for (var c = 0; c < cols; c++)
                {
                    var i = r * cols + c;
                    if (r < _game.GuessCount)
                    {
                        _tileLetters[i].text = _game.Letter(r, c).ToString();
                        _tileLetters[i].color = UiPalette.Current.MiniGames.WordleTileLetter;
                        _tileBacks[i].color = MarkColor(_game.Mark(r, c));
                    }
                    else
                    {
                        var typing = r == _game.GuessCount && c < _game.Typed.Length;
                        _tileLetters[i].text = typing ? _game.Typed[c].ToString() : "";
                        _tileLetters[i].color = DarkText;
                        _tileBacks[i].color = typing ? TypingColor : EmptyColor;
                    }
                }
            }
            for (var k = 0; k < _letterKeys.Length; k++)
            {
                var mark = _game.KeyMark((char)('A' + k));
                ((Image)_letterKeys[k].targetGraphic).color = mark.HasValue ? MarkColor(mark.Value) : KeyColor;
            }
        }

        private static Color MarkColor(LetterMark mark) => mark switch
        {
            LetterMark.Correct => CorrectColor,
            LetterMark.Present => PresentColor,
            _ => AbsentColor,
        };
    }
}
