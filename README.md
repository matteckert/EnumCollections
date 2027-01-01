![logo](https://raw.githubusercontent.com/matteckert/EnumCollections/refs/heads/master/logo.png) EnumCollections
===============

[![Build and Test](https://github.com/matteckert/EnumCollections/actions/workflows/ci.yml/badge.svg)](https://github.com/matteckert/EnumCollections/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/EnumCollections.svg)](https://www.nuget.org/packages/EnumCollections)
[![NuGet Downloads](https://img.shields.io/nuget/dt/EnumCollections.svg)](https://www.nuget.org/packages/EnumCollections)
[![License](https://img.shields.io/github/license/matteckert/EnumCollections.svg)](https://github.com/matteckert/EnumCollections/blob/master/LICENSE)

Port of Java's `EnumSet` and `EnumMap` collections to C#
-----------------------------------

### Installation

Available on [NuGet](https://www.nuget.org/packages/EnumCollections):

```bash
dotnet add package EnumCollections
```

### EnumSet

#### Overview

- Performance characteristics are similar to [Java's EnumSet](http://docs.oracle.com/javase/7/docs/api/java/util/EnumSet.html).
- More efficient with `Enum` types that have less than or equal to 64 values.
- Static factory methods similar to the Java version are provided: `EnumSet.Of(...)`, `EnumSet.NoneOf<T>()`, `EnumSet.AllOf<T>()`, `EnumSet.ComplementOf(set)`, and `EnumSet.Range(from, to)`.
- Supports C# collection expressions: `EnumSet<Bird> birds = [Bird.Stork, Bird.Puffin];`

#### Factory Methods

```csharp
var empty = EnumSet.NoneOf<Bird>();                 // {}
var all = EnumSet.AllOf<Bird>();                    // { BlueJay, Stork, Puffin, Chicken }
var some = EnumSet.Of(Bird.BlueJay, Bird.Stork);    // { BlueJay, Stork }
var rest = EnumSet.ComplementOf(some);              // { Puffin, Chicken }
var range = EnumSet.Range(Bird.Stork, Bird.Puffin); // { Stork, Puffin }
```

#### Notes
1. `Enum` constants defined with the same value are treated as aliases:

    ```csharp
    public enum Bird {
        BlueJay,        // 0
        Stork,          // 1
        Puffin,         // 2
        SeaParrot = 2,  // 2
        Chicken         // 3
    }

    var a = EnumSet.Of(Bird.SeaParrot);
    var b = EnumSet.Of(Bird.Puffin);
    Assert.That(a, Is.EqualTo(b));
    ```

2. When creating an empty `EnumSet`, specify the type:

    ```csharp
    var a = EnumSet.NoneOf<Bird>();
    // or:
    var b = EnumSet.Of<Bird>();
    ```

### EnumMap

#### Overview

- Mutable, array-backed dictionary (`EnumMap<TKey, TValue>`) specialized for `Enum` keys, implementing `IDictionary<TKey, TValue>` and `IReadOnlyDictionary<TKey, TValue>`.
- Stores values directly in a dense `TValue[]` with zero hashing and tracks key presence using a compact `ulong` / `ulong[]` bitmask, so `null` and `default(TValue)` values are fully supported and distinct from absent keys.
- Iterates in deterministic ascending enum order in `O(present keys)` with zero-allocation struct enumerators for the map, `Keys`, and `Values`.
- Provides first-class `EnumSet<TKey>` interop via `Keys` (which implements `IReadOnlySet<TKey>`) and `ToKeySet()`.

#### Usage

```csharp
var colors = new EnumMap<Bird, string?>
{
    [Bird.BlueJay] = "blue",
    [Bird.Stork] = "white"
};

colors.TryAdd(Bird.Puffin, "black and white");  // true
colors.TryAdd(Bird.SeaParrot, "ignored");       // false (alias of Puffin)

if (colors.TryGetValue(Bird.Stork, out var color))
    Console.WriteLine(color);                   // "white"

colors.Remove(Bird.BlueJay, out var removed);   // true, removed == "blue"

// Keys is a live IReadOnlySet<TKey> view with O(1) bitmask set comparisons
bool hasAll = colors.Keys.IsSupersetOf(EnumSet.Of(Bird.Stork, Bird.Puffin)); // true

// Snapshot the present keys into a detached, mutable EnumSet<TKey>
EnumSet<Bird> keySet = colors.ToKeySet();
```

### Read-Only Wrappers

`ReadOnlyEnumSet<T>` and `ReadOnlyEnumMap<TKey, TValue>` provide live, read-only views over `EnumSet<T>` and `EnumMap<TKey, TValue>` without copying, while preserving zero-allocation struct enumeration and `O(1)` / `O(buckets)` bitmask fast paths.

```csharp
var birds = EnumSet.Of(Bird.BlueJay, Bird.Stork);
ReadOnlyEnumSet<Bird> readOnlyBirds = birds.AsReadOnly(); // live view; reflects mutations to `birds`

var colors = new EnumMap<Bird, string> { [Bird.BlueJay] = "blue" };
ReadOnlyEnumMap<Bird, string> readOnlyColors = colors.AsReadOnly(); // live view; reflects mutations to `colors`
```
