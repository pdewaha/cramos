using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using System.Linq;
using SharpLearning.Containers.Extensions;

namespace Cramos
{
    /// <summary>
    /// A high-performance generic registry optimized for microstructure metrics.
    /// Provides O(1) random access and pre-categorized buckets for O(N) iteration.
    /// This version uses fixed-size pre-allocated arrays for buckets to eliminate staging/reallocations.
    /// </summary>
    /// <typeparam name="T">The base type or interface of the items being stored.</typeparam>
    [JsonObject(MemberSerialization.OptIn)]
    public class IndexedRegistry<T> where T : class
    {
        [JsonProperty]
        // Internal storage for O(1) random access (includes gaps)
        private readonly T[] _slots;

        // Bucketed storage. Each bucket is pre-allocated to the maximum possible size (slotCapacity)
        // to avoid resizing or staging during the high-frequency "Put" phase.
        [JsonIgnore]
        private T[][] _buckets;

        // Tracks the current count of items in each bucket
        [JsonIgnore]
        private int[] _bucketCounts;

        [JsonProperty]
        private int _categoryCount;

        /// <summary>
        /// Initializes a new registry with a fixed capacity and a number of categories (buckets).
        /// </summary>
        /// <param name="slotCapacity">Total number of possible slots (e.g., 256 for MetricId).</param>
        /// <param name="categoryCount">Number of categories needed (e.g., count of Feed.TYPE enum).</param>
        public IndexedRegistry(int slotCapacity, int categoryCount)
        {
            _slots = new T[slotCapacity];

            this._categoryCount = categoryCount;
            resetBuckets();
        }

        /// <summary>
        /// Registers an item at a specific index for random access.
        /// </summary>
        public void Register(int index, T item)
        {
            if (index < 0 || index >= _slots.Length)
                throw new ArgumentOutOfRangeException(nameof(index));

            _slots[index] = item;
        }

        public void resetBuckets()
        {
            _buckets = new T[_categoryCount][];
            _bucketCounts = new int[_categoryCount];

            for (int i = 0; i < _categoryCount; i++)
            {
                // Pre-allocate buckets to max capacity so they never need to grow
                _buckets[i] = new T[_slots.Length];
            }

        }
        /// <summary>
        /// Clears all buckets. Use this before a reconfiguration phase (e.g., changing Feed types).
        /// </summary>
        public void ClearBuckets()
        {
            Array.Clear(_bucketCounts, 0, _bucketCounts.Length);
            for (int i = 0; i < _buckets.Length; i++)
            {
                Array.Clear(_buckets[i], 0, _buckets[i].Length);
            }
        }

        /// <summary>
        /// Directly assigns an item to a specific bucket ID. 
        /// No "Build" or "Bake" phase is required after this call.
        /// </summary>
        public void PutInBucket(T item, int pBucketID)
        {
            if (pBucketID < 0 || pBucketID >= _buckets.Length)
                throw new ArgumentOutOfRangeException(nameof(pBucketID));

            if (item == null) return;

            // Check if already in this bucket (O(N) check, but N is small per bucket)
            int count = _bucketCounts[pBucketID];
            var bucket = _buckets[pBucketID];

            for (int i = 0; i < count; i++)
            {
                if (ReferenceEquals(bucket[i], item)) return;
            }

            // Add to bucket
            bucket[count] = item;
            _bucketCounts[pBucketID]++;
        }

        /// <summary>
        /// Fast random access to a specific slot.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Get(int index)
        {
            return _slots[index];
        }

        /// <summary>
        /// Returns a Span of items within a specific category bucket.
        /// The Span represents only the occupied portion of the pre-allocated array.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ReadOnlySpan<T> GetBucket(int categoryId)
        {
            return new ReadOnlySpan<T>(_buckets[categoryId], 0, _bucketCounts[categoryId]);
        }

        /// <summary>
        /// Slow operation: Filters and returns all active items from the slots.
        /// </summary>
        [JsonIgnore]
        public IEnumerable<T> ActiveItems => _slots.Where(x => x != null);
    }
}