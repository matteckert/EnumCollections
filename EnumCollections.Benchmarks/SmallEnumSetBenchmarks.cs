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
public class SmallEnumSetBenchmarks<T> where T : struct, Enum
{
    private SmallEnumSet<T> _smallEnumSet;
    private EnumSet<T> _enumSet = null!;
    private HashSet<T> _hashSet = null!;

    private SmallEnumSet<T> _otherSmallEnumSet;
    private EnumSet<T> _otherEnumSet = null!;
    private HashSet<T> _otherHashSet = null!;

    private SmallEnumSet<T> _equalSmallEnumSet;
    private EnumSet<T> _equalEnumSet = null!;
    private HashSet<T> _equalHashSet = null!;

    private HashSet<T> _allHashSet = null!;

    private T _v0;
    private T _v1;
    private T _v2;
    private T _v3;

    private T _hitValue;
    private T _missValue;
    private T _undefinedValue;
    private T _toggleValue;
    private T[] _shuffledValues = null!;

    [GlobalSetup]
    public void Setup()
    {
        var values = Enum.GetValues<T>();

        _enumSet = new EnumSet<T>();
        _hashSet = new HashSet<T>(values.Length);
        _otherEnumSet = new EnumSet<T>();
        _otherHashSet = new HashSet<T>(values.Length);
        _allHashSet = new HashSet<T>(values);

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

        _smallEnumSet = _enumSet.ToSmallEnumSet();
        _otherSmallEnumSet = _otherEnumSet.ToSmallEnumSet();

        _equalEnumSet = new EnumSet<T>(_enumSet);
        _equalHashSet = new HashSet<T>(_hashSet);
        _equalSmallEnumSet = _smallEnumSet;

        _v0 = values[0];
        _v1 = values[4];
        _v2 = values[8];
        _v3 = values[12];

        _hitValue = values[0];
        _missValue = values[1];
        _toggleValue = values[1];
        _undefinedValue = (T)Enum.ToObject(typeof(T), -1);

        _shuffledValues = (T[])values.Clone();
        new Random(42).Shuffle(_shuffledValues);
    }

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("Construct")]
    public HashSet<T> HashSet_Construct() =>
        [_v0, _v1, _v2, _v3];

    [Benchmark]
    [BenchmarkCategory("Construct")]
    public EnumSet<T> EnumSet_Of() =>
        EnumSet.Of(_v0, _v1, _v2, _v3);

    [Benchmark]
    [BenchmarkCategory("Construct")]
    public EnumSet<T> EnumSet_CollectionExpression() =>
        [_v0, _v1, _v2, _v3];

    [Benchmark]
    [BenchmarkCategory("Construct")]
    public SmallEnumSet<T> SmallEnumSet_Of() =>
        SmallEnumSet.Of(_v0, _v1, _v2, _v3);

    [Benchmark]
    [BenchmarkCategory("Construct")]
    public SmallEnumSet<T> SmallEnumSet_CollectionExpression() =>
        [_v0, _v1, _v2, _v3];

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
    public bool SmallEnumSet_ContainsHit() =>
        _smallEnumSet.Contains(_hitValue);

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("ContainsMiss")]
    public bool HashSet_ContainsMiss() =>
        _hashSet.Contains(_missValue);

    [Benchmark]
    [BenchmarkCategory("ContainsMiss")]
    public bool EnumSet_ContainsMiss() =>
        _enumSet.Contains(_missValue);

    [Benchmark]
    [BenchmarkCategory("ContainsMiss")]
    public bool SmallEnumSet_ContainsMiss() =>
        _smallEnumSet.Contains(_missValue);

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("ContainsUndefined")]
    public bool HashSet_ContainsUndefined() =>
        _hashSet.Contains(_undefinedValue);

    [Benchmark]
    [BenchmarkCategory("ContainsUndefined")]
    public bool EnumSet_ContainsUndefined() =>
        _enumSet.Contains(_undefinedValue);

    [Benchmark]
    [BenchmarkCategory("ContainsUndefined")]
    public bool SmallEnumSet_ContainsUndefined() =>
        _smallEnumSet.Contains(_undefinedValue);

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("ContainsBatch")]
    public int HashSet_ContainsBatch()
    {
        var count = 0;
        foreach (var value in _shuffledValues)
            if (_hashSet.Contains(value))
                count++;

        return count;
    }

    [Benchmark]
    [BenchmarkCategory("ContainsBatch")]
    public int EnumSet_ContainsBatch()
    {
        var count = 0;
        foreach (var value in _shuffledValues)
            if (_enumSet.Contains(value))
                count++;

        return count;
    }

    [Benchmark]
    [BenchmarkCategory("ContainsBatch")]
    public int SmallEnumSet_ContainsBatch()
    {
        var count = 0;
        foreach (var value in _shuffledValues)
            if (_smallEnumSet.Contains(value))
                count++;

        return count;
    }

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("AddAndRemove")]
    public bool HashSet_AddAndRemove() =>
        _hashSet.Add(_toggleValue) & _hashSet.Remove(_toggleValue);

    [Benchmark]
    [BenchmarkCategory("AddAndRemove")]
    public bool EnumSet_AddAndRemove() =>
        _enumSet.Add(_toggleValue) & _enumSet.Remove(_toggleValue);

    [Benchmark]
    [BenchmarkCategory("AddAndRemove")]
    public SmallEnumSet<T> SmallEnumSet_AddAndRemove() =>
        _smallEnumSet.Add(_toggleValue).Remove(_toggleValue);

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("Union")]
    public HashSet<T> HashSet_Union()
    {
        var result = new HashSet<T>(_hashSet);
        result.UnionWith(_otherHashSet);
        return result;
    }

    [Benchmark]
    [BenchmarkCategory("Union")]
    public EnumSet<T> EnumSet_Union()
    {
        var result = new EnumSet<T>(_enumSet);
        result.UnionWith(_otherEnumSet);
        return result;
    }

    [Benchmark]
    [BenchmarkCategory("Union")]
    public SmallEnumSet<T> SmallEnumSet_Union() =>
        _smallEnumSet | _otherSmallEnumSet;

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("Intersect")]
    public HashSet<T> HashSet_Intersect()
    {
        var result = new HashSet<T>(_hashSet);
        result.IntersectWith(_otherHashSet);
        return result;
    }

    [Benchmark]
    [BenchmarkCategory("Intersect")]
    public EnumSet<T> EnumSet_Intersect()
    {
        var result = new EnumSet<T>(_enumSet);
        result.IntersectWith(_otherEnumSet);
        return result;
    }

    [Benchmark]
    [BenchmarkCategory("Intersect")]
    public SmallEnumSet<T> SmallEnumSet_Intersect() =>
        _smallEnumSet & _otherSmallEnumSet;

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("Except")]
    public HashSet<T> HashSet_Except()
    {
        var result = new HashSet<T>(_hashSet);
        result.ExceptWith(_otherHashSet);
        return result;
    }

    [Benchmark]
    [BenchmarkCategory("Except")]
    public EnumSet<T> EnumSet_Except()
    {
        var result = new EnumSet<T>(_enumSet);
        result.ExceptWith(_otherEnumSet);
        return result;
    }

    [Benchmark]
    [BenchmarkCategory("Except")]
    public SmallEnumSet<T> SmallEnumSet_Except() =>
        _smallEnumSet - _otherSmallEnumSet;

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("SymmetricExcept")]
    public HashSet<T> HashSet_SymmetricExcept()
    {
        var result = new HashSet<T>(_hashSet);
        result.SymmetricExceptWith(_otherHashSet);
        return result;
    }

    [Benchmark]
    [BenchmarkCategory("SymmetricExcept")]
    public EnumSet<T> EnumSet_SymmetricExcept()
    {
        var result = new EnumSet<T>(_enumSet);
        result.SymmetricExceptWith(_otherEnumSet);
        return result;
    }

    [Benchmark]
    [BenchmarkCategory("SymmetricExcept")]
    public SmallEnumSet<T> SmallEnumSet_SymmetricExcept() =>
        _smallEnumSet ^ _otherSmallEnumSet;

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("Complement")]
    public HashSet<T> HashSet_Complement()
    {
        var result = new HashSet<T>(_allHashSet);
        result.ExceptWith(_hashSet);
        return result;
    }

    [Benchmark]
    [BenchmarkCategory("Complement")]
    public EnumSet<T> EnumSet_Complement() =>
        EnumSet.ComplementOf(_enumSet);

    [Benchmark]
    [BenchmarkCategory("Complement")]
    public SmallEnumSet<T> SmallEnumSet_Complement() =>
        ~_smallEnumSet;

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("SetEquals")]
    public bool HashSet_SetEquals() =>
        _hashSet.SetEquals(_equalHashSet);

    [Benchmark]
    [BenchmarkCategory("SetEquals")]
    public bool EnumSet_SetEquals() =>
        _enumSet.SetEquals(_equalEnumSet);

    [Benchmark]
    [BenchmarkCategory("SetEquals")]
    public bool SmallEnumSet_SetEquals() =>
        _smallEnumSet.SetEquals(_equalSmallEnumSet);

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

    [Benchmark]
    [BenchmarkCategory("Foreach")]
    public int SmallEnumSet_Foreach()
    {
        var sum = 0;
        foreach (var item in _smallEnumSet)
        {
            var v = item;
            sum += Unsafe.As<T, int>(ref v);
        }

        return sum;
    }
}
