using System;
using System.Runtime.CompilerServices;
using NUnit.Framework;

using static EnumCollections.Tests.EnumSetTests;
using static EnumCollections.Tests.EnumSetTests.SmallEnum;
using static EnumCollections.Tests.EnumSetTests.LargeEnum;

namespace EnumCollections.Tests;

[TestFixture]
public class EnumCollectionsMarshalTests
{
    private enum AliasEnum
    {
        Alpha = 0,
        AlphaAlias = 0,
        Beta = 10,
        BetaAlias = 10
    }

    private struct Counter
    {
        public int Count;
        public int Total;

        public void Record(int value)
        {
            Count++;
            Total += value;
        }
    }

    [TestFixture]
    public class GetValueRefOrNullRefTests
    {
        [Test]
        public void NullMap_ThrowsArgumentNullException()
        {
            EnumMap<SmallEnum, int> map = null!;
            Assert.That(
                () => EnumCollectionsMarshal.GetValueRefOrNullRef(map, A),
                Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("map"));
        }

        [Test]
        public void SmallEnum_AbsentAndUndefinedKey_ReturnsNullRef()
        {
            var map = new EnumMap<SmallEnum, int> { [A] = 42 };

            ref var absentRef = ref EnumCollectionsMarshal.GetValueRefOrNullRef(map, B);
            Assert.That(Unsafe.IsNullRef(ref absentRef), Is.True);

            ref var undefinedRef = ref EnumCollectionsMarshal.GetValueRefOrNullRef(map, (SmallEnum)999);
            Assert.That(Unsafe.IsNullRef(ref undefinedRef), Is.True);
        }

        [Test]
        public void EmptyEnum_ReturnsNullRef()
        {
            var map = new EnumMap<EmptyEnum, string>();

            ref var valueRef = ref EnumCollectionsMarshal.GetValueRefOrNullRef(map, (EmptyEnum)0);
            Assert.That(Unsafe.IsNullRef(ref valueRef), Is.True);
        }

        [Test]
        public void SmallEnum_ValueType_ReturnsLiveRefAndMutatesInPlace()
        {
            var map = new EnumMap<SmallEnum, int>
            {
                [A] = 10,
                [C] = 30
            };

            ref var valueRef = ref EnumCollectionsMarshal.GetValueRefOrNullRef(map, A);
            Assert.That(Unsafe.IsNullRef(ref valueRef), Is.False);
            Assert.That(valueRef, Is.EqualTo(10));

            valueRef += 5;
            Assert.That(map[A], Is.EqualTo(15));
            Assert.That(map[C], Is.EqualTo(30));
            Assert.That(map.Count, Is.EqualTo(2));
        }

        [Test]
        public void SmallEnum_StructValueType_MutatesFieldsInPlace()
        {
            var map = new EnumMap<SmallEnum, Counter>
            {
                [B] = new Counter { Count = 1, Total = 5 }
            };

            ref var counter = ref EnumCollectionsMarshal.GetValueRefOrNullRef(map, B);
            Assert.That(Unsafe.IsNullRef(ref counter), Is.False);

            counter.Record(12);
            Assert.That(map[B].Count, Is.EqualTo(2));
            Assert.That(map[B].Total, Is.EqualTo(17));
        }

        [Test]
        public void SmallEnum_ReferenceType_ReturnsLiveRefIncludingNullValue()
        {
            var map = new EnumMap<SmallEnum, string?>
            {
                [A] = "hello",
                [B] = null
            };

            ref var helloRef = ref EnumCollectionsMarshal.GetValueRefOrNullRef(map, A);
            Assert.That(Unsafe.IsNullRef(ref helloRef), Is.False);
            Assert.That(helloRef, Is.EqualTo("hello"));
            helloRef = "world";
            Assert.That(map[A], Is.EqualTo("world"));

            ref var nullValueRef = ref EnumCollectionsMarshal.GetValueRefOrNullRef(map, B);
            Assert.That(Unsafe.IsNullRef(ref nullValueRef), Is.False);
            Assert.That(nullValueRef, Is.Null);
            nullValueRef = "assigned";
            Assert.That(map[B], Is.EqualTo("assigned"));
        }

