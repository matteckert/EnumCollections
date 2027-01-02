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
public class EnumMapTests
{
    public enum NegativeEnum
    {
        MinusTen = -10,
        MinusOne = -1,
        Zero = 0,
        Five = 5
    }

    public enum WideSparseEnum
    {
        Low = 0,
        Mid = 1000,
        High = 1_000_000
    }

    public enum ULongEnum : ulong
    {
        Zero = 0UL,
        Mid = 1UL << 32,
        High = ulong.MaxValue - 1,
        Max = ulong.MaxValue
    }

    [TestFixture]
    public class CrudOperations
    {
        [Test]
        public void SmallEnum_CrudLifecycle()
        {
            var map = new EnumMap<SmallEnum, string>();
            Assert.That(map.Count, Is.EqualTo(0));
            Assert.That(map.IsReadOnly, Is.False);
            Assert.That(map.ContainsKey(A), Is.False);
            Assert.That(map.ContainsValue("alpha"), Is.False);
            Assert.That(map.TryGetValue(A, out var missing), Is.False);
            Assert.That(missing, Is.Null);

            map.Add(A, "alpha");
            Assert.That(map.Count, Is.EqualTo(1));
            Assert.That(map[A], Is.EqualTo("alpha"));
            Assert.That(map.ContainsKey(A), Is.True);
            Assert.That(map.ContainsValue("alpha"), Is.True);
            Assert.That(map.TryGetValue(A, out var found), Is.True);
            Assert.That(found, Is.EqualTo("alpha"));

            Assert.That(() => map.Add(A, "dup"), Throws.ArgumentException);
            Assert.That(map.TryAdd(A, "dup"), Is.False);
            Assert.That(map[A], Is.EqualTo("alpha"));

            Assert.That(map.TryAdd(C, "charlie"), Is.True);
            Assert.That(map.Count, Is.EqualTo(2));

            map[B] = "bravo";
            Assert.That(map.Count, Is.EqualTo(3));
            Assert.That(map[B], Is.EqualTo("bravo"));

            map[B] = "bravo2";
            Assert.That(map.Count, Is.EqualTo(3));
            Assert.That(map[B], Is.EqualTo("bravo2"));

            Assert.That(map.Remove(A), Is.True);
            Assert.That(map.Remove(A), Is.False);
            Assert.That(map.Count, Is.EqualTo(2));
            Assert.That(map.ContainsKey(A), Is.False);
            Assert.That(map.ContainsValue("alpha"), Is.False);

            Assert.That(map.Remove(C, out var removedValue), Is.True);
            Assert.That(removedValue, Is.EqualTo("charlie"));
            Assert.That(map.Remove(C, out var removedAgain), Is.False);
            Assert.That(removedAgain, Is.Null);
            Assert.That(map.Count, Is.EqualTo(1));

            map.Clear();
            Assert.That(map.Count, Is.EqualTo(0));
            Assert.That(map.ContainsKey(B), Is.False);
            Assert.That(map.ContainsValue("bravo2"), Is.False);
        }

        [Test]
        public void Exact64Enum_CrudAtBoundaryBits()
        {
            var map = new EnumMap<Exact64Enum, int>
            {
                [Exact64Enum.V00] = 0,
                [Exact64Enum.V31] = 31,
                [Exact64Enum.V63] = 63
            };

            Assert.That(map.Count, Is.EqualTo(3));
            Assert.That(map[Exact64Enum.V00], Is.EqualTo(0));
            Assert.That(map[Exact64Enum.V31], Is.EqualTo(31));
            Assert.That(map[Exact64Enum.V63], Is.EqualTo(63));
            Assert.That(map.ContainsValue(63), Is.True);
            Assert.That(map.ContainsValue(62), Is.False);

            Assert.That(map.Remove(Exact64Enum.V63, out var val), Is.True);
            Assert.That(val, Is.EqualTo(63));
            Assert.That(map.Count, Is.EqualTo(2));
            Assert.That(map.ContainsKey(Exact64Enum.V63), Is.False);
        }

        [Test]
        public void LargeEnum_CrudAcrossBuckets()
        {
            var map = new EnumMap<LargeEnum, string>();
            map.Add(E00, "zero");
            map.Add(E63, "sixty-three");
            map.Add(E64, "sixty-four");
            map.Add(E69, "sixty-nine");

            Assert.That(map.Count, Is.EqualTo(4));
            Assert.That(map[E00], Is.EqualTo("zero"));
            Assert.That(map[E63], Is.EqualTo("sixty-three"));
            Assert.That(map[E64], Is.EqualTo("sixty-four"));
            Assert.That(map[E69], Is.EqualTo("sixty-nine"));
            Assert.That(map.ContainsValue("sixty-four"), Is.True);
            Assert.That(map.ContainsValue("missing"), Is.False);

            Assert.That(map.TryAdd(E64, "other"), Is.False);
            Assert.That(map.TryAdd(E11, "eleven"), Is.True);
            Assert.That(map.Count, Is.EqualTo(5));

            Assert.That(map.Remove(E63), Is.True);
            Assert.That(map.Remove(E63), Is.False);
            Assert.That(map.Remove(E69, out var removed), Is.True);
            Assert.That(removed, Is.EqualTo("sixty-nine"));
            Assert.That(map.Count, Is.EqualTo(3));

            map.Clear();
            Assert.That(map.Count, Is.EqualTo(0));
            Assert.That(map.ContainsKey(E00), Is.False);
            Assert.That(map.ContainsKey(E64), Is.False);
        }

        [Test]
        public void VeryLargeEnum_ThreeBucketCrud()
        {
            var map = new EnumMap<VeryLargeEnum, int>
            {
                [VeryLargeEnum.L000] = 0,
                [VeryLargeEnum.L064] = 64,
                [VeryLargeEnum.L128] = 128,
                [VeryLargeEnum.L135] = 135
            };

            Assert.That(map.Count, Is.EqualTo(4));
            Assert.That(map.TryGetValue(VeryLargeEnum.L128, out var v128), Is.True);
            Assert.That(v128, Is.EqualTo(128));
            Assert.That(map.ContainsValue(135), Is.True);
            Assert.That(map.Remove(VeryLargeEnum.L064), Is.True);
            Assert.That(map.Count, Is.EqualTo(3));
            Assert.That(map.Keys.ToList(), Is.EqualTo(new[] { VeryLargeEnum.L000, VeryLargeEnum.L128, VeryLargeEnum.L135 }));
        }

        [Test]
        public void EmptyEnum_Operations()
        {
            var map = new EnumMap<EmptyEnum, string>();
            Assert.That(map.Count, Is.EqualTo(0));
            Assert.That(map.ContainsKey((EmptyEnum)0), Is.False);
            Assert.That(map.ContainsValue("anything"), Is.False);
            Assert.That(map.TryGetValue((EmptyEnum)0, out _), Is.False);
            Assert.That(map.Remove((EmptyEnum)0), Is.False);
            Assert.That(map.Remove((EmptyEnum)0, out _), Is.False);
            Assert.That(() => map.Add((EmptyEnum)0, "x"), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => map.TryAdd((EmptyEnum)0, "x"), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => map[(EmptyEnum)0] = "x", Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => _ = map[(EmptyEnum)0], Throws.TypeOf<KeyNotFoundException>());

            map.Clear();
            Assert.That(map.Count, Is.EqualTo(0));
            Assert.That(map.ToList(), Is.Empty);
        }

