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
/// Represents a mutable, array- and bitmask-backed dictionary keyed by enum values.
/// </summary>
/// <typeparam name="TKey">The enum type of keys in the map.</typeparam>
/// <typeparam name="TValue">The type of values in the map.</typeparam>
/// <remarks>
/// Key presence is tracked via a compact bitmask (a single 64-bit integer for enums with at most 64 distinct values)
/// and values are stored in a dense array indexed by enum ordinal for O(1) lookups without hashing.
/// Enum aliases sharing the same underlying numeric value are treated as equivalent keys.
/// Enumeration yields entries in ascending numerical order of the keys' underlying values.
/// </remarks>
[DebuggerTypeProxy(typeof(EnumMapDebugView<,>))]
[DebuggerDisplay("Count = {Count}")]
public class EnumMap<TKey, TValue> : IDictionary<TKey, TValue>, IReadOnlyDictionary<TKey, TValue>
    where TKey : struct, Enum
{
    private ulong _scalar;
    private readonly ulong[]? _array;
    private readonly TValue[] _values;
    private int _version;
    private KeyCollection? _keys;
    private ValueCollection? _valuesCollection;

    /// <summary>
    /// Initializes a new empty <see cref="EnumMap{TKey, TValue}"/>.
    /// </summary>
    public EnumMap()
    {
        if (EnumMetadata<TKey>.IsLarge)
            _array = new ulong[EnumMetadata<TKey>.BucketCount];

        _values = EnumMetadata<TKey>.Values.Length == 0
            ? []
            : new TValue[EnumMetadata<TKey>.Values.Length];
    }

    /// <summary>
    /// Initializes a new <see cref="EnumMap{TKey, TValue}"/> containing a shallow copy of the entries in <paramref name="other"/>.
    /// </summary>
    /// <param name="other">The enum map to copy entries from.</param>
    /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
    public EnumMap(EnumMap<TKey, TValue> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (EnumMetadata<TKey>.IsLarge)
        {
            _array = new ulong[EnumMetadata<TKey>.BucketCount];
            Array.Copy(other._array!, _array, _array.Length);
        }
        else
        {
            _scalar = other._scalar;
        }

        if (other._values.Length == 0)
        {
            _values = [];
        }
        else
        {
            _values = new TValue[other._values.Length];
            Array.Copy(other._values, _values, _values.Length);
        }
    }

    /// <summary>
    /// Initializes a new <see cref="EnumMap{TKey, TValue}"/> populated with entries from the specified dictionary.
    /// </summary>
    /// <param name="dictionary">The dictionary whose entries are copied into the new map.</param>
    /// <exception cref="ArgumentNullException"><paramref name="dictionary"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A key in <paramref name="dictionary"/> is not a defined member of <typeparamref name="TKey"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="dictionary"/> contains duplicate keys (including enum aliases with the same numeric value).</exception>
    public EnumMap(IDictionary<TKey, TValue> dictionary)
    {
        ArgumentNullException.ThrowIfNull(dictionary);

        var otherMap = dictionary as EnumMap<TKey, TValue>
            ?? (dictionary as ReadOnlyEnumMap<TKey, TValue>)?.Inner;

        if (otherMap is not null)
        {
            if (EnumMetadata<TKey>.IsLarge)
            {
                _array = new ulong[EnumMetadata<TKey>.BucketCount];
                Array.Copy(otherMap._array!, _array, _array.Length);
            }
            else
            {
                _scalar = otherMap._scalar;
            }

            if (otherMap._values.Length == 0)
            {
                _values = [];
            }
            else
            {
                _values = new TValue[otherMap._values.Length];
                Array.Copy(otherMap._values, _values, _values.Length);
            }

            return;
        }

        if (EnumMetadata<TKey>.IsLarge)
            _array = new ulong[EnumMetadata<TKey>.BucketCount];

        _values = EnumMetadata<TKey>.Values.Length == 0
            ? []
            : new TValue[EnumMetadata<TKey>.Values.Length];

        foreach (var kvp in dictionary)
            Add(kvp.Key, kvp.Value);
    }

    /// <summary>
    /// Initializes a new <see cref="EnumMap{TKey, TValue}"/> populated with entries from the specified sequence.
    /// </summary>
    /// <param name="collection">The sequence of key/value pairs to copy into the new map.</param>
    /// <exception cref="ArgumentNullException"><paramref name="collection"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A key in <paramref name="collection"/> is not a defined member of <typeparamref name="TKey"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="collection"/> contains duplicate keys (including enum aliases with the same numeric value).</exception>
    public EnumMap(IEnumerable<KeyValuePair<TKey, TValue>> collection)
    {
        ArgumentNullException.ThrowIfNull(collection);

        var otherMap = collection as EnumMap<TKey, TValue>
            ?? (collection as ReadOnlyEnumMap<TKey, TValue>)?.Inner;

        if (otherMap is not null)
        {
            if (EnumMetadata<TKey>.IsLarge)
            {
                _array = new ulong[EnumMetadata<TKey>.BucketCount];
                Array.Copy(otherMap._array!, _array, _array.Length);
            }
            else
            {
                _scalar = otherMap._scalar;
            }

            if (otherMap._values.Length == 0)
            {
                _values = [];
            }
            else
            {
                _values = new TValue[otherMap._values.Length];
                Array.Copy(otherMap._values, _values, _values.Length);
            }

            return;
        }

        if (EnumMetadata<TKey>.IsLarge)
            _array = new ulong[EnumMetadata<TKey>.BucketCount];

        _values = EnumMetadata<TKey>.Values.Length == 0
            ? []
            : new TValue[EnumMetadata<TKey>.Values.Length];

        foreach (var kvp in collection)
            Add(kvp.Key, kvp.Value);
    }

    /// <summary>
    /// Gets the number of key/value pairs in the map.
    /// </summary>
    public int Count
    {
        get
        {
            if (!EnumMetadata<TKey>.IsLarge)
                return BitOperations.PopCount(_scalar);

            var count = 0;
            foreach (var bucket in _array!)
                count += BitOperations.PopCount(bucket);
            return count;
        }
    }

    /// <summary>
    /// Gets a value indicating whether the map contains no key/value pairs.
    /// </summary>
    /// <remarks>
    /// Executes in O(1) time for enums with at most 64 distinct values, or short-circuits on the first non-empty bucket for larger enums.
    /// </remarks>
    public bool IsEmpty
    {
        get
        {
            if (!EnumMetadata<TKey>.IsLarge)
                return _scalar == 0;

            foreach (var bucket in _array!)
                if (bucket != 0)
                    return false;
            return true;
        }
    }

    /// <summary>
    /// Gets a value indicating whether the map is read-only. Always returns <see langword="false"/>.
    /// </summary>
    public bool IsReadOnly =>
        false;

    /// <summary>
    /// Gets or sets the value associated with the specified enum key.
    /// </summary>
    /// <param name="key">The enum key of the value to get or set.</param>
    /// <returns>The value associated with <paramref name="key"/>.</returns>
    /// <exception cref="KeyNotFoundException">On get, <paramref name="key"/> is not present in the map.</exception>
    /// <exception cref="ArgumentOutOfRangeException">On set, <paramref name="key"/> is not a defined member of <typeparamref name="TKey"/>.</exception>
    public TValue this[TKey key]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            if (!EnumMetadata<TKey>.TryGetBitPosition(key, out var bit) || !IsBitSet(bit))
                ThrowKeyNotFound(key);

            Debug.Assert((uint)bit < (uint)_values.Length);
            return Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_values), (nint)(uint)bit);
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        set
        {
            if (!EnumMetadata<TKey>.TryGetBitPosition(key, out var bit))
                ThrowUndefinedKey(key);

            SetBit(bit);
            _values[(uint)bit] = value;
            _version++;
        }
    }

    /// <summary>
    /// Gets a read-only live collection containing the keys in the map.
    /// </summary>
    public KeyCollection Keys =>
        _keys ??= new KeyCollection(this);

    /// <summary>
    /// Gets a read-only live collection containing the values in the map.
    /// </summary>
    public ValueCollection Values =>
        _valuesCollection ??= new ValueCollection(this);

    ICollection<TKey> IDictionary<TKey, TValue>.Keys =>
        Keys;

    ICollection<TValue> IDictionary<TKey, TValue>.Values =>
        Values;

    IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys =>
        Keys;

    IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values =>
        Values;

    /// <summary>
    /// Adds the specified key and value to the map.
    /// </summary>
    /// <param name="key">The enum key to add.</param>
    /// <param name="value">The value to associate with <paramref name="key"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="key"/> is not a defined member of <typeparamref name="TKey"/>.</exception>
    /// <exception cref="ArgumentException">An entry with <paramref name="key"/> already exists in the map.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Add(TKey key, TValue value)
    {
        if (!EnumMetadata<TKey>.TryGetBitPosition(key, out var bit))
            ThrowUndefinedKey(key);

        var mask = 1UL << bit;
        if (!EnumMetadata<TKey>.IsLarge)
        {
            var prev = _scalar;
            if ((prev & mask) != 0)
                ThrowDuplicateKey(key);

            _scalar = prev | mask;
        }
        else
        {
            var array = _array!;
            var bucket = (uint)bit >> 6;
            var prev = array[bucket];
            if ((prev & mask) != 0)
                ThrowDuplicateKey(key);

            array[bucket] = prev | mask;
        }

        _values[(uint)bit] = value;
        _version++;
    }

    /// <summary>
    /// Attempts to add the specified key and value to the map.
    /// </summary>
    /// <param name="key">The enum key to add.</param>
    /// <param name="value">The value to associate with <paramref name="key"/>.</param>
    /// <returns><see langword="true"/> if the key/value pair was added; <see langword="false"/> if <paramref name="key"/> is already present.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="key"/> is not a defined member of <typeparamref name="TKey"/>.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryAdd(TKey key, TValue value)
    {
        if (!EnumMetadata<TKey>.TryGetBitPosition(key, out var bit))
            ThrowUndefinedKey(key);

        var mask = 1UL << bit;
        if (!EnumMetadata<TKey>.IsLarge)
        {
            var prev = _scalar;
            if ((prev & mask) != 0)
                return false;

            _scalar = prev | mask;
        }
        else
        {
            var array = _array!;
            var bucket = (uint)bit >> 6;
            var prev = array[bucket];
            if ((prev & mask) != 0)
                return false;

            array[bucket] = prev | mask;
        }

        _values[(uint)bit] = value;
        _version++;
        return true;
    }

    /// <summary>
    /// Determines whether the map contains the specified enum key.
    /// </summary>
    /// <param name="key">The enum key to locate. Undefined values return <see langword="false"/>.</param>
    /// <returns><see langword="true"/> if the map contains an entry with <paramref name="key"/>; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ContainsKey(TKey key) =>
        EnumMetadata<TKey>.TryGetBitPosition(key, out var bit) && IsBitSet(bit);

    /// <summary>
    /// Determines whether the map contains a specific value using <see cref="EqualityComparer{T}.Default"/>.
    /// </summary>
    /// <param name="value">The value to locate.</param>
    /// <returns><see langword="true"/> if an entry with <paramref name="value"/> is found; otherwise, <see langword="false"/>.</returns>
    public bool ContainsValue(TValue value)
    {
        var comparer = EqualityComparer<TValue>.Default;

        if (!EnumMetadata<TKey>.IsLarge)
        {
            var mask = _scalar;
            while (mask != 0)
            {
                var bit = BitOperations.TrailingZeroCount(mask);
                if (comparer.Equals(_values[bit], value))
                    return true;
                mask &= mask - 1;
            }
            return false;
        }

        var array = _array!;
        for (var i = 0; i < array.Length; i++)
        {
            var mask = array[i];
            var baseIndex = i << 6;
            while (mask != 0)
            {
                var bit = BitOperations.TrailingZeroCount(mask);
                if (comparer.Equals(_values[baseIndex + bit], value))
                    return true;
                mask &= mask - 1;
            }
        }

        return false;
    }

    /// <summary>
    /// Gets the value associated with the specified enum key.
    /// </summary>
    /// <param name="key">The enum key whose value to retrieve. Undefined values return <see langword="false"/>.</param>
    /// <param name="value">When this method returns, contains the value associated with <paramref name="key"/> if found; otherwise, the default value for <typeparamref name="TValue"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="key"/> was found; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value)
    {
        if (!EnumMetadata<TKey>.TryGetBitPosition(key, out var bit) || !IsBitSet(bit))
        {
            value = default;
            return false;
        }

        Debug.Assert((uint)bit < (uint)_values.Length);
        value = Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_values), (nint)(uint)bit);
        return true;
    }

    /// <summary>
    /// Removes the entry with the specified enum key from the map.
    /// </summary>
    /// <param name="key">The enum key to remove. Undefined values return <see langword="false"/>.</param>
    /// <returns><see langword="true"/> if the entry was found and removed; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Remove(TKey key)
    {
        if (!EnumMetadata<TKey>.TryGetBitPosition(key, out var bit))
            return false;

        var mask = 1UL << bit;
        if (!EnumMetadata<TKey>.IsLarge)
        {
            var prev = _scalar;
            if ((prev & mask) == 0)
                return false;

            _scalar = prev & ~mask;
        }
        else
        {
            var array = _array!;
            var bucket = (uint)bit >> 6;
            var prev = array[bucket];
            if ((prev & mask) == 0)
                return false;

            array[bucket] = prev & ~mask;
        }

        if (RuntimeHelpers.IsReferenceOrContainsReferences<TValue>())
            _values[(uint)bit] = default!;
        _version++;
        return true;
    }

    /// <summary>
    /// Removes the entry with the specified enum key from the map and returns its value.
    /// </summary>
    /// <param name="key">The enum key to remove. Undefined values return <see langword="false"/>.</param>
    /// <param name="value">When this method returns, contains the removed value if <paramref name="key"/> was found; otherwise, the default value for <typeparamref name="TValue"/>.</param>
    /// <returns><see langword="true"/> if the entry was found and removed; otherwise, <see langword="false"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Remove(TKey key, [MaybeNullWhen(false)] out TValue value)
    {
        if (!EnumMetadata<TKey>.TryGetBitPosition(key, out var bit))
        {
            value = default;
            return false;
        }

        var mask = 1UL << bit;
        if (!EnumMetadata<TKey>.IsLarge)
        {
            var prev = _scalar;
            if ((prev & mask) == 0)
            {
                value = default;
                return false;
            }

            _scalar = prev & ~mask;
        }
        else
        {
            var array = _array!;
            var bucket = (uint)bit >> 6;
            var prev = array[bucket];
            if ((prev & mask) == 0)
            {
                value = default;
                return false;
            }

            array[bucket] = prev & ~mask;
        }

        var values = _values;
        var index = (uint)bit;
        value = values[index];
        if (RuntimeHelpers.IsReferenceOrContainsReferences<TValue>())
            values[index] = default!;
        _version++;
        return true;
    }

    /// <summary>
    /// Removes all entries from the map.
    /// </summary>
    public void Clear()
    {
        if (!EnumMetadata<TKey>.IsLarge)
            _scalar = 0;
        else
            Array.Clear(_array!, 0, _array!.Length);

        if (RuntimeHelpers.IsReferenceOrContainsReferences<TValue>())
            Array.Clear(_values);

        _version++;
    }

    /// <summary>
    /// Creates an independent <see cref="EnumSet{T}"/> snapshot containing the current keys of the map.
    /// </summary>
    /// <returns>A new <see cref="EnumSet{T}"/> populated with the map's keys.</returns>
    public EnumSet<TKey> ToKeySet()
    {
        if (!EnumMetadata<TKey>.IsLarge)
            return new EnumSet<TKey>(_scalar);

        var copy = new ulong[_array!.Length];
        Array.Copy(_array, copy, copy.Length);
        return new EnumSet<TKey>(copy);
    }

    /// <summary>
    /// Creates an immutable <see cref="SmallEnumSet{T}"/> snapshot containing the current keys of the map in O(1) time.
    /// </summary>
    /// <returns>A <see cref="SmallEnumSet{T}"/> containing the map's keys.</returns>
    /// <exception cref="NotSupportedException"><typeparamref name="TKey"/> has more than 64 distinct defined values.</exception>
    public SmallEnumSet<TKey> ToSmallKeySet() =>
        SmallEnumSet<TKey>.FromBits(_scalar);

    /// <summary>
    /// Returns a read-only live view over this map.
    /// </summary>
    /// <returns>A <see cref="ReadOnlyEnumMap{TKey, TValue}"/> wrapping this map.</returns>
    public ReadOnlyEnumMap<TKey, TValue> AsReadOnly() =>
        new(this);

    void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> item) =>
        Add(item.Key, item.Value);

    bool ICollection<KeyValuePair<TKey, TValue>>.Contains(KeyValuePair<TKey, TValue> item) =>
        TryGetValue(item.Key, out var value) && EqualityComparer<TValue>.Default.Equals(value, item.Value);

    bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> item)
    {
        if (!EnumMetadata<TKey>.TryGetBitPosition(item.Key, out var bit) || !IsBitSet(bit))
            return false;

        var values = _values;
        var index = (uint)bit;
        if (!EqualityComparer<TValue>.Default.Equals(values[index], item.Value))
            return false;

        ClearBit(bit);
        if (RuntimeHelpers.IsReferenceOrContainsReferences<TValue>())
            values[index] = default!;
        _version++;
        return true;
    }

    void ICollection<KeyValuePair<TKey, TValue>>.CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex)
    {
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);

        if (Count > array.Length - arrayIndex)
            throw new ArgumentException("Not enough space in " + nameof(array));

        foreach (var kvp in this)
            array[arrayIndex++] = kvp;
    }

    /// <summary>
    /// Returns a value-type enumerator that iterates through the map in ascending numerical order of the keys' underlying values.
    /// </summary>
    /// <returns>An <see cref="Enumerator"/> for this map.</returns>
    public Enumerator GetEnumerator() =>
        new(this);

    IEnumerator<KeyValuePair<TKey, TValue>> IEnumerable<KeyValuePair<TKey, TValue>>.GetEnumerator() =>
        GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() =>
        GetEnumerator();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ref TValue GetValueRefOrNullRef(TKey key)
    {
        if (!EnumMetadata<TKey>.TryGetBitPosition(key, out var bit) || !IsBitSet(bit))
            return ref Unsafe.NullRef<TValue>();

        Debug.Assert((uint)bit < (uint)_values.Length);
        return ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_values), (nint)(uint)bit);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ref TValue GetValueRefOrAddDefault(TKey key, out bool exists)
    {
        if (!EnumMetadata<TKey>.TryGetBitPosition(key, out var bit))
            ThrowUndefinedKey(key);

        var mask = 1UL << bit;
        if (!EnumMetadata<TKey>.IsLarge)
        {
            var prev = _scalar;
            if ((prev & mask) != 0)
            {
                exists = true;
                Debug.Assert((uint)bit < (uint)_values.Length);
                return ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_values), (nint)(uint)bit);
            }

            _scalar = prev | mask;
        }
        else
        {
            var array = _array!;
            var bucket = (uint)bit >> 6;
            Debug.Assert(bucket < (uint)array.Length);
            ref var bucketRef = ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(array), (nint)bucket);
            var prev = bucketRef;
            if ((prev & mask) != 0)
            {
                exists = true;
                Debug.Assert((uint)bit < (uint)_values.Length);
                return ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_values), (nint)(uint)bit);
            }

            bucketRef = prev | mask;
        }

        Debug.Assert((uint)bit < (uint)_values.Length);
        ref TValue slot = ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_values), (nint)(uint)bit);
        slot = default!;
        _version++;
        exists = false;
        return ref slot;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool IsBitSet(int bit)
    {
        if (!EnumMetadata<TKey>.IsLarge)
            return (_scalar & (1UL << bit)) != 0;

        var bucket = (uint)bit >> 6;
        Debug.Assert(bucket < (uint)_array!.Length);
        return (Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_array!), (nint)bucket) & (1UL << bit)) != 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void SetBit(int bit)
    {
        if (!EnumMetadata<TKey>.IsLarge)
        {
            _scalar |= 1UL << bit;
            return;
        }

        _array![(uint)bit >> 6] |= 1UL << bit;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ClearBit(int bit)
    {
        if (!EnumMetadata<TKey>.IsLarge)
        {
            _scalar &= ~(1UL << bit);
            return;
        }

        _array![(uint)bit >> 6] &= ~(1UL << bit);
    }

    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowKeyNotFound(TKey key) =>
        throw new KeyNotFoundException($"The given key '{key}' was not present in the map.");

    [DoesNotReturn]
    private static void ThrowUndefinedKey(TKey key) =>
        throw new ArgumentOutOfRangeException(nameof(key), key, $"Value '{key}' is not a defined member of enum '{typeof(TKey).Name}'.");

    [DoesNotReturn]
    private static void ThrowDuplicateKey(TKey key) =>
        throw new ArgumentException($"An item with the same key has already been added. Key: {key}", nameof(key));

    [DoesNotReturn]
    private static void ThrowCollectionModified() =>
        throw new InvalidOperationException("Collection was modified; enumeration operation may not execute.");

    /// <summary>
    /// Enumerates the key/value pairs of an <see cref="EnumMap{TKey, TValue}"/> in ascending numerical order of the keys without heap allocations.
    /// </summary>
    public struct Enumerator : IEnumerator<KeyValuePair<TKey, TValue>>
    {
        private readonly EnumMap<TKey, TValue>? _map;
        private readonly int _version;
        private ulong _currentMask;
        private int _bucketIndex;

        internal Enumerator(EnumMap<TKey, TValue> map)
        {
            _map = map;
            _version = map._version;
            _bucketIndex = 0;
            _currentMask = !EnumMetadata<TKey>.IsLarge
                ? map._scalar
                : map._array is { Length: > 0 } arr ? arr[0] : 0UL;
            Current = default;
        }

        /// <summary>
        /// Gets the key/value pair at the current position of the enumerator.
        /// </summary>
        public KeyValuePair<TKey, TValue> Current { get; private set; }

        readonly object IEnumerator.Current =>
            Current;

        /// <summary>
        /// Advances the enumerator to the next entry in the map.
        /// </summary>
        /// <returns><see langword="true"/> if the enumerator successfully advanced to the next entry; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="InvalidOperationException">The collection was modified after the enumerator was created.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool MoveNext()
        {
            if (_map is null)
                return false;

            if (_version != _map._version)
                ThrowCollectionModified();

            if (!EnumMetadata<TKey>.IsLarge)
            {
                if (_currentMask == 0)
                    return false;

                var scalarBit = BitOperations.TrailingZeroCount(_currentMask);
                _currentMask &= _currentMask - 1;
                Debug.Assert((uint)scalarBit < (uint)_map._values.Length);
                Current = new KeyValuePair<TKey, TValue>(
                    EnumMetadata<TKey>.GetValueAt(scalarBit),
                    Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_map._values), (nint)(uint)scalarBit));
                return true;
            }

            if (_currentMask == 0)
            {
                var array = _map._array;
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
            Debug.Assert((uint)bit < (uint)_map._values.Length);
            Current = new KeyValuePair<TKey, TValue>(
                EnumMetadata<TKey>.GetValueAt(bit),
                Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_map._values), (nint)(uint)bit));
            return true;
        }

        /// <summary>
        /// Resets the enumerator to its initial position before the first entry.
        /// </summary>
        /// <exception cref="InvalidOperationException">The collection was modified after the enumerator was created.</exception>
        public void Reset()
        {
            if (_map is null)
                return;

            if (_version != _map._version)
                ThrowCollectionModified();

            _bucketIndex = 0;
            _currentMask = !EnumMetadata<TKey>.IsLarge
                ? _map._scalar
                : _map._array is { Length: > 0 } arr ? arr[0] : 0UL;
            Current = default;
        }

        /// <summary>
        /// Releases resources used by the enumerator. This method is a no-op.
        /// </summary>
        public readonly void Dispose() { }
    }

    /// <summary>
    /// Represents a read-only live view of the keys in an <see cref="EnumMap{TKey, TValue}"/>.
    /// </summary>
    [DebuggerTypeProxy(typeof(EnumMapKeyCollectionDebugView<,>))]
    [DebuggerDisplay("Count = {Count}")]
    public sealed class KeyCollection : ICollection<TKey>, IReadOnlySet<TKey>, IEnumBitmask<TKey>
    {
        private readonly EnumMap<TKey, TValue> _map;

        internal KeyCollection(EnumMap<TKey, TValue> map) =>
            _map = map;

        ulong IEnumBitmask<TKey>.Scalar => _map._scalar;
        ulong[]? IEnumBitmask<TKey>.Buckets => _map._array;

        /// <summary>
        /// Gets the number of keys in the collection.
        /// </summary>
        public int Count =>
            _map.Count;

        /// <summary>
        /// Gets a value indicating whether the collection is read-only. Always returns <see langword="true"/>.
        /// </summary>
        public bool IsReadOnly =>
            true;

        /// <summary>
        /// Determines whether the collection contains the specified enum key.
        /// </summary>
        /// <param name="item">The enum key to locate. Undefined values return <see langword="false"/>.</param>
        /// <returns><see langword="true"/> if <paramref name="item"/> is present in the map; otherwise, <see langword="false"/>.</returns>
        public bool Contains(TKey item) =>
            _map.ContainsKey(item);

        /// <summary>
        /// Copies the keys to an array in ascending numerical order, starting at the specified array index.
        /// </summary>
        /// <param name="array">The destination array.</param>
        /// <param name="arrayIndex">The zero-based index in <paramref name="array"/> at which copying begins.</param>
        /// <exception cref="ArgumentNullException"><paramref name="array"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="arrayIndex"/> is less than 0.</exception>
        /// <exception cref="ArgumentException">The number of keys exceeds the available space from <paramref name="arrayIndex"/> to the end of <paramref name="array"/>.</exception>
        public void CopyTo(TKey[] array, int arrayIndex)
        {
            ArgumentNullException.ThrowIfNull(array);
            ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);

            if (_map.Count > array.Length - arrayIndex)
                throw new ArgumentException("Not enough space in " + nameof(array));

            foreach (var key in this)
                array[arrayIndex++] = key;
        }

        void ICollection<TKey>.Add(TKey item) =>
            throw new NotSupportedException("Collection is read-only.");

        void ICollection<TKey>.Clear() =>
            throw new NotSupportedException("Collection is read-only.");

        bool ICollection<TKey>.Remove(TKey item) =>
            throw new NotSupportedException("Collection is read-only.");

        /// <summary>
        /// Determines whether this key collection and the specified collection contain the same elements.
        /// </summary>
        /// <param name="other">The collection to compare to this key collection.</param>
        /// <returns><see langword="true"/> if both collections contain the same keys; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
        public bool SetEquals(IEnumerable<TKey> other) =>
            EnumSet<TKey>.BitmaskSetEquals(_map._scalar, _map._array, other);

        /// <summary>
        /// Determines whether this key collection shares at least one element with the specified collection.
        /// </summary>
        /// <param name="other">The collection to compare to this key collection.</param>
        /// <returns><see langword="true"/> if both collections share at least one key; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
        public bool Overlaps(IEnumerable<TKey> other) =>
            EnumSet<TKey>.BitmaskOverlaps(_map._scalar, _map._array, other);

        /// <summary>
        /// Determines whether this key collection is a subset of the specified collection.
        /// </summary>
        /// <param name="other">The collection to compare to this key collection.</param>
        /// <returns><see langword="true"/> if all keys in this collection are in <paramref name="other"/>; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
        public bool IsSubsetOf(IEnumerable<TKey> other) =>
            EnumSet<TKey>.BitmaskIsSubsetOf(_map._scalar, _map._array, other);

        /// <summary>
        /// Determines whether this key collection is a proper (strict) subset of the specified collection.
        /// </summary>
        /// <param name="other">The collection to compare to this key collection.</param>
        /// <returns><see langword="true"/> if this key collection is a proper subset of <paramref name="other"/>; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
        public bool IsProperSubsetOf(IEnumerable<TKey> other) =>
            EnumSet<TKey>.BitmaskIsProperSubsetOf(_map._scalar, _map._array, other);

        /// <summary>
        /// Determines whether this key collection is a superset of the specified collection.
        /// </summary>
        /// <param name="other">The collection to compare to this key collection.</param>
        /// <returns><see langword="true"/> if this key collection contains all elements of <paramref name="other"/>; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
        public bool IsSupersetOf(IEnumerable<TKey> other) =>
            EnumSet<TKey>.BitmaskIsSupersetOf(_map._scalar, _map._array, other);

        /// <summary>
        /// Determines whether this key collection is a proper (strict) superset of the specified collection.
        /// </summary>
        /// <param name="other">The collection to compare to this key collection.</param>
        /// <returns><see langword="true"/> if this key collection is a proper superset of <paramref name="other"/>; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="other"/> is <see langword="null"/>.</exception>
        public bool IsProperSupersetOf(IEnumerable<TKey> other) =>
            EnumSet<TKey>.BitmaskIsProperSupersetOf(_map._scalar, _map._array, other);

        /// <summary>
        /// Returns a value-type enumerator that iterates through the keys in ascending numerical order.
        /// </summary>
        /// <returns>An <see cref="Enumerator"/> for this key collection.</returns>
        public Enumerator GetEnumerator() =>
            new(_map);

        IEnumerator<TKey> IEnumerable<TKey>.GetEnumerator() =>
            GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() =>
            GetEnumerator();

        /// <summary>
        /// Enumerates the keys of an <see cref="EnumMap{TKey, TValue}"/> in ascending numerical order without heap allocations.
        /// </summary>
        public struct Enumerator : IEnumerator<TKey>
        {
            private readonly EnumMap<TKey, TValue>? _map;
            private readonly int _version;
            private ulong _currentMask;
            private int _bucketIndex;

            internal Enumerator(EnumMap<TKey, TValue> map)
            {
                _map = map;
                _version = map._version;
                _bucketIndex = 0;
                _currentMask = !EnumMetadata<TKey>.IsLarge
                    ? map._scalar
                    : map._array is { Length: > 0 } arr ? arr[0] : 0UL;
                Current = default;
            }

            /// <summary>
            /// Gets the enum key at the current position of the enumerator.
            /// </summary>
            public TKey Current { get; private set; }

            readonly object IEnumerator.Current =>
                Current;

            /// <summary>
            /// Advances the enumerator to the next key in the collection.
            /// </summary>
            /// <returns><see langword="true"/> if the enumerator successfully advanced to the next key; otherwise, <see langword="false"/>.</returns>
            /// <exception cref="InvalidOperationException">The collection was modified after the enumerator was created.</exception>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool MoveNext()
            {
                if (_map is null)
                    return false;

                if (_version != _map._version)
                    ThrowCollectionModified();

                if (!EnumMetadata<TKey>.IsLarge)
                {
                    if (_currentMask == 0)
                        return false;

                    var scalarBit = BitOperations.TrailingZeroCount(_currentMask);
                    _currentMask &= _currentMask - 1;
                    Current = EnumMetadata<TKey>.GetValueAt(scalarBit);
                    return true;
                }

                if (_currentMask == 0)
                {
                    var array = _map._array;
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
                Current = EnumMetadata<TKey>.GetValueAt(bit);
                return true;
            }

            /// <summary>
            /// Resets the enumerator to its initial position before the first key.
            /// </summary>
            /// <exception cref="InvalidOperationException">The collection was modified after the enumerator was created.</exception>
            public void Reset()
            {
                if (_map is null)
                    return;

                if (_version != _map._version)
                    ThrowCollectionModified();

                _bucketIndex = 0;
                _currentMask = !EnumMetadata<TKey>.IsLarge
                    ? _map._scalar
                    : _map._array is { Length: > 0 } arr ? arr[0] : 0UL;
                Current = default;
            }

            /// <summary>
            /// Releases resources used by the enumerator. This method is a no-op.
            /// </summary>
            public readonly void Dispose() { }
        }
    }

    /// <summary>
    /// Represents a read-only live view of the values in an <see cref="EnumMap{TKey, TValue}"/>.
    /// </summary>
    [DebuggerTypeProxy(typeof(EnumMapValueCollectionDebugView<,>))]
    [DebuggerDisplay("Count = {Count}")]
    public sealed class ValueCollection : ICollection<TValue>, IReadOnlyCollection<TValue>
    {
        private readonly EnumMap<TKey, TValue> _map;

        internal ValueCollection(EnumMap<TKey, TValue> map) =>
            _map = map;

        /// <summary>
        /// Gets the number of values in the collection.
        /// </summary>
        public int Count =>
            _map.Count;

        /// <summary>
        /// Gets a value indicating whether the collection is read-only. Always returns <see langword="true"/>.
        /// </summary>
        public bool IsReadOnly =>
            true;

        /// <summary>
        /// Determines whether the collection contains a specific value using <see cref="EqualityComparer{T}.Default"/>.
        /// </summary>
        /// <param name="item">The value to locate.</param>
        /// <returns><see langword="true"/> if <paramref name="item"/> is found; otherwise, <see langword="false"/>.</returns>
        public bool Contains(TValue item) =>
            _map.ContainsValue(item);

        /// <summary>
        /// Copies the values to an array in ascending numerical order of their corresponding keys, starting at the specified array index.
        /// </summary>
        /// <param name="array">The destination array.</param>
        /// <param name="arrayIndex">The zero-based index in <paramref name="array"/> at which copying begins.</param>
        /// <exception cref="ArgumentNullException"><paramref name="array"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="arrayIndex"/> is less than 0.</exception>
        /// <exception cref="ArgumentException">The number of values exceeds the available space from <paramref name="arrayIndex"/> to the end of <paramref name="array"/>.</exception>
        public void CopyTo(TValue[] array, int arrayIndex)
        {
            ArgumentNullException.ThrowIfNull(array);
            ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);

            if (_map.Count > array.Length - arrayIndex)
                throw new ArgumentException("Not enough space in " + nameof(array));

            foreach (var value in this)
                array[arrayIndex++] = value;
        }

        void ICollection<TValue>.Add(TValue item) =>
            throw new NotSupportedException("Collection is read-only.");

        void ICollection<TValue>.Clear() =>
            throw new NotSupportedException("Collection is read-only.");

        bool ICollection<TValue>.Remove(TValue item) =>
            throw new NotSupportedException("Collection is read-only.");

        /// <summary>
        /// Returns a value-type enumerator that iterates through the values in ascending numerical order of their corresponding keys.
        /// </summary>
        /// <returns>An <see cref="Enumerator"/> for this value collection.</returns>
        public Enumerator GetEnumerator() =>
            new(_map);

        IEnumerator<TValue> IEnumerable<TValue>.GetEnumerator() =>
            GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() =>
            GetEnumerator();

        /// <summary>
        /// Enumerates the values of an <see cref="EnumMap{TKey, TValue}"/> in ascending numerical order of their keys without heap allocations.
        /// </summary>
        public struct Enumerator : IEnumerator<TValue>
        {
            private readonly EnumMap<TKey, TValue>? _map;
            private readonly int _version;
            private ulong _currentMask;
            private int _bucketIndex;

            internal Enumerator(EnumMap<TKey, TValue> map)
            {
                _map = map;
                _version = map._version;
                _bucketIndex = 0;
                _currentMask = !EnumMetadata<TKey>.IsLarge
                    ? map._scalar
                    : map._array is { Length: > 0 } arr ? arr[0] : 0UL;
                Current = default!;
            }

            /// <summary>
            /// Gets the value at the current position of the enumerator.
            /// </summary>
            public TValue Current { get; private set; }

            readonly object? IEnumerator.Current =>
                Current;

            /// <summary>
            /// Advances the enumerator to the next value in the collection.
            /// </summary>
            /// <returns><see langword="true"/> if the enumerator successfully advanced to the next value; otherwise, <see langword="false"/>.</returns>
            /// <exception cref="InvalidOperationException">The collection was modified after the enumerator was created.</exception>
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool MoveNext()
            {
                if (_map is null)
                    return false;

                if (_version != _map._version)
                    ThrowCollectionModified();

                if (!EnumMetadata<TKey>.IsLarge)
                {
                    if (_currentMask == 0)
                        return false;

                    var scalarBit = BitOperations.TrailingZeroCount(_currentMask);
                    _currentMask &= _currentMask - 1;
                    Debug.Assert((uint)scalarBit < (uint)_map._values.Length);
                    Current = Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_map._values), (nint)(uint)scalarBit);
                    return true;
                }

                if (_currentMask == 0)
                {
                    var array = _map._array;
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
                Debug.Assert((uint)bit < (uint)_map._values.Length);
                Current = Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_map._values), (nint)(uint)bit);
                return true;
            }

            /// <summary>
            /// Resets the enumerator to its initial position before the first value.
            /// </summary>
            /// <exception cref="InvalidOperationException">The collection was modified after the enumerator was created.</exception>
            public void Reset()
            {
                if (_map is null)
                    return;

                if (_version != _map._version)
                    ThrowCollectionModified();

                _bucketIndex = 0;
                _currentMask = !EnumMetadata<TKey>.IsLarge
                    ? _map._scalar
                    : _map._array is { Length: > 0 } arr ? arr[0] : 0UL;
                Current = default!;
            }

            /// <summary>
            /// Releases resources used by the enumerator. This method is a no-op.
            /// </summary>
            public readonly void Dispose() { }
        }
    }
}
