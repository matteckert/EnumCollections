# Benchmarks

All benchmarks were run with **BenchmarkDotNet v0.15.8** on `.NET 10.0.16` (X64 RyuJIT x86-64-v3) using an **Intel Core i7-13700K** on Windows 11.

> **Memory allocations:** Every in-place `EnumMap` and `EnumSet` operation measured below allocates **0 B** (vs. `40 B` for `HashSet<T>.UnionWith`). Every `SmallEnumSet<T>` operation—including construction (`Of` / collection expressions) and non-mutating set algebra (`|`, `&`, `-`, `^`, `~`)—allocates **0 B** (vs. `40 B` for `EnumSet<T>` and `336 B`–`432 B` for `HashSet<T>`).

---

## Key Takeaways

* **`EnumMap` vs. `Dictionary`:** Consistently faster on contiguous and bounded-sparse enums—up to **7.9× faster** on `AddAndRemove`, **6.8× faster** on `IndexerSet`, and **4.3× faster** on `TryGetValue` hits. On `UnboundedSparseEnum`, `TryGetValue` (~1.4× slower) and `IndexerSet` (1.1× slower) trade single-key overhead for faster `AddAndRemove` (1.2×) and iteration (1.3×–1.4×).
* **`EnumMap` vs. `FrozenDictionary`:** Matches or edges out `FrozenDictionary` on contiguous lookups, beats it by **3.2×–5.7×** on `BoundedSparseEnum` lookups, and iterates pairs **1.2×–2.4× faster** while remaining mutable (`FrozenDictionary` wins `KeysForeach`).
* **`EnumSet` vs. `HashSet`:** Up to **24.9× faster** on `AddAndRemove`, **2.8×–3.3× faster** on `Contains` hits (contiguous and bounded-sparse), **1.5×–1.6× faster** on small/sparse `Foreach`, and **up to 96.3× faster** on bulk set operations (`IntersectWith`, `SetEquals`, `UnionWith`) with zero allocations. On `UnboundedSparseEnum`, `Contains` hit/miss is ~1.4×–1.5× slower than `HashSet`.
* **`SmallEnumSet` vs. `HashSet` & `EnumSet`:** Zero heap allocations across every operation. Construction (`Of` / collection expressions) is **5.2×–21.8× faster** than `HashSet` (**1.5×–3.4× faster** than `EnumSet`), non-mutating set algebra (`|`, `&`, `-`, `^`, `~`) and `SetEquals` execute in sub-cycle register operations (`< 0.04 ns`, `0 B` vs. `65–81 ns` / `392–432 B` for `HashSet` and `3.4–7.1 ns` / `40 B` for `EnumSet`), and `UnboundedSparseEnum` `Contains` reaches **parity with `HashSet`** (~`0.61 ns`), eliminating `EnumSet`'s ~1.5× lookup penalty.

---

## `EnumMap` Speedup Summary

### `EnumMap` vs. `Dictionary<TEnum, TValue>`

| Operation | Contiguous Small | Contiguous Large | Bounded Sparse | Unbounded Sparse |
| :--- | :---: | :---: | :---: | :---: |
| **AddAndRemove** | **7.9×** faster | **5.7×** faster | **5.2×** faster | **1.2×** faster |
| **IndexerSet** | **6.8×** faster | **2.9×** faster | **3.2×** faster | 1.1× slower |
| **TryGetValue (Hit)** | **3.7×** faster | **4.3×** faster | **3.9×** faster | 1.4× slower |
| **TryGetValue (Miss)** | `< 0.01 ns`\* | **2.5×** faster | **2.2×** faster | 1.4× slower |
| **Foreach** | **1.4×** faster | **1.06×** faster | **1.5×** faster | **1.4×** faster |
| **KeysForeach** | **1.4×** faster | 1.1× slower | **1.3×** faster | **1.3×** faster |

### `EnumMap` vs. `FrozenDictionary<TEnum, TValue>`

| Operation | Contiguous Small | Contiguous Large | Bounded Sparse | Unbounded Sparse |
| :--- | :---: | :---: | :---: | :---: |
| **TryGetValue (Hit)** | 1.1× slower | **1.08×** faster | **3.2×** faster | 2.0× slower |
| **TryGetValue (Miss)** | `< 0.01 ns`\* | **1.07×** faster | **5.7×** faster | **1.5×** faster |
| **Foreach** | **2.4×** faster | **1.2×** faster | **2.4×** faster | **2.4×** faster |
| **KeysForeach** | 1.7× slower | 2.2× slower | 1.5× slower | 1.9× slower |

---

## `EnumSet` Speedup Summary

### `EnumSet` vs. `HashSet<TEnum>`

| Operation | Contiguous Small | Contiguous Large | Bounded Sparse | Unbounded Sparse |
| :--- | :---: | :---: | :---: | :---: |
| **AddAndRemove** | **24.9×** faster | **11.2×** faster | **11.3×** faster | **1.6×** faster |
| **Contains (Hit)** | **3.0×** faster | **2.8×** faster | **3.3×** faster | 1.5× slower |
| **Contains (Miss)** | **1.9×** faster | **2.1×** faster | **2.0×** faster | 1.4× slower |
| **Contains (Undefined)** | **3.0×** faster | **3.2×** faster | **2.8×** faster | **1.8×** faster |
| **Foreach** | **1.6×** faster | **1.02×** faster | **1.5×** faster | **1.5×** faster |
| **IntersectWith** | **2.4×** faster | **13.3×** faster | **2.3×** faster | **2.3×** faster |
| **SetEquals** | **71.1×** faster | **75.4×** faster | **82.9×** faster | **85.3×** faster |
| **UnionWith** | **31.2×** faster | **96.3×** faster | **32.1×** faster | **29.8×** faster |

---

## `SmallEnumSet` Speedup Summary

`SmallEnumSet<T>` supports enums with at most 64 distinct values (`ContiguousLargeEnum` is excluded). Non-mutating set operations (`Union`, `Intersect`, `Except`, `SymmetricExcept`, `Complement`) return a new set (`SmallEnumSet` bitwise operators vs. copying `HashSet`/`EnumSet` and applying `*With`).

### `SmallEnumSet` vs. `HashSet<TEnum>`

