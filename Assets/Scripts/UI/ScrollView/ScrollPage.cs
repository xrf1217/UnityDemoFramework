using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI.ScrollView
{
    public class ScrollPage : MonoBehaviour, IBeginDragHandler, IEndDragHandler, IDragHandler
    {
        ScrollRect _rect = null!;
        //Vector2 gridSize;
        //视口大小
        Vector2 _viewSize;
        //页面：0，1，2，3  索引从0开始
        //每页占的比列：0/3=0  1/3=0.333  2/3=0.6666 3/3=1
        //float[] pages = { 0f, 0.333f, 0.6666f, 1f };
        readonly List<float> _pages = new ();
        int _currentPageIndex;

        //滑动速度
        public float smooting = 4;

        //滑动生效距离
        public float workDistance = 15;

        //滑动的起始坐标
        float _targethorizontal;

        //是否拖拽结束
        bool _isDrag;

        bool _isStop = true;

        [HideInInspector]public bool clamp;

        [HideInInspector] public bool canDrag;


        /// <summary>
        /// 用于返回一个页码，-1说明page的数据为0
        /// </summary>
        public Action<int, int>? onPageChanged;

        float _startime;
        readonly float _delay = 0.1f;

        //开始拖动位置
        Vector2 _startPos;
        //结束拖动位置
        Vector2 _endPos;

        //grid个数
        int _pageCount;

        //当前显示的grid
        readonly Transform[] _gridArray = new Transform[2];

        private RectTransform _content = null!;
        private Transform _grid = null!;
        public delegate void OnItemRenders(int page, List<Transform> child);
        public Action? onPageDrag;
        public Action? onPageEndDrag;
        public OnItemRenders? OnItemRender;

        private bool _isInit;

        //child item数组
        readonly Dictionary<Transform, List<Transform>> _childDic = new ();

        float _perPageContentSizeX;

        //记录最后一次渲染的页数，为了防止重复onItemRender
        int _lastRenderPage;
        private int _maxGridChildCount;
        

        // Use this for initialization
        void Awake()
        {
            InitComponet();
        }

        private void InitComponet()
        {
            _rect = transform.GetComponent<ScrollRect>();
            Transform viewport = _rect.transform.GetChild(0).GetComponent<Transform>();
            _content = viewport.transform.GetChild(0).GetComponent<RectTransform>();
            _viewSize = transform.GetComponent<RectTransform>().sizeDelta;
            _grid = _content.transform.GetChild(0);
            _content.anchorMax = new Vector2(0, 1);
            _content.anchorMin = new Vector2(0, 1);
            _content.pivot = new Vector2(0, 1);
            RectTransform gridRect = (RectTransform)_grid;
            //gridSize = gridRect.sizeDelta;
            _perPageContentSizeX = gridRect.sizeDelta.x;
            gridRect.anchorMax = new Vector2(0, 1);
            gridRect.anchorMin = new Vector2(0, 1);
            gridRect.pivot = new Vector2(0, 1);
            //rect.horizontalNormalizedPosition = 0;
            //UpdatePages();      
            _startime = Time.time;
            _isInit = true;
        }

        void Update()
        {
            if (Time.time < _startime + _delay) return;
            //如果不判断。当在拖拽的时候要也会执行插值，所以会出现闪烁的效果
            //这里只要在拖动结束的时候。在进行插值
            if (!_isDrag && _pages.Count > 0)
            {
                _rect.horizontalNormalizedPosition = Mathf.Lerp(_rect.horizontalNormalizedPosition, _targethorizontal, Time.deltaTime * smooting);
            }
            if (!_isDrag && !_isStop)
            {
                if (Mathf.Abs(_rect.horizontalNormalizedPosition - _targethorizontal) < 0.01f)
                {                  
                    _isStop = true;
                    if (onPageEndDrag != null)
                        onPageEndDrag();
                }
            }
        }

        //设置大格子数量
        public int PageCount
        {
            set { this._pageCount = value; }
        }

        /// <summary>
        /// 初始化ScrollPage
        /// </summary>
        /// <param name="maxGridChildCount">每页能最大能显示的item个数</param>
        /// <param name="totalChildCount">item总数</param>
        /// <param name="initPage"></param>
        public void Init(int maxGridChildCount, int totalChildCount,int initPage = 0) {
            _currentPageIndex = initPage;
            if (!_isInit)
                InitComponet();
            // ResetVar();
            if (totalChildCount % maxGridChildCount != 0)
                _pageCount = totalChildCount / maxGridChildCount + 1;
            else
                _pageCount = totalChildCount / maxGridChildCount;

            this._maxGridChildCount = maxGridChildCount;

            //创建第一个grid元素
            if (_gridArray[0] == null)
            {
                _childDic[_grid] = GetChildByParent(_grid);
                _grid.localPosition = Vector3.zero;
                _gridArray[0] = _grid;
            }
            else 
            {
                for (int i = 0; i < _gridArray[0].childCount; i++)
                {
                    Transform child = _gridArray[0].GetChild(i);
                    child.name = i.ToString();
                }
                _grid.localPosition = Vector3.zero;
            }
            //创建第二个grid元素
            if (_pageCount > 1 )
            {
                if(_gridArray[1] == null)
                {
                    Transform t = Instantiate(_grid, _content, true);
                    t.localScale = Vector3.one;
                    t.localPosition = new Vector3(2000, 2000, 0);
                    _childDic[t] = GetChildByParent(t);
                    _gridArray[1] = t;
                }
            }
            else
            {
                if (_gridArray[1] != null)
                {
                    for (int i = 0; i < _gridArray[1].childCount; i++)
                    {
                        Transform child = _gridArray[1].GetChild(i);
                        child.gameObject.SetActive(false);
                    }
                }
            }
            float x = ((RectTransform)_grid).sizeDelta.x * _pageCount;
            float y = ((RectTransform)_grid).sizeDelta.y;
            _content.sizeDelta = new Vector2(x, y);
            UpdatePages();
            if (initPage > 0) {
                GotoPage(_currentPageIndex,false);
            }
            else {
                onPageChanged?.Invoke(_pages.Count, _currentPageIndex);
                OnItemRender?.Invoke(0, _childDic[_grid]);
            }
        }

        public void ResetVar() 
        {
            //------重置变量
            _currentPageIndex = 0;
            _rect.horizontalNormalizedPosition = 0;
            _targethorizontal = 0;
            _lastRenderPage = 0;
            _pages.Clear();
            //------- 
        }

        private List<Transform> GetChildByParent(Transform parent)
        {
            List<Transform> trans = new List<Transform>();
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                child.name = i.ToString();
                trans.Add(child);
            }
            return trans;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!canDrag)
                return;
            
            _isDrag = true;
            _isStop = false;
            _startPos = eventData.position;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_pageCount > 1)
            {
                _currentPageIndex = Mathf.FloorToInt(Mathf.Abs(_content.anchoredPosition.x) / _viewSize.x);
                Vector2 tmpPos = eventData.position;

                float dotValue = Vector2.Dot(Vector2.left, tmpPos - _startPos);
                if (Math.Abs(dotValue) != 0)  //排除刚点的时候会等于0 和 避免误操作
                {
                    if (dotValue > 0)
                    {
                        if (_currentPageIndex < _pageCount - 1)  //排除最后一个
                        {
                            SetRenderPage(_currentPageIndex);
                            _currentPageIndex = _currentPageIndex + 1;
                            SetRenderPage(_currentPageIndex);
                        }
                    }
                    else
                    {
                        SetRenderPage(_currentPageIndex);
                    }
                }
                if (onPageDrag != null)
                    onPageDrag();
                var direction = tmpPos - _startPos;
                //往右划
                if (direction.x > 0 && clamp && _currentPageIndex == 0)
                {
                    _rect.velocity = Vector2.zero;
                    _rect.horizontalNormalizedPosition = 0;
                }
                //往左划
                else if (direction.x < 0 && clamp && _currentPageIndex == _pages.Count - 1)
                {
                    _rect.velocity = Vector2.zero;
                    _rect.horizontalNormalizedPosition = 1;
                }
            }
        }

        //渲染页面
        void SetRenderPage(int renderPage)
        {
            float x = _perPageContentSizeX * (renderPage);
            Transform trans = _gridArray[renderPage % 2];
            trans.localPosition = new Vector2(x, 0);
            if (renderPage != _lastRenderPage)
            {
                for (int i = 0; i < _childDic[trans].Count; i++)
                {
                    _childDic[trans][i].name = (renderPage * this._maxGridChildCount + i).ToString();
                }
                OnItemRender?.Invoke(renderPage, _childDic[trans]);
                _lastRenderPage = renderPage;
            }
            else
            {
                OnItemRender?.Invoke(renderPage, _childDic[trans]);
                _lastRenderPage = renderPage;
            }
        }


        public void OnEndDrag(PointerEventData eventData)
        {
            _isDrag = false;
            _endPos = eventData.position;
            Vector2 vec = _endPos - _startPos;
            //生效距离
            if (Mathf.Abs(vec.x) < workDistance) return;
            //float dotValue = Vector2.Dot(Vector2.left, vec);
            //if (dotValue > 0)
            //{
            //    currentPageIndex += 1;
            //}
            //else
            //{
            //     currentPageIndex -= 1;
            //}
            if (_pages.Count == 0)
            {
                onPageChanged?.Invoke(0, 0);
                _targethorizontal = 1;
            }
            else 
            {
                _currentPageIndex = Mathf.Clamp(_currentPageIndex, 0, _pages.Count - 1);
                onPageChanged?.Invoke(_pages.Count, _currentPageIndex);
                _targethorizontal = _pages[_currentPageIndex];
                SetRenderPage(_currentPageIndex);
            }
        }

        void UpdatePages()
        {
            // 获取子对象的数量
            int count = _pageCount;
            if (_pages.Count != count)
            {
                if (count != 0)
                {
                    _pages.Clear();
                    for (int i = 0; i < count; i++)
                    {
                        float page = 0;
                        if (count != 1)
                            page = i / ((float)(count - 1));
                        _pages.Add(page);
                    }
                }
            }
        }

        /// <summary>
        /// 跳转页面
        /// </summary>
        /// <param name="page">序号从0开始</param>
        /// <param name="isTween">是否使用缓动</param>
        public void GotoPage(int page, bool isTween = true) 
        {
            _currentPageIndex = page;
            SetRenderPage(_currentPageIndex);
            onPageChanged?.Invoke(_pages.Count, _currentPageIndex);
            _targethorizontal = _pages[_currentPageIndex];
            if (!isTween) 
            {
                _rect.horizontalNormalizedPosition = _targethorizontal;
            }
        }
    }
}