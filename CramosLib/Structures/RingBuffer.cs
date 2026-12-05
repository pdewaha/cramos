using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace Cramos
{
    public class RingBuffer<T> : IEnumerator<T>, IEnumerable<T>
    {
        private T[] _buffer;
        private int _mask;
        private int _capacity;

        // Monotonically increasing cursor for the next write position.
        // Using long avoids overflow issues for practically infinite time.
        private long _head;

        // Tracks how many items are currently valid.
        private int _count;

        // Enumerator state
        private int _enumeratorIndex;

        public RingBuffer(int pSize, List<T> pPayload = null)
        {
            Initialize(pSize);

            if (pPayload != null)
            {
                foreach (var item in pPayload)
                {
                    Add(item);
                }
            }
        }

        private void Initialize(int size)
        {
            // Enforce power of two for performance
            _capacity = NextPowerOfTwo(size);
            _mask = _capacity - 1;
            _buffer = new T[_capacity];
            _head = 0;
            _count = 0;
            _enumeratorIndex = -1;
        }

        public virtual void Clear()
        {
            // We just reset pointers. No need to reallocate/nullify array 
            // unless strict GC cleanup is required, but for perf we keep memory.
            _head = 0;
            _count = 0;
            Array.Clear(_buffer, 0, _buffer.Length); // Optional: Clear references for GC
            _enumeratorIndex = -1;
        }

        public void adjustSize(int pDepth)
        {
            if (pDepth <= 0) return;

            // Reallocating to resize. 
            // We must preserve the existing data ordering.

            // 1. Capture current data ordered from Oldest to Newest
            var snapshot = new List<T>(this.Count());
            for (int i = this.Count() - 1; i >= 0; i--)
            {
                snapshot.Add(this[i]);
            }

            // 2. Re-init with new size
            Initialize(pDepth);

            // 3. Re-fill
            foreach (var item in snapshot)
            {
                Add(item);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Count()
        {
            return _count;
        }

        /// <summary>
        /// Returns the most recently added item (the head of the buffer).
        /// Equivalent to accessing this[0].
        /// </summary>
        [JsonIgnore]
        public T Head
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => this[0];
        }

        // IEnumerator Implementation
        [JsonIgnore]
        public T Current
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => this[_enumeratorIndex];
        }

        [JsonIgnore]
        object IEnumerator.Current => this.Current;

        /// <summary>
        /// Access items relative to the newest.
        /// [0] = Newest
        /// [1] = Previous
        /// </summary>
        public T this[int i]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                // Safety check handled by mask/count logic usually, but bounds check is good
                if (i < 0 || i >= _count) return default;

                // Calculate physical index: 
                // (_head - 1) is the last written index.
                // Subtract i to go back in history.
                // Mask handles wrapping (replacing modulo).
                return _buffer[(_head - 1 - i) & _mask];
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public virtual int? indexOf(int i)
        {
            // Maps the logical "lookback" index to the physical array index.
            if (i < 0) i = Math.Abs(i);
            if (i >= _count) return null;

            return (int)((_head - 1 - i) & _mask);
        }

        /// <summary>
        /// Returns a snapshot of the valid data as a List.
        /// Note: Unlike the original which exposed the internal structure, this returns a copy
        /// to maintain safety with the new Array backend.
        /// </summary>
        public List<T> getRawBuffer()
        {
            var list = new List<T>(_count);
            // Return items in chronological order (Oldest -> Newest)
            // matching standard list expectations
            for (int i = _count - 1; i >= 0; i--)
            {
                list.Add(this[i]);
            }
            return list;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T evaluate(int i)
        {
            return this[i];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public virtual void Add(T item)
        {
            // Write to the next slot masked
            _buffer[_head & _mask] = item;
            _head++;

            // Track count up to capacity
            if (_count < _capacity)
            {
                _count++;
            }
        }

        public T get(int pIndex)
        {
            return this[pIndex];
        }

        public IEnumerator<T> GetEnumerator()
        {
            return this;
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return this;
        }

        public bool MoveNext()
        {
            // Original logic iterated from 0 to Count-1.
            // Since Current calls this[index], this iterates Newest -> Oldest.
            _enumeratorIndex++;
            return _enumeratorIndex < _count;
        }

        public void Reset()
        {
            _enumeratorIndex = -1;
        }

        public void Dispose()
        {
            _enumeratorIndex = -1;
        }

        public virtual T getByID(long pID)
        {
            return default(T);
        }

        // Helper to find next power of two for efficient masking
        private static int NextPowerOfTwo(int n)
        {
            if (n <= 0) return 1;
            if ((n & (n - 1)) == 0) return n; // Already power of 2

            int v = n;
            v--;
            v |= v >> 1;
            v |= v >> 2;
            v |= v >> 4;
            v |= v >> 8;
            v |= v >> 16;
            v++;
            return v;
        }
    }
}