| Operation | Contiguous Small | Bounded Sparse | Unbounded Sparse | Allocated (`Small` / `HashSet`) |
| :--- | :---: | :---: | :---: | :---: |
| **Construct (`Of` / `[...]`)** | **21.4×–21.8×** faster | **16.9×** faster | **5.2×** faster | `0 B` / `336 B` |
| **AddAndRemove** | **24.7×** faster | **22.0×** faster | **2.2×** faster | `0 B` / `0 B` |
| **Contains (Hit)** | `< 0.04 ns`\* | **3.1×** faster | ~1.0× (parity) | `0 B` / `0 B` |
| **Contains (Miss)** | `< 0.04 ns`\* | **1.07×** faster | ~1.0× (parity) | `0 B` / `0 B` |
| **Contains (Undefined)** | `< 0.04 ns`\* | `< 0.04 ns`\* | **1.5×** faster | `0 B` / `0 B` |
| **Foreach** | **1.6×** faster | **1.6×** faster | **1.1×** faster | `0 B` / `0 B` |
| **SetEquals** | `< 0.04 ns`\* | `< 0.04 ns`\* | `< 0.04 ns`\* | `0 B` / `0 B` |
| **Union (`\|`)** | `< 0.04 ns`\* | `< 0.04 ns`\* | `< 0.04 ns`\* | `0 B` / `432 B` |
| **Intersect (`&`)** | `< 0.04 ns`\* | `< 0.04 ns`\* | `< 0.04 ns`\* | `0 B` / `392 B` |
| **Except (`-`)** | `< 0.04 ns`\* | `< 0.04 ns`\* | `< 0.04 ns`\* | `0 B` / `392 B` |
| **SymmetricExcept (`^`)** | `< 0.04 ns`\* | `< 0.04 ns`\* | `< 0.04 ns`\* | `0 B` / `392 B` |
| **Complement (`~`)** | `< 0.04 ns`\* | `< 0.04 ns`\* | `< 0.04 ns`\* | `0 B` / `392 B` |

### `SmallEnumSet` vs. `EnumSet<TEnum>`

| Operation | Contiguous Small | Bounded Sparse | Unbounded Sparse | Allocated (`Small` / `EnumSet`) |
| :--- | :---: | :---: | :---: | :---: |
| **Construct (`Of` / `[...]`)** | **3.4×** faster | **3.1×–3.2×** faster | **1.5×** faster | `0 B` / `40 B` |
| **AddAndRemove** | **2.1×** faster | **1.7×** faster | **1.4×** faster | `0 B` / `0 B` |
| **Contains (Hit)** | `< 0.04 ns`\* | **1.09×** faster | **1.5×** faster | `0 B` / `0 B` |
| **Contains (Miss)** | `< 0.04 ns`\* | **1.2×** faster | **1.5×** faster | `0 B` / `0 B` |
| **Contains (Undefined)** | `< 0.04 ns`\* | `< 0.04 ns`\* | **1.08×** faster | `0 B` / `0 B` |
| **Foreach** | **1.5×** faster | **1.5×** faster | 1.3× slower | `0 B` / `0 B` |
| **SetEquals** | `< 0.04 ns`\* | `< 0.04 ns`\* | `< 0.04 ns`\* | `0 B` / `0 B` |
| **Union (`\|`)** | `< 0.04 ns`\* | `< 0.04 ns`\* | `< 0.04 ns`\* | `0 B` / `40 B` |
| **Intersect (`&`)** | `< 0.04 ns`\* | `< 0.04 ns`\* | `< 0.04 ns`\* | `0 B` / `40 B` |
| **Except (`-`)** | `< 0.04 ns`\* | `< 0.04 ns`\* | `< 0.04 ns`\* | `0 B` / `40 B` |
| **SymmetricExcept (`^`)** | `< 0.04 ns`\* | `< 0.04 ns`\* | `< 0.04 ns`\* | `0 B` / `40 B` |
| **Complement (`~`)** | `< 0.04 ns`\* | `< 0.04 ns`\* | `< 0.04 ns`\* | `0 B` / `40 B` |

*\*Measured mean was `0.0000 ns`–`0.0302 ns` (sub-cycle register bitmask op or JIT-folded constant/range check), so raw speedup ratios are omitted.*

---

## Raw BenchmarkDotNet Results

<details>
<summary><strong>Benchmark Environment</strong></summary>

```text
BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
13th Gen Intel Core i7-13700K 3.40GHz, 1 CPU, 24 logical and 16 physical cores
.NET SDK 10.0.405
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
```

</details>

### `EnumMap` Raw Tables

<details>
<summary><strong>EnumMap — ContiguousSmallEnum</strong></summary>

| Method | Categories | Mean | Error | StdDev | Ratio | RatioSD | Allocated | Alloc Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Dictionary_AddAndRemove | AddAndRemove | 4.0136 ns | 0.0235 ns | 0.0220 ns | 1.00 | 0.01 | - | NA |
| EnumMap_AddAndRemove | AddAndRemove | 0.5068 ns | 0.0186 ns | 0.0174 ns | 0.13 | 0.00 | - | NA |
| Dictionary_Foreach | Foreach | 3.1542 ns | 0.0322 ns | 0.0301 ns | 1.00 | 0.01 | - | NA |
| FrozenDictionary_Foreach | Foreach | 5.4490 ns | 0.0582 ns | 0.0516 ns | 1.73 | 0.02 | - | NA |
| EnumMap_Foreach | Foreach | 2.3042 ns | 0.0391 ns | 0.0366 ns | 0.73 | 0.01 | - | NA |
| Dictionary_IndexerSet | IndexerSet | 1.4334 ns | 0.0096 ns | 0.0080 ns | 1.00 | 0.01 | - | NA |
| EnumMap_IndexerSet | IndexerSet | 0.2103 ns | 0.0090 ns | 0.0084 ns | 0.15 | 0.01 | - | NA |
| Dictionary_KeysForeach | KeysForeach | 3.9638 ns | 0.0138 ns | 0.0115 ns | 1.00 | 0.00 | - | NA |
| FrozenDictionary_KeysForeach | KeysForeach | 1.6136 ns | 0.0424 ns | 0.0396 ns | 0.41 | 0.01 | - | NA |
| EnumMap_KeysForeach | KeysForeach | 2.7414 ns | 0.0542 ns | 0.0507 ns | 0.69 | 0.01 | - | NA |
| Dictionary_TryGetValueHit | TryGetValueHit | 0.7592 ns | 0.0084 ns | 0.0078 ns | 1.00 | 0.01 | - | NA |
| FrozenDictionary_TryGetValueHit | TryGetValueHit | 0.1820 ns | 0.0036 ns | 0.0032 ns | 0.24 | 0.00 | - | NA |
| EnumMap_TryGetValueHit | TryGetValueHit | 0.2050 ns | 0.0105 ns | 0.0098 ns | 0.27 | 0.01 | - | NA |
| Dictionary_TryGetValueMiss | TryGetValueMiss | 0.4282 ns | 0.0102 ns | 0.0086 ns | 1.000 | 0.03 | - | NA |
| FrozenDictionary_TryGetValueMiss | TryGetValueMiss | 0.1906 ns | 0.0052 ns | 0.0048 ns | 0.445 | 0.01 | - | NA |
| EnumMap_TryGetValueMiss | TryGetValueMiss | 0.0032 ns | 0.0027 ns | 0.0025 ns | 0.007 | 0.01 | - | NA |

</details>

<details>
<summary><strong>EnumMap — ContiguousLargeEnum</strong></summary>