        [Test]
        public void Exact64Enum_BoundaryBits_ReturnsLiveRef()
        {
            var map = new EnumMap<Exact64Enum, int>
            {
                [Exact64Enum.V00] = 1,
                [Exact64Enum.V63] = 64
            };

            ref var first = ref EnumCollectionsMarshal.GetValueRefOrNullRef(map, Exact64Enum.V00);
            ref var last = ref EnumCollectionsMarshal.GetValueRefOrNullRef(map, Exact64Enum.V63);
            ref var missing = ref EnumCollectionsMarshal.GetValueRefOrNullRef(map, Exact64Enum.V31);

            Assert.That(Unsafe.IsNullRef(ref first), Is.False);
            Assert.That(Unsafe.IsNullRef(ref last), Is.False);
            Assert.That(Unsafe.IsNullRef(ref missing), Is.True);

            first = 100;
            last = 6400;
            Assert.That(map[Exact64Enum.V00], Is.EqualTo(100));
            Assert.That(map[Exact64Enum.V63], Is.EqualTo(6400));
        }

        [Test]
        public void LargeEnum_AcrossBuckets_ValueAndReferenceTypes()
        {
            var intMap = new EnumMap<LargeEnum, int>
            {
                [E00] = 0,
                [E63] = 63,
                [E64] = 64,
                [E69] = 69
            };

            ref var ref64 = ref EnumCollectionsMarshal.GetValueRefOrNullRef(intMap, E64);
            Assert.That(Unsafe.IsNullRef(ref ref64), Is.False);
            Assert.That(ref64, Is.EqualTo(64));
            ref64 = 640;
            Assert.That(intMap[E64], Is.EqualTo(640));

            ref var ref69 = ref EnumCollectionsMarshal.GetValueRefOrNullRef(intMap, E69);
            Assert.That(Unsafe.IsNullRef(ref ref69), Is.False);
            ref69 = 690;
            Assert.That(intMap[E69], Is.EqualTo(690));

            ref var absent = ref EnumCollectionsMarshal.GetValueRefOrNullRef(intMap, E11);
            Assert.That(Unsafe.IsNullRef(ref absent), Is.True);

            ref var undefined = ref EnumCollectionsMarshal.GetValueRefOrNullRef(intMap, (LargeEnum)999);
            Assert.That(Unsafe.IsNullRef(ref undefined), Is.True);

            var strMap = new EnumMap<LargeEnum, string> { [E64] = "bucket1" };
            ref var strRef = ref EnumCollectionsMarshal.GetValueRefOrNullRef(strMap, E64);
            Assert.That(Unsafe.IsNullRef(ref strRef), Is.False);
            strRef = "updated";
            Assert.That(strMap[E64], Is.EqualTo("updated"));
        }

        [Test]
        public void EnumAliases_ResolveToSameSlot()
        {
            var map = new EnumMap<AliasEnum, int> { [AliasEnum.Beta] = 7 };

            ref var primaryRef = ref EnumCollectionsMarshal.GetValueRefOrNullRef(map, AliasEnum.Beta);
            ref var aliasRef = ref EnumCollectionsMarshal.GetValueRefOrNullRef(map, AliasEnum.BetaAlias);

            Assert.That(Unsafe.IsNullRef(ref primaryRef), Is.False);
            Assert.That(Unsafe.IsNullRef(ref aliasRef), Is.False);
            Assert.That(Unsafe.AreSame(ref primaryRef, ref aliasRef), Is.True);

            aliasRef = 99;
            Assert.That(map[AliasEnum.Beta], Is.EqualTo(99));
            Assert.That(map[AliasEnum.BetaAlias], Is.EqualTo(99));
        }

        [Test]
        public void RemovedKey_ReturnsNullRef()
        {
            var map = new EnumMap<SmallEnum, int> { [A] = 123 };
            Assert.That(map.Remove(A), Is.True);

            ref var valueRef = ref EnumCollectionsMarshal.GetValueRefOrNullRef(map, A);
            Assert.That(Unsafe.IsNullRef(ref valueRef), Is.True);
        }
    }

    [TestFixture]
    public class GetValueRefOrAddDefaultTests
    {
        [Test]
        public void NullMap_ThrowsArgumentNullException()
        {
            EnumMap<SmallEnum, int> map = null!;
            Assert.That(
                () => EnumCollectionsMarshal.GetValueRefOrAddDefault(map, A, out _),
                Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("map"));
        }

