using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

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

    public static EnumSet<T> Range<T>(T from, T to) where T : struct, Enum =>
        EnumSet<T>.Range(from, to);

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
    private const int MaxStackAllocBuckets = 128;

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
        var bit = GetBitPositionOrThrow(item);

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

    public bool SetEquals(IEnumerable<T> other) =>
        BitmaskSetEquals(_scalar, _array, other);

    public void UnionWith(IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (ReferenceEquals(other, this))
            return;

        if (other is IEnumBitmask<T> otherMask)
        {
            if (!EnumMetadata<T>.IsLarge)
            {
                _scalar |= otherMask.Scalar;
                return;
            }

            var otherArray = otherMask.Buckets!;
            for (var i = 0; i < _array!.Length; i++)
                _array[i] |= otherArray[i];
            return;
        }

        if (TryGetSpan(other, out var span))
        {
            foreach (var item in span)
                Add(item);
        }
        else
        {
            foreach (var item in other)
                Add(item);
        }
    }

    public void IntersectWith(IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (ReferenceEquals(other, this) || IsBitmaskEmpty(_scalar, _array))
            return;

        if (other is IEnumBitmask<T> otherMask)
        {
            if (!EnumMetadata<T>.IsLarge)
            {
                _scalar &= otherMask.Scalar;
                return;
            }

            var otherArray = otherMask.Buckets!;
            for (var i = 0; i < _array!.Length; i++)
                _array[i] &= otherArray[i];
            return;
        }

        if (!EnumMetadata<T>.IsLarge)
        {
            _scalar &= AccumulateDefinedMask(other);
            return;
        }

        Span<ulong> scratch = EnumMetadata<T>.BucketCount <= MaxStackAllocBuckets
            ? stackalloc ulong[EnumMetadata<T>.BucketCount]
            : new ulong[EnumMetadata<T>.BucketCount];
        AccumulateDefinedMask(other, scratch);

        for (var i = 0; i < _array!.Length; i++)
            _array[i] &= scratch[i];
    }

    public void ExceptWith(IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (ReferenceEquals(other, this))
        {
            Clear();
            return;
        }

        if (other is IEnumBitmask<T> otherMask)
        {
            if (!EnumMetadata<T>.IsLarge)
            {
                _scalar &= ~otherMask.Scalar;
                return;
            }

            var otherArray = otherMask.Buckets!;
            for (var i = 0; i < _array!.Length; i++)
                _array[i] &= ~otherArray[i];
            return;
        }

        if (IsBitmaskEmpty(_scalar, _array))
            return;

        if (TryGetSpan(other, out var span))
        {
            foreach (var item in span)
                ClearIfDefined(item);
        }
        else
        {
            foreach (var item in other)
                ClearIfDefined(item);
        }
    }

    public void SymmetricExceptWith(IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (ReferenceEquals(other, this))
        {
            Clear();
            return;
        }

        if (other is IEnumBitmask<T> otherMask)
        {
            if (!EnumMetadata<T>.IsLarge)
            {
                _scalar ^= otherMask.Scalar;
                return;
            }

            var otherArray = otherMask.Buckets!;
            for (var i = 0; i < _array!.Length; i++)
                _array[i] ^= otherArray[i];
            return;
        }

        if (!EnumMetadata<T>.IsLarge)
        {
            _scalar ^= AccumulateValidatedMask(other);
            return;
        }

        Span<ulong> scratch = EnumMetadata<T>.BucketCount <= MaxStackAllocBuckets
            ? stackalloc ulong[EnumMetadata<T>.BucketCount]
            : new ulong[EnumMetadata<T>.BucketCount];
        AccumulateValidatedMask(other, scratch);

        for (var i = 0; i < _array!.Length; i++)
            _array[i] ^= scratch[i];
    }

    public bool Overlaps(IEnumerable<T> other) =>
        BitmaskOverlaps(_scalar, _array, other);

    public bool IsSubsetOf(IEnumerable<T> other) =>
        BitmaskIsSubsetOf(_scalar, _array, other);

    public bool IsProperSubsetOf(IEnumerable<T> other) =>
        BitmaskIsProperSubsetOf(_scalar, _array, other);

    public bool IsSupersetOf(IEnumerable<T> other) =>
        BitmaskIsSupersetOf(_scalar, _array, other);

    public bool IsProperSupersetOf(IEnumerable<T> other) =>
        BitmaskIsProperSupersetOf(_scalar, _array, other);

    public ReadOnlyEnumSet<T> AsReadOnly() =>
        new(this);

    public SmallEnumSet<T> ToSmallEnumSet() =>
        SmallEnumSet<T>.FromEnumSet(this);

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

    internal static bool BitmaskSetEquals(ulong scalar, ulong[]? array, IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (other is IEnumBitmask<T> otherMask)
            return BitmaskEquals(scalar, array, otherMask.Scalar, otherMask.Buckets);

        if (!EnumMetadata<T>.IsLarge)
            return TryMatchSubset(scalar, other, out var matched) && matched == scalar;

        Span<ulong> matchedBuckets = EnumMetadata<T>.BucketCount <= MaxStackAllocBuckets
            ? stackalloc ulong[EnumMetadata<T>.BucketCount]
            : new ulong[EnumMetadata<T>.BucketCount];

        return TryMatchSubset(array!, other, matchedBuckets) && BitmaskEquals(array!, matchedBuckets);
    }

    internal static bool BitmaskOverlaps(ulong scalar, ulong[]? array, IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (other is IEnumBitmask<T> otherMask)
            return BitmaskOverlaps(scalar, array, otherMask.Scalar, otherMask.Buckets);

        if (IsBitmaskEmpty(scalar, array))
            return false;

        if (TryGetSpan(other, out var span))
        {
            foreach (var item in span)
                if (ContainsItem(scalar, array, item))
                    return true;
            return false;
        }

        foreach (var item in other)
            if (ContainsItem(scalar, array, item))
                return true;
        return false;
    }

    internal static bool BitmaskIsSubsetOf(ulong scalar, ulong[]? array, IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (other is IEnumBitmask<T> otherMask)
            return BitmaskIsSubset(scalar, array, otherMask.Scalar, otherMask.Buckets);

        if (IsBitmaskEmpty(scalar, array))
            return true;

        if (!EnumMetadata<T>.IsLarge)
            return (scalar & ~AccumulateDefinedMask(other)) == 0;

        Span<ulong> scratch = EnumMetadata<T>.BucketCount <= MaxStackAllocBuckets
            ? stackalloc ulong[EnumMetadata<T>.BucketCount]
            : new ulong[EnumMetadata<T>.BucketCount];
        AccumulateDefinedMask(other, scratch);

        for (var i = 0; i < array!.Length; i++)
            if ((array[i] & ~scratch[i]) != 0)
                return false;
        return true;
    }

    internal static bool BitmaskIsProperSubsetOf(ulong scalar, ulong[]? array, IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (other is IEnumBitmask<T> otherMask)
            return BitmaskIsProperSubset(scalar, array, otherMask.Scalar, otherMask.Buckets);

        if (!EnumMetadata<T>.IsLarge)
        {
            var matched = 0UL;
            var hasUnfound = false;

            if (TryGetSpan(other, out var span))
            {
                foreach (var item in span)
                {
                    if (!EnumMetadata<T>.TryGetBitPosition(item, out var bit))
                    {
                        hasUnfound = true;
                        continue;
                    }

                    var mask = 1UL << bit;
                    if ((scalar & mask) != 0)
                        matched |= mask;
                    else
                        hasUnfound = true;
                }
            }
            else
            {
                foreach (var item in other)
                {
                    if (!EnumMetadata<T>.TryGetBitPosition(item, out var bit))
                    {
                        hasUnfound = true;
                        continue;
                    }

                    var mask = 1UL << bit;
                    if ((scalar & mask) != 0)
                        matched |= mask;
                    else
                        hasUnfound = true;
                }
            }

            return hasUnfound && matched == scalar;
        }

        Span<ulong> matchedBuckets = EnumMetadata<T>.BucketCount <= MaxStackAllocBuckets
            ? stackalloc ulong[EnumMetadata<T>.BucketCount]
            : new ulong[EnumMetadata<T>.BucketCount];
        var foundUnfound = false;

        if (TryGetSpan(other, out var largeSpan))
        {
            foreach (var item in largeSpan)
            {
                if (!EnumMetadata<T>.TryGetBitPosition(item, out var bit))
                {
                    foundUnfound = true;
                    continue;
                }

                var bucket = bit >> 6;
                var mask = 1UL << bit;
                if ((array![bucket] & mask) != 0)
                    matchedBuckets[bucket] |= mask;
                else
                    foundUnfound = true;
            }
        }
        else
        {
            foreach (var item in other)
            {
                if (!EnumMetadata<T>.TryGetBitPosition(item, out var bit))
                {
                    foundUnfound = true;
                    continue;
                }

                var bucket = bit >> 6;
                var mask = 1UL << bit;
                if ((array![bucket] & mask) != 0)
                    matchedBuckets[bucket] |= mask;
                else
                    foundUnfound = true;
            }
        }

        return foundUnfound && BitmaskEquals(array!, matchedBuckets);
    }

    internal static bool BitmaskIsSupersetOf(ulong scalar, ulong[]? array, IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (other is IEnumBitmask<T> otherMask)
            return BitmaskIsSubset(otherMask.Scalar, otherMask.Buckets, scalar, array);

        if (TryGetSpan(other, out var span))
        {
            foreach (var item in span)
                if (!ContainsItem(scalar, array, item))
                    return false;
            return true;
        }

        foreach (var item in other)
            if (!ContainsItem(scalar, array, item))
                return false;
        return true;
    }

    internal static bool BitmaskIsProperSupersetOf(ulong scalar, ulong[]? array, IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (other is IEnumBitmask<T> otherMask)
            return BitmaskIsProperSubset(otherMask.Scalar, otherMask.Buckets, scalar, array);

        if (IsBitmaskEmpty(scalar, array))
            return false;

        if (!EnumMetadata<T>.IsLarge)
            return TryMatchSubset(scalar, other, out var matched) && matched != scalar;

        Span<ulong> matchedBuckets = EnumMetadata<T>.BucketCount <= MaxStackAllocBuckets
            ? stackalloc ulong[EnumMetadata<T>.BucketCount]
            : new ulong[EnumMetadata<T>.BucketCount];

        return TryMatchSubset(array!, other, matchedBuckets) && !BitmaskEquals(array!, matchedBuckets);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ClearIfDefined(T item)
    {
        if (!EnumMetadata<T>.TryGetBitPosition(item, out var bit))
            return;

        if (!EnumMetadata<T>.IsLarge)
            _scalar &= ~(1UL << bit);
        else
            _array![bit >> 6] &= ~(1UL << bit);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int GetBitPositionOrThrow(T item)
    {
        if (!EnumMetadata<T>.TryGetBitPosition(item, out var bit))
            ThrowUndefinedEnumValue(item);
        return bit;
    }

    [DoesNotReturn]
    private static void ThrowUndefinedEnumValue(T item) =>
        throw new ArgumentOutOfRangeException(nameof(item), item, $"Value '{item}' is not a defined member of enum '{typeof(T).Name}'.");

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool TryGetSpan(IEnumerable<T> other, out ReadOnlySpan<T> span)
    {
        if (other is T[] array)
        {
            span = array;
            return true;
        }

        if (other is List<T> list)
        {
            span = CollectionsMarshal.AsSpan(list);
            return true;
        }

        span = default;
        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool ContainsItem(ulong scalar, ulong[]? array, T item)
    {
        if (!EnumMetadata<T>.TryGetBitPosition(item, out var bit))
            return false;

        return !EnumMetadata<T>.IsLarge
            ? (scalar & (1UL << bit)) != 0
            : (array![bit >> 6] & (1UL << bit)) != 0;
    }

    private static bool IsBitmaskEmpty(ulong scalar, ulong[]? array)
    {
        if (!EnumMetadata<T>.IsLarge)
            return scalar == 0;

        foreach (var bucket in array!)
            if (bucket != 0)
                return false;
        return true;
    }

    private static bool BitmaskEquals(ulong[] aArray, ReadOnlySpan<ulong> bSpan)
    {
        for (var i = 0; i < aArray.Length; i++)
            if (aArray[i] != bSpan[i])
                return false;
        return true;
    }

    private static ulong AccumulateDefinedMask(IEnumerable<T> other)
    {
        var mask = 0UL;
        if (TryGetSpan(other, out var span))
        {
            foreach (var item in span)
                if (EnumMetadata<T>.TryGetBitPosition(item, out var bit))
                    mask |= 1UL << bit;
        }
        else
        {
            foreach (var item in other)
                if (EnumMetadata<T>.TryGetBitPosition(item, out var bit))
                    mask |= 1UL << bit;
        }

        return mask;
    }

    private static void AccumulateDefinedMask(IEnumerable<T> other, Span<ulong> mask)
    {
        if (TryGetSpan(other, out var span))
        {
            foreach (var item in span)
                if (EnumMetadata<T>.TryGetBitPosition(item, out var bit))
                    mask[bit >> 6] |= 1UL << bit;
        }
        else
        {
            foreach (var item in other)
                if (EnumMetadata<T>.TryGetBitPosition(item, out var bit))
                    mask[bit >> 6] |= 1UL << bit;
        }
    }

    private static ulong AccumulateValidatedMask(IEnumerable<T> other)
    {
        var mask = 0UL;
        if (TryGetSpan(other, out var span))
        {
            foreach (var item in span)
                mask |= 1UL << GetBitPositionOrThrow(item);
        }
        else
        {
            foreach (var item in other)
                mask |= 1UL << GetBitPositionOrThrow(item);
        }

        return mask;
    }

    private static void AccumulateValidatedMask(IEnumerable<T> other, Span<ulong> mask)
    {
        if (TryGetSpan(other, out var span))
        {
            foreach (var item in span)
            {
                var bit = GetBitPositionOrThrow(item);
                mask[bit >> 6] |= 1UL << bit;
            }
        }
        else
        {
            foreach (var item in other)
            {
                var bit = GetBitPositionOrThrow(item);
                mask[bit >> 6] |= 1UL << bit;
            }
        }
    }

    private static bool TryMatchSubset(ulong scalar, IEnumerable<T> other, out ulong matched)
    {
        matched = 0UL;
        if (TryGetSpan(other, out var span))
        {
            foreach (var item in span)
            {
                if (!EnumMetadata<T>.TryGetBitPosition(item, out var bit))
                    return false;
                var mask = 1UL << bit;
                if ((scalar & mask) == 0)
                    return false;
                matched |= mask;
            }

            return true;
        }

        foreach (var item in other)
        {
            if (!EnumMetadata<T>.TryGetBitPosition(item, out var bit))
                return false;
            var mask = 1UL << bit;
            if ((scalar & mask) == 0)
                return false;
            matched |= mask;
        }

        return true;
    }

    private static bool TryMatchSubset(ulong[] array, IEnumerable<T> other, Span<ulong> matched)
    {
        if (TryGetSpan(other, out var span))
        {
            foreach (var item in span)
            {
                if (!EnumMetadata<T>.TryGetBitPosition(item, out var bit))
                    return false;
                var bucket = bit >> 6;
                var mask = 1UL << bit;
                if ((array[bucket] & mask) == 0)
                    return false;
                matched[bucket] |= mask;
            }

            return true;
        }

        foreach (var item in other)
        {
            if (!EnumMetadata<T>.TryGetBitPosition(item, out var bit))
                return false;
            var bucket = bit >> 6;
            var mask = 1UL << bit;
            if ((array[bucket] & mask) == 0)
                return false;
            matched[bucket] |= mask;
        }

        return true;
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

    internal static EnumSet<T> Range(T from, T to)
    {
        if (!EnumMetadata<T>.TryGetBitPosition(from, out var fromBit))
            throw new ArgumentOutOfRangeException(nameof(from), from, $"Value '{from}' is not a defined member of enum '{typeof(T).Name}'.");

        if (!EnumMetadata<T>.TryGetBitPosition(to, out var toBit))
            throw new ArgumentOutOfRangeException(nameof(to), to, $"Value '{to}' is not a defined member of enum '{typeof(T).Name}'.");

        if (fromBit > toBit)
            throw new ArgumentOutOfRangeException(nameof(from), from, $"Range start '{from}' cannot be greater than range end '{to}'.");

        if (!EnumMetadata<T>.IsLarge)
        {
            var count = toBit - fromBit + 1;
            var mask = (count == 64 ? ulong.MaxValue : (1UL << count) - 1) << fromBit;
            return new EnumSet<T>(mask);
        }

        var array = new ulong[EnumMetadata<T>.BucketCount];
        var startBucket = fromBit >> 6;
        var endBucket = toBit >> 6;
        var startOffset = fromBit & 63;
        var endOffset = toBit & 63;

        if (startBucket == endBucket)
        {
            var count = endOffset - startOffset + 1;
            array[startBucket] = (count == 64 ? ulong.MaxValue : (1UL << count) - 1) << startOffset;
        }
        else
        {
            array[startBucket] = ulong.MaxValue << startOffset;
            if (endBucket > startBucket + 1)
                Array.Fill(array, ulong.MaxValue, startBucket + 1, endBucket - startBucket - 1);
            array[endBucket] = endOffset == 63 ? ulong.MaxValue : (1UL << (endOffset + 1)) - 1;
        }

        return new EnumSet<T>(array);
    }
}
