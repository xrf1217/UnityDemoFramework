using System;
using System.Collections.Generic;
using UnityEngine;

namespace UI.ScrollView {
    public static class ScrollAdapterFactory {
        public static ScrollGridAdapter<T> Create<T>(ScrollGrid scrollGrid,
            Action<int, T> bindView, Func<Transform, T> createView) {
            return new ScrollGridAdapter<T>(scrollGrid, bindView, createView);
        }

        public static ScrollViewAdapter<T> Create<T>(ScrollView scrollGrid,
            Action<int, T> bindView, Func<Transform, T> createView, Func<int, Vector2> sizeFunc = null) {
            return new ScrollViewAdapter<T>(scrollGrid, bindView, createView, sizeFunc);
        }
    }

    public interface IScrollAdapter {
        public void SetCount(int count, bool updateLayout);
    }

    public class ScrollGridAdapter<T> : IScrollAdapter {
        private readonly Dictionary<Transform, T> _views = new Dictionary<Transform, T>();
        private readonly Func<Transform, T> _createView;
        private readonly Action<int, T> _bindView;
        private readonly ScrollGrid _scrollGrid;

        public IReadOnlyDictionary<Transform, T> Views => _views;

        public ScrollGridAdapter(ScrollGrid scrollGrid, Action<int, T> bindView, Func<Transform, T> createView) {
            _createView = createView;
            _bindView = bindView;
            _scrollGrid = scrollGrid;
            _scrollGrid.OnItemRender = OnItemRender;
        }

        public int Column { get; set; } = 1;

        public void SetCount(int count, bool updateLayout = true) {
            _scrollGrid.Init(Column, count);
        }

        private void OnItemRender(int x, int y, int index, Transform transform) {
            if (!_views.TryGetValue(transform, out var view)) {
                view = _createView(transform);
                _views[transform] = view;
            }

            _bindView(index, view);
        }
    }

    public class ScrollViewAdapter<T> : IScrollAdapter {
        private readonly Dictionary<Transform, T> _views = new Dictionary<Transform, T>();
        private readonly Func<Transform, T> _createView;
        private readonly Action<int, T> _bindView;
        private readonly ScrollView _scrollView;
        private int _count;

        public IReadOnlyDictionary<Transform, T> Views => _views;
        
        public ScrollViewAdapter(ScrollView scrollView, Action<int, T> bindView, Func<Transform, T> createView,
            Func<int, Vector2> sizeFunc) {
            _createView = createView;
            _bindView = bindView;
            _scrollView = scrollView;
            _scrollView.SetUpdateFunc(OnItemRender);
            _scrollView.SetItemSizeFunc(sizeFunc);
            _scrollView.SetItemCountFunc(() => _count);
        }

        public void SetCount(int count, bool updateLayout = true) {
            _count = count;
            _scrollView.UpdateData(false, -1, true);
        }

        private void OnItemRender(int index, Transform transform) {
            if (!_views.TryGetValue(transform, out var view)) {
                view = _createView(transform);
                _views[transform] = view;
            }

            _bindView(index, view);
        }
    }
}