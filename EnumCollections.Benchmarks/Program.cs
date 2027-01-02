using System;
using System.Reflection;
using BenchmarkDotNet.Running;

namespace EnumCollections.Benchmarks;

public static class Program
{
    public static void Main(string[] args)
    {
        ValidateBenchmarkEnums();
        BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }

    private static void ValidateBenchmarkEnums()
    {
        var metadataType = typeof(EnumSet<>).Assembly
            .GetType("EnumCollections.EnumMetadata`1", throwOnError: true)!
            .MakeGenericType(typeof(LargeUnboundedSparseEnum));

        var mode = metadataType.GetField("Mode", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null)?.ToString();
        if (mode != "LinearProbe")
            throw new InvalidOperationException(
                $"Expected EnumMetadata<{nameof(LargeUnboundedSparseEnum)}>.Mode to be LinearProbe, but was '{mode}'.");

        var isLarge = (bool)(metadataType.GetField("IsLarge", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) ?? false);
        if (!isLarge)
            throw new InvalidOperationException(
                $"Expected EnumMetadata<{nameof(LargeUnboundedSparseEnum)}>.IsLarge to be true.");
    }
}
