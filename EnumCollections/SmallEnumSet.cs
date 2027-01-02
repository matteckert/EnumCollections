using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace EnumCollections;

/// <summary>
/// Provides static factory methods for creating <see cref="SmallEnumSet{T}"/> instances.
/// </summary>
public static class SmallEnumSet
{
    /// <summary>
    /// Creates a <see cref="SmallEnumSet{T}"/> from a span of enum values. Supports C# collection expressions.
    /// </summary>
    /// <typeparam name="T">The enum type with at most 64 distinct defined values.</typeparam>
    /// <param name="items">The enum values to include in the set.</param>
    /// <returns>A new <see cref="SmallEnumSet{T}"/> containing the specified elements.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An element in <paramref name="items"/> is not a defined member of <typeparamref name="T"/>.</exception>
    public static SmallEnumSet<T> Create<T>(ReadOnlySpan<T> items) where T : struct, Enum =>
        new(items);

    /// <summary>
    /// Returns an empty <see cref="SmallEnumSet{T}"/>.
    /// </summary>
    /// <typeparam name="T">The enum type with at most 64 distinct defined values.</typeparam>
    /// <returns>An empty <see cref="SmallEnumSet{T}"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    public static SmallEnumSet<T> NoneOf<T>() where T : struct, Enum =>
        SmallEnumSet<T>.Empty;

    /// <summary>
    /// Returns a <see cref="SmallEnumSet{T}"/> containing all defined values of <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The enum type with at most 64 distinct defined values.</typeparam>
    /// <returns>A <see cref="SmallEnumSet{T}"/> containing every distinct defined member of <typeparamref name="T"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    public static SmallEnumSet<T> AllOf<T>() where T : struct, Enum =>
        SmallEnumSet<T>.All;

    /// <summary>
    /// Returns a <see cref="SmallEnumSet{T}"/> containing all defined values of <typeparamref name="T"/> that are not in <paramref name="set"/>.
    /// </summary>
    /// <typeparam name="T">The enum type with at most 64 distinct defined values.</typeparam>
    /// <param name="set">The set to complement.</param>
    /// <returns>The bitwise complement of <paramref name="set"/> within the defined values of <typeparamref name="T"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    public static SmallEnumSet<T> ComplementOf<T>(SmallEnumSet<T> set) where T : struct, Enum =>
        set.Complement();

    /// <summary>
    /// Returns a <see cref="SmallEnumSet{T}"/> containing all defined values of <typeparamref name="T"/> from <paramref name="from"/> through <paramref name="to"/>, inclusive, in ascending numerical order.
    /// </summary>
    /// <typeparam name="T">The enum type with at most 64 distinct defined values.</typeparam>
    /// <param name="from">The inclusive lower bound of the range.</param>
    /// <param name="to">The inclusive upper bound of the range.</param>
    /// <returns>A <see cref="SmallEnumSet{T}"/> containing all defined enum values between <paramref name="from"/> and <paramref name="to"/>, inclusive.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="from"/> or <paramref name="to"/> is not a defined member of <typeparamref name="T"/>, or <paramref name="from"/> is numerically greater than <paramref name="to"/>.</exception>
    public static SmallEnumSet<T> Range<T>(T from, T to) where T : struct, Enum =>
        SmallEnumSet<T>.Range(from, to);

    /// <summary>
    /// Creates a <see cref="SmallEnumSet{T}"/> containing the specified enum values.
    /// </summary>
    /// <typeparam name="T">The enum type with at most 64 distinct defined values.</typeparam>
    /// <param name="items">The enum values to include in the set.</param>
    /// <returns>A new <see cref="SmallEnumSet{T}"/> containing the specified elements.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An element in <paramref name="items"/> is not a defined member of <typeparamref name="T"/>.</exception>
    public static SmallEnumSet<T> Of<T>(params ReadOnlySpan<T> items) where T : struct, Enum =>
        new(items);

