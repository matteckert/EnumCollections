using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using NUnit.Framework;

using static EnumCollections.Tests.EnumSetTests.SmallEnum;
using static EnumCollections.Tests.EnumSetTests.LargeEnum;

namespace EnumCollections.Tests;

[TestFixture]
public class EnumSetTests
{
    private static TestCaseData Case(params object?[] args)
    {
        return new TestCaseData(args);
    }

    [TestFixture]
    public class ReadMeTest
    {
        private enum Bird
        {
            BlueJay,        // 0
            Stork,          // 1
            Puffin,         // 2
            SeaParrot = 2,  // 2
            Chicken         // 3
        }

        [Test]
        public void WhenEnumValuesAreTheSame_ThenEnumValueNamesAreAliases()
        {
            var a = EnumSet.Of(Bird.Puffin);
            var b = EnumSet.Of(Bird.SeaParrot);
            Assert.That(a, Is.EqualTo(b));
        }
    }

    [TestFixture]
    public class GivenAnEnum
    {
        [Test, TestCaseSource(nameof(WhenEnumTypeArgumentPassedToOf_ThenEnumSetOfThatEnumCreated_Cases))]
        public void WhenEnumTypeArgumentPassedToOf_ThenEnumSetOfThatEnumCreated<T>(EnumSet<T> set, Type type) where T : struct, Enum
        {
            Assert.That(set, Is.InstanceOf(type));
        }

        private static IEnumerable WhenEnumTypeArgumentPassedToOf_ThenEnumSetOfThatEnumCreated_Cases()
        {
            yield return Case(EnumSet.Of<SmallEnum>(), typeof(EnumSet<SmallEnum>));
            yield return Case(EnumSet.Of<LargeEnum>(), typeof(EnumSet<LargeEnum>));
        }
    }

    [TestFixture]
    public class GivenAnEnumSet
    {
        [Test, TestCaseSource(nameof(WhenCreatedWithNoElements_ThenEmpty_Cases))]
        public void WhenCreatedWithNoElements_ThenEmpty<T>(EnumSet<T> set) where T : struct, Enum
        {
            Assert.That(set, Is.Empty);
        }

        private static IEnumerable WhenCreatedWithNoElements_ThenEmpty_Cases()
        {
            yield return Case(EnumSet.Of<SmallEnum>());
            yield return Case(EnumSet.Of<LargeEnum>());
        }

        [Test, TestCaseSource(nameof(WhenCreated_ThenCountIsNumberOfElements_Cases))]
        public int WhenCreated_ThenCountIsNumberOfElements<T>(EnumSet<T> set) where T : struct, Enum
        {
            return set.Count;
        }

        private static IEnumerable WhenCreated_ThenCountIsNumberOfElements_Cases()
        {
            yield return Case(EnumSet.Of<SmallEnum>()).Returns(0);
            yield return Case(EnumSet.Of(A)).Returns(1);
            yield return Case(EnumSet.Of(B, C)).Returns(2);
            yield return Case(EnumSet.Of(A, B, C)).Returns(3);
            yield return Case(EnumSet.Of<LargeEnum>()).Returns(0);
            yield return Case(EnumSet.Of(E00)).Returns(1);
            yield return Case(EnumSet.Of(E03, E68)).Returns(2);
            yield return Case(EnumSet.Of(E03, E68, E69)).Returns(3);
        }

        [Test, TestCaseSource(nameof(WhenCreated_ThenOnlyContainsElementsCreatedWith_Cases))]
        public bool WhenCreated_ThenOnlyContainsElementsCreatedWith<T>(EnumSet<T> set, T element) where T : struct, Enum
        {
            return set.Contains(element);
        }

        private static IEnumerable WhenCreated_ThenOnlyContainsElementsCreatedWith_Cases()
        {
            yield return Case(EnumSet.Of<SmallEnum>(), A).Returns(false);
            yield return Case(EnumSet.Of(B), A).Returns(false);
            yield return Case(EnumSet.Of<LargeEnum>(), E68).Returns(false);
            yield return Case(EnumSet.Of(E00), E68).Returns(false);
            yield return Case(EnumSet.Of(A), A).Returns(true);
            yield return Case(EnumSet.Of(E00), E00).Returns(true);
            yield return Case(EnumSet.Of(E68), E68).Returns(true);
            yield return Case(EnumSet.Of(B, C), default(SmallEnum)).Returns(false);
            yield return Case(EnumSet.Of(E00, E64), (LargeEnum)(-1)).Returns(false);
        }

        [Test, TestCaseSource(nameof(WhenElementsAdded_ThenCountIsTotalNumberOfElements_Cases))]
        public int WhenElementsAdded_ThenCountIsTotalNumberOfElements<T>(EnumSet<T> set, List<T> elements) where T : struct, Enum
        {
            foreach (var e in elements)
                set.Add(e);
            return set.Count;
        }

        private static IEnumerable WhenElementsAdded_ThenCountIsTotalNumberOfElements_Cases()
        {
            yield return Case(EnumSet.Of<SmallEnum>(), new List<SmallEnum> { A }).Returns(1);
            yield return Case(EnumSet.Of<SmallEnum>(), new List<SmallEnum> { A, B, C }).Returns(3);
            yield return Case(EnumSet.Of(A), new List<SmallEnum> { A, B }).Returns(2);
            yield return Case(EnumSet.Of<LargeEnum>(), new List<LargeEnum> { E00 }).Returns(1);
            yield return Case(EnumSet.Of<LargeEnum>(), new List<LargeEnum> { E00, E01, E69 }).Returns(3);
            yield return Case(EnumSet.Of(E00), new List<LargeEnum> { E00, E69 }).Returns(2);
        }

        [Test, TestCaseSource(nameof(WhenElementsRemoved_ThenCountIsRemainingNumberOfElements_Cases))]
        public int WhenElementsRemoved_ThenCountIsRemainingNumberOfElements<T>(EnumSet<T> set, List<T> elements) where T : struct, Enum
        {
            foreach (var e in elements)
                set.Remove(e);
            return set.Count;
        }

        private static IEnumerable WhenElementsRemoved_ThenCountIsRemainingNumberOfElements_Cases()
        {
            yield return Case(EnumSet.Of(A, B), new List<SmallEnum> { A }).Returns(1);
            yield return Case(EnumSet.Of(A, B, C), new List<SmallEnum> { B, C }).Returns(1);
            yield return Case(EnumSet.Of(A), new List<SmallEnum> { A }).Returns(0);
            yield return Case(EnumSet.Of(E00, E01), new List<LargeEnum> { E00 }).Returns(1);
            yield return Case(EnumSet.Of(E00, E01, E69), new List<LargeEnum> { E01, E69 }).Returns(1);
            yield return Case(EnumSet.Of(E00), new List<LargeEnum> { E00 }).Returns(0);
        }

        [Test, TestCaseSource(nameof(WhenComparedToNull_ThenThrows_Cases))]
        public void WhenComparedToNull_ThenThrows<T>(EnumSet<T> set) where T : struct, Enum
        {
            Assert.That(() => set.SetEquals(null!), Throws.ArgumentNullException);
        }

        private static IEnumerable WhenComparedToNull_ThenThrows_Cases()
        {
            yield return Case(EnumSet.Of<SmallEnum>());
            yield return Case(EnumSet.Of<LargeEnum>());
        }

        [Test, TestCaseSource(nameof(WhenCleared_SetIsEmpty_Cases))]
        public void WhenCleared_SetIsEmpty<T>(EnumSet<T> set) where T : struct, Enum
        {
            set.Clear();
            Assert.That(set, Is.Empty);
            Assert.That(set.Count, Is.EqualTo(0));
        }

        private static IEnumerable WhenCleared_SetIsEmpty_Cases()
        {
            yield return Case(EnumSet.Of<SmallEnum>());
            yield return Case(EnumSet.Of<LargeEnum>());
            yield return Case(EnumSet.Of(A, B));
            yield return Case(EnumSet.Of(E00, E68));
        }

        [Test, TestCaseSource(nameof(WhenCopyToNullArray_ThenThrows_Cases))]
        public void WhenCopyToNullArray_ThenThrows<T>(EnumSet<T> set) where T : struct, Enum
        {
            Assert.That(() => set.CopyTo(null!, 0), Throws.ArgumentNullException);
        }

        private static IEnumerable WhenCopyToNullArray_ThenThrows_Cases()
        {
            yield return Case(EnumSet.Of<SmallEnum>());
            yield return Case(EnumSet.Of<LargeEnum>());
        }

        [Test, TestCaseSource(nameof(WhenCopyToArrayWithTooFewElements_ThenThrows_Cases))]
        public void WhenCopyToArrayWithTooFewElements_ThenThrows<T>(EnumSet<T> set, int size) where T : struct, Enum
        {
            Assert.That(() => set.CopyTo(new T[size], 0), Throws.ArgumentException);
        }

        private static IEnumerable WhenCopyToArrayWithTooFewElements_ThenThrows_Cases()
        {
            yield return Case(EnumSet.Of(A, B, C), 2);
            yield return Case(EnumSet.Of(E00, E68), 1);
        }

        [Test, TestCaseSource(nameof(WhenCopyToIndexWithTooFewElementsRemaining_ThenThrows_Cases))]
        public void WhenCopyToIndexWithTooFewElementsRemaining_ThenThrows<T>(EnumSet<T> set, int size, int index) where T : struct, Enum
        {
            Assert.That(() => set.CopyTo(new T[size], index), Throws.ArgumentException);
        }

        private static IEnumerable WhenCopyToIndexWithTooFewElementsRemaining_ThenThrows_Cases()
        {
            yield return Case(EnumSet.Of(A), 1, 1);
            yield return Case(EnumSet.Of(E68), 1, 1);
        }

