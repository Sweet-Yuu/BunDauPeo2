using System;
using System.Collections.Generic;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Bản đồ màn (spec Combat 5.2): nút dựng lúc chạy từ một nút mẫu cho từng màn trong catalog, nối bằng đoạn Image xoay.
    // Chỉ vẽ và mở popup; luật mở màn, thể lực, thưởng nằm ở StageProgressService và CombatService.
    public class StageMapView : MonoBehaviour, IHubPage, IResourcePage
    {
        // Panel Bản đồ (cha của view): Open/Close bật tắt nó; trang con của Chọn chế độ (spec UI hub C 5.2).
        [SerializeField] private GameObject _root;
        [SerializeField] private Button _backButton;
        [SerializeField] private RectTransform _nodesRoot;
        [SerializeField] private StageNodeView _nodeTemplate;
        [SerializeField] private Image _linkTemplate;
        [SerializeField] private RectTransform _nextMarker;
        [SerializeField] private Text _hintText;
        [SerializeField] private Text _invalidText;
        [SerializeField] private StageInfoPopup _info;
        [SerializeField] private StoryPlaceholderPopup _story;
        // Trang Đội hình là prefab khác trong cùng scene: hàm vá scene của FormationPrefabBuilder gán.
        [SerializeField] private FormationPage _formation;
        // Nhiều chương (spec 6.1): banner chapter góc trái dưới, hai mũi tên, ô khoá, vùng cuộn ngang quanh _nodesRoot, nền theo MapTint.
        [SerializeField] private GameObject _banner;
        [SerializeField] private Button _chapterPrev;
        [SerializeField] private Button _chapterNext;
        [SerializeField] private Text _chapterLabel;
        [SerializeField] private Text _chapterTitle;
        [SerializeField] private Text _chapterProgress;
        [SerializeField] private GameObject _lockedPanel;
        [SerializeField] private Text _lockedText;
        // Thẻ "Chương kế · Sắp có" ở chương cuối của bản demo (tuỳ chọn: thiếu thì không hiện).
        [SerializeField] private GameObject _demoEndCard;
        [SerializeField] private Text _demoEndTitle;
        [SerializeField] private Text _demoEndLine;
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private Image _mapBackground;

        private readonly List<StageNodeView> _nodes = new();
        private readonly List<Image> _links = new();

        private CombatService _service;
        private Wallet _wallet;
        private bool _ready;
        private bool _built;
        private bool _dirty = true;
        private TweenCallback _hideHint;
        private CanvasGroup _markerGroup;
        private int _chapter;
        private bool _resolveChapter = true;
        private bool _scrollToNext = true;
        private int _bannerChapter = -1, _bannerCleared = -1;
        private bool _bannerLocked;
        private string _focusStageId;

        public bool IsOpen => _root != null && _root.activeSelf;

        public ResourceSlots Slots => ResourceSlots.Stamina;

        public void Open() => Open(null);

        // Mỗi lần mở tính lại chapter: theo màn vừa chơi (focusStageId) nếu có, không thì chapter chứa NEXT (spec 5).
        public void Open(string focusStageId)
        {
            _focusStageId = focusStageId;
            _resolveChapter = true;
            _dirty = true;
            if (_root != null) _root.SetActive(true);
        }

        // Nút Quay lại: về Chọn chế độ (panel cha vẫn bật bên dưới).
        public void Close()
        {
            if (_root != null) _root.SetActive(false);
        }

        // Gốc trái trên, đơn vị 1920×1080: zíc-zắc giữa y 400 và 720, cách nhau 240 theo x. shortcut: đủ cho một chương 7 nút;
        // nhiều chương thì cuộn hoặc chia trang.
        public static Vector2 NodeCenter(int index) => new(240f + 240f * index, index % 2 == 0 ? 720f : 400f);

        // Màn mở đầu tiên chưa clear (nơi hiện NEXT); -1 khi không còn.
        public static int NextStageIndex(StageProgressService progress, StageCatalog catalog)
        {
            if (progress == null || catalog == null) return -1;

            for (var i = 0; i < catalog.Items.Count; i++)
            {
                var stage = catalog.Items[i];
                if (stage != null && progress.GetStatus(stage.Id) == StageStatus.Available) return i;
            }

            return -1;
        }

        private void OnEnable()
        {
            if (!HasAllReferences()) return;

            try
            {
                _service = ServiceLocator.Get<CombatService>();
                _wallet = ServiceLocator.Get<Wallet>();
            }
            catch (InvalidOperationException)
            {
                // Mở không qua Boot: không có dịch vụ thì chỉ hiện dòng cấu hình lỗi.
                _service = null;
                _wallet = null;
            }

            _info.Challenge += OnChallenge;
            _backButton.onClick.AddListener(Close);
            _chapterPrev.onClick.AddListener(OnPrev);
            _chapterNext.onClick.AddListener(OnNext);
            if (_service != null) _service.Progress.Changed += MarkDirty;
            if (_wallet != null) _wallet.Changed += MarkDirty;
            _markerGroup = _nextMarker.GetComponent<CanvasGroup>();
            _hideHint ??= () => _hintText.gameObject.SetActive(false);
            _dirty = true;
            _ready = true;
        }

        private void OnDisable()
        {
            _ready = false;
            if (_info != null) _info.Challenge -= OnChallenge;
            if (_backButton != null) _backButton.onClick.RemoveListener(Close);
            if (_chapterPrev != null) _chapterPrev.onClick.RemoveListener(OnPrev);
            if (_chapterNext != null) _chapterNext.onClick.RemoveListener(OnNext);
            if (_service != null) _service.Progress.Changed -= MarkDirty;
            if (_wallet != null) _wallet.Changed -= MarkDirty;
            // Vòng nhấp nháy tạo lại ở lần Redraw kế (OnEnable đặt _dirty).
            if (_markerGroup != null) DOTween.Kill(_markerGroup);
        }

        private bool HasAllReferences()
        {
            var ok = _root != null && _backButton != null && _nodesRoot != null
                     && _nodeTemplate != null && _linkTemplate != null && _nextMarker != null && _hintText != null && _invalidText != null
                     && _info != null && _story != null
                     && _banner != null && _chapterPrev != null && _chapterNext != null && _chapterLabel != null && _chapterTitle != null
                     && _chapterProgress != null && _lockedPanel != null && _lockedText != null && _scroll != null && _mapBackground != null;
            if (!ok) Debug.LogError($"{nameof(StageMapView)}: references are not assigned.", this);
            return ok;
        }

        private void MarkDirty() => _dirty = true;

        private void Update()
        {
            if (!_ready) return;

            var running = _service != null && _service.IsRunning;
            _invalidText.gameObject.SetActive(!running);
            if (!running)
            {
                // Chuỗi chỉ cần khi hiện; Update chạy mỗi khung nên không dựng chuỗi lúc đang chạy bình thường.
                _invalidText.text = CombatViewText.InvalidConfigLine();
                if (_nextMarker.gameObject.activeSelf) ShowMarker(false);
                _banner.SetActive(false); // không có Combat thì không có chapter để đổi
                return;
            }

            if (!_built) Build();
            if (_resolveChapter) ResolveChapter();
            if (_dirty) Redraw();
        }

        // Dấu màn kế nhấp nháy MarkerMinAlpha ↔ 1 (Yoyo Linear vô hạn): tạo một lần khi hiện, kill khi ẩn.
        private void ShowMarker(bool on)
        {
            _nextMarker.gameObject.SetActive(on);
            if (_markerGroup == null) return;
            if (!on)
            {
                DOTween.Kill(_markerGroup);
                return;
            }

            if (DOTween.IsTweening(_markerGroup)) return;
            var m = UiTuning.Current.StageMap;
            _markerGroup.alpha = m.MarkerMinAlpha;
            UiTween.Fade(_markerGroup, 1f, m.MarkerHalfPeriod, Ease.Linear)?.SetLoops(-1, LoopType.Yoyo);
        }

        private void ResolveChapter()
        {
            _resolveChapter = false;
            var chapters = _service.Chapters;
            var focus = chapters.IndexOfStage(_focusStageId);
            _chapter = focus >= 0 ? focus : chapters.DefaultIndex();
            _focusStageId = null;
            _scrollToNext = true;
            _dirty = true;
        }

        private void OnPrev()
        {
            if (_service != null && _chapter > 0) SetChapter(_chapter - 1);
        }

        private void OnNext()
        {
            if (_service != null && _chapter < _service.Chapters.MaxReachableIndex()) SetChapter(_chapter + 1);
        }

        private void SetChapter(int index)
        {
            _chapter = index;
            _scrollToNext = true;
            _dirty = true;
        }

        // _nodesRoot neo giữa, rộng ContentWidth. Hàng nút căn giữa nội dung (màn 4:3 hẹp hơn 1920 vẫn thấy hết); đủ 7 nút thì trùng NodeCenter.
        private static float ContentWidth(int stageCount) => Mathf.Max(1920f, NodeCenter(Mathf.Max(0, stageCount - 1)).x + 240f);

        private static Vector2 Local(int index, int count) => new(240f * index - 120f * (count - 1), BattleLayout.ToAnchored(NodeCenter(index)).y);

        // Một lần, theo chapter nhiều màn nhất: liên kết trước, nút sau, để nút vẽ đè lên đoạn nối. Đổi chapter chỉ bật/tắt và đặt lại vị trí (L-044).
        private void Build()
        {
            _built = true;
            var chapters = _service.Chapters;
            var max = 0;
            for (var c = 0; c < chapters.Count; c++) max = Mathf.Max(max, chapters.Stages(c).Count);

            for (var i = 0; i + 1 < max; i++)
            {
                var link = Instantiate(_linkTemplate, _nodesRoot);
                link.name = $"Link{i}";
                _links.Add(link);
            }

            for (var i = 0; i < max; i++)
            {
                var node = Instantiate(_nodeTemplate, _nodesRoot);
                node.name = $"Node{i}";
                var captured = node;
                node.Button.onClick.AddListener(() => OnNodeClicked(captured));
                _nodes.Add(node);
            }

            // Marker nằm sau cùng để vẽ trên nút.
            _nextMarker.SetAsLastSibling();
        }

        private void Redraw()
        {
            _dirty = false;
            var chapters = _service.Chapters;
            var progress = _service.Progress;
            var items = chapters.Stages(_chapter);
            var definition = chapters.Get(_chapter);
            var locked = chapters.GetStatus(_chapter) == ChapterStatus.Locked;
            var width = ContentWidth(items.Count);

            _banner.SetActive(definition != null);
            _chapterPrev.interactable = _chapter > 0;
            _chapterNext.interactable = _chapter < chapters.MaxReachableIndex();
            if (definition != null)
            {
                _mapBackground.color = definition.MapTint;
                // Chuỗi banner chỉ dựng khi chapter, số màn đã clear hoặc trạng thái khoá đổi (Wallet.Changed cũng gọi Redraw).
                var cleared = chapters.ClearedCount(_chapter);
                if (_bannerChapter != _chapter || _bannerCleared != cleared || _bannerLocked != locked)
                {
                    _bannerChapter = _chapter;
                    _bannerCleared = cleared;
                    _bannerLocked = locked;
                    _chapterLabel.text = UiText.Format("chapter.label", definition.Part, definition.Number);
                    _chapterTitle.text = locked ? UiText.Get("chapter.locked_title") : definition.Title;
                    _chapterProgress.text = locked ? "" : ProgressLine(cleared, items);
                    if (locked)
                    {
                        var previous = chapters.Get(_chapter - 1);
                        _lockedText.text = UiText.Format("chapter.locked_hint", previous == null ? "" : $"{previous.Part}-{previous.Number}");
                    }
                }
            }

            _lockedPanel.SetActive(locked);
            if (_demoEndCard != null)
            {
                var last = !locked && _chapter == chapters.Count - 1;
                _demoEndCard.SetActive(last);
                if (last)
                {
                    _demoEndTitle.text = UiText.Format("map.coming_soon", chapters.Count + 1);
                    _demoEndLine.text = UiText.Get("map.demo_end");
                }
            }

            _scroll.enabled = !locked && width > 1920f;
            _nodesRoot.sizeDelta = new Vector2(width, _nodesRoot.sizeDelta.y);
            var next = -1;
            for (var i = 0; i < _nodes.Count; i++)
            {
                var show = !locked && i < items.Count;
                _nodes[i].gameObject.SetActive(show);
                if (!show) continue;
                ((RectTransform)_nodes[i].transform).anchoredPosition = Local(i, items.Count);
                var stageStatus = progress.GetStatus(items[i].Id);
                _nodes[i].Bind(items[i], stageStatus);
                if (next < 0 && stageStatus == StageStatus.Available) next = i;
            }

            for (var i = 0; i < _links.Count; i++)
            {
                var show = !locked && i + 1 < items.Count;
                _links[i].gameObject.SetActive(show);
                if (!show) continue;
                var a = Local(i, items.Count);
                var b = Local(i + 1, items.Count);
                var rect = _links[i].rectTransform;
                rect.anchoredPosition = (a + b) / 2f;
                rect.sizeDelta = new Vector2((b - a).magnitude, UiTuning.Current.Layout.StageLinkThickness);
                rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
            }

            ShowMarker(next >= 0);
            if (next >= 0) _nextMarker.anchoredPosition = Local(next, items.Count) + new Vector2(0f, UiTuning.Current.Layout.StageNodeSize / 2f + 50f);

            // Chapter dài: cuộn tới NEXT (không có NEXT thì về đầu) chỉ khi mở hoặc đổi chapter; đổi ví/tiến độ không giật vị trí người chơi đã kéo.
            if (_scrollToNext)
            {
                _scrollToNext = false;
                var scrollX = next < 0 ? 0f : Mathf.Clamp(NodeCenter(next).x - 960f, 0f, width - 1920f);
                _nodesRoot.anchoredPosition = new Vector2((width - 1920f) / 2f - scrollX, 0f);
                _scroll.StopMovement();
            }
        }

        private static string ProgressLine(int cleared, IReadOnlyList<StageDefinition> items)
        {
            var line = UiText.Format("chapter.progress", cleared, items.Count);
            foreach (var stage in items)
                if (stage != null && stage.Kind == StageKind.Battle) return line;
            return line + " · " + UiText.Get("chapter.story_only");
        }

        private void OnNodeClicked(StageNodeView node) => OpenStage(node.Stage);

        // Từ màn kết quả trận: mở thẳng hộp thông tin của màn (màn sau), như bấm vào nút màn đó.
        public void OpenInfo(string stageId)
        {
            OpenStage(_service?.Progress.Find(stageId));
        }

        // Từ màn thua: mở thẳng trang Đội hình của màn đó.
        public void OpenFormation(string stageId)
        {
            var stage = _service?.Progress.Find(stageId);
            if (stage != null && stage.Kind == StageKind.Battle) OnChallenge(stage);
        }

        private void OpenStage(StageDefinition stage)
        {
            if (stage == null || _service == null) return;

            switch (_service.Progress.GetStatus(stage.Id))
            {
                case StageStatus.Locked:
                    _hintText.text = CombatViewText.LockedHint();
                    _hintText.gameObject.SetActive(true);
                    DOTween.Kill(_hintText);
                    DOVirtual.DelayedCall(UiTuning.Current.StageMap.HintSeconds, _hideHint)
                        .SetUpdate(true).SetTarget(_hintText).SetLink(_hintText.gameObject);
                    break;
                case StageStatus.Available:
                case StageStatus.Cleared:
                    if (stage.Kind == StageKind.Battle) _info.Open(_service, stage);
                    else _story.Open(_service, stage);
                    break;
            }
        }

        // Chỉ trang Đội hình gọi EnterStage (kiểm, trừ thể lực, lưu), khi người chơi bấm Vào trận.
        private void OnChallenge(StageDefinition stage)
        {
            if (_formation == null)
            {
                Debug.LogError($"{nameof(StageMapView)}: {nameof(FormationPage)} is not assigned.", this);
                return;
            }

            _info.Close();
            _formation.Open(stage);
        }
    }
}
