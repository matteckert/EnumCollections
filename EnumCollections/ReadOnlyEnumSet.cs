using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace EnumCollections;

/// <summary>
/// Represents a read-only live view over an <see cref="EnumSet{T}"/>.
/// </summary>
/// <typeparam name="T">The enum type of elements in the set.</typeparam>
/// <remarks>
/// Changes made to the underlying <see cref="EnumSet{T}"/> are immediately visible through this wrapper.
/// Mutating <see cref="ISet{T}"/> members are implemented explicitly and throw <see cref="NotSupportedException"/>.
/// </remarks>
[DebuggerTypeProxy(typeof(EnumSetDebugView<>))]
[DebuggerDisplay("Count = {Count}")]
public sealed class ReadOnlyEnumSet<T> : IReadOnlySet<T>, ISet<T>, IEnumBitmask<T>
    where T : struct, Enum
{
    private readonly EnumSet<T> _set;

    /// <summary>
    /// Initializes a new read-only wrapper around the specified <see cref="EnumSet{T}"/>.
    /// </summary>
    /// <param name="set">The underlying enum set to wrap.</param>
    /// <exception cref="ArgumentNullException"><paramref name="set"/> is <see langword="null"/>.</exception>
    public ReadOnlyEnumSet(EnumSet<T> set)
    {
        ArgumentNullException.ThrowIfNull(set);
        _set = set;
    }

    internal EnumSet<T> Inner => _set;

    ulong IEnumBitmask<T>.Scalar => _set.Scalar;
    ulong[]? IEnumBitmask<T>.Buckets => _set.Buckets;

    /// <summary>
    /// Gets the number of elements in the set.
    /// </summary>
    public int Count =>
        _set.Count;

    /// <summary>
    /// Gets a value indicating whether the set contains no elements.
    /// </summary>
    public bool IsEmpty =>
        _set.IsEmpty;

    /// <summary>
    /// Determines whether the set contains the specified enum value.
    /// </summary>
    /// <param name="item">The enum value to locate. Undefined values return <see langword="false"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="item"/> is present in the set; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Contains(T item) =>
        _set.Contains(item);

    /// <summary>
    /// Copies the elements of the set to an array in ascending numerical order, starting at the specified array index.
    /// </summary>
    /// <param name="array">The destination array.</param>
    /// <param name="arrayIndex">The zero-based index in <paramref name="array"/> at which copying begins.</param>
    /// <exception cref="ArgumentNullException"><paramref name="array"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="arrayIndex"/> is less than 0.</exception>
    /// <exception cref="ArgumentException">The number of elements in the set exceeds the available space from <paramref name="arrayIndex"/> to the end of <paramref name="array"/>.</exception>
    public void CopyTo(T[] array, int arrayIndex) =>
        _set.CopyTo(array, arrayIndex);

    /// <summary>
    /// Determines whether this set and the specified collection contain the same elements.
    /// </summary>
    /// <param name="other">The collection to compare to this set.</param>
    /// <returns><see langword="true"/> if the sets contain the same elements; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    public bool SetEquals(IEnumerable<T> other) =>
        _set.SetEquals(other);

    /// <summary>
    /// Determines whether this set shares at least one element with the specified collection.
    /// </summary>
    /// <param name="other">The collection to compare to this set.</param>
    /// <returns><see langword="true"/> if this set and <paramref name="other"/> share at least one element; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    public bool Overlaps(IEnumerable<T> other) =>
        _set.Overlaps(other);

    /// <summary>
    /// Determines whether this set is a subset of the specified collection.
    /// </summary>
    /// <param name="other">The collection to compare to this set.</param>
    /// <returns><see langword="true"/> if all elements of this set are in <paramref name="other"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    public bool IsSubsetOf(IEnumerable<T> other) =>
        _set.IsSubsetOf(other);

    /// <summary>
    /// Determines whether this set is a proper (strict) subset of the specified collection.
    /// </summary>
    /// <param name="other">The collection to compare to this set.</param>
    /// <returns><see langword="true"/> if this set is a proper subset of <paramref name="other"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    public bool IsProperSubsetOf(IEnumerable<T> other) =>
        _set.IsProperSubsetOf(other);

    /// <summary>
    /// Determines whether this set is a superset of the specified collection.
    /// </summary>
    /// <param name="other">The collection to compare to this set.</param>
    /// <returns><see langword="true"/> if this set contains all elements of <paramref name="other"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    public bool IsSupersetOf(IEnumerable<T> other) =>
        _set.IsSupersetOf(other);

    /// <summary>
    /// Determines whether this set is a proper (strict) superset of the specified collection.
    /// </summary>
    /// <param name="other">The collection to compare to this set.</param>
    /// <returns><see langword="true"/> if this set is a proper superset of <paramref name="other"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    public bool IsProperSupersetOf(IEnumerable<T> other) =>
        _set.IsProperSupersetOf(other);

    /// <summary>
    /// Returns a string representation of the set in ascending numerical order, formatted as <c>"[]"</c> when empty or <c>"[Item1, Item2]"</c> when non-empty.
    /// </summary>
    /// <returns>A bracketed, comma-separated string of the enum member names in the set.</returns>
    public override string ToString() =>
        _set.ToString();

    /// <summary>
    /// Returns a value-type enumerator that iterates through the set in ascending numerical order of the enum's underlying values.
    /// </summary>
    /// <returns>An <see cref="EnumSet{T}.Enumerator"/> for this set.</returns>
    public EnumSet<T>.Enumerator GetEnumerator() =>
        _set.GetEnumerator();

    IEnumerator<T> IEnumerable<T>.GetEnumerator() =>
        _set.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() =>
        _set.GetEnumerator();

    bool ICollection<T>.IsReadOnly =>
        true;

    bool ISet<T>.Add(T item) =>
        throw new NotSupportedException("Collection is read-only.");

    void ICollection<T>.Add(T item) =>
        throw new NotSupportedException("Collection is read-only.");

    bool ICollection<T>.Remove(T item) =>
        throw new NotSupportedException("Collection is read-only.");

    void ICollection<T>.Clear() =>
        throw new NotSupportedException("Collection is read-only.");

    void ISet<T>.UnionWith(IEnumerable<T> other) =>
        throw new NotSupportedException("Collection is read-only.");

    void ISet<T>.IntersectWith(IEnumerable<T> other) =>
        throw new NotSupportedException("Collection is read-only.");

    void ISet<T>.ExceptWith(IEnumerable<T> other) =>
        throw new NotSupportedException("Collection is read-only.");

    void ISet<T>.SymmetricExceptWith(IEnumerable<T> other) =>
        throw new NotSupportedException("Collection is read-only.");
}
