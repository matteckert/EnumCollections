using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace EnumCollections;

/// <summary>
/// Provides static factory methods for creating <see cref="EnumSet{T}"/> instances.
/// </summary>
public static class EnumSet
{
    /// <summary>
    /// Creates an <see cref="EnumSet{T}"/> from a span of enum values. Supports C# collection expressions.
    /// </summary>
    /// <typeparam name="T">The enum type of elements in the set.</typeparam>
    /// <param name="items">The enum values to include in the set.</param>
    /// <returns>A new <see cref="EnumSet{T}"/> containing the specified elements.</returns>
    /// <exception cref="ArgumentOutOfRangeException">An element in <paramref name="items"/> is not a defined member of <typeparamref name="T"/>.</exception>
    public static EnumSet<T> Create<T>(ReadOnlySpan<T> items) where T : struct, Enum =>
        new(items);

    /// <summary>
    /// Creates an empty <see cref="EnumSet{T}"/>.
    /// </summary>
    /// <typeparam name="T">The enum type of elements in the set.</typeparam>
    /// <returns>A new empty <see cref="EnumSet{T}"/>.</returns>
    public static EnumSet<T> NoneOf<T>() where T : struct, Enum =>
        new();

    /// <summary>
    /// Creates an <see cref="EnumSet{T}"/> containing all defined values of <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The enum type of elements in the set.</typeparam>
    /// <returns>A new <see cref="EnumSet{T}"/> containing every distinct defined member of <typeparamref name="T"/>.</returns>
    public static EnumSet<T> AllOf<T>() where T : struct, Enum =>
        EnumSet<T>.AllOf();

    /// <summary>
    /// Creates an <see cref="EnumSet{T}"/> containing all defined values of <typeparamref name="T"/> that are not in <paramref name="set"/>.
    /// </summary>
    /// <typeparam name="T">The enum type of elements in the set.</typeparam>
    /// <param name="set">The set to complement.</param>
    /// <returns>A new <see cref="EnumSet{T}"/> containing the complement of <paramref name="set"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="set"/> is <see langword="null"/>.</exception>
    public static EnumSet<T> ComplementOf<T>(EnumSet<T> set) where T : struct, Enum =>
        EnumSet<T>.ComplementOf(set);

    /// <summary>
    /// Creates an <see cref="EnumSet{T}"/> containing all defined values of <typeparamref name="T"/> that are not in <paramref name="set"/>.
    /// </summary>
    /// <typeparam name="T">The enum type of elements in the set.</typeparam>
    /// <param name="set">The read-only set to complement.</param>
    /// <returns>A new <see cref="EnumSet{T}"/> containing the complement of <paramref name="set"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="set"/> is <see langword="null"/>.</exception>
    public static EnumSet<T> ComplementOf<T>(ReadOnlyEnumSet<T> set) where T : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(set);
        return EnumSet<T>.ComplementOf(set.Inner);
    }

    /// <summary>
    /// Creates an <see cref="EnumSet{T}"/> containing all defined values of <typeparamref name="T"/> from <paramref name="from"/> through <paramref name="to"/>, inclusive, in ascending numerical order.
    /// </summary>
    /// <typeparam name="T">The enum type of elements in the set.</typeparam>
    /// <param name="from">The inclusive lower bound of the range.</param>
    /// <param name="to">The inclusive upper bound of the range.</param>
    /// <returns>A new <see cref="EnumSet{T}"/> containing all defined enum values between <paramref name="from"/> and <paramref name="to"/>, inclusive.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="from"/> or <paramref name="to"/> is not a defined member of <typeparamref name="T"/>, or <paramref name="from"/> is numerically greater than <paramref name="to"/>.</exception>
    public static EnumSet<T> Range<T>(T from, T to) where T : struct, Enum =>
        EnumSet<T>.Range(from, to);

    /// <summary>
    /// Creates an <see cref="EnumSet{T}"/> containing the specified enum values.
    /// </summary>
    /// <typeparam name="T">The enum type of elements in the set.</typeparam>
    /// <param name="items">The enum values to include in the set.</param>
    /// <returns>A new <see cref="EnumSet{T}"/> containing the specified elements.</returns>
    /// <exception cref="ArgumentOutOfRangeException">An element in <paramref name="items"/> is not a defined member of <typeparamref name="T"/>.</exception>
    public static EnumSet<T> Of<T>(params ReadOnlySpan<T> items) where T : struct, Enum =>
        new(items);

    /// <summary>
    /// Creates an <see cref="EnumSet{T}"/> containing the enum values from the specified sequence.
    /// </summary>
    /// <typeparam name="T">The enum type of elements in the set.</typeparam>
    /// <param name="items">The sequence of enum values to include in the set.</param>
    /// <returns>A new <see cref="EnumSet{T}"/> containing the elements from <paramref name="items"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An element in <paramref name="items"/> is not a defined member of <typeparamref name="T"/>.</exception>
    public static EnumSet<T> Of<T>(IEnumerable<T> items) where T : struct, Enum =>
        new(items);
}

