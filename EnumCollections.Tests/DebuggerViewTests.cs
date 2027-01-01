using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using NUnit.Framework;

using static EnumCollections.Tests.EnumSetTests;
using static EnumCollections.Tests.EnumSetTests.SmallEnum;
using static EnumCollections.Tests.EnumSetTests.LargeEnum;

namespace EnumCollections.Tests;

[TestFixture]
public class DebuggerViewTests
{
    private static object CreateDebuggerProxy(object target)
    {
        var targetType = target.GetType();
        var proxyAttr = targetType.GetCustomAttribute<DebuggerTypeProxyAttribute>();
        Assert.That(proxyAttr, Is.Not.Null, $"{targetType.Name} is missing [DebuggerTypeProxy].");

        var openProxyType = Type.GetType(proxyAttr!.ProxyTypeName, throwOnError: true)!;
        var targetArgs = targetType.GetGenericArguments();
        Assert.That(
            openProxyType.GetGenericArguments().Length,
            Is.EqualTo(targetArgs.Length),
            $"Proxy generic arity mismatch for {targetType.Name}.");

        var closedProxyType = openProxyType.MakeGenericType(targetArgs);
        var proxy = Activator.CreateInstance(closedProxyType, target);
        Assert.That(proxy, Is.Not.Null);

        var itemsProperty = closedProxyType.GetProperty("Items", BindingFlags.Public | BindingFlags.Instance);
        Assert.That(itemsProperty, Is.Not.Null);
        var browsableAttr = itemsProperty!.GetCustomAttribute<DebuggerBrowsableAttribute>();
        Assert.That(browsableAttr, Is.Not.Null);
        Assert.That(browsableAttr!.State, Is.EqualTo(DebuggerBrowsableState.RootHidden));

        return proxy!;
    }

    private static TItems GetProxyItems<TItems>(object target)
    {
        var proxy = CreateDebuggerProxy(target);
        var itemsProperty = proxy.GetType().GetProperty("Items", BindingFlags.Public | BindingFlags.Instance)!;
        return (TItems)itemsProperty.GetValue(proxy)!;
    }

    [TestCase(typeof(EnumSet<>))]
    [TestCase(typeof(SmallEnumSet<>))]
    [TestCase(typeof(ReadOnlyEnumSet<>))]
    [TestCase(typeof(EnumMap<,>))]
    [TestCase(typeof(ReadOnlyEnumMap<,>))]
    [TestCase(typeof(EnumMap<,>.KeyCollection))]
    [TestCase(typeof(EnumMap<,>.ValueCollection))]
    public void CollectionType_HasDebuggerDisplayCountAttribute(Type collectionType)
    {
        var displayAttr = collectionType.GetCustomAttribute<DebuggerDisplayAttribute>();
        Assert.That(displayAttr, Is.Not.Null);
        Assert.That(displayAttr!.Value, Is.EqualTo("Count = {Count}"));
    }

    [Test]
    public void DebugViewConstructors_NullInput_ThrowArgumentNullException()
    {
        Assert.That(() => new EnumSetDebugView<SmallEnum>(null!), Throws.ArgumentNullException);
        Assert.That(() => new EnumMapDebugView<SmallEnum, string>(null!), Throws.ArgumentNullException);
        Assert.That(() => new EnumMapKeyCollectionDebugView<SmallEnum, string>(null!), Throws.ArgumentNullException);
        Assert.That(() => new EnumMapValueCollectionDebugView<SmallEnum, string>(null!), Throws.ArgumentNullException);
    }

    [Test]
    public void EnumSet_SmallEnum_DebuggerProxyExposesActiveItems()
    {
        var empty = EnumSet.NoneOf<SmallEnum>();
        Assert.That(GetProxyItems<SmallEnum[]>(empty), Is.Empty);

        var set = EnumSet.Of(A, C);
        Assert.That(GetProxyItems<SmallEnum[]>(set), Is.EqualTo(new[] { C, A }));
    }

    [Test]
    public void EnumSet_LargeEnum_DebuggerProxyExposesActiveItems()
    {
        var empty = EnumSet.NoneOf<LargeEnum>();
        Assert.That(GetProxyItems<LargeEnum[]>(empty), Is.Empty);

        var set = EnumSet.Of(E69, E00, E64);
        Assert.That(GetProxyItems<LargeEnum[]>(set), Is.EqualTo(new[] { E00, E64, E69 }));
    }

