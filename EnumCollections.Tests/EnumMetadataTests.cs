using System;
using System.Linq;
using NUnit.Framework;

namespace EnumCollections.Tests;

[TestFixture]
public class EnumMetadataTests
{
    private enum EmptyEnum { }

    private enum SingleValueEnum
    {
        Only = 42
    }

    private enum ContiguousZeroBasedEnum
    {
        Zero = 0,
        One = 1,
        Two = 2
    }

    private enum ContiguousNonZeroStartEnum
    {
        Ten = 10,
        Eleven = 11,
        Twelve = 12
    }

    private enum ContiguousNegativeToPositiveEnum
    {
        MinusTwo = -2,
        MinusOne = -1,
        Zero = 0,
        One = 1,
        Two = 2
    }

    private enum ContiguousNegativeAliasedEnum
    {
        MinusTwo = -2,
        MinusOne = -1,
        MinusOneAlias = -1,
        Zero = 0,
        ZeroAlias = 0,
        One = 1
    }

    private enum SparseSmallEnum
    {
        Low = 0,
        Mid = 5,
        High = 20
    }

    private enum SparseNegativeEnum
    {
        Min = -10,
        Zero = 0,
        Max = 10
    }

    private enum SparseBoundary512Enum
    {
        Start = 0,
        End = 512
    }

    private enum SparseBoundary512NegativeEnum
    {
        Start = -256,
        End = 256
    }

    private enum DictionaryBoundary513Enum
    {
        Start = 0,
        End = 513
    }

    private enum DictionaryBoundary513NegativeEnum
    {
        Start = -256,
        End = 257
    }

    private enum SByteExtremeContiguousEnum : sbyte
    {
        Min = sbyte.MinValue,
        Next = sbyte.MinValue + 1,
        Third = sbyte.MinValue + 2
    }

    private enum SByteExtremeSparseEnum : sbyte
    {
        Min = sbyte.MinValue,
        Zero = 0,
        Max = sbyte.MaxValue
    }

    private enum ByteExtremeSparseEnum : byte
    {
        Min = byte.MinValue,
        Mid = 128,
        Max = byte.MaxValue
    }

    private enum ShortExtremeEnum : short
    {
        Min = short.MinValue,
        Zero = 0,
        Max = short.MaxValue
    }

    private enum UShortExtremeEnum : ushort
    {
        Min = ushort.MinValue,
        Mid = 30000,
        Max = ushort.MaxValue
    }

    private enum IntExtremeEnum : int
    {
        Min = int.MinValue,
        Zero = 0,
        Max = int.MaxValue
    }

    private enum UIntExtremeEnum : uint
    {
        Min = uint.MinValue,
        Mid = 1000,
        Max = uint.MaxValue
    }

    private enum LongExtremeContiguousEnum : long
    {
        Min = long.MinValue,
        Next = long.MinValue + 1
    }

    private enum LongExtremeDictionaryEnum : long
    {
        Min = long.MinValue,
        Max = long.MaxValue
    }

    private enum ULongExtremeContiguousEnum : ulong
    {
        Penultimate = ulong.MaxValue - 1,
        Max = ulong.MaxValue
    }

    private enum ULongExtremeDictionaryEnum : ulong
    {
        Min = ulong.MinValue,
        Max = ulong.MaxValue
    }

    [Test]
    public void EmptyEnum_SelectsEmptyMode_AndAllocatesNoBackingLookup()
    {
        Assert.That(EnumMetadata<EmptyEnum>.Mode, Is.EqualTo(LookupMode.Empty));
        Assert.That(EnumMetadata<EmptyEnum>.SparseTable, Is.Null);
        Assert.That(EnumMetadata<EmptyEnum>.BitPositionMap, Is.Null);
        Assert.That(EnumMetadata<EmptyEnum>.Values, Is.Empty);

        Assert.That(EnumMetadata<EmptyEnum>.TryGetBitPosition((EmptyEnum)0, out var bit), Is.False);
        Assert.That(bit, Is.EqualTo(0));

        var set = EnumSet.NoneOf<EmptyEnum>();
        Assert.That(set.Contains((EmptyEnum)0), Is.False);
        Assert.That(set.Remove((EmptyEnum)0), Is.False);
        Assert.Throws<ArgumentOutOfRangeException>(() => set.Add((EmptyEnum)0));
    }