| Method | Categories | Mean | Error | StdDev | Ratio | RatioSD | Allocated | Alloc Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Dictionary_AddAndRemove | AddAndRemove | 4.1114 ns | 0.0309 ns | 0.0289 ns | 1.00 | 0.01 | - | NA |
| EnumMap_AddAndRemove | AddAndRemove | 0.7266 ns | 0.0146 ns | 0.0136 ns | 0.18 | 0.00 | - | NA |
| Dictionary_Foreach | Foreach | 35.1416 ns | 0.5816 ns | 0.5440 ns | 1.00 | 0.02 | - | NA |
| FrozenDictionary_Foreach | Foreach | 38.4944 ns | 0.4242 ns | 0.3968 ns | 1.10 | 0.02 | - | NA |
| EnumMap_Foreach | Foreach | 33.1727 ns | 0.3368 ns | 0.3151 ns | 0.94 | 0.02 | - | NA |
| Dictionary_IndexerSet | IndexerSet | 1.4712 ns | 0.0281 ns | 0.0263 ns | 1.00 | 0.02 | - | NA |
| EnumMap_IndexerSet | IndexerSet | 0.5106 ns | 0.0203 ns | 0.0190 ns | 0.35 | 0.01 | - | NA |
| Dictionary_KeysForeach | KeysForeach | 31.0886 ns | 0.5012 ns | 0.4688 ns | 1.00 | 0.02 | - | NA |
| FrozenDictionary_KeysForeach | KeysForeach | 15.6358 ns | 0.3367 ns | 0.3743 ns | 0.50 | 0.01 | - | NA |
| EnumMap_KeysForeach | KeysForeach | 34.1175 ns | 0.3441 ns | 0.3219 ns | 1.10 | 0.02 | - | NA |
| Dictionary_TryGetValueHit | TryGetValueHit | 0.7778 ns | 0.0131 ns | 0.0123 ns | 1.00 | 0.02 | - | NA |
| FrozenDictionary_TryGetValueHit | TryGetValueHit | 0.1944 ns | 0.0094 ns | 0.0088 ns | 0.25 | 0.01 | - | NA |
| EnumMap_TryGetValueHit | TryGetValueHit | 0.1792 ns | 0.0081 ns | 0.0076 ns | 0.23 | 0.01 | - | NA |
| Dictionary_TryGetValueMiss | TryGetValueMiss | 0.4488 ns | 0.0096 ns | 0.0080 ns | 1.00 | 0.02 | - | NA |
| FrozenDictionary_TryGetValueMiss | TryGetValueMiss | 0.1925 ns | 0.0109 ns | 0.0102 ns | 0.43 | 0.02 | - | NA |
| EnumMap_TryGetValueMiss | TryGetValueMiss | 0.1802 ns | 0.0108 ns | 0.0096 ns | 0.40 | 0.02 | - | NA |

</details>

<details>
<summary><strong>EnumMap — BoundedSparseEnum</strong></summary>

| Method | Categories | Mean | Error | StdDev | Ratio | RatioSD | Allocated | Alloc Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Dictionary_AddAndRemove | AddAndRemove | 3.9949 ns | 0.0160 ns | 0.0150 ns | 1.00 | 0.01 | - | NA |
| EnumMap_AddAndRemove | AddAndRemove | 0.7694 ns | 0.0037 ns | 0.0033 ns | 0.19 | 0.00 | - | NA |
| Dictionary_Foreach | Foreach | 3.3684 ns | 0.0266 ns | 0.0236 ns | 1.00 | 0.01 | - | NA |
| FrozenDictionary_Foreach | Foreach | 5.4283 ns | 0.0594 ns | 0.0527 ns | 1.61 | 0.02 | - | NA |
| EnumMap_Foreach | Foreach | 2.2924 ns | 0.0249 ns | 0.0221 ns | 0.68 | 0.01 | - | NA |
| Dictionary_IndexerSet | IndexerSet | 1.4519 ns | 0.0139 ns | 0.0130 ns | 1.00 | 0.01 | - | NA |
| EnumMap_IndexerSet | IndexerSet | 0.4580 ns | 0.0063 ns | 0.0056 ns | 0.32 | 0.00 | - | NA |
| Dictionary_KeysForeach | KeysForeach | 4.0181 ns | 0.0191 ns | 0.0178 ns | 1.00 | 0.01 | - | NA |
| FrozenDictionary_KeysForeach | KeysForeach | 1.9735 ns | 0.0262 ns | 0.0245 ns | 0.49 | 0.01 | - | NA |
| EnumMap_KeysForeach | KeysForeach | 2.9823 ns | 0.0408 ns | 0.0381 ns | 0.74 | 0.01 | - | NA |
| Dictionary_TryGetValueHit | TryGetValueHit | 0.7657 ns | 0.0165 ns | 0.0154 ns | 1.00 | 0.03 | - | NA |
| FrozenDictionary_TryGetValueHit | TryGetValueHit | 0.6261 ns | 0.0150 ns | 0.0141 ns | 0.82 | 0.02 | - | NA |
| EnumMap_TryGetValueHit | TryGetValueHit | 0.1964 ns | 0.0125 ns | 0.0117 ns | 0.26 | 0.02 | - | NA |
| Dictionary_TryGetValueMiss | TryGetValueMiss | 0.4200 ns | 0.0069 ns | 0.0064 ns | 1.00 | 0.02 | - | NA |
| FrozenDictionary_TryGetValueMiss | TryGetValueMiss | 1.0940 ns | 0.0294 ns | 0.0275 ns | 2.61 | 0.07 | - | NA |
| EnumMap_TryGetValueMiss | TryGetValueMiss | 0.1924 ns | 0.0104 ns | 0.0097 ns | 0.46 | 0.02 | - | NA |

</details>

<details>
<summary><strong>EnumMap — UnboundedSparseEnum</strong></summary>

