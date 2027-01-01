using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace EnumCollections;

internal sealed class EnumSetDebugView<T>
{
    private readonly IReadOnlyCollection<T> _collection;

    public EnumSetDebugView(IReadOnlyCollection<T> collection)
    {
        ArgumentNullException.ThrowIfNull(collection);
        _collection = collection;
    }

    [DebuggerBrowsable(DebuggerBrowsableState.RootHidden)]
    public T[] Items
    {
        get
        {
            var count = _collection.Count;
            if (count == 0)
                return [];

            var items = new T[count];
            var index = 0;
            foreach (var item in _collection)
                items[index++] = item;

            return items;
        }
    }
}

internal sealed class EnumMapDebugView<TKey, TValue>
{
    private readonly IDictionary<TKey, TValue> _map;

    public EnumMapDebugView(IDictionary<TKey, TValue> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        _map = map;
    }

    [DebuggerBrowsable(DebuggerBrowsableState.RootHidden)]
    public KeyValuePair<TKey, TValue>[] Items
    {
        get
        {
            var count = _map.Count;
            if (count == 0)
                return [];

            var items = new KeyValuePair<TKey, TValue>[count];
            _map.CopyTo(items, 0);
            return items;
        }
    }
}

internal sealed class EnumMapKeyCollectionDebugView<TKey, TValue>
{
    private readonly ICollection<TKey> _collection;

    public EnumMapKeyCollectionDebugView(ICollection<TKey> collection)
    {
        ArgumentNullException.ThrowIfNull(collection);
        _collection = collection;
    }

    [DebuggerBrowsable(DebuggerBrowsableState.RootHidden)]
    public TKey[] Items
    {
        get
        {
            var count = _collection.Count;
            if (count == 0)
                return [];

            var items = new TKey[count];
            _collection.CopyTo(items, 0);
            return items;
        }
    }
}

internal sealed class EnumMapValueCollectionDebugView<TKey, TValue>
{
    private readonly ICollection<TValue> _collection;

    public EnumMapValueCollectionDebugView(ICollection<TValue> collection)
    {
        ArgumentNullException.ThrowIfNull(collection);
        _collection = collection;
    }

    [DebuggerBrowsable(DebuggerBrowsableState.RootHidden)]
    public TValue[] Items
    {
        get
        {
            var count = _collection.Count;
            if (count == 0)
                return [];

            var items = new TValue[count];
            _collection.CopyTo(items, 0);
            return items;
        }
    }
}
