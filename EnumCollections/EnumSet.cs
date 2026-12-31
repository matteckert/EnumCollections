using System;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace EnumCollections;

public static class EnumSet
{
    public static EnumSet<T> Create<T>(ReadOnlySpan<T> items) where T : struct, Enum =>
        new(items);

    public static EnumSet<T> NoneOf<T>() where T : struct, Enum =>
        new();

    public static EnumSet<T> AllOf<T>() where T : struct, Enum =>
        EnumSet<T>.AllOf();

    public static EnumSet<T> ComplementOf<T>(EnumSet<T> set) where T : struct, Enum =>
        EnumSet<T>.ComplementOf(set);

    public static EnumSet<T> Of<T>(params ReadOnlySpan<T> items) where T : struct, Enum =>
        new(items);

    public static EnumSet<T> Of<T>(IEnumerable<T> items) where T : struct, Enum =>
        new(items);
}

internal interface IEnumBitmask<T> where T : struct, Enum
{
    ulong Scalar { get; }
    ulong[]? Buckets { get; }
}

[CollectionBuilder(typeof(EnumSet), nameof(EnumSet.Create))]
public class EnumSet<T> : ISet<T>, IReadOnlySet<T>, IEnumBitmask<T> where T : struct, Enum
{
    private ulong _scalar;
    private readonly ulong[]? _array;

    internal EnumSet(ulong scalar) =>
        _scalar = scalar;

    internal EnumSet(ulong[] array) =>
        _array = array;

    internal ulong Scalar => _scalar;
    internal ulong[]? Buckets => _array;

    ulong IEnumBitmask<T>.Scalar => _scalar;
    ulong[]? IEnumBitmask<T>.Buckets => _array;

    public EnumSet()
    {
        if (EnumMetadata<T>.IsLarge)
            _array = new ulong[EnumMetadata<T>.BucketCount];
    }

    public EnumSet(params ReadOnlySpan<T> items)
    {
        if (EnumMetadata<T>.IsLarge)
            _array = new ulong[EnumMetadata<T>.BucketCount];

        foreach (var e in items)
            Add(e);
    }

    public EnumSet(IEnumerable<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        if (EnumMetadata<T>.IsLarge)
        {
            _array = new ulong[EnumMetadata<T>.BucketCount];
            if (items is IEnumBitmask<T> otherMask)
            {
                Array.Copy(otherMask.Buckets!, _array, _array.Length);
                return;
            }
        }
        else if (items is IEnumBitmask<T> otherMask)
        {
            _scalar = otherMask.Scalar;
            return;
        }

        foreach (var e in items)
            Add(e);
    }

    public bool IsReadOnly =>
        false;

    public int Count
    {
        get
        {
            if (!EnumMetadata<T>.IsLarge)
                return BitOperations.PopCount(_scalar);

            var count = 0;
            foreach (var bucket in _array!)
                count += BitOperations.PopCount(bucket);
            return count;
        }
    }

    public bool Add(T item)
    {
        if (!EnumMetadata<T>.TryGetBitPosition(item, out var bit))
            throw new ArgumentOutOfRangeException(nameof(item), item, $"Value '{item}' is not a defined member of enum '{typeof(T).Name}'.");

        if (!EnumMetadata<T>.IsLarge)
        {
            var previous = _scalar;
            _scalar |= 1UL << bit;
            return _scalar != previous;
        }

        var bucket = bit >> 6;
        var prev = _array![bucket];
        _array[bucket] |= 1UL << bit;
        return _array[bucket] != prev;
    }

    void ICollection<T>.Add(T item) =>
        Add(item);

    public bool Remove(T item)
    {
        if (!EnumMetadata<T>.TryGetBitPosition(item, out var bit))
            return false;

        if (!EnumMetadata<T>.IsLarge)
        {
            var previous = _scalar;
            _scalar &= ~(1UL << bit);
            return _scalar != previous;
        }

        var bucket = bit >> 6;
        var prev = _array![bucket];
        _array[bucket] &= ~(1UL << bit);
        return _array[bucket] != prev;
    }