| Method | Categories | Mean | Error | StdDev | Ratio | RatioSD | Allocated | Alloc Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Dictionary_AddAndRemove | AddAndRemove | 4.1928 ns | 0.0545 ns | 0.0510 ns | 1.00 | 0.02 | - | NA |
| EnumMap_AddAndRemove | AddAndRemove | 3.3670 ns | 0.0281 ns | 0.0249 ns | 0.80 | 0.01 | - | NA |
| Dictionary_Foreach | Foreach | 3.2270 ns | 0.0450 ns | 0.0421 ns | 1.00 | 0.02 | - | NA |
| FrozenDictionary_Foreach | Foreach | 5.5233 ns | 0.0641 ns | 0.0599 ns | 1.71 | 0.03 | - | NA |
| EnumMap_Foreach | Foreach | 2.2866 ns | 0.0264 ns | 0.0247 ns | 0.71 | 0.01 | - | NA |
| Dictionary_IndexerSet | IndexerSet | 1.4580 ns | 0.0270 ns | 0.0252 ns | 1.00 | 0.02 | - | NA |
| EnumMap_IndexerSet | IndexerSet | 1.6602 ns | 0.0184 ns | 0.0172 ns | 1.14 | 0.02 | - | NA |
| Dictionary_KeysForeach | KeysForeach | 4.0435 ns | 0.0488 ns | 0.0457 ns | 1.00 | 0.02 | - | NA |
| FrozenDictionary_KeysForeach | KeysForeach | 1.6199 ns | 0.0108 ns | 0.0101 ns | 0.40 | 0.00 | - | NA |
| EnumMap_KeysForeach | KeysForeach | 3.0090 ns | 0.0330 ns | 0.0292 ns | 0.74 | 0.01 | - | NA |
| Dictionary_TryGetValueHit | TryGetValueHit | 0.8042 ns | 0.0194 ns | 0.0162 ns | 1.00 | 0.03 | - | NA |
| FrozenDictionary_TryGetValueHit | TryGetValueHit | 0.5647 ns | 0.0059 ns | 0.0052 ns | 0.70 | 0.01 | - | NA |
| EnumMap_TryGetValueHit | TryGetValueHit | 1.1133 ns | 0.0162 ns | 0.0151 ns | 1.38 | 0.03 | - | NA |
| Dictionary_TryGetValueMiss | TryGetValueMiss | 0.6730 ns | 0.0107 ns | 0.0100 ns | 1.00 | 0.02 | - | NA |
| FrozenDictionary_TryGetValueMiss | TryGetValueMiss | 1.3258 ns | 0.0384 ns | 0.0359 ns | 1.97 | 0.06 | - | NA |
| EnumMap_TryGetValueMiss | TryGetValueMiss | 0.9089 ns | 0.0279 ns | 0.0261 ns | 1.35 | 0.04 | - | NA |

</details>

### `EnumSet` Raw Tables

<details>
<summary><strong>EnumSet — ContiguousSmallEnum</strong></summary>

| Method | Categories | Mean | Error | StdDev | Ratio | Gen0 | Allocated | Alloc Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| HashSet_AddAndRemove | AddAndRemove | 4.3177 ns | 0.0150 ns | 0.0141 ns | 1.00 | - | - | NA |
| EnumSet_AddAndRemove | AddAndRemove | 0.1732 ns | 0.0043 ns | 0.0040 ns | 0.04 | - | - | NA |
| HashSet_ContainsHit | ContainsHit | 0.5862 ns | 0.0057 ns | 0.0054 ns | 1.00 | - | - | NA |
| EnumSet_ContainsHit | ContainsHit | 0.1954 ns | 0.0021 ns | 0.0018 ns | 0.33 | - | - | NA |
| HashSet_ContainsMiss | ContainsMiss | 0.3782 ns | 0.0033 ns | 0.0029 ns | 1.00 | - | - | NA |
| EnumSet_ContainsMiss | ContainsMiss | 0.2014 ns | 0.0048 ns | 0.0044 ns | 0.53 | - | - | NA |
| HashSet_ContainsUndefined | ContainsUndefined | 0.6137 ns | 0.0053 ns | 0.0050 ns | 1.00 | - | - | NA |
| EnumSet_ContainsUndefined | ContainsUndefined | 0.2037 ns | 0.0033 ns | 0.0031 ns | 0.33 | - | - | NA |
| HashSet_Foreach | Foreach | 3.2400 ns | 0.0245 ns | 0.0217 ns | 1.00 | - | - | NA |
| EnumSet_Foreach | Foreach | 2.0840 ns | 0.0095 ns | 0.0089 ns | 0.64 | - | - | NA |
| HashSet_IntersectWith | IntersectWith | 7.4650 ns | 0.0369 ns | 0.0327 ns | 1.00 | - | - | NA |
| EnumSet_IntersectWith | IntersectWith | 3.1767 ns | 0.0142 ns | 0.0132 ns | 0.43 | - | - | NA |
| HashSet_SetEquals | SetEquals | 13.3386 ns | 0.0618 ns | 0.0547 ns | 1.00 | - | - | NA |
| EnumSet_SetEquals | SetEquals | 0.1876 ns | 0.0098 ns | 0.0092 ns | 0.01 | - | - | NA |
| HashSet_UnionWith | UnionWith | 18.1293 ns | 0.1646 ns | 0.1540 ns | 1.00 | 0.0025 | 40 B | 1.00 |
| EnumSet_UnionWith | UnionWith | 0.5805 ns | 0.0103 ns | 0.0097 ns | 0.03 | - | - | 0.00 |

</details>

<details>
<summary><strong>EnumSet — ContiguousLargeEnum</strong></summary>

| Method | Categories | Mean | Error | StdDev | Ratio | RatioSD | Gen0 | Allocated | Alloc Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| HashSet_AddAndRemove | AddAndRemove | 4.4393 ns | 0.0502 ns | 0.0470 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_AddAndRemove | AddAndRemove | 0.3970 ns | 0.0055 ns | 0.0052 ns | 0.09 | 0.00 | - | - | NA |
| HashSet_ContainsHit | ContainsHit | 0.5772 ns | 0.0078 ns | 0.0069 ns | 1.00 | 0.02 | - | - | NA |
| EnumSet_ContainsHit | ContainsHit | 0.2100 ns | 0.0116 ns | 0.0108 ns | 0.36 | 0.02 | - | - | NA |
| HashSet_ContainsMiss | ContainsMiss | 0.4006 ns | 0.0063 ns | 0.0056 ns | 1.00 | 0.02 | - | - | NA |
| EnumSet_ContainsMiss | ContainsMiss | 0.1927 ns | 0.0018 ns | 0.0016 ns | 0.48 | 0.01 | - | - | NA |
| HashSet_ContainsUndefined | ContainsUndefined | 0.6398 ns | 0.0232 ns | 0.0217 ns | 1.00 | 0.05 | - | - | NA |
| EnumSet_ContainsUndefined | ContainsUndefined | 0.1990 ns | 0.0025 ns | 0.0022 ns | 0.31 | 0.01 | - | - | NA |
| HashSet_Foreach | Foreach | 34.6193 ns | 0.2181 ns | 0.2040 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_Foreach | Foreach | 33.8349 ns | 0.3565 ns | 0.3335 ns | 0.98 | 0.01 | - | - | NA |
| HashSet_IntersectWith | IntersectWith | 70.6612 ns | 1.4444 ns | 1.4833 ns | 1.00 | 0.03 | - | - | NA |
| EnumSet_IntersectWith | IntersectWith | 5.3116 ns | 0.0453 ns | 0.0423 ns | 0.08 | 0.00 | - | - | NA |
| HashSet_SetEquals | SetEquals | 105.5261 ns | 0.7040 ns | 0.6585 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_SetEquals | SetEquals | 1.3995 ns | 0.0292 ns | 0.0273 ns | 0.01 | 0.00 | - | - | NA |
| HashSet_UnionWith | UnionWith | 121.7452 ns | 0.5735 ns | 0.5364 ns | 1.00 | 0.01 | 0.0024 | 40 B | 1.00 |
| EnumSet_UnionWith | UnionWith | 1.2649 ns | 0.0098 ns | 0.0092 ns | 0.01 | 0.00 | - | - | 0.00 |

