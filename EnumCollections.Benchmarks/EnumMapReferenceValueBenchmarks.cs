using System;
using System.Collections.Generic;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;

namespace EnumCollections.Benchmarks;

[MemoryDiagnoser]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
[CategoriesColumn]
[GenericTypeArguments(typeof(ContiguousSmallEnum))]
[GenericTypeArguments(typeof(ContiguousLargeEnum))]
public class EnumMapReferenceValueBenchmarks<TKey> where TKey : struct, Enum
{
    private EnumMap<TKey, string> _enumMap = null!;
    private Dictionary<TKey, string> _dictionary = null!;

    private EnumMap<TKey, string> _clearEnumMap = null!;
    private Dictionary<TKey, string> _clearDictionary = null!;

    private TKey _hitKey;
    private TKey _toggleKey;
    private string _toggleValue = null!;
    private TKey[] _shuffledKeys = null!;

    [GlobalSetup]
    public void Setup()
    {
        var values = Enum.GetValues<TKey>();

        _enumMap = new EnumMap<TKey, string>();
        _dictionary = new Dictionary<TKey, string>(values.Length);
        _clearEnumMap = new EnumMap<TKey, string>();
        _clearDictionary = new Dictionary<TKey, string>(values.Length);

        for (var i = 0; i < values.Length; i += 2)
        {
            var value = $"value-{i}";
            _enumMap.Add(values[i], value);
            _dictionary.Add(values[i], value);
        }

        _hitKey = values[0];
        _toggleKey = values[1];
        _toggleValue = "value-toggle";

        _shuffledKeys = (TKey[])values.Clone();
        new Random(42).Shuffle(_shuffledKeys);
    }

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("TryGetValueHit")]
    public string? Dictionary_TryGetValueHit() =>
        _dictionary.TryGetValue(_hitKey, out var value) ? value : null;

    [Benchmark]
    [BenchmarkCategory("TryGetValueHit")]
    public string? EnumMap_TryGetValueHit() =>
        _enumMap.TryGetValue(_hitKey, out var value) ? value : null;

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("TryGetValueBatch")]
    public int Dictionary_TryGetValueBatch()
    {
        var sum = 0;
        foreach (var key in _shuffledKeys)
            if (_dictionary.TryGetValue(key, out var value))
                sum += value.Length;

        return sum;
    }

    [Benchmark]
    [BenchmarkCategory("TryGetValueBatch")]
    public int EnumMap_TryGetValueBatch()
    {
        var sum = 0;
        foreach (var key in _shuffledKeys)
            if (_enumMap.TryGetValue(key, out var value))
                sum += value.Length;

        return sum;
    }

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("IndexerSet")]
    public void Dictionary_IndexerSet() =>
        _dictionary[_hitKey] = _toggleValue;

    [Benchmark]
    [BenchmarkCategory("IndexerSet")]
    public void EnumMap_IndexerSet() =>
        _enumMap[_hitKey] = _toggleValue;

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("AddAndRemove")]
    public bool Dictionary_AddAndRemove()
    {
        _dictionary.Add(_toggleKey, _toggleValue);
        return _dictionary.Remove(_toggleKey);
    }

    [Benchmark]
    [BenchmarkCategory("AddAndRemove")]
    public bool EnumMap_AddAndRemove()
    {
        _enumMap.Add(_toggleKey, _toggleValue);
        return _enumMap.Remove(_toggleKey);
    }

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("Clear")]
    public void Dictionary_Clear()
    {
        _clearDictionary.Add(_hitKey, _toggleValue);
        _clearDictionary.Clear();
    }

    [Benchmark]
    [BenchmarkCategory("Clear")]
    public void EnumMap_Clear()
    {
        _clearEnumMap.Add(_hitKey, _toggleValue);
        _clearEnumMap.Clear();
    }
}
