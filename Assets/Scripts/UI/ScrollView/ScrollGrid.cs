using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI.ScrollView {
    public class ScrollGrid : MonoBehaviour, IEndDragHandler {
        private ScrollRect _scrollRect;

        public Action<float, float> OnMove;
        public Action<int, int, int, Transform> OnItemRender;
        public Action<int> OnLineChanged;
        public Action<int> OnStopCenter;

        /// <summary>
        /// 预制体
        /// </summary>
        [SerializeField] public RectTransform itemPrefab;

        [SerializeField] public RectOffset margin = new RectOffset();

        public int SortItem { get; set; }

        /// <summary>
        /// 是否是横向滚动
        /// </summary>
        [SerializeField] public bool isColumn;

        /// <summary>
        /// 没有占满视图时，居中并且关闭滚动
        /// </summary>
        [SerializeField] public bool centerIfNotFull;

        /// <summary>
        /// 行距
        /// </summary>
        public float rowSpace;

        /// <summary>
        /// 列距
        /// </summary>
        public float columnSpace;

        private RectTransform _content;
        private Vector2 _itemSize;
        private int _totalRow;
        private int _perRowCount;
        private Vector2 _viewSize;
        private RectTransform _rectTrans;
        [SerializeField] private int _scrollLineIndex = -1; //当前第一个元素索引
        private List<RectTransform> _items; //总Trans
        private List<RectTransform> _itemPools; //缓存池
        private List<int> _contains;
        private List<RectTransform> _outOfContains;
        private int _totalCount;

        private bool _isAwake;

        //是否需要item自动滑动到居中
        [SerializeField] private bool isNeedAutoCenter = false;

        //开始自动滑动到居中 0 未激活 1松开自动居中校验 2结束自动居中
        private int autoCenterState = 0;
        [SerializeField] private float speedValue = 2f;


        private void Awake() {
            _scrollRect = transform.GetComponent<ScrollRect>();
            _rectTrans = transform.GetComponent<RectTransform>();
            _content = _scrollRect.content;
            
            if (!itemPrefab) {
                itemPrefab = _content.transform.GetChild(0).GetComponent<RectTransform>();
            }

            itemPrefab.gameObject.SetActive(false);
        }

        private void ToInit() {
            _viewSize = _rectTrans.sizeDelta;
            _itemSize = itemPrefab.sizeDelta;
            CheckSizeDelta();
            itemPrefab.anchorMax = new Vector2(0, 1);
            itemPrefab.anchorMin = new Vector2(0, 1);
            itemPrefab.offsetMin = new Vector2(0, -_itemSize.y);
            itemPrefab.offsetMax = new Vector2(_itemSize.x, 0);
            itemPrefab.pivot = new Vector2(0.5f, 0.5f);
            _content.anchorMax = new Vector2(0, 1);
            _content.anchorMin = new Vector2(0, 1);
            _content.pivot = new Vector2(0, 1);
            _content.offsetMin = new Vector2(0, -_viewSize.y);
            _content.offsetMax = new Vector2(_viewSize.x, 0);
            _items = new List<RectTransform>();
            _itemPools = new List<RectTransform>();
            _contains = new List<int>();
            _outOfContains = new List<RectTransform>();
        }

        private void Clear() {
            for (var i = 0; i < _itemPools.Count; i++) {
                //itemPools[i].transform.gameObject.SetActive(false);
                _itemPools[i].transform.localPosition = new Vector3(-10000, -10000, 0);
                _itemPools[i].transform.name = "nouse";
            }

            for (var i = _items.Count - 1; i >= 0; i--) {
                _itemPools.Add(_items[i]);
                //items[i].transform.gameObject.SetActive(false);
                _items[i].transform.localPosition = new Vector3(-10000, -10000, 0);
                _items[i].transform.name = "nouse";
            }

            _items.Clear();
        }

        public void Init(int perRowCount, int totalCount) {
            if (!_isAwake) {
                _isAwake = true;
                ToInit();
            }

            if (_scrollRect == null) {
                Debug.LogError("请先激活脚本挂载的GameObject");
                return;
            }

            if (perRowCount == 0) {
                Debug.LogError("Scroll Grid:perRowCount == 0");
                perRowCount = 1;
            }

            Clear();
            _totalCount = totalCount;
            _totalRow = Mathf.CeilToInt(totalCount / (float)perRowCount);
            _perRowCount = perRowCount;
            _scrollRect.onValueChanged.RemoveAllListeners();
            _scrollRect.onValueChanged.AddListener(OnValueChanged);
            if (isColumn) {
                _content.sizeDelta =
                    new Vector2(_totalRow * (_itemSize.x + columnSpace) + Math.Abs(margin.left + margin.right),
                        _viewSize.y);
            }
            else {
                _content.sizeDelta = new Vector2(_viewSize.x,
                    _totalRow * (_itemSize.y + rowSpace) + Math.Abs(margin.top + margin.bottom));
            }

            _content.anchoredPosition = new Vector2(0, 0);
            UpdateRectItem(0, true);
            OnLineChanged?.Invoke(0);

            CenterIfNotScroll(_viewSize, _content.sizeDelta, totalCount);
        }

        private void CenterIfNotScroll(Vector2 viewSize, Vector2 contentSize, int totalCount) {
            if (!centerIfNotFull) return;
            var offset = default(Vector2);
            if (contentSize.x < viewSize.x) {
                offset.x = (viewSize.x - contentSize.x) / 2;
            }
            if (contentSize.y < viewSize.y) {
                offset.y = (viewSize.y - contentSize.y) / 2;
            }

            if (offset.x > 0 || offset.y > 0) {
                _scrollRect.enabled = false;
            }
            else {
                _scrollRect.enabled = true;
            }
            _content.anchoredPosition = offset;
        }

        public void SetLineChangeFunc(Action<int> func) {
            OnLineChanged = func;
        }

        public void ResetCount(int totalCount) {
            Clear();
            _totalCount = totalCount;
            _totalRow = Mathf.CeilToInt(totalCount / (float)_perRowCount);
            if (!isColumn) {
                _content.sizeDelta = new Vector2(_viewSize.x,
                    _totalRow * (_itemSize.y + rowSpace) + Math.Abs(margin.top + margin.bottom));
            }
            else {
                _content.sizeDelta =
                    new Vector2(_totalRow * (_itemSize.x + columnSpace) + Math.Abs(margin.left + margin.right),
                        _viewSize.y);
            }

            var curLineIndex = GetCurLineIndex();
            UpdateRectItem(curLineIndex, false);
        }

        private Vector2 GetContentPosByLine(int line) {
            var targetPos = Vector2.zero;
            if (!isColumn) {
                var y = Math.Min(Math.Max(0, _content.sizeDelta.y - _viewSize.y),
                    (rowSpace + _itemSize.y) * Mathf.Clamp(line, 0, _totalRow));
                targetPos =
                    new Vector2(_content.anchoredPosition.x, y + Math.Abs(margin.top + margin.bottom));
            }
            else {
                var x = Math.Min(_content.sizeDelta.x - _viewSize.x,
                    (columnSpace + _itemSize.x) * Mathf.Clamp(line, 0, _totalRow));
                targetPos =
                    new Vector2(-x + Math.Abs(margin.left + margin.right), _content.anchoredPosition.y);
            }

            return targetPos;
        }

        /// <summary>
        /// 某一行在屏幕中间时的位置
        /// </summary>
        /// <param name="line"></param>
        /// <returns></returns>
        private Vector2 GetContentPosByLineToCenter(int line) {
            var targetPos = Vector2.zero;
            if (!isColumn) {
                var y = Math.Min(Math.Max(0, _content.sizeDelta.y - _viewSize.y),
                    (rowSpace + _itemSize.y) * Mathf.Clamp(line, 0, _totalRow));
                y = y - _viewSize.y / 2 + _itemSize.y / 2;
                targetPos =
                    new Vector2(_content.anchoredPosition.x, y + Math.Abs(margin.top + margin.bottom));
            }
            else {
                var x = Math.Min(_content.sizeDelta.x - _viewSize.x,
                    (columnSpace + _itemSize.x) * Mathf.Clamp(line, 0, _totalRow));
                x = x + _viewSize.x / 2 - _itemSize.x / 2;
                targetPos =
                    new Vector2(-x + Math.Abs(margin.left + margin.right), _content.anchoredPosition.y);
            }

            return targetPos;
        }

        /// <summary>
        /// 滚动指定行到屏幕中间
        /// </summary>
        /// <param name="line"></param>
        /// <param name="tween"></param>
        /// <param name="ease"></param>
        public void GotoLineByScrollCenter(int line, bool tween = false, Ease ease = Ease.Linear) {
            var movePos = GetContentPosByLineToCenter(line);
            if (tween) {
                DOTween.To(() => _content.anchoredPosition, x => _content.anchoredPosition = x, movePos, 0.3f)
                    .SetEase(ease).OnComplete(
                        () => {
                            OnStopCenter?.Invoke(line);
                            UpdateRectItem(Math.Max(0, line - 1), false);
                        });
            }
            else {
                _content.anchoredPosition = movePos;
                UpdateRectItem(Math.Max(0, line - 1), false);
            }
        }

        /// <summary>
        /// 跳转行数
        /// </summary>
        /// <param name="line">行数</param>
        public void GotoLine(int line, bool tween = false, Ease ease = Ease.Linear) {
            var movePos = GetContentPosByLine(line);
            if (tween) {
                DOTween.To(() => _content.anchoredPosition, x => _content.anchoredPosition = x, movePos, 0.3f)
                    .SetEase(ease).OnComplete(
                        () => {
                            var curLineIndex = GetCurLineIndex();
                            OnLineChanged?.Invoke(curLineIndex);
                            UpdateRectItem(curLineIndex, false);
                        });
            }
            else {
                _content.anchoredPosition = movePos;
                var curLineIndex = GetCurLineIndex();
                OnLineChanged?.Invoke(curLineIndex);
                UpdateRectItem(curLineIndex, false);
            }
        }

        public void GotoLine(int line, float time, Action onMoveAction = null) {
            var movePos = GetContentPosByLine(line);
            DOTween.To(() => _content.anchoredPosition, x => _content.anchoredPosition = x, movePos, time)
                .SetEase(Ease.Linear).OnComplete(
                    () => {
                        var curLineIndex = GetCurLineIndex();
                        OnLineChanged?.Invoke(curLineIndex);
                        UpdateRectItem(curLineIndex, false);
                        onMoveAction?.Invoke();
                    });
        }

        public void GotoLineByAutoCenter(int line, bool tween = false, Ease ease = Ease.Linear) {
            var movePos = GetContentPosByLine(line);
            if (tween) {
                DOTween.To(() => _content.anchoredPosition, x => _content.anchoredPosition = x, movePos, 0.3f)
                    .SetEase(ease).OnComplete(
                        () => {
                            OnStopCenter?.Invoke(line);
                            UpdateRectItem(Math.Max(0, line - 1), false);
                        });
            }
            else {
                _content.anchoredPosition = movePos;
                UpdateRectItem(Math.Max(0, line - 1), false);
            }
        }

        private void CheckSizeDelta() {
            var distance = Vector2.Distance(_rectTrans.anchorMin, _rectTrans.anchorMax);
            if (distance > 0.01) {
                var rect = _rectTrans.rect;
                _viewSize.x = rect.width;
                _viewSize.y = rect.height;
                //content.sizeDelta = new Vector2(totalRow * (itemSize.x + columnSpace), rectTrans.rect.height);
                rect = itemPrefab.rect;
                _itemSize.x = rect.width;
                _itemSize.y = rect.height;
            }
        }

        private void OnLineSpaceChange() {
            if (!isColumn)
                _content.sizeDelta = new Vector2(_viewSize.x,
                    _totalRow * (_itemSize.y + rowSpace) + Math.Abs(margin.top + margin.bottom));
            else
                _content.sizeDelta =
                    new Vector2(_totalRow * (_itemSize.x + columnSpace) + Math.Abs(margin.left + margin.right),
                        _viewSize.y);

            Clear();
            UpdateRectItem(0, true);
        }

        private void UpdateRectItem(int startLine, bool forceRender) {
            if (startLine < 0)
                return;

            int endLine;
            if (!isColumn)
                endLine =
                    Mathf.FloorToInt(Mathf.Abs(_content.anchoredPosition.y + _viewSize.y) / (rowSpace + _itemSize.y)) +
                    1;
            else
                endLine = Mathf.FloorToInt(Mathf.Abs(_content.anchoredPosition.x - _viewSize.x) /
                                           (columnSpace + _itemSize.x)) + 1;

            if (endLine >= _totalRow) {
                endLine = _totalRow - 1;
            }

            _contains.Clear();
            _outOfContains.Clear();
            foreach (var item in _items) {
                var x = isColumn
                    ? Mathf.FloorToInt(Mathf.Abs(item.anchoredPosition.x) /
                                       (columnSpace + _itemSize.x))
                    : Mathf.FloorToInt(Mathf.Abs(item.anchoredPosition.y) /
                                       (rowSpace + _itemSize.y));

                if (x < startLine || x > endLine) {
                    //不在显示范围内
                    _outOfContains.Add(item);
                }
                else {
                    //在显示范围改变位置即可
                    _contains.Add(x);
                }
            }

            foreach (var item in _outOfContains) {
                _itemPools.Add(item);
                var transform1 = item.transform;
                transform1.localPosition = new Vector3(-10000, -10000, 0);
                transform1.name = "nouse";
                //outOfContains[i].gameObject.SetActive(false);
                _items.Remove(item);
            }

            //i为行， j为列
            for (var i = startLine; i <= endLine; i++) {
                if (_contains.Contains(i)) continue;
                for (var j = 0; j < _perRowCount; j++) {
                    var index = i * _perRowCount + j;
                    if (index >= _totalCount)
                        continue;
                    var trans = GetItem();
                    SetChildPos(i, j, trans);
                    // trans.name = index.ToString();
                    trans.gameObject.SetActive(true);
                    OnItemRender?.Invoke(i, j, index, trans);
                }
            }

            if (SortItem != 0) {
                _items.Sort(ComparerByIndex);
                for (var i = 0; i < _items.Count; i++) {
                    _items[i].SetSiblingIndex(i);
                }
            }

            _scrollLineIndex = startLine;
        }

        private int ComparerByIndex(Transform a, Transform b) {
            if (SortItem == 1)
                return int.Parse(a.name).CompareTo(int.Parse(b.name));
            return -int.Parse(a.name).CompareTo(int.Parse(b.name));
        }

        /// <summary>
        /// 设置cellItem位置
        /// </summary>
        /// <param name="x">行</param>
        /// <param name="y">列</param>
        /// <param name="trans"></param>
        private void SetChildPos(int x, int y, Transform trans) {
            if (!isColumn)
                trans.localPosition = new Vector2(
                    _itemSize.x * 0.5f + margin.left + margin.right + y * _itemSize.x + (y) * columnSpace,
                    -_itemSize.y * 0.5f + margin.top + margin.bottom - x * _itemSize.y - (x) * rowSpace);
            else
                trans.localPosition = new Vector2(
                    _itemSize.x * 0.5f + margin.left + margin.right + x * _itemSize.x + (x) * columnSpace,
                    -_itemSize.y * 0.5f + margin.top + margin.bottom - y * _itemSize.y - (y) * rowSpace);
        }

        /// <summary>
        /// 列表滚动
        /// </summary>
        /// <param name="vec"></param>
        private void OnValueChanged(Vector2 vec) {
            // if (!InputManager.Instance.Active)
            //     return;
            OnMove?.Invoke(vec.x, vec.y);
            if (!isColumn)
                vec.y = Mathf.Clamp(vec.y, 0, 1);
            else
                vec.x = Mathf.Clamp(vec.x, 0, 1);

            var curLineIndex = GetCurLineIndex();
            if (curLineIndex != _scrollLineIndex) {
                OnLineChanged?.Invoke(curLineIndex);
                UpdateRectItem(curLineIndex, false);
            }
        }

        /// <summary>
        /// 获取页面第一行索引
        /// </summary>
        /// <returns></returns>
        private int GetCurLineIndex() {
            var anchoredPosition = _content.anchoredPosition;
            if (!isColumn) {
                return Mathf.FloorToInt(Mathf.Abs(anchoredPosition.y > -0.1f
                                            ? anchoredPosition.y - Math.Abs(margin.top + margin.bottom)
                                            : -0.1f) /
                                        (rowSpace + _itemSize.y));
            }

            return Mathf.FloorToInt(Mathf.Abs(anchoredPosition.x < 0.1f
                                        ? anchoredPosition.x - Math.Abs(margin.left + margin.right)
                                        : 0.1f) /
                                    (columnSpace + _itemSize.x));
        }

        private RectTransform GetItem() {
            RectTransform t;
            if (_itemPools.Count <= 0) {
                t = Instantiate(itemPrefab, _content, true);
                t.transform.localScale = Vector3.one;
            }
            else {
                t = _itemPools[0];
                _itemPools.RemoveAt(0);
            }

            _items.Add(t);
            return t;
        }

        [ContextMenu("LineSpaceChange")]
        private void LineSpaceChange() {
            OnLineSpaceChange();
        }


        public void OnEndDrag(PointerEventData eventData) {
            if (isNeedAutoCenter)
                autoCenterState = 1;
        }

        private void Update() {
            if (_isAwake && isNeedAutoCenter && autoCenterState == 1) {
                var value = isColumn ? _scrollRect.velocity.x : _scrollRect.velocity.y;
                var absValue = Math.Abs(value);
                if (absValue >= 0 && absValue <= _itemSize.x * speedValue) {
                    var index = 0;
                    var anchoredPosition = _content.anchoredPosition;
                    if (!isColumn) {
                        index = Mathf.RoundToInt(Mathf.Abs(anchoredPosition.y > -0.1f
                                                     ? anchoredPosition.y - Math.Abs(margin.top + margin.bottom)
                                                     : -0.1f) /
                                                 (rowSpace + _itemSize.y));
                    }
                    else {
                        index = Mathf.RoundToInt(Mathf.Abs(anchoredPosition.x < 0.1f
                                                     ? anchoredPosition.x - Math.Abs(margin.left + margin.right)
                                                     : 0.1f) /
                                                 (columnSpace + _itemSize.x));
                    }

                    _scrollRect.velocity = Vector2.zero;
                    GotoLineByAutoCenter(index, true, Ease.OutBack);
                    autoCenterState = 0;
                }
            }
        }

        public void GoUp(float time, int index) {
            foreach (var rectTransform in _items) {
                if (int.Parse(rectTransform.name) > index) {
                    rectTransform.DOLocalMoveY(rectTransform.anchoredPosition.y + _itemSize.y + columnSpace / 2, time);
                }
            }
        }
    }
}