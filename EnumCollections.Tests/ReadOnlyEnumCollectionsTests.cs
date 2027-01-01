using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using NUnit.Framework;

using static EnumCollections.Tests.EnumSetTests;
using static EnumCollections.Tests.EnumSetTests.SmallEnum;
using static EnumCollections.Tests.EnumSetTests.LargeEnum;

namespace EnumCollections.Tests;

[TestFixture]
public class ReadOnlyEnumCollectionsTests
{
    [TestFixture]
    public class ReadOnlyEnumSetTests
    {
        [Test]
        public void Constructor_NullSet_ThrowsArgumentNullException()
        {
            Assert.That(() => new ReadOnlyEnumSet<SmallEnum>(null!), Throws.ArgumentNullException);
            Assert.That(() => new ReadOnlyEnumSet<LargeEnum>(null!), Throws.ArgumentNullException);
        }

        [Test]
        public void SmallEnum_ReadOperationsAndLiveView()
        {
            var set = EnumSet.Of(A, B);
            var ro = set.AsReadOnly();

            Assert.That(ro.Count, Is.EqualTo(2));
            Assert.That(ro.Contains(A), Is.True);
            Assert.That(ro.Contains(B), Is.True);
            Assert.That(ro.Contains(C), Is.False);
            Assert.That(ro.Contains((SmallEnum)12345), Is.False);

            // Live reflection of mutations on underlying set
            set.Add(C);
            Assert.That(ro.Count, Is.EqualTo(3));
            Assert.That(ro.Contains(C), Is.True);

            set.Remove(A);
            Assert.That(ro.Count, Is.EqualTo(2));
            Assert.That(ro.Contains(A), Is.False);

            // CopyTo
            var dest = new SmallEnum[4];
            ro.CopyTo(dest, 1);
            // SmallEnum ascending order: B (1), C (2)
            Assert.That(dest[1], Is.EqualTo(B));
            Assert.That(dest[2], Is.EqualTo(C));

            set.Clear();
            Assert.That(ro.Count, Is.EqualTo(0));
            Assert.That(ro.IsEmpty, Is.True);
            Assert.That(ro.ToList(), Is.Empty);
        }

        [Test]
        public void LargeEnum_ReadOperationsAndLiveView()
        {
            var set = EnumSet.Of(E00, E63, E64, E69);
            var ro = new ReadOnlyEnumSet<LargeEnum>(set);

            Assert.That(ro.Count, Is.EqualTo(4));
            Assert.That(ro.Contains(E00), Is.True);
            Assert.That(ro.Contains(E63), Is.True);
            Assert.That(ro.Contains(E64), Is.True);
            Assert.That(ro.Contains(E69), Is.True);
            Assert.That(ro.Contains(E11), Is.False);

            set.Add(E11);
            Assert.That(ro.Count, Is.EqualTo(5));
            Assert.That(ro.Contains(E11), Is.True);

            set.Remove(E64);
            Assert.That(ro.Count, Is.EqualTo(4));
            Assert.That(ro.Contains(E64), Is.False);

            var dest = new LargeEnum[5];
            ro.CopyTo(dest, 1);
            Assert.That(dest.Skip(1).ToArray(), Is.EqualTo(new[] { E00, E11, E63, E69 }));

            set.Clear();
            Assert.That(ro.Count, Is.EqualTo(0));
            Assert.That(ro.IsEmpty, Is.True);
            Assert.That(ro.ToList(), Is.Empty);
        }

        [Test]
        public void IsEmpty_ReflectsLiveState_SmallLargeAndEmptyEnum()
        {
            var small = new EnumSet<SmallEnum>();
            var smallRo = small.AsReadOnly();
            Assert.That(smallRo.IsEmpty, Is.True);

            small.Add(A);
            Assert.That(smallRo.IsEmpty, Is.False);

            small.Remove(A);
            Assert.That(smallRo.IsEmpty, Is.True);

            small.Add(B);
            Assert.That(smallRo.IsEmpty, Is.False);
            small.Clear();
            Assert.That(smallRo.IsEmpty, Is.True);

            var large = new EnumSet<LargeEnum>();
            var largeRo = large.AsReadOnly();
            Assert.That(largeRo.IsEmpty, Is.True);

            large.Add(E69);
            Assert.That(largeRo.IsEmpty, Is.False);

            large.Remove(E69);
            Assert.That(largeRo.IsEmpty, Is.True);

            large.Add(E00);
            Assert.That(largeRo.IsEmpty, Is.False);
            large.Clear();
            Assert.That(largeRo.IsEmpty, Is.True);

            var emptyRo = new EnumSet<EmptyEnum>().AsReadOnly();
            Assert.That(emptyRo.IsEmpty, Is.True);
        }