        [Test]
        public void NegativeSparseAndULongEnums_CrudAndOrder()
        {
            var neg = new EnumMap<NegativeEnum, string>
            {
                [NegativeEnum.Five] = "5",
                [NegativeEnum.MinusTen] = "-10",
                [NegativeEnum.Zero] = "0",
                [NegativeEnum.MinusOne] = "-1"
            };
            Assert.That(neg.Count, Is.EqualTo(4));
            Assert.That(neg.Keys.ToList(), Is.EqualTo(new[]
            {
                NegativeEnum.MinusTen,
                NegativeEnum.MinusOne,
                NegativeEnum.Zero,
                NegativeEnum.Five
            }));
            Assert.That(neg[NegativeEnum.MinusTen], Is.EqualTo("-10"));

            var sparse = new EnumMap<WideSparseEnum, int>
            {
                [WideSparseEnum.High] = 3,
                [WideSparseEnum.Low] = 1,
                [WideSparseEnum.Mid] = 2
            };
            Assert.That(sparse.Count, Is.EqualTo(3));
            Assert.That(sparse.Values.ToList(), Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(sparse.ContainsKey((WideSparseEnum)500), Is.False);

            var u64 = new EnumMap<ULongEnum, string>
            {
                [ULongEnum.Max] = "max",
                [ULongEnum.Zero] = "zero",
                [ULongEnum.Mid] = "mid",
                [ULongEnum.High] = "high"
            };
            Assert.That(u64.Count, Is.EqualTo(4));
            Assert.That(u64.Keys.ToList(), Is.EqualTo(new[]
            {
                ULongEnum.Zero,
                ULongEnum.Mid,
                ULongEnum.High,
                ULongEnum.Max
            }));
            Assert.That(u64[ULongEnum.Max], Is.EqualTo("max"));
        }
    }

    [TestFixture]
    public class NullAndDefaultValues
    {
        [Test]
        public void NullReferenceValue_DistinctFromAbsentKey()
        {
            var map = new EnumMap<SmallEnum, string?>();
            Assert.That(map.ContainsValue(null), Is.False);

            map.Add(A, null);
            Assert.That(map.Count, Is.EqualTo(1));
            Assert.That(map.ContainsKey(A), Is.True);
            Assert.That(map.ContainsValue(null), Is.True);
            Assert.That(map[A], Is.Null);
            Assert.That(map.TryGetValue(A, out var val), Is.True);
            Assert.That(val, Is.Null);
            Assert.That(map.TryAdd(A, "non-null"), Is.False);

            Assert.That(map.Remove(A, out var removed), Is.True);
            Assert.That(removed, Is.Null);
            Assert.That(map.ContainsKey(A), Is.False);
            Assert.That(map.ContainsValue(null), Is.False);
        }

        [Test]
        public void DefaultValueType_DistinctFromAbsentKey()
        {
            var map = new EnumMap<LargeEnum, int>();
            Assert.That(map.ContainsValue(0), Is.False);

            map.Add(E00, 0);
            map.Add(E68, 42);
            Assert.That(map.Count, Is.EqualTo(2));
            Assert.That(map.ContainsKey(E00), Is.True);
            Assert.That(map.ContainsValue(0), Is.True);
            Assert.That(map[E00], Is.EqualTo(0));
            Assert.That(map.TryGetValue(E00, out var v), Is.True);
            Assert.That(v, Is.EqualTo(0));

            // Absent key E01 does not appear even though underlying slot holds default(int) == 0.
            Assert.That(map.ContainsKey(E01), Is.False);
            Assert.That(map.Remove(E00), Is.True);
            Assert.That(map.ContainsValue(0), Is.False);
        }

        [Test]
        public void NullableValueType_NullAndNonNull()
        {
            var map = new EnumMap<SmallEnum, int?>();
            Assert.That(map.ContainsValue(null), Is.False);

            map[A] = null;
            map[B] = 7;

            Assert.That(map.Count, Is.EqualTo(2));
            Assert.That(map.ContainsValue(null), Is.True);
            Assert.That(map.ContainsValue(7), Is.True);
            Assert.That(map.TryGetValue(A, out var aVal), Is.True);
            Assert.That(aVal, Is.Null);
        }
    }

    [TestFixture]
    public class AliasedKeys
    {
        [Test]
        public void SmallEnumAliases_ShareSameSlot()
        {
            // SmallEnum.B == 1, SmallEnum.D == 1
            var map = new EnumMap<SmallEnum, string>();
            map.Add(B, "first");

            Assert.That(map.ContainsKey(D), Is.True);
            Assert.That(map[D], Is.EqualTo("first"));
            Assert.That(() => map.Add(D, "second"), Throws.ArgumentException);
            Assert.That(map.TryAdd(D, "second"), Is.False);

            map[D] = "updated";
            Assert.That(map.Count, Is.EqualTo(1));
            Assert.That(map[B], Is.EqualTo("updated"));

            Assert.That(map.Remove(D, out var removed), Is.True);
            Assert.That(removed, Is.EqualTo("updated"));
            Assert.That(map.ContainsKey(B), Is.False);
            Assert.That(map.Count, Is.EqualTo(0));
        }

        [Test]
        public void AliasedOver64Enum_UsesScalarStorageAndSharesSlots()
        {
            var map = new EnumMap<AliasedOver64Enum, int>
            {
                [AliasedOver64Enum.M00] = 100,
                [AliasedOver64Enum.Alias09] = 900
            };

            Assert.That(map.Count, Is.EqualTo(2));
            Assert.That(map[AliasedOver64Enum.Alias00], Is.EqualTo(100));
            Assert.That(map[AliasedOver64Enum.M09], Is.EqualTo(900));
            Assert.That(map.TryAdd(AliasedOver64Enum.M09, 999), Is.False);
        }
    }

    [TestFixture]
    public class UndefinedKeys
    {
        [Test]
        public void SmallEnum_UndefinedKeyBehavior()
        {
            var map = new EnumMap<SmallEnum, string> { [A] = "a" };
            var undefined = (SmallEnum)999;

            Assert.That(() => map.Add(undefined, "x"), Throws.TypeOf<ArgumentOutOfRangeException>()
                .With.Property(nameof(ArgumentOutOfRangeException.ParamName)).EqualTo("key")
                .And.Property(nameof(ArgumentOutOfRangeException.ActualValue)).EqualTo(undefined)
                .And.Message.StartsWith($"Value '{undefined}' is not a defined member of enum '{nameof(SmallEnum)}'."));
            Assert.That(() => map.TryAdd(undefined, "x"), Throws.TypeOf<ArgumentOutOfRangeException>()
                .With.Property(nameof(ArgumentOutOfRangeException.ParamName)).EqualTo("key")
                .And.Property(nameof(ArgumentOutOfRangeException.ActualValue)).EqualTo(undefined)
                .And.Message.StartsWith($"Value '{undefined}' is not a defined member of enum '{nameof(SmallEnum)}'."));
            Assert.That(() => map[undefined] = "x", Throws.TypeOf<ArgumentOutOfRangeException>()
                .With.Property(nameof(ArgumentOutOfRangeException.ParamName)).EqualTo("key")
                .And.Property(nameof(ArgumentOutOfRangeException.ActualValue)).EqualTo(undefined)
                .And.Message.StartsWith($"Value '{undefined}' is not a defined member of enum '{nameof(SmallEnum)}'."));
            Assert.That(() => map.Add(A, "dup"), Throws.TypeOf<ArgumentException>()
                .With.Property(nameof(ArgumentException.ParamName)).EqualTo("key")
                .And.Message.StartsWith($"An item with the same key has already been added. Key: {A}"));
            Assert.That(() => _ = map[undefined], Throws.TypeOf<KeyNotFoundException>());
            Assert.That(map.ContainsKey(undefined), Is.False);
            Assert.That(map.TryGetValue(undefined, out var v), Is.False);
            Assert.That(v, Is.Null);
            Assert.That(map.Remove(undefined), Is.False);
            Assert.That(map.Remove(undefined, out var r), Is.False);
            Assert.That(r, Is.Null);
        }

