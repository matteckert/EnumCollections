using System;
using System.Collections;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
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

internal static class EnumMetadata<T> where T : struct, Enum
{
    internal static readonly T[] Values = Enum.GetValues<T>().Distinct().ToArray();
    internal static readonly FrozenDictionary<T, int> BitPosition;
    internal static readonly bool IsLarge = Values.Length > 64;
    internal static readonly int BucketCount = (Values.Length + 63) >> 6;
    internal static readonly ulong LastBucketMask;

    static EnumMetadata()
    {
        var bitPositionDictionary = new Dictionary<T, int>(Values.Length);
        for (var i = 0; i < Values.Length; i++)
            bitPositionDictionary.TryAdd(Values[i], i);
        BitPosition = bitPositionDictionary.ToFrozenDictionary();

        if (Values.Length == 0)
        {
            LastBucketMask = 0UL;
        }
        else
        {
            var rem = Values.Length & 63;
            LastBucketMask = rem == 0 ? ulong.MaxValue : (1UL << rem) - 1;
        }
    }
}

[CollectionBuilder(typeof(EnumSet), nameof(EnumSet.Create))]
public class EnumSet<T> : ISet<T>, IReadOnlySet<T> where T : struct, Enum
{
    private ulong _scalar;
    private readonly ulong[]? _array;

    private EnumSet(ulong scalar) =>
        _scalar = scalar;

    private EnumSet(ulong[] array) =>
        _array = array;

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
            if (items is EnumSet<T> otherSet)
            {
                Array.Copy(otherSet._array!, _array, _array.Length);
                return;
            }
        }
        else if (items is EnumSet<T> otherSet)
        {
            _scalar = otherSet._scalar;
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
        if (!EnumMetadata<T>.BitPosition.TryGetValue(item, out var bit))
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
        if (!EnumMetadata<T>.BitPosition.TryGetValue(item, out var bit))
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
        if (!EnumMetadata<T>.BitPosition.TryGetValue(item, out var bit))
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
        var otherSet = EnumSetFrom(other);

        if (!EnumMetadata<T>.IsLarge)
            return _scalar == otherSet._scalar;

        for (var i = 0; i < _array!.Length; i++)
            if (_array[i] != otherSet._array![i])
                return false;
        return true;
    }

    public void UnionWith(IEnumerable<T> other)
    {
        var otherSet = EnumSetFrom(other);

        if (!EnumMetadata<T>.IsLarge)
        {
            _scalar |= otherSet._scalar;
            return;
        }

        for (var i = 0; i < _array!.Length; i++)
            _array[i] |= otherSet._array![i];
    }

    public void IntersectWith(IEnumerable<T> other)
    {
        var otherSet = EnumSetFrom(other);

        if (!EnumMetadata<T>.IsLarge)
        {
            _scalar &= otherSet._scalar;
            return;
        }

        for (var i = 0; i < _array!.Length; i++)
            _array[i] &= otherSet._array![i];
    }

    public void ExceptWith(IEnumerable<T> other)
    {
        var otherSet = EnumSetFrom(other);

        if (!EnumMetadata<T>.IsLarge)
        {
            _scalar &= ~otherSet._scalar;
            return;
        }

        for (var i = 0; i < _array!.Length; i++)
            _array[i] &= ~otherSet._array![i];
    }

    public void SymmetricExceptWith(IEnumerable<T> other)
    {
        var otherSet = EnumSetFrom(other);

        if (!EnumMetadata<T>.IsLarge)
        {
            _scalar ^= otherSet._scalar;
            return;
        }

        for (var i = 0; i < _array!.Length; i++)
            _array[i] ^= otherSet._array![i];
    }

    public bool Overlaps(IEnumerable<T> other)
    {
        var otherSet = EnumSetFrom(other);

        if (!EnumMetadata<T>.IsLarge)
            return (_scalar & otherSet._scalar) != 0;

        for (var i = 0; i < _array!.Length; i++)
            if ((_array[i] & otherSet._array![i]) != 0)
                return true;
        return false;
    }

    public bool IsSubsetOf(IEnumerable<T> other) =>
        IsSubset(this, EnumSetFrom(other));

    public bool IsProperSubsetOf(IEnumerable<T> other) =>
        IsProperSubset(this, EnumSetFrom(other));

    public bool IsSupersetOf(IEnumerable<T> other) =>
        IsSubset(EnumSetFrom(other), this);

    public bool IsProperSupersetOf(IEnumerable<T> other) =>
        IsProperSubset(EnumSetFrom(other), this);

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

    private static bool IsSubset(EnumSet<T> a, EnumSet<T> b)
    {
        if (!EnumMetadata<T>.IsLarge)
            return (a._scalar & ~b._scalar) == 0;

        for (var i = 0; i < a._array!.Length; i++)
            if ((a._array[i] & ~b._array![i]) != 0)
                return false;
        return true;
    }

    private static bool IsProperSubset(EnumSet<T> a, EnumSet<T> b)
    {
        if (!EnumMetadata<T>.IsLarge)
            return (a._scalar & ~b._scalar) == 0 && a._scalar != b._scalar;

        var hasDifference = false;
        for (var i = 0; i < a._array!.Length; i++)
        {
            var aVal = a._array[i];
            var bVal = b._array![i];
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

    private static EnumSet<T> EnumSetFrom(IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return other as EnumSet<T> ?? new EnumSet<T>(other);
    }
}
