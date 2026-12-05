using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;


namespace Cramos
{
    /// <inheritdoc/>
    /// <summary>
    /// High-performance Parallel Circular Buffer (Structure of Arrays).
    /// Separates timestamps from measurements to optimize CPU cache hits during calculations.
    /// </summary>

        /// <inheritdoc/>
        /// <summary>
        /// High-performance Parallel Circular Buffer (Structure of Arrays).
        /// Separates timestamps from measurements to optimize CPU cache hits during calculations.
        /// </summary>
        [JsonConverter(typeof(FastParallelBufferConverter))]
        public class FastParallelBuffer
        {
            private readonly long[] _timestamps;
            private readonly double[] _values;
            private readonly int _capacity;

            private int _start;
            private int _end;
            private int _size;

            public FastParallelBuffer(int capacity)
            {
                if (capacity < 1) throw new ArgumentException("Capacity must be > 0");
                _capacity = capacity;
                _timestamps = new long[capacity];
                _values = new double[capacity];
                _size = 0;
                _start = 0;
                _end = 0;
            }

            /// <summary>
            /// Internal constructor used for high-speed JSON reconstruction.
            /// </summary>
            internal FastParallelBuffer(int capacity, long[] ts, double[] val)
            {
                _capacity = capacity;
                _timestamps = new long[capacity];
                _values = new double[capacity];

                if (ts != null && val != null)
                {
                    int count = Math.Min(ts.Length, capacity);
                    Array.Copy(ts, _timestamps, count);
                    Array.Copy(val, _values, count);
                    _size = count;
                    _start = 0;
                    _end = (_size == _capacity) ? 0 : _size;
                }
            }