        [Test]
        public void SetComparisonMethods_SmallAndLarge()
        {
            var small = EnumSet.Of(A, B);
            var smallRo = small.AsReadOnly();
            var smallEqual = EnumSet.Of(A, B).AsReadOnly();
            var smallSub = EnumSet.Of(A).AsReadOnly();
            var smallSuper = EnumSet.Of(A, B, C).AsReadOnly();
            var smallDisjoint = EnumSet.Of(C).AsReadOnly();

            Assert.That(smallRo.SetEquals(smallEqual), Is.True);
            Assert.That(smallRo.SetEquals(smallSub), Is.False);
            Assert.That(smallRo.Overlaps(smallSub), Is.True);
            Assert.That(smallRo.Overlaps(smallDisjoint), Is.False);
            Assert.That(smallRo.IsSubsetOf(smallEqual), Is.True);
            Assert.That(smallRo.IsSubsetOf(smallSuper), Is.True);
            Assert.That(smallRo.IsSubsetOf(smallSub), Is.False);
            Assert.That(smallRo.IsProperSubsetOf(smallSuper), Is.True);
            Assert.That(smallRo.IsProperSubsetOf(smallEqual), Is.False);
            Assert.That(smallRo.IsSupersetOf(smallEqual), Is.True);
            Assert.That(smallRo.IsSupersetOf(smallSub), Is.True);
            Assert.That(smallRo.IsSupersetOf(smallSuper), Is.False);
            Assert.That(smallRo.IsProperSupersetOf(smallSub), Is.True);
            Assert.That(smallRo.IsProperSupersetOf(smallEqual), Is.False);

            var large = EnumSet.Of(E00, E64);
            var largeRo = large.AsReadOnly();
            var largeEqual = EnumSet.Of(E00, E64).AsReadOnly();
            var largeSub = EnumSet.Of(E00).AsReadOnly();
            var largeSuper = EnumSet.Of(E00, E64, E69).AsReadOnly();
            var largeDisjoint = EnumSet.Of(E69).AsReadOnly();

            Assert.That(largeRo.SetEquals(largeEqual), Is.True);
            Assert.That(largeRo.SetEquals(largeSub), Is.False);
            Assert.That(largeRo.Overlaps(largeSub), Is.True);
            Assert.That(largeRo.Overlaps(largeDisjoint), Is.False);
            Assert.That(largeRo.IsSubsetOf(largeEqual), Is.True);
            Assert.That(largeRo.IsSubsetOf(largeSuper), Is.True);
            Assert.That(largeRo.IsSubsetOf(largeSub), Is.False);
            Assert.That(largeRo.IsProperSubsetOf(largeSuper), Is.True);
            Assert.That(largeRo.IsProperSubsetOf(largeEqual), Is.False);
            Assert.That(largeRo.IsSupersetOf(largeEqual), Is.True);
            Assert.That(largeRo.IsSupersetOf(largeSub), Is.True);
            Assert.That(largeRo.IsSupersetOf(largeSuper), Is.False);
            Assert.That(largeRo.IsProperSupersetOf(largeSub), Is.True);
            Assert.That(largeRo.IsProperSupersetOf(largeEqual), Is.False);
        }

        [Test]
        public void MutatingInterfaceMembers_ThrowNotSupportedException_AndIsReadOnlyIsTrue()
        {
            AssertReadOnlySetContract(EnumSet.Of(A, B), C);
            AssertReadOnlySetContract(EnumSet.Of(E00, E64), E69);
        }

        private static void AssertReadOnlySetContract<T>(EnumSet<T> backing, T extra) where T : struct, Enum
        {
            var ro = backing.AsReadOnly();
            ISet<T> asSet = ro;
            ICollection<T> asCollection = ro;

            Assert.That(asCollection.IsReadOnly, Is.True);

            Assert.That(() => asSet.Add(extra), Throws.TypeOf<NotSupportedException>());
            Assert.That(() => asCollection.Add(extra), Throws.TypeOf<NotSupportedException>());
            Assert.That(() => asCollection.Remove(extra), Throws.TypeOf<NotSupportedException>());
            Assert.That(() => asCollection.Clear(), Throws.TypeOf<NotSupportedException>());
            Assert.That(() => asSet.UnionWith(new[] { extra }), Throws.TypeOf<NotSupportedException>());
            Assert.That(() => asSet.IntersectWith(new[] { extra }), Throws.TypeOf<NotSupportedException>());
            Assert.That(() => asSet.ExceptWith(new[] { extra }), Throws.TypeOf<NotSupportedException>());
            Assert.That(() => asSet.SymmetricExceptWith(new[] { extra }), Throws.TypeOf<NotSupportedException>());

            // Ensure underlying set was not modified
            Assert.That(ro.Contains(extra), Is.False);
            Assert.That(ro.Count, Is.EqualTo(2));
        }

        [Test]
        public void Enumeration_GenericAndNonGeneric_MatchesUnderlyingOrder()
        {
            var small = EnumSet.Of(A, B, C);
            var smallRo = small.AsReadOnly();
            var expectedSmall = new[] { B, C, A };

            Assert.That(smallRo.ToList(), Is.EqualTo(expectedSmall));
            Assert.That(((IEnumerable<SmallEnum>)smallRo).ToList(), Is.EqualTo(expectedSmall));
            Assert.That(((IEnumerable)smallRo).Cast<SmallEnum>().ToList(), Is.EqualTo(expectedSmall));

            var large = EnumSet.Of(E69, E00, E64);
            var largeRo = large.AsReadOnly();
            var expectedLarge = new[] { E00, E64, E69 };

            Assert.That(largeRo.ToList(), Is.EqualTo(expectedLarge));
            Assert.That(((IEnumerable<LargeEnum>)largeRo).ToList(), Is.EqualTo(expectedLarge));
            Assert.That(((IEnumerable)largeRo).Cast<LargeEnum>().ToList(), Is.EqualTo(expectedLarge));
        }

