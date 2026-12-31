using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace EnumCollections;

public class EnumMap<TKey, TValue> : IDictionary<TKey, TValue>, IReadOnlyDictionary<TKey, TValue>
    where TKey : struct, Enum
{
    private ulong _scalar;
    private readonly ulong[]? _array;
    private readonly TValue[] _values;
    private KeyCollection? _keys;
    private ValueCollection? _valuesCollection;

    public EnumMap()
    {
        if (EnumMetadata<TKey>.IsLarge)
            _array = new ulong[EnumMetadata<TKey>.BucketCount];

        _values = EnumMetadata<TKey>.Values.Length == 0
            ? []
            : new TValue[EnumMetadata<TKey>.Values.Length];
    }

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

    public EnumMap(IDictionary<TKey, TValue> dictionary)
    {
        ArgumentNullException.ThrowIfNull(dictionary);

        if (dictionary is EnumMap<TKey, TValue> otherMap)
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

    public EnumMap(IEnumerable<KeyValuePair<TKey, TValue>> collection)
    {
        ArgumentNullException.ThrowIfNull(collection);

        if (collection is EnumMap<TKey, TValue> otherMap)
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

    public bool IsReadOnly =>
        false;

    public TValue this[TKey key]
    {
        get
        {
            if (!EnumMetadata<TKey>.TryGetBitPosition(key, out var bit) || !IsBitSet(bit))
                throw new KeyNotFoundException($"The given key '{key}' was not present in the map.");

            return _values[bit];
        }
        set
        {
            if (!EnumMetadata<TKey>.TryGetBitPosition(key, out var bit))
                throw new ArgumentOutOfRangeException(nameof(key), key, $"Value '{key}' is not a defined member of enum '{typeof(TKey).Name}'.");

            SetBit(bit);
            _values[bit] = value;
        }
    }

    public KeyCollection Keys =>
        _keys ??= new KeyCollection(this);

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

    public void Add(TKey key, TValue value)
    {
        if (!EnumMetadata<TKey>.TryGetBitPosition(key, out var bit))
            throw new ArgumentOutOfRangeException(nameof(key), key, $"Value '{key}' is not a defined member of enum '{typeof(TKey).Name}'.");

        if (IsBitSet(bit))
            throw new ArgumentException($"An item with the same key has already been added. Key: {key}", nameof(key));

        SetBit(bit);
        _values[bit] = value;
    }

    public bool TryAdd(TKey key, TValue value)
    {
        if (!EnumMetadata<TKey>.TryGetBitPosition(key, out var bit))
            throw new ArgumentOutOfRangeException(nameof(key), key, $"Value '{key}' is not a defined member of enum '{typeof(TKey).Name}'.");

        if (IsBitSet(bit))
            return false;

        SetBit(bit);
        _values[bit] = value;
        return true;
    }

    public bool ContainsKey(TKey key) =>
        EnumMetadata<TKey>.TryGetBitPosition(key, out var bit) && IsBitSet(bit);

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

    public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value)
    {
        if (!EnumMetadata<TKey>.TryGetBitPosition(key, out var bit) || !IsBitSet(bit))
        {
            value = default;
            return false;
        }

        value = _values[bit];
        return true;
    }

    public bool Remove(TKey key)
    {
        if (!EnumMetadata<TKey>.TryGetBitPosition(key, out var bit) || !IsBitSet(bit))
            return false;

        ClearBit(bit);
        if (RuntimeHelpers.IsReferenceOrContainsReferences<TValue>())
            _values[bit] = default!;
        return true;
    }

    public bool Remove(TKey key, [MaybeNullWhen(false)] out TValue value)
    {
        if (!EnumMetadata<TKey>.TryGetBitPosition(key, out var bit) || !IsBitSet(bit))
        {
            value = default;
            return false;
        }

        value = _values[bit];
        ClearBit(bit);
        if (RuntimeHelpers.IsReferenceOrContainsReferences<TValue>())
            _values[bit] = default!;
        return true;
    }

    public void Clear()
    {
        if (!EnumMetadata<TKey>.IsLarge)
            _scalar = 0;
        else
            Array.Clear(_array!, 0, _array!.Length);

        if (RuntimeHelpers.IsReferenceOrContainsReferences<TValue>())
            Array.Clear(_values);
    }

    public EnumSet<TKey> ToKeySet()
    {
        if (!EnumMetadata<TKey>.IsLarge)
            return new EnumSet<TKey>(_scalar);

        var copy = new ulong[_array!.Length];
        Array.Copy(_array, copy, copy.Length);
        return new EnumSet<TKey>(copy);
    }

    void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> item) =>
        Add(item.Key, item.Value);

    bool ICollection<KeyValuePair<TKey, TValue>>.Contains(KeyValuePair<TKey, TValue> item) =>
        TryGetValue(item.Key, out var value) && EqualityComparer<TValue>.Default.Equals(value, item.Value);

    bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> item)
    {
        if (!EnumMetadata<TKey>.TryGetBitPosition(item.Key, out var bit) || !IsBitSet(bit))
            return false;

        if (!EqualityComparer<TValue>.Default.Equals(_values[bit], item.Value))
            return false;

        ClearBit(bit);
        if (RuntimeHelpers.IsReferenceOrContainsReferences<TValue>())
            _values[bit] = default!;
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

    public Enumerator GetEnumerator() =>
        new(this);

    IEnumerator<KeyValuePair<TKey, TValue>> IEnumerable<KeyValuePair<TKey, TValue>>.GetEnumerator() =>
        GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() =>
        GetEnumerator();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool IsBitSet(int bit) =>
        !EnumMetadata<TKey>.IsLarge
            ? (_scalar & (1UL << bit)) != 0
            : (_array![bit >> 6] & (1UL << bit)) != 0;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void SetBit(int bit)
    {
        if (!EnumMetadata<TKey>.IsLarge)
            _scalar |= 1UL << bit;
        else
            _array![bit >> 6] |= 1UL << bit;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ClearBit(int bit)
    {
        if (!EnumMetadata<TKey>.IsLarge)
            _scalar &= ~(1UL << bit);
        else
            _array![bit >> 6] &= ~(1UL << bit);
    }

    public struct Enumerator : IEnumerator<KeyValuePair<TKey, TValue>>
    {
        private readonly EnumMap<TKey, TValue>? _map;
        private ulong _currentMask;
        private int _bucketIndex;

        internal Enumerator(EnumMap<TKey, TValue> map)
        {
            _map = map;
            _bucketIndex = 0;
            _currentMask = map._array is { Length: > 0 } arr ? arr[0] : map._scalar;
            Current = default;
        }

        public KeyValuePair<TKey, TValue> Current { get; private set; }

        readonly object IEnumerator.Current =>
            Current;

        public bool MoveNext()
        {
            if (!EnumMetadata<TKey>.IsLarge)
            {
                if (_currentMask == 0)
                    return false;

                var scalarBit = BitOperations.TrailingZeroCount(_currentMask);
                _currentMask &= _currentMask - 1;
                Current = new KeyValuePair<TKey, TValue>(EnumMetadata<TKey>.Values[scalarBit], _map!._values[scalarBit]);
                return true;
            }

            var array = _map?._array;
            if (array is null)
                return false;

            while (_currentMask == 0)
            {
                var nextBucket = _bucketIndex + 1;
                if (nextBucket >= array.Length)
                    return false;
                _bucketIndex = nextBucket;
                _currentMask = array[nextBucket];
            }

            var bit = (_bucketIndex << 6) + BitOperations.TrailingZeroCount(_currentMask);
            _currentMask &= _currentMask - 1;
            Current = new KeyValuePair<TKey, TValue>(EnumMetadata<TKey>.Values[bit], _map!._values[bit]);
            return true;
        }

        public void Reset()
        {
            _bucketIndex = 0;
            _currentMask = _map is null
                ? 0
                : _map._array is { Length: > 0 } arr
                    ? arr[0]
                    : _map._scalar;
            Current = default;
        }

        public readonly void Dispose() { }
    }

    public sealed class KeyCollection : ICollection<TKey>, IReadOnlySet<TKey>, IEnumBitmask<TKey>
    {
        private readonly EnumMap<TKey, TValue> _map;

        internal KeyCollection(EnumMap<TKey, TValue> map) =>
            _map = map;

        ulong IEnumBitmask<TKey>.Scalar => _map._scalar;
        ulong[]? IEnumBitmask<TKey>.Buckets => _map._array;

        public int Count =>
            _map.Count;

        public bool IsReadOnly =>
            true;

        public bool Contains(TKey item) =>
            _map.ContainsKey(item);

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

        public bool SetEquals(IEnumerable<TKey> other)
        {
            var otherMask = EnumSet<TKey>.BitmaskFrom(other);
            return EnumSet<TKey>.BitmaskEquals(_map._scalar, _map._array, otherMask.Scalar, otherMask.Buckets);
        }

        public bool Overlaps(IEnumerable<TKey> other)
        {
            var otherMask = EnumSet<TKey>.BitmaskFrom(other);
            return EnumSet<TKey>.BitmaskOverlaps(_map._scalar, _map._array, otherMask.Scalar, otherMask.Buckets);
        }

        public bool IsSubsetOf(IEnumerable<TKey> other)
        {
            var otherMask = EnumSet<TKey>.BitmaskFrom(other);
            return EnumSet<TKey>.BitmaskIsSubset(_map._scalar, _map._array, otherMask.Scalar, otherMask.Buckets);
        }

        public bool IsProperSubsetOf(IEnumerable<TKey> other)
        {
            var otherMask = EnumSet<TKey>.BitmaskFrom(other);
            return EnumSet<TKey>.BitmaskIsProperSubset(_map._scalar, _map._array, otherMask.Scalar, otherMask.Buckets);
        }

        public bool IsSupersetOf(IEnumerable<TKey> other)
        {
            var otherMask = EnumSet<TKey>.BitmaskFrom(other);
            return EnumSet<TKey>.BitmaskIsSubset(otherMask.Scalar, otherMask.Buckets, _map._scalar, _map._array);
        }

        public bool IsProperSupersetOf(IEnumerable<TKey> other)
        {
            var otherMask = EnumSet<TKey>.BitmaskFrom(other);
            return EnumSet<TKey>.BitmaskIsProperSubset(otherMask.Scalar, otherMask.Buckets, _map._scalar, _map._array);
        }

        public Enumerator GetEnumerator() =>
            new(_map);

        IEnumerator<TKey> IEnumerable<TKey>.GetEnumerator() =>
            GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() =>
            GetEnumerator();

        public struct Enumerator : IEnumerator<TKey>
        {
            private readonly EnumMap<TKey, TValue>? _map;
            private ulong _currentMask;
            private int _bucketIndex;

            internal Enumerator(EnumMap<TKey, TValue> map)
            {
                _map = map;
                _bucketIndex = 0;
                _currentMask = map._array is { Length: > 0 } arr ? arr[0] : map._scalar;
                Current = default;
            }

            public TKey Current { get; private set; }

            readonly object IEnumerator.Current =>
                Current;

            public bool MoveNext()
            {
                if (!EnumMetadata<TKey>.IsLarge)
                {
                    if (_currentMask == 0)
                        return false;

                    var scalarBit = BitOperations.TrailingZeroCount(_currentMask);
                    _currentMask &= _currentMask - 1;
                    Current = EnumMetadata<TKey>.Values[scalarBit];
                    return true;
                }

                var array = _map?._array;
                if (array is null)
                    return false;

                while (_currentMask == 0)
                {
                    var nextBucket = _bucketIndex + 1;
                    if (nextBucket >= array.Length)
                        return false;
                    _bucketIndex = nextBucket;
                    _currentMask = array[nextBucket];
                }

                var bit = BitOperations.TrailingZeroCount(_currentMask);
                _currentMask &= _currentMask - 1;
                Current = EnumMetadata<TKey>.Values[(_bucketIndex << 6) + bit];
                return true;
            }

            public void Reset()
            {
                _bucketIndex = 0;
                _currentMask = _map is null
                    ? 0
                    : _map._array is { Length: > 0 } arr
                        ? arr[0]
                        : _map._scalar;
                Current = default;
            }

            public readonly void Dispose() { }
        }
    }

    public sealed class ValueCollection : ICollection<TValue>, IReadOnlyCollection<TValue>
    {
        private readonly EnumMap<TKey, TValue> _map;

        internal ValueCollection(EnumMap<TKey, TValue> map) =>
            _map = map;

        public int Count =>
            _map.Count;

        public bool IsReadOnly =>
            true;

        public bool Contains(TValue item) =>
            _map.ContainsValue(item);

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

        public Enumerator GetEnumerator() =>
            new(_map);

        IEnumerator<TValue> IEnumerable<TValue>.GetEnumerator() =>
            GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() =>
            GetEnumerator();

        public struct Enumerator : IEnumerator<TValue>
        {
            private readonly EnumMap<TKey, TValue>? _map;
            private ulong _currentMask;
            private int _bucketIndex;

            internal Enumerator(EnumMap<TKey, TValue> map)
            {
                _map = map;
                _bucketIndex = 0;
                _currentMask = map._array is { Length: > 0 } arr ? arr[0] : map._scalar;
                Current = default!;
            }

            public TValue Current { get; private set; }

            readonly object? IEnumerator.Current =>
                Current;

            public bool MoveNext()
            {
                if (!EnumMetadata<TKey>.IsLarge)
                {
                    if (_currentMask == 0)
                        return false;

                    var scalarBit = BitOperations.TrailingZeroCount(_currentMask);
                    _currentMask &= _currentMask - 1;
                    Current = _map!._values[scalarBit];
                    return true;
                }

                var array = _map?._array;
                if (array is null)
                    return false;

                while (_currentMask == 0)
                {
                    var nextBucket = _bucketIndex + 1;
                    if (nextBucket >= array.Length)
                        return false;
                    _bucketIndex = nextBucket;
                    _currentMask = array[nextBucket];
                }

                var bit = (_bucketIndex << 6) + BitOperations.TrailingZeroCount(_currentMask);
                _currentMask &= _currentMask - 1;
                Current = _map!._values[bit];
                return true;
            }

            public void Reset()
            {
                _bucketIndex = 0;
                _currentMask = _map is null
                    ? 0
                    : _map._array is { Length: > 0 } arr
                        ? arr[0]
                        : _map._scalar;
                Current = default!;
            }

            public readonly void Dispose() { }
        }
    }
}