</details>

<details>
<summary><strong>EnumSet — BoundedSparseEnum</strong></summary>

| Method | Categories | Mean | Error | StdDev | Ratio | RatioSD | Gen0 | Allocated | Alloc Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| HashSet_AddAndRemove | AddAndRemove | 4.3739 ns | 0.0145 ns | 0.0136 ns | 1.00 | 0.00 | - | - | NA |
| EnumSet_AddAndRemove | AddAndRemove | 0.3889 ns | 0.0050 ns | 0.0047 ns | 0.09 | 0.00 | - | - | NA |
| HashSet_ContainsHit | ContainsHit | 0.5988 ns | 0.0033 ns | 0.0031 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_ContainsHit | ContainsHit | 0.1803 ns | 0.0134 ns | 0.0125 ns | 0.30 | 0.02 | - | - | NA |
| HashSet_ContainsMiss | ContainsMiss | 0.4502 ns | 0.0093 ns | 0.0087 ns | 1.00 | 0.03 | - | - | NA |
| EnumSet_ContainsMiss | ContainsMiss | 0.2228 ns | 0.0151 ns | 0.0142 ns | 0.50 | 0.03 | - | - | NA |
| HashSet_ContainsUndefined | ContainsUndefined | 0.6341 ns | 0.0115 ns | 0.0108 ns | 1.00 | 0.02 | - | - | NA |
| EnumSet_ContainsUndefined | ContainsUndefined | 0.2275 ns | 0.0147 ns | 0.0137 ns | 0.36 | 0.02 | - | - | NA |
| HashSet_Foreach | Foreach | 3.2319 ns | 0.0373 ns | 0.0349 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_Foreach | Foreach | 2.1765 ns | 0.0176 ns | 0.0165 ns | 0.67 | 0.01 | - | - | NA |
| HashSet_IntersectWith | IntersectWith | 7.7748 ns | 0.0473 ns | 0.0442 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_IntersectWith | IntersectWith | 3.4089 ns | 0.0088 ns | 0.0082 ns | 0.44 | 0.00 | - | - | NA |
| HashSet_SetEquals | SetEquals | 14.1829 ns | 0.1582 ns | 0.1480 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_SetEquals | SetEquals | 0.1710 ns | 0.0032 ns | 0.0030 ns | 0.01 | 0.00 | - | - | NA |
| HashSet_UnionWith | UnionWith | 18.8669 ns | 0.1305 ns | 0.1221 ns | 1.00 | 0.01 | 0.0025 | 40 B | 1.00 |
| EnumSet_UnionWith | UnionWith | 0.5877 ns | 0.0067 ns | 0.0062 ns | 0.03 | 0.00 | - | - | 0.00 |

</details>

<details>
<summary><strong>EnumSet — UnboundedSparseEnum</strong></summary>

| Method | Categories | Mean | Error | StdDev | Ratio | RatioSD | Gen0 | Allocated | Alloc Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| HashSet_AddAndRemove | AddAndRemove | 4.6083 ns | 0.0157 ns | 0.0139 ns | 1.00 | 0.00 | - | - | NA |
| EnumSet_AddAndRemove | AddAndRemove | 2.9112 ns | 0.0247 ns | 0.0219 ns | 0.63 | 0.00 | - | - | NA |
| HashSet_ContainsHit | ContainsHit | 0.5848 ns | 0.0078 ns | 0.0061 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_ContainsHit | ContainsHit | 0.8793 ns | 0.0243 ns | 0.0228 ns | 1.50 | 0.04 | - | - | NA |
| HashSet_ContainsMiss | ContainsMiss | 0.6341 ns | 0.0104 ns | 0.0097 ns | 1.00 | 0.02 | - | - | NA |
| EnumSet_ContainsMiss | ContainsMiss | 0.8997 ns | 0.0155 ns | 0.0145 ns | 1.42 | 0.03 | - | - | NA |
| HashSet_ContainsUndefined | ContainsUndefined | 0.6449 ns | 0.0073 ns | 0.0069 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_ContainsUndefined | ContainsUndefined | 0.3554 ns | 0.0117 ns | 0.0110 ns | 0.55 | 0.02 | - | - | NA |
| HashSet_Foreach | Foreach | 3.1935 ns | 0.0083 ns | 0.0077 ns | 1.00 | 0.00 | - | - | NA |
| EnumSet_Foreach | Foreach | 2.1204 ns | 0.0045 ns | 0.0042 ns | 0.66 | 0.00 | - | - | NA |
| HashSet_IntersectWith | IntersectWith | 7.8028 ns | 0.0743 ns | 0.0695 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_IntersectWith | IntersectWith | 3.4221 ns | 0.0350 ns | 0.0328 ns | 0.44 | 0.01 | - | - | NA |
| HashSet_SetEquals | SetEquals | 14.5172 ns | 0.2594 ns | 0.2426 ns | 1.00 | 0.02 | - | - | NA |
| EnumSet_SetEquals | SetEquals | 0.1702 ns | 0.0117 ns | 0.0109 ns | 0.01 | 0.00 | - | - | NA |
| HashSet_UnionWith | UnionWith | 18.3428 ns | 0.0874 ns | 0.0818 ns | 1.00 | 0.01 | 0.0025 | 40 B | 1.00 |
| EnumSet_UnionWith | UnionWith | 0.6155 ns | 0.0108 ns | 0.0095 ns | 0.03 | 0.00 | - | - | 0.00 |

</details>

### `SmallEnumSet` Raw Tables

<details>
<summary><strong>SmallEnumSet — ContiguousSmallEnum</strong></summary>