    [Test]
    public void ContiguousEnums_SelectContiguousMode_AndAllocateNoBackingLookup()
    {
        AssertContiguous<SingleValueEnum>();
        AssertContiguous<ContiguousZeroBasedEnum>();
        AssertContiguous<ContiguousNonZeroStartEnum>();
        AssertContiguous<ContiguousNegativeToPositiveEnum>();
        AssertContiguous<ContiguousNegativeAliasedEnum>();
        AssertContiguous<SByteExtremeContiguousEnum>();
        AssertContiguous<LongExtremeContiguousEnum>();
        AssertContiguous<ULongExtremeContiguousEnum>();
        AssertContiguous<EnumSetTests.LargeEnum>();
    }

    [Test]
    public void BoundedSparseEnums_SelectSparseTableMode_AndOnlyAllocateSparseTable()
    {
        AssertSparseTable<SparseSmallEnum>(expectedTableLength: 21);
        AssertSparseTable<SparseNegativeEnum>(expectedTableLength: 21);
        AssertSparseTable<SparseBoundary512Enum>(expectedTableLength: 513);
        AssertSparseTable<SparseBoundary512NegativeEnum>(expectedTableLength: 513);
        AssertSparseTable<SByteExtremeSparseEnum>(expectedTableLength: 256);
        AssertSparseTable<ByteExtremeSparseEnum>(expectedTableLength: 256);
    }

    [Test]
    public void UnboundedSparseEnums_SelectDictionaryMode_AndOnlyAllocateDictionary()
    {
        AssertDictionary<DictionaryBoundary513Enum>();
        AssertDictionary<DictionaryBoundary513NegativeEnum>();
        AssertDictionary<ShortExtremeEnum>();
        AssertDictionary<UShortExtremeEnum>();
        AssertDictionary<IntExtremeEnum>();
        AssertDictionary<UIntExtremeEnum>();
        AssertDictionary<LongExtremeDictionaryEnum>();
        AssertDictionary<ULongExtremeDictionaryEnum>();
    }

    [Test]
    public void SignedEnums_OrderValuesInTrueAscendingNumericalOrder()
    {
        Assert.That(EnumMetadata<ContiguousNegativeToPositiveEnum>.Values, Is.EqualTo(new[]
        {
            ContiguousNegativeToPositiveEnum.MinusTwo,
            ContiguousNegativeToPositiveEnum.MinusOne,
            ContiguousNegativeToPositiveEnum.Zero,
            ContiguousNegativeToPositiveEnum.One,
            ContiguousNegativeToPositiveEnum.Two
        }));

        var all = EnumSet.AllOf<ContiguousNegativeToPositiveEnum>();
        Assert.That(all.ToArray(), Is.EqualTo(new[]
        {
            ContiguousNegativeToPositiveEnum.MinusTwo,
            ContiguousNegativeToPositiveEnum.MinusOne,
            ContiguousNegativeToPositiveEnum.Zero,
            ContiguousNegativeToPositiveEnum.One,
            ContiguousNegativeToPositiveEnum.Two
        }));
    }

    [Test]
    public void ContiguousNegativeAliasedEnum_ResolvesAliasesAndEnumeratesInAscendingOrder()
    {
        Assert.That(EnumMetadata<ContiguousNegativeAliasedEnum>.Values, Is.EqualTo(new[]
        {
            ContiguousNegativeAliasedEnum.MinusTwo,
            ContiguousNegativeAliasedEnum.MinusOne,
            ContiguousNegativeAliasedEnum.Zero,
            ContiguousNegativeAliasedEnum.One
        }));

        Assert.That(EnumMetadata<ContiguousNegativeAliasedEnum>.TryGetBitPosition(ContiguousNegativeAliasedEnum.MinusOne, out var bit1), Is.True);
        Assert.That(EnumMetadata<ContiguousNegativeAliasedEnum>.TryGetBitPosition(ContiguousNegativeAliasedEnum.MinusOneAlias, out var bit2), Is.True);
        Assert.That(bit1, Is.EqualTo(1));
        Assert.That(bit2, Is.EqualTo(bit1));

        var set = EnumSet.Of(ContiguousNegativeAliasedEnum.MinusOneAlias, ContiguousNegativeAliasedEnum.ZeroAlias);
        Assert.That(set.Count, Is.EqualTo(2));
        Assert.That(set.Contains(ContiguousNegativeAliasedEnum.MinusOne), Is.True);
        Assert.That(set.Contains(ContiguousNegativeAliasedEnum.Zero), Is.True);
        Assert.That(set.ToArray(), Is.EqualTo(new[]
        {
            ContiguousNegativeAliasedEnum.MinusOne,
            ContiguousNegativeAliasedEnum.Zero
        }));
    }