    /// <summary>
    /// Creates a <see cref="SmallEnumSet{T}"/> containing the enum values from the specified sequence.
    /// </summary>
    /// <typeparam name="T">The enum type with at most 64 distinct defined values.</typeparam>
    /// <param name="items">The sequence of enum values to include in the set.</param>
    /// <returns>A new <see cref="SmallEnumSet{T}"/> containing the elements from <paramref name="items"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An element in <paramref name="items"/> is not a defined member of <typeparamref name="T"/>.</exception>
    public static SmallEnumSet<T> Of<T>(IEnumerable<T> items) where T : struct, Enum =>
        new(items);
}

/// <summary>
/// Represents an immutable, allocation-free 8-byte bitmask set of enum values for enums with at most 64 distinct defined values.
/// </summary>
/// <typeparam name="T">The enum type of elements in the set (at most 64 distinct defined values).</typeparam>
/// <remarks>
/// All set operations are O(1) bitwise instructions on a single 64-bit integer.
/// Enum aliases sharing the same underlying numeric value are treated as equivalent elements.
/// Enumeration yields elements in ascending numerical order of their underlying values.
/// For enums with more than 64 distinct defined values, use <see cref="EnumSet{T}"/> instead.
/// </remarks>
[DebuggerTypeProxy(typeof(EnumSetDebugView<>))]
[DebuggerDisplay("Count = {Count}")]
[CollectionBuilder(typeof(SmallEnumSet), nameof(SmallEnumSet.Create))]
public readonly struct SmallEnumSet<T> : IReadOnlySet<T>, IEquatable<SmallEnumSet<T>>, IEnumBitmask<T>
    where T : struct, Enum
{
    private readonly ulong _bits;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private SmallEnumSet(ulong bits) =>
        _bits = bits;

    /// <summary>
    /// Initializes an empty <see cref="SmallEnumSet{T}"/>.
    /// </summary>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    public SmallEnumSet()
    {
        ThrowIfTooLarge();
        _bits = 0;
    }

    /// <summary>
    /// Initializes a <see cref="SmallEnumSet{T}"/> containing the specified enum values.
    /// </summary>
    /// <param name="items">The enum values to include in the set.</param>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An element in <paramref name="items"/> is not a defined member of <typeparamref name="T"/>.</exception>
    public SmallEnumSet(params ReadOnlySpan<T> items)
    {
        ThrowIfTooLarge();
        var bits = 0UL;
        foreach (var item in items)
            bits |= 1UL << GetBitPositionOrThrow(item);
        _bits = bits;
    }

    /// <summary>
    /// Initializes a <see cref="SmallEnumSet{T}"/> containing the enum values from the specified sequence.
    /// </summary>
    /// <param name="items">The sequence of enum values to include in the set.</param>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An element in <paramref name="items"/> is not a defined member of <typeparamref name="T"/>.</exception>
    public SmallEnumSet(IEnumerable<T> items)
    {
        ThrowIfTooLarge();
        ArgumentNullException.ThrowIfNull(items);

        if (items is IEnumBitmask<T> otherMask)
        {
            _bits = otherMask.Scalar;
            return;
        }

        var bits = 0UL;
        if (EnumSet<T>.TryGetSpan(items, out var span))
        {
            foreach (var item in span)
                bits |= 1UL << GetBitPositionOrThrow(item);
        }
        else
        {
            foreach (var item in items)
                bits |= 1UL << GetBitPositionOrThrow(item);
        }

        _bits = bits;
    }

    ulong IEnumBitmask<T>.Scalar
    {
        get
        {
            ThrowIfTooLarge();
            return _bits;
        }
    }

    ulong[]? IEnumBitmask<T>.Buckets
    {
        get
        {
            ThrowIfTooLarge();
            return null;
        }
    }

    /// <summary>
    /// Gets an empty <see cref="SmallEnumSet{T}"/>.
    /// </summary>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    public static SmallEnumSet<T> Empty
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            ThrowIfTooLarge();
            return default;
        }
    }

    /// <summary>
    /// Gets a <see cref="SmallEnumSet{T}"/> containing all defined values of <typeparamref name="T"/>.
    /// </summary>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    public static SmallEnumSet<T> All
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            ThrowIfTooLarge();
            return new(EnumMetadata<T>.LastBucketMask);
        }
    }

    /// <summary>
    /// Returns a <see cref="SmallEnumSet{T}"/> containing all defined values of <typeparamref name="T"/> from <paramref name="from"/> through <paramref name="to"/>, inclusive, in ascending numerical order.
    /// </summary>
    /// <param name="from">The inclusive lower bound of the range.</param>
    /// <param name="to">The inclusive upper bound of the range.</param>
    /// <returns>A <see cref="SmallEnumSet{T}"/> containing all defined enum values between <paramref name="from"/> and <paramref name="to"/>, inclusive.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="from"/> or <paramref name="to"/> is not a defined member of <typeparamref name="T"/>, or <paramref name="from"/> is numerically greater than <paramref name="to"/>.</exception>
    public static SmallEnumSet<T> Range(T from, T to)
    {
        ThrowIfTooLarge();

        if (!EnumMetadata<T>.TryGetBitPosition(from, out var fromBit))
            throw new ArgumentOutOfRangeException(nameof(from), from, $"Value '{from}' is not a defined member of enum '{typeof(T).Name}'.");

        if (!EnumMetadata<T>.TryGetBitPosition(to, out var toBit))
            throw new ArgumentOutOfRangeException(nameof(to), to, $"Value '{to}' is not a defined member of enum '{typeof(T).Name}'.");

        if (fromBit > toBit)
            throw new ArgumentOutOfRangeException(nameof(from), from, $"Range start '{from}' cannot be greater than range end '{to}'.");

        var count = toBit - fromBit + 1;
        var mask = (count == 64 ? ulong.MaxValue : (1UL << count) - 1) << fromBit;
        return new(mask);
    }

    /// <summary>
    /// Creates a <see cref="SmallEnumSet{T}"/> snapshot from an existing <see cref="EnumSet{T}"/> in O(1) time.
    /// </summary>
    /// <param name="set">The source enum set.</param>
    /// <returns>A <see cref="SmallEnumSet{T}"/> containing the same elements as <paramref name="set"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="set"/> is <see langword="null"/>.</exception>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    public static SmallEnumSet<T> FromEnumSet(EnumSet<T> set)
    {
        ArgumentNullException.ThrowIfNull(set);
        ThrowIfTooLarge();
        return new(set.Scalar);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static SmallEnumSet<T> FromBits(ulong bits)
    {
        ThrowIfTooLarge();
        return new(bits);
    }

    /// <summary>
    /// Converts this set to a new mutable <see cref="EnumSet{T}"/> in O(1) time.
    /// </summary>
    /// <returns>A new <see cref="EnumSet{T}"/> containing the same elements as this set.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    public EnumSet<T> ToEnumSet()
    {
        ThrowIfTooLarge();
        return new(_bits);
    }

    /// <summary>
    /// Gets the number of elements in the set in O(1) time.
    /// </summary>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    public int Count
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            ThrowIfTooLarge();
            return BitOperations.PopCount(_bits);
        }
    }

    /// <summary>
    /// Gets a value indicating whether the set contains no elements.
    /// </summary>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    public bool IsEmpty
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            ThrowIfTooLarge();
            return _bits == 0;
        }
    }

    /// <summary>
    /// Determines whether the set contains the specified enum value in O(1) time.
    /// </summary>
    /// <param name="item">The enum value to locate. Undefined values return <see langword="false"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="item"/> is in the set; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Contains(T item)
    {
        ThrowIfTooLarge();
        return EnumMetadata<T>.TryGetBitPosition(item, out var bit) && (_bits & (1UL << bit)) != 0;
    }

    /// <summary>
    /// Returns a new <see cref="SmallEnumSet{T}"/> with the specified enum value added.
    /// </summary>
    /// <param name="item">The enum value to add.</param>
    /// <returns>A new set containing all elements of this set plus <paramref name="item"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="item"/> is not a defined member of <typeparamref name="T"/>.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SmallEnumSet<T> Add(T item)
    {
        ThrowIfTooLarge();
        var bit = GetBitPositionOrThrow(item);
        return new(_bits | (1UL << bit));
    }

    /// <summary>
    /// Returns a new <see cref="SmallEnumSet{T}"/> with the specified enum value removed.
    /// </summary>
    /// <param name="item">The enum value to remove. Undefined values are ignored and return this set unchanged.</param>
    /// <returns>A new set without <paramref name="item"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SmallEnumSet<T> Remove(T item)
    {
        ThrowIfTooLarge();
        if (!EnumMetadata<T>.TryGetBitPosition(item, out var bit))
            return this;
        return new(_bits & ~(1UL << bit));
    }

    /// <summary>
    /// Returns the union of this set and <paramref name="other"/> in O(1) time.
    /// </summary>
    /// <param name="other">The set to union with.</param>
    /// <returns>A new set containing all elements present in either set.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SmallEnumSet<T> Union(SmallEnumSet<T> other)
    {
        ThrowIfTooLarge();
        return new(_bits | other._bits);
    }

    /// <summary>
    /// Returns the intersection of this set and <paramref name="other"/> in O(1) time.
    /// </summary>
    /// <param name="other">The set to intersect with.</param>
    /// <returns>A new set containing only elements present in both sets.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SmallEnumSet<T> Intersect(SmallEnumSet<T> other)
    {
        ThrowIfTooLarge();
        return new(_bits & other._bits);
    }

    /// <summary>
    /// Returns the set difference of this set minus <paramref name="other"/> in O(1) time.
    /// </summary>
    /// <param name="other">The set of elements to exclude.</param>
    /// <returns>A new set containing elements in this set that are not in <paramref name="other"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SmallEnumSet<T> Except(SmallEnumSet<T> other)
    {
        ThrowIfTooLarge();
        return new(_bits & ~other._bits);
    }

    /// <summary>
    /// Returns the symmetric difference (XOR) of this set and <paramref name="other"/> in O(1) time.
    /// </summary>
    /// <param name="other">The set to compare against.</param>
    /// <returns>A new set containing elements present in exactly one of the two sets.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SmallEnumSet<T> SymmetricExcept(SmallEnumSet<T> other)
    {
        ThrowIfTooLarge();
        return new(_bits ^ other._bits);
    }

    /// <summary>
    /// Returns the complement of this set within all defined values of <typeparamref name="T"/> in O(1) time.
    /// </summary>
    /// <returns>A new set containing all defined values of <typeparamref name="T"/> not present in this set.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SmallEnumSet<T> Complement()
    {
        ThrowIfTooLarge();
        return new(~_bits & EnumMetadata<T>.LastBucketMask);
    }

    /// <summary>
    /// Computes the union of two sets.
    /// </summary>
    /// <param name="left">The first set.</param>
    /// <param name="right">The second set.</param>
    /// <returns>A set containing all elements present in either <paramref name="left"/> or <paramref name="right"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SmallEnumSet<T> operator |(SmallEnumSet<T> left, SmallEnumSet<T> right) =>
        left.Union(right);

    /// <summary>
    /// Computes the intersection of two sets.
    /// </summary>
    /// <param name="left">The first set.</param>
    /// <param name="right">The second set.</param>
    /// <returns>A set containing only elements present in both <paramref name="left"/> and <paramref name="right"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SmallEnumSet<T> operator &(SmallEnumSet<T> left, SmallEnumSet<T> right) =>
        left.Intersect(right);

    /// <summary>
    /// Computes the set difference <paramref name="left"/> minus <paramref name="right"/>.
    /// </summary>
    /// <param name="left">The set to subtract from.</param>
    /// <param name="right">The set of elements to remove.</param>
    /// <returns>A set containing elements in <paramref name="left"/> that are not in <paramref name="right"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SmallEnumSet<T> operator -(SmallEnumSet<T> left, SmallEnumSet<T> right) =>
        left.Except(right);

    /// <summary>
    /// Computes the symmetric difference (XOR) of two sets.
    /// </summary>
    /// <param name="left">The first set.</param>
    /// <param name="right">The second set.</param>
    /// <returns>A set containing elements present in either <paramref name="left"/> or <paramref name="right"/>, but not both.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SmallEnumSet<T> operator ^(SmallEnumSet<T> left, SmallEnumSet<T> right) =>
        left.SymmetricExcept(right);

    /// <summary>
    /// Computes the complement of a set within all defined values of <typeparamref name="T"/>.
    /// </summary>
    /// <param name="set">The set to complement.</param>
    /// <returns>A set containing all defined values of <typeparamref name="T"/> not in <paramref name="set"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SmallEnumSet<T> operator ~(SmallEnumSet<T> set) =>
        set.Complement();

    /// <summary>
    /// Copies the elements of the set to an array in ascending numerical order, starting at the specified array index.
    /// </summary>
    /// <param name="array">The destination array.</param>
    /// <param name="arrayIndex">The zero-based index in <paramref name="array"/> at which copying begins.</param>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="array"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="arrayIndex"/> is less than 0.</exception>
    /// <exception cref="ArgumentException">The number of elements in the set exceeds the available space from <paramref name="arrayIndex"/> to the end of <paramref name="array"/>.</exception>
    public void CopyTo(T[] array, int arrayIndex)
    {
        ThrowIfTooLarge();
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);

        if (Count > array.Length - arrayIndex)
            throw new ArgumentException("Not enough space in " + nameof(array));

        foreach (var e in this)
            array[arrayIndex++] = e;
    }

    /// <summary>
    /// Determines whether this set and <paramref name="other"/> contain the same elements in O(1) time.
    /// </summary>
    /// <param name="other">The set to compare to this set.</param>
    /// <returns><see langword="true"/> if both sets contain the same elements; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SetEquals(SmallEnumSet<T> other)
    {
        ThrowIfTooLarge();
        return _bits == other._bits;
    }

    /// <summary>
    /// Determines whether this set and the specified collection contain the same elements.
    /// </summary>
    /// <param name="other">The collection to compare to this set.</param>
    /// <returns><see langword="true"/> if the sets contain the same elements; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    public bool SetEquals(IEnumerable<T> other)
    {
        ThrowIfTooLarge();
        return EnumSet<T>.BitmaskSetEquals(_bits, null, other);
    }

    /// <summary>
    /// Determines whether this set shares at least one element with <paramref name="other"/> in O(1) time.
    /// </summary>
    /// <param name="other">The set to compare to this set.</param>
    /// <returns><see langword="true"/> if the sets share at least one element; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Overlaps(SmallEnumSet<T> other)
    {
        ThrowIfTooLarge();
        return (_bits & other._bits) != 0;
    }

    /// <summary>
    /// Determines whether this set shares at least one element with the specified collection.
    /// </summary>
    /// <param name="other">The collection to compare to this set.</param>
    /// <returns><see langword="true"/> if this set and <paramref name="other"/> share at least one element; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    public bool Overlaps(IEnumerable<T> other)
    {
        ThrowIfTooLarge();
        return EnumSet<T>.BitmaskOverlaps(_bits, null, other);
    }

    /// <summary>
    /// Determines whether this set is a subset of <paramref name="other"/> in O(1) time.
    /// </summary>
    /// <param name="other">The set to compare to this set.</param>
    /// <returns><see langword="true"/> if all elements of this set are in <paramref name="other"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsSubsetOf(SmallEnumSet<T> other)
    {
        ThrowIfTooLarge();
        return (_bits & ~other._bits) == 0;
    }

    /// <summary>
    /// Determines whether this set is a subset of the specified collection.
    /// </summary>
    /// <param name="other">The collection to compare to this set.</param>
    /// <returns><see langword="true"/> if all elements of this set are in <paramref name="other"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    public bool IsSubsetOf(IEnumerable<T> other)
    {
        ThrowIfTooLarge();
        return EnumSet<T>.BitmaskIsSubsetOf(_bits, null, other);
    }

    /// <summary>
    /// Determines whether this set is a proper (strict) subset of <paramref name="other"/> in O(1) time.
    /// </summary>
    /// <param name="other">The set to compare to this set.</param>
    /// <returns><see langword="true"/> if this set is a proper subset of <paramref name="other"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsProperSubsetOf(SmallEnumSet<T> other)
    {
        ThrowIfTooLarge();
        return (_bits & ~other._bits) == 0 && _bits != other._bits;
    }

    /// <summary>
    /// Determines whether this set is a proper (strict) subset of the specified collection.
    /// </summary>
    /// <param name="other">The collection to compare to this set.</param>
    /// <returns><see langword="true"/> if this set is a proper subset of <paramref name="other"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    public bool IsProperSubsetOf(IEnumerable<T> other)
    {
        ThrowIfTooLarge();
        return EnumSet<T>.BitmaskIsProperSubsetOf(_bits, null, other);
    }

    /// <summary>
    /// Determines whether this set is a superset of <paramref name="other"/> in O(1) time.
    /// </summary>
    /// <param name="other">The set to compare to this set.</param>
    /// <returns><see langword="true"/> if this set contains all elements of <paramref name="other"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsSupersetOf(SmallEnumSet<T> other)
    {
        ThrowIfTooLarge();
        return (other._bits & ~_bits) == 0;
    }

    /// <summary>
    /// Determines whether this set is a superset of the specified collection.
    /// </summary>
    /// <param name="other">The collection to compare to this set.</param>
    /// <returns><see langword="true"/> if this set contains all elements of <paramref name="other"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    public bool IsSupersetOf(IEnumerable<T> other)
    {
        ThrowIfTooLarge();
        return EnumSet<T>.BitmaskIsSupersetOf(_bits, null, other);
    }

    /// <summary>
    /// Determines whether this set is a proper (strict) superset of <paramref name="other"/> in O(1) time.
    /// </summary>
    /// <param name="other">The set to compare to this set.</param>
    /// <returns><see langword="true"/> if this set is a proper superset of <paramref name="other"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsProperSupersetOf(SmallEnumSet<T> other)
    {
        ThrowIfTooLarge();
        return (other._bits & ~_bits) == 0 && _bits != other._bits;
    }

    /// <summary>
    /// Determines whether this set is a proper (strict) superset of the specified collection.
    /// </summary>
    /// <param name="other">The collection to compare to this set.</param>
    /// <returns><see langword="true"/> if this set is a proper superset of <paramref name="other"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    public bool IsProperSupersetOf(IEnumerable<T> other)
    {
        ThrowIfTooLarge();
        return EnumSet<T>.BitmaskIsProperSupersetOf(_bits, null, other);
    }

    /// <summary>
    /// Determines whether this set contains the same elements as <paramref name="other"/>.
    /// </summary>
    /// <param name="other">The set to compare with.</param>
    /// <returns><see langword="true"/> if both sets have identical bitmasks; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(SmallEnumSet<T> other)
    {
        ThrowIfTooLarge();
        return _bits == other._bits;
    }

    /// <summary>
    /// Determines whether the specified object is a <see cref="SmallEnumSet{T}"/> equal to this set.
    /// </summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns><see langword="true"/> if <paramref name="obj"/> is a <see cref="SmallEnumSet{T}"/> with the same elements; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    public override bool Equals(object? obj)
    {
        ThrowIfTooLarge();
        return obj is SmallEnumSet<T> other && _bits == other._bits;
    }

    /// <summary>
    /// Returns the hash code for this set.
    /// </summary>
    /// <returns>A 32-bit signed integer hash code derived from the underlying bitmask.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override int GetHashCode()
    {
        ThrowIfTooLarge();
        return _bits.GetHashCode();
    }

    /// <summary>
    /// Returns a string representation of the set in ascending numerical order, formatted as <c>"[]"</c> when empty or <c>"[Item1, Item2]"</c> when non-empty.
    /// </summary>
    /// <returns>A bracketed, comma-separated string of the enum member names in the set.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    public override string ToString()
    {
        ThrowIfTooLarge();
        return EnumSet<T>.FormatScalar(_bits);
    }

    /// <summary>
    /// Determines whether two <see cref="SmallEnumSet{T}"/> instances contain the same elements.
    /// </summary>
    /// <param name="left">The first set to compare.</param>
    /// <param name="right">The second set to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> and <paramref name="right"/> are equal; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(SmallEnumSet<T> left, SmallEnumSet<T> right)
    {
        ThrowIfTooLarge();
        return left._bits == right._bits;
    }

    /// <summary>
    /// Determines whether two <see cref="SmallEnumSet{T}"/> instances differ.
    /// </summary>
    /// <param name="left">The first set to compare.</param>
    /// <param name="right">The second set to compare.</param>
    /// <returns><see langword="true"/> if <paramref name="left"/> and <paramref name="right"/> are not equal; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator !=(SmallEnumSet<T> left, SmallEnumSet<T> right)
    {
        ThrowIfTooLarge();
        return left._bits != right._bits;
    }

    /// <summary>
    /// Returns a value-type enumerator that iterates through the set in ascending numerical order of the enum's underlying values.
    /// </summary>
    /// <returns>A <see cref="SmallEnumSet{T}.Enumerator"/> for this set.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> has more than 64 distinct defined values.</exception>
    public Enumerator GetEnumerator()
    {
        ThrowIfTooLarge();
        return new(_bits);
    }

    IEnumerator<T> IEnumerable<T>.GetEnumerator() =>
        GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() =>
        GetEnumerator();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void ThrowIfTooLarge()
    {
        if (EnumMetadata<T>.IsLarge)
            ThrowTooLarge();
    }

    [DoesNotReturn]
    private static void ThrowTooLarge() =>
        throw new NotSupportedException(
            $"SmallEnumSet<{typeof(T).Name}> supports enums with at most 64 distinct values, " +
            $"but '{typeof(T).Name}' has {EnumMetadata<T>.Values.Length}. Use EnumSet<{typeof(T).Name}> instead.");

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

    /// <summary>
    /// Enumerates the elements of a <see cref="SmallEnumSet{T}"/> in ascending numerical order without heap allocations.
    /// </summary>
    public struct Enumerator : IEnumerator<T>
    {
        private readonly ulong _initial;
        private ulong _remaining;
        private T _current;

        internal Enumerator(ulong bits)
        {
            _initial = bits;
            _remaining = bits;
            _current = default;
        }

        /// <summary>
        /// Gets the enum value at the current position of the enumerator.
        /// </summary>
        public readonly T Current => _current;

        readonly object IEnumerator.Current => _current;

        /// <summary>
        /// Advances the enumerator to the next element of the set.
        /// </summary>
        /// <returns><see langword="true"/> if the enumerator successfully advanced to the next element; otherwise, <see langword="false"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool MoveNext()
        {
            if (_remaining == 0)
                return false;

            var bit = BitOperations.TrailingZeroCount(_remaining);
            _remaining &= _remaining - 1;
            _current = EnumMetadata<T>.GetValueAt(bit);
            return true;
        }

        /// <summary>
        /// Resets the enumerator to its initial position before the first element.
        /// </summary>
        public void Reset()
        {
            _remaining = _initial;
            _current = default;
        }

        /// <summary>
        /// Releases resources used by the enumerator. This method is a no-op.
        /// </summary>
        public readonly void Dispose() { }
    }
}
