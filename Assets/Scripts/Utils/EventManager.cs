using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Utils
{
    
    public static class RentedArray<T>
    {
        private static readonly Queue<T[]> _pool = new Queue<T[]>();

        public static RentedArrayHandle Rent(int size)
        {
            T[] array = _pool.Count > 0 ? _pool.Dequeue() : new T[size];
            return new RentedArrayHandle(array);
        }

        public struct RentedArrayHandle : IDisposable
        {
            public T[] Array;
            public RentedArrayHandle(T[] array) => Array = array;
            public void Dispose() => _pool.Enqueue(Array);
        }
    }
    public class EventManager
    {
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Init()
        {
            Instance._events.Clear();
            Instance._pendingEventDataDict.Clear();
        }

        public readonly static EventManager Instance = new();

        /// <summary>
        /// 粘连事件结构
        /// 保存最后一次事件数据：当一个粘性事件被触发（发布）时，系统会保存该事件的描述和数据（例如参数）。之后，新注册的监听者（订阅者）会立即收到最近一次触发的事件数据，而无需等待事件再次触发。
        ///类比现实场景：想象一个公告板，粘性事件就像在公告板上贴了一张“通知”（事件数据）。即使有人在通知贴出后才来看公告板，他们也能立即看到内容，而普通事件（非粘性）就像口头通知，只在发布时通知在线的人，错过了就没了。
        /// </summary>
        private struct StickyEventData
        {
            public readonly EventDesc EventDesc;

            public readonly object[] Args;

            public StickyEventData(EventDesc eventDesc, object[] args)
            {
                EventDesc = eventDesc;
                Args = args;
            }
        }

        private readonly Dictionary<string, StickyEventData> _pendingEventDataDict = new();


        /// <summary>
        /// 事件管理中心
        /// </summary>
        private Dictionary<string, List<OnEventHandler>> _events=new ();

        /// <summary>
        /// 委托管理容器
        /// </summary>
        /// <param name="eventDesc">事件名</param>
        /// <param name="data">数据</param>
        public delegate void OnEventHandler(EventDesc eventDesc, params object[] data);

        /// <summary>
        /// 添加监听(订阅):
        /// </summary>
        /// <param name="eventDesc">事件名</param>
        /// <param name="handler">句柄</param>
        public void AddListener(EventDesc eventDesc, OnEventHandler handler)
        {
            var handlers = GetHandlers(eventDesc);
            if (!handlers.Contains(handler))
            {
                handlers.Add(handler);
            }

            if (_pendingEventDataDict.TryGetValue(eventDesc.FullKey, out var stickyEvent))
            {
                DispatchEventInterval(stickyEvent.EventDesc, false, stickyEvent.Args);
            }
        }


        /// <summary>
        /// 取消监听（订阅）
        /// </summary>
        /// <param name="eventDesc">事件名</param>
        /// <param name="handler">句柄</param>
        public void RemoveListener(EventDesc eventDesc, OnEventHandler handler)
        {
            var handles = GetHandlers(eventDesc);
            if (handles.Contains(handler))
            {
                handles.Remove(handler);
            }
        }

        private List<OnEventHandler> GetHandlers(EventDesc eventDesc)
        {
            var key = eventDesc.FullKey;
            if (_events.TryGetValue(key, out var eventHandlers))
            {
                return eventHandlers;
            }

            var newHandels = new List<OnEventHandler>();
            _events[key] = newHandels;
            return newHandels;
        }

        public void DispatchEvent(EventDesc eventDesc, params object[] data)
        {
            //isSticky为true是把最近一次触发的粘连事件保存下来
            DispatchEventInterval(eventDesc, true, data);
        }

        private void DispatchEventInterval(EventDesc eventDesc, bool isSticky, params object[] data)
        {
            if (isSticky && eventDesc.Sticky)
                _pendingEventDataDict[eventDesc.FullKey] = new StickyEventData(eventDesc, data.ToArray());
            var handles = GetHandlers(eventDesc);
            if (handles.Count == 0) return;
            var index = 0;
            while (index < handles.Count)
            {
                handles[index].Invoke(eventDesc, data);
                index++;
            }
        }
    }

    public class EventDesc : IEqualityComparer<EventDesc>
    {
        public readonly string Key;

        public readonly string FullKey;


        /// <summary>
        /// 做数据绑定，将EventDesc和OnEventHandler封装在一起
        /// </summary>
        public struct EventRegistryDisposable : IDisposable
        {
            private readonly EventDesc _eventDesc;
            private readonly EventManager.OnEventHandler _eventHandler;
            private bool _disposed;

            public EventRegistryDisposable(EventDesc eventDesc, EventManager.OnEventHandler eventHandler)
            {
                _eventDesc = eventDesc;
                _eventHandler = eventHandler;
                _disposed = false;
            }

            void IDisposable.Dispose()
            {
                if (_disposed) return;
                _disposed = true;
                _eventDesc.Unregister(_eventHandler);
            }
        }

        /// <summary>
        /// 是否粘滞。粘滞消息将会在注册监听时发送一遍
        /// </summary>
        public readonly bool Sticky;

        public EventDesc(string key, bool isSticky = false)
        {
            Key = key;
            FullKey = GetType().FullName + key;
            Sticky = isSticky;
        }

        public EventRegistryDisposable Register(EventManager.OnEventHandler eventHandler)
        {
            EventManager.Instance.AddListener(this, eventHandler);
            return new EventRegistryDisposable(this, eventHandler);
        }

        public void Unregister(EventManager.OnEventHandler eventHandler)
        {
            EventManager.Instance.RemoveListener(this, eventHandler);
        }

        public void Broadcast(bool sticky = false)
        {
            EventManager.Instance.DispatchEvent(this, sticky);
        }

        public bool Equals(EventDesc x, EventDesc y)
        {
            if (x == null || y == null)
            {
                return false;
            }

            return x.FullKey == y.FullKey;
        }

        public int GetHashCode(EventDesc obj)
        {
            return obj.FullKey.GetHashCode();
        }
    }

    public class EventDesc<T1> : EventDesc
    {
        public EventDesc(string key, bool isSticky = false) : base(key, isSticky) { }

        public T1 GetArgs1(params object[] args) => (T1)args[0];

        public void Broadcast(T1 agr1)
        {
            using var args = RentedArray<object>.Rent(1);
            args.Array[0] = agr1;
            EventManager.Instance.DispatchEvent(this, args.Array);
        }
    }
    
    public class EventDesc<T1, T2> : EventDesc {
        public EventDesc(string key, bool sticky = false) : base(key, sticky) { }

        public T1 GetArg1(params object[] args) => (T1)args[0];
        public T2 GetArg2(params object[] args) => (T2)args[1];

        public void Broadcast(T1 arg1, T2 arg2) {
            using var args = RentedArray<object>.Rent(1);
            args.Array[0] = arg1;
            args.Array[1] = arg2;
            EventManager.Instance.DispatchEvent(this, args.Array);
        }
    }

    public class EventDesc<T1, T2, T3> : EventDesc {
        public EventDesc(string key, bool sticky = false) : base(key, sticky) { }

        public T1 GetArg1(params object[] args) => (T1)args[0];
        public T2 GetArg2(params object[] args) => (T2)args[1];
        public T3 GetArg3(params object[] args) => (T3)args[2];

        public void Broadcast(T1 arg1, T2 arg2, T3 arg3) {
            using var args = RentedArray<object>.Rent(1);
            args.Array[0] = arg1;
            args.Array[1] = arg2;
            args.Array[2] = arg3;
            EventManager.Instance.DispatchEvent(this, args.Array);
        }
    }

    public class EventDesc<T1, T2, T3, T4> : EventDesc {
        public EventDesc(string key, bool sticky = false) : base(key, sticky) { }

        public T1 GetArg1(params object[] args) => (T1)args[0];
        public T2 GetArg2(params object[] args) => (T2)args[1];
        public T3 GetArg3(params object[] args) => (T3)args[2];
        public T4 GetArg4(params object[] args) => (T4)args[3];

        public void Broadcast(T1 arg1, T2 arg2, T3 arg3, T4 arg4) {
            using var args = RentedArray<object>.Rent(1);
            args.Array[0] = arg1;
            args.Array[1] = arg2;
            args.Array[2] = arg3;
            args.Array[3] = arg4;
            EventManager.Instance.DispatchEvent(this, args.Array);
        }
    }
}