        [Test]
        public void LargeEnum_UndefinedKeyBehavior()
        {
            var map = new EnumMap<LargeEnum, int> { [E00] = 1 };
            var undefined = (LargeEnum)(-1);

            Assert.That(() => map.Add(undefined, 2), Throws.TypeOf<ArgumentOutOfRangeException>()
                .With.Property(nameof(ArgumentOutOfRangeException.ParamName)).EqualTo("key")
                .And.Property(nameof(ArgumentOutOfRangeException.ActualValue)).EqualTo(undefined)
                .And.Message.StartsWith($"Value '{undefined}' is not a defined member of enum '{nameof(LargeEnum)}'."));
            Assert.That(() => map.TryAdd(undefined, 2), Throws.TypeOf<ArgumentOutOfRangeException>()
                .With.Property(nameof(ArgumentOutOfRangeException.ParamName)).EqualTo("key")
                .And.Property(nameof(ArgumentOutOfRangeException.ActualValue)).EqualTo(undefined)
                .And.Message.StartsWith($"Value '{undefined}' is not a defined member of enum '{nameof(LargeEnum)}'."));
            Assert.That(() => map[undefined] = 2, Throws.TypeOf<ArgumentOutOfRangeException>()
                .With.Property(nameof(ArgumentOutOfRangeException.ParamName)).EqualTo("key")
                .And.Property(nameof(ArgumentOutOfRangeException.ActualValue)).EqualTo(undefined)
                .And.Message.StartsWith($"Value '{undefined}' is not a defined member of enum '{nameof(LargeEnum)}'."));
            Assert.That(() => map.Add(E00, 2), Throws.TypeOf<ArgumentException>()
                .With.Property(nameof(ArgumentException.ParamName)).EqualTo("key")
                .And.Message.StartsWith($"An item with the same key has already been added. Key: {E00}"));
            Assert.That(() => _ = map[undefined], Throws.TypeOf<KeyNotFoundException>());
            Assert.That(map.ContainsKey(undefined), Is.False);
            Assert.That(map.TryGetValue(undefined, out var v), Is.False);
            Assert.That(v, Is.EqualTo(0));
            Assert.That(map.Remove(undefined), Is.False);
            Assert.That(map.Remove(undefined, out var r), Is.False);
            Assert.That(r, Is.EqualTo(0));
        }
    }

    [TestFixture]
    public class Constructors
    {
        [Test]
        public void CopyConstructor_NullThrows()
        {
            Assert.That(() => new EnumMap<SmallEnum, int>((EnumMap<SmallEnum, int>)null!), Throws.ArgumentNullException);
            Assert.That(() => new EnumMap<SmallEnum, int>((IDictionary<SmallEnum, int>)null!), Throws.ArgumentNullException);
            Assert.That(() => new EnumMap<SmallEnum, int>((IEnumerable<KeyValuePair<SmallEnum, int>>)null!), Throws.ArgumentNullException);
        }

        [Test]
        public void CopyConstructor_SmallLargeAndEmpty_AreIndependent()
        {
            var small = new EnumMap<SmallEnum, string> { [A] = "a", [C] = "c" };
            var smallCopy = new EnumMap<SmallEnum, string>(small);
            smallCopy[A] = "a2";
            smallCopy[B] = "b";

            Assert.That(small.Count, Is.EqualTo(2));
            Assert.That(small[A], Is.EqualTo("a"));
            Assert.That(small.ContainsKey(B), Is.False);
            Assert.That(smallCopy.Count, Is.EqualTo(3));
            Assert.That(smallCopy[A], Is.EqualTo("a2"));

            var large = new EnumMap<LargeEnum, int> { [E00] = 1, [E68] = 68 };
            var largeCopy = new EnumMap<LargeEnum, int>(large);
            largeCopy[E00] = 10;
            largeCopy[E69] = 69;

            Assert.That(large.Count, Is.EqualTo(2));
            Assert.That(large[E00], Is.EqualTo(1));
            Assert.That(large.ContainsKey(E69), Is.False);
            Assert.That(largeCopy.Count, Is.EqualTo(3));

            var empty = new EnumMap<EmptyEnum, string>();
            var emptyCopy = new EnumMap<EmptyEnum, string>(empty);
            Assert.That(emptyCopy.Count, Is.EqualTo(0));
        }

        [Test]
        public void DictionaryConstructor_FastPathAndRegularDictionary()
        {
            var sourceSmall = new EnumMap<SmallEnum, int> { [A] = 1, [B] = 2 };
            IDictionary<SmallEnum, int> asDictSmall = sourceSmall;
            var fromEnumMapSmall = new EnumMap<SmallEnum, int>(asDictSmall);
            fromEnumMapSmall[C] = 3;
            Assert.That(sourceSmall.Count, Is.EqualTo(2));
            Assert.That(fromEnumMapSmall.Count, Is.EqualTo(3));

            var sourceLarge = new EnumMap<LargeEnum, int> { [E00] = 0, [E68] = 68 };
            IDictionary<LargeEnum, int> asDictLarge = sourceLarge;
            var fromEnumMapLarge = new EnumMap<LargeEnum, int>(asDictLarge);
            fromEnumMapLarge[E69] = 69;
            Assert.That(sourceLarge.Count, Is.EqualTo(2));
            Assert.That(fromEnumMapLarge.Count, Is.EqualTo(3));

            var regular = new Dictionary<SmallEnum, string> { [C] = "c", [A] = "a" };
            var fromDict = new EnumMap<SmallEnum, string>(regular);
            Assert.That(fromDict.Count, Is.EqualTo(2));
            Assert.That(fromDict[A], Is.EqualTo("a"));
            Assert.That(fromDict[C], Is.EqualTo("c"));
        }

        [Test]
        public void EnumerableConstructor_FastPathDuplicatesAndUndefined()
        {
            var sourceLarge = new EnumMap<LargeEnum, string> { [E00] = "0", [E69] = "69" };
            IEnumerable<KeyValuePair<LargeEnum, string>> asEnumerable = sourceLarge;
            var copy = new EnumMap<LargeEnum, string>(asEnumerable);
            copy[E64] = "64";
            Assert.That(sourceLarge.Count, Is.EqualTo(2));
            Assert.That(copy.Count, Is.EqualTo(3));

            var pairs = new[]
            {
                new KeyValuePair<SmallEnum, int>(C, 3),
                new KeyValuePair<SmallEnum, int>(A, 1)
            };
            var fromPairs = new EnumMap<SmallEnum, int>(pairs);
            Assert.That(fromPairs.Count, Is.EqualTo(2));
            Assert.That(fromPairs[A], Is.EqualTo(1));
            Assert.That(fromPairs[C], Is.EqualTo(3));

            var duplicates = new[]
            {
                new KeyValuePair<SmallEnum, int>(A, 1),
                new KeyValuePair<SmallEnum, int>(A, 2)
            };
            Assert.That(() => new EnumMap<SmallEnum, int>(duplicates), Throws.ArgumentException);

            var aliasedDuplicates = new[]
            {
                new KeyValuePair<SmallEnum, int>(B, 1),
                new KeyValuePair<SmallEnum, int>(D, 2)
            };
            Assert.That(() => new EnumMap<SmallEnum, int>(aliasedDuplicates), Throws.ArgumentException);

            var undefined = new[]
            {
                new KeyValuePair<SmallEnum, int>((SmallEnum)42, 1)
            };
            Assert.That(() => new EnumMap<SmallEnum, int>(undefined), Throws.TypeOf<ArgumentOutOfRangeException>());
        }
    }