        [Test]
        public void EnumSetBulkOperationsAndCopyCtor_InteropWithReadOnlyEnumSet()
        {
            // SmallEnum
            var s1 = EnumSet.Of(A, B);
            var s2Ro = EnumSet.Of(B, C).AsReadOnly();

            var copySmall = new EnumSet<SmallEnum>(s2Ro);
            Assert.That(copySmall, Is.EqualTo(new[] { B, C }));

            s1.UnionWith(s2Ro);
            Assert.That(s1.SetEquals(EnumSet.Of(A, B, C)), Is.True);

            s1.IntersectWith(s2Ro);
            Assert.That(s1.SetEquals(EnumSet.Of(B, C)), Is.True);

            s1.ExceptWith(EnumSet.Of(C).AsReadOnly());
            Assert.That(s1.SetEquals(EnumSet.Of(B)), Is.True);

            s1.SymmetricExceptWith(s2Ro);
            Assert.That(s1.SetEquals(EnumSet.Of(C)), Is.True);

            // Self-wrapper operations
            var selfSmall = EnumSet.Of(A, B);
            var selfSmallRo = selfSmall.AsReadOnly();
            selfSmall.UnionWith(selfSmallRo);
            Assert.That(selfSmall.SetEquals(EnumSet.Of(A, B)), Is.True);
            selfSmall.IntersectWith(selfSmallRo);
            Assert.That(selfSmall.SetEquals(EnumSet.Of(A, B)), Is.True);
            selfSmall.ExceptWith(selfSmallRo);
            Assert.That(selfSmall, Is.Empty);

            selfSmall.Add(A);
            selfSmall.SymmetricExceptWith(selfSmallRo);
            Assert.That(selfSmall, Is.Empty);

            // LargeEnum
            var l1 = EnumSet.Of(E00, E64);
            var l2Ro = EnumSet.Of(E64, E69).AsReadOnly();

            var copyLarge = new EnumSet<LargeEnum>(l2Ro);
            Assert.That(copyLarge, Is.EqualTo(new[] { E64, E69 }));

            l1.UnionWith(l2Ro);
            Assert.That(l1.SetEquals(EnumSet.Of(E00, E64, E69)), Is.True);

            l1.IntersectWith(l2Ro);
            Assert.That(l1.SetEquals(EnumSet.Of(E64, E69)), Is.True);

            l1.ExceptWith(EnumSet.Of(E69).AsReadOnly());
            Assert.That(l1.SetEquals(EnumSet.Of(E64)), Is.True);

            l1.SymmetricExceptWith(l2Ro);
            Assert.That(l1.SetEquals(EnumSet.Of(E69)), Is.True);

            // Self-wrapper operations for LargeEnum
            var selfLarge = EnumSet.Of(E00, E64);
            var selfLargeRo = selfLarge.AsReadOnly();
            selfLarge.UnionWith(selfLargeRo);
            Assert.That(selfLarge.SetEquals(EnumSet.Of(E00, E64)), Is.True);
            selfLarge.IntersectWith(selfLargeRo);
            Assert.That(selfLarge.SetEquals(EnumSet.Of(E00, E64)), Is.True);
            selfLarge.ExceptWith(selfLargeRo);
            Assert.That(selfLarge, Is.Empty);

            selfLarge.Add(E64);
            selfLarge.SymmetricExceptWith(selfLargeRo);
            Assert.That(selfLarge, Is.Empty);
        }

        [Test]
        public void ComplementOf_ReadOnlyEnumSet_SmallExact64LargeVeryLargeEmptyAndNull()
        {
            Assert.That(() => EnumSet.ComplementOf((ReadOnlyEnumSet<SmallEnum>)null!), Throws.ArgumentNullException);
            Assert.That(() => EnumSet.ComplementOf((ReadOnlyEnumSet<LargeEnum>)null!), Throws.ArgumentNullException);
            Assert.That(() => EnumSet.ComplementOf((ReadOnlyEnumSet<EmptyEnum>)null!), Throws.ArgumentNullException);

            // Empty -> AllOf, AllOf -> Empty
            Assert.That(EnumSet.ComplementOf(EnumSet.NoneOf<SmallEnum>().AsReadOnly()).SetEquals(EnumSet.AllOf<SmallEnum>()), Is.True);
            Assert.That(EnumSet.ComplementOf(EnumSet.NoneOf<Exact64Enum>().AsReadOnly()).SetEquals(EnumSet.AllOf<Exact64Enum>()), Is.True);
            Assert.That(EnumSet.ComplementOf(EnumSet.NoneOf<LargeEnum>().AsReadOnly()).SetEquals(EnumSet.AllOf<LargeEnum>()), Is.True);
            Assert.That(EnumSet.ComplementOf(EnumSet.NoneOf<VeryLargeEnum>().AsReadOnly()).SetEquals(EnumSet.AllOf<VeryLargeEnum>()), Is.True);
            Assert.That(EnumSet.ComplementOf(EnumSet.NoneOf<EmptyEnum>().AsReadOnly()).SetEquals(EnumSet.AllOf<EmptyEnum>()), Is.True);

            Assert.That(EnumSet.ComplementOf(EnumSet.AllOf<SmallEnum>().AsReadOnly()), Is.Empty);
            Assert.That(EnumSet.ComplementOf(EnumSet.AllOf<Exact64Enum>().AsReadOnly()), Is.Empty);
            Assert.That(EnumSet.ComplementOf(EnumSet.AllOf<LargeEnum>().AsReadOnly()), Is.Empty);
            Assert.That(EnumSet.ComplementOf(EnumSet.AllOf<VeryLargeEnum>().AsReadOnly()), Is.Empty);
            Assert.That(EnumSet.ComplementOf(EnumSet.AllOf<EmptyEnum>().AsReadOnly()), Is.Empty);

            // Partial sets and detached mutation check
            var smallBacking = EnumSet.Of(A, B);
            var smallRo = smallBacking.AsReadOnly();
            var smallComp = EnumSet.ComplementOf(smallRo);
            Assert.That(smallComp.SetEquals(EnumSet.Of(C)), Is.True);
            smallComp.Add(A);
            Assert.That(smallBacking.SetEquals(EnumSet.Of(A, B)), Is.True);
            Assert.That(EnumSet.ComplementOf(EnumSet.ComplementOf(smallRo).AsReadOnly()).SetEquals(smallRo), Is.True);

            var exact64Excluded = new[] { Exact64Enum.V00, Exact64Enum.V31, Exact64Enum.V63 };
            var exact64Ro = EnumSet.Of(exact64Excluded).AsReadOnly();
            var exact64Comp = EnumSet.ComplementOf(exact64Ro);
            Assert.That(exact64Comp.SetEquals(Enum.GetValues<Exact64Enum>().Except(exact64Excluded)), Is.True);

            var largeExcluded = new[] { E00, E63, E64, E69 };
            var largeBacking = EnumSet.Of(largeExcluded);
            var largeRo = largeBacking.AsReadOnly();
            var largeComp = EnumSet.ComplementOf(largeRo);
            Assert.That(largeComp.SetEquals(Enum.GetValues<LargeEnum>().Except(largeExcluded)), Is.True);
            largeComp.Add(E00);
            Assert.That(largeBacking.SetEquals(EnumSet.Of(largeExcluded)), Is.True);
            Assert.That(EnumSet.ComplementOf(EnumSet.ComplementOf(largeRo).AsReadOnly()).SetEquals(largeRo), Is.True);
        }

