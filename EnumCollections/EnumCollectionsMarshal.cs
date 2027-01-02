using System;
using System.Runtime.CompilerServices;

namespace EnumCollections;

/// <summary>
/// An unsafe class that provides a set of methods to access the underlying data representations of enum collections.
/// </summary>
/// <remarks>
/// Mirrors <see cref="System.Runtime.InteropServices.CollectionsMarshal"/> for <see cref="EnumMap{TKey, TValue}"/>,
/// enabling single-lookup in-place reads and mutations without extra copies or redundant lookups.
/// </remarks>
public static class EnumCollectionsMarshal
{
    /// <summary>
    /// Gets either a ref to a <typeparamref name="TValue"/> in the <see cref="EnumMap{TKey, TValue}"/> or a ref null if it does not exist in the <paramref name="map"/>.
    /// </summary>
    /// <typeparam name="TKey">The enum type of keys in the map.</typeparam>
    /// <typeparam name="TValue">The type of values in the map.</typeparam>
    /// <param name="map">The map to get the ref to <typeparamref name="TValue"/> from.</param>
    /// <param name="key">The enum key used for lookup. Undefined values are treated as absent.</param>
    /// <returns>
    /// A reference to the value associated with <paramref name="key"/> if present; otherwise, a null reference
    /// (which can be checked via <see cref="Unsafe.IsNullRef{T}(ref readonly T)"/>).
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="map"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// Callers can check whether <paramref name="key"/> was present by testing <c>Unsafe.IsNullRef(ref value)</c>.
    /// Because <see cref="EnumMap{TKey, TValue}"/> stores values in a fixed-size backing array that never resizes,
    /// the returned reference remains valid while the entry stays in the map. However, callers should not read or write
    /// the returned reference after the entry is removed via <see cref="EnumMap{TKey, TValue}.Remove(TKey)"/>,
    /// <see cref="EnumMap{TKey, TValue}.Remove(TKey, out TValue)"/>, or <see cref="EnumMap{TKey, TValue}.Clear"/>.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ref TValue GetValueRefOrNullRef<TKey, TValue>(EnumMap<TKey, TValue> map, TKey key)
        where TKey : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(map);
        return ref map.GetValueRefOrNullRef(key);
    }

    /// <summary>
    /// Gets a ref to a <typeparamref name="TValue"/> in the <see cref="EnumMap{TKey, TValue}"/>, adding a new entry with a default value if the key does not exist in the <paramref name="map"/>.
    /// </summary>
    /// <typeparam name="TKey">The enum type of keys in the map.</typeparam>
    /// <typeparam name="TValue">The type of values in the map.</typeparam>
    /// <param name="map">The map to get the ref to <typeparamref name="TValue"/> from.</param>
    /// <param name="key">The enum key used for lookup.</param>
    /// <param name="exists">Whether or not a new entry for the given key was added to the map (<see langword="true"/> if the key was already present; <see langword="false"/> if a new entry was added).</param>
    /// <returns>A reference to the existing or newly added value slot associated with <paramref name="key"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="map"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="key"/> is not a defined member of <typeparamref name="TKey"/>.</exception>
    /// <remarks>
    /// If <paramref name="key"/> is already present, <paramref name="exists"/> is set to <see langword="true"/> and active enumerators are not invalidated.
    /// If <paramref name="key"/> is absent, a new entry initialized to <see langword="default"/> is inserted, <paramref name="exists"/> is set to <see langword="false"/>, and active enumerators are invalidated.
    /// Callers should not read or write the returned reference after the entry is removed via <see cref="EnumMap{TKey, TValue}.Remove(TKey)"/>,
    /// <see cref="EnumMap{TKey, TValue}.Remove(TKey, out TValue)"/>, or <see cref="EnumMap{TKey, TValue}.Clear"/>.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ref TValue GetValueRefOrAddDefault<TKey, TValue>(EnumMap<TKey, TValue> map, TKey key, out bool exists)
        where TKey : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(map);
        return ref map.GetValueRefOrAddDefault(key, out exists);
    }
}