    [Test]
    public void UndefinedValues_BelowMinInGapsAndAboveMax_ReturnFalseAndThrowOnAdd()
    {
        // Contiguous
        AssertUndefined((ContiguousNonZeroStartEnum)9);
        AssertUndefined((ContiguousNonZeroStartEnum)13);
        AssertUndefined((ContiguousNegativeToPositiveEnum)(-3));
        AssertUndefined((ContiguousNegativeToPositiveEnum)3);
        AssertUndefined((SingleValueEnum)41);
        AssertUndefined((SingleValueEnum)43);

        // SparseTable
        AssertUndefined((SparseSmallEnum)(-1));
        AssertUndefined((SparseSmallEnum)1);
        AssertUndefined((SparseSmallEnum)19);
        AssertUndefined((SparseSmallEnum)21);
        AssertUndefined((SparseNegativeEnum)(-11));
        AssertUndefined((SparseNegativeEnum)(-5));
        AssertUndefined((SparseNegativeEnum)5);
        AssertUndefined((SparseNegativeEnum)11);
        AssertUndefined((SparseBoundary512Enum)(-1));
        AssertUndefined((SparseBoundary512Enum)256);
        AssertUndefined((SparseBoundary512Enum)513);

        // Dictionary
        AssertUndefined((DictionaryBoundary513Enum)(-1));
        AssertUndefined((DictionaryBoundary513Enum)256);
        AssertUndefined((DictionaryBoundary513Enum)514);
        AssertUndefined((LongExtremeDictionaryEnum)0L);
        AssertUndefined((LongExtremeDictionaryEnum)(long.MinValue + 1));
        AssertUndefined((LongExtremeDictionaryEnum)(long.MaxValue - 1));
        AssertUndefined((ULongExtremeDictionaryEnum)1UL);
        AssertUndefined((ULongExtremeDictionaryEnum)(ulong.MaxValue - 1));
    }

    [Test]
    public void AllEightUnderlyingIntegralTypes_WorkAccuratelyWithEnumSet()
    {
        AssertAllValuesRoundTrip<SByteExtremeContiguousEnum>();
        AssertAllValuesRoundTrip<SByteExtremeSparseEnum>();
        AssertAllValuesRoundTrip<ByteExtremeSparseEnum>();
        AssertAllValuesRoundTrip<ShortExtremeEnum>();
        AssertAllValuesRoundTrip<UShortExtremeEnum>();
        AssertAllValuesRoundTrip<IntExtremeEnum>();
        AssertAllValuesRoundTrip<UIntExtremeEnum>();
        AssertAllValuesRoundTrip<LongExtremeContiguousEnum>();
        AssertAllValuesRoundTrip<LongExtremeDictionaryEnum>();
        AssertAllValuesRoundTrip<ULongExtremeContiguousEnum>();
        AssertAllValuesRoundTrip<ULongExtremeDictionaryEnum>();
    }

    [Test]
    public void ExtremeContiguousEnums_RejectWrappedAndOutOfRangeValues()
    {
        AssertUndefined((SByteExtremeContiguousEnum)sbyte.MaxValue);
        AssertUndefined((SByteExtremeContiguousEnum)(sbyte.MinValue + 3));
        AssertUndefined((LongExtremeContiguousEnum)long.MaxValue);
        AssertUndefined((LongExtremeContiguousEnum)0L);
        AssertUndefined((LongExtremeContiguousEnum)(long.MinValue + 2));
        AssertUndefined((ULongExtremeContiguousEnum)0UL);
        AssertUndefined((ULongExtremeContiguousEnum)(ulong.MaxValue - 2));
    }

