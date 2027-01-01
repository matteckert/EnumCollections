using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace EnumCollections;

public sealed class ReadOnlyEnumMap<TKey, TValue> : IReadOnlyDictionary<TKey, TValue>, IDictionary<TKey, TValue>
    where TKey : struct, Enum
{
    private readonly EnumMap<TKey, TValue> _map;

    public ReadOnlyEnumMap(EnumMap<TKey, TValue> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        _map = map;
    }

    internal EnumMap<TKey, TValue> Inner => _map;

    public int Count =>
        _map.Count;

    public TValue this[TKey key] =>
        _map[key];

    public EnumMap<TKey, TValue>.KeyCollection Keys =>
        _map.Keys;

    public EnumMap<TKey, TValue>.ValueCollection Values =>
        _map.Values;

    public bool ContainsKey(TKey key) =>
        _map.ContainsKey(key);

    public bool ContainsValue(TValue value) =>
        _map.ContainsValue(value);

    public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value) =>
        _map.TryGetValue(key, out value);

    public EnumSet<TKey> ToKeySet() =>
        _map.ToKeySet();

    public EnumMap<TKey, TValue>.Enumerator GetEnumerator() =>
        _map.GetEnumerator();

    IEnumerator<KeyValuePair<TKey, TValue>> IEnumerable<KeyValuePair<TKey, TValue>>.GetEnumerator() =>
        _map.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() =>
        _map.GetEnumerator();

    bool ICollection<KeyValuePair<TKey, TValue>>.IsReadOnly =>
        true;

    TValue IDictionary<TKey, TValue>.this[TKey key]
    {
        get => _map[key];
        set => throw new NotSupportedException("Collection is read-only.");
    }

    ICollection<TKey> IDictionary<TKey, TValue>.Keys =>
        _map.Keys;

    ICollection<TValue> IDictionary<TKey, TValue>.Values =>
        _map.Values;

    IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys =>
        _map.Keys;

    IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values =>
        _map.Values;

    bool ICollection<KeyValuePair<TKey, TValue>>.Contains(KeyValuePair<TKey, TValue> item) =>
        ((ICollection<KeyValuePair<TKey, TValue>>)_map).Contains(item);

    void ICollection<KeyValuePair<TKey, TValue>>.CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex) =>
        ((ICollection<KeyValuePair<TKey, TValue>>)_map).CopyTo(array, arrayIndex);

    void IDictionary<TKey, TValue>.Add(TKey key, TValue value) =>
        throw new NotSupportedException("Collection is read-only.");

    bool IDictionary<TKey, TValue>.Remove(TKey key) =>
        throw new NotSupportedException("Collection is read-only.");

    void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> item) =>
        throw new NotSupportedException("Collection is read-only.");

    bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> item) =>
        throw new NotSupportedException("Collection is read-only.");

    void ICollection<KeyValuePair<TKey, TValue>>.Clear() =>
        throw new NotSupportedException("Collection is read-only.");
}