| Method | Categories | Mean | Error | StdDev | Median | Ratio | RatioSD | Gen0 | Allocated | Alloc Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| HashSet_AddAndRemove | AddAndRemove | 4.4928 ns | 0.0776 ns | 0.0726 ns | 4.5120 ns | 1.00 | 0.02 | - | - | NA |
| EnumSet_AddAndRemove | AddAndRemove | 0.3784 ns | 0.0121 ns | 0.0113 ns | 0.3740 ns | 0.08 | 0.00 | - | - | NA |
| SmallEnumSet_AddAndRemove | AddAndRemove | 0.1817 ns | 0.0010 ns | 0.0009 ns | 0.1818 ns | 0.04 | 0.00 | - | - | NA |
| HashSet_Complement | Complement | 70.1988 ns | 0.4362 ns | 0.4080 ns | 70.2368 ns | 1.000 | 0.01 | 0.0249 | 392 B | 1.00 |
| EnumSet_Complement | Complement | 3.3758 ns | 0.0339 ns | 0.0317 ns | 3.3881 ns | 0.048 | 0.00 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_Complement | Complement | 0.0176 ns | 0.0079 ns | 0.0074 ns | 0.0181 ns | 0.000 | 0.00 | - | - | 0.00 |
| HashSet_Construct | Construct | 29.7485 ns | 0.1170 ns | 0.1094 ns | 29.7207 ns | 1.00 | 0.01 | 0.0214 | 336 B | 1.00 |
| EnumSet_Of | Construct | 4.6216 ns | 0.0227 ns | 0.0212 ns | 4.6153 ns | 0.16 | 0.00 | 0.0025 | 40 B | 0.12 |
| EnumSet_CollectionExpression | Construct | 4.6650 ns | 0.1236 ns | 0.1156 ns | 4.6804 ns | 0.16 | 0.00 | 0.0025 | 40 B | 0.12 |
| SmallEnumSet_Of | Construct | 1.3675 ns | 0.0096 ns | 0.0075 ns | 1.3655 ns | 0.05 | 0.00 | - | - | 0.00 |
| SmallEnumSet_CollectionExpression | Construct | 1.3934 ns | 0.0241 ns | 0.0226 ns | 1.4029 ns | 0.05 | 0.00 | - | - | 0.00 |
| HashSet_ContainsHit | ContainsHit | 0.5995 ns | 0.0160 ns | 0.0150 ns | 0.6012 ns | 1.001 | 0.03 | - | - | NA |
| EnumSet_ContainsHit | ContainsHit | 0.0119 ns | 0.0080 ns | 0.0075 ns | 0.0123 ns | 0.020 | 0.01 | - | - | NA |
| SmallEnumSet_ContainsHit | ContainsHit | 0.0057 ns | 0.0059 ns | 0.0055 ns | 0.0038 ns | 0.010 | 0.01 | - | - | NA |
| HashSet_ContainsMiss | ContainsMiss | 0.2230 ns | 0.0022 ns | 0.0021 ns | 0.2233 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_ContainsMiss | ContainsMiss | 0.0133 ns | 0.0078 ns | 0.0073 ns | 0.0117 ns | 0.06 | 0.03 | - | - | NA |
| SmallEnumSet_ContainsMiss | ContainsMiss | 0.0206 ns | 0.0065 ns | 0.0061 ns | 0.0237 ns | 0.09 | 0.03 | - | - | NA |
| HashSet_ContainsUndefined | ContainsUndefined | 0.6294 ns | 0.0061 ns | 0.0057 ns | 0.6317 ns | 1.000 | 0.01 | - | - | NA |
| EnumSet_ContainsUndefined | ContainsUndefined | 0.0282 ns | 0.0129 ns | 0.0120 ns | 0.0304 ns | 0.045 | 0.02 | - | - | NA |
| SmallEnumSet_ContainsUndefined | ContainsUndefined | 0.0017 ns | 0.0022 ns | 0.0021 ns | 0.0005 ns | 0.003 | 0.00 | - | - | NA |
| HashSet_Except | Except | 67.9630 ns | 1.0452 ns | 0.9777 ns | 67.5236 ns | 1.000 | 0.02 | 0.0249 | 392 B | 1.00 |
| EnumSet_Except | Except | 3.7653 ns | 0.1291 ns | 0.2193 ns | 3.6976 ns | 0.055 | 0.00 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_Except | Except | 0.0057 ns | 0.0050 ns | 0.0047 ns | 0.0047 ns | 0.000 | 0.00 | - | - | 0.00 |
| HashSet_Foreach | Foreach | 3.2832 ns | 0.0365 ns | 0.0341 ns | 3.2885 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_Foreach | Foreach | 2.9858 ns | 0.0301 ns | 0.0281 ns | 2.9966 ns | 0.91 | 0.01 | - | - | NA |
| SmallEnumSet_Foreach | Foreach | 2.0127 ns | 0.0070 ns | 0.0066 ns | 2.0133 ns | 0.61 | 0.01 | - | - | NA |
| HashSet_Intersect | Intersect | 70.8262 ns | 0.4536 ns | 0.4243 ns | 70.7873 ns | 1.000 | 0.01 | 0.0249 | 392 B | 1.00 |
| EnumSet_Intersect | Intersect | 6.8478 ns | 0.0809 ns | 0.0757 ns | 6.8600 ns | 0.097 | 0.00 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_Intersect | Intersect | 0.0181 ns | 0.0069 ns | 0.0064 ns | 0.0187 ns | 0.000 | 0.00 | - | - | 0.00 |
| HashSet_SetEquals | SetEquals | 14.2155 ns | 0.1473 ns | 0.1378 ns | 14.2268 ns | 1.000 | 0.01 | - | - | NA |
| EnumSet_SetEquals | SetEquals | 0.1787 ns | 0.0017 ns | 0.0015 ns | 0.1787 ns | 0.013 | 0.00 | - | - | NA |
| SmallEnumSet_SetEquals | SetEquals | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.000 | 0.00 | - | - | NA |
| HashSet_SymmetricExcept | SymmetricExcept | 74.3039 ns | 0.2423 ns | 0.2148 ns | 74.3224 ns | 1.000 | 0.00 | 0.0249 | 392 B | 1.00 |
| EnumSet_SymmetricExcept | SymmetricExcept | 6.5326 ns | 0.1845 ns | 0.3598 ns | 6.4561 ns | 0.088 | 0.00 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_SymmetricExcept | SymmetricExcept | 0.0302 ns | 0.0110 ns | 0.0103 ns | 0.0355 ns | 0.000 | 0.00 | - | - | 0.00 |
| HashSet_Union | Union | 74.0075 ns | 1.3216 ns | 1.2362 ns | 74.4426 ns | 1.000 | 0.02 | 0.0275 | 432 B | 1.00 |
| EnumSet_Union | Union | 4.3936 ns | 0.0565 ns | 0.0529 ns | 4.3864 ns | 0.059 | 0.00 | 0.0025 | 40 B | 0.09 |
| SmallEnumSet_Union | Union | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.000 | 0.00 | - | - | 0.00 |

</details>

<details>
<summary><strong>SmallEnumSet — BoundedSparseEnum</strong></summary>

