using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace Cramos
{
    public class PreAllocatedRingBuffer<T> : IEnumerator<T>, IEnumerable<T> where T : class, new()
    {
        private T[] _buffer;
        private int _capacity;

        private long _head;
        private int _count;
        private int _enumeratorIndex;

        public PreAllocatedRingBuffer(int pSize, bool preAllocate = false)
        {
            _capacity = pSize;
            _buffer = new T[_capacity];
            _head = 0;
            _count = 0;
            _enumeratorIndex = -1;

            if (preAllocate)
            {
                for (int i = 0; i < _capacity; i++)
                {
                    _buffer[i] = new T();
                }
            }
        }

        /// <summary>
        /// Logic for Zero-Allocation recycling. 
        /// Returns the object at the next write position (the oldest item if buffer is full).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T GetNextForOverwrite()
        {
            return _buffer[_head % _capacity];
        }

        /// <summary>
        /// Moves the head forward. Call this AFTER you have reset the object 
        /// returned by GetNextForOverwrite.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Advance()
        {
            _head++;
            if (_count < _capacity) _count++;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Count() => _count;

        [JsonIgnore]
        public T Head
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => this[0];
        }

        public T this[int i]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if (i < 0 || i >= _count) return default;
                // Calculate position relative to head in the fixed buffer
                long index = (_head - 1 - i) % _capacity;
                if (index < 0) index += _capacity;
                return _buffer[index];
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public virtual void Add(T item)
        {
            _buffer[_head % _capacity] = item;
            _head++;
            if (_count < _capacity) _count++;
        }

        // IEnumerator/IEnumerable boilerplate...

        public T Get(int i) => this[i];

        [JsonIgnore]
        public T Current => this[_enumeratorIndex];
        object IEnumerator.Current => this.Current;
        public IEnumerator<T> GetEnumerator() => this;
        IEnumerator IEnumerable.GetEnumerator() => this;
        public bool MoveNext() { _enumeratorIndex++; return _enumeratorIndex < _count; }
        public void Reset() => _enumeratorIndex = -1;
        public void Dispose() => _enumeratorIndex = -1;
    }
}