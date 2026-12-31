using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace EnumCollections;

public static class EnumSet
{
    public static EnumSet<T> Create<T>(ReadOnlySpan<T> items) where T : struct, Enum =>
        new(items);

    public static EnumSet<T> Of<T>(params ReadOnlySpan<T> items) where T : struct, Enum =>
        new(items);

    public static EnumSet<T> Of<T>(IEnumerable<T> items) where T : struct, Enum =>
        new(items);
}

[CollectionBuilder(typeof(EnumSet), nameof(EnumSet.Create))]
public class EnumSet<T> : ISet<T>, IReadOnlySet<T> where T : struct, Enum
{
    private static readonly bool IsLarge = Enum.GetValues<T>().Distinct().Count() > 64;

    private readonly ISet<T> _set;

    public EnumSet() =>
        _set = InitializeEnumSet(ReadOnlySpan<T>.Empty);

    public EnumSet(params ReadOnlySpan<T> items) =>
        _set = InitializeEnumSet(items);

    public EnumSet(IEnumerable<T> items) =>
        _set = InitializeEnumSet(items);

    IEnumerator IEnumerable.GetEnumerator() =>
        GetEnumerator();

    void ICollection<T>.Add(T item) =>
        Add(item);

    public bool IsReadOnly =>
        _set.IsReadOnly;

    public IEnumerator<T> GetEnumerator() =>
        _set.GetEnumerator();

    public void ExceptWith(IEnumerable<T> other) =>
        _set.ExceptWith(Unwrap(other));

    public void IntersectWith(IEnumerable<T> other) =>
        _set.IntersectWith(Unwrap(other));

    public bool IsProperSubsetOf(IEnumerable<T> other) =>
        _set.IsProperSubsetOf(Unwrap(other));

    public bool IsProperSupersetOf(IEnumerable<T> other) =>
        _set.IsProperSupersetOf(Unwrap(other));

    public bool IsSubsetOf(IEnumerable<T> other) =>
        _set.IsSubsetOf(Unwrap(other));

    public bool IsSupersetOf(IEnumerable<T> other) =>
        _set.IsSupersetOf(Unwrap(other));

    public bool Overlaps(IEnumerable<T> other) =>
        _set.Overlaps(Unwrap(other));

    public bool SetEquals(IEnumerable<T> other) =>
        _set.SetEquals(Unwrap(other));

    public void SymmetricExceptWith(IEnumerable<T> other) =>
        _set.SymmetricExceptWith(Unwrap(other));

    public void UnionWith(IEnumerable<T> other) =>
        _set.UnionWith(Unwrap(other));

    public bool Add(T item) =>
        _set.Add(item);

    public void Clear() =>
        _set.Clear();

    public bool Contains(T item) =>
        _set.Contains(item);

    public void CopyTo(T[] array, int arrayIndex) =>
        _set.CopyTo(array, arrayIndex);

    public bool Remove(T item) =>
        _set.Remove(item);

    public int Count =>
        _set.Count;

    private static IEnumerable<T> Unwrap(IEnumerable<T> other) =>
        other is EnumSet<T> wrapper ? wrapper._set : other;

    private static ISet<T> InitializeEnumSet(ReadOnlySpan<T> items) =>
        IsLarge ? new ArrayEnumSet<T>(items) : new ScalarEnumSet<T>(items);

    private static ISet<T> InitializeEnumSet(IEnumerable<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);
        var unwrapped = Unwrap(other);
        return IsLarge ? new ArrayEnumSet<T>(unwrapped) : new ScalarEnumSet<T>(unwrapped);
    }
}
