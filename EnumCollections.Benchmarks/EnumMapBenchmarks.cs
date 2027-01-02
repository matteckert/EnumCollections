using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;

namespace EnumCollections.Benchmarks;

[MemoryDiagnoser]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
[CategoriesColumn]
[GenericTypeArguments(typeof(ContiguousSmallEnum))]
[GenericTypeArguments(typeof(BoundedSparseEnum))]
[GenericTypeArguments(typeof(UnboundedSparseEnum))]
[GenericTypeArguments(typeof(ContiguousLargeEnum))]
[GenericTypeArguments(typeof(LargeUnboundedSparseEnum))]
public class EnumMapBenchmarks<TKey> where TKey : struct, Enum
{
    private EnumMap<TKey, int> _enumMap = null!;
    private ReadOnlyEnumMap<TKey, int> _readOnlyEnumMap = null!;
    private Dictionary<TKey, int> _dictionary = null!;
    private FrozenDictionary<TKey, int> _frozenDictionary = null!;

    private TKey _hitKey;
    private TKey _missKey;
    private TKey _undefinedKey;
    private TKey _toggleKey;
    private TKey[] _shuffledKeys = null!;

    [GlobalSetup]
    public void Setup()
    {
        var values = Enum.GetValues<TKey>();

        _enumMap = new EnumMap<TKey, int>();
        _dictionary = new Dictionary<TKey, int>(values.Length);

        for (var i = 0; i < values.Length; i += 2)
        {
            _enumMap.Add(values[i], i);
            _dictionary.Add(values[i], i);
        }

        _frozenDictionary = _dictionary.ToFrozenDictionary();
        _readOnlyEnumMap = _enumMap.AsReadOnly();

        _hitKey = values[0];
        _missKey = values[1];
        _undefinedKey = (TKey)Enum.ToObject(typeof(TKey), -1);
        _toggleKey = values[1];

        _shuffledKeys = (TKey[])values.Clone();
        new Random(42).Shuffle(_shuffledKeys);
    }

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("TryGetValueHit")]
    public int Dictionary_TryGetValueHit() =>
        _dictionary.TryGetValue(_hitKey, out var value) ? value : -1;

    [Benchmark]
    [BenchmarkCategory("TryGetValueHit")]
    public int FrozenDictionary_TryGetValueHit() =>
        _frozenDictionary.TryGetValue(_hitKey, out var value) ? value : -1;

    [Benchmark]
    [BenchmarkCategory("TryGetValueHit")]
    public int EnumMap_TryGetValueHit() =>
        _enumMap.TryGetValue(_hitKey, out var value) ? value : -1;

    [Benchmark]
    [BenchmarkCategory("TryGetValueHit")]
    public int ReadOnlyEnumMap_TryGetValueHit() =>
        _readOnlyEnumMap.TryGetValue(_hitKey, out var value) ? value : -1;

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("TryGetValueMiss")]
    public int Dictionary_TryGetValueMiss() =>
        _dictionary.TryGetValue(_missKey, out var value) ? value : -1;

    [Benchmark]
    [BenchmarkCategory("TryGetValueMiss")]
    public int FrozenDictionary_TryGetValueMiss() =>
        _frozenDictionary.TryGetValue(_missKey, out var value) ? value : -1;

    [Benchmark]
    [BenchmarkCategory("TryGetValueMiss")]
    public int EnumMap_TryGetValueMiss() =>
        _enumMap.TryGetValue(_missKey, out var value) ? value : -1;

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("TryGetValueUndefined")]
    public int Dictionary_TryGetValueUndefined() =>
        _dictionary.TryGetValue(_undefinedKey, out var value) ? value : -1;

    [Benchmark]
    [BenchmarkCategory("TryGetValueUndefined")]
    public int FrozenDictionary_TryGetValueUndefined() =>
        _frozenDictionary.TryGetValue(_undefinedKey, out var value) ? value : -1;

    [Benchmark]
    [BenchmarkCategory("TryGetValueUndefined")]
    public int EnumMap_TryGetValueUndefined() =>
        _enumMap.TryGetValue(_undefinedKey, out var value) ? value : -1;

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("TryGetValueBatch")]
    public int Dictionary_TryGetValueBatch()
    {
        var sum = 0;
        foreach (var key in _shuffledKeys)
            if (_dictionary.TryGetValue(key, out var value))
                sum += value;

        return sum;
    }

    [Benchmark]
    [BenchmarkCategory("TryGetValueBatch")]
    public int FrozenDictionary_TryGetValueBatch()
    {
        var sum = 0;
        foreach (var key in _shuffledKeys)
            if (_frozenDictionary.TryGetValue(key, out var value))
                sum += value;

        return sum;
    }

    [Benchmark]
    [BenchmarkCategory("TryGetValueBatch")]
    public int EnumMap_TryGetValueBatch()
    {
        var sum = 0;
        foreach (var key in _shuffledKeys)
            if (_enumMap.TryGetValue(key, out var value))
                sum += value;

        return sum;
    }

    [Benchmark]
    [BenchmarkCategory("TryGetValueBatch")]
    public int ReadOnlyEnumMap_TryGetValueBatch()
    {
        var sum = 0;
        foreach (var key in _shuffledKeys)
            if (_readOnlyEnumMap.TryGetValue(key, out var value))
                sum += value;

        return sum;
    }

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("IndexerSet")]
    public void Dictionary_IndexerSet() =>
        _dictionary[_hitKey] = 42;

    [Benchmark]
    [BenchmarkCategory("IndexerSet")]
    public void EnumMap_IndexerSet() =>
        _enumMap[_hitKey] = 42;

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("AddAndRemove")]
    public bool Dictionary_AddAndRemove()
    {
        _dictionary.Add(_toggleKey, 42);
        return _dictionary.Remove(_toggleKey);
    }

    [Benchmark]
    [BenchmarkCategory("AddAndRemove")]
    public bool EnumMap_AddAndRemove()
    {
        _enumMap.Add(_toggleKey, 42);
        return _enumMap.Remove(_toggleKey);
    }

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("Foreach")]
    public int Dictionary_Foreach()
    {
        var sum = 0;
        foreach (var kvp in _dictionary)
            sum += kvp.Value;

        return sum;
    }

    [Benchmark]
    [BenchmarkCategory("Foreach")]
    public int FrozenDictionary_Foreach()
    {
        var sum = 0;
        foreach (var kvp in _frozenDictionary)
            sum += kvp.Value;

        return sum;
    }

    [Benchmark]
    [BenchmarkCategory("Foreach")]
    public int EnumMap_Foreach()
    {
        var sum = 0;
        foreach (var kvp in _enumMap)
            sum += kvp.Value;

        return sum;
    }

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("KeysForeach")]
    public int Dictionary_KeysForeach()
    {
        var sum = 0;
        foreach (var key in _dictionary.Keys)
        {
            var k = key;
            sum += Unsafe.As<TKey, int>(ref k);
        }

        return sum;
    }

    [Benchmark]
    [BenchmarkCategory("KeysForeach")]
    public int FrozenDictionary_KeysForeach()
    {
        var sum = 0;
        foreach (var key in _frozenDictionary.Keys)
        {
            var k = key;
            sum += Unsafe.As<TKey, int>(ref k);
        }

        return sum;
    }

    [Benchmark]
    [BenchmarkCategory("KeysForeach")]
    public int EnumMap_KeysForeach()
    {
        var sum = 0;
        foreach (var key in _enumMap.Keys)
        {
            var k = key;
            sum += Unsafe.As<TKey, int>(ref k);
        }

        return sum;
    }
}