        [Test]
        public void UndefinedKey_ThrowsArgumentOutOfRangeException()
        {
            var smallMap = new EnumMap<SmallEnum, int>();
            Assert.That(
                () => EnumCollectionsMarshal.GetValueRefOrAddDefault(smallMap, (SmallEnum)999, out _),
                Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(smallMap.Count, Is.EqualTo(0));

            var largeMap = new EnumMap<LargeEnum, string>();
            Assert.That(
                () => EnumCollectionsMarshal.GetValueRefOrAddDefault(largeMap, (LargeEnum)999, out _),
                Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(largeMap.Count, Is.EqualTo(0));

            var emptyMap = new EnumMap<EmptyEnum, int>();
            Assert.That(
                () => EnumCollectionsMarshal.GetValueRefOrAddDefault(emptyMap, (EmptyEnum)0, out _),
                Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void SmallEnum_AbsentKey_InsertsDefaultIncrementsCountAndAllowsMutation()
        {
            var map = new EnumMap<SmallEnum, int>();

            ref var valueRef = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(map, B, out var exists);
            Assert.That(exists, Is.False);
            Assert.That(valueRef, Is.EqualTo(0));
            Assert.That(map.Count, Is.EqualTo(1));
            Assert.That(map.ContainsKey(B), Is.True);

            valueRef = 42;
            Assert.That(map[B], Is.EqualTo(42));

            ref var existingRef = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(map, B, out var existsSecond);
            Assert.That(existsSecond, Is.True);
            Assert.That(existingRef, Is.EqualTo(42));
            Assert.That(map.Count, Is.EqualTo(1));

            existingRef += 8;
            Assert.That(map[B], Is.EqualTo(50));
        }

        [Test]
        public void SmallEnum_ReferenceType_AbsentAndExisting()
        {
            var map = new EnumMap<SmallEnum, string?>();

            ref var slot = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(map, A, out var exists);
            Assert.That(exists, Is.False);
            Assert.That(slot, Is.Null);
            Assert.That(map.Count, Is.EqualTo(1));

            slot = "initial";
            Assert.That(map[A], Is.EqualTo("initial"));

            ref var existing = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(map, A, out var existsAgain);
            Assert.That(existsAgain, Is.True);
            Assert.That(existing, Is.EqualTo("initial"));

            existing = "mutated";
            Assert.That(map[A], Is.EqualTo("mutated"));
        }

        [Test]
        public void SmallEnum_StructValueType_InPlaceAccumulatorPattern()
        {
            var map = new EnumMap<SmallEnum, Counter>();

            ref var first = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(map, C, out var exists1);
            Assert.That(exists1, Is.False);
            first.Record(10);

            ref var second = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(map, C, out var exists2);
            Assert.That(exists2, Is.True);
            second.Record(25);

            Assert.That(map[C].Count, Is.EqualTo(2));
            Assert.That(map[C].Total, Is.EqualTo(35));
        }

        [Test]
        public void ReAddingRemovedValueTypeKey_ResetsSlotToDefault()
        {
            var smallMap = new EnumMap<SmallEnum, int> { [A] = 123, [B] = 456 };
            Assert.That(smallMap.Remove(A), Is.True);
            Assert.That(smallMap.Remove(B, out var removedB), Is.True);
            Assert.That(removedB, Is.EqualTo(456));

            ref var readdedA = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(smallMap, A, out var existsA);
            Assert.That(existsA, Is.False);
            Assert.That(readdedA, Is.EqualTo(0));
            Assert.That(smallMap[A], Is.EqualTo(0));

            ref var readdedB = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(smallMap, B, out var existsB);
            Assert.That(existsB, Is.False);
            Assert.That(readdedB, Is.EqualTo(0));

            smallMap[A] = 999;
            smallMap.Clear();

            ref var afterClear = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(smallMap, A, out var existsAfterClear);
            Assert.That(existsAfterClear, Is.False);
            Assert.That(afterClear, Is.EqualTo(0));

            var largeMap = new EnumMap<LargeEnum, Counter>
            {
                [E64] = new Counter { Count = 5, Total = 50 }
            };
            Assert.That(largeMap.Remove(E64), Is.True);

            ref var readdedLarge = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(largeMap, E64, out var existsLarge);
            Assert.That(existsLarge, Is.False);
            Assert.That(readdedLarge.Count, Is.EqualTo(0));
            Assert.That(readdedLarge.Total, Is.EqualTo(0));
        }

        [Test]
        public void AbsentKey_InvalidatesActiveEnumerators()
        {
            var smallMap = new EnumMap<SmallEnum, int> { [A] = 1 };
            using var smallEnum = smallMap.GetEnumerator();
            Assert.That(smallEnum.MoveNext(), Is.True);

            _ = EnumCollectionsMarshal.GetValueRefOrAddDefault(smallMap, B, out var existsSmall);
            Assert.That(existsSmall, Is.False);
            Assert.That(() => smallEnum.MoveNext(), Throws.InvalidOperationException);

            var largeMap = new EnumMap<LargeEnum, int> { [E00] = 1 };
            using var largeEnum = largeMap.GetEnumerator();
            Assert.That(largeEnum.MoveNext(), Is.True);

            _ = EnumCollectionsMarshal.GetValueRefOrAddDefault(largeMap, E64, out var existsLarge);
            Assert.That(existsLarge, Is.False);
            Assert.That(() => largeEnum.MoveNext(), Throws.InvalidOperationException);
        }

        [Test]
        public void ExistingKey_DoesNotInvalidateActiveEnumerators()
        {
            var smallMap = new EnumMap<SmallEnum, int> { [B] = 1, [A] = 2 };
            using var smallEnum = smallMap.GetEnumerator();
            Assert.That(smallEnum.MoveNext(), Is.True);
            Assert.That(smallEnum.Current.Key, Is.EqualTo(B));

            ref var existingSmall = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(smallMap, A, out var existsSmall);
            Assert.That(existsSmall, Is.True);
            existingSmall = 20;

            Assert.That(smallEnum.MoveNext(), Is.True);
            Assert.That(smallEnum.Current.Key, Is.EqualTo(A));
            Assert.That(smallEnum.Current.Value, Is.EqualTo(20));
            Assert.That(smallEnum.MoveNext(), Is.False);

            var largeMap = new EnumMap<LargeEnum, int> { [E00] = 1, [E64] = 64 };
            using var largeEnum = largeMap.GetEnumerator();
            Assert.That(largeEnum.MoveNext(), Is.True);

            ref var existingLarge = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(largeMap, E64, out var existsLarge);
            Assert.That(existsLarge, Is.True);
            existingLarge = 640;

            Assert.That(largeEnum.MoveNext(), Is.True);
            Assert.That(largeEnum.Current.Key, Is.EqualTo(E64));
            Assert.That(largeEnum.Current.Value, Is.EqualTo(640));
            Assert.That(largeEnum.MoveNext(), Is.False);
        }

        [Test]
        public void LargeEnum_AcrossBuckets_InsertsAndUpdates()
        {
            var map = new EnumMap<LargeEnum, int>();

            ref var r00 = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(map, E00, out var e00);
            Assert.That(e00, Is.False);
            r00 = 100;

            ref var r63 = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(map, E63, out var e63);
            Assert.That(e63, Is.False);
            r63 = 163;

            ref var r64 = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(map, E64, out var e64);
            Assert.That(e64, Is.False);
            r64 = 164;

            ref var r69 = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(map, E69, out var e69);
            Assert.That(e69, Is.False);
            r69 = 169;

            Assert.That(map.Count, Is.EqualTo(4));
            Assert.That(map[E00], Is.EqualTo(100));
            Assert.That(map[E63], Is.EqualTo(163));
            Assert.That(map[E64], Is.EqualTo(164));
            Assert.That(map[E69], Is.EqualTo(169));

            ref var existing64 = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(map, E64, out var e64Again);
            Assert.That(e64Again, Is.True);
            Assert.That(existing64, Is.EqualTo(164));
            existing64 += 1;
            Assert.That(map[E64], Is.EqualTo(165));
        }

        [Test]
        public void Exact64Enum_BoundaryBit63_InsertsAndUpdates()
        {
            var map = new EnumMap<Exact64Enum, string?>();

            ref var slot = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(map, Exact64Enum.V63, out var exists);
            Assert.That(exists, Is.False);
            Assert.That(slot, Is.Null);
            slot = "bit63";

            ref var existing = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(map, Exact64Enum.V63, out var exists2);
            Assert.That(exists2, Is.True);
            Assert.That(existing, Is.EqualTo("bit63"));
            Assert.That(map.Count, Is.EqualTo(1));
        }

        [Test]
        public void EnumAliases_MapToSameEntry()
        {
            var map = new EnumMap<AliasEnum, int>();

            ref var primarySlot = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(map, AliasEnum.Alpha, out var exists1);
            Assert.That(exists1, Is.False);
            primarySlot = 11;

            ref var aliasSlot = ref EnumCollectionsMarshal.GetValueRefOrAddDefault(map, AliasEnum.AlphaAlias, out var exists2);
            Assert.That(exists2, Is.True);
            Assert.That(aliasSlot, Is.EqualTo(11));
            Assert.That(Unsafe.AreSame(ref primarySlot, ref aliasSlot), Is.True);
            Assert.That(map.Count, Is.EqualTo(1));

            aliasSlot = 22;
            Assert.That(map[AliasEnum.Alpha], Is.EqualTo(22));
        }
    }
}