    [Test]
    public void SmallEnumSet_DebuggerProxyExposesActiveItems()
    {
        var empty = SmallEnumSet.NoneOf<SmallEnum>();
        Assert.That(GetProxyItems<SmallEnum[]>(empty), Is.Empty);

        var set = SmallEnumSet.Of(A, C);
        Assert.That(GetProxyItems<SmallEnum[]>(set), Is.EqualTo(new[] { C, A }));
    }

    [Test]
    public void ReadOnlyEnumSet_DebuggerProxyExposesActiveItemsAndReflectsMutations()
    {
        var set = EnumSet.Of(B);
        var readOnly = set.AsReadOnly();
        Assert.That(GetProxyItems<SmallEnum[]>(readOnly), Is.EqualTo(new[] { B }));

        set.Add(A);
        Assert.That(GetProxyItems<SmallEnum[]>(readOnly), Is.EqualTo(new[] { B, A }));

        set.Clear();
        Assert.That(GetProxyItems<SmallEnum[]>(readOnly), Is.Empty);
    }

    [Test]
    public void EnumMap_SmallEnum_DebuggerProxyExposesOnlyActiveEntries()
    {
        var map = new EnumMap<SmallEnum, string>();
        Assert.That(GetProxyItems<KeyValuePair<SmallEnum, string>[]>(map), Is.Empty);

        map[A] = "a";
        map[C] = "c";

        var items = GetProxyItems<KeyValuePair<SmallEnum, string>[]>(map);
        Assert.That(items, Is.EqualTo(new[]
        {
            new KeyValuePair<SmallEnum, string>(C, "c"),
            new KeyValuePair<SmallEnum, string>(A, "a")
        }));
    }

    [Test]
    public void EnumMap_LargeEnum_DebuggerProxyExposesOnlyActiveEntries()
    {
        var map = new EnumMap<LargeEnum, int>
        {
            [E69] = 69,
            [E00] = 0,
            [E64] = 64
        };

        var items = GetProxyItems<KeyValuePair<LargeEnum, int>[]>(map);
        Assert.That(items, Is.EqualTo(new[]
        {
            new KeyValuePair<LargeEnum, int>(E00, 0),
            new KeyValuePair<LargeEnum, int>(E64, 64),
            new KeyValuePair<LargeEnum, int>(E69, 69)
        }));
    }

    [Test]
    public void ReadOnlyEnumMap_DebuggerProxyExposesActiveEntriesAndReflectsMutations()
    {
        var map = new EnumMap<SmallEnum, string> { [B] = "b" };
        var readOnly = map.AsReadOnly();

        Assert.That(GetProxyItems<KeyValuePair<SmallEnum, string>[]>(readOnly), Is.EqualTo(new[]
        {
            new KeyValuePair<SmallEnum, string>(B, "b")
        }));

        map[A] = "a";
        Assert.That(GetProxyItems<KeyValuePair<SmallEnum, string>[]>(readOnly), Is.EqualTo(new[]
        {
            new KeyValuePair<SmallEnum, string>(B, "b"),
            new KeyValuePair<SmallEnum, string>(A, "a")
        }));

        map.Clear();
        Assert.That(GetProxyItems<KeyValuePair<SmallEnum, string>[]>(readOnly), Is.Empty);
    }

    [Test]
    public void EnumMapKeyCollection_DebuggerProxyExposesActiveKeys()
    {
        var map = new EnumMap<SmallEnum, string>();
        Assert.That(GetProxyItems<SmallEnum[]>(map.Keys), Is.Empty);

        map[A] = "a";
        map[C] = "c";
        Assert.That(GetProxyItems<SmallEnum[]>(map.Keys), Is.EqualTo(new[] { C, A }));
    }

    [Test]
    public void EnumMapValueCollection_DebuggerProxyExposesActiveValues()
    {
        var map = new EnumMap<SmallEnum, string>();
        Assert.That(GetProxyItems<string[]>(map.Values), Is.Empty);

        map[A] = "a";
        map[C] = "c";
        Assert.That(GetProxyItems<string[]>(map.Values), Is.EqualTo(new[] { "c", "a" }));
    }
}