        private sealed record ReadOnlyEnumSetRecord(string Name, ReadOnlyEnumSet<SmallEnum> Tags);

        [Test]
        public void ToString_DelegatesToUnderlyingSetAndReflectsMutations()
        {
            var emptySmall = EnumSet.NoneOf<SmallEnum>().AsReadOnly();
            var emptyLarge = EnumSet.NoneOf<LargeEnum>().AsReadOnly();
            var emptyEnum = EnumSet.NoneOf<EmptyEnum>().AsReadOnly();

            Assert.That(emptySmall.ToString(), Is.EqualTo("[]"));
            Assert.That(emptyLarge.ToString(), Is.EqualTo("[]"));
            Assert.That(emptyEnum.ToString(), Is.EqualTo("[]"));
            Assert.That(ReferenceEquals(emptySmall.ToString(), "[]"), Is.True);
            Assert.That(ReferenceEquals(emptyLarge.ToString(), "[]"), Is.True);

            var smallBacking = EnumSet.Of(A, D);
            var smallRo = smallBacking.AsReadOnly();
            Assert.That(smallRo.ToString(), Is.EqualTo($"[{B}, A]"));

            smallBacking.Add(C);
            Assert.That(smallRo.ToString(), Is.EqualTo($"[{B}, C, A]"));

            smallBacking.Remove(A);
            Assert.That(smallRo.ToString(), Is.EqualTo($"[{B}, C]"));

            smallBacking.Clear();
            Assert.That(smallRo.ToString(), Is.EqualTo("[]"));

            // Alias deduplication
            var aliasRo = EnumSet.Of(B, D).AsReadOnly();
            Assert.That(aliasRo.ToString(), Is.EqualTo($"[{B}]"));

            // Large (> 64) enum across buckets
            var largeBacking = EnumSet.Of(E69, E00, E64, E03);
            var largeRo = largeBacking.AsReadOnly();
            Assert.That(largeRo.ToString(), Is.EqualTo("[E00, E03, E64, E69]"));

            largeBacking.Remove(E64);
            Assert.That(largeRo.ToString(), Is.EqualTo("[E00, E03, E69]"));

            largeBacking.Clear();
            Assert.That(largeRo.ToString(), Is.EqualTo("[]"));

            // Synthesized record.ToString() formatting
            var record = new ReadOnlyEnumSetRecord("readonly", EnumSet.Of(A, B).AsReadOnly());
            Assert.That(record.ToString(), Is.EqualTo($"ReadOnlyEnumSetRecord {{ Name = readonly, Tags = [{B}, A] }}"));
        }

        [Test]
        public void Foreach_AllocatesZeroBytes()
        {
            var smallRo = EnumSet.Of(A, B, C).AsReadOnly();
            var largeRo = EnumSet.Of(E00, E11, E63, E64, E69).AsReadOnly();

            // Warm up JIT / static metadata
            _ = MeasureForeachAllocations(smallRo);
            _ = MeasureForeachAllocations(largeRo);

            Assert.That(MeasureForeachAllocations(smallRo), Is.EqualTo(0));
            Assert.That(MeasureForeachAllocations(largeRo), Is.EqualTo(0));
        }

        [Test]
        public void BulkOperationsWithReadOnlyEnumSet_AllocateZeroBytes()
        {
            var smallTarget = EnumSet.Of(A, B);
            var smallRo = EnumSet.Of(B, C).AsReadOnly();

            var largeTarget = EnumSet.Of(E00, E63, E64);
            var largeRo = EnumSet.Of(E63, E64, E69).AsReadOnly();

            // Warm up JIT
            _ = MeasureBulkOpAllocations(smallTarget, smallRo);
            _ = MeasureBulkOpAllocations(largeTarget, largeRo);

            Assert.That(MeasureBulkOpAllocations(smallTarget, smallRo), Is.EqualTo(0));
            Assert.That(MeasureBulkOpAllocations(largeTarget, largeRo), Is.EqualTo(0));
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static long MeasureForeachAllocations<T>(ReadOnlyEnumSet<T> set) where T : struct, Enum
        {
            var count = 0;
            var before = GC.GetAllocatedBytesForCurrentThread();
            foreach (var _ in set)
                count++;
            var after = GC.GetAllocatedBytesForCurrentThread();
            if (count == 0)
                throw new InvalidOperationException();
            return after - before;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static long MeasureBulkOpAllocations<T>(EnumSet<T> target, ReadOnlyEnumSet<T> other) where T : struct, Enum
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            _ = target.SetEquals(other);
            _ = target.Overlaps(other);
            _ = target.IsSubsetOf(other);
            _ = target.IsProperSubsetOf(other);
            _ = target.IsSupersetOf(other);
            _ = target.IsProperSupersetOf(other);
            target.UnionWith(other);
            target.IntersectWith(other);
            target.SymmetricExceptWith(other);
            target.ExceptWith(other);
            var after = GC.GetAllocatedBytesForCurrentThread();
            return after - before;
        }
    }

