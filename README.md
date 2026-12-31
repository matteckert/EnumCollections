![logo](https://raw.githubusercontent.com/matteckert/EnumCollections/refs/heads/master/logo.png) EnumCollections
===============

[![Build and Test](https://github.com/matteckert/EnumCollections/actions/workflows/ci.yml/badge.svg)](https://github.com/matteckert/EnumCollections/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/EnumCollections.svg)](https://www.nuget.org/packages/EnumCollections)
[![NuGet Downloads](https://img.shields.io/nuget/dt/EnumCollections.svg)](https://www.nuget.org/packages/EnumCollections)
[![License](https://img.shields.io/github/license/matteckert/EnumCollections.svg)](https://github.com/matteckert/EnumCollections/blob/master/LICENSE)

Port of Java's EnumSet collection to C#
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
- Static factory methods similar to the Java version are provided: `EnumSet.Of(...)`, `EnumSet.NoneOf<T>()`, `EnumSet.AllOf<T>()`, and `EnumSet.ComplementOf(set)`.
- Supports C# collection expressions: `EnumSet<Bird> birds = [Bird.Stork, Bird.Puffin];`

#### Factory Methods

```csharp
var empty = EnumSet.NoneOf<Bird>();               // {}
var all = EnumSet.AllOf<Bird>();                  // { BlueJay, Stork, Puffin, Chicken }
var some = EnumSet.Of(Bird.BlueJay, Bird.Stork);  // { BlueJay, Stork }
var rest = EnumSet.ComplementOf(some);            // { Puffin, Chicken }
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