internal interface IEnumBitmask<T> where T : struct, Enum
{
    ulong Scalar { get; }
    ulong[]? Buckets { get; }
}

/// <summary>
/// Represents a mutable, bitmask-backed set of enum values.
/// </summary>
/// <typeparam name="T">The enum type of elements in the set.</typeparam>
/// <remarks>
/// Enums with 64 or fewer distinct defined values are stored in a single 64-bit integer for O(1) bitmask operations;
/// larger enums use a compact <see cref="ulong"/> array.
/// Enum aliases sharing the same underlying numeric value are treated as equivalent elements.
/// Enumeration yields elements in ascending numerical order of their underlying values.
/// </remarks>
[DebuggerTypeProxy(typeof(EnumSetDebugView<>))]
[DebuggerDisplay("Count = {Count}")]
[CollectionBuilder(typeof(EnumSet), nameof(EnumSet.Create))]
public class EnumSet<T> : ISet<T>, IReadOnlySet<T>, IEnumBitmask<T> where T : struct, Enum
{
    private const int MaxStackAllocBuckets = 128;

    private ulong _scalar;
    private readonly ulong[]? _array;
    private int _version;

    internal EnumSet(ulong scalar) =>
        _scalar = scalar;

    internal EnumSet(ulong[] array) =>
        _array = array;

    internal ulong Scalar => _scalar;
    internal ulong[]? Buckets => _array;

    ulong IEnumBitmask<T>.Scalar => _scalar;
    ulong[]? IEnumBitmask<T>.Buckets => _array;

    /// <summary>
    /// Initializes a new empty <see cref="EnumSet{T}"/>.
    /// </summary>
    public EnumSet()
    {
        if (EnumMetadata<T>.IsLarge)
            _array = new ulong[EnumMetadata<T>.BucketCount];
    }

    /// <summary>
    /// Initializes a new <see cref="EnumSet{T}"/> containing the specified enum values.
    /// </summary>
    /// <param name="items">The enum values to add to the set.</param>
    /// <exception cref="ArgumentOutOfRangeException">An element in <paramref name="items"/> is not a defined member of <typeparamref name="T"/>.</exception>
    public EnumSet(params ReadOnlySpan<T> items)
    {
        if (EnumMetadata<T>.IsLarge)
            _array = new ulong[EnumMetadata<T>.BucketCount];

        foreach (var e in items)
            Add(e);
    }