    [TestFixture]
    public class ReadOnlyEnumMapTests
    {
        [Test]
        public void Constructor_NullMap_ThrowsArgumentNullException()
        {
            Assert.That(() => new ReadOnlyEnumMap<SmallEnum, string>(null!), Throws.ArgumentNullException);
            Assert.That(() => new ReadOnlyEnumMap<LargeEnum, int>(null!), Throws.ArgumentNullException);
        }

        [Test]
        public void SmallEnum_ReadOperationsAndLiveView()
        {
            var map = new EnumMap<SmallEnum, string?>
            {
                [A] = "alpha",
                [C] = null
            };
            var ro = map.AsReadOnly();

            Assert.That(ro.Count, Is.EqualTo(2));
            Assert.That(ro[A], Is.EqualTo("alpha"));
            Assert.That(ro[C], Is.Null);
            Assert.That(() => _ = ro[B], Throws.TypeOf<KeyNotFoundException>());
            Assert.That(ro.ContainsKey(A), Is.True);
            Assert.That(ro.ContainsKey(B), Is.False);
            Assert.That(ro.ContainsValue("alpha"), Is.True);
            Assert.That(ro.ContainsValue(null), Is.True);
            Assert.That(ro.ContainsValue("missing"), Is.False);

            Assert.That(ro.TryGetValue(A, out var valA), Is.True);
            Assert.That(valA, Is.EqualTo("alpha"));
            Assert.That(ro.TryGetValue(B, out var valB), Is.False);
            Assert.That(valB, Is.Null);

            // Keys and Values live views
            Assert.That(ro.Keys.ToList(), Is.EqualTo(new[] { C, A }));
            Assert.That(ro.Values.ToList(), Is.EqualTo(new string?[] { null, "alpha" }));
            Assert.That(ro.Keys.SetEquals(EnumSet.Of(A, C)), Is.True);

            // ToKeySet returns detached mutable EnumSet
            var keySet = ro.ToKeySet();
            Assert.That(keySet.SetEquals(EnumSet.Of(A, C)), Is.True);
            keySet.Add(B);
            Assert.That(ro.ContainsKey(B), Is.False);

            // Live mutations on underlying map
            map[B] = "bravo";
            Assert.That(ro.Count, Is.EqualTo(3));
            Assert.That(ro[B], Is.EqualTo("bravo"));
            Assert.That(ro.ContainsKey(B), Is.True);
            Assert.That(ro.Keys.Contains(B), Is.True);
            Assert.That(ro.Values.Contains("bravo"), Is.True);

            map.Remove(C);
            Assert.That(ro.Count, Is.EqualTo(2));
            Assert.That(ro.ContainsKey(C), Is.False);
            Assert.That(ro.ContainsValue(null), Is.False);

            map.Clear();
            Assert.That(ro.Count, Is.EqualTo(0));
            Assert.That(ro.ToList(), Is.Empty);
        }

        [Test]
        public void LargeEnum_ReadOperationsAndLiveView()
        {
            var map = new EnumMap<LargeEnum, int>
            {
                [E00] = 0,
                [E63] = 63,
                [E64] = 64,
                [E69] = 69
            };
            var ro = new ReadOnlyEnumMap<LargeEnum, int>(map);

            Assert.That(ro.Count, Is.EqualTo(4));
            Assert.That(ro[E00], Is.EqualTo(0));
            Assert.That(ro[E64], Is.EqualTo(64));
            Assert.That(ro.ContainsKey(E69), Is.True);
            Assert.That(ro.ContainsKey(E11), Is.False);
            Assert.That(ro.ContainsValue(63), Is.True);
            Assert.That(ro.ContainsValue(999), Is.False);
            Assert.That(ro.TryGetValue(E69, out var v69), Is.True);
            Assert.That(v69, Is.EqualTo(69));

            var keySet = ro.ToKeySet();
            Assert.That(keySet.SetEquals(EnumSet.Of(E00, E63, E64, E69)), Is.True);
            keySet.Remove(E00);
            Assert.That(ro.ContainsKey(E00), Is.True);

            map.Add(E11, 11);
            Assert.That(ro.Count, Is.EqualTo(5));
            Assert.That(ro[E11], Is.EqualTo(11));

            map.Remove(E63);
            Assert.That(ro.Count, Is.EqualTo(4));
            Assert.That(ro.ContainsKey(E63), Is.False);

            map.Clear();
            Assert.That(ro.Count, Is.EqualTo(0));
            Assert.That(ro.IsEmpty, Is.True);
        }

