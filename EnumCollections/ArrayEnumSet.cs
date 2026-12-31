using System;
using System.Collections;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace EnumCollections;

internal sealed class ArrayEnumSet<T> : ISet<T>, IReadOnlySet<T> where T : struct, Enum
{
    private static readonly T[] EnumValues = Enum.GetValues<T>().Distinct().ToArray();
    private static readonly FrozenDictionary<T, int> BitPosition;

    private readonly ulong[] _elements = new ulong[(EnumValues.Length + 63) >> 6];

    static ArrayEnumSet()
    {
        var bitPositionDictionary = new Dictionary<T, int>(EnumValues.Length);
        for (var i = 0; i < EnumValues.Length; i++)
            bitPositionDictionary.TryAdd(EnumValues[i], i);
        BitPosition = bitPositionDictionary.ToFrozenDictionary();
    }

    internal ArrayEnumSet(ReadOnlySpan<T> items)
    {
        foreach (var e in items)
            Add(e);
    }

    internal ArrayEnumSet(IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (other is ArrayEnumSet<T> otherSet)
        {
            Array.Copy(otherSet._elements, _elements, _elements.Length);
            return;
        }

        foreach (var e in other)
            Add(e);
    }

    public bool IsReadOnly =>
        false;

    public int Count
    {
        get
        {
            var count = 0;
            foreach (var bucket in _elements)
                count += BitOperations.PopCount(bucket);
            return count;
        }
    }

    public bool SetEquals(IEnumerable<T> other)
    {
        var otherSet = EnumSetFrom(other);
        for (var i = 0; i < _elements.Length; i++)
            if (_elements[i] != otherSet._elements[i]) return false;
        return true;
    }

    public bool Add(T item)
    {
        if (!BitPosition.TryGetValue(item, out var bit))
            throw new ArgumentOutOfRangeException(nameof(item), item, $"Value '{item}' is not a defined member of enum '{typeof(T).Name}'.");

        var bucket = bit >> 6;
        var previous = _elements[bucket];
        _elements[bucket] |= 1UL << bit;
        return _elements[bucket] != previous;
    }

    void ICollection<T>.Add(T item) =>
        Add(item);

    public bool Remove(T item)
    {
        if (!BitPosition.TryGetValue(item, out var bit)) return false;
        var bucket = bit >> 6;
        var previous = _elements[bucket];
        _elements[bucket] &= ~(1UL << bit);
        return _elements[bucket] != previous;
    }

    public bool Contains(T item) =>
        BitPosition.TryGetValue(item, out var bit) && (_elements[bit >> 6] & (1UL << bit)) != 0;

    public void SymmetricExceptWith(IEnumerable<T> other)
    {
        var otherSet = EnumSetFrom(other);
        for (var i = 0; i < _elements.Length; i++)
            _elements[i] ^= otherSet._elements[i];
    }

    public void ExceptWith(IEnumerable<T> other)
    {
        var otherSet = EnumSetFrom(other);
        for (var i = 0; i < _elements.Length; i++)
            _elements[i] &= ~otherSet._elements[i];
    }

    public void IntersectWith(IEnumerable<T> other)
    {
        var otherSet = EnumSetFrom(other);
        for (var i = 0; i < _elements.Length; i++)
            _elements[i] &= otherSet._elements[i];
    }

    public bool IsProperSubsetOf(IEnumerable<T> other) =>
        IsProperSubset(this, EnumSetFrom(other));

    public bool IsSubsetOf(IEnumerable<T> other) =>
        IsSubset(this, EnumSetFrom(other));

    public bool IsProperSupersetOf(IEnumerable<T> other) =>
        IsProperSubset(EnumSetFrom(other), this);

    public bool IsSupersetOf(IEnumerable<T> other) =>
        IsSubset(EnumSetFrom(other), this);

    public bool Overlaps(IEnumerable<T> other)
    {
        var otherSet = EnumSetFrom(other);
        for (var i = 0; i < _elements.Length; i++)
            if ((_elements[i] & otherSet._elements[i]) != 0) return true;
        return false;
    }

    public void UnionWith(IEnumerable<T> other)
    {
        var otherSet = EnumSetFrom(other);
        for (var i = 0; i < _elements.Length; i++)
            _elements[i] |= otherSet._elements[i];
    }

    public void Clear() =>
        Array.Clear(_elements, 0, _elements.Length);

    public void CopyTo(T[] array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(index);

        if (Count > array.Length - index)
            throw new ArgumentException("Not enough space in " + nameof(array));

        foreach (var e in this)
            array[index++] = e;
    }

    public IEnumerator<T> GetEnumerator() =>
        new Enumerator(this);

    IEnumerator IEnumerable.GetEnumerator() =>
        GetEnumerator();

    private sealed class Enumerator(ArrayEnumSet<T> enumSet) : IEnumerator<T>
    {
        private int _bucketIndex;
        private ulong _currentBucket = enumSet._elements.Length > 0 ? enumSet._elements[0] : 0;

        public bool MoveNext()
        {
            while (_currentBucket == 0)
            {
                if (++_bucketIndex >= enumSet._elements.Length)
                    return false;
                _currentBucket = enumSet._elements[_bucketIndex];
            }

            var bit = BitOperations.TrailingZeroCount(_currentBucket);
            _currentBucket &= _currentBucket - 1;
            Current = EnumValues[(_bucketIndex << 6) + bit];
            return true;
        }

        public void Reset()
        {
            _bucketIndex = 0;
            _currentBucket = enumSet._elements.Length > 0 ? enumSet._elements[0] : 0;
            Current = default;
        }

        public T Current { get; private set; }

        object IEnumerator.Current =>
            Current;

        public void Dispose() { }
    }

    private static bool IsSubset(ArrayEnumSet<T> a, ArrayEnumSet<T> b)
    {
        for (var i = 0; i < a._elements.Length; i++)
            if ((a._elements[i] & ~b._elements[i]) != 0)
                return false;
        return true;
    }

    private static bool IsProperSubset(ArrayEnumSet<T> a, ArrayEnumSet<T> b)
    {
        var hasDifference = false;
        for (var i = 0; i < a._elements.Length; i++)
        {
            var aVal = a._elements[i];
            var bVal = b._elements[i];
            if ((aVal & ~bVal) != 0)
                return false;
            if (aVal != bVal)
                hasDifference = true;
        }
        return hasDifference;
    }

    private static ArrayEnumSet<T> EnumSetFrom(IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return other as ArrayEnumSet<T> ?? new ArrayEnumSet<T>(other);
    }
}