            [JsonIgnore]
            public int Size => _size;
            [JsonIgnore]
            public int Count => _size;
            [JsonIgnore]
            public int Capacity => _capacity;

        
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public (long ts, double val) Last()
            {
                if (_size == 0)
                    return (0, double.NaN);
                int idx = _start + (_size - 1);
                if (idx >= _capacity) idx -= _capacity;
                return (_timestamps[idx], _values[idx]);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Push(long ts, double val)
            {
                _timestamps[_end] = ts;
                _values[_end] = val;

                if (_size == _capacity)
                {
                    if (++_start == _capacity) _start = 0;
                    _end = _start;
                }
                else
                {
                    if (++_end == _capacity) _end = 0;
                    _size++;
                }
            }

            /// <summary>
            /// Returns the most recent value by index (0 = latest).
            /// </summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public double LatestValue(int index = 0)
            {
                if (index < 0 || index >= _size) return double.NaN;
                int logicalIndex = _size - 1 - index;
                int idx = _start + logicalIndex;
                if (idx >= _capacity) idx -= _capacity;
                return _values[idx];
            }

            /// <summary>
            /// A result container for parallel segments to avoid heap allocation.
            /// </summary>
            public struct ParallelSegments
            {
                public ArraySegment<long> Timestamps1;
                public ArraySegment<long> Timestamps2;
                public ArraySegment<double> Values1;
                public ArraySegment<double> Values2;
                public int Count; // Total logical items found
            }

            /// <summary>
            /// Retrieves segments for the last X items in the buffer.
            /// Useful for rolling windows (e.g. "Last 100 trades").
            /// </summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public ParallelSegments GetAmountOfItems(int pHowMany)
            {
                if (_size == 0 || pHowMany <= 0) return new ParallelSegments();

                int count = Math.Min(pHowMany, _size);
                int logicalStartIndex = _size - count;

                return InternalGetSegments(logicalStartIndex, count);
            }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (long ts, double val) GetSampleAtLogicalIndex(int logicalIndex)
        {
            if (logicalIndex < 0 || logicalIndex >= _size) return (0, 0);
            int idx = _start + logicalIndex;
            if (idx >= _capacity) idx -= _capacity;
            return (_timestamps[idx], _values[idx]);
        }

        /// <summary>
        /// Finds all data points where Timestamp >= pLimitTimestamp.
        /// Uses Binary Search for O(log N) lookup.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public ParallelSegments GetSegmentsSince(long pLimitTimestamp)
            {
                if (_size == 0) return new ParallelSegments();

                // 1. Binary search to find the first index >= pLimitTimestamp
                int logicalStartIndex = FindFirstIndexSince(pLimitTimestamp);

                if (logicalStartIndex == -1) return new ParallelSegments(); // No data matches

                int count = _size - logicalStartIndex;
                return InternalGetSegments(logicalStartIndex, count);
            }

            /// <summary>
            /// Shared logic to resolve physical segments from logical indices.
            /// </summary>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private ParallelSegments InternalGetSegments(int logicalStartIndex, int count)
            {
                var result = new ParallelSegments();
                if (count <= 0) return result;

                result.Count = count;

                // Physical index of the logical start
                int actualStart = _start + logicalStartIndex;
                if (actualStart >= _capacity) actualStart -= _capacity;

                // Physical index of the logical end
                int logicalEndIndex = logicalStartIndex + count - 1;
                int actualEnd = _start + logicalEndIndex;
                if (actualEnd >= _capacity) actualEnd -= _capacity;

                if (actualStart <= actualEnd)
                {
                    // Case 1: The requested range is physically contiguous
                    result.Timestamps1 = new ArraySegment<long>(_timestamps, actualStart, count);
                    result.Values1 = new ArraySegment<double>(_values, actualStart, count);
                }
                else
                {
                    // Case 2: The requested range wraps around the end of the buffer
                    int firstPartLen = _capacity - actualStart;
                    result.Timestamps1 = new ArraySegment<long>(_timestamps, actualStart, firstPartLen);
                    result.Values1 = new ArraySegment<double>(_values, actualStart, firstPartLen);

                    int secondPartLen = count - firstPartLen;
                    result.Timestamps2 = new ArraySegment<long>(_timestamps, 0, secondPartLen);
                    result.Values2 = new ArraySegment<double>(_values, 0, secondPartLen);
                }

                return result;
            }

            /// <summary>
            /// Internal Binary Search over circular logical indices.
            /// </summary>
            public int FindFirstIndexSince(long targetTs)
            {
                int low = 0;
                int high = _size - 1;
                int result = -1;

                while (low <= high)
                {
                    int mid = low + (high - low) / 2;

                    // Resolve mid to actual array index
                    int actualMid = _start + mid;
                    if (actualMid >= _capacity) actualMid -= _capacity;

                    if (_timestamps[actualMid] >= targetTs)
                    {
                        result = mid;
                        high = mid - 1; // Look for earlier matches
                    }
                    else
                    {
                        low = mid + 1;
                    }
                }
                return result;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public (long ts, double val) Oldest()
            {
                if (_size == 0)
                    return (0, double.NaN);
                return (_timestamps[_start], _values[_start]);
            }

            public void Clear()
            {
                _start = 0;
                _end = 0;
                _size = 0;
                Array.Clear(_timestamps, 0, _capacity);
                Array.Clear(_values, 0, _capacity);
            }

            /// <summary>
            /// Exports parallel arrays in logical order.
            /// </summary>
            public (long[] ts, double[] val) ToArrays()
            {
                long[] ts = new long[_size];
                double[] val = new double[_size];

                if (_size == 0) return (ts, val);

                var segments = InternalGetSegments(0, _size);

                if (segments.Timestamps1.Array != null && segments.Timestamps1.Count > 0)
                {
                    Array.Copy(segments.Timestamps1.Array, segments.Timestamps1.Offset, ts, 0, segments.Timestamps1.Count);
                    Array.Copy(segments.Values1.Array, segments.Values1.Offset, val, 0, segments.Values1.Count);
                }

                if (segments.Timestamps2.Array != null && segments.Timestamps2.Count > 0)
                {
                    Array.Copy(segments.Timestamps2.Array, segments.Timestamps2.Offset, ts, segments.Timestamps1.Count, segments.Timestamps2.Count);
                    Array.Copy(segments.Values2.Array, segments.Values2.Offset, val, segments.Values1.Count, segments.Values2.Count);
                }

                return (ts, val);
            }
        }

        /// <summary>
        /// Custom converter for FastParallelBuffer to handle private fields and circular logic.
        /// </summary>
        public class FastParallelBufferConverter : JsonConverter
        {
            public override bool CanConvert(Type objectType) => objectType == typeof(FastParallelBuffer);

            public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
            {
                var buffer = (FastParallelBuffer)value;
                var data = buffer.ToArrays();

                writer.WriteStartObject();
                writer.WritePropertyName("Capacity");
                writer.WriteValue(buffer.Capacity);
                writer.WritePropertyName("Timestamps");
                serializer.Serialize(writer, data.ts);
                writer.WritePropertyName("Values");
                serializer.Serialize(writer, data.val);
                writer.WriteEndObject();
            }

            public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
            {
                if (reader.TokenType == JsonToken.Null) return null;

                // Loading into JObject to access properties by name
                JObject jo = JObject.Load(reader);

                // Using null-safe lookups to prevent crashes on missing properties
                int capacity = jo.GetValue("Capacity", StringComparison.OrdinalIgnoreCase)?.Value<int>() ?? 0;
                if (capacity <= 0) return null;

                long[] ts = jo.GetValue("Timestamps", StringComparison.OrdinalIgnoreCase)?.ToObject<long[]>(serializer);
                double[] val = jo.GetValue("Values", StringComparison.OrdinalIgnoreCase)?.ToObject<double[]>(serializer);

                // Using the optimized internal constructor to avoid O(N) Push overhead
                return new FastParallelBuffer(capacity, ts, val);
            }
        }
    }
