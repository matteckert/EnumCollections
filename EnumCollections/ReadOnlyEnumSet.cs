using System;
using System.Collections;
using System.Collections.Generic;

namespace EnumCollections;

public sealed class ReadOnlyEnumSet<T> : IReadOnlySet<T>, ISet<T>, IEnumBitmask<T>
    where T : struct, Enum
{
    private readonly EnumSet<T> _set;

    public ReadOnlyEnumSet(EnumSet<T> set)
    {
        ArgumentNullException.ThrowIfNull(set);
        _set = set;
    }

    internal EnumSet<T> Inner => _set;

    ulong IEnumBitmask<T>.Scalar => _set.Scalar;
    ulong[]? IEnumBitmask<T>.Buckets => _set.Buckets;

    public int Count =>
        _set.Count;

    public bool Contains(T item) =>
        _set.Contains(item);

    public void CopyTo(T[] array, int arrayIndex) =>
        _set.CopyTo(array, arrayIndex);

    public bool SetEquals(IEnumerable<T> other) =>
        _set.SetEquals(other);

    public bool Overlaps(IEnumerable<T> other) =>
        _set.Overlaps(other);

    public bool IsSubsetOf(IEnumerable<T> other) =>
        _set.IsSubsetOf(other);

    public bool IsProperSubsetOf(IEnumerable<T> other) =>
        _set.IsProperSubsetOf(other);

    public bool IsSupersetOf(IEnumerable<T> other) =>
        _set.IsSupersetOf(other);

    public bool IsProperSupersetOf(IEnumerable<T> other) =>
        _set.IsProperSupersetOf(other);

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
