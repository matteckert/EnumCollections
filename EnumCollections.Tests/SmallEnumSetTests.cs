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
public class SmallEnumSetTests
{
    public enum SparseEnum : long
    {
        Min = long.MinValue,
        NegThousand = -1000,
        Zero = 0,
        Million = 1_000_000,
        Max = long.MaxValue
    }

    [Test]
    public void SizeOf_IsEightBytes()
    {
        Assert.That(Unsafe.SizeOf<SmallEnumSet<SmallEnum>>(), Is.EqualTo(8));
        Assert.That(Unsafe.SizeOf<SmallEnumSet<SignedEnum>>(), Is.EqualTo(8));
        Assert.That(Unsafe.SizeOf<SmallEnumSet<EmptyEnum>>(), Is.EqualTo(8));
        Assert.That(Unsafe.SizeOf<SmallEnumSet<Exact64Enum>>(), Is.EqualTo(8));
        Assert.That(Unsafe.SizeOf<SmallEnumSet<AliasedOver64Enum>>(), Is.EqualTo(8));
        Assert.That(Unsafe.SizeOf<SmallEnumSet<SparseEnum>>(), Is.EqualTo(8));
    }

    [Test]
    public void ConstructorsAndFactories_SmallEnum()
    {
        var emptyDefault = default(SmallEnumSet<SmallEnum>);
        var emptyCtor = new SmallEnumSet<SmallEnum>();
        var emptyProp = SmallEnumSet<SmallEnum>.Empty;
        var noneOf = SmallEnumSet.NoneOf<SmallEnum>();
        SmallEnumSet<SmallEnum> emptyExpr = [];

        Assert.That(emptyDefault.IsEmpty, Is.True);
        Assert.That(emptyDefault.Count, Is.EqualTo(0));
        Assert.That(emptyCtor, Is.EqualTo(emptyDefault));
        Assert.That(emptyProp, Is.EqualTo(emptyDefault));
        Assert.That(noneOf, Is.EqualTo(emptyDefault));
        Assert.That(emptyExpr, Is.EqualTo(emptyDefault));

        var allProp = SmallEnumSet<SmallEnum>.All;
        var allOf = SmallEnumSet.AllOf<SmallEnum>();
        Assert.That(allProp, Is.EqualTo(allOf));
        Assert.That(allProp.Count, Is.EqualTo(3));
        Assert.That(allProp.IsEmpty, Is.False);
        Assert.That(allProp.ToList(), Is.EqualTo(new[] { B, C, A }));

        var fromSpanCtor = new SmallEnumSet<SmallEnum>(A, B, D);
        var fromOfSpan = SmallEnumSet.Of(A, B);
        var fromOfEnumerable = SmallEnumSet.Of((IEnumerable<SmallEnum>)new List<SmallEnum> { B, A });
        var fromEnumerableArray = new SmallEnumSet<SmallEnum>((IEnumerable<SmallEnum>)new[] { A, D });
        var fromEnumerableIterator = new SmallEnumSet<SmallEnum>(new[] { A, B }.Select(x => x));
        SmallEnumSet<SmallEnum> fromCollectionExpr = [A, B];

        Assert.That(fromSpanCtor.Count, Is.EqualTo(2));
        Assert.That(fromSpanCtor, Is.EqualTo(fromOfSpan));
        Assert.That(fromSpanCtor, Is.EqualTo(fromOfEnumerable));
        Assert.That(fromSpanCtor, Is.EqualTo(fromEnumerableArray));
        Assert.That(fromSpanCtor, Is.EqualTo(fromEnumerableIterator));
        Assert.That(fromSpanCtor, Is.EqualTo(fromCollectionExpr));

        // Fast paths in IEnumerable<T> constructor
        var fromSmallSet = new SmallEnumSet<SmallEnum>((IEnumerable<SmallEnum>)fromOfSpan);
        var fromEnumSet = new SmallEnumSet<SmallEnum>(EnumSet.Of(A, B));
        var fromReadOnlyEnumSet = new SmallEnumSet<SmallEnum>(EnumSet.Of(A, B).AsReadOnly());
        Assert.That(fromSmallSet, Is.EqualTo(fromOfSpan));
        Assert.That(fromEnumSet, Is.EqualTo(fromOfSpan));
        Assert.That(fromReadOnlyEnumSet, Is.EqualTo(fromOfSpan));

        // ComplementOf
        var comp = SmallEnumSet.ComplementOf(fromOfSpan);
        Assert.That(comp.ToList(), Is.EqualTo(new[] { C }));
        Assert.That(SmallEnumSet.ComplementOf(comp), Is.EqualTo(fromOfSpan));
    }

