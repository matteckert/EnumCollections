![logo](https://raw.githubusercontent.com/matteckert/EnumCollections/refs/heads/master/logo.png) EnumCollections
===============

[![Build and Test](https://github.com/matteckert/EnumCollections/actions/workflows/ci.yml/badge.svg)](https://github.com/matteckert/EnumCollections/actions/workflows/ci.yml)
[![Coverage](https://img.shields.io/endpoint?url=https://raw.githubusercontent.com/matteckert/EnumCollections/badges/coverage.json)](https://github.com/matteckert/EnumCollections/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/EnumCollections.svg)](https://www.nuget.org/packages/EnumCollections)
[![NuGet Downloads](https://img.shields.io/nuget/dt/EnumCollections.svg)](https://www.nuget.org/packages/EnumCollections)
[![License](https://img.shields.io/github/license/matteckert/EnumCollections.svg)](https://github.com/matteckert/EnumCollections/blob/master/LICENSE)

Port of Java's `EnumSet` and `EnumMap` collections to C#
-----------------------------------

`EnumCollections` is trimming- and NativeAOT-compatible (`IsAotCompatible`).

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

### SmallEnumSet

#### Overview

- 8-byte immutable `readonly struct` (`SmallEnumSet<T>`) wrapping a single `ulong` bitmask for enums with at most **64 distinct values** (enums with more than 64 distinct values throw `NotSupportedException`—use `EnumSet<T>` instead).
- Zero heap allocations on construction, copying, set algebra, and `foreach` iteration, with value equality (`IEquatable<SmallEnumSet<T>>`) suitable for `record struct`s, DTOs, and `Dictionary` / `HashSet` keys.
- Supports C# collection expressions, static factory methods (`SmallEnumSet.Of(...)`, `NoneOf<T>()`, `AllOf<T>()`, `ComplementOf(set)`, `Range(from, to)`), and bitwise/set operators (`|`, `&`, `-`, `^`, `~`).
- `O(1)` conversion to and from mutable `EnumSet<T>` via `ToEnumSet()`, `SmallEnumSet<T>.FromEnumSet(set)`, and `enumSet.ToSmallEnumSet()`.

#### Usage

```csharp
SmallEnumSet<Bird> a = [Bird.BlueJay, Bird.Stork];
var b = SmallEnumSet.Of(Bird.Stork, Bird.Puffin);

var union = a | b;          // { BlueJay, Stork, Puffin }
var intersection = a & b;   // { Stork }
var difference = a - b;     // { BlueJay }
var symDiff = a ^ b;        // { BlueJay, Puffin }
var complement = ~a;        // { Puffin, Chicken }

var updated = a.Add(Bird.Chicken).Remove(Bird.BlueJay); // immutable; `a` is unchanged

// Build mutably with EnumSet<T>, then freeze to an 8-byte value type
EnumSet<Bird> builder = [Bird.BlueJay, Bird.Puffin];
SmallEnumSet<Bird> frozen = builder.ToSmallEnumSet();
EnumSet<Bird> mutableCopy = frozen.ToEnumSet();
```

#### System.Text.Json Serialization

`SmallEnumSet<T>` is an immutable `readonly struct` and intentionally does not carry a reflection-based `JsonConverterFactory` attribute, keeping it strictly NativeAOT-compatible. Use `SmallEnumSetJsonConverter<T>` to serialize and deserialize `SmallEnumSet<T>` as a JSON array of `T` (honoring any configured enum converter such as `JsonStringEnumConverter` / `JsonStringEnumConverter<T>` and validating defined enum members):

```csharp
using System.Text.Json;
using System.Text.Json.Serialization;
using EnumCollections;

// Register on JsonSerializerOptions (numeric or string enum format)
var options = new JsonSerializerOptions
{
    Converters =
    {
        new JsonStringEnumConverter<Bird>(),
        new SmallEnumSetJsonConverter<Bird>()
    }
};

SmallEnumSet<Bird> birds = [Bird.BlueJay, Bird.Puffin];
string json = JsonSerializer.Serialize(birds, options);                   // ["BlueJay","Puffin"]
var restored = JsonSerializer.Deserialize<SmallEnumSet<Bird>>(json, options);

// Or attach to a DTO property and use a source-generated JsonSerializerContext for NativeAOT
public sealed class Flock
{
    [JsonConverter(typeof(SmallEnumSetJsonConverter<Bird>))]
    public SmallEnumSet<Bird> Birds { get; set; }
}

[JsonSourceGenerationOptions(
    UseStringEnumConverter = true,
    Converters = [typeof(SmallEnumSetJsonConverter<Bird>)])]
[JsonSerializable(typeof(Flock))]
[JsonSerializable(typeof(Bird))]
internal partial class FlockJsonContext : JsonSerializerContext;
```

### Read-Only Wrappers

`ReadOnlyEnumSet<T>` and `ReadOnlyEnumMap<TKey, TValue>` provide live, read-only views over `EnumSet<T>` and `EnumMap<TKey, TValue>` without copying, while preserving zero-allocation struct enumeration and `O(1)` / `O(buckets)` bitmask fast paths.

```csharp
var birds = EnumSet.Of(Bird.BlueJay, Bird.Stork);
ReadOnlyEnumSet<Bird> readOnlyBirds = birds.AsReadOnly(); // live view; reflects mutations to `birds`

var colors = new EnumMap<Bird, string> { [Bird.BlueJay] = "blue" };
ReadOnlyEnumMap<Bird, string> readOnlyColors = colors.AsReadOnly(); // live view; reflects mutations to `colors`
```

### Benchmarks

A BenchmarkDotNet suite comparing `EnumSet<T>`, `SmallEnumSet<T>`, and `EnumMap<TKey, TValue>` against `HashSet<T>`, `Dictionary<TKey, TValue>`, and `FrozenDictionary<TKey, TValue>` across contiguous and sparse enum shapes is included in `EnumCollections.Benchmarks`. Highlights on .NET 10 (i7-13700K):

- **`EnumSet<T>` vs. `HashSet<T>`:** Up to **24.9× faster** on `Add`/`Remove`, **2.8×–3.3× faster** on `Contains` hits (contiguous and bounded-sparse), **1.5×–1.6× faster** on small/sparse iteration, and **up to 96.3× faster** on bulk set operations (`IntersectWith`, `SetEquals`, `UnionWith`) with **0 B allocated** (vs. `40 B` for `HashSet.UnionWith`).
- **`SmallEnumSet<T>` vs. `HashSet<T>` & `EnumSet<T>`:** **0 B allocated** across every operation. Construction (`Of` / `[...]`) is **5.2×–21.8× faster** than `HashSet` (**1.5×–3.4× faster** than `EnumSet`, vs. `336 B` / `40 B`), non-mutating set algebra (`|`, `&`, `-`, `^`, `~`) and `SetEquals` run in sub-cycle register ops (`< 0.04 ns` vs. `65–81 ns` / `392–432 B` for `HashSet`), and `Contains` stays at **parity with `HashSet`** even on unbounded-sparse enums.
- **`EnumMap<TKey, TValue>` vs. `Dictionary<TKey, TValue>`:** Up to **7.9× faster** on `Add`/`Remove`, **6.8× faster** on indexer writes, and **3.7×–4.3× faster** on `TryGetValue` hits for contiguous and bounded-sparse enums, with **0 B allocated**.
- **`EnumMap<TKey, TValue>` vs. `FrozenDictionary<TKey, TValue>`:** Matches or edges out lookup speed on contiguous enums, beats it by **3.2×–5.7×** on bounded-sparse lookups, and iterates pairs **1.2×–2.4× faster** while remaining mutable (`FrozenDictionary` wins `Keys` iteration).
- **Trade-off:** For unbounded-sparse enums with wide, arbitrary values, `EnumSet` and `EnumMap` single-element lookups (`Contains` / `TryGetValue`) are ~1.4×–1.5× slower than `HashSet`/`Dictionary` (and `EnumMap` `IndexerSet` is 1.1× slower), while bulk set operations and iteration remain faster—or use `SmallEnumSet<T>` (≤ 64 values) for lookup parity with `HashSet<T>`.

See [BENCHMARKS.md](https://github.com/matteckert/EnumCollections/blob/master/BENCHMARKS.md) for the full speedup matrices and raw BenchmarkDotNet tables. Run the suite locally with:

```bash
dotnet run -c Release --project EnumCollections.Benchmarks -- --filter '*'
```
