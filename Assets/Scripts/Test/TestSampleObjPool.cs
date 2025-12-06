using System;
using System.Collections.Generic;

namespace Test
{
    public class TestSampleObjPool<T>
    {
        private Stack<T> _pool;
        private readonly Func<T> _ctor;
        private readonly Action<T> _recycle;
        private int _size;
        private int _usedCount;
        public TestSampleObjPool(int maxSize=5,Func<T> ctor=null,Action<T>recycle=null)
        {
            _size = maxSize;
            _ctor = ctor;
            _recycle = recycle;
            _pool = new Stack<T>(_size);
            _usedCount = 0;
        }

        public void Rececle(T item)
        {
            if (_recycle != null)
            {
                _recycle.Invoke(item);
            }
            _pool.Push(item);
            _usedCount--;
            
        }

        public T Get()
        {
            T item;
            if (_pool.Count == 0)
            {
                if (_ctor == null)
                {
                    item = Activator.CreateInstance<T>();
                }
                else
                {
                    item = _ctor();
                }
            }
            else
            {
                item = _pool.Peek();
                _pool.Pop();
            }

            _usedCount++;
            return item;
        }

        public override string ToString()
        {
            return base.ToString();
            
        }
    }
}