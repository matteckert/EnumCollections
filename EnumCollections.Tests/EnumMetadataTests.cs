using System;
using System.Collections.Generic;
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

    private enum SByteCrossingZeroContiguousEnum : sbyte
    {
        MinusTwo = -2,
        MinusOne = -1,
        Zero = 0,
        One = 1
    }

    private enum SByteExtremeSparseEnum : sbyte
    {
        Min = sbyte.MinValue,
        Zero = 0,
        Max = sbyte.MaxValue
    }

    private enum ByteExtremeContiguousEnum : byte
    {
        Penultimate = byte.MaxValue - 1,
        Max = byte.MaxValue
    }

    private enum ByteExtremeSparseEnum : byte
    {
        Min = byte.MinValue,
        Mid = 128,
        Max = byte.MaxValue
    }

    private enum ShortExtremeContiguousEnum : short
    {
        Min = short.MinValue,
        Next = short.MinValue + 1,
        Third = short.MinValue + 2
    }

    private enum ShortExtremeEnum : short
    {
        Min = short.MinValue,
        Zero = 0,
        Max = short.MaxValue
    }

    private enum UShortExtremeContiguousEnum : ushort
    {
        Penultimate = ushort.MaxValue - 1,
        Max = ushort.MaxValue
    }

    private enum UShortExtremeEnum : ushort
    {
        Min = ushort.MinValue,
        Mid = 30000,
        Max = ushort.MaxValue
    }

    private enum IntExtremeContiguousEnum : int
    {
        Min = int.MinValue,
        Next = int.MinValue + 1,
        Third = int.MinValue + 2
    }

    private enum IntExtremeEnum : int
    {
        Min = int.MinValue,
        Zero = 0,
        Max = int.MaxValue
    }

    private enum UIntExtremeContiguousEnum : uint
    {
        Penultimate = uint.MaxValue - 1,
        Max = uint.MaxValue
    }

    private enum UIntExtremeEnum : uint
    {
        Min = uint.MinValue,
        Mid = 1000,
        Max = uint.MaxValue
    }

    private enum SparseAliasedEnum
    {
        Neg = -5,
        NegAlias = -5,
        Zero = 0,
        High = 10,
        HighAlias = 10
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

    private enum SentinelCollisionULongEnum : ulong
    {
        Zero = 0UL,
        Mid = 1_000UL,
        MaxMinusTwo = ulong.MaxValue - 2,
        MaxMinusOne = ulong.MaxValue - 1,
        Max = ulong.MaxValue
    }

    private enum SignedBoundaryHashEnum : long
    {
        Min = long.MinValue,
        MinusOne = -1L,
        Zero = 0L,
        MaxMinusOne = long.MaxValue - 1,
        Max = long.MaxValue
    }

    private enum LongUnboundedSparseNoZeroEnum : long
    {
        Low = 1_000L,
        Mid = 5_000L,
        High = 10_000L
    }

    private enum ULongUnboundedSparseNoExtremesEnum : ulong
    {
        Low = 1_000UL,
        Mid = 5_000UL,
        High = 10_000UL
    }

    private enum UnboundedSparseAliasedEnum
    {
        Neg = -1_000,
        NegAlias = -1_000,
        Zero = 0,
        ZeroAlias = 0,
        High = 10_000,
        HighAlias = 10_000
    }

    private enum LinearProbeLargeSparseEnum
    {
        // Quadratic spacing avoids arithmetic-progression resonance with Fibonacci/multiplicative hashing,
        // forcing the static constructor to fall back to LookupMode.LinearProbe.
        V000 = 0 * 0 * 7, V001 = 1 * 1 * 7, V002 = 2 * 2 * 7, V003 = 3 * 3 * 7, V004 = 4 * 4 * 7,
        V005 = 5 * 5 * 7, V006 = 6 * 6 * 7, V007 = 7 * 7 * 7, V008 = 8 * 8 * 7, V009 = 9 * 9 * 7,
        V010 = 10 * 10 * 7, V011 = 11 * 11 * 7, V012 = 12 * 12 * 7, V013 = 13 * 13 * 7, V014 = 14 * 14 * 7,
        V015 = 15 * 15 * 7, V016 = 16 * 16 * 7, V017 = 17 * 17 * 7, V018 = 18 * 18 * 7, V019 = 19 * 19 * 7,
        V020 = 20 * 20 * 7, V021 = 21 * 21 * 7, V022 = 22 * 22 * 7, V023 = 23 * 23 * 7, V024 = 24 * 24 * 7,
        V025 = 25 * 25 * 7, V026 = 26 * 26 * 7, V027 = 27 * 27 * 7, V028 = 28 * 28 * 7, V029 = 29 * 29 * 7,
        V030 = 30 * 30 * 7, V031 = 31 * 31 * 7, V032 = 32 * 32 * 7, V033 = 33 * 33 * 7, V034 = 34 * 34 * 7,
        V035 = 35 * 35 * 7, V036 = 36 * 36 * 7, V037 = 37 * 37 * 7, V038 = 38 * 38 * 7, V039 = 39 * 39 * 7,
        V040 = 40 * 40 * 7, V041 = 41 * 41 * 7, V042 = 42 * 42 * 7, V043 = 43 * 43 * 7, V044 = 44 * 44 * 7,
        V045 = 45 * 45 * 7, V046 = 46 * 46 * 7, V047 = 47 * 47 * 7, V048 = 48 * 48 * 7, V049 = 49 * 49 * 7,
        V050 = 50 * 50 * 7, V051 = 51 * 51 * 7, V052 = 52 * 52 * 7, V053 = 53 * 53 * 7, V054 = 54 * 54 * 7,
        V055 = 55 * 55 * 7, V056 = 56 * 56 * 7, V057 = 57 * 57 * 7, V058 = 58 * 58 * 7, V059 = 59 * 59 * 7,
        V060 = 60 * 60 * 7, V061 = 61 * 61 * 7, V062 = 62 * 62 * 7, V063 = 63 * 63 * 7, V064 = 64 * 64 * 7,
        V065 = 65 * 65 * 7, V066 = 66 * 66 * 7, V067 = 67 * 67 * 7, V068 = 68 * 68 * 7, V069 = 69 * 69 * 7,
        V070 = 70 * 70 * 7, V071 = 71 * 71 * 7, V072 = 72 * 72 * 7, V073 = 73 * 73 * 7, V074 = 74 * 74 * 7,
        V075 = 75 * 75 * 7, V076 = 76 * 76 * 7, V077 = 77 * 77 * 7, V078 = 78 * 78 * 7, V079 = 79 * 79 * 7,
        V080 = 80 * 80 * 7, V081 = 81 * 81 * 7, V082 = 82 * 82 * 7, V083 = 83 * 83 * 7, V084 = 84 * 84 * 7,
        V085 = 85 * 85 * 7, V086 = 86 * 86 * 7, V087 = 87 * 87 * 7, V088 = 88 * 88 * 7, V089 = 89 * 89 * 7,
        V090 = 90 * 90 * 7, V091 = 91 * 91 * 7, V092 = 92 * 92 * 7, V093 = 93 * 93 * 7, V094 = 94 * 94 * 7,
        V095 = 95 * 95 * 7, V096 = 96 * 96 * 7, V097 = 97 * 97 * 7, V098 = 98 * 98 * 7, V099 = 99 * 99 * 7,
        V100 = 100 * 100 * 7, V101 = 101 * 101 * 7, V102 = 102 * 102 * 7, V103 = 103 * 103 * 7, V104 = 104 * 104 * 7,
        V105 = 105 * 105 * 7, V106 = 106 * 106 * 7, V107 = 107 * 107 * 7, V108 = 108 * 108 * 7, V109 = 109 * 109 * 7,
        V110 = 110 * 110 * 7, V111 = 111 * 111 * 7, V112 = 112 * 112 * 7, V113 = 113 * 113 * 7, V114 = 114 * 114 * 7,
        V115 = 115 * 115 * 7, V116 = 116 * 116 * 7, V117 = 117 * 117 * 7, V118 = 118 * 118 * 7, V119 = 119 * 119 * 7
    }

    [Test]
    public void EmptyEnum_SelectsEmptyMode_AndAllocatesNoBackingLookup()
    {
        Assert.That(EnumMetadata<EmptyEnum>.Mode, Is.EqualTo(LookupMode.Empty));
        Assert.That(EnumMetadata<EmptyEnum>.SparseTable, Is.Null);
        Assert.That(EnumMetadata<EmptyEnum>.HashTable, Is.Null);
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
        AssertContiguous<SByteCrossingZeroContiguousEnum>();
        AssertContiguous<ByteExtremeContiguousEnum>();
        AssertContiguous<ShortExtremeContiguousEnum>();
        AssertContiguous<UShortExtremeContiguousEnum>();
        AssertContiguous<IntExtremeContiguousEnum>();
        AssertContiguous<UIntExtremeContiguousEnum>();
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
        AssertSparseTable<SparseAliasedEnum>(expectedTableLength: 16);
    }

    [Test]
    public void UnboundedSparseEnums_SelectPerfectHashMode_AndOnlyAllocateHashTable()
    {
        AssertPerfectHash<DictionaryBoundary513Enum>();
        AssertPerfectHash<DictionaryBoundary513NegativeEnum>();
        AssertPerfectHash<ShortExtremeEnum>();
        AssertPerfectHash<UShortExtremeEnum>();
        AssertPerfectHash<IntExtremeEnum>();
        AssertPerfectHash<UIntExtremeEnum>();
        AssertPerfectHash<LongExtremeDictionaryEnum>();
        AssertPerfectHash<ULongExtremeDictionaryEnum>();
        AssertPerfectHash<SentinelCollisionULongEnum>();
        AssertPerfectHash<SignedBoundaryHashEnum>();
        AssertPerfectHash<UnboundedSparseAliasedEnum>();
    }

    [Test]
    public void LargeUnboundedSparseEnum_FallsBackToLinearProbeMode_AndResolvesAllValues()
    {
        AssertLinearProbe<LinearProbeLargeSparseEnum>();
        AssertAllValuesRoundTrip<LinearProbeLargeSparseEnum>();

        AssertUndefined((LinearProbeLargeSparseEnum)(-1));
        AssertUndefined((LinearProbeLargeSparseEnum)1);
        AssertUndefined((LinearProbeLargeSparseEnum)505);
        AssertUndefined((LinearProbeLargeSparseEnum)int.MinValue);
        AssertUndefined((LinearProbeLargeSparseEnum)int.MaxValue);
        AssertUndefined((LinearProbeLargeSparseEnum)(119 * 119 * 7 - 1));
        AssertUndefined((LinearProbeLargeSparseEnum)(119 * 119 * 7 + 1));

        var emptySlot = EnumMetadata<LinearProbeLargeSparseEnum>.HashTable!.First(static e => e.Bit < 0);
        Assert.That(emptySlot.Key, Is.EqualTo(0x8000_0000_0000_0000UL));
    }

    [Test]
    public void PerfectHash_ImpossibleSentinel_And64BitSentinelGuard_HandleExtremeAndUndefinedValues()
    {
        const ulong impossibleSentinelKey = 0x8000_0000_0000_0000UL;

        // <= 32-bit PerfectHash enums use the unreachable 64-bit sentinel key in all empty slots.
        AssertPerfectHash<ShortExtremeEnum>();
        Assert.That(EnumMetadata<ShortExtremeEnum>.HashTable!.Where(static e => e.Bit < 0).All(static e => e.Key == impossibleSentinelKey), Is.True);
        AssertAllValuesRoundTrip<ShortExtremeEnum>();
        AssertUndefined((ShortExtremeEnum)(-1));
        AssertUndefined((ShortExtremeEnum)1);
        AssertUndefined((ShortExtremeEnum)(short.MinValue + 1));
        AssertUndefined((ShortExtremeEnum)(short.MaxValue - 1));

        AssertPerfectHash<UShortExtremeEnum>();
        Assert.That(EnumMetadata<UShortExtremeEnum>.HashTable!.Where(static e => e.Bit < 0).All(static e => e.Key == impossibleSentinelKey), Is.True);
        AssertAllValuesRoundTrip<UShortExtremeEnum>();
        AssertUndefined((UShortExtremeEnum)1);
        AssertUndefined((UShortExtremeEnum)(ushort.MaxValue - 1));

        AssertPerfectHash<DictionaryBoundary513NegativeEnum>();
        Assert.That(EnumMetadata<DictionaryBoundary513NegativeEnum>.HashTable!.Where(static e => e.Bit < 0).All(static e => e.Key == impossibleSentinelKey), Is.True);
        AssertAllValuesRoundTrip<DictionaryBoundary513NegativeEnum>();
        AssertUndefined((DictionaryBoundary513NegativeEnum)0);
        AssertUndefined((DictionaryBoundary513NegativeEnum)(-1));
        AssertUndefined((DictionaryBoundary513NegativeEnum)int.MinValue);
        AssertUndefined((DictionaryBoundary513NegativeEnum)int.MaxValue);

        AssertPerfectHash<IntExtremeEnum>();
        Assert.That(EnumMetadata<IntExtremeEnum>.HashTable!.Where(static e => e.Bit < 0).All(static e => e.Key == impossibleSentinelKey), Is.True);
        AssertAllValuesRoundTrip<IntExtremeEnum>();
        AssertUndefined((IntExtremeEnum)(-1));
        AssertUndefined((IntExtremeEnum)1);
        AssertUndefined((IntExtremeEnum)(int.MinValue + 1));
        AssertUndefined((IntExtremeEnum)(int.MaxValue - 1));

        AssertPerfectHash<UIntExtremeEnum>();
        Assert.That(EnumMetadata<UIntExtremeEnum>.HashTable!.Where(static e => e.Bit < 0).All(static e => e.Key == impossibleSentinelKey), Is.True);
        AssertAllValuesRoundTrip<UIntExtremeEnum>();
        AssertUndefined((UIntExtremeEnum)1U);
        AssertUndefined((UIntExtremeEnum)0x7FFF_FFFFU);
        AssertUndefined((UIntExtremeEnum)0x8000_0000U);
        AssertUndefined((UIntExtremeEnum)(uint.MaxValue - 1));

        // 64-bit PerfectHash enums guard empty slots with entry.Bit >= 0 so even a lookup
        // matching the chosen sentinelKey (or long.MinValue / ulong.MaxValue) returns false.
        AssertPerfectHash<LongUnboundedSparseNoZeroEnum>();
        AssertAllValuesRoundTrip<LongUnboundedSparseNoZeroEnum>();
        var longSentinel = EnumMetadata<LongUnboundedSparseNoZeroEnum>.HashTable!.First(static e => e.Bit < 0).Key;
        AssertUndefined((LongUnboundedSparseNoZeroEnum)unchecked((long)longSentinel));
        AssertUndefined((LongUnboundedSparseNoZeroEnum)0L);
        AssertUndefined((LongUnboundedSparseNoZeroEnum)(-1L));
        AssertUndefined((LongUnboundedSparseNoZeroEnum)int.MinValue);
        AssertUndefined((LongUnboundedSparseNoZeroEnum)int.MaxValue);
        AssertUndefined((LongUnboundedSparseNoZeroEnum)long.MinValue);
        AssertUndefined((LongUnboundedSparseNoZeroEnum)long.MaxValue);

        AssertPerfectHash<ULongUnboundedSparseNoExtremesEnum>();
        AssertAllValuesRoundTrip<ULongUnboundedSparseNoExtremesEnum>();
        var uLongSentinel = EnumMetadata<ULongUnboundedSparseNoExtremesEnum>.HashTable!.First(static e => e.Bit < 0).Key;
        AssertUndefined((ULongUnboundedSparseNoExtremesEnum)uLongSentinel);
        AssertUndefined((ULongUnboundedSparseNoExtremesEnum)0UL);
        AssertUndefined((ULongUnboundedSparseNoExtremesEnum)unchecked((ulong)-1L));
        AssertUndefined((ULongUnboundedSparseNoExtremesEnum)impossibleSentinelKey);
        AssertUndefined((ULongUnboundedSparseNoExtremesEnum)ulong.MaxValue);

        AssertPerfectHash<LongExtremeDictionaryEnum>();
        AssertAllValuesRoundTrip<LongExtremeDictionaryEnum>();
        var longExtremeSentinel = EnumMetadata<LongExtremeDictionaryEnum>.HashTable!.First(static e => e.Bit < 0).Key;
        AssertUndefined((LongExtremeDictionaryEnum)unchecked((long)longExtremeSentinel));
        AssertUndefined((LongExtremeDictionaryEnum)0L);
        AssertUndefined((LongExtremeDictionaryEnum)(-1L));
        AssertUndefined((LongExtremeDictionaryEnum)int.MinValue);
        AssertUndefined((LongExtremeDictionaryEnum)int.MaxValue);

        AssertPerfectHash<ULongExtremeDictionaryEnum>();
        AssertAllValuesRoundTrip<ULongExtremeDictionaryEnum>();
        var uLongExtremeSentinel = EnumMetadata<ULongExtremeDictionaryEnum>.HashTable!.First(static e => e.Bit < 0).Key;
        AssertUndefined((ULongExtremeDictionaryEnum)uLongExtremeSentinel);
        AssertUndefined((ULongExtremeDictionaryEnum)impossibleSentinelKey);
        AssertUndefined((ULongExtremeDictionaryEnum)1UL);
    }

    [Test]
    public void SentinelKeySelection_SkipsOccupiedValues_AndNeverMatchesEmptySlots()
    {
        AssertPerfectHash<SentinelCollisionULongEnum>();
        var uLongTable = EnumMetadata<SentinelCollisionULongEnum>.HashTable!;
        var uLongEmptySlot = uLongTable.First(static e => e.Bit < 0);
        Assert.That(uLongEmptySlot.Key, Is.EqualTo(ulong.MaxValue - 3));
        AssertUndefined((SentinelCollisionULongEnum)uLongEmptySlot.Key);
        AssertUndefined((SentinelCollisionULongEnum)1UL);
        AssertUndefined((SentinelCollisionULongEnum)999UL);
        AssertUndefined((SentinelCollisionULongEnum)(ulong.MaxValue - 4));
        AssertAllValuesRoundTrip<SentinelCollisionULongEnum>();

        AssertPerfectHash<SignedBoundaryHashEnum>();
        var signedTable = EnumMetadata<SignedBoundaryHashEnum>.HashTable!;
        var signedEmptySlot = signedTable.First(static e => e.Bit < 0);
        Assert.That(signedEmptySlot.Key, Is.EqualTo(unchecked((ulong)(long.MaxValue - 2))));
        AssertUndefined((SignedBoundaryHashEnum)unchecked((long)signedEmptySlot.Key));
        AssertUndefined((SignedBoundaryHashEnum)(-2L));
        AssertUndefined((SignedBoundaryHashEnum)1L);
        AssertUndefined((SignedBoundaryHashEnum)(long.MinValue + 1));
        AssertAllValuesRoundTrip<SignedBoundaryHashEnum>();
    }

    [Test]
    public void UnboundedSparseAliasedEnum_ResolvesAliasesAndDeduplicatesValues()
    {
        AssertPerfectHash<UnboundedSparseAliasedEnum>();
        Assert.That(EnumMetadata<UnboundedSparseAliasedEnum>.Values, Is.EqualTo(new[]
        {
            UnboundedSparseAliasedEnum.Neg,
            UnboundedSparseAliasedEnum.Zero,
            UnboundedSparseAliasedEnum.High
        }));

        Assert.That(EnumMetadata<UnboundedSparseAliasedEnum>.TryGetBitPosition(UnboundedSparseAliasedEnum.Neg, out var bit1), Is.True);
        Assert.That(EnumMetadata<UnboundedSparseAliasedEnum>.TryGetBitPosition(UnboundedSparseAliasedEnum.NegAlias, out var bit2), Is.True);
        Assert.That(bit1, Is.EqualTo(0));
        Assert.That(bit2, Is.EqualTo(bit1));

        var set = EnumSet.Of(UnboundedSparseAliasedEnum.NegAlias, UnboundedSparseAliasedEnum.HighAlias);
        Assert.That(set.Count, Is.EqualTo(2));
        Assert.That(set.Contains(UnboundedSparseAliasedEnum.Neg), Is.True);
        Assert.That(set.Contains(UnboundedSparseAliasedEnum.High), Is.True);
        Assert.That(set.Contains(UnboundedSparseAliasedEnum.Zero), Is.False);
        AssertUndefined((UnboundedSparseAliasedEnum)500);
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

    [Test]
    public void FromUInt64_AllEightUnderlyingTypes_RoundTripsBoundaryAndNegativeValues()
    {
        // sbyte
        Assert.That(EnumMetadata<SByteExtremeSparseEnum>.FromUInt64(unchecked((ulong)(long)sbyte.MinValue)), Is.EqualTo(SByteExtremeSparseEnum.Min));
        Assert.That(EnumMetadata<SByteCrossingZeroContiguousEnum>.FromUInt64(unchecked((ulong)-1L)), Is.EqualTo(SByteCrossingZeroContiguousEnum.MinusOne));
        Assert.That(EnumMetadata<SByteExtremeSparseEnum>.FromUInt64(0UL), Is.EqualTo(SByteExtremeSparseEnum.Zero));
        Assert.That(EnumMetadata<SByteExtremeSparseEnum>.FromUInt64((ulong)sbyte.MaxValue), Is.EqualTo(SByteExtremeSparseEnum.Max));

        // byte
        Assert.That(EnumMetadata<ByteExtremeSparseEnum>.FromUInt64(byte.MinValue), Is.EqualTo(ByteExtremeSparseEnum.Min));
        Assert.That(EnumMetadata<ByteExtremeSparseEnum>.FromUInt64(128UL), Is.EqualTo(ByteExtremeSparseEnum.Mid));
        Assert.That(EnumMetadata<ByteExtremeSparseEnum>.FromUInt64(byte.MaxValue), Is.EqualTo(ByteExtremeSparseEnum.Max));

        // short
        Assert.That(EnumMetadata<ShortExtremeEnum>.FromUInt64(unchecked((ulong)(long)short.MinValue)), Is.EqualTo(ShortExtremeEnum.Min));
        Assert.That(EnumMetadata<ShortExtremeEnum>.FromUInt64(0UL), Is.EqualTo(ShortExtremeEnum.Zero));
        Assert.That(EnumMetadata<ShortExtremeEnum>.FromUInt64((ulong)short.MaxValue), Is.EqualTo(ShortExtremeEnum.Max));

        // ushort
        Assert.That(EnumMetadata<UShortExtremeEnum>.FromUInt64(ushort.MinValue), Is.EqualTo(UShortExtremeEnum.Min));
        Assert.That(EnumMetadata<UShortExtremeEnum>.FromUInt64(30000UL), Is.EqualTo(UShortExtremeEnum.Mid));
        Assert.That(EnumMetadata<UShortExtremeEnum>.FromUInt64(ushort.MaxValue), Is.EqualTo(UShortExtremeEnum.Max));

        // int (including negative bounds and aliases)
        Assert.That(EnumMetadata<IntExtremeEnum>.FromUInt64(unchecked((ulong)(long)int.MinValue)), Is.EqualTo(IntExtremeEnum.Min));
        Assert.That(EnumMetadata<ContiguousNegativeAliasedEnum>.FromUInt64(unchecked((ulong)-1L)), Is.EqualTo(ContiguousNegativeAliasedEnum.MinusOne));
        Assert.That(EnumMetadata<ContiguousNegativeAliasedEnum>.FromUInt64(unchecked((ulong)-1L)), Is.EqualTo(ContiguousNegativeAliasedEnum.MinusOneAlias));
        Assert.That(EnumMetadata<IntExtremeEnum>.FromUInt64(0UL), Is.EqualTo(IntExtremeEnum.Zero));
        Assert.That(EnumMetadata<IntExtremeEnum>.FromUInt64((ulong)int.MaxValue), Is.EqualTo(IntExtremeEnum.Max));

        // uint
        Assert.That(EnumMetadata<UIntExtremeEnum>.FromUInt64(uint.MinValue), Is.EqualTo(UIntExtremeEnum.Min));
        Assert.That(EnumMetadata<UIntExtremeEnum>.FromUInt64(1000UL), Is.EqualTo(UIntExtremeEnum.Mid));
        Assert.That(EnumMetadata<UIntExtremeEnum>.FromUInt64(uint.MaxValue), Is.EqualTo(UIntExtremeEnum.Max));

        // long
        Assert.That(EnumMetadata<LongExtremeDictionaryEnum>.FromUInt64(unchecked((ulong)long.MinValue)), Is.EqualTo(LongExtremeDictionaryEnum.Min));
        Assert.That(EnumMetadata<SignedBoundaryHashEnum>.FromUInt64(unchecked((ulong)-1L)), Is.EqualTo(SignedBoundaryHashEnum.MinusOne));
        Assert.That(EnumMetadata<SignedBoundaryHashEnum>.FromUInt64(0UL), Is.EqualTo(SignedBoundaryHashEnum.Zero));
        Assert.That(EnumMetadata<LongExtremeDictionaryEnum>.FromUInt64((ulong)long.MaxValue), Is.EqualTo(LongExtremeDictionaryEnum.Max));

        // ulong
        Assert.That(EnumMetadata<ULongExtremeDictionaryEnum>.FromUInt64(ulong.MinValue), Is.EqualTo(ULongExtremeDictionaryEnum.Min));
        Assert.That(EnumMetadata<ULongExtremeContiguousEnum>.FromUInt64(ulong.MaxValue - 1), Is.EqualTo(ULongExtremeContiguousEnum.Penultimate));
        Assert.That(EnumMetadata<ULongExtremeDictionaryEnum>.FromUInt64(ulong.MaxValue), Is.EqualTo(ULongExtremeDictionaryEnum.Max));
    }

    [Test]
    public void GetValueAt_MatchesValuesArrayAcrossAllModesAndUnderlyingTypes()
    {
        // Contiguous across all 8 underlying integer types, negative bounds, aliases, and >64 values
        AssertGetValueAtMatchesValues<SingleValueEnum>();
        AssertGetValueAtMatchesValues<ContiguousZeroBasedEnum>();
        AssertGetValueAtMatchesValues<ContiguousNonZeroStartEnum>();
        AssertGetValueAtMatchesValues<ContiguousNegativeToPositiveEnum>();
        AssertGetValueAtMatchesValues<ContiguousNegativeAliasedEnum>();
        AssertGetValueAtMatchesValues<SByteExtremeContiguousEnum>();
        AssertGetValueAtMatchesValues<SByteCrossingZeroContiguousEnum>();
        AssertGetValueAtMatchesValues<ByteExtremeContiguousEnum>();
        AssertGetValueAtMatchesValues<ShortExtremeContiguousEnum>();
        AssertGetValueAtMatchesValues<UShortExtremeContiguousEnum>();
        AssertGetValueAtMatchesValues<IntExtremeContiguousEnum>();
        AssertGetValueAtMatchesValues<UIntExtremeContiguousEnum>();
        AssertGetValueAtMatchesValues<LongExtremeContiguousEnum>();
        AssertGetValueAtMatchesValues<ULongExtremeContiguousEnum>();
        AssertGetValueAtMatchesValues<EnumSetTests.LargeEnum>();

        // SparseTable
        AssertGetValueAtMatchesValues<SparseSmallEnum>();
        AssertGetValueAtMatchesValues<SparseNegativeEnum>();
        AssertGetValueAtMatchesValues<SparseBoundary512Enum>();
        AssertGetValueAtMatchesValues<SparseBoundary512NegativeEnum>();
        AssertGetValueAtMatchesValues<SByteExtremeSparseEnum>();
        AssertGetValueAtMatchesValues<ByteExtremeSparseEnum>();
        AssertGetValueAtMatchesValues<SparseAliasedEnum>();

        // PerfectHash
        AssertGetValueAtMatchesValues<DictionaryBoundary513Enum>();
        AssertGetValueAtMatchesValues<DictionaryBoundary513NegativeEnum>();
        AssertGetValueAtMatchesValues<ShortExtremeEnum>();
        AssertGetValueAtMatchesValues<UShortExtremeEnum>();
        AssertGetValueAtMatchesValues<IntExtremeEnum>();
        AssertGetValueAtMatchesValues<UIntExtremeEnum>();
        AssertGetValueAtMatchesValues<LongExtremeDictionaryEnum>();
        AssertGetValueAtMatchesValues<ULongExtremeDictionaryEnum>();
        AssertGetValueAtMatchesValues<SentinelCollisionULongEnum>();
        AssertGetValueAtMatchesValues<SignedBoundaryHashEnum>();
        AssertGetValueAtMatchesValues<UnboundedSparseAliasedEnum>();

        // LinearProbe
        AssertGetValueAtMatchesValues<LinearProbeLargeSparseEnum>();
    }

    [Test]
    public void AllFiveEnumerators_PreserveExactOrderAcrossAllModesAndUnderlyingTypes()
    {
        AssertAllEnumeratorsOrder<SByteExtremeContiguousEnum>();
        AssertAllEnumeratorsOrder<SByteCrossingZeroContiguousEnum>();
        AssertAllEnumeratorsOrder<ByteExtremeContiguousEnum>();
        AssertAllEnumeratorsOrder<ShortExtremeContiguousEnum>();
        AssertAllEnumeratorsOrder<UShortExtremeContiguousEnum>();
        AssertAllEnumeratorsOrder<IntExtremeContiguousEnum>();
        AssertAllEnumeratorsOrder<UIntExtremeContiguousEnum>();
        AssertAllEnumeratorsOrder<LongExtremeContiguousEnum>();
        AssertAllEnumeratorsOrder<ULongExtremeContiguousEnum>();
        AssertAllEnumeratorsOrder<ContiguousNegativeAliasedEnum>();
        AssertAllEnumeratorsOrder<EnumSetTests.LargeEnum>();
        AssertAllEnumeratorsOrder<SparseAliasedEnum>();
        AssertAllEnumeratorsOrder<UnboundedSparseAliasedEnum>();
        AssertAllEnumeratorsOrder<SignedBoundaryHashEnum>();
        AssertAllEnumeratorsOrder<LinearProbeLargeSparseEnum>();
    }

    private static void AssertGetValueAtMatchesValues<T>() where T : struct, Enum
    {
        var values = EnumMetadata<T>.Values;
        for (var i = 0; i < values.Length; i++)
            Assert.That(EnumMetadata<T>.GetValueAt(i), Is.EqualTo(values[i]), $"{typeof(T).Name}[{i}]");
    }

    private static void AssertAllEnumeratorsOrder<T>() where T : struct, Enum
    {
        var expected = EnumMetadata<T>.Values;
        var expectedValues = Enumerable.Range(0, expected.Length).ToArray();
        var expectedPairs = expected.Select((k, i) => new KeyValuePair<T, int>(k, i)).ToArray();

        // EnumSet<T>.Enumerator
        var set = EnumSet.AllOf<T>();
        var setItems = new List<T>(expected.Length);
        foreach (var item in set)
            setItems.Add(item);
        Assert.That(setItems, Is.EqualTo(expected), $"EnumSet<{typeof(T).Name}>");

        // SmallEnumSet<T>.Enumerator
        if (!EnumMetadata<T>.IsLarge)
        {
            var smallSet = SmallEnumSet.AllOf<T>();
            var smallItems = new List<T>(expected.Length);
            foreach (var item in smallSet)
                smallItems.Add(item);
            Assert.That(smallItems, Is.EqualTo(expected), $"SmallEnumSet<{typeof(T).Name}>");
        }

        // EnumMap<T, int> enumerators (pairs, keys, values)
        var map = new EnumMap<T, int>();
        for (var i = expected.Length - 1; i >= 0; i--)
            map.Add(expected[i], i);

        var pairs = new List<KeyValuePair<T, int>>(expected.Length);
        foreach (var kvp in map)
            pairs.Add(kvp);
        Assert.That(pairs, Is.EqualTo(expectedPairs), $"EnumMap<{typeof(T).Name}, int>");

        var keys = new List<T>(expected.Length);
        foreach (var key in map.Keys)
            keys.Add(key);
        Assert.That(keys, Is.EqualTo(expected), $"EnumMap<{typeof(T).Name}, int>.Keys");

        var vals = new List<int>(expected.Length);
        foreach (var val in map.Values)
            vals.Add(val);
        Assert.That(vals, Is.EqualTo(expectedValues), $"EnumMap<{typeof(T).Name}, int>.Values");
    }

    private static void AssertContiguous<T>() where T : struct, Enum
    {
        Assert.That(EnumMetadata<T>.Mode, Is.EqualTo(LookupMode.Contiguous), typeof(T).Name);
        Assert.That(EnumMetadata<T>.SparseTable, Is.Null, typeof(T).Name);
        Assert.That(EnumMetadata<T>.HashTable, Is.Null, typeof(T).Name);
        AssertAllBitPositionsMatchValues<T>();
    }

    private static void AssertSparseTable<T>(int expectedTableLength) where T : struct, Enum
    {
        Assert.That(EnumMetadata<T>.Mode, Is.EqualTo(LookupMode.SparseTable), typeof(T).Name);
        Assert.That(EnumMetadata<T>.SparseTable, Is.Not.Null, typeof(T).Name);
        Assert.That(EnumMetadata<T>.SparseTable!.Length, Is.EqualTo(expectedTableLength), typeof(T).Name);
        Assert.That(EnumMetadata<T>.HashTable, Is.Null, typeof(T).Name);
        AssertAllBitPositionsMatchValues<T>();
    }

    private static void AssertPerfectHash<T>() where T : struct, Enum
    {
        Assert.That(EnumMetadata<T>.Mode, Is.EqualTo(LookupMode.PerfectHash), typeof(T).Name);
        Assert.That(EnumMetadata<T>.SparseTable, Is.Null, typeof(T).Name);
        Assert.That(EnumMetadata<T>.HashTable, Is.Not.Null, typeof(T).Name);
        Assert.That(EnumMetadata<T>.HashTable!.Length & (EnumMetadata<T>.HashTable!.Length - 1), Is.EqualTo(0), typeof(T).Name);
        AssertAllBitPositionsMatchValues<T>();
    }

    private static void AssertLinearProbe<T>() where T : struct, Enum
    {
        Assert.That(EnumMetadata<T>.Mode, Is.EqualTo(LookupMode.LinearProbe), typeof(T).Name);
        Assert.That(EnumMetadata<T>.SparseTable, Is.Null, typeof(T).Name);
        Assert.That(EnumMetadata<T>.HashTable, Is.Not.Null, typeof(T).Name);
        Assert.That(EnumMetadata<T>.HashTable!.Length & (EnumMetadata<T>.HashTable!.Length - 1), Is.EqualTo(0), typeof(T).Name);
        Assert.That(EnumMetadata<T>.HashTable!.Length, Is.GreaterThanOrEqualTo(EnumMetadata<T>.Values.Length * 2), typeof(T).Name);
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