    [TestFixture]
    public class ExplicitCollectionInterface
    {
        [Test]
        public void ExplicitICollection_AddContainsRemoveAndCopyTo()
        {
            var map = new EnumMap<SmallEnum, string>();
            ICollection<KeyValuePair<SmallEnum, string>> col = map;

            col.Add(new KeyValuePair<SmallEnum, string>(C, "c"));
            col.Add(new KeyValuePair<SmallEnum, string>(A, "a"));

            Assert.That(col.Contains(new KeyValuePair<SmallEnum, string>(A, "a")), Is.True);
            Assert.That(col.Contains(new KeyValuePair<SmallEnum, string>(A, "wrong")), Is.False);
            Assert.That(col.Contains(new KeyValuePair<SmallEnum, string>(B, "b")), Is.False);
            Assert.That(col.Contains(new KeyValuePair<SmallEnum, string>((SmallEnum)99, "a")), Is.False);

            // Remove only removes when both key and value match.
            Assert.That(col.Remove(new KeyValuePair<SmallEnum, string>(A, "wrong")), Is.False);
            Assert.That(map.ContainsKey(A), Is.True);
            Assert.That(col.Remove(new KeyValuePair<SmallEnum, string>(A, "a")), Is.True);
            Assert.That(map.ContainsKey(A), Is.False);
            Assert.That(col.Remove(new KeyValuePair<SmallEnum, string>((SmallEnum)99, "c")), Is.False);

            map[B] = "b";
            Assert.That(() => col.CopyTo(null!, 0), Throws.ArgumentNullException);
            Assert.That(() => col.CopyTo(new KeyValuePair<SmallEnum, string>[2], -1), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => col.CopyTo(new KeyValuePair<SmallEnum, string>[1], 0), Throws.ArgumentException);
            Assert.That(() => col.CopyTo(new KeyValuePair<SmallEnum, string>[2], 1), Throws.ArgumentException);

            var dest = new KeyValuePair<SmallEnum, string>[3];
            col.CopyTo(dest, 1);
            Assert.That(dest[1], Is.EqualTo(new KeyValuePair<SmallEnum, string>(B, "b")));
            Assert.That(dest[2], Is.EqualTo(new KeyValuePair<SmallEnum, string>(C, "c")));
        }

        [Test]
        public void InterfaceViews_IDictionaryAndIReadOnlyDictionary()
        {
            var map = new EnumMap<SmallEnum, int> { [A] = 1, [C] = 3 };
            IDictionary<SmallEnum, int> dict = map;
            IReadOnlyDictionary<SmallEnum, int> roDict = map;

            Assert.That(dict.Keys, Is.SameAs(map.Keys));
            Assert.That(dict.Values, Is.SameAs(map.Values));
            Assert.That(roDict.Keys, Is.SameAs(map.Keys));
            Assert.That(roDict.Values, Is.SameAs(map.Values));
        }
    }

    [TestFixture]
    public class KeyCollectionTests
    {
        [Test]
        public void LiveViewAndReadOnlyEnforcement()
        {
            var map = new EnumMap<SmallEnum, int> { [A] = 1 };
            var keys = map.Keys;

            Assert.That(keys.IsReadOnly, Is.True);
            Assert.That(keys.Count, Is.EqualTo(1));
            Assert.That(keys.Contains(A), Is.True);
            Assert.That(keys.Contains(B), Is.False);

            map[C] = 3;
            Assert.That(keys.Count, Is.EqualTo(2));
            Assert.That(keys.Contains(C), Is.True);

            map.Remove(A);
            Assert.That(keys.Count, Is.EqualTo(1));
            Assert.That(keys.Contains(A), Is.False);

            ICollection<SmallEnum> col = keys;
            Assert.That(() => col.Add(A), Throws.TypeOf<NotSupportedException>());
            Assert.That(() => col.Remove(C), Throws.TypeOf<NotSupportedException>());
            Assert.That(() => col.Clear(), Throws.TypeOf<NotSupportedException>());
        }

        [Test]
        public void CopyTo_ValidationAndOrder()
        {
            var map = new EnumMap<SmallEnum, int> { [C] = 3, [A] = 1 };
            var keys = map.Keys;

            Assert.That(() => keys.CopyTo(null!, 0), Throws.ArgumentNullException);
            Assert.That(() => keys.CopyTo(new SmallEnum[2], -1), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => keys.CopyTo(new SmallEnum[1], 0), Throws.ArgumentException);
            Assert.That(() => keys.CopyTo(new SmallEnum[2], 1), Throws.ArgumentException);

            var dest = new SmallEnum[3];
            keys.CopyTo(dest, 1);
            // SmallEnum ascending order: B (1), C (2), A (9999)
            Assert.That(dest[1], Is.EqualTo(C));
            Assert.That(dest[2], Is.EqualTo(A));
        }

        [Test]
        public void ReadOnlySetOperations_SmallAndLarge_AcrossAllOtherTypes()
        {
            // Small enum
            var smallMap = new EnumMap<SmallEnum, int> { [A] = 1, [B] = 2 };
            var otherSame = new EnumMap<SmallEnum, string> { [A] = "x", [B] = "y" };
            var otherSuper = new EnumMap<SmallEnum, string> { [A] = "x", [B] = "y", [C] = "z" };
            var otherSub = new EnumMap<SmallEnum, string> { [A] = "x" };
            var otherDisjoint = new EnumMap<SmallEnum, string> { [C] = "z" };

            AssertSetOps(smallMap.Keys, EnumSet.Of(A, B), EnumSet.Of(A, B, C), EnumSet.Of(A), EnumSet.Of(C));
            AssertSetOps(smallMap.Keys, otherSame.Keys, otherSuper.Keys, otherSub.Keys, otherDisjoint.Keys);
            AssertSetOps(smallMap.Keys, new[] { A, B }, new[] { A, B, C }, new[] { A }, new[] { C });

            Assert.That(() => smallMap.Keys.SetEquals(null!), Throws.ArgumentNullException);
            Assert.That(() => smallMap.Keys.Overlaps(null!), Throws.ArgumentNullException);
            Assert.That(() => smallMap.Keys.IsSubsetOf(null!), Throws.ArgumentNullException);
            Assert.That(() => smallMap.Keys.IsProperSubsetOf(null!), Throws.ArgumentNullException);
            Assert.That(() => smallMap.Keys.IsSupersetOf(null!), Throws.ArgumentNullException);
            Assert.That(() => smallMap.Keys.IsProperSupersetOf(null!), Throws.ArgumentNullException);

            // Large enum
            var largeMap = new EnumMap<LargeEnum, int> { [E00] = 0, [E68] = 68 };
            var largeSame = new EnumMap<LargeEnum, string> { [E00] = "0", [E68] = "68" };
            var largeSuper = new EnumMap<LargeEnum, string> { [E00] = "0", [E64] = "64", [E68] = "68" };
            var largeSub = new EnumMap<LargeEnum, string> { [E68] = "68" };
            var largeDisjoint = new EnumMap<LargeEnum, string> { [E11] = "11", [E69] = "69" };

            AssertSetOps(largeMap.Keys, EnumSet.Of(E00, E68), EnumSet.Of(E00, E64, E68), EnumSet.Of(E68), EnumSet.Of(E11, E69));
            AssertSetOps(largeMap.Keys, largeSame.Keys, largeSuper.Keys, largeSub.Keys, largeDisjoint.Keys);
            AssertSetOps(largeMap.Keys, new[] { E00, E68 }, new[] { E00, E64, E68 }, new[] { E68 }, new[] { E11, E69 });

            // Reverse direction: EnumSet<T> accepting KeyCollection directly
            var set = EnumSet.Of(E00, E68);
            Assert.That(set.SetEquals(largeMap.Keys), Is.True);
            Assert.That(new EnumSet<LargeEnum>(largeMap.Keys).SetEquals(set), Is.True);

            // Undefined enum values in non-bitmask inputs follow exact set semantics
            Assert.That(smallMap.Keys.Overlaps(new[] { default(SmallEnum) }), Is.False);
            Assert.That(smallMap.Keys.SetEquals(new[] { A, B, default(SmallEnum) }), Is.False);
            Assert.That(smallMap.Keys.IsSupersetOf(new[] { A, default(SmallEnum) }), Is.False);
            Assert.That(smallMap.Keys.IsProperSupersetOf(new[] { A, default(SmallEnum) }), Is.False);
            Assert.That(smallMap.Keys.IsSubsetOf(new[] { A, B, default(SmallEnum) }), Is.True);
            Assert.That(smallMap.Keys.IsProperSubsetOf(new[] { A, B, default(SmallEnum) }), Is.True);

            Assert.That(largeMap.Keys.Overlaps(new[] { (LargeEnum)(-1) }), Is.False);
            Assert.That(largeMap.Keys.SetEquals(new[] { E00, E68, (LargeEnum)(-1) }), Is.False);
            Assert.That(largeMap.Keys.IsSupersetOf(new[] { E00, (LargeEnum)(-1) }), Is.False);
            Assert.That(largeMap.Keys.IsProperSupersetOf(new[] { E00, (LargeEnum)(-1) }), Is.False);
            Assert.That(largeMap.Keys.IsSubsetOf(new[] { E00, E68, (LargeEnum)(-1) }), Is.True);
            Assert.That(largeMap.Keys.IsProperSubsetOf(new[] { E00, E68, (LargeEnum)(-1) }), Is.True);
        }