        [Test]
        public void IsEmpty_ReflectsLiveState_SmallLargeAndEmptyEnum()
        {
            var small = new EnumMap<SmallEnum, int>();
            var smallRo = small.AsReadOnly();
            Assert.That(smallRo.IsEmpty, Is.True);

            small.Add(A, 1);
            Assert.That(smallRo.IsEmpty, Is.False);

            small.Remove(A);
            Assert.That(smallRo.IsEmpty, Is.True);

            small[B] = 2;
            Assert.That(smallRo.IsEmpty, Is.False);
            small.Clear();
            Assert.That(smallRo.IsEmpty, Is.True);

            var large = new EnumMap<LargeEnum, int>();
            var largeRo = large.AsReadOnly();
            Assert.That(largeRo.IsEmpty, Is.True);

            large.Add(E69, 69);
            Assert.That(largeRo.IsEmpty, Is.False);

            large.Remove(E69);
            Assert.That(largeRo.IsEmpty, Is.True);

            large[E00] = 0;
            Assert.That(largeRo.IsEmpty, Is.False);
            large.Clear();
            Assert.That(largeRo.IsEmpty, Is.True);

            var emptyRo = new EnumMap<EmptyEnum, int>().AsReadOnly();
            Assert.That(emptyRo.IsEmpty, Is.True);
        }

        [Test]
        public void ToSmallKeySet_SmallExact64EmptyAndLarge()
        {
            var emptySmallRo = new EnumMap<SmallEnum, int>().AsReadOnly();
            var emptySmallKeys = emptySmallRo.ToSmallKeySet();
            Assert.That(emptySmallKeys.IsEmpty, Is.True);
            Assert.That(emptySmallKeys.Count, Is.EqualTo(0));

            var small = new EnumMap<SmallEnum, int> { [A] = 1, [C] = 3 };
            var smallRo = small.AsReadOnly();
            var smallKeys = smallRo.ToSmallKeySet();
            Assert.That(smallKeys, Is.EqualTo(SmallEnumSet.Of(A, C)));

            // Snapshot is detached from subsequent mutations on backing map
            small.Add(B, 2);
            small.Remove(A);
            Assert.That(smallKeys, Is.EqualTo(SmallEnumSet.Of(A, C)));

            var exact64Ro = new EnumMap<Exact64Enum, int>
            {
                [Exact64Enum.V00] = 0,
                [Exact64Enum.V31] = 31,
                [Exact64Enum.V63] = 63
            }.AsReadOnly();
            Assert.That(
                exact64Ro.ToSmallKeySet(),
                Is.EqualTo(SmallEnumSet.Of(Exact64Enum.V00, Exact64Enum.V31, Exact64Enum.V63)));

            var emptyRo = new EnumMap<EmptyEnum, int>().AsReadOnly();
            var emptyKeys = emptyRo.ToSmallKeySet();
            Assert.That(emptyKeys.IsEmpty, Is.True);
            Assert.That(emptyKeys.Count, Is.EqualTo(0));

            var largeRo = new EnumMap<LargeEnum, int> { [E00] = 0, [E64] = 64 }.AsReadOnly();
            Assert.That(() => largeRo.ToSmallKeySet(), Throws.TypeOf<NotSupportedException>());

            var veryLargeRo = new EnumMap<VeryLargeEnum, int>().AsReadOnly();
            Assert.That(() => veryLargeRo.ToSmallKeySet(), Throws.TypeOf<NotSupportedException>());
        }

        [Test]
        public void InterfaceReadMembers_AndMutatingMembersThrowNotSupportedException()
        {
            AssertReadOnlyMapContract(
                new EnumMap<SmallEnum, string> { [A] = "a", [C] = "c" },
                existingKey: A,
                existingValue: "a",
                missingKey: B,
                missingValue: "b");

            AssertReadOnlyMapContract(
                new EnumMap<LargeEnum, string> { [E00] = "0", [E64] = "64" },
                existingKey: E64,
                existingValue: "64",
                missingKey: E69,
                missingValue: "69");
        }

        private static void AssertReadOnlyMapContract<TKey>(
            EnumMap<TKey, string> backing,
            TKey existingKey,
            string existingValue,
            TKey missingKey,
            string missingValue)
            where TKey : struct, Enum
        {
            var ro = backing.AsReadOnly();
            IDictionary<TKey, string> asDict = ro;
            IReadOnlyDictionary<TKey, string> asReadOnlyDict = ro;
            ICollection<KeyValuePair<TKey, string>> asCollection = ro;

            Assert.That(asCollection.IsReadOnly, Is.True);

            // Interface read members
            Assert.That(asDict[existingKey], Is.EqualTo(existingValue));
            Assert.That(asDict.Keys, Is.SameAs(ro.Keys));
            Assert.That(asDict.Values, Is.SameAs(ro.Values));
            Assert.That(asReadOnlyDict.Keys, Is.SameAs(ro.Keys));
            Assert.That(asReadOnlyDict.Values, Is.SameAs(ro.Values));

            Assert.That(asCollection.Contains(new KeyValuePair<TKey, string>(existingKey, existingValue)), Is.True);
            Assert.That(asCollection.Contains(new KeyValuePair<TKey, string>(existingKey, "wrong")), Is.False);
            Assert.That(asCollection.Contains(new KeyValuePair<TKey, string>(missingKey, missingValue)), Is.False);

            var dest = new KeyValuePair<TKey, string>[3];
            asCollection.CopyTo(dest, 1);
            Assert.That(dest.Skip(1).ToArray(), Is.EqualTo(backing.ToArray()));

            // Generic & non-generic enumeration
            Assert.That(((IEnumerable<KeyValuePair<TKey, string>>)ro).ToList(), Is.EqualTo(backing.ToList()));
            Assert.That(((IEnumerable)ro).Cast<KeyValuePair<TKey, string>>().ToList(), Is.EqualTo(backing.ToList()));

            // Every mutating interface member throws NotSupportedException
            Assert.That(() => asDict[existingKey] = "mutated", Throws.TypeOf<NotSupportedException>());
            Assert.That(() => asDict[missingKey] = missingValue, Throws.TypeOf<NotSupportedException>());
            Assert.That(() => asDict.Add(missingKey, missingValue), Throws.TypeOf<NotSupportedException>());
            Assert.That(() => asDict.Remove(existingKey), Throws.TypeOf<NotSupportedException>());
            Assert.That(() => asCollection.Add(new KeyValuePair<TKey, string>(missingKey, missingValue)), Throws.TypeOf<NotSupportedException>());
            Assert.That(() => asCollection.Remove(new KeyValuePair<TKey, string>(existingKey, existingValue)), Throws.TypeOf<NotSupportedException>());
            Assert.That(() => asCollection.Clear(), Throws.TypeOf<NotSupportedException>());

            // Backing map remains untouched
            Assert.That(backing.Count, Is.EqualTo(2));
            Assert.That(backing[existingKey], Is.EqualTo(existingValue));
        }

