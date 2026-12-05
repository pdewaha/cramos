using System;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Cramos
{
    public class ScalableStructure<T> : IEnumerable<T>
    {
        private readonly long lotSize;
        private readonly int itemsPerRow;
        private readonly long rowsPerLot;
        public List<T[]> data;
        private long currentIndex;

        public ScalableStructure(int pItemsPerRow = 1)
        {
            this.lotSize = 1L << 16;
            this.itemsPerRow = pItemsPerRow;
            this.rowsPerLot = this.lotSize / pItemsPerRow;
            this.currentIndex = -1;
            this.data = new List<T[]> { new T[this.lotSize] };
        }

        public void Clear()
        {
            this.currentIndex = -1;
            this.data = new List<T[]> { new T[this.lotSize] };
        }

        /// <summary>
        /// Maps a logical index to its physical storage location (lotIndex, offsetInLot)
        /// accounting for row alignment boundaries.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private (int lotIndex, int offsetInLot) GetLotAndOffset(long logicalIndex)
        {
            long targetLot, offsetInLot;

            if (this.itemsPerRow == 1)
            {
                targetLot = Math.DivRem(logicalIndex, this.rowsPerLot, out offsetInLot);
                return ((int)targetLot, (int)offsetInLot);
            }

            long rowIndex = Math.DivRem(logicalIndex, this.itemsPerRow, out long offsetInRow);
            
            targetLot = Math.DivRem(rowIndex, this.rowsPerLot, out long rowInLot);
            offsetInLot = (rowInLot * this.itemsPerRow) + offsetInRow;

            return ((int)targetLot, (int)offsetInLot);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ref T Add()
        {
            this.currentIndex++;
            var (lotIdx, offsetInLot) = GetLotAndOffset(this.currentIndex);

            if ((int)lotIdx >= this.data.Count)
                this.data.Add(new T[this.lotSize]);

            return ref this.data[(int)lotIdx][offsetInLot];
        }

        public long Count => this.currentIndex + 1;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ref T get(long pPointer)
        {
            var (lotIndex, offsetInLot) = GetLotAndOffset(pPointer);
            return ref this.data[lotIndex][offsetInLot];
        }

        public ref T top => ref get(this.currentIndex);
        public ref T this[long index] => ref this.get(index);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ArraySegment<T> GetSegment(long startIndex, int count)
        {
            var (lotIndex, offsetInLot) = GetLotAndOffset(startIndex);

            if (lotIndex >= this.data.Count)
                throw new ArgumentOutOfRangeException(nameof(startIndex));

            if (offsetInLot + count > this.lotSize)
                throw new ArgumentException($"Segment exceeds lot boundary. Offset: {offsetInLot}, Count: {count}, LotSize: {this.lotSize}");

            return new ArraySegment<T>(this.data[lotIndex], offsetInLot, count);
        }

        public bool pop()
        {
            if (this.currentIndex > 0)
            {
                this.currentIndex--;
                return true;
            }
            return false;
        }

        public ScalableStructure<T> Clone()
        {
            var result = new ScalableStructure<T>(this.itemsPerRow);
            for (long i = 0; i <= this.currentIndex; i++)
                result.Add() = this.get(i);
            return result;
        }

        /// <summary>
        /// Enumerate all items in the structure using yield (cache-friendly)
        /// </summary>
        public IEnumerator<T> GetEnumerator()
        {
            for (long i = 0; i <= this.currentIndex; i++)
                yield return this.get(i);
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <summary>
        /// Enumerate items within a row range (for batch processing)
        /// </summary>
        public IEnumerable<T> EnumerateRows(long startRowIndex, long endRowIndex)
        {
            long startIdx = startRowIndex * this.itemsPerRow;
            long endIdx = Math.Min((endRowIndex + 1) * this.itemsPerRow - 1, this.currentIndex);

            for (long i = startIdx; i <= endIdx; i++)
                yield return this.get(i);
        }

        /// <summary>
        /// Enumerate items in reverse order
        /// </summary>
        public IEnumerable<T> EnumerateReverse()
        {
            for (long i = this.currentIndex; i >= 0; i--)
                yield return this.get(i);
        }
    }
}