        private static void AssertSetOps<T>(
            IReadOnlySet<T> target,
            IEnumerable<T> same,
            IEnumerable<T> superset,
            IEnumerable<T> subset,
            IEnumerable<T> disjoint)
        {
            Assert.That(target.SetEquals(same), Is.True);
            Assert.That(target.SetEquals(superset), Is.False);
            Assert.That(target.SetEquals(subset), Is.False);

            Assert.That(target.Overlaps(same), Is.True);
            Assert.That(target.Overlaps(subset), Is.True);
            Assert.That(target.Overlaps(disjoint), Is.False);

            Assert.That(target.IsSubsetOf(same), Is.True);
            Assert.That(target.IsSubsetOf(superset), Is.True);
            Assert.That(target.IsSubsetOf(subset), Is.False);

            Assert.That(target.IsProperSubsetOf(same), Is.False);
            Assert.That(target.IsProperSubsetOf(superset), Is.True);
            Assert.That(target.IsProperSubsetOf(subset), Is.False);

            Assert.That(target.IsSupersetOf(same), Is.True);
            Assert.That(target.IsSupersetOf(subset), Is.True);
            Assert.That(target.IsSupersetOf(superset), Is.False);

            Assert.That(target.IsProperSupersetOf(same), Is.False);
            Assert.That(target.IsProperSupersetOf(subset), Is.True);
            Assert.That(target.IsProperSupersetOf(superset), Is.False);
        }
    }

    [TestFixture]
    public class ValueCollectionTests
    {
        [Test]
        public void LiveViewReadOnlyContainsAndCopyTo()
        {
            var map = new EnumMap<SmallEnum, string?> { [C] = "c", [A] = null };
            var values = map.Values;

            Assert.That(values.IsReadOnly, Is.True);
            Assert.That(values.Count, Is.EqualTo(2));
            Assert.That(values.Contains(null), Is.True);
            Assert.That(values.Contains("c"), Is.True);
            Assert.That(values.Contains("b"), Is.False);

            map[B] = "b";
            Assert.That(values.Count, Is.EqualTo(3));
            Assert.That(values.Contains("b"), Is.True);

            ICollection<string?> col = values;
            Assert.That(() => col.Add("x"), Throws.TypeOf<NotSupportedException>());
            Assert.That(() => col.Remove("b"), Throws.TypeOf<NotSupportedException>());
            Assert.That(() => col.Clear(), Throws.TypeOf<NotSupportedException>());

            Assert.That(() => values.CopyTo(null!, 0), Throws.ArgumentNullException);
            Assert.That(() => values.CopyTo(new string?[3], -1), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => values.CopyTo(new string?[2], 0), Throws.ArgumentException);
            Assert.That(() => values.CopyTo(new string?[3], 1), Throws.ArgumentException);

            var dest = new string?[4];
            values.CopyTo(dest, 1);
            // SmallEnum ascending order: B (1) -> "b", C (2) -> "c", A (9999) -> null
            Assert.That(dest[1], Is.EqualTo("b"));
            Assert.That(dest[2], Is.EqualTo("c"));
            Assert.That(dest[3], Is.Null);
        }
    }

    [TestFixture]
    public class ToKeySetTests
    {
        [Test]
        public void ToKeySet_AccurateAndDetached_SmallLargeAndEmpty()
        {
            var small = new EnumMap<SmallEnum, int> { [A] = 1, [C] = 3 };
            var smallSet = small.ToKeySet();
            Assert.That(smallSet.SetEquals(EnumSet.Of(A, C)), Is.True);

            smallSet.Add(B);
            Assert.That(small.ContainsKey(B), Is.False);
            small.Remove(A);
            Assert.That(smallSet.Contains(A), Is.True);

            var large = new EnumMap<LargeEnum, int> { [E00] = 0, [E63] = 63, [E64] = 64, [E69] = 69 };
            var largeSet = large.ToKeySet();
            Assert.That(largeSet.SetEquals(EnumSet.Of(E00, E63, E64, E69)), Is.True);

            largeSet.Add(E11);
            Assert.That(large.ContainsKey(E11), Is.False);
            large.Remove(E69);
            Assert.That(largeSet.Contains(E69), Is.True);

            var empty = new EnumMap<EmptyEnum, int>();
            var emptySet = empty.ToKeySet();
            Assert.That(emptySet.Count, Is.EqualTo(0));
        }

        [Test]
        public void ToSmallKeySet_AccurateAndDetached_SmallExact64AndEmpty()
        {
            var emptySmall = new EnumMap<SmallEnum, int>();
            var emptySmallKeys = emptySmall.ToSmallKeySet();
            Assert.That(emptySmallKeys.IsEmpty, Is.True);
            Assert.That(emptySmallKeys.Count, Is.EqualTo(0));

            var small = new EnumMap<SmallEnum, int> { [A] = 1, [C] = 3 };
            var smallSet = small.ToSmallKeySet();
            Assert.That(smallSet, Is.EqualTo(SmallEnumSet.Of(A, C)));

            small.Add(B, 2);
            small.Remove(A);
            Assert.That(smallSet, Is.EqualTo(SmallEnumSet.Of(A, C)));

            var exact64 = new EnumMap<Exact64Enum, int>
            {
                [Exact64Enum.V00] = 0,
                [Exact64Enum.V31] = 31,
                [Exact64Enum.V63] = 63
            };
            var exact64Set = exact64.ToSmallKeySet();
            Assert.That(exact64Set, Is.EqualTo(SmallEnumSet.Of(Exact64Enum.V00, Exact64Enum.V31, Exact64Enum.V63)));

            var empty = new EnumMap<EmptyEnum, int>();
            var emptySet = empty.ToSmallKeySet();
            Assert.That(emptySet.IsEmpty, Is.True);
            Assert.That(emptySet.Count, Is.EqualTo(0));
        }

