using System;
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
public class EnumSetBenchmarks<T> where T : struct, Enum
{
    private EnumSet<T> _enumSet = null!;
    private ReadOnlyEnumSet<T> _readOnlyEnumSet = null!;
    private HashSet<T> _hashSet = null!;

    private EnumSet<T> _otherEnumSet = null!;
    private HashSet<T> _otherHashSet = null!;

    private EnumSet<T> _equalEnumSet = null!;
    private HashSet<T> _equalHashSet = null!;

    private EnumSet<T> _unionEnumSet = null!;
    private HashSet<T> _unionHashSet = null!;

    private EnumSet<T> _intersectEnumSet = null!;
    private HashSet<T> _intersectHashSet = null!;

    private T _hitValue;
    private T _missValue;
    private T _undefinedValue;
    private T _toggleValue;

    [GlobalSetup]
    public void Setup()
    {
        var values = Enum.GetValues<T>();

        _enumSet = new EnumSet<T>();
        _hashSet = new HashSet<T>(values.Length);
        _otherEnumSet = new EnumSet<T>();
        _otherHashSet = new HashSet<T>(values.Length);

        for (var i = 0; i < values.Length; i++)
        {
            if ((i & 1) == 0)
            {
                _enumSet.Add(values[i]);
                _hashSet.Add(values[i]);
            }

            if (i < values.Length / 2)
            {
                _otherEnumSet.Add(values[i]);
                _otherHashSet.Add(values[i]);
            }
        }

        _equalEnumSet = new EnumSet<T>(_enumSet);
        _equalHashSet = new HashSet<T>(_hashSet);

        _unionEnumSet = new EnumSet<T>(_enumSet);
        _unionHashSet = new HashSet<T>(_hashSet);

        _intersectEnumSet = new EnumSet<T>(_enumSet);
        _intersectHashSet = new HashSet<T>(_hashSet);
        _readOnlyEnumSet = _enumSet.AsReadOnly();

        _hitValue = values[0];
        _missValue = values[1];
        _toggleValue = values[1];
        _undefinedValue = (T)Enum.ToObject(typeof(T), -1);
    }

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("ContainsHit")]
    public bool HashSet_ContainsHit() =>
        _hashSet.Contains(_hitValue);

    [Benchmark]
    [BenchmarkCategory("ContainsHit")]
    public bool EnumSet_ContainsHit() =>
        _enumSet.Contains(_hitValue);

    [Benchmark]
    [BenchmarkCategory("ContainsHit")]
    public bool ReadOnlyEnumSet_ContainsHit() =>
        _readOnlyEnumSet.Contains(_hitValue);

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("ContainsMiss")]
    public bool HashSet_ContainsMiss() =>
        _hashSet.Contains(_missValue);

    [Benchmark]
    [BenchmarkCategory("ContainsMiss")]
    public bool EnumSet_ContainsMiss() =>
        _enumSet.Contains(_missValue);

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("ContainsUndefined")]
    public bool HashSet_ContainsUndefined() =>
        _hashSet.Contains(_undefinedValue);

    [Benchmark]
    [BenchmarkCategory("ContainsUndefined")]
    public bool EnumSet_ContainsUndefined() =>
        _enumSet.Contains(_undefinedValue);

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("AddAndRemove")]
    public bool HashSet_AddAndRemove() =>
        _hashSet.Add(_toggleValue) & _hashSet.Remove(_toggleValue);

    [Benchmark]
    [BenchmarkCategory("AddAndRemove")]
    public bool EnumSet_AddAndRemove() =>
        _enumSet.Add(_toggleValue) & _enumSet.Remove(_toggleValue);

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("Foreach")]
    public int HashSet_Foreach()
    {
        var sum = 0;
        foreach (var item in _hashSet)
        {
            var v = item;
            sum += Unsafe.As<T, int>(ref v);
        }

        return sum;
    }

    [Benchmark]
    [BenchmarkCategory("Foreach")]
    public int EnumSet_Foreach()
    {
        var sum = 0;
        foreach (var item in _enumSet)
        {
            var v = item;
            sum += Unsafe.As<T, int>(ref v);
        }

        return sum;
    }

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("UnionWith")]
    public void HashSet_UnionWith() =>
        _unionHashSet.UnionWith(_otherHashSet);

    [Benchmark]
    [BenchmarkCategory("UnionWith")]
    public void EnumSet_UnionWith() =>
        _unionEnumSet.UnionWith(_otherEnumSet);

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("IntersectWith")]
    public void HashSet_IntersectWith() =>
        _intersectHashSet.IntersectWith(_otherHashSet);

    [Benchmark]
    [BenchmarkCategory("IntersectWith")]
    public void EnumSet_IntersectWith() =>
        _intersectEnumSet.IntersectWith(_otherEnumSet);

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("SetEquals")]
    public bool HashSet_SetEquals() =>
        _hashSet.SetEquals(_equalHashSet);

    [Benchmark]
    [BenchmarkCategory("SetEquals")]
    public bool EnumSet_SetEquals() =>
        _enumSet.SetEquals(_equalEnumSet);
}