        [Test, TestCaseSource(nameof(WhenCopyToIndexIsLessThanZero_ThenThrows_Cases))]
        public void WhenCopyToIndexIsLessThanZero_ThenThrows<T>(EnumSet<T> set) where T : struct, Enum
        {
            Assert.That(() => set.CopyTo(new T[1], -1), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        private static IEnumerable WhenCopyToIndexIsLessThanZero_ThenThrows_Cases()
        {
            yield return Case(EnumSet.Of(A));
            yield return Case(EnumSet.Of(E68));
        }

        [Test, TestCaseSource(nameof(WhenCopyToArray_ArrayHasAllElements_Cases))]
        public void WhenCopyToArray_ArrayHasAllElements<T>(EnumSet<T> set, int size) where T : struct, Enum
        {
            var array = new T[size];
            set.CopyTo(array, 0);
            Assert.That(array, Is.EquivalentTo(set));
        }

        private static IEnumerable WhenCopyToArray_ArrayHasAllElements_Cases()
        {
            yield return Case(EnumSet.Of<SmallEnum>(), 0);
            yield return Case(EnumSet.Of(A, B), 2);
            yield return Case(EnumSet.Of<LargeEnum>(), 0);
            yield return Case(EnumSet.Of(E00, E68), 2);
        }
    }

    [TestFixture]
    public class GivenTwoEnumSetsOfTheSameEnum
    {
        [Test, TestCaseSource(nameof(WhenSetEquals_ThenTrueIfSameElements_Cases))]
        public bool WhenSetEquals_ThenTrueIfSameElements<T>(EnumSet<T> a, EnumSet<T> b) where T : struct, Enum
        {
            return a.SetEquals(b);
        }

        private static IEnumerable WhenSetEquals_ThenTrueIfSameElements_Cases()
        {
            yield return Case(EnumSet.Of<SmallEnum>(), EnumSet.Of<SmallEnum>()).Returns(true);
            yield return Case(EnumSet.Of(A, B), EnumSet.Of(A, B)).Returns(true);
            yield return Case(EnumSet.Of<LargeEnum>(), EnumSet.Of<LargeEnum>()).Returns(true);
            yield return Case(EnumSet.Of(E00, E68), EnumSet.Of(E00, E68)).Returns(true);
            yield return Case(EnumSet.Of<SmallEnum>(), EnumSet.Of(A)).Returns(false);
            yield return Case(EnumSet.Of(A, B), EnumSet.Of(A, C)).Returns(false);
            yield return Case(EnumSet.Of<LargeEnum>(), EnumSet.Of(E00)).Returns(false);
            yield return Case(EnumSet.Of(E00, E68), EnumSet.Of(E00, E69)).Returns(false);
        }

        [Test, TestCaseSource(nameof(WhenSymmetricExceptWith_ThenDifferentElementsKept_Cases))]
        public EnumSet<T> WhenSymmetricExceptWith_ThenDifferentElementsKept<T>(EnumSet<T> a, EnumSet<T> b) where T : struct, Enum
        {
            a.SymmetricExceptWith(b);
            return a;
        }

        private static IEnumerable WhenSymmetricExceptWith_ThenDifferentElementsKept_Cases()
        {
            yield return Case(EnumSet.Of<SmallEnum>(), EnumSet.Of<SmallEnum>()).Returns(EnumSet.Of<SmallEnum>());
            yield return Case(EnumSet.Of(A, B), EnumSet.Of(B, C)).Returns(EnumSet.Of(A, C));
            yield return Case(EnumSet.Of(E00, E68), EnumSet.Of(E00, E11)).Returns(EnumSet.Of(E11, E68));
        }

        [Test, TestCaseSource(nameof(WhenExceptWith_ThenSameElementsRemoved_Cases))]
        public EnumSet<T> WhenExceptWith_ThenSameElementsRemoved<T>(EnumSet<T> a, EnumSet<T> b) where T : struct, Enum
        {
            a.ExceptWith(b);
            return a;
        }

        private static IEnumerable WhenExceptWith_ThenSameElementsRemoved_Cases()
        {
            yield return Case(EnumSet.Of<SmallEnum>(), EnumSet.Of<SmallEnum>()).Returns(EnumSet.Of<SmallEnum>());
            yield return Case(EnumSet.Of(A, B), EnumSet.Of(B)).Returns(EnumSet.Of(A));
            yield return Case(EnumSet.Of(E00, E68), EnumSet.Of(E68)).Returns(EnumSet.Of(E00));
        }

        [Test, TestCaseSource(nameof(WhenIntersectWith_ThenOnlySameElementsKept_Cases))]
        public EnumSet<T> WhenIntersectWith_ThenOnlySameElementsKept<T>(EnumSet<T> a, EnumSet<T> b) where T : struct, Enum
        {
            a.IntersectWith(b);
            return a;
        }

        private static IEnumerable WhenIntersectWith_ThenOnlySameElementsKept_Cases()
        {
            yield return Case(EnumSet.Of<SmallEnum>(), EnumSet.Of<SmallEnum>()).Returns(EnumSet.Of<SmallEnum>());
            yield return Case(EnumSet.Of(A, B), EnumSet.Of(B, C)).Returns(EnumSet.Of(B));
            yield return Case(EnumSet.Of(E00, E68), EnumSet.Of(E68)).Returns(EnumSet.Of(E68));
        }

        [Test, TestCaseSource(nameof(WhenUnionWith_ThenDifferentElementsAdded_Cases))]
        public EnumSet<T> WhenUnionWith_ThenDifferentElementsAdded<T>(EnumSet<T> a, EnumSet<T> b) where T : struct, Enum
        {
            a.UnionWith(b);
            return a;
        }

        private static IEnumerable WhenUnionWith_ThenDifferentElementsAdded_Cases()
        {
            yield return Case(EnumSet.Of(A, B), EnumSet.Of(B, C)).Returns(EnumSet.Of(A, B, C));
            yield return Case(EnumSet.Of(E00, E68), EnumSet.Of(E68, E69)).Returns(EnumSet.Of(E00, E69, E68));
        }

        [Test, TestCaseSource(nameof(WhenIsProperSubsetOf_ThenTrueIfStrictSubset_Cases))]
        public bool WhenIsProperSubsetOf_ThenReturnsIfStrictSubset<T>(EnumSet<T> a, EnumSet<T> b) where T : struct, Enum
        {
            return a.IsProperSubsetOf(b);
        }

        private static IEnumerable WhenIsProperSubsetOf_ThenTrueIfStrictSubset_Cases()
        {
            yield return Case(EnumSet.Of<SmallEnum>(), EnumSet.Of<SmallEnum>()).Returns(false);
            yield return Case(EnumSet.Of<SmallEnum>(), EnumSet.Of(A)).Returns(true);
            yield return Case(EnumSet.Of(A), EnumSet.Of(A)).Returns(false);
            yield return Case(EnumSet.Of(B), EnumSet.Of(A, B)).Returns(true);
            yield return Case(EnumSet.Of(A, B, C), EnumSet.Of(A, B)).Returns(false);
            yield return Case(EnumSet.Of<LargeEnum>(), EnumSet.Of<LargeEnum>()).Returns(false);
            yield return Case(EnumSet.Of<LargeEnum>(), EnumSet.Of(E00)).Returns(true);
            yield return Case(EnumSet.Of(E67), EnumSet.Of(E00, E67)).Returns(true);
            yield return Case(EnumSet.Of(E11, E00, E67), EnumSet.Of(E00, E11)).Returns(false);
        }

        [Test, TestCaseSource(nameof(WhenIsSubsetOf_ThenTrueIfSubset_Cases))]
        public bool WhenIsSubsetOf_ThenTrueIfSubset<T>(EnumSet<T> a, EnumSet<T> b) where T : struct, Enum
        {
            return a.IsSubsetOf(b);
        }

        private static IEnumerable WhenIsSubsetOf_ThenTrueIfSubset_Cases()
        {
            yield return Case(EnumSet.Of<SmallEnum>(), EnumSet.Of<SmallEnum>()).Returns(true);
            yield return Case(EnumSet.Of<SmallEnum>(), EnumSet.Of(A)).Returns(true);
            yield return Case(EnumSet.Of(A), EnumSet.Of(A)).Returns(true);
            yield return Case(EnumSet.Of(B), EnumSet.Of(A, B)).Returns(true);
            yield return Case(EnumSet.Of(A, B, C), EnumSet.Of(A, B)).Returns(false);
            yield return Case(EnumSet.Of<LargeEnum>(), EnumSet.Of<LargeEnum>()).Returns(true);
            yield return Case(EnumSet.Of<LargeEnum>(), EnumSet.Of(E00)).Returns(true);
            yield return Case(EnumSet.Of(E67), EnumSet.Of(E00, E67)).Returns(true);
            yield return Case(EnumSet.Of(E11, E00, E67), EnumSet.Of(E00, E11)).Returns(false);
        }

        [Test, TestCaseSource(nameof(WhenIsProperSupersetOf_ThenTrueIfStrictSuperset_Cases))]
        public bool WhenIsProperSupersetOf_ThenTrueIfStrictSuperset<T>(EnumSet<T> a, EnumSet<T> b) where T : struct, Enum
        {
            return a.IsProperSupersetOf(b);
        }

        private static IEnumerable WhenIsProperSupersetOf_ThenTrueIfStrictSuperset_Cases()
        {
            yield return Case(EnumSet.Of<SmallEnum>(), EnumSet.Of<SmallEnum>()).Returns(false);
            yield return Case(EnumSet.Of<SmallEnum>(), EnumSet.Of(A)).Returns(false);
            yield return Case(EnumSet.Of(A), EnumSet.Of(A)).Returns(false);
            yield return Case(EnumSet.Of(A, B), EnumSet.Of(B)).Returns(true);
            yield return Case(EnumSet.Of(A, B, C), EnumSet.Of(A, B)).Returns(true);
            yield return Case(EnumSet.Of<LargeEnum>(), EnumSet.Of<LargeEnum>()).Returns(false);
            yield return Case(EnumSet.Of<LargeEnum>(), EnumSet.Of(E00)).Returns(false);
            yield return Case(EnumSet.Of(E00, E67), EnumSet.Of(E67)).Returns(true);
            yield return Case(EnumSet.Of(E11, E00, E67), EnumSet.Of(E00, E11)).Returns(true);
        }

        [Test, TestCaseSource(nameof(WhenIsSupersetOf_ThenTrueIfSuperset_Cases))]
        public bool WhenIsSupersetOf_ThenTrueIfSuperset<T>(EnumSet<T> a, EnumSet<T> b) where T : struct, Enum
        {
            return a.IsSupersetOf(b);
        }

        private static IEnumerable WhenIsSupersetOf_ThenTrueIfSuperset_Cases()
        {
            yield return Case(EnumSet.Of<SmallEnum>(), EnumSet.Of<SmallEnum>()).Returns(true);
            yield return Case(EnumSet.Of<SmallEnum>(), EnumSet.Of(A)).Returns(false);
            yield return Case(EnumSet.Of(A), EnumSet.Of(A)).Returns(true);
            yield return Case(EnumSet.Of(A, B), EnumSet.Of(B)).Returns(true);
            yield return Case(EnumSet.Of(A, B, C), EnumSet.Of(A, B)).Returns(true);
            yield return Case(EnumSet.Of<LargeEnum>(), EnumSet.Of<LargeEnum>()).Returns(true);
            yield return Case(EnumSet.Of<LargeEnum>(), EnumSet.Of(E00)).Returns(false);
            yield return Case(EnumSet.Of(E00, E67), EnumSet.Of(E67)).Returns(true);
            yield return Case(EnumSet.Of(E11, E00, E67), EnumSet.Of(E00, E11)).Returns(true);
        }

        [Test, TestCaseSource(nameof(WhenOverlaps_ThenTrueWhenSomeElementsShared_Cases))]
        public bool WhenOverlaps_ThenTrueWhenSomeElementsShared<T>(EnumSet<T> a, EnumSet<T> b) where T : struct, Enum
        {
            return a.Overlaps(b);
        }

        private static IEnumerable WhenOverlaps_ThenTrueWhenSomeElementsShared_Cases()
        {
            yield return Case(EnumSet.Of<SmallEnum>(), EnumSet.Of<SmallEnum>()).Returns(false);
            yield return Case(EnumSet.Of(A, D), EnumSet.Of(B)).Returns(true);
            yield return Case(EnumSet.Of(A, D), EnumSet.Of(C)).Returns(false);
            yield return Case(EnumSet.Of<LargeEnum>(), EnumSet.Of<LargeEnum>()).Returns(false);
            yield return Case(EnumSet.Of(E00, E67), EnumSet.Of(E67)).Returns(true);
            yield return Case(EnumSet.Of(E00, E67), EnumSet.Of(E11)).Returns(false);
        }
    }

    [TestFixture]
    public class GivenDifferentConstructionMethods
    {
        [Test, TestCaseSource(nameof(WhenCreatedFromList_ThenContainsAllElements_Cases))]
        public bool WhenCreatedFromList_ThenContainsAllElements<T>(List<T> items, T element) where T : struct, Enum
        {
            return EnumSet.Of(items).Contains(element);
        }

        private static IEnumerable WhenCreatedFromList_ThenContainsAllElements_Cases()
        {
            yield return Case(new List<SmallEnum> { A, B }, A).Returns(true);
            yield return Case(new List<SmallEnum> { A, B }, C).Returns(false);
            yield return Case(new List<LargeEnum> { E00, E68 }, E68).Returns(true);
            yield return Case(new List<LargeEnum> { E00, E68 }, E11).Returns(false);
        }

        [Test, TestCaseSource(nameof(WhenCreatedFromArray_ThenContainsAllElements_Cases))]
        public int WhenCreatedFromArray_ThenContainsAllElements<T>(T[] items) where T : struct, Enum
        {
            return EnumSet.Of(items).Count;
        }

        private static IEnumerable WhenCreatedFromArray_ThenContainsAllElements_Cases()
        {
            yield return Case(new[] { A, B, C }).Returns(3);
            yield return Case(Array.Empty<SmallEnum>()).Returns(0);
            yield return Case(new[] { E00, E01, E68, E69 }).Returns(4);
            yield return Case(Array.Empty<LargeEnum>()).Returns(0);
        }

        [Test, TestCaseSource(nameof(WhenCreatedFromHashSet_ThenContainsAllElements_Cases))]
        public int WhenCreatedFromHashSet_ThenContainsAllElements<T>(HashSet<T> items) where T : struct, Enum
        {
            return EnumSet.Of(items).Count;
        }

        private static IEnumerable WhenCreatedFromHashSet_ThenContainsAllElements_Cases()
        {
            yield return Case(new HashSet<SmallEnum> { A, B, C }).Returns(3);
            yield return Case(new HashSet<SmallEnum>()).Returns(0);
            yield return Case(new HashSet<LargeEnum> { E00, E68, E69 }).Returns(3);
        }

        [Test, TestCaseSource(nameof(WhenCreatedFromAnotherEnumSet_ThenHasSameElements_Cases))]
        public bool WhenCreatedFromAnotherEnumSet_ThenHasSameElements<T>(EnumSet<T> source) where T : struct, Enum
        {
            var copy = EnumSet.Of(source);
            return copy.SetEquals(source);
        }

        private static IEnumerable WhenCreatedFromAnotherEnumSet_ThenHasSameElements_Cases()
        {
            yield return Case(EnumSet.Of<SmallEnum>()).Returns(true);
            yield return Case(EnumSet.Of(A, B, C)).Returns(true);
            yield return Case(EnumSet.Of<LargeEnum>()).Returns(true);
            yield return Case(EnumSet.Of(E00, E11, E68, E69)).Returns(true);
        }

        [Test]
        public void WhenCreatedFromEnumSet_ThenCopyIsIndependent()
        {
            var original = EnumSet.Of(A, B);
            var copy = EnumSet.Of(original);
            copy.Add(C);
            Assert.That(original, Does.Not.Contain(C));
            Assert.That(copy, Contains.Item(C));
        }

        [Test, TestCaseSource(nameof(WhenCreatedWithDuplicates_ThenDuplicatesIgnored_Cases))]
        public int WhenCreatedWithDuplicates_ThenDuplicatesIgnored<T>(EnumSet<T> set) where T : struct, Enum
        {
            return set.Count;
        }

        private static IEnumerable WhenCreatedWithDuplicates_ThenDuplicatesIgnored_Cases()
        {
            yield return Case(EnumSet.Of(A, A, A)).Returns(1);
            yield return Case(EnumSet.Of(A, B, A, B, C)).Returns(3);
            yield return Case(EnumSet.Of(E00, E00, E00)).Returns(1);
            yield return Case(EnumSet.Of(E00, E68, E00, E68, E69)).Returns(3);
        }

        [Test, TestCaseSource(nameof(WhenCreatedFromLinqEnumerable_ThenContainsAllElements_Cases))]
        public int WhenCreatedFromLinqEnumerable_ThenContainsAllElements<T>(IEnumerable<T> items) where T : struct, Enum
        {
            return EnumSet.Of(items).Count;
        }

        private static IEnumerable WhenCreatedFromLinqEnumerable_ThenContainsAllElements_Cases()
        {
            yield return Case(new[] { A, B, C }.Where(x => x != C)).Returns(2);
            yield return Case(new[] { E00, E01, E02, E03 }.Where(x => x != E02)).Returns(3);
        }

        [Test]
        public void WhenCreatedViaPublicConstructor_ThenContainsAllElements()
        {
            var set = new EnumSet<SmallEnum>(A, B);
            Assert.That(set, Has.Count.EqualTo(2));
            Assert.That(set, Contains.Item(A));
            Assert.That(set, Contains.Item(B));
        }

        [Test]
        public void WhenCreatedViaPublicConstructorWithNoArgs_ThenEmpty()
        {
            var set = new EnumSet<SmallEnum>();
            Assert.That(set, Is.Empty);
        }

        [Test]
        public void WhenCreatedViaPublicConstructorWithList_ThenContainsAllElements()
        {
            var set = new EnumSet<LargeEnum>(new List<LargeEnum> { E00, E68 });
            Assert.That(set, Has.Count.EqualTo(2));
            Assert.That(set, Contains.Item(E00));
            Assert.That(set, Contains.Item(E68));
        }

        [Test]
        public void WhenCreatedViaCollectionExpression_ThenContainsAllElements()
        {
            EnumSet<SmallEnum> small = [A, B, C];
            Assert.That(small, Is.EquivalentTo([A, B, C]));

            EnumSet<LargeEnum> large = [E00, E63, E64, E69];
            Assert.That(large, Is.EquivalentTo([E00, E63, E64, E69]));

            EnumSet<SmallEnum> empty = [];
            Assert.That(empty, Is.Empty);
        }

        [Test]
        public void WhenUsedAsIReadOnlySet_ThenWorksAsExpected()
        {
            IReadOnlySet<SmallEnum> small = EnumSet.Of(A, B);
            Assert.That(small.Count, Is.EqualTo(2));
            Assert.That(small.Contains(A), Is.True);
            Assert.That(small.IsSubsetOf([A, B, C]), Is.True);

            IReadOnlySet<LargeEnum> large = EnumSet.Of(E00, E68);
            Assert.That(large.Count, Is.EqualTo(2));
            Assert.That(large.Contains(E68), Is.True);
            Assert.That(large.Overlaps([E68, E69]), Is.True);
        }

        [Test]
        public void WhenSameElementsProvidedInDifferentOrders_ThenSetsAreEqual()
        {
            Assert.That(EnumSet.Of(A, B, C), Is.EqualTo(EnumSet.Of(C, B, A)));
            Assert.That(EnumSet.Of(E69, E00, E11), Is.EqualTo(EnumSet.Of(E11, E00, E69)));
        }
    }

    [TestFixture]
    public class GivenAnEnumSetAddRemoveBehavior
    {
        [Test, TestCaseSource(nameof(WhenAddNewItem_ThenReturnsTrue_Cases))]
        public bool WhenAddNewItem_ThenReturnsTrue<T>(EnumSet<T> set, T item) where T : struct, Enum
        {
            return set.Add(item);
        }

        private static IEnumerable WhenAddNewItem_ThenReturnsTrue_Cases()
        {
            yield return Case(EnumSet.Of<SmallEnum>(), A).Returns(true);
            yield return Case(EnumSet.Of(A), B).Returns(true);
            yield return Case(EnumSet.Of(A, B), C).Returns(true);
            yield return Case(EnumSet.Of<LargeEnum>(), E00).Returns(true);
            yield return Case(EnumSet.Of(E00), E68).Returns(true);
            yield return Case(EnumSet.Of(E00, E68), E69).Returns(true);
        }

        [Test, TestCaseSource(nameof(WhenAddExistingItem_ThenReturnsFalse_Cases))]
        public bool WhenAddExistingItem_ThenReturnsFalse<T>(EnumSet<T> set, T item) where T : struct, Enum
        {
            return set.Add(item);
        }

        private static IEnumerable WhenAddExistingItem_ThenReturnsFalse_Cases()
        {
            yield return Case(EnumSet.Of(A), A).Returns(false);
            yield return Case(EnumSet.Of(A, B, C), B).Returns(false);
            yield return Case(EnumSet.Of(E00), E00).Returns(false);
            yield return Case(EnumSet.Of(E00, E68, E69), E68).Returns(false);
        }

        [Test]
        public void WhenAddUndefinedItem_ThenThrowsArgumentOutOfRangeException()
        {
            var small = EnumSet.Of<SmallEnum>();
            Assert.That(() => small.Add(default), Throws.TypeOf<ArgumentOutOfRangeException>());

            var large = EnumSet.Of<LargeEnum>();
            Assert.That(() => large.Add((LargeEnum)(-1)), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test, TestCaseSource(nameof(WhenRemoveExistingItem_ThenReturnsTrue_Cases))]
        public bool WhenRemoveExistingItem_ThenReturnsTrue<T>(EnumSet<T> set, T item) where T : struct, Enum
        {
            return set.Remove(item);
        }

        private static IEnumerable WhenRemoveExistingItem_ThenReturnsTrue_Cases()
        {
            yield return Case(EnumSet.Of(A), A).Returns(true);
            yield return Case(EnumSet.Of(A, B, C), B).Returns(true);
            yield return Case(EnumSet.Of(E00), E00).Returns(true);
            yield return Case(EnumSet.Of(E00, E68, E69), E69).Returns(true);
        }

        [Test, TestCaseSource(nameof(WhenRemoveNonExistingItem_ThenReturnsFalse_Cases))]
        public bool WhenRemoveNonExistingItem_ThenReturnsFalse<T>(EnumSet<T> set, T item) where T : struct, Enum
        {
            return set.Remove(item);
        }

        private static IEnumerable WhenRemoveNonExistingItem_ThenReturnsFalse_Cases()
        {
            yield return Case(EnumSet.Of<SmallEnum>(), A).Returns(false);
            yield return Case(EnumSet.Of(A), B).Returns(false);
            yield return Case(EnumSet.Of(A, B), C).Returns(false);
            yield return Case(EnumSet.Of<LargeEnum>(), E00).Returns(false);
            yield return Case(EnumSet.Of(E00), E68).Returns(false);
            yield return Case(EnumSet.Of(E00, E68), E11).Returns(false);
            yield return Case(EnumSet.Of(B, C), default(SmallEnum)).Returns(false);
            yield return Case(EnumSet.Of(E00, E64), (LargeEnum)(-1)).Returns(false);
        }

        [Test]
        public void WhenItemAddedThenRemoved_ThenNotContained()
        {
            var set = EnumSet.Of<SmallEnum>();
            set.Add(A);
            Assert.That(set, Contains.Item(A));
            set.Remove(A);
            Assert.That(set, Does.Not.Contain(A));
        }

        [Test]
        public void WhenItemAddedThenRemoved_Large_ThenNotContained()
        {
            var set = EnumSet.Of<LargeEnum>();
            set.Add(E68);
            Assert.That(set, Contains.Item(E68));
            set.Remove(E68);
            Assert.That(set, Does.Not.Contain(E68));
        }

        [Test]
        public void WhenICollectionAddCalled_ThenItemAdded()
        {
            ICollection<SmallEnum> set = EnumSet.Of<SmallEnum>();
            set.Add(A);
            Assert.That(set, Contains.Item(A));
            Assert.That(set, Has.Count.EqualTo(1));
        }

        [Test]
        public void WhenICollectionAddCalled_Large_ThenItemAdded()
        {
            ICollection<LargeEnum> set = EnumSet.Of<LargeEnum>();
            set.Add(E68);
            Assert.That(set, Contains.Item(E68));
            Assert.That(set, Has.Count.EqualTo(1));
        }

        [Test]
        public void WhenManyAddRemoveCyclesPerformed_ThenStateRemainsConsistent()
        {
            var set = EnumSet.Of<LargeEnum>();
            foreach (var e in Enum.GetValues<LargeEnum>())
                set.Add(e);
            Assert.That(set.Count, Is.EqualTo(Enum.GetValues<LargeEnum>().Length));
            foreach (var e in Enum.GetValues<LargeEnum>())
                set.Remove(e);
            Assert.That(set, Is.Empty);
        }
    }

    [TestFixture]
    public class GivenAnEnumSetEnumeration
    {
        [Test]
        public void WhenIterated_ThenAllElementsYielded_Small()
        {
            var set = EnumSet.Of(A, B, C);
            var items = new List<SmallEnum>();
            foreach (var e in set)
                items.Add(e);
            Assert.That(items, Is.EquivalentTo([A, B, C]));
        }

        [Test]
        public void WhenIterated_ThenAllElementsYielded_Large()
        {
            var set = EnumSet.Of(E00, E11, E68, E69);
            var items = new List<LargeEnum>();
            foreach (var e in set)
                items.Add(e);
            Assert.That(items, Is.EquivalentTo([E00, E11, E68, E69]));
        }

        [Test]
        public void WhenEmptySetIterated_ThenNoElementsYielded()
        {
            var set = EnumSet.Of<SmallEnum>();
            var items = new List<SmallEnum>();
            foreach (var e in set)
                items.Add(e);
            Assert.That(items, Is.Empty);
        }

        [Test]
        public void WhenEmptyLargeSetIterated_ThenNoElementsYielded()
        {
            var set = EnumSet.Of<LargeEnum>();
            var items = new List<LargeEnum>();
            foreach (var e in set)
                items.Add(e);
            Assert.That(items, Is.Empty);
        }

        [Test]
        public void WhenIteratedViaNonGenericIEnumerable_ThenAllElementsYielded()
        {
            IEnumerable set = EnumSet.Of(A, B);
            var items = new List<object?>();
            foreach (var e in set)
                items.Add(e);
            Assert.That(items, Is.EquivalentTo(new object[] { A, B }));
        }

        [Test]
        public void WhenGetEnumeratorCalledTwice_ThenEachEnumeratorIsIndependent()
        {
            var set = EnumSet.Of(A, B, C);
            var e1 = set.GetEnumerator();
            var e2 = set.GetEnumerator();
            Assert.That(e1.MoveNext(), Is.True);
            Assert.That(e2.MoveNext(), Is.True);
            Assert.That(e1.Current, Is.EqualTo(e2.Current));
            Assert.That(e1.MoveNext(), Is.True);
            Assert.That(e1.Current, Is.Not.EqualTo(e2.Current));
        }

        [Test]
        public void WhenMoveNextCalledBeyondEnd_ThenReturnsFalse()
        {
            var set = EnumSet.Of(A);
            var enumerator = set.GetEnumerator();
            Assert.That(enumerator.MoveNext(), Is.True);
            Assert.That(enumerator.Current, Is.EqualTo(A));
            Assert.That(enumerator.MoveNext(), Is.False);
            Assert.That(enumerator.MoveNext(), Is.False);
        }

        [Test]
        public void WhenMoveNextCalledBeyondEnd_Large_ThenReturnsFalse()
        {
            var set = EnumSet.Of(E69);
            var enumerator = set.GetEnumerator();
            Assert.That(enumerator.MoveNext(), Is.True);
            Assert.That(enumerator.Current, Is.EqualTo(E69));
            Assert.That(enumerator.MoveNext(), Is.False);
            Assert.That(enumerator.MoveNext(), Is.False);
        }

        [Test]
        public void WhenResetCalled_ThenIterationRestarts()
        {
            var set = EnumSet.Of(A, B);
            var enumerator = set.GetEnumerator();
            enumerator.MoveNext();
            enumerator.MoveNext();
            Assert.That(enumerator.MoveNext(), Is.False);
            enumerator.Reset();
            Assert.That(enumerator.MoveNext(), Is.True);
            Assert.That(enumerator.MoveNext(), Is.True);
            Assert.That(enumerator.MoveNext(), Is.False);
        }

        [Test]
        public void WhenResetCalled_Large_ThenIterationRestarts()
        {
            var set = EnumSet.Of(E00, E68);
            var enumerator = set.GetEnumerator();
            enumerator.MoveNext();
            enumerator.MoveNext();
            Assert.That(enumerator.MoveNext(), Is.False);
            enumerator.Reset();
            Assert.That(enumerator.MoveNext(), Is.True);
            Assert.That(enumerator.MoveNext(), Is.True);
            Assert.That(enumerator.MoveNext(), Is.False);
        }

        [Test]
        public void WhenIteratedMultipleTimes_ThenYieldsSameElements()
        {
            var set = EnumSet.Of(A, B, C);
            var first = new List<SmallEnum>();
            foreach (var e in set) first.Add(e);
            var second = new List<SmallEnum>();
            foreach (var e in set) second.Add(e);
            Assert.That(first, Is.EqualTo(second));
        }

        [Test]
        public void WhenToListCalled_ThenAllElementsPresent()
        {
            var items = EnumSet.Of(A, B, C).ToList();
            Assert.That(items, Is.EquivalentTo([A, B, C]));
        }

        [Test]
        public void WhenGetEnumeratorCalled_ThenReturnsStructEnumerator()
        {
            Assert.That(typeof(EnumSet<SmallEnum>.Enumerator).IsValueType, Is.True);
            Assert.That(typeof(EnumSet<LargeEnum>.Enumerator).IsValueType, Is.True);
            Assert.That(
                typeof(EnumSet<SmallEnum>).GetMethod(nameof(EnumSet<SmallEnum>.GetEnumerator))!.ReturnType,
                Is.EqualTo(typeof(EnumSet<SmallEnum>.Enumerator)));
            Assert.That(
                typeof(EnumSet<LargeEnum>).GetMethod(nameof(EnumSet<LargeEnum>.GetEnumerator))!.ReturnType,
                Is.EqualTo(typeof(EnumSet<LargeEnum>.Enumerator)));
        }

        [Test]
        public void WhenIteratedViaGenericIEnumerable_ThenAllElementsYielded()
        {
            IEnumerable<SmallEnum> small = EnumSet.Of(A, B, C);
            var smallItems = new List<SmallEnum>();
            foreach (var e in small)
                smallItems.Add(e);
            Assert.That(smallItems, Is.EquivalentTo([A, B, C]));

            IEnumerable<LargeEnum> large = EnumSet.Of(E00, E68, E69);
            var largeItems = new List<LargeEnum>();
            foreach (var e in large)
                largeItems.Add(e);
            Assert.That(largeItems, Is.EquivalentTo([E00, E68, E69]));
        }

        [Test]
        public void WhenForeachIterated_ThenZeroHeapAllocations_Small()
        {
            var set = EnumSet.Of(A, B, C);
            var count = 0;

            foreach (var _ in set)
                count++;

            var before = GC.GetAllocatedBytesForCurrentThread();
            foreach (var _ in set)
                count++;
            var after = GC.GetAllocatedBytesForCurrentThread();

            Assert.That(count, Is.EqualTo(6));
            Assert.That(after - before, Is.EqualTo(0));
        }

        [Test]
        public void WhenForeachIterated_ThenZeroHeapAllocations_Large()
        {
            var set = EnumSet.Of(E00, E11, E63, E64, E69);
            var count = 0;

            foreach (var _ in set)
                count++;

            var before = GC.GetAllocatedBytesForCurrentThread();
            foreach (var _ in set)
                count++;
            var after = GC.GetAllocatedBytesForCurrentThread();

            Assert.That(count, Is.EqualTo(10));
            Assert.That(after - before, Is.EqualTo(0));
        }

        [Test]
        public void WhenDefaultEnumeratorUsed_ThenSafeAndEmpty_Small()
        {
            var enumerator = default(EnumSet<SmallEnum>.Enumerator);
            Assert.That(enumerator.Current, Is.EqualTo(default(SmallEnum)));
            Assert.That(enumerator.MoveNext(), Is.False);
            Assert.That(enumerator.MoveNext(), Is.False);
            Assert.DoesNotThrow(() => enumerator.Reset());
            Assert.That(enumerator.MoveNext(), Is.False);
            Assert.DoesNotThrow(() => enumerator.Dispose());
        }

        [Test]
        public void WhenDefaultEnumeratorUsed_ThenSafeAndEmpty_Large()
        {
            var enumerator = default(EnumSet<LargeEnum>.Enumerator);
            Assert.That(enumerator.Current, Is.EqualTo(default(LargeEnum)));
            Assert.That(enumerator.MoveNext(), Is.False);
            Assert.That(enumerator.MoveNext(), Is.False);
            Assert.DoesNotThrow(() => enumerator.Reset());
            Assert.That(enumerator.MoveNext(), Is.False);
            Assert.DoesNotThrow(() => enumerator.Dispose());
        }

        [Test]
        public void WhenIteratedAcrossSparseBuckets_ThenAllElementsYielded()
        {
            var set = EnumSet.Of(VeryLargeEnum.L000, VeryLargeEnum.L130);
            var items = new List<VeryLargeEnum>();
            foreach (var e in set)
                items.Add(e);

            Assert.That(items, Is.EqualTo(new[] { VeryLargeEnum.L000, VeryLargeEnum.L130 }));

            var enumerator = set.GetEnumerator();
            Assert.That(enumerator.MoveNext(), Is.True);
            Assert.That(enumerator.Current, Is.EqualTo(VeryLargeEnum.L000));
            Assert.That(enumerator.MoveNext(), Is.True);
            Assert.That(enumerator.Current, Is.EqualTo(VeryLargeEnum.L130));
            Assert.That(enumerator.MoveNext(), Is.False);

            enumerator.Reset();
            Assert.That(enumerator.MoveNext(), Is.True);
            Assert.That(enumerator.Current, Is.EqualTo(VeryLargeEnum.L000));
            Assert.That(enumerator.MoveNext(), Is.True);
            Assert.That(enumerator.Current, Is.EqualTo(VeryLargeEnum.L130));
            Assert.That(enumerator.MoveNext(), Is.False);
        }

        [Test]
        public void WhenIteratedWithLeadingEmptyBuckets_ThenAllElementsYielded()
        {
            var set = EnumSet.Of(VeryLargeEnum.L130, VeryLargeEnum.L135);
            var items = new List<VeryLargeEnum>();
            foreach (var e in set)
                items.Add(e);

            Assert.That(items, Is.EqualTo(new[] { VeryLargeEnum.L130, VeryLargeEnum.L135 }));
        }

        [Test]
        public void WhenIteratedAcrossAllThreeBuckets_ThenAllElementsYielded()
        {
            var expected = new[]
            {
                VeryLargeEnum.L000,
                VeryLargeEnum.L063,
                VeryLargeEnum.L064,
                VeryLargeEnum.L127,
                VeryLargeEnum.L128,
                VeryLargeEnum.L135
            };
            var set = EnumSet.Of(expected);
            var items = new List<VeryLargeEnum>();
            foreach (var e in set)
                items.Add(e);

            Assert.That(items, Is.EqualTo(expected));
        }
    }

    [TestFixture]
    public class GivenAnEnumSetWithAliases
    {
        [Test]
        public void WhenAliasAdded_ThenOriginalIsContained()
        {
            var set = EnumSet.Of(D);
            Assert.That(set, Contains.Item(B));
        }

        [Test]
        public void WhenOriginalAdded_ThenAliasIsContained()
        {
            var set = EnumSet.Of(B);
            Assert.That(set, Contains.Item(D));
        }

        [Test]
        public void WhenBothAliasAndOriginalAdded_ThenCountIsOne()
        {
            var set = EnumSet.Of(B, D);
            Assert.That(set, Has.Count.EqualTo(1));
        }

        [Test]
        public void WhenAliasRemoved_ThenOriginalAlsoRemoved()
        {
            var set = EnumSet.Of(B);
            set.Remove(D);
            Assert.That(set, Is.Empty);
        }

        [Test]
        public void WhenAliasAndOriginalProduceEqualSets_ThenSetEqualsTrue()
        {
            Assert.That(EnumSet.Of(B).SetEquals(EnumSet.Of(D)), Is.True);
        }

        [Test]
        public void WhenAddReturnsTrueOnce_ThenAliasAddReturnsFalse()
        {
            var set = EnumSet.Of<SmallEnum>();
            Assert.That(set.Add(B), Is.True);
            Assert.That(set.Add(D), Is.False);
        }
    }

    [TestFixture]
    public class GivenAnEnumSetMiscBehavior
    {
        [Test, TestCaseSource(nameof(WhenCheckingIsReadOnly_ThenFalse_Cases))]
        public bool WhenCheckingIsReadOnly_ThenFalse<T>(EnumSet<T> set) where T : struct, Enum
        {
            return set.IsReadOnly;
        }

        private static IEnumerable WhenCheckingIsReadOnly_ThenFalse_Cases()
        {
            yield return Case(EnumSet.Of<SmallEnum>()).Returns(false);
            yield return Case(EnumSet.Of<LargeEnum>()).Returns(false);
            yield return Case(EnumSet.Of(A, B)).Returns(false);
            yield return Case(EnumSet.Of(E00, E68)).Returns(false);
        }

        [Test]
        public void WhenClearCalledOnAlreadyEmptySet_ThenStillEmpty()
        {
            var set = EnumSet.Of<SmallEnum>();
            set.Clear();
            Assert.That(set, Is.Empty);
        }

        [Test]
        public void WhenClearCalledOnLargeEmptySet_ThenStillEmpty()
        {
            var set = EnumSet.Of<LargeEnum>();
            set.Clear();
            Assert.That(set, Is.Empty);
        }

        [Test]
        public void WhenClearCalledOnFullSet_ThenEmpty()
        {
            var set = EnumSet.Of(A, B, C);
            set.Clear();
            Assert.That(set, Is.Empty);
            Assert.That(set.Count, Is.EqualTo(0));
        }

        [Test]
        public void WhenClearCalledOnLargeFullSet_ThenEmpty()
        {
            var set = EnumSet.Of(Enum.GetValues<LargeEnum>());
            set.Clear();
            Assert.That(set, Is.Empty);
        }

        [Test]
        public void WhenElementsAddedAfterClear_ThenSetContainsThem()
        {
            var set = EnumSet.Of(A, B);
            set.Clear();
            set.Add(C);
            Assert.That(set, Has.Count.EqualTo(1));
            Assert.That(set, Contains.Item(C));
        }

        [Test, TestCaseSource(nameof(WhenContainsCheckedWithAllElements_ThenCorrectResults_Cases))]
        public bool WhenContainsCheckedWithAllElements_ThenCorrectResults<T>(EnumSet<T> set, T element) where T : struct, Enum
        {
            return set.Contains(element);
        }

        private static IEnumerable WhenContainsCheckedWithAllElements_ThenCorrectResults_Cases()
        {
            yield return Case(EnumSet.Of(A, B, C), A).Returns(true);
            yield return Case(EnumSet.Of(A, B, C), B).Returns(true);
            yield return Case(EnumSet.Of(A, B, C), C).Returns(true);
            yield return Case(EnumSet.Of(E00, E01, E32, E63, E64, E68, E69), E00).Returns(true);
            yield return Case(EnumSet.Of(E00, E01, E32, E63, E64, E68, E69), E32).Returns(true);
            yield return Case(EnumSet.Of(E00, E01, E32, E63, E64, E68, E69), E63).Returns(true);
            yield return Case(EnumSet.Of(E00, E01, E32, E63, E64, E68, E69), E64).Returns(true);
            yield return Case(EnumSet.Of(E00, E01, E32, E63, E64, E68, E69), E69).Returns(true);
            yield return Case(EnumSet.Of(E00, E01, E32, E63, E64, E68, E69), E02).Returns(false);
            yield return Case(EnumSet.Of(E00, E01, E32, E63, E64, E68, E69), E33).Returns(false);
        }

        [Test]
        public void WhenAllValuesAdded_ThenCountEqualsEnumValueCount()
        {
            var set = EnumSet.Of(Enum.GetValues<LargeEnum>());
            Assert.That(set.Count, Is.EqualTo(Enum.GetValues<LargeEnum>().Length));
        }

        [Test]
        public void WhenCopyToExactSizeArray_ThenArrayMatchesSet()
        {
            var set = EnumSet.Of(A, B, C);
            var array = new SmallEnum[3];
            set.CopyTo(array, 0);
            Assert.That(array, Is.EquivalentTo(set));
        }

        [Test]
        public void WhenCopyToLargerArrayWithOffset_ThenElementsPlacedCorrectly()
        {
            var set = EnumSet.Of(A, B);
            var array = new SmallEnum[5];
            set.CopyTo(array, 2);
            Assert.That(array[0], Is.EqualTo(default(SmallEnum)));
            Assert.That(array[1], Is.EqualTo(default(SmallEnum)));
            Assert.That(new[] { array[2], array[3] }, Is.EquivalentTo(set));
        }

        [Test]
        public void WhenCopyToLargeSetLargerArray_ThenElementsPlacedCorrectly()
        {
            var set = EnumSet.Of(E00, E68);
            var array = new LargeEnum[4];
            set.CopyTo(array, 1);
            Assert.That(new[] { array[1], array[2] }, Is.EquivalentTo(set));
        }

        [Test]
        public void WhenCopyToEmptySetIntoEmptyArrayWithZeroIndex_ThenNoThrow()
        {
            var set = EnumSet.Of<SmallEnum>();
            var array = Array.Empty<SmallEnum>();
            Assert.DoesNotThrow(() => set.CopyTo(array, 0));
        }

        [Test]
        public void WhenCopyToNonEmptyIntoArrayOfSufficientRemaining_ThenNoThrow()
        {
            var set = EnumSet.Of(A);
            var array = new SmallEnum[5];
            Assert.DoesNotThrow(() => set.CopyTo(array, 4));
        }
    }

    [TestFixture]
    public class GivenTwoEnumSetsOfTheSameEnumNullOperand
    {
        [Test, TestCaseSource(nameof(NullOperand_Cases))]
        public void WhenNullPassedToSetOperation_ThenThrows(Action action)
        {
            Assert.That(action, Throws.ArgumentNullException);
        }

        [SuppressMessage("ReSharper", "ReturnValueOfPureMethodIsNotUsed")]
        private static IEnumerable NullOperand_Cases()
        {
            yield return Case((Action)(() => EnumSet.Of(A).ExceptWith(null!)));
            yield return Case((Action)(() => EnumSet.Of(A).IntersectWith(null!)));
            yield return Case((Action)(() => EnumSet.Of(A).SymmetricExceptWith(null!)));
            yield return Case((Action)(() => EnumSet.Of(A).UnionWith(null!)));
            yield return Case((Action)(() => EnumSet.Of(A).IsSubsetOf(null!)));
            yield return Case((Action)(() => EnumSet.Of(A).IsSupersetOf(null!)));
            yield return Case((Action)(() => EnumSet.Of(A).IsProperSubsetOf(null!)));
            yield return Case((Action)(() => EnumSet.Of(A).IsProperSupersetOf(null!)));
            yield return Case((Action)(() => EnumSet.Of(A).Overlaps(null!)));
            yield return Case((Action)(() => EnumSet.Of(A).SetEquals(null!)));
            yield return Case((Action)(() => EnumSet.Of(E00).ExceptWith(null!)));
            yield return Case((Action)(() => EnumSet.Of(E00).IntersectWith(null!)));
            yield return Case((Action)(() => EnumSet.Of(E00).SymmetricExceptWith(null!)));
            yield return Case((Action)(() => EnumSet.Of(E00).UnionWith(null!)));
            yield return Case((Action)(() => EnumSet.Of(E00).IsSubsetOf(null!)));
            yield return Case((Action)(() => EnumSet.Of(E00).IsSupersetOf(null!)));
            yield return Case((Action)(() => EnumSet.Of(E00).IsProperSubsetOf(null!)));
            yield return Case((Action)(() => EnumSet.Of(E00).IsProperSupersetOf(null!)));
            yield return Case((Action)(() => EnumSet.Of(E00).Overlaps(null!)));
            yield return Case((Action)(() => EnumSet.Of(E00).SetEquals(null!)));
        }
    }

    [TestFixture]
    public class GivenTwoEnumSetsOfTheSameEnumSelfOperand
    {
        [Test]
        public void WhenUnionWithSelf_ThenSetUnchanged()
        {
            var set = EnumSet.Of(A, B);
            set.UnionWith(set);
            Assert.That(set, Is.EqualTo(EnumSet.Of(A, B)));
        }

        [Test]
        public void WhenIntersectWithSelf_ThenSetUnchanged()
        {
            var set = EnumSet.Of(A, B, C);
            set.IntersectWith(set);
            Assert.That(set, Is.EqualTo(EnumSet.Of(A, B, C)));
        }

        [Test]
        public void WhenExceptWithSelf_ThenSetIsEmpty()
        {
            var set = EnumSet.Of(A, B, C);
            set.ExceptWith(set);
            Assert.That(set, Is.Empty);
        }

        [Test]
        public void WhenSymmetricExceptWithSelf_ThenSetIsEmpty()
        {
            var set = EnumSet.Of(A, B, C);
            set.SymmetricExceptWith(set);
            Assert.That(set, Is.Empty);
        }

        [Test]
        public void WhenIsSubsetOfSelf_ThenTrue()
        {
            var set = EnumSet.Of(A, B);
            Assert.That(set.IsSubsetOf(set), Is.True);
        }

        [Test]
        public void WhenIsSupersetOfSelf_ThenTrue()
        {
            var set = EnumSet.Of(A, B);
            Assert.That(set.IsSupersetOf(set), Is.True);
        }

        [Test]
        public void WhenIsProperSubsetOfSelf_ThenFalse()
        {
            var set = EnumSet.Of(A, B);
            Assert.That(set.IsProperSubsetOf(set), Is.False);
        }

        [Test]
        public void WhenIsProperSupersetOfSelf_ThenFalse()
        {
            var set = EnumSet.Of(A, B);
            Assert.That(set.IsProperSupersetOf(set), Is.False);
        }

        [Test]
        public void WhenOverlapsSelf_ThenTrueIfNotEmpty()
        {
            var set = EnumSet.Of(A);
            Assert.That(set.Overlaps(set), Is.True);
        }

        [Test]
        public void WhenEmptyOverlapsSelf_ThenFalse()
        {
            var set = EnumSet.Of<SmallEnum>();
            Assert.That(set.Overlaps(set), Is.False);
        }

        [Test]
        public void WhenSetEqualsSelf_ThenTrue()
        {
            var set = EnumSet.Of(A, B);
            Assert.That(set.SetEquals(set), Is.True);
        }

        [Test]
        public void WhenUnionWithSelf_Large_ThenSetUnchanged()
        {
            var set = EnumSet.Of(E00, E68);
            set.UnionWith(set);
            Assert.That(set, Is.EqualTo(EnumSet.Of(E00, E68)));
        }

        [Test]
        public void WhenIntersectWithSelf_Large_ThenSetUnchanged()
        {
            var set = EnumSet.Of(E00, E11, E68);
            set.IntersectWith(set);
            Assert.That(set, Is.EqualTo(EnumSet.Of(E00, E11, E68)));
        }

        [Test]
        public void WhenExceptWithSelf_Large_ThenSetIsEmpty()
        {
            var set = EnumSet.Of(E00, E68);
            set.ExceptWith(set);
            Assert.That(set, Is.Empty);
        }

        [Test]
        public void WhenSymmetricExceptWithSelf_Large_ThenSetIsEmpty()
        {
            var set = EnumSet.Of(E00, E68);
            set.SymmetricExceptWith(set);
            Assert.That(set, Is.Empty);
        }

        [Test]
        public void WhenOverlapsSelf_Large_ThenTrueIfNotEmpty()
        {
            var set = EnumSet.Of(E00);
            Assert.That(set.Overlaps(set), Is.True);
        }
    }

    [TestFixture]
    public class GivenTwoEnumSetsOfTheSameEnumNonEnumSetOperand
    {
        [Test]
        public void WhenUnionWithList_ThenElementsMerged()
        {
            var set = EnumSet.Of(A);
            set.UnionWith(new List<SmallEnum> { B, C });
            Assert.That(set, Is.EqualTo(EnumSet.Of(A, B, C)));
        }

        [Test]
        public void WhenUnionWithArray_ThenElementsMerged()
        {
            var set = EnumSet.Of(A);
            set.UnionWith([B, C]);
            Assert.That(set, Is.EqualTo(EnumSet.Of(A, B, C)));
        }

        [Test]
        public void WhenUnionWithHashSet_ThenElementsMerged()
        {
            var set = EnumSet.Of(A);
            set.UnionWith(new HashSet<SmallEnum> { B, C });
            Assert.That(set, Is.EqualTo(EnumSet.Of(A, B, C)));
        }

        [Test]
        public void WhenUnionWithLinqEnumerable_ThenElementsMerged()
        {
            var set = EnumSet.Of(A);
            set.UnionWith(new[] { A, B, C }.Where(x => x != A));
            Assert.That(set, Is.EqualTo(EnumSet.Of(A, B, C)));
        }

        [Test]
        public void WhenIntersectWithList_ThenElementsFiltered()
        {
            var set = EnumSet.Of(A, B, C);
            set.IntersectWith(new List<SmallEnum> { B, C });
            Assert.That(set, Is.EqualTo(EnumSet.Of(B, C)));
        }

        [Test]
        public void WhenExceptWithArray_ThenElementsRemoved()
        {
            var set = EnumSet.Of(A, B, C);
            set.ExceptWith([A, C]);
            Assert.That(set, Is.EqualTo(EnumSet.Of(B)));
        }

        [Test]
        public void WhenSymmetricExceptWithList_ThenDifferenceKept()
        {
            var set = EnumSet.Of(A, B);
            set.SymmetricExceptWith(new List<SmallEnum> { B, C });
            Assert.That(set, Is.EqualTo(EnumSet.Of(A, C)));
        }

        [Test]
        public void WhenSetEqualsList_ThenCorrectResult()
        {
            var set = EnumSet.Of(A, B);
            Assert.That(set.SetEquals(new List<SmallEnum> { B, A }), Is.True);
            Assert.That(set.SetEquals(new List<SmallEnum> { A, B, C }), Is.False);
        }

        [Test]
        public void WhenOverlapsArray_ThenCorrectResult()
        {
            var set = EnumSet.Of(A, B);
            Assert.That(set.Overlaps([B, C]), Is.True);
            Assert.That(set.Overlaps([C]), Is.False);
        }

        [Test]
        public void WhenIsSubsetOfList_ThenCorrectResult()
        {
            var set = EnumSet.Of(A);
            Assert.That(set.IsSubsetOf(new List<SmallEnum> { A, B }), Is.True);
            Assert.That(set.IsSubsetOf(new List<SmallEnum> { B, C }), Is.False);
        }

        [Test]
        public void WhenUnionWithList_Large_ThenElementsMerged()
        {
            var set = EnumSet.Of(E00);
            set.UnionWith(new List<LargeEnum> { E68, E69 });
            Assert.That(set, Is.EqualTo(EnumSet.Of(E00, E68, E69)));
        }

        [Test]
        public void WhenIntersectWithArray_Large_ThenElementsFiltered()
        {
            var set = EnumSet.Of(E00, E11, E68);
            set.IntersectWith([E11, E68]);
            Assert.That(set, Is.EqualTo(EnumSet.Of(E11, E68)));
        }

        [Test]
        public void WhenExceptWithHashSet_Large_ThenElementsRemoved()
        {
            var set = EnumSet.Of(E00, E11, E68);
            set.ExceptWith(new HashSet<LargeEnum> { E00, E68 });
            Assert.That(set, Is.EqualTo(EnumSet.Of(E11)));
        }

        [Test]
        public void WhenSetEqualsList_Large_ThenCorrectResult()
        {
            var set = EnumSet.Of(E00, E68);
            Assert.That(set.SetEquals(new List<LargeEnum> { E68, E00 }), Is.True);
            Assert.That(set.SetEquals(new List<LargeEnum> { E00 }), Is.False);
        }

        [Test]
        public void WhenOverlapsLinqEnumerable_Large_ThenCorrectResult()
        {
            var set = EnumSet.Of(E00, E68);
            Assert.That(set.Overlaps(new[] { E00, E11 }.AsEnumerable()), Is.True);
            Assert.That(set.Overlaps(new[] { E11 }.AsEnumerable()), Is.False);
        }
    }

    [TestFixture]
    public class GivenTwoEnumSetsOfTheSameEnumEmptyAndFullOperand
    {
        [Test]
        public void WhenUnionWithEmpty_ThenSetUnchanged()
        {
            var set = EnumSet.Of(A, B);
            set.UnionWith(EnumSet.Of<SmallEnum>());
            Assert.That(set, Is.EqualTo(EnumSet.Of(A, B)));
        }

        [Test]
        public void WhenEmptyUnionWithSet_ThenReceivesAllElements()
        {
            var set = EnumSet.Of<SmallEnum>();
            set.UnionWith(EnumSet.Of(A, B));
            Assert.That(set, Is.EqualTo(EnumSet.Of(A, B)));
        }

        [Test]
        public void WhenIntersectWithEmpty_ThenSetIsEmpty()
        {
            var set = EnumSet.Of(A, B);
            set.IntersectWith(EnumSet.Of<SmallEnum>());
            Assert.That(set, Is.Empty);
        }

        [Test]
        public void WhenEmptyIntersectWithSet_ThenStillEmpty()
        {
            var set = EnumSet.Of<SmallEnum>();
            set.IntersectWith(EnumSet.Of(A, B));
            Assert.That(set, Is.Empty);
        }

        [Test]
        public void WhenExceptWithEmpty_ThenSetUnchanged()
        {
            var set = EnumSet.Of(A, B);
            set.ExceptWith(EnumSet.Of<SmallEnum>());
            Assert.That(set, Is.EqualTo(EnumSet.Of(A, B)));
        }

        [Test]
        public void WhenEmptyExceptWithSet_ThenStillEmpty()
        {
            var set = EnumSet.Of<SmallEnum>();
            set.ExceptWith(EnumSet.Of(A, B));
            Assert.That(set, Is.Empty);
        }

        [Test]
        public void WhenSymmetricExceptWithEmpty_ThenSetUnchanged()
        {
            var set = EnumSet.Of(A, B);
            set.SymmetricExceptWith(EnumSet.Of<SmallEnum>());
            Assert.That(set, Is.EqualTo(EnumSet.Of(A, B)));
        }

        [Test]
        public void WhenEmptySymmetricExceptWithSet_ThenReceivesAllElements()
        {
            var set = EnumSet.Of<SmallEnum>();
            set.SymmetricExceptWith(EnumSet.Of(A, B));
            Assert.That(set, Is.EqualTo(EnumSet.Of(A, B)));
        }

        [Test]
        public void WhenDisjointSetsIntersected_ThenEmpty()
        {
            var set = EnumSet.Of(A, B);
            set.IntersectWith(EnumSet.Of(C));
            Assert.That(set, Is.Empty);
        }

        [Test]
        public void WhenDisjointSetsChecked_OverlapsReturnsFalse()
        {
            Assert.That(EnumSet.Of(A, B).Overlaps(EnumSet.Of(C)), Is.False);
        }

        [Test]
        public void WhenEmptyIsSubsetOfEmpty_ThenTrue()
        {
            Assert.That(EnumSet.Of<SmallEnum>().IsSubsetOf(EnumSet.Of<SmallEnum>()), Is.True);
        }

        [Test]
        public void WhenEmptyIsSupersetOfEmpty_ThenTrue()
        {
            Assert.That(EnumSet.Of<SmallEnum>().IsSupersetOf(EnumSet.Of<SmallEnum>()), Is.True);
        }

        [Test]
        public void WhenEmptyIsSupersetOfNonEmpty_ThenFalse()
        {
            Assert.That(EnumSet.Of<SmallEnum>().IsSupersetOf(EnumSet.Of(A)), Is.False);
        }

        [Test]
        public void WhenNonEmptyIsSupersetOfEmpty_ThenTrue()
        {
            Assert.That(EnumSet.Of(A).IsSupersetOf(EnumSet.Of<SmallEnum>()), Is.True);
        }

        [Test]
        public void WhenFullSetIntersectedWithSubset_ThenEqualsSubset()
        {
            var all = EnumSet.Of(A, B, C);
            all.IntersectWith(EnumSet.Of(A, C));
            Assert.That(all, Is.EqualTo(EnumSet.Of(A, C)));
        }

        [Test]
        public void WhenFullSetUnionedWithSelf_ThenStillFull()
        {
            var all = EnumSet.Of(A, B, C);
            all.UnionWith(EnumSet.Of(A, B, C));
            Assert.That(all, Is.EqualTo(EnumSet.Of(A, B, C)));
        }

        [Test]
        public void WhenUnionWithEmpty_Large_ThenSetUnchanged()
        {
            var set = EnumSet.Of(E00, E68);
            set.UnionWith(EnumSet.Of<LargeEnum>());
            Assert.That(set, Is.EqualTo(EnumSet.Of(E00, E68)));
        }

        [Test]
        public void WhenIntersectWithEmpty_Large_ThenSetIsEmpty()
        {
            var set = EnumSet.Of(E00, E68);
            set.IntersectWith(EnumSet.Of<LargeEnum>());
            Assert.That(set, Is.Empty);
        }

        [Test]
        public void WhenExceptWithEmpty_Large_ThenSetUnchanged()
        {
            var set = EnumSet.Of(E00, E68);
            set.ExceptWith(EnumSet.Of<LargeEnum>());
            Assert.That(set, Is.EqualTo(EnumSet.Of(E00, E68)));
        }

        [Test]
        public void WhenSymmetricExceptWithEmpty_Large_ThenSetUnchanged()
        {
            var set = EnumSet.Of(E00, E68);
            set.SymmetricExceptWith(EnumSet.Of<LargeEnum>());
            Assert.That(set, Is.EqualTo(EnumSet.Of(E00, E68)));
        }

        [Test]
        public void WhenDisjointSetsChecked_Large_OverlapsReturnsFalse()
        {
            Assert.That(EnumSet.Of(E00, E68).Overlaps(EnumSet.Of(E11)), Is.False);
        }

        [Test]
        public void WhenDisjointSetsOverBucketBoundaries_Large_OverlapsReturnsFalse()
        {
            Assert.That(EnumSet.Of(E00).Overlaps(EnumSet.Of(E69)), Is.False);
        }

        [Test]
        public void WhenSetEqualsAcrossBuckets_Large_ThenTrue()
        {
            var a = EnumSet.Of(E00, E63, E64, E69);
            var b = EnumSet.Of(E69, E00, E64, E63);
            Assert.That(a.SetEquals(b), Is.True);
        }
    }

    [TestFixture]
    public class GivenAnEnumSetBucketBoundaryBehavior
    {
        [Test]
        public void WhenLargeEnumValueAtBitPosition63Added_ThenContained()
        {
            var set = EnumSet.Of(E63);
            Assert.That(set, Contains.Item(E63));
            Assert.That(set, Has.Count.EqualTo(1));
        }

        [Test]
        public void WhenLargeEnumValueAtBitPosition64Added_ThenContained()
        {
            var set = EnumSet.Of(E64);
            Assert.That(set, Contains.Item(E64));
            Assert.That(set, Has.Count.EqualTo(1));
        }

        [Test]
        public void WhenValuesInBothBucketsAdded_ThenBothContained()
        {
            var set = EnumSet.Of(E63, E64);
            Assert.That(set, Contains.Item(E63));
            Assert.That(set, Contains.Item(E64));
            Assert.That(set, Has.Count.EqualTo(2));
        }

        [Test]
        public void WhenValueFromBucket0Removed_ThenOnlyBucket1Remains()
        {
            var set = EnumSet.Of(E00, E69);
            set.Remove(E00);
            Assert.That(set, Does.Not.Contain(E00));
            Assert.That(set, Contains.Item(E69));
        }

        [Test]
        public void WhenValueFromBucket1Removed_ThenOnlyBucket0Remains()
        {
            var set = EnumSet.Of(E00, E69);
            set.Remove(E69);
            Assert.That(set, Contains.Item(E00));
            Assert.That(set, Does.Not.Contain(E69));
        }

        [Test]
        public void WhenAllLargeEnumValuesAdded_ThenSetEqualsLargeEnumValuesList()
        {
            var all = Enum.GetValues<LargeEnum>();
            var set = EnumSet.Of(all);
            Assert.That(set, Is.EquivalentTo(all));
        }

        [Test]
        public void WhenSymmetricExceptAcrossBuckets_ThenCorrectResult()
        {
            var a = EnumSet.Of(E00, E63, E64);
            a.SymmetricExceptWith(EnumSet.Of(E63, E69));
            Assert.That(a, Is.EqualTo(EnumSet.Of(E00, E64, E69)));
        }

        [Test]
        public void WhenIntersectAcrossBuckets_ThenCorrectResult()
        {
            var a = EnumSet.Of(E00, E63, E64, E69);
            a.IntersectWith(EnumSet.Of(E63, E64));
            Assert.That(a, Is.EqualTo(EnumSet.Of(E63, E64)));
        }

        [Test]
        public void WhenExceptAcrossBuckets_ThenCorrectResult()
        {
            var a = EnumSet.Of(E00, E63, E64, E69);
            a.ExceptWith(EnumSet.Of(E63, E69));
            Assert.That(a, Is.EqualTo(EnumSet.Of(E00, E64)));
        }
    }

    [TestFixture]
    public class BulkSetOperationsNonEnumSetInputs
    {
        private static IEnumerable<T> AsLazyEnumerable<T>(params T[] items)
        {
            foreach (var item in items)
                yield return item;
        }

        private static IEnumerable<IEnumerable<T>> WrapInputs<T>(params T[] items)
        {
            yield return items;
            yield return new List<T>(items);
            yield return AsLazyEnumerable(items);
        }

        [Test]
        public void NullOther_ThrowsArgumentNullException_EvenWhenEmpty()
        {
            var smallEmpty = EnumSet.Of<SmallEnum>();
            var smallPopulated = EnumSet.Of(A);
            var largeEmpty = EnumSet.Of<LargeEnum>();
            var largePopulated = EnumSet.Of(E00, E68);

            foreach (var set in new[] { smallEmpty, smallPopulated })
            {
                Assert.That(() => set.UnionWith(null!), Throws.ArgumentNullException);
                Assert.That(() => set.SymmetricExceptWith(null!), Throws.ArgumentNullException);
                Assert.That(() => set.ExceptWith(null!), Throws.ArgumentNullException);
                Assert.That(() => set.IntersectWith(null!), Throws.ArgumentNullException);
                Assert.That(() => set.Overlaps(null!), Throws.ArgumentNullException);
                Assert.That(() => set.SetEquals(null!), Throws.ArgumentNullException);
                Assert.That(() => set.IsSubsetOf(null!), Throws.ArgumentNullException);
                Assert.That(() => set.IsProperSubsetOf(null!), Throws.ArgumentNullException);
                Assert.That(() => set.IsSupersetOf(null!), Throws.ArgumentNullException);
                Assert.That(() => set.IsProperSupersetOf(null!), Throws.ArgumentNullException);
            }

            foreach (var set in new[] { largeEmpty, largePopulated })
            {
                Assert.That(() => set.UnionWith(null!), Throws.ArgumentNullException);
                Assert.That(() => set.SymmetricExceptWith(null!), Throws.ArgumentNullException);
                Assert.That(() => set.ExceptWith(null!), Throws.ArgumentNullException);
                Assert.That(() => set.IntersectWith(null!), Throws.ArgumentNullException);
                Assert.That(() => set.Overlaps(null!), Throws.ArgumentNullException);
                Assert.That(() => set.SetEquals(null!), Throws.ArgumentNullException);
                Assert.That(() => set.IsSubsetOf(null!), Throws.ArgumentNullException);
                Assert.That(() => set.IsProperSubsetOf(null!), Throws.ArgumentNullException);
                Assert.That(() => set.IsSupersetOf(null!), Throws.ArgumentNullException);
                Assert.That(() => set.IsProperSupersetOf(null!), Throws.ArgumentNullException);
            }
        }

        [Test]
        public void SelfReferentialCalls_SmallAndLarge_BehaveAccurately()
        {
            // Small
            var smallUnion = EnumSet.Of(A, B);
            smallUnion.UnionWith(smallUnion);
            Assert.That(smallUnion.SetEquals(EnumSet.Of(A, B)), Is.True);

            var smallIntersect = EnumSet.Of(A, B);
            smallIntersect.IntersectWith(smallIntersect);
            Assert.That(smallIntersect.SetEquals(EnumSet.Of(A, B)), Is.True);

            var smallExcept = EnumSet.Of(A, B);
            smallExcept.ExceptWith(smallExcept);
            Assert.That(smallExcept, Is.Empty);

            var smallSym = EnumSet.Of(A, B);
            smallSym.SymmetricExceptWith(smallSym);
            Assert.That(smallSym, Is.Empty);

            // Large
            var largeUnion = EnumSet.Of(E00, E63, E64, E69);
            largeUnion.UnionWith(largeUnion);
            Assert.That(largeUnion.SetEquals(EnumSet.Of(E00, E63, E64, E69)), Is.True);

            var largeIntersect = EnumSet.Of(E00, E63, E64, E69);
            largeIntersect.IntersectWith(largeIntersect);
            Assert.That(largeIntersect.SetEquals(EnumSet.Of(E00, E63, E64, E69)), Is.True);

            var largeExcept = EnumSet.Of(E00, E63, E64, E69);
            largeExcept.ExceptWith(largeExcept);
            Assert.That(largeExcept, Is.Empty);

            var largeSym = EnumSet.Of(E00, E63, E64, E69);
            largeSym.SymmetricExceptWith(largeSym);
            Assert.That(largeSym, Is.Empty);
        }

        [Test]
        public void UnionWith_UndefinedThrows_DuplicatesAndAliasesHandled_SmallAndLarge()
        {
            foreach (var input in WrapInputs(A, default(SmallEnum)))
            {
                var set = EnumSet.Of(B);
                Assert.That(() => set.UnionWith(input), Throws.TypeOf<ArgumentOutOfRangeException>());
            }

            foreach (var input in WrapInputs(B, D, D, C, C))
            {
                var set = EnumSet.Of(A);
                set.UnionWith(input);
                Assert.That(set.SetEquals(EnumSet.Of(A, B, C)), Is.True);
            }

            foreach (var input in WrapInputs(E00, (LargeEnum)(-1)))
            {
                var set = EnumSet.Of(E68);
                Assert.That(() => set.UnionWith(input), Throws.TypeOf<ArgumentOutOfRangeException>());
            }

            foreach (var input in WrapInputs(E00, E00, E64, E64, E69))
            {
                var set = EnumSet.Of(E01);
                set.UnionWith(input);
                Assert.That(set.SetEquals(EnumSet.Of(E00, E01, E64, E69)), Is.True);
            }
        }

        [Test]
        public void SymmetricExceptWith_UndefinedThrowsBeforeMutating_DuplicatesAndAliasesToggledOnce_SmallAndLarge()
        {
            // Small: undefined value leaves set unmodified
            foreach (var input in WrapInputs(A, C, default(SmallEnum)))
            {
                var set = EnumSet.Of(A, B);
                Assert.That(() => set.SymmetricExceptWith(input), Throws.TypeOf<ArgumentOutOfRangeException>());
                Assert.That(set.SetEquals(EnumSet.Of(A, B)), Is.True);
            }

            // Small: duplicates & aliases toggle once
            foreach (var input in WrapInputs(A, A, B, D, C, C))
            {
                var set = EnumSet.Of(A, B);
                set.SymmetricExceptWith(input);
                Assert.That(set.SetEquals(EnumSet.Of(C)), Is.True);
            }

            // Large: undefined value leaves set unmodified
            foreach (var input in WrapInputs(E00, E64, (LargeEnum)(-1)))
            {
                var set = EnumSet.Of(E00, E68);
                Assert.That(() => set.SymmetricExceptWith(input), Throws.TypeOf<ArgumentOutOfRangeException>());
                Assert.That(set.SetEquals(EnumSet.Of(E00, E68)), Is.True);
            }

            // Large: duplicates toggle once
            foreach (var input in WrapInputs(E00, E00, E64, E64, E68, E68))
            {
                var set = EnumSet.Of(E00, E68);
                set.SymmetricExceptWith(input);
                Assert.That(set.SetEquals(EnumSet.Of(E64)), Is.True);
            }
        }

        [Test]
        public void ExceptWith_UndefinedIgnored_DuplicatesAndAliasesHandled_SmallAndLarge()
        {
            foreach (var input in WrapInputs(default(SmallEnum), D, D, (SmallEnum)42))
            {
                var set = EnumSet.Of(A, B, C);
                set.ExceptWith(input);
                Assert.That(set.SetEquals(EnumSet.Of(A, C)), Is.True);
            }

            foreach (var input in WrapInputs((LargeEnum)(-1), E64, E64, (LargeEnum)999, E00))
            {
                var set = EnumSet.Of(E00, E63, E64, E69);
                set.ExceptWith(input);
                Assert.That(set.SetEquals(EnumSet.Of(E63, E69)), Is.True);
            }

            // Empty set with undefined values
            var emptySmall = EnumSet.Of<SmallEnum>();
            emptySmall.ExceptWith(new[] { default(SmallEnum) });
            Assert.That(emptySmall, Is.Empty);
        }

        [Test]
        public void IntersectWith_UndefinedIgnored_DuplicatesAndAliasesHandled_SmallAndLarge()
        {
            foreach (var input in WrapInputs(default(SmallEnum), D, D, C))
            {
                var set = EnumSet.Of(A, B);
                set.IntersectWith(input);
                Assert.That(set.SetEquals(EnumSet.Of(B)), Is.True);
            }

            foreach (var input in WrapInputs(default(SmallEnum), (SmallEnum)42))
            {
                var set = EnumSet.Of(A, B);
                set.IntersectWith(input);
                Assert.That(set, Is.Empty);
            }

            foreach (var input in WrapInputs((LargeEnum)(-1), E64, E64, E69, (LargeEnum)999))
            {
                var set = EnumSet.Of(E00, E64, E68);
                set.IntersectWith(input);
                Assert.That(set.SetEquals(EnumSet.Of(E64)), Is.True);
            }

            // Empty set stays empty
            var emptyLarge = EnumSet.Of<LargeEnum>();
            emptyLarge.IntersectWith(new[] { (LargeEnum)(-1), E00 });
            Assert.That(emptyLarge, Is.Empty);
        }

        [Test]
        public void Overlaps_UndefinedIgnored_DuplicatesAndAliasesHandled_SmallAndLarge()
        {
            var small = EnumSet.Of(A, B);
            foreach (var input in WrapInputs(default(SmallEnum), (SmallEnum)42))
                Assert.That(small.Overlaps(input), Is.False);
            foreach (var input in WrapInputs(default(SmallEnum), D))
                Assert.That(small.Overlaps(input), Is.True);
            Assert.That(EnumSet.Of<SmallEnum>().Overlaps(new[] { default(SmallEnum), A }), Is.False);

            var large = EnumSet.Of(E00, E64);
            foreach (var input in WrapInputs((LargeEnum)(-1), E69))
                Assert.That(large.Overlaps(input), Is.False);
            foreach (var input in WrapInputs((LargeEnum)(-1), E64, E64))
                Assert.That(large.Overlaps(input), Is.True);
            Assert.That(EnumSet.Of<LargeEnum>().Overlaps(new[] { (LargeEnum)(-1), E00 }), Is.False);
        }

        [Test]
        public void SetEquals_UndefinedReturnsFalse_DuplicatesAndAliasesHandled_SmallAndLarge()
        {
            var small = EnumSet.Of(A, B);
            foreach (var input in WrapInputs(A, D, default(SmallEnum)))
                Assert.That(small.SetEquals(input), Is.False);
            foreach (var input in WrapInputs(A, A, D, B))
                Assert.That(small.SetEquals(input), Is.True);
            foreach (var input in WrapInputs(A))
                Assert.That(small.SetEquals(input), Is.False);
            Assert.That(EnumSet.Of<SmallEnum>().SetEquals(new[] { default(SmallEnum) }), Is.False);
            Assert.That(EnumSet.Of<SmallEnum>().SetEquals(Array.Empty<SmallEnum>()), Is.True);

            var large = EnumSet.Of(E00, E64);
            foreach (var input in WrapInputs(E00, E64, (LargeEnum)(-1)))
                Assert.That(large.SetEquals(input), Is.False);
            foreach (var input in WrapInputs(E00, E00, E64, E64))
                Assert.That(large.SetEquals(input), Is.True);
            foreach (var input in WrapInputs(E00))
                Assert.That(large.SetEquals(input), Is.False);
            Assert.That(EnumSet.Of<LargeEnum>().SetEquals(new[] { (LargeEnum)(-1) }), Is.False);
            Assert.That(EnumSet.Of<LargeEnum>().SetEquals(Array.Empty<LargeEnum>()), Is.True);
        }

        [Test]
        public void IsSupersetOf_UndefinedReturnsFalse_DuplicatesAndAliasesHandled_SmallAndLarge()
        {
            var small = EnumSet.Of(A, B);
            foreach (var input in WrapInputs(A, default(SmallEnum)))
                Assert.That(small.IsSupersetOf(input), Is.False);
            foreach (var input in WrapInputs(D, D))
                Assert.That(small.IsSupersetOf(input), Is.True);
            Assert.That(EnumSet.Of<SmallEnum>().IsSupersetOf(new[] { default(SmallEnum) }), Is.False);
            Assert.That(EnumSet.Of<SmallEnum>().IsSupersetOf(Array.Empty<SmallEnum>()), Is.True);

            var large = EnumSet.Of(E00, E64);
            foreach (var input in WrapInputs(E00, (LargeEnum)(-1)))
                Assert.That(large.IsSupersetOf(input), Is.False);
            foreach (var input in WrapInputs(E64, E64))
                Assert.That(large.IsSupersetOf(input), Is.True);
            Assert.That(EnumSet.Of<LargeEnum>().IsSupersetOf(new[] { (LargeEnum)(-1) }), Is.False);
            Assert.That(EnumSet.Of<LargeEnum>().IsSupersetOf(Array.Empty<LargeEnum>()), Is.True);
        }

        [Test]
        public void IsProperSupersetOf_UndefinedReturnsFalse_DuplicatesAndAliasesHandled_SmallAndLarge()
        {
            var small = EnumSet.Of(A, B);
            foreach (var input in WrapInputs(A, default(SmallEnum)))
                Assert.That(small.IsProperSupersetOf(input), Is.False);
            foreach (var input in WrapInputs(D, D))
                Assert.That(small.IsProperSupersetOf(input), Is.True);
            foreach (var input in WrapInputs(A, D, B))
                Assert.That(small.IsProperSupersetOf(input), Is.False);
            Assert.That(EnumSet.Of<SmallEnum>().IsProperSupersetOf(Array.Empty<SmallEnum>()), Is.False);
            Assert.That(EnumSet.Of<SmallEnum>().IsProperSupersetOf(new[] { default(SmallEnum) }), Is.False);

            var large = EnumSet.Of(E00, E64);
            foreach (var input in WrapInputs(E00, (LargeEnum)(-1)))
                Assert.That(large.IsProperSupersetOf(input), Is.False);
            foreach (var input in WrapInputs(E64, E64))
                Assert.That(large.IsProperSupersetOf(input), Is.True);
            foreach (var input in WrapInputs(E00, E64, E64))
                Assert.That(large.IsProperSupersetOf(input), Is.False);
            Assert.That(EnumSet.Of<LargeEnum>().IsProperSupersetOf(Array.Empty<LargeEnum>()), Is.False);
        }

        [Test]
        public void IsSubsetOf_UndefinedIgnored_DuplicatesAndAliasesHandled_SmallAndLarge()
        {
            var small = EnumSet.Of(A, B);
            foreach (var input in WrapInputs(A, D, default(SmallEnum)))
                Assert.That(small.IsSubsetOf(input), Is.True);
            foreach (var input in WrapInputs(A, default(SmallEnum)))
                Assert.That(small.IsSubsetOf(input), Is.False);
            Assert.That(EnumSet.Of<SmallEnum>().IsSubsetOf(new[] { default(SmallEnum) }), Is.True);

            var large = EnumSet.Of(E00, E64);
            foreach (var input in WrapInputs(E00, E00, E64, (LargeEnum)(-1)))
                Assert.That(large.IsSubsetOf(input), Is.True);
            foreach (var input in WrapInputs(E00, (LargeEnum)(-1)))
                Assert.That(large.IsSubsetOf(input), Is.False);
            Assert.That(EnumSet.Of<LargeEnum>().IsSubsetOf(new[] { (LargeEnum)(-1) }), Is.True);
        }

        [Test]
        public void IsProperSubsetOf_UndefinedCountsAsUnfound_DuplicatesAndAliasesHandled_SmallAndLarge()
        {
            var small = EnumSet.Of(A, B);
            foreach (var input in WrapInputs(A, D, default(SmallEnum)))
                Assert.That(small.IsProperSubsetOf(input), Is.True);
            foreach (var input in WrapInputs(A, default(SmallEnum)))
                Assert.That(small.IsProperSubsetOf(input), Is.False);
            foreach (var input in WrapInputs(A, A, B, D))
                Assert.That(small.IsProperSubsetOf(input), Is.False);
            foreach (var input in WrapInputs(A, D, C))
                Assert.That(small.IsProperSubsetOf(input), Is.True);
            Assert.That(EnumSet.Of<SmallEnum>().IsProperSubsetOf(new[] { default(SmallEnum) }), Is.True);
            Assert.That(EnumSet.Of<SmallEnum>().IsProperSubsetOf(Array.Empty<SmallEnum>()), Is.False);

            var large = EnumSet.Of(E00, E64);
            foreach (var input in WrapInputs(E00, E64, (LargeEnum)(-1)))
                Assert.That(large.IsProperSubsetOf(input), Is.True);
            foreach (var input in WrapInputs(E00, (LargeEnum)(-1)))
                Assert.That(large.IsProperSubsetOf(input), Is.False);
            foreach (var input in WrapInputs(E00, E00, E64, E64))
                Assert.That(large.IsProperSubsetOf(input), Is.False);
            foreach (var input in WrapInputs(E00, E64, E69))
                Assert.That(large.IsProperSubsetOf(input), Is.True);
            Assert.That(EnumSet.Of<LargeEnum>().IsProperSubsetOf(new[] { (LargeEnum)(-1) }), Is.True);
            Assert.That(EnumSet.Of<LargeEnum>().IsProperSubsetOf(Array.Empty<LargeEnum>()), Is.False);
        }

        [Test]
        public void BulkOperations_WithPreAllocatedArray_ZeroHeapAllocations_Small()
        {
            var set = EnumSet.Of(A, B);
            var other = new[] { B, C };
            var same = new[] { A, B };
            var sub = new[] { A };
            var super = new[] { A, B, C };

            // Warm up all paths before measuring allocations
            set.UnionWith(other);
            set.ExceptWith(other);
            set.IntersectWith(same);
            set.SymmetricExceptWith(other);
            _ = set.Overlaps(other);
            _ = set.SetEquals(same);
            _ = set.IsSubsetOf(super);
            _ = set.IsProperSubsetOf(super);
            _ = set.IsSupersetOf(sub);
            _ = set.IsProperSupersetOf(sub);

            set.Clear();
            set.Add(A);
            set.Add(B);

            var before = GC.GetAllocatedBytesForCurrentThread();
            set.UnionWith(other);
            set.ExceptWith(sub);
            set.IntersectWith(super);
            set.SymmetricExceptWith(other);
            _ = set.Overlaps(other);
            _ = set.SetEquals(same);
            _ = set.IsSubsetOf(super);
            _ = set.IsProperSubsetOf(super);
            _ = set.IsSupersetOf(sub);
            _ = set.IsProperSupersetOf(sub);
            var after = GC.GetAllocatedBytesForCurrentThread();

            Assert.That(after - before, Is.EqualTo(0));
        }

        [Test]
        public void BulkOperations_WithPreAllocatedArray_ZeroHeapAllocations_Large()
        {
            var set = EnumSet.Of(E00, E64);
            var other = new[] { E64, E69 };
            var same = new[] { E00, E64 };
            var sub = new[] { E00 };
            var super = new[] { E00, E64, E69 };

            // Warm up all paths before measuring allocations
            set.UnionWith(other);
            set.ExceptWith(other);
            set.IntersectWith(same);
            set.SymmetricExceptWith(other);
            _ = set.Overlaps(other);
            _ = set.SetEquals(same);
            _ = set.IsSubsetOf(super);
            _ = set.IsProperSubsetOf(super);
            _ = set.IsSupersetOf(sub);
            _ = set.IsProperSupersetOf(sub);

            set.Clear();
            set.Add(E00);
            set.Add(E64);

            var before = GC.GetAllocatedBytesForCurrentThread();
            set.UnionWith(other);
            set.ExceptWith(sub);
            set.IntersectWith(super);
            set.SymmetricExceptWith(other);
            _ = set.Overlaps(other);
            _ = set.SetEquals(same);
            _ = set.IsSubsetOf(super);
            _ = set.IsProperSubsetOf(super);
            _ = set.IsSupersetOf(sub);
            _ = set.IsProperSupersetOf(sub);
            var after = GC.GetAllocatedBytesForCurrentThread();

            Assert.That(after - before, Is.EqualTo(0));
        }
    }

    public enum SmallEnum
    {
        A = 9999,
        B = 1,
        C,
        D = 1
    }

    public enum LargeEnum
    {
        E00,
        E01,
        E02,
        E03,
        E04,
        E05,
        E06,
        E07,
        E08,
        E09,
        E10,
        E11,
        E12,
        E13,
        E14,
        E15,
        E16,
        E17,
        E18,
        E19,
        E20,
        E21,
        E22,
        E23,
        E24,
        E25,
        E26,
        E27,
        E28,
        E29,
        E30,
        E31,
        E32,
        E33,
        E34,
        E35,
        E36,
        E37,
        E38,
        E39,
        E40,
        E41,
        E42,
        E43,
        E44,
        E45,
        E46,
        E47,
        E48,
        E49,
        E50,
        E51,
        E52,
        E53,
        E54,
        E55,
        E56,
        E57,
        E58,
        E59,
        E60,
        E61,
        E62,
        E63,
        E64,
        E65,
        E66,
        E67,
        E68,
        E69
    }

    [TestFixture]
    public class GivenEdgeCaseEnums
    {
        [Test]
        public void WhenEmptyEnumSetCreated_ThenEmptyAndCountIsZero()
        {
            var a = EnumSet.Of<EmptyEnum>();
            var b = new EnumSet<EmptyEnum>();
            EnumSet<EmptyEnum> c = [];

            Assert.That(a, Is.Empty);
            Assert.That(a.Count, Is.EqualTo(0));
            Assert.That(b, Is.Empty);
            Assert.That(c, Is.Empty);
        }

        [Test]
        public void WhenEmptyEnumSetOperatedOn_ThenBehavesCorrectly()
        {
            var a = EnumSet.Of<EmptyEnum>();
            var b = EnumSet.Of<EmptyEnum>();
            var invalid = (EmptyEnum)0;

            Assert.That(a.Contains(invalid), Is.False);
            Assert.That(a.Remove(invalid), Is.False);
            Assert.That(() => a.Add(invalid), Throws.TypeOf<ArgumentOutOfRangeException>());

            Assert.That(a.SetEquals(b), Is.True);
            Assert.That(a.IsSubsetOf(b), Is.True);
            Assert.That(a.IsSupersetOf(b), Is.True);
            Assert.That(a.IsProperSubsetOf(b), Is.False);
            Assert.That(a.IsProperSupersetOf(b), Is.False);
            Assert.That(a.Overlaps(b), Is.False);

            a.UnionWith(b);
            a.IntersectWith(b);
            a.ExceptWith(b);
            a.SymmetricExceptWith(b);
            a.Clear();
            Assert.That(a, Is.Empty);

            var array = Array.Empty<EmptyEnum>();
            Assert.DoesNotThrow(() => a.CopyTo(array, 0));
            Assert.That(a.ToList(), Is.Empty);
        }

        [Test]
        public void WhenExact64EnumUsed_ThenAll64BitsWorkCorrectly()
        {
            var allValues = Enum.GetValues<Exact64Enum>();
            Assert.That(allValues.Length, Is.EqualTo(64));

            var set = EnumSet.Of(allValues);
            Assert.That(set.Count, Is.EqualTo(64));
            Assert.That(set.Contains(Exact64Enum.V00), Is.True);
            Assert.That(set.Contains(Exact64Enum.V63), Is.True);
            Assert.That(set.ToList(), Is.EquivalentTo(allValues));

            var invalid = (Exact64Enum)64;
            Assert.That(set.Contains(invalid), Is.False);
            Assert.That(set.Remove(invalid), Is.False);
            Assert.That(() => set.Add(invalid), Throws.TypeOf<ArgumentOutOfRangeException>());

            Assert.That(set.Remove(Exact64Enum.V63), Is.True);
            Assert.That(set.Count, Is.EqualTo(63));
            Assert.That(set.Contains(Exact64Enum.V63), Is.False);
        }

        [Test]
        public void WhenExact64EnumSetOperationsPerformed_ThenBit63HandledCorrectly()
        {
            var a = EnumSet.Of(Exact64Enum.V00, Exact64Enum.V63);
            var b = EnumSet.Of(Exact64Enum.V63);

            Assert.That(b.IsProperSubsetOf(a), Is.True);
            Assert.That(a.IsProperSupersetOf(b), Is.True);
            Assert.That(a.Overlaps(b), Is.True);

            var union = EnumSet.Of(Exact64Enum.V00);
            union.UnionWith(b);
            Assert.That(union.SetEquals(a), Is.True);

            var intersect = EnumSet.Of(a);
            intersect.IntersectWith(b);
            Assert.That(intersect.SetEquals(b), Is.True);

            var except = EnumSet.Of(a);
            except.ExceptWith(b);
            Assert.That(except.SetEquals(EnumSet.Of(Exact64Enum.V00)), Is.True);

            var symExcept = EnumSet.Of(a);
            symExcept.SymmetricExceptWith(b);
            Assert.That(symExcept.SetEquals(EnumSet.Of(Exact64Enum.V00)), Is.True);
        }

        [Test]
        public void WhenEnumHasOver64DeclaredMembersWithAliasesDeduplicatingToAtMost64_ThenWorksCorrectly()
        {
            var declared = Enum.GetValues<AliasedOver64Enum>();
            Assert.That(declared.Length, Is.EqualTo(70));

            var full = EnumSet.Of(declared);
            Assert.That(full.Count, Is.EqualTo(60));
            Assert.That(full.ToList(), Has.Count.EqualTo(60));

            var set = EnumSet.Of(AliasedOver64Enum.M00, AliasedOver64Enum.Alias00);
            Assert.That(set.Count, Is.EqualTo(1));
            Assert.That(set.Contains(AliasedOver64Enum.M00), Is.True);
            Assert.That(set.Contains(AliasedOver64Enum.Alias00), Is.True);
            Assert.That(set.SetEquals(EnumSet.Of(AliasedOver64Enum.Alias00)), Is.True);

            Assert.That(set.Remove(AliasedOver64Enum.Alias00), Is.True);
            Assert.That(set, Is.Empty);
        }
    }

    [TestFixture]
    public class GivenJavaFactoryMethods
    {
        [Test]
        public void WhenNoneOfCalled_Small_ThenEmpty()
        {
            var set = EnumSet.NoneOf<SmallEnum>();
            Assert.That(set, Is.Empty);
            Assert.That(set.Count, Is.EqualTo(0));
            Assert.That(set.Contains(A), Is.False);
            Assert.That(set.Contains(B), Is.False);
            Assert.That(set.Contains(C), Is.False);
            Assert.That(set.Contains(D), Is.False);
            Assert.That(set.SetEquals(EnumSet.Of<SmallEnum>()), Is.True);
            Assert.That(set.ToList(), Is.Empty);
        }

        [Test]
        public void WhenNoneOfCalled_Large_ThenEmpty()
        {
            var set = EnumSet.NoneOf<LargeEnum>();
            Assert.That(set, Is.Empty);
            Assert.That(set.Count, Is.EqualTo(0));
            Assert.That(set.Contains(E00), Is.False);
            Assert.That(set.Contains(E63), Is.False);
            Assert.That(set.Contains(E64), Is.False);
            Assert.That(set.Contains(E69), Is.False);
            Assert.That(set.SetEquals(EnumSet.Of<LargeEnum>()), Is.True);
            Assert.That(set.ToList(), Is.Empty);
        }

        [Test]
        public void WhenNoneOfCalled_VeryLarge_ThenEmpty()
        {
            var set = EnumSet.NoneOf<VeryLargeEnum>();
            Assert.That(set, Is.Empty);
            Assert.That(set.Count, Is.EqualTo(0));
            Assert.That(set.ToList(), Is.Empty);
        }

        [Test]
        public void WhenNoneOfCalled_EmptyEnum_ThenEmpty()
        {
            var set = EnumSet.NoneOf<EmptyEnum>();
            Assert.That(set, Is.Empty);
            Assert.That(set.Count, Is.EqualTo(0));
            Assert.That(set.ToList(), Is.Empty);
        }

        [Test]
        public void WhenNoneOfMutated_ThenReturnsFreshMutableInstance()
        {
            var first = EnumSet.NoneOf<SmallEnum>();
            var second = EnumSet.NoneOf<SmallEnum>();
            first.Add(A);
            Assert.That(first, Contains.Item(A));
            Assert.That(second, Is.Empty);
        }

        [Test]
        public void WhenAllOfCalled_SmallWithAliases_ThenContainsAllDistinctValues()
        {
            var set = EnumSet.AllOf<SmallEnum>();
            Assert.That(set.Count, Is.EqualTo(3));
            Assert.That(set.Contains(A), Is.True);
            Assert.That(set.Contains(B), Is.True);
            Assert.That(set.Contains(C), Is.True);
            Assert.That(set.Contains(D), Is.True);
            Assert.That(set.SetEquals(EnumSet.Of(A, B, C)), Is.True);
            Assert.That(set.SetEquals(Enum.GetValues<SmallEnum>()), Is.True);
            Assert.That(set.ToList(), Is.EquivalentTo(new[] { A, B, C }));
        }

        [Test]
        public void WhenAllOfCalled_Exact64_ThenContainsAll64Values()
        {
            var allValues = Enum.GetValues<Exact64Enum>();
            var set = EnumSet.AllOf<Exact64Enum>();

            Assert.That(set.Count, Is.EqualTo(64));
            foreach (var v in allValues)
                Assert.That(set.Contains(v), Is.True);
            Assert.That(set.SetEquals(EnumSet.Of(allValues)), Is.True);
            Assert.That(set.ToList(), Is.EquivalentTo(allValues));
        }

        [Test]
        public void WhenAllOfCalled_AliasedOver64_ThenContainsAllDistinctValues()
        {
            var declared = Enum.GetValues<AliasedOver64Enum>();
            var set = EnumSet.AllOf<AliasedOver64Enum>();

            Assert.That(set.Count, Is.EqualTo(60));
            foreach (var v in declared)
                Assert.That(set.Contains(v), Is.True);
            Assert.That(set.SetEquals(EnumSet.Of(declared)), Is.True);
            Assert.That(set.ToList(), Has.Count.EqualTo(60));
        }

        [Test]
        public void WhenAllOfCalled_Large_ThenContainsAllValuesAcrossBuckets()
        {
            var allValues = Enum.GetValues<LargeEnum>();
            var set = EnumSet.AllOf<LargeEnum>();

            Assert.That(set.Count, Is.EqualTo(allValues.Length));
            foreach (var v in allValues)
                Assert.That(set.Contains(v), Is.True);
            Assert.That(set.SetEquals(EnumSet.Of(allValues)), Is.True);
            Assert.That(set.ToList(), Is.EquivalentTo(allValues));
        }

        [Test]
        public void WhenAllOfCalled_VeryLarge_ThenContainsAllValuesAcrossThreeBuckets()
        {
            var allValues = Enum.GetValues<VeryLargeEnum>();
            var set = EnumSet.AllOf<VeryLargeEnum>();

            Assert.That(set.Count, Is.EqualTo(allValues.Length));
            foreach (var v in allValues)
                Assert.That(set.Contains(v), Is.True);
            Assert.That(set.SetEquals(EnumSet.Of(allValues)), Is.True);
            Assert.That(set.ToList(), Is.EquivalentTo(allValues));
        }

        [Test]
        public void WhenAllOfCalled_EmptyEnum_ThenEmpty()
        {
            var set = EnumSet.AllOf<EmptyEnum>();
            Assert.That(set, Is.Empty);
            Assert.That(set.Count, Is.EqualTo(0));
            Assert.That(set.SetEquals(EnumSet.NoneOf<EmptyEnum>()), Is.True);
            Assert.That(set.ToList(), Is.Empty);
        }

        [Test]
        public void WhenComplementOfNull_ThenThrowsArgumentNullException()
        {
            Assert.That(() => EnumSet.ComplementOf((EnumSet<SmallEnum>)null!), Throws.ArgumentNullException);
            Assert.That(() => EnumSet.ComplementOf((EnumSet<LargeEnum>)null!), Throws.ArgumentNullException);
            Assert.That(() => EnumSet.ComplementOf((EnumSet<EmptyEnum>)null!), Throws.ArgumentNullException);
            Assert.That(() => EnumSet.ComplementOf((ReadOnlyEnumSet<SmallEnum>)null!), Throws.ArgumentNullException);
            Assert.That(() => EnumSet.ComplementOf((ReadOnlyEnumSet<LargeEnum>)null!), Throws.ArgumentNullException);
            Assert.That(() => EnumSet.ComplementOf((ReadOnlyEnumSet<EmptyEnum>)null!), Throws.ArgumentNullException);
        }

        [Test]
        public void WhenComplementOfEmpty_ThenEqualsAllOf()
        {
            Assert.That(EnumSet.ComplementOf(EnumSet.NoneOf<SmallEnum>()).SetEquals(EnumSet.AllOf<SmallEnum>()), Is.True);
            Assert.That(EnumSet.ComplementOf(EnumSet.NoneOf<Exact64Enum>()).SetEquals(EnumSet.AllOf<Exact64Enum>()), Is.True);
            Assert.That(EnumSet.ComplementOf(EnumSet.NoneOf<LargeEnum>()).SetEquals(EnumSet.AllOf<LargeEnum>()), Is.True);
            Assert.That(EnumSet.ComplementOf(EnumSet.NoneOf<VeryLargeEnum>()).SetEquals(EnumSet.AllOf<VeryLargeEnum>()), Is.True);
            Assert.That(EnumSet.ComplementOf(EnumSet.NoneOf<EmptyEnum>()).SetEquals(EnumSet.AllOf<EmptyEnum>()), Is.True);
        }

        [Test]
        public void WhenComplementOfAllOf_ThenEmpty()
        {
            Assert.That(EnumSet.ComplementOf(EnumSet.AllOf<SmallEnum>()), Is.Empty);
            Assert.That(EnumSet.ComplementOf(EnumSet.AllOf<Exact64Enum>()), Is.Empty);
            Assert.That(EnumSet.ComplementOf(EnumSet.AllOf<LargeEnum>()), Is.Empty);
            Assert.That(EnumSet.ComplementOf(EnumSet.AllOf<VeryLargeEnum>()), Is.Empty);
            Assert.That(EnumSet.ComplementOf(EnumSet.AllOf<EmptyEnum>()), Is.Empty);
        }

        [Test]
        public void WhenComplementOfPartialSet_Small_ThenContainsRemainingValues()
        {
            var original = EnumSet.Of(D);
            var complement = EnumSet.ComplementOf(original);

            Assert.That(complement.Count, Is.EqualTo(2));
            Assert.That(complement.Contains(A), Is.True);
            Assert.That(complement.Contains(C), Is.True);
            Assert.That(complement.Contains(B), Is.False);
            Assert.That(complement.Contains(D), Is.False);
            Assert.That(complement.SetEquals(EnumSet.Of(A, C)), Is.True);
            Assert.That(complement.ToList(), Is.EquivalentTo(new[] { A, C }));
        }

        [Test]
        public void WhenComplementOfPartialSet_Exact64_ThenContainsRemainingValues()
        {
            var excluded = new[] { Exact64Enum.V00, Exact64Enum.V31, Exact64Enum.V63 };
            var original = EnumSet.Of(excluded);
            var complement = EnumSet.ComplementOf(original);
            var expected = Enum.GetValues<Exact64Enum>().Except(excluded).ToArray();

            Assert.That(complement.Count, Is.EqualTo(61));
            Assert.That(complement.SetEquals(expected), Is.True);
            Assert.That(complement.ToList(), Is.EquivalentTo(expected));
        }

        [Test]
        public void WhenComplementOfPartialSet_Large_ThenContainsRemainingValues()
        {
            var excluded = new[] { E00, E63, E64, E69 };
            var original = EnumSet.Of(excluded);
            var complement = EnumSet.ComplementOf(original);
            var expected = Enum.GetValues<LargeEnum>().Except(excluded).ToArray();

            Assert.That(complement.Count, Is.EqualTo(expected.Length));
            Assert.That(complement.Contains(E00), Is.False);
            Assert.That(complement.Contains(E63), Is.False);
            Assert.That(complement.Contains(E64), Is.False);
            Assert.That(complement.Contains(E69), Is.False);
            Assert.That(complement.Contains(E01), Is.True);
            Assert.That(complement.Contains(E68), Is.True);
            Assert.That(complement.SetEquals(expected), Is.True);
            Assert.That(complement.ToList(), Is.EquivalentTo(expected));
        }

        [Test]
        public void WhenComplementOfPartialSet_VeryLarge_ThenContainsRemainingValues()
        {
            var excluded = new[]
            {
                VeryLargeEnum.L000,
                VeryLargeEnum.L063,
                VeryLargeEnum.L064,
                VeryLargeEnum.L127,
                VeryLargeEnum.L128,
                VeryLargeEnum.L135
            };
            var original = EnumSet.Of(excluded);
            var complement = EnumSet.ComplementOf(original);
            var expected = Enum.GetValues<VeryLargeEnum>().Except(excluded).ToArray();

            Assert.That(complement.Count, Is.EqualTo(expected.Length));
            Assert.That(complement.SetEquals(expected), Is.True);
            Assert.That(complement.ToList(), Is.EquivalentTo(expected));
        }

        [Test]
        public void WhenDoubleComplementApplied_ThenEqualsOriginalSet()
        {
            var small = EnumSet.Of(A, C);
            Assert.That(EnumSet.ComplementOf(EnumSet.ComplementOf(small)).SetEquals(small), Is.True);

            var exact64 = EnumSet.Of(Exact64Enum.V00, Exact64Enum.V32, Exact64Enum.V63);
            Assert.That(EnumSet.ComplementOf(EnumSet.ComplementOf(exact64)).SetEquals(exact64), Is.True);

            var large = EnumSet.Of(E00, E11, E63, E64, E69);
            Assert.That(EnumSet.ComplementOf(EnumSet.ComplementOf(large)).SetEquals(large), Is.True);

            var veryLarge = EnumSet.Of(VeryLargeEnum.L000, VeryLargeEnum.L070, VeryLargeEnum.L135);
            Assert.That(EnumSet.ComplementOf(EnumSet.ComplementOf(veryLarge)).SetEquals(veryLarge), Is.True);

            var empty = EnumSet.NoneOf<EmptyEnum>();
            Assert.That(EnumSet.ComplementOf(EnumSet.ComplementOf(empty)).SetEquals(empty), Is.True);
        }

        [Test]
        public void WhenComplementOfCalled_ThenOriginalSetIsNotMutated()
        {
            var smallOriginal = EnumSet.Of(A, B);
            var smallComplement = EnumSet.ComplementOf(smallOriginal);
            Assert.That(smallOriginal.SetEquals(EnumSet.Of(A, B)), Is.True);
            smallComplement.Add(A);
            Assert.That(smallOriginal.SetEquals(EnumSet.Of(A, B)), Is.True);

            var largeOriginal = EnumSet.Of(E00, E68);
            var largeComplement = EnumSet.ComplementOf(largeOriginal);
            Assert.That(largeOriginal.SetEquals(EnumSet.Of(E00, E68)), Is.True);
            largeComplement.Add(E00);
            Assert.That(largeOriginal.SetEquals(EnumSet.Of(E00, E68)), Is.True);
        }

        [Test]
        public void WhenRangeCalledWithSingleElement_ThenContainsOnlyThatElement()
        {
            var small = EnumSet.Range(B, B);
            Assert.That(small.Count, Is.EqualTo(1));
            Assert.That(small.SetEquals(EnumSet.Of(B)), Is.True);
            Assert.That(small.ToList(), Is.EqualTo(new[] { B }));

            var exact64First = EnumSet.Range(Exact64Enum.V00, Exact64Enum.V00);
            Assert.That(exact64First.SetEquals(EnumSet.Of(Exact64Enum.V00)), Is.True);

            var exact64Last = EnumSet.Range(Exact64Enum.V63, Exact64Enum.V63);
            Assert.That(exact64Last.SetEquals(EnumSet.Of(Exact64Enum.V63)), Is.True);

            var large = EnumSet.Range(E64, E64);
            Assert.That(large.Count, Is.EqualTo(1));
            Assert.That(large.SetEquals(EnumSet.Of(E64)), Is.True);

            var veryLarge = EnumSet.Range(VeryLargeEnum.L135, VeryLargeEnum.L135);
            Assert.That(veryLarge.Count, Is.EqualTo(1));
            Assert.That(veryLarge.SetEquals(EnumSet.Of(VeryLargeEnum.L135)), Is.True);
        }

        [Test]
        public void WhenRangeCalledWithAliasEndpoints_ThenProducesSingleElementSet()
        {
            var forward = EnumSet.Range(B, D);
            var reverse = EnumSet.Range(D, B);

            Assert.That(forward.Count, Is.EqualTo(1));
            Assert.That(forward.Contains(B), Is.True);
            Assert.That(forward.Contains(D), Is.True);
            Assert.That(forward.SetEquals(EnumSet.Of(B)), Is.True);
            Assert.That(reverse.SetEquals(forward), Is.True);

            var aliasedOver64 = EnumSet.Range(AliasedOver64Enum.M00, AliasedOver64Enum.Alias00);
            Assert.That(aliasedOver64.Count, Is.EqualTo(1));
            Assert.That(aliasedOver64.SetEquals(EnumSet.Of(AliasedOver64Enum.M00)), Is.True);

            var withAliasStart = EnumSet.Range(D, A);
            Assert.That(withAliasStart.SetEquals(EnumSet.Of(B, C, A)), Is.True);
        }

        [Test]
        public void WhenRangeCalledForFullWidth_ThenMatchesAllOf()
        {
            Assert.That(EnumSet.Range(B, A).SetEquals(EnumSet.AllOf<SmallEnum>()), Is.True);
            Assert.That(EnumSet.Range(Exact64Enum.V00, Exact64Enum.V63).SetEquals(EnumSet.AllOf<Exact64Enum>()), Is.True);
            Assert.That(EnumSet.Range(E00, E69).SetEquals(EnumSet.AllOf<LargeEnum>()), Is.True);
            Assert.That(EnumSet.Range(VeryLargeEnum.L000, VeryLargeEnum.L135).SetEquals(EnumSet.AllOf<VeryLargeEnum>()), Is.True);
        }

        [Test]
        public void WhenRangeCalledOnSparseEnum_ThenIncludesOnlyDefinedValuesInRange()
        {
            var bc = EnumSet.Range(B, C);
            Assert.That(bc.Count, Is.EqualTo(2));
            Assert.That(bc.ToList(), Is.EqualTo(new[] { B, C }));

            var ca = EnumSet.Range(C, A);
            Assert.That(ca.Count, Is.EqualTo(2));
            Assert.That(ca.ToList(), Is.EqualTo(new[] { C, A }));

            var ba = EnumSet.Range(B, A);
            Assert.That(ba.Count, Is.EqualTo(3));
            Assert.That(ba.ToList(), Is.EqualTo(new[] { B, C, A }));
        }

        [Test]
        public void WhenRangeCalledOnNegativeSignedEnum_ThenIncludesValuesInAscendingNumericalOrder()
        {
            var all = EnumSet.Range(SignedEnum.NegTwo, SignedEnum.PosTwo);
            Assert.That(all.Count, Is.EqualTo(5));
            Assert.That(all.ToList(), Is.EqualTo(new[]
            {
                SignedEnum.NegTwo,
                SignedEnum.NegOne,
                SignedEnum.Zero,
                SignedEnum.PosOne,
                SignedEnum.PosTwo
            }));

            var acrossZero = EnumSet.Range(SignedEnum.NegOne, SignedEnum.PosOne);
            Assert.That(acrossZero.Count, Is.EqualTo(3));
            Assert.That(acrossZero.ToList(), Is.EqualTo(new[]
            {
                SignedEnum.NegOne,
                SignedEnum.Zero,
                SignedEnum.PosOne
            }));

            var negativesOnly = EnumSet.Range(SignedEnum.NegTwo, SignedEnum.NegOne);
            Assert.That(negativesOnly.Count, Is.EqualTo(2));
            Assert.That(negativesOnly.ToList(), Is.EqualTo(new[]
            {
                SignedEnum.NegTwo,
                SignedEnum.NegOne
            }));
        }

        [Test]
        public void WhenRangeCalledOnVeryLargeEnum_WithinSingleBucket_ThenMatchesExpectedSlice()
        {
            var allValues = Enum.GetValues<VeryLargeEnum>();

            var partialBucket0 = EnumSet.Range(VeryLargeEnum.L005, VeryLargeEnum.L020);
            Assert.That(partialBucket0.ToList(), Is.EqualTo(allValues[5..21]));

            var fullBucket1 = EnumSet.Range(VeryLargeEnum.L064, VeryLargeEnum.L127);
            Assert.That(fullBucket1.Count, Is.EqualTo(64));
            Assert.That(fullBucket1.ToList(), Is.EqualTo(allValues[64..128]));

            var lastBucket = EnumSet.Range(VeryLargeEnum.L128, VeryLargeEnum.L135);
            Assert.That(lastBucket.Count, Is.EqualTo(8));
            Assert.That(lastBucket.ToList(), Is.EqualTo(allValues[128..136]));
        }

        [Test]
        public void WhenRangeCalledOnVeryLargeEnum_AcrossTwoBuckets_ThenMatchesExpectedSlice()
        {
            var allValues = Enum.GetValues<VeryLargeEnum>();

            var across0And1 = EnumSet.Range(VeryLargeEnum.L060, VeryLargeEnum.L070);
            Assert.That(across0And1.ToList(), Is.EqualTo(allValues[60..71]));

            var boundaryOnly = EnumSet.Range(VeryLargeEnum.L063, VeryLargeEnum.L064);
            Assert.That(boundaryOnly.ToList(), Is.EqualTo(allValues[63..65]));

            var endingAtBucketBoundary = EnumSet.Range(VeryLargeEnum.L000, VeryLargeEnum.L127);
            Assert.That(endingAtBucketBoundary.Count, Is.EqualTo(128));
            Assert.That(endingAtBucketBoundary.ToList(), Is.EqualTo(allValues[0..128]));

            var startingAtBucketBoundary = EnumSet.Range(VeryLargeEnum.L064, VeryLargeEnum.L128);
            Assert.That(startingAtBucketBoundary.Count, Is.EqualTo(65));
            Assert.That(startingAtBucketBoundary.ToList(), Is.EqualTo(allValues[64..129]));
        }

        [Test]
        public void WhenRangeCalledOnVeryLargeEnum_AcrossThreeBuckets_ThenMatchesExpectedSlice()
        {
            var allValues = Enum.GetValues<VeryLargeEnum>();

            var acrossThree = EnumSet.Range(VeryLargeEnum.L010, VeryLargeEnum.L132);
            Assert.That(acrossThree.Count, Is.EqualTo(123));
            Assert.That(acrossThree.ToList(), Is.EqualTo(allValues[10..133]));
        }

        [Test]
        public void WhenRangeCalledWithUndefinedOrInvertedEndpoints_ThenThrowsArgumentOutOfRangeException()
        {
            var exUndefinedFrom = Assert.Throws<ArgumentOutOfRangeException>(() => EnumSet.Range((SmallEnum)42, A));
            Assert.That(exUndefinedFrom!.ParamName, Is.EqualTo("from"));

            var exUndefinedTo = Assert.Throws<ArgumentOutOfRangeException>(() => EnumSet.Range(B, (SmallEnum)42));
            Assert.That(exUndefinedTo!.ParamName, Is.EqualTo("to"));

            var exInvertedSmall = Assert.Throws<ArgumentOutOfRangeException>(() => EnumSet.Range(A, B));
            Assert.That(exInvertedSmall!.ParamName, Is.EqualTo("from"));

            var exInvertedSigned = Assert.Throws<ArgumentOutOfRangeException>(() => EnumSet.Range(SignedEnum.PosOne, SignedEnum.NegOne));
            Assert.That(exInvertedSigned!.ParamName, Is.EqualTo("from"));

            var exUndefinedLargeFrom = Assert.Throws<ArgumentOutOfRangeException>(() => EnumSet.Range((LargeEnum)(-1), E69));
            Assert.That(exUndefinedLargeFrom!.ParamName, Is.EqualTo("from"));

            var exUndefinedLargeTo = Assert.Throws<ArgumentOutOfRangeException>(() => EnumSet.Range(E00, (LargeEnum)999));
            Assert.That(exUndefinedLargeTo!.ParamName, Is.EqualTo("to"));

            var exInvertedLarge = Assert.Throws<ArgumentOutOfRangeException>(() => EnumSet.Range(E64, E63));
            Assert.That(exInvertedLarge!.ParamName, Is.EqualTo("from"));

            var exEmptyEnum = Assert.Throws<ArgumentOutOfRangeException>(() => EnumSet.Range((EmptyEnum)0, (EmptyEnum)0));
            Assert.That(exEmptyEnum!.ParamName, Is.EqualTo("from"));
        }
    }

    [TestFixture]
    public class IsEmptyProperty
    {
        [Test]
        public void SmallEnum_EmptyPopulatedRemovedAndCleared()
        {
            var set = new EnumSet<SmallEnum>();
            Assert.That(set.IsEmpty, Is.True);
            Assert.That(EnumSet.NoneOf<SmallEnum>().IsEmpty, Is.True);
            Assert.That(EnumSet.AllOf<SmallEnum>().IsEmpty, Is.False);

            set.Add(A);
            Assert.That(set.IsEmpty, Is.False);

            set.Add(B);
            Assert.That(set.IsEmpty, Is.False);

            set.Remove(A);
            Assert.That(set.IsEmpty, Is.False);

            set.Remove(B);
            Assert.That(set.IsEmpty, Is.True);

            set.Add(C);
            Assert.That(set.IsEmpty, Is.False);

            set.Clear();
            Assert.That(set.IsEmpty, Is.True);
        }

        [Test]
        public void LargeEnum_EmptyFirstBucketLaterBucketRemovedAndCleared()
        {
            var set = new EnumSet<LargeEnum>();
            Assert.That(set.IsEmpty, Is.True);
            Assert.That(EnumSet.NoneOf<LargeEnum>().IsEmpty, Is.True);
            Assert.That(EnumSet.AllOf<LargeEnum>().IsEmpty, Is.False);

            // First bucket only (short-circuit path)
            set.Add(E00);
            Assert.That(set.IsEmpty, Is.False);

            set.Remove(E00);
            Assert.That(set.IsEmpty, Is.True);

            // Later bucket only (must scan past zero first bucket)
            set.Add(E69);
            Assert.That(set.IsEmpty, Is.False);

            set.Add(E00);
            Assert.That(set.IsEmpty, Is.False);

            set.Remove(E00);
            Assert.That(set.IsEmpty, Is.False);

            set.Remove(E69);
            Assert.That(set.IsEmpty, Is.True);

            set.Add(E64);
            Assert.That(set.IsEmpty, Is.False);

            set.Clear();
            Assert.That(set.IsEmpty, Is.True);
        }

        [Test]
        public void EmptyEnum_IsAlwaysEmpty()
        {
            Assert.That(new EnumSet<EmptyEnum>().IsEmpty, Is.True);
            Assert.That(EnumSet.NoneOf<EmptyEnum>().IsEmpty, Is.True);
            Assert.That(EnumSet.AllOf<EmptyEnum>().IsEmpty, Is.True);
        }
    }

    [TestFixture]
    public class EnumeratorVersionChecks
    {
        private const string ExpectedMessage = "Collection was modified; enumeration operation may not execute.";

        [Test]
        public void SmallEnum_MutatingDuringForeach_ThrowsInvalidOperationException()
        {
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(A, B), s => s.Add(C));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(A), s => s.Add(B));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(A, B), s => s.Remove(A));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(A, B), s => s.Clear());
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(A), s => s.UnionWith(EnumSet.Of(B)));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(A), s => s.UnionWith([B]));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(A, B), s => s.IntersectWith(EnumSet.Of(A)));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(A, B), s => s.IntersectWith([A]));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(A, B), s => s.ExceptWith(EnumSet.Of(A)));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(A, B), s => s.ExceptWith([A]));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(A, B), s => s.ExceptWith(s));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(A, B), s => s.SymmetricExceptWith(EnumSet.Of(C)));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(A, B), s => s.SymmetricExceptWith([C]));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(A, B), s => s.SymmetricExceptWith(s));
        }

        [Test]
        public void LargeEnum_MutatingDuringForeach_ThrowsInvalidOperationException()
        {
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(E00, E64), s => s.Add(E69));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(E64), s => s.Add(E00));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(E00, E64), s => s.Remove(E00));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(E00, E64), s => s.Clear());
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(E00), s => s.UnionWith(EnumSet.Of(E64)));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(E00), s => s.UnionWith([E64]));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(E00, E64), s => s.IntersectWith(EnumSet.Of(E00)));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(E00, E64), s => s.IntersectWith([E00]));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(E00, E64), s => s.ExceptWith(EnumSet.Of(E00)));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(E00, E64), s => s.ExceptWith([E00]));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(E00, E64), s => s.ExceptWith(s));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(E00, E64), s => s.SymmetricExceptWith(EnumSet.Of(E69)));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(E00, E64), s => s.SymmetricExceptWith([E69]));
            AssertMutatingDuringForeachThrows(() => EnumSet.Of(E00, E64), s => s.SymmetricExceptWith(s));
        }

        [Test]
        public void EmptySet_MutatedBeforeMoveNext_ThrowsInvalidOperationException()
        {
            var small = new EnumSet<SmallEnum>();
            var smallEnum = small.GetEnumerator();
            small.Add(A);
            var smallEx = Assert.Throws<InvalidOperationException>(() => smallEnum.MoveNext());
            Assert.That(smallEx!.Message, Is.EqualTo(ExpectedMessage));

            var smallClear = new EnumSet<SmallEnum>();
            var smallClearEnum = smallClear.GetEnumerator();
            smallClear.Clear();
            Assert.Throws<InvalidOperationException>(() => smallClearEnum.MoveNext());

            var large = new EnumSet<LargeEnum>();
            var largeEnum = large.GetEnumerator();
            large.Add(E64);
            var largeEx = Assert.Throws<InvalidOperationException>(() => largeEnum.MoveNext());
            Assert.That(largeEx!.Message, Is.EqualTo(ExpectedMessage));
        }

        [Test]
        public void Reset_ThrowsWhenModified_AndSucceedsWhenUnmodified()
        {
            var small = EnumSet.Of(A, B);
            var smallEnum = small.GetEnumerator();
            Assert.That(smallEnum.MoveNext(), Is.True);
            smallEnum.Reset();
            Assert.That(smallEnum.MoveNext(), Is.True);
            Assert.That(smallEnum.Current, Is.EqualTo(B));

            small.Add(C);
            var smallEx = Assert.Throws<InvalidOperationException>(() => smallEnum.Reset());
            Assert.That(smallEx!.Message, Is.EqualTo(ExpectedMessage));

            var large = EnumSet.Of(E00, E64);
            var largeEnum = large.GetEnumerator();
            Assert.That(largeEnum.MoveNext(), Is.True);
            largeEnum.Reset();
            Assert.That(largeEnum.MoveNext(), Is.True);
            Assert.That(largeEnum.Current, Is.EqualTo(E00));

            large.Remove(E64);
            var largeEx = Assert.Throws<InvalidOperationException>(() => largeEnum.Reset());
            Assert.That(largeEx!.Message, Is.EqualTo(ExpectedMessage));
        }

        [Test]
        public void NoOpMutations_DoNotThrowDuringEnumerationOrReset()
        {
            AssertNoOpDuringForeachAndReset(
                () => EnumSet.Of(A, B),
                [B, A],
                s =>
                {
                    Assert.That(s.Add(A), Is.False);
                    Assert.That(s.Remove(C), Is.False);
                    Assert.That(s.Remove((SmallEnum)999), Is.False);
                    s.UnionWith(s);
                    s.UnionWith(EnumSet.Of(A));
                    s.UnionWith([B]);
                    s.IntersectWith(s);
                    s.IntersectWith(EnumSet.Of(A, B, C));
                    s.IntersectWith([A, B, C]);
                    s.ExceptWith(EnumSet.Of(C));
                    s.ExceptWith([C, (SmallEnum)999]);
                    s.SymmetricExceptWith(EnumSet.NoneOf<SmallEnum>());
                    s.SymmetricExceptWith(Array.Empty<SmallEnum>());
                });

            AssertNoOpDuringForeachAndReset(
                () => EnumSet.Of(E00, E64),
                [E00, E64],
                s =>
                {
                    Assert.That(s.Add(E64), Is.False);
                    Assert.That(s.Remove(E69), Is.False);
                    Assert.That(s.Remove((LargeEnum)(-1)), Is.False);
                    s.UnionWith(s);
                    s.UnionWith(EnumSet.Of(E00));
                    s.UnionWith([E64]);
                    s.IntersectWith(s);
                    s.IntersectWith(EnumSet.Of(E00, E64, E69));
                    s.IntersectWith([E00, E64, E69]);
                    s.ExceptWith(EnumSet.Of(E69));
                    s.ExceptWith([E69, (LargeEnum)(-1)]);
                    s.SymmetricExceptWith(EnumSet.NoneOf<LargeEnum>());
                    s.SymmetricExceptWith(Array.Empty<LargeEnum>());
                });
        }

        [Test]
        public void DefaultEnumerator_MoveNextReturnsFalse_AndResetDoesNotThrow()
        {
            var small = default(EnumSet<SmallEnum>.Enumerator);
            Assert.That(small.MoveNext(), Is.False);
            Assert.DoesNotThrow(() => small.Reset());

            var large = default(EnumSet<LargeEnum>.Enumerator);
            Assert.That(large.MoveNext(), Is.False);
            Assert.DoesNotThrow(() => large.Reset());
        }

        private static void AssertMutatingDuringForeachThrows<T>(Func<EnumSet<T>> createSet, Action<EnumSet<T>> mutate)
            where T : struct, Enum
        {
            var set = createSet();
            var ex = Assert.Throws<InvalidOperationException>(() =>
            {
                foreach (var _ in set)
                    mutate(set);
            });
            Assert.That(ex!.Message, Is.EqualTo(ExpectedMessage));
        }

        private static void AssertNoOpDuringForeachAndReset<T>(Func<EnumSet<T>> createSet, T[] expected, Action<EnumSet<T>> noOp)
            where T : struct, Enum
        {
            var set = createSet();
            var visited = new List<T>();
            foreach (var item in set)
            {
                visited.Add(item);
                noOp(set);
            }
            Assert.That(visited, Is.EqualTo(expected));

            var enumerator = set.GetEnumerator();
            Assert.That(enumerator.MoveNext(), Is.True);
            noOp(set);
            Assert.DoesNotThrow(() => enumerator.Reset());
        }
    }

    [TestFixture]
    public class ToStringBehavior
    {
        private sealed record EnumSetRecord(string Name, EnumSet<SmallEnum> Tags);

        [Test]
        public void ToString_EmptySets_ReturnBracketLiteral()
        {
            var smallEmpty = EnumSet.NoneOf<SmallEnum>();
            var emptyEnum = EnumSet.NoneOf<EmptyEnum>();
            var largeEmpty = EnumSet.NoneOf<LargeEnum>();
            var veryLargeEmpty = EnumSet.NoneOf<VeryLargeEnum>();

            Assert.That(smallEmpty.ToString(), Is.EqualTo("[]"));
            Assert.That(emptyEnum.ToString(), Is.EqualTo("[]"));
            Assert.That(largeEmpty.ToString(), Is.EqualTo("[]"));
            Assert.That(veryLargeEmpty.ToString(), Is.EqualTo("[]"));

            Assert.That(ReferenceEquals(smallEmpty.ToString(), "[]"), Is.True);
            Assert.That(ReferenceEquals(largeEmpty.ToString(), "[]"), Is.True);
        }

        [Test]
        public void ToString_SmallAndSignedEnums_FormatsInAscendingNumericalOrderWithAliasDeduplication()
        {
            Assert.That(EnumSet.Of(A).ToString(), Is.EqualTo("[A]"));
            Assert.That(EnumSet.Of(A, C, B).ToString(), Is.EqualTo($"[{B}, C, A]"));
            Assert.That(EnumSet.Of(B, D).ToString(), Is.EqualTo($"[{B}]"));
            Assert.That(EnumSet.Of(A, D).ToString(), Is.EqualTo($"[{B}, A]"));
            Assert.That(
                EnumSet.Of(SignedEnum.PosTwo, SignedEnum.NegTwo, SignedEnum.Zero).ToString(),
                Is.EqualTo("[NegTwo, Zero, PosTwo]"));

            var set = EnumSet.Of(A, B);
            Assert.That(set.ToString(), Is.EqualTo($"[{B}, A]"));
            set.Add(C);
            Assert.That(set.ToString(), Is.EqualTo($"[{B}, C, A]"));
            set.Remove(B);
            Assert.That(set.ToString(), Is.EqualTo("[C, A]"));
            set.Clear();
            Assert.That(set.ToString(), Is.EqualTo("[]"));
        }

        [Test]
        public void ToString_LargeEnums_FormatsAcrossBucketsInAscendingOrder()
        {
            Assert.That(EnumSet.Of(E64).ToString(), Is.EqualTo("[E64]"));
            Assert.That(EnumSet.Of(E69, E00, E64, E03).ToString(), Is.EqualTo("[E00, E03, E64, E69]"));
            Assert.That(
                EnumSet.Of(VeryLargeEnum.L135, VeryLargeEnum.L000, VeryLargeEnum.L064).ToString(),
                Is.EqualTo("[L000, L064, L135]"));

            var large = EnumSet.Of(E69, E00);
            Assert.That(large.ToString(), Is.EqualTo("[E00, E69]"));
            large.Clear();
            Assert.That(large.ToString(), Is.EqualTo("[]"));
        }

        [Test]
        public void ToString_InRecord_FormatsReadableValue()
        {
            var record = new EnumSetRecord("sample", EnumSet.Of(A, B));
            Assert.That(record.ToString(), Is.EqualTo($"EnumSetRecord {{ Name = sample, Tags = [{B}, A] }}"));
        }
    }

    public enum SignedEnum
    {
        NegTwo = -2,
        NegOne = -1,
        Zero = 0,
        PosOne = 1,
        PosTwo = 2
    }

    public enum EmptyEnum
    {
    }

    public enum Exact64Enum
    {
        V00,
        V01,
        V02,
        V03,
        V04,
        V05,
        V06,
        V07,
        V08,
        V09,
        V10,
        V11,
        V12,
        V13,
        V14,
        V15,
        V16,
        V17,
        V18,
        V19,
        V20,
        V21,
        V22,
        V23,
        V24,
        V25,
        V26,
        V27,
        V28,
        V29,
        V30,
        V31,
        V32,
        V33,
        V34,
        V35,
        V36,
        V37,
        V38,
        V39,
        V40,
        V41,
        V42,
        V43,
        V44,
        V45,
        V46,
        V47,
        V48,
        V49,
        V50,
        V51,
        V52,
        V53,
        V54,
        V55,
        V56,
        V57,
        V58,
        V59,
        V60,
        V61,
        V62,
        V63
    }

    public enum AliasedOver64Enum
    {
        M00 = 0,
        M01 = 1,
        M02 = 2,
        M03 = 3,
        M04 = 4,
        M05 = 5,
        M06 = 6,
        M07 = 7,
        M08 = 8,
        M09 = 9,
        M10 = 10,
        M11 = 11,
        M12 = 12,
        M13 = 13,
        M14 = 14,
        M15 = 15,
        M16 = 16,
        M17 = 17,
        M18 = 18,
        M19 = 19,
        M20 = 20,
        M21 = 21,
        M22 = 22,
        M23 = 23,
        M24 = 24,
        M25 = 25,
        M26 = 26,
        M27 = 27,
        M28 = 28,
        M29 = 29,
        M30 = 30,
        M31 = 31,
        M32 = 32,
        M33 = 33,
        M34 = 34,
        M35 = 35,
        M36 = 36,
        M37 = 37,
        M38 = 38,
        M39 = 39,
        M40 = 40,
        M41 = 41,
        M42 = 42,
        M43 = 43,
        M44 = 44,
        M45 = 45,
        M46 = 46,
        M47 = 47,
        M48 = 48,
        M49 = 49,
        M50 = 50,
        M51 = 51,
        M52 = 52,
        M53 = 53,
        M54 = 54,
        M55 = 55,
        M56 = 56,
        M57 = 57,
        M58 = 58,
        M59 = 59,
        Alias00 = 0,
        Alias01 = 1,
        Alias02 = 2,
        Alias03 = 3,
        Alias04 = 4,
        Alias05 = 5,
        Alias06 = 6,
        Alias07 = 7,
        Alias08 = 8,
        Alias09 = 9
    }

    public enum VeryLargeEnum
    {
        L000,
        L001,
        L002,
        L003,
        L004,
        L005,
        L006,
        L007,
        L008,
        L009,
        L010,
        L011,
        L012,
        L013,
        L014,
        L015,
        L016,
        L017,
        L018,
        L019,
        L020,
        L021,
        L022,
        L023,
        L024,
        L025,
        L026,
        L027,
        L028,
        L029,
        L030,
        L031,
        L032,
        L033,
        L034,
        L035,
        L036,
        L037,
        L038,
        L039,
        L040,
        L041,
        L042,
        L043,
        L044,
        L045,
        L046,
        L047,
        L048,
        L049,
        L050,
        L051,
        L052,
        L053,
        L054,
        L055,
        L056,
        L057,
        L058,
        L059,
        L060,
        L061,
        L062,
        L063,
        L064,
        L065,
        L066,
        L067,
        L068,
        L069,
        L070,
        L071,
        L072,
        L073,
        L074,
        L075,
        L076,
        L077,
        L078,
        L079,
        L080,
        L081,
        L082,
        L083,
        L084,
        L085,
        L086,
        L087,
        L088,
        L089,
        L090,
        L091,
        L092,
        L093,
        L094,
        L095,
        L096,
        L097,
        L098,
        L099,
        L100,
        L101,
        L102,
        L103,
        L104,
        L105,
        L106,
        L107,
        L108,
        L109,
        L110,
        L111,
        L112,
        L113,
        L114,
        L115,
        L116,
        L117,
        L118,
        L119,
        L120,
        L121,
        L122,
        L123,
        L124,
        L125,
        L126,
        L127,
        L128,
        L129,
        L130,
        L131,
        L132,
        L133,
        L134,
        L135
    }
}