        [Test]
        public void ToSmallKeySet_LargeEnum_ThrowsNotSupportedException()
        {
            var large = new EnumMap<LargeEnum, int> { [E00] = 0, [E64] = 64 };
            Assert.That(() => large.ToSmallKeySet(), Throws.TypeOf<NotSupportedException>());

            var veryLarge = new EnumMap<VeryLargeEnum, int>();
            Assert.That(() => veryLarge.ToSmallKeySet(), Throws.TypeOf<NotSupportedException>());
        }
    }

    [TestFixture]
    public class EnumerationAndAllocations
    {
        [Test]
        public void ZeroAllocationForeach_SmallEnum()
        {
            var map = new EnumMap<SmallEnum, int> { [A] = 1, [B] = 2, [C] = 3 };

            // Warmup JIT and lazy view caches
            _ = MeasureMapForeach(map);
            _ = MeasureKeysForeach(map);
            _ = MeasureValuesForeach(map);

            Assert.That(MeasureMapForeach(map), Is.EqualTo(0));
            Assert.That(MeasureKeysForeach(map), Is.EqualTo(0));
            Assert.That(MeasureValuesForeach(map), Is.EqualTo(0));
        }

        [Test]
        public void ZeroAllocationForeach_LargeEnum()
        {
            var map = new EnumMap<LargeEnum, int> { [E00] = 1, [E11] = 2, [E63] = 3, [E64] = 4, [E69] = 5 };

            // Warmup JIT and lazy view caches
            _ = MeasureMapForeach(map);
            _ = MeasureKeysForeach(map);
            _ = MeasureValuesForeach(map);

            Assert.That(MeasureMapForeach(map), Is.EqualTo(0));
            Assert.That(MeasureKeysForeach(map), Is.EqualTo(0));
            Assert.That(MeasureValuesForeach(map), Is.EqualTo(0));
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static long MeasureMapForeach<T>(EnumMap<T, int> map) where T : struct, Enum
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
        private static long MeasureKeysForeach<T>(EnumMap<T, int> map) where T : struct, Enum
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
        private static long MeasureValuesForeach<T>(EnumMap<T, int> map) where T : struct, Enum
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

        [Test]
        public void DefaultEnumerators_AreSafeAndEmpty()
        {
            AssertDefaultMapEnumerator<SmallEnum>();
            AssertDefaultMapEnumerator<LargeEnum>();
        }

        private static void AssertDefaultMapEnumerator<T>() where T : struct, Enum
        {
            var mapEnum = default(EnumMap<T, string>.Enumerator);
            Assert.That(mapEnum.MoveNext(), Is.False);
            Assert.DoesNotThrow(() => mapEnum.Reset());
            Assert.That(mapEnum.MoveNext(), Is.False);
            Assert.DoesNotThrow(() => mapEnum.Dispose());

            var keyEnum = default(EnumMap<T, string>.KeyCollection.Enumerator);
            Assert.That(keyEnum.MoveNext(), Is.False);
            Assert.DoesNotThrow(() => keyEnum.Reset());
            Assert.That(keyEnum.MoveNext(), Is.False);
            Assert.DoesNotThrow(() => keyEnum.Dispose());

            var valEnum = default(EnumMap<T, string>.ValueCollection.Enumerator);
            Assert.That(valEnum.MoveNext(), Is.False);
            Assert.DoesNotThrow(() => valEnum.Reset());
            Assert.That(valEnum.MoveNext(), Is.False);
            Assert.DoesNotThrow(() => valEnum.Dispose());
        }

        [Test]
        public void EnumeratorReset_AndNonGenericIEnumerator_WorkForAllViews()
        {
            var small = new EnumMap<SmallEnum, string> { [A] = "a", [C] = "c" };
            // SmallEnum ascending order: C (2), A (9999)
            AssertResetWorks(small, [new(C, "c"), new(A, "a")]);

            var large = new EnumMap<LargeEnum, string> { [E69] = "69", [E00] = "0" };
            AssertResetWorks(large, [new(E00, "0"), new(E69, "69")]);
        }

        private static void AssertResetWorks<T>(EnumMap<T, string> map, KeyValuePair<T, string>[] expected)
            where T : struct, Enum
        {
            using var mapEnum = map.GetEnumerator();
            var first = new List<KeyValuePair<T, string>>();
            while (mapEnum.MoveNext()) first.Add(mapEnum.Current);
            Assert.That(first, Is.EqualTo(expected));

            mapEnum.Reset();
            var second = new List<KeyValuePair<T, string>>();
            while (mapEnum.MoveNext()) second.Add(mapEnum.Current);
            Assert.That(second, Is.EqualTo(expected));

            using var keyEnum = map.Keys.GetEnumerator();
            var keys1 = new List<T>();
            while (keyEnum.MoveNext()) keys1.Add(keyEnum.Current);
            keyEnum.Reset();
            var keys2 = new List<T>();
            while (keyEnum.MoveNext()) keys2.Add(keyEnum.Current);
            Assert.That(keys1, Is.EqualTo(expected.Select(x => x.Key).ToArray()));
            Assert.That(keys2, Is.EqualTo(keys1));

            using var valEnum = map.Values.GetEnumerator();
            var vals1 = new List<string>();
            while (valEnum.MoveNext()) vals1.Add(valEnum.Current);
            valEnum.Reset();
            var vals2 = new List<string>();
            while (valEnum.MoveNext()) vals2.Add(valEnum.Current);
            Assert.That(vals1, Is.EqualTo(expected.Select(x => x.Value).ToArray()));
            Assert.That(vals2, Is.EqualTo(vals1));

            // Non-generic IEnumerable paths
            var nonGenericMap = ((IEnumerable)map).Cast<KeyValuePair<T, string>>().ToList();
            var nonGenericKeys = ((IEnumerable)map.Keys).Cast<T>().ToList();
            var nonGenericVals = ((IEnumerable)map.Values).Cast<string>().ToList();
            Assert.That(nonGenericMap, Is.EqualTo(expected));
            Assert.That(nonGenericKeys, Is.EqualTo(keys1));
            Assert.That(nonGenericVals, Is.EqualTo(vals1));
        }

        [Test]
        public void SparseMultiBucketIteration_SkipsEmptyMiddleBucket()
        {
            // Bucket 0 (L000) and Bucket 2 (L130, L135) populated; Bucket 1 (64..127) empty.
            var map = new EnumMap<VeryLargeEnum, int>
            {
                [VeryLargeEnum.L135] = 135,
                [VeryLargeEnum.L000] = 0,
                [VeryLargeEnum.L130] = 130
            };

            Assert.That(map.ToList(), Is.EqualTo(new[]
            {
                new KeyValuePair<VeryLargeEnum, int>(VeryLargeEnum.L000, 0),
                new KeyValuePair<VeryLargeEnum, int>(VeryLargeEnum.L130, 130),
                new KeyValuePair<VeryLargeEnum, int>(VeryLargeEnum.L135, 135)
            }));
            Assert.That(map.Keys.ToList(), Is.EqualTo(new[]
            {
                VeryLargeEnum.L000,
                VeryLargeEnum.L130,
                VeryLargeEnum.L135
            }));
            Assert.That(map.Values.ToList(), Is.EqualTo(new[] { 0, 130, 135 }));
        }
    }

    [TestFixture]
    public class ReferenceClearingTests
    {
        [Test]
        public void RemoveAndClear_DoNotRetainReferenceValues()
        {
            var map = new EnumMap<SmallEnum, object>();
            var wrRemove = AddAndRemove(map, A);
            var wrRemoveOut = AddAndRemoveOut(map, B);
            var wrExplicitRemove = AddAndExplicitRemove(map, C);

            ForceFullGc();

            Assert.That(wrRemove.IsAlive, Is.False);
            Assert.That(wrRemoveOut.IsAlive, Is.False);
            Assert.That(wrExplicitRemove.IsAlive, Is.False);

            var wrClear = AddAndClear(map, A);
            ForceFullGc();
            Assert.That(wrClear.IsAlive, Is.False);

            GC.KeepAlive(map);
        }

