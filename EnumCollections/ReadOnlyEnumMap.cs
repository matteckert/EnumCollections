using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace EnumCollections;

/// <summary>
/// Represents a read-only live view over an <see cref="EnumMap{TKey, TValue}"/>.
/// </summary>
/// <typeparam name="TKey">The enum type of keys in the map.</typeparam>
/// <typeparam name="TValue">The type of values in the map.</typeparam>
/// <remarks>
/// Changes made to the underlying <see cref="EnumMap{TKey, TValue}"/> are immediately visible through this wrapper.
/// Mutating <see cref="IDictionary{TKey, TValue}"/> members are implemented explicitly and throw <see cref="NotSupportedException"/>.
/// </remarks>
[DebuggerTypeProxy(typeof(EnumMapDebugView<,>))]
[DebuggerDisplay("Count = {Count}")]
public sealed class ReadOnlyEnumMap<TKey, TValue> : IReadOnlyDictionary<TKey, TValue>, IDictionary<TKey, TValue>
    where TKey : struct, Enum
{
    private readonly EnumMap<TKey, TValue> _map;

    /// <summary>
    /// Initializes a new read-only wrapper around the specified <see cref="EnumMap{TKey, TValue}"/>.
    /// </summary>
    /// <param name="map">The underlying enum map to wrap.</param>
    /// <exception cref="ArgumentNullException"><paramref name="map"/> is <see langword="null"/>.</exception>
    public ReadOnlyEnumMap(EnumMap<TKey, TValue> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        _map = map;
    }

    internal EnumMap<TKey, TValue> Inner => _map;

    /// <summary>
    /// Gets the number of key/value pairs in the map.
    /// </summary>
    public int Count =>
        _map.Count;

    /// <summary>
    /// Gets a value indicating whether the map contains no key/value pairs.
    /// </summary>
    public bool IsEmpty =>
        _map.IsEmpty;

    /// <summary>
    /// Gets the value associated with the specified enum key.
    /// </summary>
    /// <param name="key">The enum key whose value to retrieve.</param>
    /// <returns>The value associated with <paramref name="key"/>.</returns>
    /// <exception cref="KeyNotFoundException"><paramref name="key"/> is not present in the map.</exception>
    public TValue this[TKey key]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _map[key];
    }

    /// <summary>
    /// Gets a read-only collection containing the keys in the map.
    /// </summary>
    public EnumMap<TKey, TValue>.KeyCollection Keys =>
        _map.Keys;

    /// <summary>
    /// Gets a read-only collection containing the values in the map.
    /// </summary>
    public EnumMap<TKey, TValue>.ValueCollection Values =>
        _map.Values;

    /// <summary>
    /// Determines whether the map contains the specified enum key.
    /// </summary>
    /// <param name="key">The enum key to locate. Undefined values return <see langword="false"/>.</param>
    /// <returns><see langword="true"/> if the map contains an entry with <paramref name="key"/>; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ContainsKey(TKey key) =>
        _map.ContainsKey(key);

    /// <summary>
    /// Determines whether the map contains a specific value using <see cref="EqualityComparer{T}.Default"/>.
    /// </summary>
    /// <param name="value">The value to locate.</param>
    /// <returns><see langword="true"/> if an entry with <paramref name="value"/> is found; otherwise, <see langword="false"/>.</returns>
    public bool ContainsValue(TValue value) =>
        _map.ContainsValue(value);

    /// <summary>
    /// Gets the value associated with the specified enum key.
    /// </summary>
    /// <param name="key">The enum key whose value to retrieve.</param>
    /// <param name="value">When this method returns, contains the value associated with <paramref name="key"/> if found; otherwise, the default value for <typeparamref name="TValue"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="key"/> was found; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value) =>
        _map.TryGetValue(key, out value);

    /// <summary>
    /// Creates an independent <see cref="EnumSet{T}"/> snapshot containing the current keys of the map.
    /// </summary>
    /// <returns>A new <see cref="EnumSet{T}"/> populated with the map's keys.</returns>
    public EnumSet<TKey> ToKeySet() =>
        _map.ToKeySet();

    /// <summary>
    /// Creates an immutable <see cref="SmallEnumSet{T}"/> snapshot containing the current keys of the map in O(1) time.
    /// </summary>
    /// <returns>A <see cref="SmallEnumSet{T}"/> containing the map's keys.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="TKey"/> has more than 64 distinct defined values.</exception>
    public SmallEnumSet<TKey> ToSmallKeySet() =>
        _map.ToSmallKeySet();

    /// <summary>
    /// Returns a value-type enumerator that iterates through the map in ascending numerical order of the keys' underlying values.
    /// </summary>
    /// <returns>An <see cref="EnumMap{TKey, TValue}.Enumerator"/> for this map.</returns>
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