| Method | Categories | Mean | Error | StdDev | Median | Ratio | RatioSD | Gen0 | Allocated | Alloc Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| HashSet_AddAndRemove | AddAndRemove | 4.4287 ns | 0.0448 ns | 0.0419 ns | 4.4097 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_AddAndRemove | AddAndRemove | 0.3432 ns | 0.0059 ns | 0.0055 ns | 0.3441 ns | 0.08 | 0.00 | - | - | NA |
| SmallEnumSet_AddAndRemove | AddAndRemove | 0.2012 ns | 0.0106 ns | 0.0100 ns | 0.2028 ns | 0.05 | 0.00 | - | - | NA |
| HashSet_Complement | Complement | 66.7561 ns | 1.3209 ns | 1.3565 ns | 66.5568 ns | 1.000 | 0.03 | 0.0249 | 392 B | 1.00 |
| EnumSet_Complement | Complement | 3.5161 ns | 0.1186 ns | 0.1500 ns | 3.5017 ns | 0.053 | 0.00 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_Complement | Complement | 0.0239 ns | 0.0201 ns | 0.0188 ns | 0.0123 ns | 0.000 | 0.00 | - | - | 0.00 |
| HashSet_Construct | Construct | 29.4025 ns | 0.6406 ns | 0.9782 ns | 29.5068 ns | 1.00 | 0.05 | 0.0214 | 336 B | 1.00 |
| EnumSet_Of | Construct | 5.4316 ns | 0.0623 ns | 0.0583 ns | 5.4113 ns | 0.18 | 0.01 | 0.0025 | 40 B | 0.12 |
| EnumSet_CollectionExpression | Construct | 5.6296 ns | 0.0567 ns | 0.0531 ns | 5.6242 ns | 0.19 | 0.01 | 0.0025 | 40 B | 0.12 |
| SmallEnumSet_Of | Construct | 1.7404 ns | 0.0251 ns | 0.0235 ns | 1.7337 ns | 0.06 | 0.00 | - | - | 0.00 |
| SmallEnumSet_CollectionExpression | Construct | 1.7430 ns | 0.0146 ns | 0.0136 ns | 1.7430 ns | 0.06 | 0.00 | - | - | 0.00 |
| HashSet_ContainsHit | ContainsHit | 0.6180 ns | 0.0051 ns | 0.0045 ns | 0.6172 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_ContainsHit | ContainsHit | 0.2206 ns | 0.0074 ns | 0.0062 ns | 0.2205 ns | 0.36 | 0.01 | - | - | NA |
| SmallEnumSet_ContainsHit | ContainsHit | 0.2025 ns | 0.0022 ns | 0.0021 ns | 0.2018 ns | 0.33 | 0.00 | - | - | NA |
| HashSet_ContainsMiss | ContainsMiss | 0.2181 ns | 0.0148 ns | 0.0138 ns | 0.2182 ns | 1.00 | 0.09 | - | - | NA |
| EnumSet_ContainsMiss | ContainsMiss | 0.2430 ns | 0.0161 ns | 0.0151 ns | 0.2392 ns | 1.12 | 0.10 | - | - | NA |
| SmallEnumSet_ContainsMiss | ContainsMiss | 0.2041 ns | 0.0042 ns | 0.0037 ns | 0.2042 ns | 0.94 | 0.06 | - | - | NA |
| HashSet_ContainsUndefined | ContainsUndefined | 0.6522 ns | 0.0155 ns | 0.0145 ns | 0.6490 ns | 1.000 | 0.03 | - | - | NA |
| EnumSet_ContainsUndefined | ContainsUndefined | 0.0169 ns | 0.0075 ns | 0.0062 ns | 0.0160 ns | 0.026 | 0.01 | - | - | NA |
| SmallEnumSet_ContainsUndefined | ContainsUndefined | 0.0029 ns | 0.0041 ns | 0.0038 ns | 0.0025 ns | 0.004 | 0.01 | - | - | NA |
| HashSet_Except | Except | 65.5108 ns | 0.8547 ns | 0.7995 ns | 65.2746 ns | 1.000 | 0.02 | 0.0249 | 392 B | 1.00 |
| EnumSet_Except | Except | 4.2413 ns | 0.1209 ns | 0.1010 ns | 4.2108 ns | 0.065 | 0.00 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_Except | Except | 0.0149 ns | 0.0131 ns | 0.0122 ns | 0.0110 ns | 0.000 | 0.00 | - | - | 0.00 |
| HashSet_Foreach | Foreach | 3.2233 ns | 0.0446 ns | 0.0418 ns | 3.2322 ns | 1.00 | 0.02 | - | - | NA |
| EnumSet_Foreach | Foreach | 3.0141 ns | 0.0254 ns | 0.0237 ns | 3.0165 ns | 0.94 | 0.01 | - | - | NA |
| SmallEnumSet_Foreach | Foreach | 2.0070 ns | 0.0087 ns | 0.0077 ns | 2.0082 ns | 0.62 | 0.01 | - | - | NA |
| HashSet_Intersect | Intersect | 69.5919 ns | 0.5374 ns | 0.5026 ns | 69.6034 ns | 1.000 | 0.01 | 0.0249 | 392 B | 1.00 |
| EnumSet_Intersect | Intersect | 7.1033 ns | 0.1379 ns | 0.1151 ns | 7.1346 ns | 0.102 | 0.00 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_Intersect | Intersect | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.000 | 0.00 | - | - | 0.00 |
| HashSet_SetEquals | SetEquals | 14.7236 ns | 0.1399 ns | 0.1240 ns | 14.7464 ns | 1.000 | 0.01 | - | - | NA |
| EnumSet_SetEquals | SetEquals | 0.1529 ns | 0.0073 ns | 0.0068 ns | 0.1547 ns | 0.010 | 0.00 | - | - | NA |
| SmallEnumSet_SetEquals | SetEquals | 0.0031 ns | 0.0051 ns | 0.0048 ns | 0.0000 ns | 0.000 | 0.00 | - | - | NA |
| HashSet_SymmetricExcept | SymmetricExcept | 78.3616 ns | 0.4033 ns | 0.3575 ns | 78.3383 ns | 1.000 | 0.01 | 0.0249 | 392 B | 1.00 |
| EnumSet_SymmetricExcept | SymmetricExcept | 6.6360 ns | 0.1282 ns | 0.1071 ns | 6.6305 ns | 0.085 | 0.00 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_SymmetricExcept | SymmetricExcept | 0.0040 ns | 0.0068 ns | 0.0063 ns | 0.0000 ns | 0.000 | 0.00 | - | - | 0.00 |
| HashSet_Union | Union | 74.2187 ns | 1.4202 ns | 1.8467 ns | 73.5813 ns | 1.001 | 0.03 | 0.0275 | 432 B | 1.00 |
| EnumSet_Union | Union | 4.4831 ns | 0.0557 ns | 0.0465 ns | 4.4579 ns | 0.060 | 0.00 | 0.0025 | 40 B | 0.09 |
| SmallEnumSet_Union | Union | 0.0137 ns | 0.0023 ns | 0.0020 ns | 0.0141 ns | 0.000 | 0.00 | - | - | 0.00 |

</details>

<details>
<summary><strong>SmallEnumSet — UnboundedSparseEnum</strong></summary>