        [Test]
        public void RemoveAndClear_LargeEnum_DoNotRetainReferenceValues()
        {
            var map = new EnumMap<LargeEnum, object>();
            var wrRemove = AddAndRemove(map, E68);
            var wrRemoveOut = AddAndRemoveOut(map, E64);
            var wrExplicitRemove = AddAndExplicitRemove(map, E69);

            ForceFullGc();

            Assert.That(wrRemove.IsAlive, Is.False);
            Assert.That(wrRemoveOut.IsAlive, Is.False);
            Assert.That(wrExplicitRemove.IsAlive, Is.False);

            var wrClear = AddAndClear(map, E00);
            ForceFullGc();
            Assert.That(wrClear.IsAlive, Is.False);

            GC.KeepAlive(map);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference AddAndRemove<T>(EnumMap<T, object> map, T key) where T : struct, Enum
        {
            var obj = new object();
            var wr = new WeakReference(obj);
            map.Add(key, obj);
            map.Remove(key);
            return wr;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference AddAndRemoveOut<T>(EnumMap<T, object> map, T key) where T : struct, Enum
        {
            var obj = new object();
            var wr = new WeakReference(obj);
            map.Add(key, obj);
            map.Remove(key, out _);
            return wr;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference AddAndExplicitRemove<T>(EnumMap<T, object> map, T key) where T : struct, Enum
        {
            var obj = new object();
            var wr = new WeakReference(obj);
            map.Add(key, obj);
            ((ICollection<KeyValuePair<T, object>>)map).Remove(new KeyValuePair<T, object>(key, obj));
            return wr;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference AddAndClear<T>(EnumMap<T, object> map, T key) where T : struct, Enum
        {
            var obj = new object();
            var wr = new WeakReference(obj);
            map.Add(key, obj);
            map.Clear();
            return wr;
        }

        private static void ForceFullGc()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }

    [TestFixture]
    public class IsEmptyProperty
    {
        [Test]
        public void SmallEnum_EmptyPopulatedRemovedAndCleared()
        {
            var map = new EnumMap<SmallEnum, string?>();
            Assert.That(map.IsEmpty, Is.True);

            map.Add(A, null);
            Assert.That(map.IsEmpty, Is.False);

            map[B] = "b";
            Assert.That(map.IsEmpty, Is.False);

            map.Remove(A);
            Assert.That(map.IsEmpty, Is.False);

            map.Remove(B);
            Assert.That(map.IsEmpty, Is.True);

            map.TryAdd(C, "c");
            Assert.That(map.IsEmpty, Is.False);

            map.Clear();
            Assert.That(map.IsEmpty, Is.True);
        }

        [Test]
        public void LargeEnum_EmptyFirstBucketLaterBucketRemovedAndCleared()
        {
            var map = new EnumMap<LargeEnum, int>();
            Assert.That(map.IsEmpty, Is.True);

            // First bucket only (short-circuit path)
            map.Add(E00, 0);
            Assert.That(map.IsEmpty, Is.False);

            map.Remove(E00);
            Assert.That(map.IsEmpty, Is.True);

            // Later bucket only (must scan past zero first bucket)
            map.Add(E69, 69);
            Assert.That(map.IsEmpty, Is.False);

            map[E00] = 0;
            Assert.That(map.IsEmpty, Is.False);

            map.Remove(E00);
            Assert.That(map.IsEmpty, Is.False);

            map.Remove(E69);
            Assert.That(map.IsEmpty, Is.True);

            map.Add(E64, 64);
            Assert.That(map.IsEmpty, Is.False);

            map.Clear();
            Assert.That(map.IsEmpty, Is.True);
        }

        [Test]
        public void EmptyEnum_IsAlwaysEmpty()
        {
            var map = new EnumMap<EmptyEnum, int>();
            Assert.That(map.IsEmpty, Is.True);
        }
    }

    [TestFixture]
    public class EnumeratorVersionChecks
    {
        private const string ExpectedMessage = "Collection was modified; enumeration operation may not execute.";

        [Test]
        public void SmallEnum_MutatingDuringForeach_ThrowsAcrossAllEnumerators()
        {
            AssertAllEnumeratorsThrowOnMutation(() => new EnumMap<SmallEnum, int> { [A] = 1, [B] = 2 }, m => m.Add(C, 3));
            AssertAllEnumeratorsThrowOnMutation(() => new EnumMap<SmallEnum, int> { [A] = 1 }, m => m.Add(B, 2));
            AssertAllEnumeratorsThrowOnMutation(() => new EnumMap<SmallEnum, int> { [A] = 1, [B] = 2 }, m => m.TryAdd(C, 3));
            AssertAllEnumeratorsThrowOnMutation(() => new EnumMap<SmallEnum, int> { [A] = 1, [B] = 2 }, m => m[C] = 3);
            AssertAllEnumeratorsThrowOnMutation(() => new EnumMap<SmallEnum, int> { [A] = 1, [B] = 2 }, m => m[A] = 99);
            AssertAllEnumeratorsThrowOnMutation(() => new EnumMap<SmallEnum, int> { [A] = 1, [B] = 2 }, m => m[A] = 1);
            AssertAllEnumeratorsThrowOnMutation(() => new EnumMap<SmallEnum, int> { [A] = 1, [B] = 2 }, m => m.Remove(A));
            AssertAllEnumeratorsThrowOnMutation(() => new EnumMap<SmallEnum, int> { [A] = 1, [B] = 2 }, m => m.Remove(A, out _));
            AssertAllEnumeratorsThrowOnMutation(() => new EnumMap<SmallEnum, int> { [A] = 1, [B] = 2 }, m => ((ICollection<KeyValuePair<SmallEnum, int>>)m).Remove(new KeyValuePair<SmallEnum, int>(A, 1)));
            AssertAllEnumeratorsThrowOnMutation(() => new EnumMap<SmallEnum, int> { [A] = 1, [B] = 2 }, m => m.Clear());
        }

        [Test]
        public void LargeEnum_MutatingDuringForeach_ThrowsAcrossAllEnumerators()
        {
            AssertAllEnumeratorsThrowOnMutation(() => new EnumMap<LargeEnum, int> { [E00] = 1, [E64] = 2 }, m => m.Add(E69, 3));
            AssertAllEnumeratorsThrowOnMutation(() => new EnumMap<LargeEnum, int> { [E64] = 2 }, m => m.Add(E00, 1));
            AssertAllEnumeratorsThrowOnMutation(() => new EnumMap<LargeEnum, int> { [E00] = 1, [E64] = 2 }, m => m.TryAdd(E69, 3));
            AssertAllEnumeratorsThrowOnMutation(() => new EnumMap<LargeEnum, int> { [E00] = 1, [E64] = 2 }, m => m[E69] = 3);
            AssertAllEnumeratorsThrowOnMutation(() => new EnumMap<LargeEnum, int> { [E00] = 1, [E64] = 2 }, m => m[E64] = 99);
            AssertAllEnumeratorsThrowOnMutation(() => new EnumMap<LargeEnum, int> { [E00] = 1, [E64] = 2 }, m => m.Remove(E00));
            AssertAllEnumeratorsThrowOnMutation(() => new EnumMap<LargeEnum, int> { [E00] = 1, [E64] = 2 }, m => m.Remove(E64, out _));
            AssertAllEnumeratorsThrowOnMutation(() => new EnumMap<LargeEnum, int> { [E00] = 1, [E64] = 2 }, m => ((ICollection<KeyValuePair<LargeEnum, int>>)m).Remove(new KeyValuePair<LargeEnum, int>(E64, 2)));
            AssertAllEnumeratorsThrowOnMutation(() => new EnumMap<LargeEnum, int> { [E00] = 1, [E64] = 2 }, m => m.Clear());
        }

        [Test]
        public void Reset_ThrowsWhenModified_AndSucceedsWhenUnmodified_AcrossAllEnumerators()
        {
            AssertResetBehavior(() => new EnumMap<SmallEnum, int> { [A] = 1, [B] = 2 }, m => m.Add(C, 3));
            AssertResetBehavior(() => new EnumMap<LargeEnum, int> { [E00] = 1, [E64] = 2 }, m => m.Add(E69, 3));
        }

        [Test]
        public void NoOpMutations_DoNotThrowAcrossAllEnumerators()
        {
            AssertNoOpMutations(
                () => new EnumMap<SmallEnum, int> { [A] = 1, [B] = 2 },
                m =>
                {
                    Assert.That(m.TryAdd(A, 99), Is.False);
                    Assert.That(m.Remove(C), Is.False);
                    Assert.That(m.Remove((SmallEnum)999), Is.False);
                    Assert.That(m.Remove(C, out _), Is.False);
                    Assert.That(((ICollection<KeyValuePair<SmallEnum, int>>)m).Remove(new KeyValuePair<SmallEnum, int>(C, 3)), Is.False);
                    Assert.That(((ICollection<KeyValuePair<SmallEnum, int>>)m).Remove(new KeyValuePair<SmallEnum, int>(A, 999)), Is.False);
                });

            AssertNoOpMutations(
                () => new EnumMap<LargeEnum, int> { [E00] = 1, [E64] = 2 },
                m =>
                {
                    Assert.That(m.TryAdd(E64, 99), Is.False);
                    Assert.That(m.Remove(E69), Is.False);
                    Assert.That(m.Remove((LargeEnum)(-1)), Is.False);
                    Assert.That(m.Remove(E69, out _), Is.False);
                    Assert.That(((ICollection<KeyValuePair<LargeEnum, int>>)m).Remove(new KeyValuePair<LargeEnum, int>(E69, 3)), Is.False);
                    Assert.That(((ICollection<KeyValuePair<LargeEnum, int>>)m).Remove(new KeyValuePair<LargeEnum, int>(E64, 999)), Is.False);
                });
        }

        [Test]
        public void DefaultEnumerators_MoveNextReturnsFalse_AndResetDoesNotThrow()
        {
            var smallMap = default(EnumMap<SmallEnum, int>.Enumerator);
            var smallKeys = default(EnumMap<SmallEnum, int>.KeyCollection.Enumerator);
            var smallValues = default(EnumMap<SmallEnum, int>.ValueCollection.Enumerator);
            Assert.That(smallMap.MoveNext(), Is.False);
            Assert.That(smallKeys.MoveNext(), Is.False);
            Assert.That(smallValues.MoveNext(), Is.False);
            Assert.DoesNotThrow(() => smallMap.Reset());
            Assert.DoesNotThrow(() => smallKeys.Reset());
            Assert.DoesNotThrow(() => smallValues.Reset());

            var largeMap = default(EnumMap<LargeEnum, int>.Enumerator);
            var largeKeys = default(EnumMap<LargeEnum, int>.KeyCollection.Enumerator);
            var largeValues = default(EnumMap<LargeEnum, int>.ValueCollection.Enumerator);
            Assert.That(largeMap.MoveNext(), Is.False);
            Assert.That(largeKeys.MoveNext(), Is.False);
            Assert.That(largeValues.MoveNext(), Is.False);
            Assert.DoesNotThrow(() => largeMap.Reset());
            Assert.DoesNotThrow(() => largeKeys.Reset());
            Assert.DoesNotThrow(() => largeValues.Reset());
        }

        private static void AssertAllEnumeratorsThrowOnMutation<TKey>(
            Func<EnumMap<TKey, int>> createMap,
            Action<EnumMap<TKey, int>> mutate)
            where TKey : struct, Enum
        {
            var map1 = createMap();
            var ex1 = Assert.Throws<InvalidOperationException>(() =>
            {
                foreach (var _ in map1)
                    mutate(map1);
            });
            Assert.That(ex1!.Message, Is.EqualTo(ExpectedMessage));

            var map2 = createMap();
            var ex2 = Assert.Throws<InvalidOperationException>(() =>
            {
                foreach (var _ in map2.Keys)
                    mutate(map2);
            });
            Assert.That(ex2!.Message, Is.EqualTo(ExpectedMessage));

            var map3 = createMap();
            var ex3 = Assert.Throws<InvalidOperationException>(() =>
            {
                foreach (var _ in map3.Values)
                    mutate(map3);
            });
            Assert.That(ex3!.Message, Is.EqualTo(ExpectedMessage));
        }

        private static void AssertResetBehavior<TKey>(
            Func<EnumMap<TKey, int>> createMap,
            Action<EnumMap<TKey, int>> mutate)
            where TKey : struct, Enum
        {
            var map = createMap();
            var mapEnum = map.GetEnumerator();
            var keyEnum = map.Keys.GetEnumerator();
            var valEnum = map.Values.GetEnumerator();

            Assert.That(mapEnum.MoveNext(), Is.True);
            Assert.That(keyEnum.MoveNext(), Is.True);
            Assert.That(valEnum.MoveNext(), Is.True);

            Assert.DoesNotThrow(() => mapEnum.Reset());
            Assert.DoesNotThrow(() => keyEnum.Reset());
            Assert.DoesNotThrow(() => valEnum.Reset());

            mutate(map);

            var mapEx = Assert.Throws<InvalidOperationException>(() => mapEnum.Reset());
            var keyEx = Assert.Throws<InvalidOperationException>(() => keyEnum.Reset());
            var valEx = Assert.Throws<InvalidOperationException>(() => valEnum.Reset());
            Assert.That(mapEx!.Message, Is.EqualTo(ExpectedMessage));
            Assert.That(keyEx!.Message, Is.EqualTo(ExpectedMessage));
            Assert.That(valEx!.Message, Is.EqualTo(ExpectedMessage));
        }

        private static void AssertNoOpMutations<TKey>(
            Func<EnumMap<TKey, int>> createMap,
            Action<EnumMap<TKey, int>> noOp)
            where TKey : struct, Enum
        {
            var map = createMap();
            var count = 0;
            foreach (var _ in map)
            {
                count++;
                noOp(map);
            }
            Assert.That(count, Is.EqualTo(map.Count));

            count = 0;
            foreach (var _ in map.Keys)
            {
                count++;
                noOp(map);
            }
            Assert.That(count, Is.EqualTo(map.Count));

            count = 0;
            foreach (var _ in map.Values)
            {
                count++;
                noOp(map);
            }
            Assert.That(count, Is.EqualTo(map.Count));

            var mapEnum = map.GetEnumerator();
            var keyEnum = map.Keys.GetEnumerator();
            var valEnum = map.Values.GetEnumerator();
            Assert.That(mapEnum.MoveNext(), Is.True);
            Assert.That(keyEnum.MoveNext(), Is.True);
            Assert.That(valEnum.MoveNext(), Is.True);
            noOp(map);
            Assert.DoesNotThrow(() => mapEnum.Reset());
            Assert.DoesNotThrow(() => keyEnum.Reset());
            Assert.DoesNotThrow(() => valEnum.Reset());
        }
    }
}