    /// <summary>
    /// Initializes a new <see cref="EnumSet{T}"/> containing the enum values from the specified sequence.
    /// </summary>
    /// <param name="items">The sequence of enum values to add to the set.</param>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An element in <paramref name="items"/> is not a defined member of <typeparamref name="T"/>.</exception>
    public EnumSet(IEnumerable<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        if (EnumMetadata<T>.IsLarge)
        {
            _array = new ulong[EnumMetadata<T>.BucketCount];
            if (TryGetBitmask(items, out _, out var otherBuckets))
            {
                Array.Copy(otherBuckets!, _array, _array.Length);
                return;
            }
        }
        else if (TryGetBitmask(items, out var otherScalar, out _))
        {
            _scalar = otherScalar;
            return;
        }

        AddEnumerable(items);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void AddEnumerable(IEnumerable<T> items)
    {
        if (TryGetSpan(items, out var span))
        {
            foreach (var e in span)
                Add(e);
        }
        else
        {
            foreach (var e in items)
                Add(e);
        }
    }

    /// <summary>
    /// Gets a value indicating whether the set is read-only. Always returns <see langword="false"/>.
    /// </summary>
    public bool IsReadOnly =>
        false;

    /// <summary>
    /// Gets the number of elements in the set.
    /// </summary>
    /// <remarks>
    /// Executes in O(1) time via hardware popcount for enums with at most 64 distinct values, or O(buckets) for larger enums.
    /// </remarks>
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

    /// <summary>
    /// Gets a value indicating whether the set contains no elements.
    /// </summary>
    /// <remarks>
    /// Executes in O(1) time for enums with at most 64 distinct values, or short-circuits on the first non-empty bucket for larger enums.
    /// </remarks>
    public bool IsEmpty =>
        IsBitmaskEmpty(_scalar, _array);

    /// <summary>
    /// Adds the specified enum value to the set.
    /// </summary>
    /// <param name="item">The enum value to add.</param>
    /// <returns><see langword="true"/> if <paramref name="item"/> was added; <see langword="false"/> if it was already present.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="item"/> is not a defined member of <typeparamref name="T"/>.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Add(T item)
    {
        var bit = GetBitPositionOrThrow(item);

        if (!EnumMetadata<T>.IsLarge)
        {
            var previous = _scalar;
            var next = previous | (1UL << bit);
            _scalar = next;
            if (next != previous)
            {
                _version++;
                return true;
            }
            return false;
        }

        var array = _array!;
        var bucket = (uint)bit >> 6;
        var prev = array[bucket];
        var updated = prev | (1UL << bit);
        array[bucket] = updated;
        if (updated != prev)
        {
            _version++;
            return true;
        }
        return false;
    }

    void ICollection<T>.Add(T item) =>
        Add(item);

    /// <summary>
    /// Removes the specified enum value from the set.
    /// </summary>
    /// <param name="item">The enum value to remove. Undefined values return <see langword="false"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="item"/> was present and removed; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Remove(T item)
    {
        if (!EnumMetadata<T>.TryGetBitPosition(item, out var bit))
            return false;

        if (!EnumMetadata<T>.IsLarge)
        {
            var previous = _scalar;
            var next = previous & ~(1UL << bit);
            _scalar = next;
            if (next != previous)
            {
                _version++;
                return true;
            }
            return false;
        }

        var array = _array!;
        var bucket = (uint)bit >> 6;
        var prev = array[bucket];
        var updated = prev & ~(1UL << bit);
        array[bucket] = updated;
        if (updated != prev)
        {
            _version++;
            return true;
        }
        return false;
    }

    /// <summary>
    /// Determines whether the set contains the specified enum value.
    /// </summary>
    /// <param name="item">The enum value to locate. Undefined values return <see langword="false"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="item"/> is in the set; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Contains(T item)
    {
        if (!EnumMetadata<T>.TryGetBitPosition(item, out var bit))
            return false;

        if (!EnumMetadata<T>.IsLarge)
            return (_scalar & (1UL << bit)) != 0;

        var bucket = (uint)bit >> 6;
        Debug.Assert(bucket < (uint)_array!.Length);
        return (Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_array!), (nint)bucket) & (1UL << bit)) != 0;
    }

    /// <summary>
    /// Removes all elements from the set.
    /// </summary>
    public void Clear()
    {
        if (!EnumMetadata<T>.IsLarge)
            _scalar = 0;
        else
            Array.Clear(_array!, 0, _array!.Length);

        _version++;
    }

    /// <summary>
    /// Copies the elements of the set to an array in ascending numerical order, starting at the specified array index.
    /// </summary>
    /// <param name="array">The destination array.</param>
    /// <param name="arrayIndex">The zero-based index in <paramref name="array"/> at which copying begins.</param>
    /// <exception cref="ArgumentNullException"><paramref name="array"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="arrayIndex"/> is less than 0.</exception>
    /// <exception cref="ArgumentException">The number of elements in the set exceeds the available space from <paramref name="arrayIndex"/> to the end of <paramref name="array"/>.</exception>
    public void CopyTo(T[] array, int arrayIndex)
    {
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);

        if (Count > array.Length - arrayIndex)
            throw new ArgumentException("Not enough space in " + nameof(array));

        foreach (var e in this)
            array[arrayIndex++] = e;
    }

    /// <summary>
    /// Determines whether this set and the specified collection contain the same elements.
    /// </summary>
    /// <param name="other">The collection to compare to this set.</param>
    /// <returns><see langword="true"/> if the sets contain the same elements; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    public bool SetEquals(IEnumerable<T> other) =>
        BitmaskSetEquals(_scalar, _array, other);

    /// <summary>
    /// Modifies this set to contain all elements present in either this set or <paramref name="other"/>.
    /// </summary>
    /// <param name="other">The collection of elements to union with.</param>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An element in <paramref name="other"/> is not a defined member of <typeparamref name="T"/>.</exception>
    public void UnionWith(IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (ReferenceEquals(other, this))
            return;

        if (TryGetBitmask(other, out var otherScalar, out var otherBuckets))
        {
            if (!EnumMetadata<T>.IsLarge)
            {
                var previous = _scalar;
                _scalar |= otherScalar;
                if (_scalar != previous)
                    _version++;
                return;
            }

            var otherArray = otherBuckets!;
            var changed = false;
            for (var i = 0; i < _array!.Length; i++)
            {
                var previous = _array[i];
                var next = previous | otherArray[i];
                if (next != previous)
                {
                    _array[i] = next;
                    changed = true;
                }
            }
            if (changed)
                _version++;
            return;
        }

        UnionWithEnumerable(other);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void UnionWithEnumerable(IEnumerable<T> other)
    {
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

    /// <summary>
    /// Modifies this set to contain only elements that are also present in <paramref name="other"/>.
    /// </summary>
    /// <param name="other">The collection to intersect with. Undefined enum values in <paramref name="other"/> are ignored.</param>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    public void IntersectWith(IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (ReferenceEquals(other, this) || IsBitmaskEmpty(_scalar, _array))
            return;

        if (TryGetBitmask(other, out var otherScalar, out var otherBuckets))
        {
            if (!EnumMetadata<T>.IsLarge)
            {
                var previous = _scalar;
                _scalar &= otherScalar;
                if (_scalar != previous)
                    _version++;
                return;
            }

            var otherArray = otherBuckets!;
            var changed = false;
            for (var i = 0; i < _array!.Length; i++)
            {
                var previous = _array[i];
                var next = previous & otherArray[i];
                if (next != previous)
                {
                    _array[i] = next;
                    changed = true;
                }
            }
            if (changed)
                _version++;
            return;
        }

        IntersectWithEnumerable(other);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void IntersectWithEnumerable(IEnumerable<T> other)
    {
        if (!EnumMetadata<T>.IsLarge)
        {
            var previous = _scalar;
            _scalar &= AccumulateDefinedMask(other);
            if (_scalar != previous)
                _version++;
            return;
        }

        IntersectWithEnumerableLarge(other);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void IntersectWithEnumerableLarge(IEnumerable<T> other)
    {
        Span<ulong> scratch = EnumMetadata<T>.BucketCount <= MaxStackAllocBuckets
            ? stackalloc ulong[EnumMetadata<T>.BucketCount]
            : new ulong[EnumMetadata<T>.BucketCount];
        AccumulateDefinedMask(other, scratch);

        var largeChanged = false;
        for (var i = 0; i < _array!.Length; i++)
        {
            var previous = _array[i];
            var next = previous & scratch[i];
            if (next != previous)
            {
                _array[i] = next;
                largeChanged = true;
            }
        }
        if (largeChanged)
            _version++;
    }

    /// <summary>
    /// Removes all elements in <paramref name="other"/> from this set.
    /// </summary>
    /// <param name="other">The collection of elements to remove. Undefined enum values in <paramref name="other"/> are ignored.</param>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    public void ExceptWith(IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (ReferenceEquals(other, this))
        {
            if (!IsBitmaskEmpty(_scalar, _array))
                Clear();
            return;
        }

        if (TryGetBitmask(other, out var otherScalar, out var otherBuckets))
        {
            if (!EnumMetadata<T>.IsLarge)
            {
                var previous = _scalar;
                _scalar &= ~otherScalar;
                if (_scalar != previous)
                    _version++;
                return;
            }

            var otherArray = otherBuckets!;
            var changed = false;
            for (var i = 0; i < _array!.Length; i++)
            {
                var previous = _array[i];
                var next = previous & ~otherArray[i];
                if (next != previous)
                {
                    _array[i] = next;
                    changed = true;
                }
            }
            if (changed)
                _version++;
            return;
        }

        ExceptWithEnumerable(other);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void ExceptWithEnumerable(IEnumerable<T> other)
    {
        if (IsBitmaskEmpty(_scalar, _array))
            return;

        var removed = false;
        if (TryGetSpan(other, out var span))
        {
            foreach (var item in span)
                removed |= ClearIfDefined(item);
        }
        else
        {
            foreach (var item in other)
                removed |= ClearIfDefined(item);
        }

        if (removed)
            _version++;
    }

    /// <summary>
    /// Modifies this set to contain only elements present in either this set or <paramref name="other"/>, but not both.
    /// </summary>
    /// <param name="other">The collection to compare against.</param>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An element in <paramref name="other"/> is not a defined member of <typeparamref name="T"/>.</exception>
    public void SymmetricExceptWith(IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (ReferenceEquals(other, this))
        {
            if (!IsBitmaskEmpty(_scalar, _array))
                Clear();
            return;
        }

        if (TryGetBitmask(other, out var otherScalar, out var otherBuckets))
        {
            if (!EnumMetadata<T>.IsLarge)
            {
                var previous = _scalar;
                _scalar ^= otherScalar;
                if (_scalar != previous)
                    _version++;
                return;
            }

            var otherArray = otherBuckets!;
            var changed = false;
            for (var i = 0; i < _array!.Length; i++)
            {
                var previous = _array[i];
                var next = previous ^ otherArray[i];
                if (next != previous)
                {
                    _array[i] = next;
                    changed = true;
                }
            }
            if (changed)
                _version++;
            return;
        }

        SymmetricExceptWithEnumerable(other);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void SymmetricExceptWithEnumerable(IEnumerable<T> other)
    {
        if (!EnumMetadata<T>.IsLarge)
        {
            var previous = _scalar;
            _scalar ^= AccumulateValidatedMask(other);
            if (_scalar != previous)
                _version++;
            return;
        }

        SymmetricExceptWithEnumerableLarge(other);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void SymmetricExceptWithEnumerableLarge(IEnumerable<T> other)
    {
        Span<ulong> scratch = EnumMetadata<T>.BucketCount <= MaxStackAllocBuckets
            ? stackalloc ulong[EnumMetadata<T>.BucketCount]
            : new ulong[EnumMetadata<T>.BucketCount];
        AccumulateValidatedMask(other, scratch);

        var largeChanged = false;
        for (var i = 0; i < _array!.Length; i++)
        {
            var previous = _array[i];
            var next = previous ^ scratch[i];
            if (next != previous)
            {
                _array[i] = next;
                largeChanged = true;
            }
        }
        if (largeChanged)
            _version++;
    }

    /// <summary>
    /// Determines whether this set shares at least one element with the specified collection.
    /// </summary>
    /// <param name="other">The collection to compare to this set.</param>
    /// <returns><see langword="true"/> if this set and <paramref name="other"/> share at least one element; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    public bool Overlaps(IEnumerable<T> other) =>
        BitmaskOverlaps(_scalar, _array, other);

    /// <summary>
    /// Determines whether this set is a subset of the specified collection.
    /// </summary>
    /// <param name="other">The collection to compare to this set.</param>
    /// <returns><see langword="true"/> if all elements of this set are in <paramref name="other"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    public bool IsSubsetOf(IEnumerable<T> other) =>
        BitmaskIsSubsetOf(_scalar, _array, other);

    /// <summary>
    /// Determines whether this set is a proper (strict) subset of the specified collection.
    /// </summary>
    /// <param name="other">The collection to compare to this set.</param>
    /// <returns><see langword="true"/> if this set is a proper subset of <paramref name="other"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    public bool IsProperSubsetOf(IEnumerable<T> other) =>
        BitmaskIsProperSubsetOf(_scalar, _array, other);

    /// <summary>
    /// Determines whether this set is a superset of the specified collection.
    /// </summary>
    /// <param name="other">The collection to compare to this set.</param>
    /// <returns><see langword="true"/> if this set contains all elements of <paramref name="other"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    public bool IsSupersetOf(IEnumerable<T> other) =>
        BitmaskIsSupersetOf(_scalar, _array, other);

    /// <summary>
    /// Determines whether this set is a proper (strict) superset of the specified collection.
    /// </summary>
    /// <param name="other">The collection to compare to this set.</param>
    /// <returns><see langword="true"/> if this set is a proper superset of <paramref name="other"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    public bool IsProperSupersetOf(IEnumerable<T> other) =>
        BitmaskIsProperSupersetOf(_scalar, _array, other);

    /// <summary>
    /// Returns a read-only live view over this set.
    /// </summary>
    /// <returns>A <see cref="ReadOnlyEnumSet{T}"/> wrapping this set.</returns>
    public ReadOnlyEnumSet<T> AsReadOnly() =>
        new(this);

    /// <summary>
    /// Creates an immutable <see cref="SmallEnumSet{T}"/> snapshot containing the current elements of this set in O(1) time.
    /// </summary>
    /// <returns>A <see cref="SmallEnumSet{T}"/> with the same elements as this set.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    public SmallEnumSet<T> ToSmallEnumSet() =>
        SmallEnumSet<T>.FromEnumSet(this);

    /// <summary>
    /// Returns a string representation of the set in ascending numerical order, formatted as <c>"[]"</c> when empty or <c>"[Item1, Item2]"</c> when non-empty.
    /// </summary>
    /// <returns>A bracketed, comma-separated string of the enum member names in the set.</returns>
    public override string ToString() =>
        !EnumMetadata<T>.IsLarge
            ? FormatScalar(_scalar)
            : FormatLarge(_array!);

    /// <summary>
    /// Returns a value-type enumerator that iterates through the set in ascending numerical order of the enum's underlying values.
    /// </summary>
    /// <returns>An <see cref="Enumerator"/> for this set.</returns>
    public Enumerator GetEnumerator() =>
        new(this);

    IEnumerator<T> IEnumerable<T>.GetEnumerator() =>
        GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() =>
        GetEnumerator();

    /// <summary>
    /// Enumerates the elements of an <see cref="EnumSet{T}"/> in ascending numerical order without heap allocations.
    /// </summary>
    public struct Enumerator : IEnumerator<T>
    {
        private readonly EnumSet<T>? _set;
        private readonly int _version;
        private ulong _currentMask;
        private int _bucketIndex;

        internal Enumerator(EnumSet<T> set)
        {
            _set = set;
            _version = set._version;
            _bucketIndex = 0;
            _currentMask = !EnumMetadata<T>.IsLarge
                ? set._scalar
                : set._array is { Length: > 0 } arr ? arr[0] : 0UL;
            Current = default;
        }

        /// <summary>
        /// Gets the enum value at the current position of the enumerator.
        /// </summary>
        public T Current { get; private set; }

        readonly object IEnumerator.Current =>
            Current;

        /// <summary>
        /// Advances the enumerator to the next element of the set.
        /// </summary>
        /// <returns><see langword="true"/> if the enumerator successfully advanced to the next element; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="InvalidOperationException">The collection was modified after the enumerator was created.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool MoveNext()
        {
            if (_set is null)
                return false;

            if (_version != _set._version)
                ThrowCollectionModified();

            if (!EnumMetadata<T>.IsLarge)
            {
                if (_currentMask == 0)
                    return false;

                var scalarBit = BitOperations.TrailingZeroCount(_currentMask);
                _currentMask &= _currentMask - 1;
                Current = EnumMetadata<T>.GetValueAt(scalarBit);
                return true;
            }

            if (_currentMask == 0)
            {
                var array = _set._array;
                if (array is null)
                    return false;

                do
                {
                    var nextBucket = _bucketIndex + 1;
                    if ((uint)nextBucket >= (uint)array.Length)
                        return false;
                    _bucketIndex = nextBucket;
                    _currentMask = array[nextBucket];
                } while (_currentMask == 0);
            }

            var bit = (_bucketIndex << 6) + BitOperations.TrailingZeroCount(_currentMask);
            _currentMask &= _currentMask - 1;
            Current = EnumMetadata<T>.GetValueAt(bit);
            return true;
        }

        /// <summary>
        /// Resets the enumerator to its initial position before the first element.
        /// </summary>
        /// <exception cref="InvalidOperationException">The collection was modified after the enumerator was created.</exception>
        public void Reset()
        {
            if (_set is null)
                return;

            if (_version != _set._version)
                ThrowCollectionModified();

            _bucketIndex = 0;
            _currentMask = !EnumMetadata<T>.IsLarge
                ? _set._scalar
                : _set._array is { Length: > 0 } arr ? arr[0] : 0UL;
            Current = default;
        }

        /// <summary>
        /// Releases resources used by the enumerator. This method is a no-op.
        /// </summary>
        public readonly void Dispose() { }
    }

    internal static string FormatScalar(ulong scalar)
    {
        if (scalar == 0)
            return "[]";

        var names = EnumNameCache<T>.Names;
        var length = 2; // '[' and ']'
        var count = 0;
        var remaining = scalar;
        while (remaining != 0)
        {
            var bit = BitOperations.TrailingZeroCount(remaining);
            remaining &= remaining - 1;
            length += names[bit].Length;
            count++;
        }

        length += (count - 1) * 2; // ", " separators

        return string.Create(length, scalar, static (span, bits) =>
        {
            var names = EnumNameCache<T>.Names;
            span[0] = '[';
            var pos = 1;
            var first = true;
            while (bits != 0)
            {
                if (!first)
                {
                    span[pos++] = ',';
                    span[pos++] = ' ';
                }
                first = false;

                var bit = BitOperations.TrailingZeroCount(bits);
                bits &= bits - 1;
                var name = names[bit];
                name.CopyTo(span.Slice(pos));
                pos += name.Length;
            }
            span[pos] = ']';
        });
    }

    internal static string FormatLarge(ulong[] array)
    {
        var names = EnumNameCache<T>.Names;
        var length = 2; // '[' and ']'
        var count = 0;

        for (var bucketIndex = 0; bucketIndex < array.Length; bucketIndex++)
        {
            var remaining = array[bucketIndex];
            var baseBit = bucketIndex << 6;
            while (remaining != 0)
            {
                var bit = BitOperations.TrailingZeroCount(remaining);
                remaining &= remaining - 1;
                length += names[baseBit + bit].Length;
                count++;
            }
        }

        if (count == 0)
            return "[]";

        length += (count - 1) * 2; // ", " separators

        return string.Create(length, array, static (span, buckets) =>
        {
            var names = EnumNameCache<T>.Names;
            span[0] = '[';
            var pos = 1;
            var first = true;
            for (var bucketIndex = 0; bucketIndex < buckets.Length; bucketIndex++)
            {
                var remaining = buckets[bucketIndex];
                var baseBit = bucketIndex << 6;
                while (remaining != 0)
                {
                    if (!first)
                    {
                        span[pos++] = ',';
                        span[pos++] = ' ';
                    }
                    first = false;

                    var bit = BitOperations.TrailingZeroCount(remaining);
                    remaining &= remaining - 1;
                    var name = names[baseBit + bit];
                    name.CopyTo(span.Slice(pos));
                    pos += name.Length;
                }
            }
            span[pos] = ']';
        });
    }

    internal static bool BitmaskSetEquals(ulong scalar, ulong[]? array, IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (TryGetBitmask(other, out var otherScalar, out var otherBuckets))
            return BitmaskEquals(scalar, array, otherScalar, otherBuckets);

        if (!EnumMetadata<T>.IsLarge)
            return TryMatchSubset(scalar, other, out var matched) && matched == scalar;

        return BitmaskSetEqualsEnumerableLarge(array!, other);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool BitmaskSetEqualsEnumerableLarge(ulong[] array, IEnumerable<T> other)
    {
        Span<ulong> matchedBuckets = EnumMetadata<T>.BucketCount <= MaxStackAllocBuckets
            ? stackalloc ulong[EnumMetadata<T>.BucketCount]
            : new ulong[EnumMetadata<T>.BucketCount];

        return TryMatchSubset(array, other, matchedBuckets) && BitmaskEquals(array, matchedBuckets);
    }

    internal static bool BitmaskOverlaps(ulong scalar, ulong[]? array, IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (TryGetBitmask(other, out var otherScalar, out var otherBuckets))
            return BitmaskOverlaps(scalar, array, otherScalar, otherBuckets);

        return BitmaskOverlapsEnumerable(scalar, array, other);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool BitmaskOverlapsEnumerable(ulong scalar, ulong[]? array, IEnumerable<T> other)
    {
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

        if (TryGetBitmask(other, out var otherScalar, out var otherBuckets))
            return BitmaskIsSubset(scalar, array, otherScalar, otherBuckets);

        if (IsBitmaskEmpty(scalar, array))
            return true;

        if (!EnumMetadata<T>.IsLarge)
            return (scalar & ~AccumulateDefinedMask(other)) == 0;

        return BitmaskIsSubsetOfEnumerableLarge(array!, other);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool BitmaskIsSubsetOfEnumerableLarge(ulong[] array, IEnumerable<T> other)
    {
        Span<ulong> scratch = EnumMetadata<T>.BucketCount <= MaxStackAllocBuckets
            ? stackalloc ulong[EnumMetadata<T>.BucketCount]
            : new ulong[EnumMetadata<T>.BucketCount];
        AccumulateDefinedMask(other, scratch);

        for (var i = 0; i < array.Length; i++)
            if ((array[i] & ~scratch[i]) != 0)
                return false;
        return true;
    }

    internal static bool BitmaskIsProperSubsetOf(ulong scalar, ulong[]? array, IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (TryGetBitmask(other, out var otherScalar, out var otherBuckets))
            return BitmaskIsProperSubset(scalar, array, otherScalar, otherBuckets);

        if (!EnumMetadata<T>.IsLarge)
            return BitmaskIsProperSubsetOfEnumerableSmall(scalar, other);

        return BitmaskIsProperSubsetOfEnumerableLarge(array!, other);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool BitmaskIsProperSubsetOfEnumerableSmall(ulong scalar, IEnumerable<T> other)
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

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool BitmaskIsProperSubsetOfEnumerableLarge(ulong[] array, IEnumerable<T> other)
    {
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
                if ((array[bucket] & mask) != 0)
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
                if ((array[bucket] & mask) != 0)
                    matchedBuckets[bucket] |= mask;
                else
                    foundUnfound = true;
            }
        }

        return foundUnfound && BitmaskEquals(array, matchedBuckets);
    }

    internal static bool BitmaskIsSupersetOf(ulong scalar, ulong[]? array, IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (TryGetBitmask(other, out var otherScalar, out var otherBuckets))
            return BitmaskIsSubset(otherScalar, otherBuckets, scalar, array);

        return BitmaskIsSupersetOfEnumerable(scalar, array, other);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool BitmaskIsSupersetOfEnumerable(ulong scalar, ulong[]? array, IEnumerable<T> other)
    {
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

        if (TryGetBitmask(other, out var otherScalar, out var otherBuckets))
            return BitmaskIsProperSubset(otherScalar, otherBuckets, scalar, array);

        if (IsBitmaskEmpty(scalar, array))
            return false;

        if (!EnumMetadata<T>.IsLarge)
            return TryMatchSubset(scalar, other, out var matched) && matched != scalar;

        return BitmaskIsProperSupersetOfEnumerableLarge(array!, other);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool BitmaskIsProperSupersetOfEnumerableLarge(ulong[] array, IEnumerable<T> other)
    {
        Span<ulong> matchedBuckets = EnumMetadata<T>.BucketCount <= MaxStackAllocBuckets
            ? stackalloc ulong[EnumMetadata<T>.BucketCount]
            : new ulong[EnumMetadata<T>.BucketCount];

        return TryMatchSubset(array, other, matchedBuckets) && !BitmaskEquals(array, matchedBuckets);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool TryGetBitmask(IEnumerable<T> other, out ulong scalar, out ulong[]? buckets)
    {
        if (other is EnumSet<T> enumSet)
        {
            scalar = enumSet._scalar;
            buckets = enumSet._array;
            return true;
        }

        if (other is ReadOnlyEnumSet<T> readOnlySet)
        {
            var inner = readOnlySet.Inner;
            scalar = inner._scalar;
            buckets = inner._array;
            return true;
        }

        if (other is IEnumBitmask<T> mask)
        {
            if (!EnumMetadata<T>.IsLarge)
            {
                scalar = mask.Scalar;
                buckets = null;
            }
            else
            {
                scalar = 0;
                buckets = mask.Buckets;
            }
            return true;
        }

        scalar = 0;
        buckets = null;
        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool ClearIfDefined(T item)
    {
        if (!EnumMetadata<T>.TryGetBitPosition(item, out var bit))
            return false;

        if (!EnumMetadata<T>.IsLarge)
        {
            var previous = _scalar;
            var next = previous & ~(1UL << bit);
            _scalar = next;
            return next != previous;
        }

        var array = _array!;
        var bucket = (uint)bit >> 6;
        var prev = array[bucket];
        var updated = prev & ~(1UL << bit);
        array[bucket] = updated;
        return updated != prev;
    }

    [DoesNotReturn]
    private static void ThrowCollectionModified() =>
        throw new InvalidOperationException("Collection was modified; enumeration operation may not execute.");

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