| Method | Categories | Mean | Error | StdDev | Median | Ratio | RatioSD | Gen0 | Allocated | Alloc Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| HashSet_AddAndRemove | AddAndRemove | 4.5104 ns | 0.0108 ns | 0.0101 ns | 4.5100 ns | 1.00 | 0.00 | - | - | NA |
| EnumSet_AddAndRemove | AddAndRemove | 2.8985 ns | 0.0080 ns | 0.0075 ns | 2.9004 ns | 0.64 | 0.00 | - | - | NA |
| SmallEnumSet_AddAndRemove | AddAndRemove | 2.0884 ns | 0.0140 ns | 0.0131 ns | 2.0913 ns | 0.46 | 0.00 | - | - | NA |
| HashSet_Complement | Complement | 77.8427 ns | 0.7639 ns | 0.7145 ns | 77.6525 ns | 1.000 | 0.01 | 0.0249 | 392 B | 1.00 |
| EnumSet_Complement | Complement | 3.5962 ns | 0.0258 ns | 0.0242 ns | 3.5932 ns | 0.046 | 0.00 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_Complement | Complement | 0.0091 ns | 0.0029 ns | 0.0028 ns | 0.0096 ns | 0.000 | 0.00 | - | - | 0.00 |
| HashSet_Construct | Construct | 29.5752 ns | 0.1669 ns | 0.1479 ns | 29.5528 ns | 1.00 | 0.01 | 0.0214 | 336 B | 1.00 |
| EnumSet_Of | Construct | 8.7722 ns | 0.1166 ns | 0.1091 ns | 8.8092 ns | 0.30 | 0.00 | 0.0025 | 40 B | 0.12 |
| EnumSet_CollectionExpression | Construct | 8.6976 ns | 0.0874 ns | 0.0818 ns | 8.6952 ns | 0.29 | 0.00 | 0.0025 | 40 B | 0.12 |
| SmallEnumSet_Of | Construct | 5.7164 ns | 0.0063 ns | 0.0056 ns | 5.7153 ns | 0.19 | 0.00 | - | - | 0.00 |
| SmallEnumSet_CollectionExpression | Construct | 5.6738 ns | 0.0085 ns | 0.0075 ns | 5.6733 ns | 0.19 | 0.00 | - | - | 0.00 |
| HashSet_ContainsHit | ContainsHit | 0.5925 ns | 0.0019 ns | 0.0016 ns | 0.5924 ns | 1.00 | 0.00 | - | - | NA |
| EnumSet_ContainsHit | ContainsHit | 0.9097 ns | 0.0023 ns | 0.0022 ns | 0.9104 ns | 1.54 | 0.01 | - | - | NA |
| SmallEnumSet_ContainsHit | ContainsHit | 0.6101 ns | 0.0041 ns | 0.0038 ns | 0.6096 ns | 1.03 | 0.01 | - | - | NA |
| HashSet_ContainsMiss | ContainsMiss | 0.6266 ns | 0.0024 ns | 0.0021 ns | 0.6261 ns | 1.00 | 0.00 | - | - | NA |
| EnumSet_ContainsMiss | ContainsMiss | 0.9123 ns | 0.0026 ns | 0.0024 ns | 0.9126 ns | 1.46 | 0.01 | - | - | NA |
| SmallEnumSet_ContainsMiss | ContainsMiss | 0.6176 ns | 0.0261 ns | 0.0244 ns | 0.6080 ns | 0.99 | 0.04 | - | - | NA |
| HashSet_ContainsUndefined | ContainsUndefined | 0.5957 ns | 0.0038 ns | 0.0035 ns | 0.5948 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_ContainsUndefined | ContainsUndefined | 0.4378 ns | 0.0130 ns | 0.0122 ns | 0.4408 ns | 0.74 | 0.02 | - | - | NA |
| SmallEnumSet_ContainsUndefined | ContainsUndefined | 0.4059 ns | 0.0057 ns | 0.0054 ns | 0.4050 ns | 0.68 | 0.01 | - | - | NA |
| HashSet_Except | Except | 68.1451 ns | 0.4864 ns | 0.4550 ns | 68.1474 ns | 1.000 | 0.01 | 0.0249 | 392 B | 1.00 |
| EnumSet_Except | Except | 4.4860 ns | 0.0307 ns | 0.0272 ns | 4.4866 ns | 0.066 | 0.00 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_Except | Except | 0.0066 ns | 0.0011 ns | 0.0010 ns | 0.0064 ns | 0.000 | 0.00 | - | - | 0.00 |
| HashSet_Foreach | Foreach | 3.1994 ns | 0.0099 ns | 0.0093 ns | 3.1979 ns | 1.00 | 0.00 | - | - | NA |
| EnumSet_Foreach | Foreach | 2.1682 ns | 0.0108 ns | 0.0101 ns | 2.1719 ns | 0.68 | 0.00 | - | - | NA |
| SmallEnumSet_Foreach | Foreach | 2.8817 ns | 0.0198 ns | 0.0185 ns | 2.8886 ns | 0.90 | 0.01 | - | - | NA |
| HashSet_Intersect | Intersect | 80.6137 ns | 0.2188 ns | 0.1939 ns | 80.6225 ns | 1.000 | 0.00 | 0.0249 | 392 B | 1.00 |
| EnumSet_Intersect | Intersect | 7.0225 ns | 0.0436 ns | 0.0407 ns | 7.0236 ns | 0.087 | 0.00 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_Intersect | Intersect | 0.0099 ns | 0.0027 ns | 0.0024 ns | 0.0106 ns | 0.000 | 0.00 | - | - | 0.00 |
| HashSet_SetEquals | SetEquals | 14.1594 ns | 0.1773 ns | 0.1659 ns | 14.1750 ns | 1.000 | 0.02 | - | - | NA |
| EnumSet_SetEquals | SetEquals | 0.1704 ns | 0.0031 ns | 0.0029 ns | 0.1701 ns | 0.012 | 0.00 | - | - | NA |
| SmallEnumSet_SetEquals | SetEquals | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.000 | 0.00 | - | - | NA |
| HashSet_SymmetricExcept | SymmetricExcept | 78.3336 ns | 1.2957 ns | 1.1486 ns | 77.8894 ns | 1.000 | 0.02 | 0.0249 | 392 B | 1.00 |
| EnumSet_SymmetricExcept | SymmetricExcept | 6.7521 ns | 0.0589 ns | 0.0551 ns | 6.7500 ns | 0.086 | 0.00 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_SymmetricExcept | SymmetricExcept | 0.0035 ns | 0.0056 ns | 0.0052 ns | 0.0000 ns | 0.000 | 0.00 | - | - | 0.00 |
| HashSet_Union | Union | 74.5987 ns | 0.4877 ns | 0.4562 ns | 74.5818 ns | 1.000 | 0.01 | 0.0275 | 432 B | 1.00 |
| EnumSet_Union | Union | 4.0364 ns | 0.1299 ns | 0.1152 ns | 3.9847 ns | 0.054 | 0.00 | 0.0025 | 40 B | 0.09 |
| SmallEnumSet_Union | Union | 0.0290 ns | 0.0079 ns | 0.0074 ns | 0.0299 ns | 0.000 | 0.00 | - | - | 0.00 |

</details>