    public bool Contains(T item)
    {
        if (!EnumMetadata<T>.TryGetBitPosition(item, out var bit))
            return false;

        return !EnumMetadata<T>.IsLarge
            ? (_scalar & (1UL << bit)) != 0
            : (_array![bit >> 6] & (1UL << bit)) != 0;
    }

    public void Clear()
    {
        if (!EnumMetadata<T>.IsLarge)
            _scalar = 0;
        else
            Array.Clear(_array!, 0, _array!.Length);
    }

    public void CopyTo(T[] array, int arrayIndex)
    {
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);

        if (Count > array.Length - arrayIndex)
            throw new ArgumentException("Not enough space in " + nameof(array));

        foreach (var e in this)
            array[arrayIndex++] = e;
    }

    public bool SetEquals(IEnumerable<T> other)
    {
        var otherMask = BitmaskFrom(other);
        return BitmaskEquals(_scalar, _array, otherMask.Scalar, otherMask.Buckets);
    }

    public void UnionWith(IEnumerable<T> other)
    {
        var otherMask = BitmaskFrom(other);

        if (!EnumMetadata<T>.IsLarge)
        {
            _scalar |= otherMask.Scalar;
            return;
        }

        var otherArray = otherMask.Buckets!;
        for (var i = 0; i < _array!.Length; i++)
            _array[i] |= otherArray[i];
    }

    public void IntersectWith(IEnumerable<T> other)
    {
        var otherMask = BitmaskFrom(other);

        if (!EnumMetadata<T>.IsLarge)
        {
            _scalar &= otherMask.Scalar;
            return;
        }

        var otherArray = otherMask.Buckets!;
        for (var i = 0; i < _array!.Length; i++)
            _array[i] &= otherArray[i];
    }

    public void ExceptWith(IEnumerable<T> other)
    {
        var otherMask = BitmaskFrom(other);

        if (!EnumMetadata<T>.IsLarge)
        {
            _scalar &= ~otherMask.Scalar;
            return;
        }

        var otherArray = otherMask.Buckets!;
        for (var i = 0; i < _array!.Length; i++)
            _array[i] &= ~otherArray[i];
    }

    public void SymmetricExceptWith(IEnumerable<T> other)
    {
        var otherMask = BitmaskFrom(other);

        if (!EnumMetadata<T>.IsLarge)
        {
            _scalar ^= otherMask.Scalar;
            return;
        }

        var otherArray = otherMask.Buckets!;
        for (var i = 0; i < _array!.Length; i++)
            _array[i] ^= otherArray[i];
    }

    public bool Overlaps(IEnumerable<T> other)
    {
        var otherMask = BitmaskFrom(other);
        return BitmaskOverlaps(_scalar, _array, otherMask.Scalar, otherMask.Buckets);
    }

    public bool IsSubsetOf(IEnumerable<T> other)
    {
        var otherMask = BitmaskFrom(other);
        return BitmaskIsSubset(_scalar, _array, otherMask.Scalar, otherMask.Buckets);
    }

    public bool IsProperSubsetOf(IEnumerable<T> other)
    {
        var otherMask = BitmaskFrom(other);
        return BitmaskIsProperSubset(_scalar, _array, otherMask.Scalar, otherMask.Buckets);
    }

    public bool IsSupersetOf(IEnumerable<T> other)
    {
        var otherMask = BitmaskFrom(other);
        return BitmaskIsSubset(otherMask.Scalar, otherMask.Buckets, _scalar, _array);
    }

    public bool IsProperSupersetOf(IEnumerable<T> other)
    {
        var otherMask = BitmaskFrom(other);
        return BitmaskIsProperSubset(otherMask.Scalar, otherMask.Buckets, _scalar, _array);
    }

    public Enumerator GetEnumerator() =>
        new(this);

    IEnumerator<T> IEnumerable<T>.GetEnumerator() =>
        GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() =>
        GetEnumerator();

    public struct Enumerator : IEnumerator<T>
    {
        private readonly EnumSet<T>? _set;
        private ulong _currentMask;
        private int _bucketIndex;

        internal Enumerator(EnumSet<T> set)
        {
            _set = set;
            _bucketIndex = 0;
            _currentMask = set._array is { Length: > 0 } arr ? arr[0] : set._scalar;
            Current = default;
        }

        public T Current { get; private set; }

        readonly object IEnumerator.Current =>
            Current;

        public bool MoveNext()
        {
            if (!EnumMetadata<T>.IsLarge)
            {
                if (_currentMask == 0)
                    return false;

                var scalarBit = BitOperations.TrailingZeroCount(_currentMask);
                _currentMask &= _currentMask - 1;
                Current = EnumMetadata<T>.Values[scalarBit];
                return true;
            }

            var array = _set?._array;
            if (array is null)
                return false;

            while (_currentMask == 0)
            {
                var nextBucket = _bucketIndex + 1;
                if (nextBucket >= array.Length)
                    return false;
                _bucketIndex = nextBucket;
                _currentMask = array[nextBucket];
            }

            var bit = BitOperations.TrailingZeroCount(_currentMask);
            _currentMask &= _currentMask - 1;
            Current = EnumMetadata<T>.Values[(_bucketIndex << 6) + bit];
            return true;
        }

        public void Reset()
        {
            _bucketIndex = 0;
            _currentMask = _set is null
                ? 0
                : _set._array is { Length: > 0 } arr
                    ? arr[0]
                    : _set._scalar;
            Current = default;
        }

        public readonly void Dispose() { }
    }

    internal static bool BitmaskEquals(ulong aScalar, ulong[]? aArray, ulong bScalar, ulong[]? bArray)
    {
        if (!EnumMetadata<T>.IsLarge)
            return aScalar == bScalar;

        for (var i = 0; i < aArray!.Length; i++)
            if (aArray[i] != bArray![i])
                return false;
        return true;
    }

    internal static bool BitmaskOverlaps(ulong aScalar, ulong[]? aArray, ulong bScalar, ulong[]? bArray)
    {
        if (!EnumMetadata<T>.IsLarge)
            return (aScalar & bScalar) != 0;

        for (var i = 0; i < aArray!.Length; i++)
            if ((aArray[i] & bArray![i]) != 0)
                return true;
        return false;
    }

    internal static bool BitmaskIsSubset(ulong aScalar, ulong[]? aArray, ulong bScalar, ulong[]? bArray)
    {
        if (!EnumMetadata<T>.IsLarge)
            return (aScalar & ~bScalar) == 0;

        for (var i = 0; i < aArray!.Length; i++)
            if ((aArray[i] & ~bArray![i]) != 0)
                return false;
        return true;
    }

    internal static bool BitmaskIsProperSubset(ulong aScalar, ulong[]? aArray, ulong bScalar, ulong[]? bArray)
    {
        if (!EnumMetadata<T>.IsLarge)
            return (aScalar & ~bScalar) == 0 && aScalar != bScalar;

        var hasDifference = false;
        for (var i = 0; i < aArray!.Length; i++)
        {
            var aVal = aArray[i];
            var bVal = bArray![i];
            if ((aVal & ~bVal) != 0)
                return false;
            if (aVal != bVal)
                hasDifference = true;
        }
        return hasDifference;
    }

    internal static EnumSet<T> AllOf()
    {
        if (!EnumMetadata<T>.IsLarge)
            return new EnumSet<T>(EnumMetadata<T>.LastBucketMask);

        var array = new ulong[EnumMetadata<T>.BucketCount];
        var lastIndex = array.Length - 1;
        Array.Fill(array, ulong.MaxValue, 0, lastIndex);
        array[lastIndex] = EnumMetadata<T>.LastBucketMask;
        return new EnumSet<T>(array);
    }

    internal static EnumSet<T> ComplementOf(EnumSet<T> set)
    {
        ArgumentNullException.ThrowIfNull(set);

        if (!EnumMetadata<T>.IsLarge)
            return new EnumSet<T>(~set._scalar & EnumMetadata<T>.LastBucketMask);

        var source = set._array!;
        var array = new ulong[source.Length];
        var lastIndex = array.Length - 1;
        for (var i = 0; i < lastIndex; i++)
            array[i] = ~source[i];
        array[lastIndex] = ~source[lastIndex] & EnumMetadata<T>.LastBucketMask;
        return new EnumSet<T>(array);
    }

    internal static IEnumBitmask<T> BitmaskFrom(IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return other as IEnumBitmask<T> ?? new EnumSet<T>(other);
    }
}
