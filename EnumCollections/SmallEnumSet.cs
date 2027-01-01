using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace EnumCollections;

public static class SmallEnumSet
{
    public static SmallEnumSet<T> Create<T>(ReadOnlySpan<T> items) where T : struct, Enum =>
        new(items);

    public static SmallEnumSet<T> NoneOf<T>() where T : struct, Enum =>
        SmallEnumSet<T>.Empty;

    public static SmallEnumSet<T> AllOf<T>() where T : struct, Enum =>
        SmallEnumSet<T>.All;

    public static SmallEnumSet<T> ComplementOf<T>(SmallEnumSet<T> set) where T : struct, Enum =>
        set.Complement();

    public static SmallEnumSet<T> Range<T>(T from, T to) where T : struct, Enum =>
        SmallEnumSet<T>.Range(from, to);

    public static SmallEnumSet<T> Of<T>(params ReadOnlySpan<T> items) where T : struct, Enum =>
        new(items);

    public static SmallEnumSet<T> Of<T>(IEnumerable<T> items) where T : struct, Enum =>
        new(items);
}

[CollectionBuilder(typeof(SmallEnumSet), nameof(SmallEnumSet.Create))]
public readonly struct SmallEnumSet<T> : IReadOnlySet<T>, IEquatable<SmallEnumSet<T>>, IEnumBitmask<T>
    where T : struct, Enum
{
    private readonly ulong _bits;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private SmallEnumSet(ulong bits) =>
        _bits = bits;

    public SmallEnumSet()
    {
        ThrowIfTooLarge();
        _bits = 0;
    }

    public SmallEnumSet(params ReadOnlySpan<T> items)
    {
        ThrowIfTooLarge();
        var bits = 0UL;
        foreach (var item in items)
            bits |= 1UL << GetBitPositionOrThrow(item);
        _bits = bits;
    }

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

    public static SmallEnumSet<T> Empty
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            ThrowIfTooLarge();
            return default;
        }
    }

    public static SmallEnumSet<T> All
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            ThrowIfTooLarge();
            return new(EnumMetadata<T>.LastBucketMask);
        }
    }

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

    public static SmallEnumSet<T> FromEnumSet(EnumSet<T> set)
    {
        ArgumentNullException.ThrowIfNull(set);
        ThrowIfTooLarge();
        return new(set.Scalar);
    }

    public EnumSet<T> ToEnumSet()
    {
        ThrowIfTooLarge();
        return new(_bits);
    }

    public int Count
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            ThrowIfTooLarge();
            return BitOperations.PopCount(_bits);
        }
    }

    public bool IsEmpty
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            ThrowIfTooLarge();
            return _bits == 0;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Contains(T item)
    {
        ThrowIfTooLarge();
        return EnumMetadata<T>.TryGetBitPosition(item, out var bit) && (_bits & (1UL << bit)) != 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SmallEnumSet<T> Add(T item)
    {
        ThrowIfTooLarge();
        var bit = GetBitPositionOrThrow(item);
        return new(_bits | (1UL << bit));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SmallEnumSet<T> Remove(T item)
    {
        ThrowIfTooLarge();
        if (!EnumMetadata<T>.TryGetBitPosition(item, out var bit))
            return this;
        return new(_bits & ~(1UL << bit));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SmallEnumSet<T> Union(SmallEnumSet<T> other)
    {
        ThrowIfTooLarge();
        return new(_bits | other._bits);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SmallEnumSet<T> Intersect(SmallEnumSet<T> other)
    {
        ThrowIfTooLarge();
        return new(_bits & other._bits);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SmallEnumSet<T> Except(SmallEnumSet<T> other)
    {
        ThrowIfTooLarge();
        return new(_bits & ~other._bits);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SmallEnumSet<T> SymmetricExcept(SmallEnumSet<T> other)
    {
        ThrowIfTooLarge();
        return new(_bits ^ other._bits);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SmallEnumSet<T> Complement()
    {
        ThrowIfTooLarge();
        return new(~_bits & EnumMetadata<T>.LastBucketMask);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SmallEnumSet<T> operator |(SmallEnumSet<T> left, SmallEnumSet<T> right) =>
        left.Union(right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SmallEnumSet<T> operator &(SmallEnumSet<T> left, SmallEnumSet<T> right) =>
        left.Intersect(right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SmallEnumSet<T> operator -(SmallEnumSet<T> left, SmallEnumSet<T> right) =>
        left.Except(right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SmallEnumSet<T> operator ^(SmallEnumSet<T> left, SmallEnumSet<T> right) =>
        left.SymmetricExcept(right);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SmallEnumSet<T> operator ~(SmallEnumSet<T> set) =>
        set.Complement();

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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SetEquals(SmallEnumSet<T> other)
    {
        ThrowIfTooLarge();
        return _bits == other._bits;
    }

    public bool SetEquals(IEnumerable<T> other)
    {
        ThrowIfTooLarge();
        return EnumSet<T>.BitmaskSetEquals(_bits, null, other);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Overlaps(SmallEnumSet<T> other)
    {
        ThrowIfTooLarge();
        return (_bits & other._bits) != 0;
    }

    public bool Overlaps(IEnumerable<T> other)
    {
        ThrowIfTooLarge();
        return EnumSet<T>.BitmaskOverlaps(_bits, null, other);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsSubsetOf(SmallEnumSet<T> other)
    {
        ThrowIfTooLarge();
        return (_bits & ~other._bits) == 0;
    }

    public bool IsSubsetOf(IEnumerable<T> other)
    {
        ThrowIfTooLarge();
        return EnumSet<T>.BitmaskIsSubsetOf(_bits, null, other);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsProperSubsetOf(SmallEnumSet<T> other)
    {
        ThrowIfTooLarge();
        return (_bits & ~other._bits) == 0 && _bits != other._bits;
    }

    public bool IsProperSubsetOf(IEnumerable<T> other)
    {
        ThrowIfTooLarge();
        return EnumSet<T>.BitmaskIsProperSubsetOf(_bits, null, other);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsSupersetOf(SmallEnumSet<T> other)
    {
        ThrowIfTooLarge();
        return (other._bits & ~_bits) == 0;
    }

    public bool IsSupersetOf(IEnumerable<T> other)
    {
        ThrowIfTooLarge();
        return EnumSet<T>.BitmaskIsSupersetOf(_bits, null, other);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsProperSupersetOf(SmallEnumSet<T> other)
    {
        ThrowIfTooLarge();
        return (other._bits & ~_bits) == 0 && _bits != other._bits;
    }

    public bool IsProperSupersetOf(IEnumerable<T> other)
    {
        ThrowIfTooLarge();
        return EnumSet<T>.BitmaskIsProperSupersetOf(_bits, null, other);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(SmallEnumSet<T> other)
    {
        ThrowIfTooLarge();
        return _bits == other._bits;
    }

    public override bool Equals(object? obj)
    {
        ThrowIfTooLarge();
        return obj is SmallEnumSet<T> other && _bits == other._bits;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override int GetHashCode()
    {
        ThrowIfTooLarge();
        return _bits.GetHashCode();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(SmallEnumSet<T> left, SmallEnumSet<T> right)
    {
        ThrowIfTooLarge();
        return left._bits == right._bits;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator !=(SmallEnumSet<T> left, SmallEnumSet<T> right)
    {
        ThrowIfTooLarge();
        return left._bits != right._bits;
    }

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
    private static void ThrowIfTooLarge()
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

        public readonly T Current => _current;

        readonly object IEnumerator.Current => _current;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool MoveNext()
        {
            if (_remaining == 0)
                return false;

            var bit = BitOperations.TrailingZeroCount(_remaining);
            _remaining &= _remaining - 1;
            _current = EnumMetadata<T>.Values[bit];
            return true;
        }

        public void Reset()
        {
            _remaining = _initial;
            _current = default;
        }

        public readonly void Dispose() { }
    }
}