    private static void AssertContiguous<T>() where T : struct, Enum
    {
        Assert.That(EnumMetadata<T>.Mode, Is.EqualTo(LookupMode.Contiguous), typeof(T).Name);
        Assert.That(EnumMetadata<T>.SparseTable, Is.Null, typeof(T).Name);
        Assert.That(EnumMetadata<T>.BitPositionMap, Is.Null, typeof(T).Name);
        AssertAllBitPositionsMatchValues<T>();
    }

    private static void AssertSparseTable<T>(int expectedTableLength) where T : struct, Enum
    {
        Assert.That(EnumMetadata<T>.Mode, Is.EqualTo(LookupMode.SparseTable), typeof(T).Name);
        Assert.That(EnumMetadata<T>.SparseTable, Is.Not.Null, typeof(T).Name);
        Assert.That(EnumMetadata<T>.SparseTable!.Length, Is.EqualTo(expectedTableLength), typeof(T).Name);
        Assert.That(EnumMetadata<T>.BitPositionMap, Is.Null, typeof(T).Name);
        AssertAllBitPositionsMatchValues<T>();
    }

    private static void AssertDictionary<T>() where T : struct, Enum
    {
        Assert.That(EnumMetadata<T>.Mode, Is.EqualTo(LookupMode.Dictionary), typeof(T).Name);
        Assert.That(EnumMetadata<T>.SparseTable, Is.Null, typeof(T).Name);
        Assert.That(EnumMetadata<T>.BitPositionMap, Is.Not.Null, typeof(T).Name);
        AssertAllBitPositionsMatchValues<T>();
    }

    private static void AssertAllBitPositionsMatchValues<T>() where T : struct, Enum
    {
        var values = EnumMetadata<T>.Values;
        for (var i = 0; i < values.Length; i++)
        {
            Assert.That(EnumMetadata<T>.TryGetBitPosition(values[i], out var bit), Is.True, $"{typeof(T).Name}[{i}]");
            Assert.That(bit, Is.EqualTo(i), $"{typeof(T).Name}[{i}]");
        }
    }

    private static void AssertUndefined<T>(T undefinedValue) where T : struct, Enum
    {
        Assert.That(EnumMetadata<T>.TryGetBitPosition(undefinedValue, out var bit), Is.False, $"{typeof(T).Name}({undefinedValue})");
        Assert.That(bit, Is.EqualTo(0), $"{typeof(T).Name}({undefinedValue})");

        var set = EnumSet.AllOf<T>();
        Assert.That(set.Contains(undefinedValue), Is.False, $"{typeof(T).Name}({undefinedValue})");
        Assert.That(set.Remove(undefinedValue), Is.False, $"{typeof(T).Name}({undefinedValue})");
        Assert.Throws<ArgumentOutOfRangeException>(() => set.Add(undefinedValue), $"{typeof(T).Name}({undefinedValue})");
    }

    private static void AssertAllValuesRoundTrip<T>() where T : struct, Enum
    {
        var expected = EnumMetadata<T>.Values;
        var set = EnumSet.NoneOf<T>();

        foreach (var value in expected)
        {
            Assert.That(set.Add(value), Is.True, $"{typeof(T).Name} Add({value})");
            Assert.That(set.Add(value), Is.False, $"{typeof(T).Name} duplicate Add({value})");
            Assert.That(set.Contains(value), Is.True, $"{typeof(T).Name} Contains({value})");
        }

        Assert.That(set.Count, Is.EqualTo(expected.Length), typeof(T).Name);
        Assert.That(set.ToArray(), Is.EqualTo(expected), typeof(T).Name);
        Assert.That(set.SetEquals(EnumSet.AllOf<T>()), Is.True, typeof(T).Name);

        foreach (var value in expected)
        {
            Assert.That(set.Remove(value), Is.True, $"{typeof(T).Name} Remove({value})");
            Assert.That(set.Remove(value), Is.False, $"{typeof(T).Name} duplicate Remove({value})");
            Assert.That(set.Contains(value), Is.False, $"{typeof(T).Name} !Contains({value})");
        }

        Assert.That(set, Is.Empty, typeof(T).Name);
    }
}