        [Test]
        public void EnumMapCopyConstructors_FromReadOnlyEnumMap_CreateDetachedCopies()
        {
            var small = new EnumMap<SmallEnum, string> { [A] = "a", [C] = "c" };
            var smallRo = small.AsReadOnly();

            var fromDict = new EnumMap<SmallEnum, string>((IDictionary<SmallEnum, string>)smallRo);
            var fromEnumerable = new EnumMap<SmallEnum, string>((IEnumerable<KeyValuePair<SmallEnum, string>>)smallRo);

            small[A] = "changed";
            small[B] = "b";

            Assert.That(fromDict.Count, Is.EqualTo(2));
            Assert.That(fromDict[A], Is.EqualTo("a"));
            Assert.That(fromDict.ContainsKey(B), Is.False);
            Assert.That(fromEnumerable.Count, Is.EqualTo(2));
            Assert.That(fromEnumerable[A], Is.EqualTo("a"));

            var large = new EnumMap<LargeEnum, int> { [E00] = 0, [E64] = 64 };
            var largeRo = large.AsReadOnly();

            var largeFromDict = new EnumMap<LargeEnum, int>((IDictionary<LargeEnum, int>)largeRo);
            var largeFromEnumerable = new EnumMap<LargeEnum, int>((IEnumerable<KeyValuePair<LargeEnum, int>>)largeRo);

            large[E64] = 999;
            large[E69] = 69;

            Assert.That(largeFromDict.Count, Is.EqualTo(2));
            Assert.That(largeFromDict[E64], Is.EqualTo(64));
            Assert.That(largeFromDict.ContainsKey(E69), Is.False);
            Assert.That(largeFromEnumerable.Count, Is.EqualTo(2));
            Assert.That(largeFromEnumerable[E64], Is.EqualTo(64));
        }