    [Test]
    public void Constructors_InvalidArguments_Throw()
    {
        Assert.That(() => new SmallEnumSet<SmallEnum>((IEnumerable<SmallEnum>)null!), Throws.ArgumentNullException);
        Assert.That(() => SmallEnumSet.Of((IEnumerable<SmallEnum>)null!), Throws.ArgumentNullException);

        Assert.That(() => new SmallEnumSet<SmallEnum>((SmallEnum)42), Throws.TypeOf<ArgumentOutOfRangeException>());
        Assert.That(() => SmallEnumSet.Of((SmallEnum)42), Throws.TypeOf<ArgumentOutOfRangeException>());
        Assert.That(() => new SmallEnumSet<SmallEnum>((IEnumerable<SmallEnum>)new[] { (SmallEnum)42 }), Throws.TypeOf<ArgumentOutOfRangeException>());
        Assert.That(() => new SmallEnumSet<SmallEnum>(new List<SmallEnum> { (SmallEnum)42 }), Throws.TypeOf<ArgumentOutOfRangeException>());
        Assert.That(() => new SmallEnumSet<SmallEnum>(new[] { (SmallEnum)42 }.Select(x => x)), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public void AddRemoveContains_AreImmutableAndHandleAliasesAndUndefined()
    {
        var s0 = SmallEnumSet<SmallEnum>.Empty;
        var s1 = s0.Add(B);
        var s2 = s1.Add(D); // D is alias of B
        var s3 = s2.Add(A);

        Assert.That(s0.IsEmpty, Is.True);
        Assert.That(s1.Count, Is.EqualTo(1));
        Assert.That(s2, Is.EqualTo(s1));
        Assert.That(s3.Count, Is.EqualTo(2));

        Assert.That(s3.Contains(B), Is.True);
        Assert.That(s3.Contains(D), Is.True);
        Assert.That(s3.Contains(A), Is.True);
        Assert.That(s3.Contains(C), Is.False);
        Assert.That(s3.Contains((SmallEnum)12345), Is.False);

        // Add undefined throws
        Assert.That(() => s3.Add((SmallEnum)12345), Throws.TypeOf<ArgumentOutOfRangeException>());

        // Remove present, alias, absent, undefined
        var removedAlias = s3.Remove(D);
        Assert.That(removedAlias.Count, Is.EqualTo(1));
        Assert.That(removedAlias.Contains(B), Is.False);
        Assert.That(removedAlias.Contains(A), Is.True);
        Assert.That(s3.Count, Is.EqualTo(2)); // original unchanged

        var removedAbsent = s3.Remove(C);
        Assert.That(removedAbsent, Is.EqualTo(s3));

        var removedUndefined = s3.Remove((SmallEnum)12345);
        Assert.That(removedUndefined, Is.EqualTo(s3));
    }

    [Test]
    public void SetAlgebraAndOperators_WorkCorrectly()
    {
        var ab = SmallEnumSet.Of(A, B);
        var bc = SmallEnumSet.Of(B, C);

        Assert.That(ab.Union(bc), Is.EqualTo(SmallEnumSet.Of(A, B, C)));
        Assert.That(ab | bc, Is.EqualTo(SmallEnumSet.Of(A, B, C)));

        Assert.That(ab.Intersect(bc), Is.EqualTo(SmallEnumSet.Of(B)));
        Assert.That(ab & bc, Is.EqualTo(SmallEnumSet.Of(B)));

        Assert.That(ab.Except(bc), Is.EqualTo(SmallEnumSet.Of(A)));
        Assert.That(ab - bc, Is.EqualTo(SmallEnumSet.Of(A)));

        Assert.That(ab.SymmetricExcept(bc), Is.EqualTo(SmallEnumSet.Of(A, C)));
        Assert.That(ab ^ bc, Is.EqualTo(SmallEnumSet.Of(A, C)));

        Assert.That(ab.Complement(), Is.EqualTo(SmallEnumSet.Of(C)));
        Assert.That(~ab, Is.EqualTo(SmallEnumSet.Of(C)));
        Assert.That(~~ab, Is.EqualTo(ab));
        Assert.That(~SmallEnumSet<SmallEnum>.Empty, Is.EqualTo(SmallEnumSet<SmallEnum>.All));
        Assert.That(~SmallEnumSet<SmallEnum>.All, Is.EqualTo(SmallEnumSet<SmallEnum>.Empty));
    }

    [Test]
    public void Range_WorksAcrossEnumTypesAndValidatesArguments()
    {
        Assert.That(SmallEnumSet.Range(B, B).ToList(), Is.EqualTo(new[] { B }));
        Assert.That(SmallEnumSet.Range(B, C).ToList(), Is.EqualTo(new[] { B, C }));
        Assert.That(SmallEnumSet.Range(D, A).ToList(), Is.EqualTo(new[] { B, C, A }));
        Assert.That(SmallEnumSet<SmallEnum>.Range(B, A), Is.EqualTo(SmallEnumSet<SmallEnum>.All));

        Assert.That(
            SmallEnumSet.Range(SignedEnum.NegOne, SignedEnum.PosOne).ToList(),
            Is.EqualTo(new[] { SignedEnum.NegOne, SignedEnum.Zero, SignedEnum.PosOne }));

        Assert.That(
            SmallEnumSet.Range(SparseEnum.NegThousand, SparseEnum.Million).ToList(),
            Is.EqualTo(new[] { SparseEnum.NegThousand, SparseEnum.Zero, SparseEnum.Million }));

        var full64 = SmallEnumSet.Range(Exact64Enum.V00, Exact64Enum.V63);
        Assert.That(full64.Count, Is.EqualTo(64));
        Assert.That(full64, Is.EqualTo(SmallEnumSet<Exact64Enum>.All));

        var partial64 = SmallEnumSet.Range(Exact64Enum.V60, Exact64Enum.V63);
        Assert.That(partial64.ToList(), Is.EqualTo(new[] { Exact64Enum.V60, Exact64Enum.V61, Exact64Enum.V62, Exact64Enum.V63 }));

        var exUndefinedFrom = Assert.Throws<ArgumentOutOfRangeException>(() => SmallEnumSet.Range((SmallEnum)42, A));
        Assert.That(exUndefinedFrom!.ParamName, Is.EqualTo("from"));

        var exUndefinedTo = Assert.Throws<ArgumentOutOfRangeException>(() => SmallEnumSet.Range(B, (SmallEnum)42));
        Assert.That(exUndefinedTo!.ParamName, Is.EqualTo("to"));

        var exInverted = Assert.Throws<ArgumentOutOfRangeException>(() => SmallEnumSet.Range(A, B));
        Assert.That(exInverted!.ParamName, Is.EqualTo("from"));

        var exInvertedSigned = Assert.Throws<ArgumentOutOfRangeException>(() => SmallEnumSet.Range(SignedEnum.PosOne, SignedEnum.NegOne));
        Assert.That(exInvertedSigned!.ParamName, Is.EqualTo("from"));

        var exEmpty = Assert.Throws<ArgumentOutOfRangeException>(() => SmallEnumSet.Range((EmptyEnum)0, (EmptyEnum)0));
        Assert.That(exEmpty!.ParamName, Is.EqualTo("from"));
    }

    [Test]
    public void EnumSetConversionsAndInterop()
    {
        var mutable = EnumSet.Of(A, B);
        var small1 = SmallEnumSet<SmallEnum>.FromEnumSet(mutable);
        var small2 = mutable.ToSmallEnumSet();

        Assert.That(small1, Is.EqualTo(SmallEnumSet.Of(A, B)));
        Assert.That(small2, Is.EqualTo(small1));

        // Mutating original EnumSet does not affect SmallEnumSet
        mutable.Add(C);
        Assert.That(small1.Contains(C), Is.False);
        Assert.That(small1.Count, Is.EqualTo(2));

        // ToEnumSet produces detached mutable EnumSet
        var backToMutable = small1.ToEnumSet();
        Assert.That(backToMutable.SetEquals(new[] { A, B }), Is.True);
        backToMutable.Add(C);
        Assert.That(small1.Contains(C), Is.False);
        Assert.That(backToMutable.Count, Is.EqualTo(3));

        // EnumSet interop with SmallEnumSet via IEnumBitmask<T>
        var target = EnumSet.Of(A);
        target.UnionWith(SmallEnumSet.Of(B));
        Assert.That(target.SetEquals(SmallEnumSet.Of(A, B)), Is.True);
        target.IntersectWith(SmallEnumSet.Of(B, C));
        Assert.That(target.SetEquals(SmallEnumSet.Of(B)), Is.True);
        target.SymmetricExceptWith(SmallEnumSet.Of(B, C));
        Assert.That(target.SetEquals(SmallEnumSet.Of(C)), Is.True);
        target.ExceptWith(SmallEnumSet.Of(C));
        Assert.That(target, Is.Empty);

        var copyFromSmall = new EnumSet<SmallEnum>(SmallEnumSet.Of(A, C));
        Assert.That(copyFromSmall.ToList(), Is.EqualTo(new[] { C, A }));

        Assert.That(() => SmallEnumSet<SmallEnum>.FromEnumSet(null!), Throws.ArgumentNullException);
    }

    [Test]
    public void CopyTo_WritesAscendingOrderAndValidatesArguments()
    {
        var set = SmallEnumSet.Of(A, B);
        var dest = new SmallEnum[4];
        set.CopyTo(dest, 1);

        Assert.That(dest[0], Is.EqualTo(default(SmallEnum)));
        Assert.That(dest[1], Is.EqualTo(B));
        Assert.That(dest[2], Is.EqualTo(A));
        Assert.That(dest[3], Is.EqualTo(default(SmallEnum)));

        Assert.That(() => set.CopyTo(null!, 0), Throws.ArgumentNullException);
        Assert.That(() => set.CopyTo(dest, -1), Throws.TypeOf<ArgumentOutOfRangeException>());
        Assert.That(() => set.CopyTo(new SmallEnum[1], 0), Throws.ArgumentException);
        Assert.That(() => set.CopyTo(new SmallEnum[2], 1), Throws.ArgumentException);
    }

    [Test]
    public void ReadOnlySetComparisons_AllOverloadsAndOtherTypes()
    {
        var ab = SmallEnumSet.Of(A, B);
        var abCopy = SmallEnumSet.Of(D, A);
        var bOnly = SmallEnumSet.Of(B);
        var abc = SmallEnumSet.Of(A, B, C);
        var cOnly = SmallEnumSet.Of(C);

        // Direct SmallEnumSet<T> overloads
        Assert.That(ab.SetEquals(abCopy), Is.True);
        Assert.That(ab.SetEquals(bOnly), Is.False);
        Assert.That(ab.Overlaps(bOnly), Is.True);
        Assert.That(ab.Overlaps(cOnly), Is.False);
        Assert.That(ab.IsSubsetOf(abCopy), Is.True);
        Assert.That(ab.IsSubsetOf(abc), Is.True);
        Assert.That(ab.IsSubsetOf(bOnly), Is.False);
        Assert.That(ab.IsProperSubsetOf(abc), Is.True);
        Assert.That(ab.IsProperSubsetOf(abCopy), Is.False);
        Assert.That(ab.IsSupersetOf(abCopy), Is.True);
        Assert.That(ab.IsSupersetOf(bOnly), Is.True);
        Assert.That(ab.IsSupersetOf(abc), Is.False);
        Assert.That(ab.IsProperSupersetOf(bOnly), Is.True);
        Assert.That(ab.IsProperSupersetOf(abCopy), Is.False);

        // IEnumerable<T> overloads across SmallEnumSet, EnumSet, ReadOnlyEnumSet, array, List, iterator
        IEnumerable<SmallEnum>[] equalSources =
        [
            abCopy,
            EnumSet.Of(A, B),
            EnumSet.Of(A, B).AsReadOnly(),
            new[] { B, D, A },
            new List<SmallEnum> { A, B },
            new[] { A, B }.Select(x => x)
        ];

        foreach (var src in equalSources)
        {
            Assert.That(ab.SetEquals(src), Is.True);
            Assert.That(ab.Overlaps(src), Is.True);
            Assert.That(ab.IsSubsetOf(src), Is.True);
            Assert.That(ab.IsProperSubsetOf(src), Is.False);
            Assert.That(ab.IsSupersetOf(src), Is.True);
            Assert.That(ab.IsProperSupersetOf(src), Is.False);
        }

        // Undefined values in other sequence
        var withUndefined = new[] { A, B, (SmallEnum)999 };
        Assert.That(ab.SetEquals(withUndefined), Is.False);
        Assert.That(ab.Overlaps(withUndefined), Is.True);
        Assert.That(ab.IsSubsetOf(withUndefined), Is.True);
        Assert.That(ab.IsProperSubsetOf(withUndefined), Is.True);
        Assert.That(ab.IsSupersetOf(withUndefined), Is.False);
        Assert.That(ab.IsProperSupersetOf(withUndefined), Is.False);

        // Null checks
        Assert.That(() => ab.SetEquals(null!), Throws.ArgumentNullException);
        Assert.That(() => ab.Overlaps(null!), Throws.ArgumentNullException);
        Assert.That(() => ab.IsSubsetOf(null!), Throws.ArgumentNullException);
        Assert.That(() => ab.IsProperSubsetOf(null!), Throws.ArgumentNullException);
        Assert.That(() => ab.IsSupersetOf(null!), Throws.ArgumentNullException);
        Assert.That(() => ab.IsProperSupersetOf(null!), Throws.ArgumentNullException);
    }

    [Test]
    public void ValueEquality_HashCode_AndDictionaryHashSetKeys()
    {
        var s1 = SmallEnumSet.Of(A, B);
        var s2 = SmallEnumSet.Of(D, A);
        var s3 = SmallEnumSet.Of(A, C);

        Assert.That(s1.Equals(s2), Is.True);
        Assert.That(s1.Equals((object)s2), Is.True);
        Assert.That(s1 == s2, Is.True);
        Assert.That(s1 != s2, Is.False);
        Assert.That(s1.GetHashCode(), Is.EqualTo(s2.GetHashCode()));

        Assert.That(s1.Equals(s3), Is.False);
        Assert.That(s1.Equals((object)s3), Is.False);
        Assert.That(s1 == s3, Is.False);
        Assert.That(s1 != s3, Is.True);

        Assert.That(s1.Equals((object?)null), Is.False);
        Assert.That(s1.Equals("not a set"), Is.False);

        var dict = new Dictionary<SmallEnumSet<SmallEnum>, string>
        {
            [s1] = "ab",
            [s3] = "ac"
        };

        Assert.That(dict[s2], Is.EqualTo("ab"));
        Assert.That(dict.ContainsKey(SmallEnumSet.Of(A, B)), Is.True);
        Assert.That(dict.ContainsKey(SmallEnumSet<SmallEnum>.Empty), Is.False);

        var hashSet = new HashSet<SmallEnumSet<SmallEnum>> { s1, s2, s3 };
        Assert.That(hashSet.Count, Is.EqualTo(2));
        Assert.That(hashSet.Contains(SmallEnumSet.Of(B, A)), Is.True);
    }

    [Test]
    public void Enumeration_Order_Reset_CachedCurrent_AndDefaultEnumerator()
    {
        var set = SmallEnumSet.Of(A, B, C);
        var expected = new[] { B, C, A };

        var list = new List<SmallEnum>();
        foreach (var item in set)
            list.Add(item);
        Assert.That(list, Is.EqualTo(expected));

        Assert.That(((IEnumerable<SmallEnum>)set).ToList(), Is.EqualTo(expected));
        Assert.That(((IEnumerable)set).Cast<SmallEnum>().ToList(), Is.EqualTo(expected));

        // Reset and repeated Current reads
        using var enumerator = set.GetEnumerator();
        Assert.That(enumerator.MoveNext(), Is.True);
        Assert.That(enumerator.Current, Is.EqualTo(B));
        Assert.That(enumerator.Current, Is.EqualTo(B));
        Assert.That(((IEnumerator)enumerator).Current, Is.EqualTo(B));
        Assert.That(enumerator.MoveNext(), Is.True);
        Assert.That(enumerator.Current, Is.EqualTo(C));

        enumerator.Reset();
        var afterReset = new List<SmallEnum>();
        while (enumerator.MoveNext())
            afterReset.Add(enumerator.Current);
        Assert.That(afterReset, Is.EqualTo(expected));

        // default(Enumerator) is safe
        var def = default(SmallEnumSet<SmallEnum>.Enumerator);
        Assert.That(def.MoveNext(), Is.False);
        Assert.That(def.Current, Is.EqualTo(default(SmallEnum)));
        Assert.DoesNotThrow(() => def.Reset());
        Assert.DoesNotThrow(() => def.Dispose());
    }

    [Test]
    public void SpecialEnums_Empty_Signed_Sparse_Exact64_AliasedOver64()
    {
        // EmptyEnum
        var emptyAll = SmallEnumSet<EmptyEnum>.All;
        Assert.That(emptyAll.IsEmpty, Is.True);
        Assert.That(emptyAll.Count, Is.EqualTo(0));
        Assert.That(~emptyAll, Is.EqualTo(SmallEnumSet<EmptyEnum>.Empty));
        Assert.That(emptyAll.Contains((EmptyEnum)0), Is.False);
        Assert.That(emptyAll.ToList(), Is.Empty);

        // SignedEnum
        var signed = SmallEnumSet.Of(SignedEnum.PosTwo, SignedEnum.NegTwo, SignedEnum.Zero);
        Assert.That(signed.ToList(), Is.EqualTo(new[] { SignedEnum.NegTwo, SignedEnum.Zero, SignedEnum.PosTwo }));
        Assert.That((~signed).ToList(), Is.EqualTo(new[] { SignedEnum.NegOne, SignedEnum.PosOne }));

        // SparseEnum (long, Dictionary lookup mode)
        var sparse = SmallEnumSet.Of(SparseEnum.Max, SparseEnum.Min, SparseEnum.Zero);
        Assert.That(sparse.ToList(), Is.EqualTo(new[] { SparseEnum.Min, SparseEnum.Zero, SparseEnum.Max }));
        Assert.That((~sparse).ToList(), Is.EqualTo(new[] { SparseEnum.NegThousand, SparseEnum.Million }));

        // Exact64Enum (64 distinct values)
        var all64 = SmallEnumSet<Exact64Enum>.All;
        Assert.That(all64.Count, Is.EqualTo(64));
        Assert.That(all64.Contains(Exact64Enum.V00), Is.True);
        Assert.That(all64.Contains(Exact64Enum.V63), Is.True);
        Assert.That((~all64).IsEmpty, Is.True);

        var ends64 = SmallEnumSet.Of(Exact64Enum.V63, Exact64Enum.V00);
        Assert.That(ends64.Count, Is.EqualTo(2));
        Assert.That(ends64.ToList(), Is.EqualTo(new[] { Exact64Enum.V00, Exact64Enum.V63 }));
        Assert.That((~ends64).Count, Is.EqualTo(62));
        Assert.That(ends64.Remove(Exact64Enum.V63).ToList(), Is.EqualTo(new[] { Exact64Enum.V00 }));

        // AliasedOver64Enum (70 names, 60 distinct values -> valid!)
        var aliased = SmallEnumSet.Of(AliasedOver64Enum.Alias00, AliasedOver64Enum.M59);
        Assert.That(aliased.Count, Is.EqualTo(2));
        Assert.That(aliased.Contains(AliasedOver64Enum.M00), Is.True);
        Assert.That(SmallEnumSet<AliasedOver64Enum>.All.Count, Is.EqualTo(60));
    }

    [Test]
    public void LargeEnum_ThrowsNotSupportedExceptionEverywhere()
    {
        // Constructors
        Assert.That(() => new SmallEnumSet<LargeEnum>(), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => new SmallEnumSet<LargeEnum>(E00), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => new SmallEnumSet<LargeEnum>((IEnumerable<LargeEnum>)new[] { E00 }), Throws.TypeOf<NotSupportedException>());

        // Static properties & factories
        Assert.That(() => SmallEnumSet<LargeEnum>.Empty, Throws.TypeOf<NotSupportedException>());
        Assert.That(() => SmallEnumSet<LargeEnum>.All, Throws.TypeOf<NotSupportedException>());
        Assert.That(() => SmallEnumSet.NoneOf<LargeEnum>(), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => SmallEnumSet.AllOf<LargeEnum>(), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => SmallEnumSet.Of(E00), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => SmallEnumSet.Of((IEnumerable<LargeEnum>)new[] { E00 }), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => SmallEnumSet.Create<LargeEnum>([E00]), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => SmallEnumSet.Range(E00, E01), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => SmallEnumSet<LargeEnum>.Range(E00, E01), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => SmallEnumSet.ComplementOf(default(SmallEnumSet<LargeEnum>)), Throws.TypeOf<NotSupportedException>());
        Assert.That(() =>
        {
            SmallEnumSet<LargeEnum> _ = [E00];
        }, Throws.TypeOf<NotSupportedException>());

        var largeEnumSet = EnumSet.Of(E00, E64);
        Assert.That(() => SmallEnumSet<LargeEnum>.FromEnumSet(largeEnumSet), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => largeEnumSet.ToSmallEnumSet(), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => SmallEnumSet<LargeEnum>.FromEnumSet(null!), Throws.ArgumentNullException);

        // default(SmallEnumSet<LargeEnum>) instance members
        var def = default(SmallEnumSet<LargeEnum>);
        Assert.That(() => def.Count, Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.IsEmpty, Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.Contains(E00), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.Add(E00), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.Remove(E00), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.Union(def), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.Intersect(def), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.Except(def), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.SymmetricExcept(def), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.Complement(), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def | def, Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def & def, Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def - def, Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def ^ def, Throws.TypeOf<NotSupportedException>());
        Assert.That(() => ~def, Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.CopyTo(new LargeEnum[1], 0), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.ToEnumSet(), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.SetEquals(def), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.SetEquals((IEnumerable<LargeEnum>)largeEnumSet), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.Overlaps(def), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.Overlaps((IEnumerable<LargeEnum>)largeEnumSet), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.IsSubsetOf(def), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.IsSubsetOf((IEnumerable<LargeEnum>)largeEnumSet), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.IsProperSubsetOf(def), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.IsProperSubsetOf((IEnumerable<LargeEnum>)largeEnumSet), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.IsSupersetOf(def), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.IsSupersetOf((IEnumerable<LargeEnum>)largeEnumSet), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.IsProperSupersetOf(def), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.IsProperSupersetOf((IEnumerable<LargeEnum>)largeEnumSet), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.Equals(def), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.Equals((object?)null), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.GetHashCode(), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.ToString(), Throws.TypeOf<NotSupportedException>());
        var def2 = default(SmallEnumSet<LargeEnum>);
        Assert.That(() => def == def2, Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def != def2, Throws.TypeOf<NotSupportedException>());
        Assert.That(() => def.GetEnumerator(), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => ((IEnumerable<LargeEnum>)def).GetEnumerator(), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => ((IEnumerable)def).GetEnumerator(), Throws.TypeOf<NotSupportedException>());
    }

    private sealed record SmallEnumRecord(string Name, SmallEnumSet<SmallEnum> Tags);

    [Test]
    public void ToString_FormatsEmptySingleMultipleAscendingAliasAndRecord()
    {
        var emptyDefault = default(SmallEnumSet<SmallEnum>);
        var emptyStatic = SmallEnumSet<SmallEnum>.Empty;
        var emptyEnum = SmallEnumSet<EmptyEnum>.Empty;

        Assert.That(emptyDefault.ToString(), Is.EqualTo("[]"));
        Assert.That(emptyStatic.ToString(), Is.EqualTo("[]"));
        Assert.That(emptyEnum.ToString(), Is.EqualTo("[]"));
        Assert.That(ReferenceEquals(emptyDefault.ToString(), "[]"), Is.True);

        // Single element
        Assert.That(SmallEnumSet.Of(A).ToString(), Is.EqualTo("[A]"));
        Assert.That(SmallEnumSet.Of(B).ToString(), Is.EqualTo($"[{B}]"));

        // Multi-element in ascending numerical order regardless of insertion order
        Assert.That(SmallEnumSet.Of(A, C, B).ToString(), Is.EqualTo($"[{B}, C, A]"));

        // Alias deduplication (D == B == 1)
        Assert.That(SmallEnumSet.Of(B, D).ToString(), Is.EqualTo($"[{B}]"));
        Assert.That(SmallEnumSet.Of(A, D).ToString(), Is.EqualTo($"[{B}, A]"));

        // Signed negative and positive values in ascending order
        Assert.That(
            SmallEnumSet.Of(SignedEnum.PosTwo, SignedEnum.NegTwo, SignedEnum.Zero).ToString(),
            Is.EqualTo("[NegTwo, Zero, PosTwo]"));

        // 64-element boundary (bit 0 and bit 63)
        Assert.That(
            SmallEnumSet.Of(Exact64Enum.V63, Exact64Enum.V00).ToString(),
            Is.EqualTo("[V00, V63]"));

        // Synthesized record.ToString() formatting
        var populatedRecord = new SmallEnumRecord("birds", [A, B]);
        Assert.That(populatedRecord.ToString(), Is.EqualTo($"SmallEnumRecord {{ Name = birds, Tags = [{B}, A] }}"));

        var emptyRecord = new SmallEnumRecord("none", []);
        Assert.That(emptyRecord.ToString(), Is.EqualTo("SmallEnumRecord { Name = none, Tags = [] }"));
    }

    [Test]
    public void Construction_SetOperations_AndForeach_AllocateZeroBytes()
    {
        // Warm up JIT / static metadata
        _ = MeasureSmallEnumWorkflow();
        _ = MeasureExact64Foreach(SmallEnumSet<Exact64Enum>.All);

        Assert.That(MeasureSmallEnumWorkflow(), Is.EqualTo(0));
        Assert.That(MeasureExact64Foreach(SmallEnumSet<Exact64Enum>.All), Is.EqualTo(0));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long MeasureSmallEnumWorkflow()
    {
        ReadOnlySpan<SmallEnum> abSpan = stackalloc SmallEnum[] { A, B };
        ReadOnlySpan<SmallEnum> bcSpan = stackalloc SmallEnum[] { B, C };
        ReadOnlySpan<SmallEnum> cSpan = stackalloc SmallEnum[] { C };
        ReadOnlySpan<SmallEnum> acSpan = stackalloc SmallEnum[] { A, C };
        ReadOnlySpan<SmallEnum> aSpan = stackalloc SmallEnum[] { A };

        var before = GC.GetAllocatedBytesForCurrentThread();

        var a = new SmallEnumSet<SmallEnum>(abSpan);
        var b = SmallEnumSet.Of(bcSpan);
        var range = SmallEnumSet.Range(B, C);
        var combined = ((a | b) & ~SmallEnumSet<SmallEnum>.Empty) - SmallEnumSet.Of(cSpan);
        combined = (combined ^ range).Add(A).Remove(B);

        var check = combined.SetEquals(SmallEnumSet.Of(acSpan))
            && combined.Overlaps(a)
            && combined.IsSubsetOf(SmallEnumSet<SmallEnum>.All)
            && combined.IsProperSubsetOf(SmallEnumSet<SmallEnum>.All)
            && combined.IsSupersetOf(SmallEnumSet.Of(aSpan))
            && combined.IsProperSupersetOf(SmallEnumSet.Of(aSpan));

        var sum = 0;
        foreach (var item in combined)
            sum += (int)item;

        var after = GC.GetAllocatedBytesForCurrentThread();

        if (!check || sum == 0)
            throw new InvalidOperationException();

        return after - before;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long MeasureExact64Foreach(SmallEnumSet<Exact64Enum> set)
    {
        var sum = 0;
        var before = GC.GetAllocatedBytesForCurrentThread();
        foreach (var item in set)
            sum += (int)item;
        var after = GC.GetAllocatedBytesForCurrentThread();
        if (sum == 0)
            throw new InvalidOperationException();
        return after - before;
    }
}