        [Test]
        public void Foreach_AllocatesZeroBytes()
        {
            var smallRo = new EnumMap<SmallEnum, int> { [A] = 1, [B] = 2, [C] = 3 }.AsReadOnly();
            var largeRo = new EnumMap<LargeEnum, int> { [E00] = 1, [E63] = 2, [E64] = 3, [E69] = 4 }.AsReadOnly();

            // Warm up JIT / static metadata
            _ = MeasureMapForeachAllocations(smallRo);
            _ = MeasureKeysForeachAllocations(smallRo);
            _ = MeasureValuesForeachAllocations(smallRo);
            _ = MeasureMapForeachAllocations(largeRo);
            _ = MeasureKeysForeachAllocations(largeRo);
            _ = MeasureValuesForeachAllocations(largeRo);

            Assert.That(MeasureMapForeachAllocations(smallRo), Is.EqualTo(0));
            Assert.That(MeasureKeysForeachAllocations(smallRo), Is.EqualTo(0));
            Assert.That(MeasureValuesForeachAllocations(smallRo), Is.EqualTo(0));
            Assert.That(MeasureMapForeachAllocations(largeRo), Is.EqualTo(0));
            Assert.That(MeasureKeysForeachAllocations(largeRo), Is.EqualTo(0));
            Assert.That(MeasureValuesForeachAllocations(largeRo), Is.EqualTo(0));
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static long MeasureMapForeachAllocations<TKey>(ReadOnlyEnumMap<TKey, int> map) where TKey : struct, Enum
        {
            var sum = 0;
            var before = GC.GetAllocatedBytesForCurrentThread();
            foreach (var kvp in map)
                sum += kvp.Value;
            var after = GC.GetAllocatedBytesForCurrentThread();
            if (sum == 0)
                throw new InvalidOperationException();
            return after - before;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static long MeasureKeysForeachAllocations<TKey>(ReadOnlyEnumMap<TKey, int> map) where TKey : struct, Enum
        {
            var count = 0;
            var before = GC.GetAllocatedBytesForCurrentThread();
            foreach (var _ in map.Keys)
                count++;
            var after = GC.GetAllocatedBytesForCurrentThread();
            if (count == 0)
                throw new InvalidOperationException();
            return after - before;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static long MeasureValuesForeachAllocations<TKey>(ReadOnlyEnumMap<TKey, int> map) where TKey : struct, Enum
        {
            var sum = 0;
            var before = GC.GetAllocatedBytesForCurrentThread();
            foreach (var v in map.Values)
                sum += v;
            var after = GC.GetAllocatedBytesForCurrentThread();
            if (sum == 0)
                throw new InvalidOperationException();
            return after - before;
        }
    }

    [TestFixture]
    public class EnumeratorVersionChecks
    {
        private const string ExpectedMessage = "Collection was modified; enumeration operation may not execute.";

        [Test]
        public void ReadOnlyEnumSet_UnderlyingMutationDuringForeachAndReset_ThrowsInvalidOperationException()
        {
            // Small enum
            var smallSet = EnumSet.Of(A, B);
            var smallRo = smallSet.AsReadOnly();

            var smallEx = Assert.Throws<InvalidOperationException>(() =>
            {
                foreach (var _ in smallRo)
                    smallSet.Add(C);
            });
            Assert.That(smallEx!.Message, Is.EqualTo(ExpectedMessage));

            var smallEnum = smallRo.GetEnumerator();
            Assert.That(smallEnum.MoveNext(), Is.True);
            smallSet.Remove(C);
            var smallResetEx = Assert.Throws<InvalidOperationException>(() => smallEnum.Reset());
            Assert.That(smallResetEx!.Message, Is.EqualTo(ExpectedMessage));

            // No-op on underlying set does not throw
            var visitedSmall = new List<SmallEnum>();
            foreach (var item in smallRo)
            {
                visitedSmall.Add(item);
                smallSet.Add(A);
                smallSet.Remove(C);
            }
            Assert.That(visitedSmall, Is.EqualTo(new[] { B, A }));

            // Large enum
            var largeSet = EnumSet.Of(E00, E64);
            var largeRo = largeSet.AsReadOnly();

            var largeEx = Assert.Throws<InvalidOperationException>(() =>
            {
                foreach (var _ in largeRo)
                    largeSet.Add(E69);
            });
            Assert.That(largeEx!.Message, Is.EqualTo(ExpectedMessage));

            var largeEnum = largeRo.GetEnumerator();
            Assert.That(largeEnum.MoveNext(), Is.True);
            largeSet.Remove(E69);
            var largeResetEx = Assert.Throws<InvalidOperationException>(() => largeEnum.Reset());
            Assert.That(largeResetEx!.Message, Is.EqualTo(ExpectedMessage));

            var visitedLarge = new List<LargeEnum>();
            foreach (var item in largeRo)
            {
                visitedLarge.Add(item);
                largeSet.Add(E00);
                largeSet.Remove(E69);
            }
            Assert.That(visitedLarge, Is.EqualTo(new[] { E00, E64 }));
        }

        [Test]
        public void ReadOnlyEnumMap_UnderlyingMutationDuringForeachAndReset_ThrowsInvalidOperationException()
        {
            AssertReadOnlyMapVersionChecks(
                () => new EnumMap<SmallEnum, int> { [A] = 1, [B] = 2 },
                m => m.Add(C, 3),
                m =>
                {
                    m.TryAdd(A, 99);
                    m.Remove(C);
                });

            AssertReadOnlyMapVersionChecks(
                () => new EnumMap<LargeEnum, int> { [E00] = 1, [E64] = 2 },
                m => m.Add(E69, 3),
                m =>
                {
                    m.TryAdd(E00, 99);
                    m.Remove(E69);
                });
        }

        private static void AssertReadOnlyMapVersionChecks<TKey>(
            Func<EnumMap<TKey, int>> createMap,
            Action<EnumMap<TKey, int>> mutate,
            Action<EnumMap<TKey, int>> noOp)
            where TKey : struct, Enum
        {
            // Map foreach
            var map1 = createMap();
            var ro1 = map1.AsReadOnly();
            var ex1 = Assert.Throws<InvalidOperationException>(() =>
            {
                foreach (var _ in ro1)
                    mutate(map1);
            });
            Assert.That(ex1!.Message, Is.EqualTo(ExpectedMessage));

            // Keys foreach
            var map2 = createMap();
            var ro2 = map2.AsReadOnly();
            var ex2 = Assert.Throws<InvalidOperationException>(() =>
            {
                foreach (var _ in ro2.Keys)
                    mutate(map2);
            });
            Assert.That(ex2!.Message, Is.EqualTo(ExpectedMessage));

            // Values foreach
            var map3 = createMap();
            var ro3 = map3.AsReadOnly();
            var ex3 = Assert.Throws<InvalidOperationException>(() =>
            {
                foreach (var _ in ro3.Values)
                    mutate(map3);
            });
            Assert.That(ex3!.Message, Is.EqualTo(ExpectedMessage));

            // Reset on map, keys, values
            var map4 = createMap();
            var ro4 = map4.AsReadOnly();
            var mapEnum = ro4.GetEnumerator();
            var keyEnum = ro4.Keys.GetEnumerator();
            var valEnum = ro4.Values.GetEnumerator();
            Assert.That(mapEnum.MoveNext(), Is.True);
            Assert.That(keyEnum.MoveNext(), Is.True);
            Assert.That(valEnum.MoveNext(), Is.True);
            mutate(map4);
            Assert.That(Assert.Throws<InvalidOperationException>(() => mapEnum.Reset())!.Message, Is.EqualTo(ExpectedMessage));
            Assert.That(Assert.Throws<InvalidOperationException>(() => keyEnum.Reset())!.Message, Is.EqualTo(ExpectedMessage));
            Assert.That(Assert.Throws<InvalidOperationException>(() => valEnum.Reset())!.Message, Is.EqualTo(ExpectedMessage));

            // No-op does not throw
            var map5 = createMap();
            var ro5 = map5.AsReadOnly();
            var count = 0;
            foreach (var _ in ro5)
            {
                count++;
                noOp(map5);
            }
            Assert.That(count, Is.EqualTo(map5.Count));
        }
    }
}
