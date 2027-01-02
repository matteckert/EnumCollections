# Benchmarks

All benchmarks were run with **BenchmarkDotNet v0.15.8** on `.NET 10.0.16` (X64 RyuJIT x86-64-v3) using an **Intel Core i7-13700K** on Windows 11.

> **Memory allocations:** Every in-place `EnumMap` and `EnumSet` operation measured below allocates **0 B** (vs. `40 B` for `HashSet<T>.UnionWith`). Every `SmallEnumSet<T>` operation—including construction (`Of` / collection expressions) and non-mutating set algebra (`|`, `&`, `-`, `^`, `~`)—allocates **0 B** (vs. `40 B` for `EnumSet<T>` and `336 B`–`432 B` for `HashSet<T>`).

---

## Key Takeaways

* **`EnumMap` vs. `Dictionary`:** Faster across **all four enum shapes**, including `UnboundedSparseEnum`—**3.7×–6.0× faster** on `AddAndRemove`, **2.5×–6.4× faster** on `IndexerSet`, **4.1×–4.4× faster** on `TryGetValue` hits, **2.3×–3.2× faster** on `TryGetValue` misses, and **1.7×–2.9× faster** on shuffled `TryGetValue` batches (`ReadOnlyEnumMap`: **1.7×–3.0× faster**). The only `Dictionary` win is `KeysForeach` on 128-value `ContiguousLargeEnum` (1.1× slower).
* **`EnumMap` vs. `FrozenDictionary`:** Matches `FrozenDictionary` on single-key contiguous lookups, beats it by **5.3×–7.2×** on `BoundedSparseEnum` and **3.1×–5.3×** on `UnboundedSparseEnum` single-key lookups, wins shuffled `TryGetValue` batches across every enum shape (**1.3×–1.6× faster** contiguous, **5.1×–6.9× faster** sparse), and iterates pairs **1.2×–2.4× faster** while remaining mutable (`FrozenDictionary` wins `KeysForeach` by 1.6×–2.3×).
* **`EnumSet` vs. `HashSet`:** Faster across **all four enum shapes**, including `UnboundedSparseEnum`—**10.1×–12.1× faster** on `AddAndRemove`, sub-cycle (`< 0.03 ns`\*; `ReadOnlyEnumSet` included) on contiguous and bounded-sparse `Contains`, **3.4× faster** on `UnboundedSparseEnum` `Contains` hits/misses (matching `ReadOnlyEnumSet`), and **up to 94.5× faster** on bulk set operations (`IntersectWith`, `SetEquals`, `UnionWith`) with zero allocations.
* **`SmallEnumSet` vs. `HashSet` & `EnumSet`:** Zero heap allocations across every operation. Construction (`Of` / collection expressions) is **15.0×–24.3× faster** than `HashSet` (**2.5×–3.7× faster** than `EnumSet`), `UnboundedSparseEnum` `Contains` hits/misses are **2.9×–3.1× faster** than `HashSet` (**1.9×–2.0× faster** than `EnumSet`), and non-mutating set algebra (`|`, `&`, `-`, `^`, `~`) executes in sub-cycle register operations (`< 0.03 ns`, `0 B` vs. `64–77 ns` / `392–432 B` for `HashSet` and `3.0–7.1 ns` / `40 B` for `EnumSet`).

---

## `EnumMap` Speedup Summary

### `EnumMap` vs. `Dictionary<TEnum, TValue>`

| Operation | Contiguous Small | Contiguous Large | Bounded Sparse | Unbounded Sparse |
| :--- | :---: | :---: | :---: | :---: |
| **AddAndRemove** | **6.0×** faster | **3.7×** faster | **5.7×** faster | **4.3×** faster |
| **IndexerSet** | **6.4×** faster | **2.5×** faster | **3.7×** faster | **2.8×** faster |
| **TryGetValue (Hit)** | **4.1×** faster | **4.1×** faster | **4.4×** faster | **4.1×** faster |
| **ReadOnly TryGetValue (Hit)** | **4.2×** faster | `< 0.03 ns`\* | **4.0×** faster | **2.1×** faster |
| **TryGetValue (Miss)** | **2.4×** faster | **2.3×** faster | **2.6×** faster | **3.2×** faster |
| **TryGetValue (Undefined)** | `< 0.03 ns`\* | `< 0.03 ns`\* | `< 0.03 ns`\* | **3.5×** faster |
| **TryGetValue (Batch)** | **2.9×** faster | **1.8×** faster | **2.5×** faster | **1.7×** faster |
| **ReadOnly TryGetValue (Batch)** | **3.0×** faster | **2.1×** faster | **2.4×** faster | **1.7×** faster |
| **Foreach** | **1.4×** faster | **1.1×** faster | **1.02×** faster | **1.4×** faster |
| **KeysForeach** | **1.5×** faster | 1.1× slower | **1.5×** faster | **1.4×** faster |

### `EnumMap` vs. `FrozenDictionary<TEnum, TValue>`

| Operation | Contiguous Small | Contiguous Large | Bounded Sparse | Unbounded Sparse |
| :--- | :---: | :---: | :---: | :---: |
| **TryGetValue (Hit)** | ~1.0× (parity) | **1.03×** faster | **5.3×** faster | **3.1×** faster |
| **ReadOnly TryGetValue (Hit)** | ~1.0× (parity) | `< 0.03 ns`\* | **4.9×** faster | **1.6×** faster |
| **TryGetValue (Miss)** | **1.03×** faster | ~1.0× (parity) | **7.2×** faster | **5.3×** faster |
| **TryGetValue (Undefined)** | `< 0.03 ns`\* | `< 0.03 ns`\* | `< 0.03 ns`\* | ~1.0× (parity) |
| **TryGetValue (Batch)** | **1.6×** faster | **1.3×** faster | **6.9×** faster | **5.1×** faster |
| **ReadOnly TryGetValue (Batch)** | **1.7×** faster | **1.6×** faster | **6.7×** faster | **5.2×** faster |
| **Foreach** | **2.4×** faster | **1.2×** faster | **1.8×** faster | **2.4×** faster |
| **KeysForeach** | 1.6× slower | 2.3× slower | 1.7× slower | 1.8× slower |

---

## `EnumSet` Speedup Summary

### `EnumSet` vs. `HashSet<TEnum>`

| Operation | Contiguous Small | Contiguous Large | Bounded Sparse | Unbounded Sparse |
| :--- | :---: | :---: | :---: | :---: |
| **AddAndRemove** | **11.9×** faster | **12.0×** faster | **12.1×** faster | **10.1×** faster |
| **Contains (Hit)** | `< 0.03 ns`\* | `< 0.03 ns`\* | `< 0.03 ns`\* | **3.4×** faster |
| **ReadOnly Contains (Hit)** | `< 0.03 ns`\* | `< 0.03 ns`\* | `< 0.03 ns`\* | **3.4×** faster |
| **Contains (Miss)** | `< 0.03 ns`\* | `< 0.03 ns`\* | `< 0.03 ns`\* | **3.4×** faster |
| **Contains (Undefined)** | `< 0.03 ns`\* | `< 0.03 ns`\* | `< 0.03 ns`\* | `< 0.03 ns`\* |
| **Foreach** | **1.5×** faster | **1.02×** faster | **1.5×** faster | **1.04×** faster |
| **IntersectWith** | **2.4×** faster | **13.6×** faster | **2.4×** faster | **2.1×** faster |
| **SetEquals** | **78.6×** faster | **77.5×** faster | **77.2×** faster | **68.0×** faster |
| **UnionWith** | **30.7×** faster | **94.5×** faster | **30.3×** faster | **18.8×** faster |

---

## `SmallEnumSet` Speedup Summary

`SmallEnumSet<T>` supports enums with at most 64 distinct values (`ContiguousLargeEnum` is excluded). Non-mutating set operations (`Union`, `Intersect`, `Except`, `SymmetricExcept`, `Complement`) return a new set (`SmallEnumSet` bitwise operators vs. copying `HashSet`/`EnumSet` and applying `*With`).

### `SmallEnumSet` vs. `HashSet<TEnum>`

| Operation | Contiguous Small | Bounded Sparse | Unbounded Sparse | Allocated (`Small` / `HashSet`) |
| :--- | :---: | :---: | :---: | :---: |
| **Construct (`Of` / `[...]`)** | **24.1×–24.3×** faster | **17.1×–17.3×** faster | **15.0×–15.2×** faster | `0 B` / `336 B` |
| **AddAndRemove** | `< 0.03 ns`\* | **22.3×** faster | **12.1×** faster | `0 B` / `0 B` |
| **Contains (Hit)** | `< 0.03 ns`\* | **3.3×** faster | **2.9×** faster | `0 B` / `0 B` |
| **Contains (Miss)** | `< 0.03 ns`\* | **2.1×** faster | **3.1×** faster | `0 B` / `0 B` |
| **Contains (Undefined)** | `< 0.03 ns`\* | `< 0.03 ns`\* | **3.0×** faster | `0 B` / `0 B` |
| **Foreach** | **1.1×** faster | **1.2×** faster | **1.6×** faster | `0 B` / `0 B` |
| **SetEquals** | **68.5×** faster | **75.0×** faster | `< 0.03 ns`\* | `0 B` / `0 B` |
| **Union (`\|`)** | `< 0.03 ns`\* | `< 0.03 ns`\* | `< 0.03 ns`\* | `0 B` / `432 B` |
| **Intersect (`&`)** | `< 0.03 ns`\* | `< 0.03 ns`\* | `< 0.03 ns`\* | `0 B` / `392 B` |
| **Except (`-`)** | `< 0.03 ns`\* | `< 0.03 ns`\* | `< 0.03 ns`\* | `0 B` / `392 B` |
| **SymmetricExcept (`^`)** | `< 0.03 ns`\* | `< 0.03 ns`\* | `< 0.03 ns`\* | `0 B` / `392 B` |
| **Complement (`~`)** | `< 0.03 ns`\* | `< 0.03 ns`\* | `< 0.03 ns`\* | `0 B` / `392 B` |

### `SmallEnumSet` vs. `EnumSet<TEnum>`

| Operation | Contiguous Small | Bounded Sparse | Unbounded Sparse | Allocated (`Small` / `EnumSet`) |
| :--- | :---: | :---: | :---: | :---: |
| **Construct (`Of` / `[...]`)** | **3.6×–3.7×** faster | **2.7×** faster | **2.5×–2.6×** faster | `0 B` / `40 B` |
| **AddAndRemove** | `< 0.03 ns`\* | **2.0×** faster | **1.5×** faster | `0 B` / `0 B` |
| **Contains (Hit)** | `< 0.03 ns`\* | ~1.0× (parity) | **1.9×** faster | `0 B` / `0 B` |
| **Contains (Miss)** | `< 0.03 ns`\* | ~1.0× (parity) | **2.0×** faster | `0 B` / `0 B` |
| **Contains (Undefined)** | `< 0.03 ns`\* | `< 0.03 ns`\* | ~1.0× (parity) | `0 B` / `0 B` |
| **Foreach** | 1.3× slower | 1.3× slower | **1.5×** faster | `0 B` / `0 B` |
| **SetEquals** | ~1.0× (parity) | **1.2×** faster | `< 0.03 ns`\* | `0 B` / `0 B` |
| **Union (`\|`)** | `< 0.03 ns`\* | `< 0.03 ns`\* | `< 0.03 ns`\* | `0 B` / `40 B` |
| **Intersect (`&`)** | `< 0.03 ns`\* | `< 0.03 ns`\* | `< 0.03 ns`\* | `0 B` / `40 B` |
| **Except (`-`)** | `< 0.03 ns`\* | `< 0.03 ns`\* | `< 0.03 ns`\* | `0 B` / `40 B` |
| **SymmetricExcept (`^`)** | `< 0.03 ns`\* | `< 0.03 ns`\* | `< 0.03 ns`\* | `0 B` / `40 B` |
| **Complement (`~`)** | `< 0.03 ns`\* | `< 0.03 ns`\* | `< 0.03 ns`\* | `0 B` / `40 B` |

*\*Measured mean was `0.0000 ns`–`0.0267 ns` (sub-cycle register bitmask op or JIT-folded constant/range check), so raw speedup ratios are omitted.*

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
| Dictionary_AddAndRemove | AddAndRemove | 4.1183 ns | 0.0155 ns | 0.0137 ns | 1.00 | 0.00 | - | NA |
| EnumMap_AddAndRemove | AddAndRemove | 0.6904 ns | 0.0048 ns | 0.0037 ns | 0.17 | 0.00 | - | NA |
| Dictionary_Foreach | Foreach | 3.1635 ns | 0.0123 ns | 0.0115 ns | 1.00 | 0.00 | - | NA |
| FrozenDictionary_Foreach | Foreach | 5.5902 ns | 0.0395 ns | 0.0350 ns | 1.77 | 0.01 | - | NA |
| EnumMap_Foreach | Foreach | 2.3243 ns | 0.0149 ns | 0.0140 ns | 0.73 | 0.01 | - | NA |
| Dictionary_IndexerSet | IndexerSet | 1.4811 ns | 0.0173 ns | 0.0162 ns | 1.00 | 0.01 | - | NA |
| EnumMap_IndexerSet | IndexerSet | 0.2326 ns | 0.0035 ns | 0.0031 ns | 0.16 | 0.00 | - | NA |
| Dictionary_KeysForeach | KeysForeach | 4.0729 ns | 0.0192 ns | 0.0180 ns | 1.00 | 0.01 | - | NA |
| FrozenDictionary_KeysForeach | KeysForeach | 1.7961 ns | 0.0156 ns | 0.0146 ns | 0.44 | 0.00 | - | NA |
| EnumMap_KeysForeach | KeysForeach | 2.7861 ns | 0.0356 ns | 0.0316 ns | 0.68 | 0.01 | - | NA |
| Dictionary_TryGetValueBatch | TryGetValueBatch | 20.1815 ns | 0.1655 ns | 0.1467 ns | 1.00 | 0.01 | - | NA |
| FrozenDictionary_TryGetValueBatch | TryGetValueBatch | 11.2867 ns | 0.0445 ns | 0.0416 ns | 0.56 | 0.00 | - | NA |
| EnumMap_TryGetValueBatch | TryGetValueBatch | 6.9401 ns | 0.0549 ns | 0.0513 ns | 0.34 | 0.00 | - | NA |
| ReadOnlyEnumMap_TryGetValueBatch | TryGetValueBatch | 6.8215 ns | 0.0756 ns | 0.0707 ns | 0.34 | 0.00 | - | NA |
| Dictionary_TryGetValueHit | TryGetValueHit | 0.7777 ns | 0.0095 ns | 0.0089 ns | 1.00 | 0.02 | - | NA |
| FrozenDictionary_TryGetValueHit | TryGetValueHit | 0.1889 ns | 0.0182 ns | 0.0170 ns | 0.24 | 0.02 | - | NA |
| EnumMap_TryGetValueHit | TryGetValueHit | 0.1887 ns | 0.0086 ns | 0.0080 ns | 0.24 | 0.01 | - | NA |
| ReadOnlyEnumMap_TryGetValueHit | TryGetValueHit | 0.1848 ns | 0.0010 ns | 0.0009 ns | 0.24 | 0.00 | - | NA |
| Dictionary_TryGetValueMiss | TryGetValueMiss | 0.4644 ns | 0.0087 ns | 0.0081 ns | 1.00 | 0.02 | - | NA |
| FrozenDictionary_TryGetValueMiss | TryGetValueMiss | 0.1982 ns | 0.0061 ns | 0.0057 ns | 0.43 | 0.01 | - | NA |
| EnumMap_TryGetValueMiss | TryGetValueMiss | 0.1915 ns | 0.0041 ns | 0.0039 ns | 0.41 | 0.01 | - | NA |
| Dictionary_TryGetValueUndefined | TryGetValueUndefined | 0.7310 ns | 0.0423 ns | 0.0487 ns | 1.004 | 0.09 | - | NA |
| FrozenDictionary_TryGetValueUndefined | TryGetValueUndefined | 0.2117 ns | 0.0152 ns | 0.0142 ns | 0.291 | 0.03 | - | NA |
| EnumMap_TryGetValueUndefined | TryGetValueUndefined | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.000 | 0.00 | - | NA |

</details>

<details>
<summary><strong>EnumMap — ContiguousLargeEnum</strong></summary>

| Method | Categories | Mean | Error | StdDev | Median | Ratio | RatioSD | Allocated | Alloc Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Dictionary_AddAndRemove | AddAndRemove | 4.0145 ns | 0.0197 ns | 0.0184 ns | 4.0106 ns | 1.00 | 0.01 | - | NA |
| EnumMap_AddAndRemove | AddAndRemove | 1.0822 ns | 0.0048 ns | 0.0045 ns | 1.0808 ns | 0.27 | 0.00 | - | NA |
| Dictionary_Foreach | Foreach | 36.7815 ns | 0.3603 ns | 0.3370 ns | 36.8865 ns | 1.00 | 0.01 | - | NA |
| FrozenDictionary_Foreach | Foreach | 38.0158 ns | 0.2662 ns | 0.2490 ns | 38.0545 ns | 1.03 | 0.01 | - | NA |
| EnumMap_Foreach | Foreach | 32.7568 ns | 0.3006 ns | 0.2812 ns | 32.7747 ns | 0.89 | 0.01 | - | NA |
| Dictionary_IndexerSet | IndexerSet | 1.4458 ns | 0.0092 ns | 0.0082 ns | 1.4428 ns | 1.00 | 0.01 | - | NA |
| EnumMap_IndexerSet | IndexerSet | 0.5735 ns | 0.0091 ns | 0.0085 ns | 0.5746 ns | 0.40 | 0.01 | - | NA |
| Dictionary_KeysForeach | KeysForeach | 30.1148 ns | 0.3182 ns | 0.2976 ns | 30.0292 ns | 1.00 | 0.01 | - | NA |
| FrozenDictionary_KeysForeach | KeysForeach | 14.9176 ns | 0.1836 ns | 0.1433 ns | 14.9148 ns | 0.50 | 0.01 | - | NA |
| EnumMap_KeysForeach | KeysForeach | 34.0939 ns | 0.2835 ns | 0.2652 ns | 34.1683 ns | 1.13 | 0.01 | - | NA |
| Dictionary_TryGetValueBatch | TryGetValueBatch | 147.7471 ns | 0.9775 ns | 0.9143 ns | 147.5476 ns | 1.00 | 0.01 | - | NA |
| FrozenDictionary_TryGetValueBatch | TryGetValueBatch | 108.9111 ns | 2.1428 ns | 3.4602 ns | 108.1839 ns | 0.74 | 0.02 | - | NA |
| EnumMap_TryGetValueBatch | TryGetValueBatch | 81.1756 ns | 0.2488 ns | 0.2328 ns | 81.1958 ns | 0.55 | 0.00 | - | NA |
| ReadOnlyEnumMap_TryGetValueBatch | TryGetValueBatch | 69.1756 ns | 0.2776 ns | 0.2597 ns | 69.0697 ns | 0.47 | 0.00 | - | NA |
| Dictionary_TryGetValueHit | TryGetValueHit | 0.7597 ns | 0.0097 ns | 0.0090 ns | 0.7594 ns | 1.000 | 0.02 | - | NA |
| FrozenDictionary_TryGetValueHit | TryGetValueHit | 0.1917 ns | 0.0032 ns | 0.0029 ns | 0.1917 ns | 0.252 | 0.00 | - | NA |
| EnumMap_TryGetValueHit | TryGetValueHit | 0.1860 ns | 0.0031 ns | 0.0028 ns | 0.1860 ns | 0.245 | 0.00 | - | NA |
| ReadOnlyEnumMap_TryGetValueHit | TryGetValueHit | 0.0034 ns | 0.0029 ns | 0.0024 ns | 0.0038 ns | 0.005 | 0.00 | - | NA |
| Dictionary_TryGetValueMiss | TryGetValueMiss | 0.4348 ns | 0.0041 ns | 0.0036 ns | 0.4343 ns | 1.00 | 0.01 | - | NA |
| FrozenDictionary_TryGetValueMiss | TryGetValueMiss | 0.1875 ns | 0.0070 ns | 0.0065 ns | 0.1874 ns | 0.43 | 0.01 | - | NA |
| EnumMap_TryGetValueMiss | TryGetValueMiss | 0.1852 ns | 0.0043 ns | 0.0038 ns | 0.1840 ns | 0.43 | 0.01 | - | NA |
| Dictionary_TryGetValueUndefined | TryGetValueUndefined | 0.6611 ns | 0.0071 ns | 0.0066 ns | 0.6617 ns | 1.000 | 0.01 | - | NA |
| FrozenDictionary_TryGetValueUndefined | TryGetValueUndefined | 0.1856 ns | 0.0059 ns | 0.0053 ns | 0.1857 ns | 0.281 | 0.01 | - | NA |
| EnumMap_TryGetValueUndefined | TryGetValueUndefined | 0.0006 ns | 0.0016 ns | 0.0014 ns | 0.0000 ns | 0.001 | 0.00 | - | NA |

</details>

<details>
<summary><strong>EnumMap — BoundedSparseEnum</strong></summary>

| Method | Categories | Mean | Error | StdDev | Ratio | RatioSD | Allocated | Alloc Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Dictionary_AddAndRemove | AddAndRemove | 4.0896 ns | 0.0758 ns | 0.0709 ns | 1.00 | 0.02 | - | NA |
| EnumMap_AddAndRemove | AddAndRemove | 0.7190 ns | 0.0175 ns | 0.0164 ns | 0.18 | 0.00 | - | NA |
| Dictionary_Foreach | Foreach | 3.1928 ns | 0.0422 ns | 0.0395 ns | 1.00 | 0.02 | - | NA |
| FrozenDictionary_Foreach | Foreach | 5.5044 ns | 0.0476 ns | 0.0445 ns | 1.72 | 0.02 | - | NA |
| EnumMap_Foreach | Foreach | 3.1411 ns | 0.0201 ns | 0.0188 ns | 0.98 | 0.01 | - | NA |
| Dictionary_IndexerSet | IndexerSet | 1.4790 ns | 0.0354 ns | 0.0331 ns | 1.00 | 0.03 | - | NA |
| EnumMap_IndexerSet | IndexerSet | 0.4003 ns | 0.0085 ns | 0.0071 ns | 0.27 | 0.01 | - | NA |
| Dictionary_KeysForeach | KeysForeach | 4.0338 ns | 0.0249 ns | 0.0233 ns | 1.00 | 0.01 | - | NA |
| FrozenDictionary_KeysForeach | KeysForeach | 1.6131 ns | 0.0076 ns | 0.0064 ns | 0.40 | 0.00 | - | NA |
| EnumMap_KeysForeach | KeysForeach | 2.6718 ns | 0.0184 ns | 0.0172 ns | 0.66 | 0.01 | - | NA |
| Dictionary_TryGetValueBatch | TryGetValueBatch | 19.4606 ns | 0.1718 ns | 0.1607 ns | 1.00 | 0.01 | - | NA |
| FrozenDictionary_TryGetValueBatch | TryGetValueBatch | 54.2620 ns | 0.6652 ns | 0.5897 ns | 2.79 | 0.04 | - | NA |
| EnumMap_TryGetValueBatch | TryGetValueBatch | 7.8545 ns | 0.0405 ns | 0.0379 ns | 0.40 | 0.00 | - | NA |
| ReadOnlyEnumMap_TryGetValueBatch | TryGetValueBatch | 8.1151 ns | 0.0558 ns | 0.0495 ns | 0.42 | 0.00 | - | NA |
| Dictionary_TryGetValueHit | TryGetValueHit | 0.7936 ns | 0.0075 ns | 0.0070 ns | 1.00 | 0.01 | - | NA |
| FrozenDictionary_TryGetValueHit | TryGetValueHit | 0.9573 ns | 0.0200 ns | 0.0187 ns | 1.21 | 0.03 | - | NA |
| EnumMap_TryGetValueHit | TryGetValueHit | 0.1804 ns | 0.0122 ns | 0.0102 ns | 0.23 | 0.01 | - | NA |
| ReadOnlyEnumMap_TryGetValueHit | TryGetValueHit | 0.1963 ns | 0.0040 ns | 0.0037 ns | 0.25 | 0.00 | - | NA |
| Dictionary_TryGetValueMiss | TryGetValueMiss | 0.4616 ns | 0.0101 ns | 0.0095 ns | 1.00 | 0.03 | - | NA |
| FrozenDictionary_TryGetValueMiss | TryGetValueMiss | 1.2789 ns | 0.0311 ns | 0.0291 ns | 2.77 | 0.08 | - | NA |
| EnumMap_TryGetValueMiss | TryGetValueMiss | 0.1772 ns | 0.0037 ns | 0.0035 ns | 0.38 | 0.01 | - | NA |
| Dictionary_TryGetValueUndefined | TryGetValueUndefined | 0.6499 ns | 0.0063 ns | 0.0056 ns | 1.00 | 0.01 | - | NA |
| FrozenDictionary_TryGetValueUndefined | TryGetValueUndefined | 0.2195 ns | 0.0193 ns | 0.0180 ns | 0.34 | 0.03 | - | NA |
| EnumMap_TryGetValueUndefined | TryGetValueUndefined | 0.0079 ns | 0.0068 ns | 0.0063 ns | 0.01 | 0.01 | - | NA |

</details>

<details>
<summary><strong>EnumMap — UnboundedSparseEnum</strong></summary>

| Method | Categories | Mean | Error | StdDev | Ratio | RatioSD | Allocated | Alloc Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Dictionary_AddAndRemove | AddAndRemove | 4.1898 ns | 0.0621 ns | 0.0581 ns | 1.00 | 0.02 | - | NA |
| EnumMap_AddAndRemove | AddAndRemove | 0.9731 ns | 0.0128 ns | 0.0107 ns | 0.23 | 0.00 | - | NA |
| Dictionary_Foreach | Foreach | 3.2168 ns | 0.0230 ns | 0.0204 ns | 1.00 | 0.01 | - | NA |
| FrozenDictionary_Foreach | Foreach | 5.5000 ns | 0.0557 ns | 0.0521 ns | 1.71 | 0.02 | - | NA |
| EnumMap_Foreach | Foreach | 2.3059 ns | 0.0270 ns | 0.0252 ns | 0.72 | 0.01 | - | NA |
| Dictionary_IndexerSet | IndexerSet | 1.4575 ns | 0.0033 ns | 0.0031 ns | 1.00 | 0.00 | - | NA |
| EnumMap_IndexerSet | IndexerSet | 0.5239 ns | 0.0120 ns | 0.0113 ns | 0.36 | 0.01 | - | NA |
| Dictionary_KeysForeach | KeysForeach | 4.0995 ns | 0.0092 ns | 0.0086 ns | 1.00 | 0.00 | - | NA |
| FrozenDictionary_KeysForeach | KeysForeach | 1.5985 ns | 0.0367 ns | 0.0343 ns | 0.39 | 0.01 | - | NA |
| EnumMap_KeysForeach | KeysForeach | 2.8465 ns | 0.0271 ns | 0.0253 ns | 0.69 | 0.01 | - | NA |
| Dictionary_TryGetValueBatch | TryGetValueBatch | 20.0348 ns | 0.1393 ns | 0.1303 ns | 1.00 | 0.01 | - | NA |
| FrozenDictionary_TryGetValueBatch | TryGetValueBatch | 61.5284 ns | 0.3023 ns | 0.2828 ns | 3.07 | 0.02 | - | NA |
| EnumMap_TryGetValueBatch | TryGetValueBatch | 12.0127 ns | 0.0335 ns | 0.0280 ns | 0.60 | 0.00 | - | NA |
| ReadOnlyEnumMap_TryGetValueBatch | TryGetValueBatch | 11.8880 ns | 0.0319 ns | 0.0298 ns | 0.59 | 0.00 | - | NA |
| Dictionary_TryGetValueHit | TryGetValueHit | 0.7792 ns | 0.0099 ns | 0.0093 ns | 1.00 | 0.02 | - | NA |
| FrozenDictionary_TryGetValueHit | TryGetValueHit | 0.5921 ns | 0.0106 ns | 0.0100 ns | 0.76 | 0.02 | - | NA |
| EnumMap_TryGetValueHit | TryGetValueHit | 0.1910 ns | 0.0067 ns | 0.0062 ns | 0.25 | 0.01 | - | NA |
| ReadOnlyEnumMap_TryGetValueHit | TryGetValueHit | 0.3701 ns | 0.0045 ns | 0.0042 ns | 0.48 | 0.01 | - | NA |
| Dictionary_TryGetValueMiss | TryGetValueMiss | 0.6565 ns | 0.0104 ns | 0.0098 ns | 1.00 | 0.02 | - | NA |
| FrozenDictionary_TryGetValueMiss | TryGetValueMiss | 1.1022 ns | 0.0254 ns | 0.0225 ns | 1.68 | 0.04 | - | NA |
| EnumMap_TryGetValueMiss | TryGetValueMiss | 0.2075 ns | 0.0135 ns | 0.0126 ns | 0.32 | 0.02 | - | NA |
| Dictionary_TryGetValueUndefined | TryGetValueUndefined | 0.6476 ns | 0.0107 ns | 0.0100 ns | 1.00 | 0.02 | - | NA |
| FrozenDictionary_TryGetValueUndefined | TryGetValueUndefined | 0.1871 ns | 0.0046 ns | 0.0043 ns | 0.29 | 0.01 | - | NA |
| EnumMap_TryGetValueUndefined | TryGetValueUndefined | 0.1871 ns | 0.0036 ns | 0.0032 ns | 0.29 | 0.01 | - | NA |

</details>

### `EnumSet` Raw Tables

<details>
<summary><strong>EnumSet — ContiguousSmallEnum</strong></summary>

| Method | Categories | Mean | Error | StdDev | Ratio | RatioSD | Gen0 | Allocated | Alloc Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| HashSet_AddAndRemove | AddAndRemove | 4.3050 ns | 0.0530 ns | 0.0496 ns | 1.00 | 0.02 | - | - | NA |
| EnumSet_AddAndRemove | AddAndRemove | 0.3628 ns | 0.0039 ns | 0.0035 ns | 0.08 | 0.00 | - | - | NA |
| HashSet_ContainsHit | ContainsHit | 0.5886 ns | 0.0105 ns | 0.0099 ns | 1.00 | 0.02 | - | - | NA |
| EnumSet_ContainsHit | ContainsHit | 0.0121 ns | 0.0048 ns | 0.0045 ns | 0.02 | 0.01 | - | - | NA |
| ReadOnlyEnumSet_ContainsHit | ContainsHit | 0.0095 ns | 0.0041 ns | 0.0036 ns | 0.02 | 0.01 | - | - | NA |
| HashSet_ContainsMiss | ContainsMiss | 0.3799 ns | 0.0037 ns | 0.0033 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_ContainsMiss | ContainsMiss | 0.0113 ns | 0.0030 ns | 0.0027 ns | 0.03 | 0.01 | - | - | NA |
| HashSet_ContainsUndefined | ContainsUndefined | 0.6129 ns | 0.0054 ns | 0.0050 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_ContainsUndefined | ContainsUndefined | 0.0136 ns | 0.0028 ns | 0.0026 ns | 0.02 | 0.00 | - | - | NA |
| HashSet_Foreach | Foreach | 3.1395 ns | 0.0189 ns | 0.0157 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_Foreach | Foreach | 2.0959 ns | 0.0276 ns | 0.0258 ns | 0.67 | 0.01 | - | - | NA |
| HashSet_IntersectWith | IntersectWith | 7.5089 ns | 0.0266 ns | 0.0249 ns | 1.00 | 0.00 | - | - | NA |
| EnumSet_IntersectWith | IntersectWith | 3.1647 ns | 0.0121 ns | 0.0107 ns | 0.42 | 0.00 | - | - | NA |
| HashSet_SetEquals | SetEquals | 13.4275 ns | 0.0214 ns | 0.0179 ns | 1.00 | 0.00 | - | - | NA |
| EnumSet_SetEquals | SetEquals | 0.1709 ns | 0.0015 ns | 0.0014 ns | 0.01 | 0.00 | - | - | NA |
| HashSet_UnionWith | UnionWith | 17.5179 ns | 0.1667 ns | 0.1559 ns | 1.00 | 0.01 | 0.0025 | 40 B | 1.00 |
| EnumSet_UnionWith | UnionWith | 0.5708 ns | 0.0103 ns | 0.0086 ns | 0.03 | 0.00 | - | - | 0.00 |

</details>

<details>
<summary><strong>EnumSet — ContiguousLargeEnum</strong></summary>

| Method | Categories | Mean | Error | StdDev | Ratio | RatioSD | Gen0 | Allocated | Alloc Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| HashSet_AddAndRemove | AddAndRemove | 4.3095 ns | 0.0131 ns | 0.0116 ns | 1.00 | 0.00 | - | - | NA |
| EnumSet_AddAndRemove | AddAndRemove | 0.3584 ns | 0.0038 ns | 0.0036 ns | 0.08 | 0.00 | - | - | NA |
| HashSet_ContainsHit | ContainsHit | 0.5856 ns | 0.0046 ns | 0.0043 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_ContainsHit | ContainsHit | 0.0063 ns | 0.0026 ns | 0.0023 ns | 0.01 | 0.00 | - | - | NA |
| ReadOnlyEnumSet_ContainsHit | ContainsHit | 0.0143 ns | 0.0039 ns | 0.0034 ns | 0.02 | 0.01 | - | - | NA |
| HashSet_ContainsMiss | ContainsMiss | 0.3872 ns | 0.0023 ns | 0.0019 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_ContainsMiss | ContainsMiss | 0.0092 ns | 0.0013 ns | 0.0012 ns | 0.02 | 0.00 | - | - | NA |
| HashSet_ContainsUndefined | ContainsUndefined | 0.6127 ns | 0.0044 ns | 0.0041 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_ContainsUndefined | ContainsUndefined | 0.0118 ns | 0.0026 ns | 0.0023 ns | 0.02 | 0.00 | - | - | NA |
| HashSet_Foreach | Foreach | 34.4132 ns | 0.2046 ns | 0.1914 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_Foreach | Foreach | 33.7415 ns | 0.4638 ns | 0.4338 ns | 0.98 | 0.01 | - | - | NA |
| HashSet_IntersectWith | IntersectWith | 67.9678 ns | 1.3940 ns | 1.3039 ns | 1.00 | 0.03 | - | - | NA |
| EnumSet_IntersectWith | IntersectWith | 4.9823 ns | 0.0221 ns | 0.0206 ns | 0.07 | 0.00 | - | - | NA |
| HashSet_SetEquals | SetEquals | 100.8504 ns | 0.2900 ns | 0.2422 ns | 1.00 | 0.00 | - | - | NA |
| EnumSet_SetEquals | SetEquals | 1.3020 ns | 0.0058 ns | 0.0052 ns | 0.01 | 0.00 | - | - | NA |
| HashSet_UnionWith | UnionWith | 115.8510 ns | 0.3402 ns | 0.3016 ns | 1.00 | 0.00 | 0.0025 | 40 B | 1.00 |
| EnumSet_UnionWith | UnionWith | 1.2261 ns | 0.0054 ns | 0.0051 ns | 0.01 | 0.00 | - | - | 0.00 |

</details>

<details>
<summary><strong>EnumSet — BoundedSparseEnum</strong></summary>

| Method | Categories | Mean | Error | StdDev | Median | Ratio | Gen0 | Allocated | Alloc Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| HashSet_AddAndRemove | AddAndRemove | 4.3718 ns | 0.0207 ns | 0.0184 ns | 4.3680 ns | 1.00 | - | - | NA |
| EnumSet_AddAndRemove | AddAndRemove | 0.3601 ns | 0.0053 ns | 0.0047 ns | 0.3599 ns | 0.08 | - | - | NA |
| HashSet_ContainsHit | ContainsHit | 0.5794 ns | 0.0042 ns | 0.0037 ns | 0.5802 ns | 1.00 | - | - | NA |
| EnumSet_ContainsHit | ContainsHit | 0.0080 ns | 0.0028 ns | 0.0026 ns | 0.0079 ns | 0.01 | - | - | NA |
| ReadOnlyEnumSet_ContainsHit | ContainsHit | 0.0121 ns | 0.0041 ns | 0.0038 ns | 0.0113 ns | 0.02 | - | - | NA |
| HashSet_ContainsMiss | ContainsMiss | 0.3907 ns | 0.0033 ns | 0.0031 ns | 0.3902 ns | 1.000 | - | - | NA |
| EnumSet_ContainsMiss | ContainsMiss | 0.0007 ns | 0.0015 ns | 0.0012 ns | 0.0000 ns | 0.002 | - | - | NA |
| HashSet_ContainsUndefined | ContainsUndefined | 0.6207 ns | 0.0052 ns | 0.0049 ns | 0.6203 ns | 1.00 | - | - | NA |
| EnumSet_ContainsUndefined | ContainsUndefined | 0.0103 ns | 0.0033 ns | 0.0030 ns | 0.0100 ns | 0.02 | - | - | NA |
| HashSet_Foreach | Foreach | 3.0749 ns | 0.0213 ns | 0.0199 ns | 3.0821 ns | 1.00 | - | - | NA |
| EnumSet_Foreach | Foreach | 2.1160 ns | 0.0192 ns | 0.0160 ns | 2.1168 ns | 0.69 | - | - | NA |
| HashSet_IntersectWith | IntersectWith | 7.4807 ns | 0.0269 ns | 0.0251 ns | 7.4824 ns | 1.00 | - | - | NA |
| EnumSet_IntersectWith | IntersectWith | 3.1560 ns | 0.0189 ns | 0.0177 ns | 3.1541 ns | 0.42 | - | - | NA |
| HashSet_SetEquals | SetEquals | 13.3518 ns | 0.0513 ns | 0.0480 ns | 13.3330 ns | 1.00 | - | - | NA |
| EnumSet_SetEquals | SetEquals | 0.1730 ns | 0.0037 ns | 0.0035 ns | 0.1726 ns | 0.01 | - | - | NA |
| HashSet_UnionWith | UnionWith | 17.4101 ns | 0.0958 ns | 0.0896 ns | 17.4428 ns | 1.00 | 0.0025 | 40 B | 1.00 |
| EnumSet_UnionWith | UnionWith | 0.5739 ns | 0.0064 ns | 0.0060 ns | 0.5731 ns | 0.03 | - | - | 0.00 |

</details>

<details>
<summary><strong>EnumSet — UnboundedSparseEnum</strong></summary>

| Method | Categories | Mean | Error | StdDev | Ratio | Gen0 | Allocated | Alloc Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| HashSet_AddAndRemove | AddAndRemove | 4.5433 ns | 0.0206 ns | 0.0192 ns | 1.00 | - | - | NA |
| EnumSet_AddAndRemove | AddAndRemove | 0.4477 ns | 0.0037 ns | 0.0033 ns | 0.10 | - | - | NA |
| HashSet_ContainsHit | ContainsHit | 0.5901 ns | 0.0055 ns | 0.0052 ns | 1.00 | - | - | NA |
| EnumSet_ContainsHit | ContainsHit | 0.1760 ns | 0.0029 ns | 0.0027 ns | 0.30 | - | - | NA |
| ReadOnlyEnumSet_ContainsHit | ContainsHit | 0.1730 ns | 0.0033 ns | 0.0031 ns | 0.29 | - | - | NA |
| HashSet_ContainsMiss | ContainsMiss | 0.5949 ns | 0.0053 ns | 0.0050 ns | 1.00 | - | - | NA |
| EnumSet_ContainsMiss | ContainsMiss | 0.1744 ns | 0.0042 ns | 0.0040 ns | 0.29 | - | - | NA |
| HashSet_ContainsUndefined | ContainsUndefined | 0.5970 ns | 0.0036 ns | 0.0034 ns | 1.000 | - | - | NA |
| EnumSet_ContainsUndefined | ContainsUndefined | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.000 | - | - | NA |
| HashSet_Foreach | Foreach | 3.1063 ns | 0.0108 ns | 0.0101 ns | 1.00 | - | - | NA |
| EnumSet_Foreach | Foreach | 2.9782 ns | 0.0190 ns | 0.0168 ns | 0.96 | - | - | NA |
| HashSet_IntersectWith | IntersectWith | 7.4741 ns | 0.0257 ns | 0.0241 ns | 1.00 | - | - | NA |
| EnumSet_IntersectWith | IntersectWith | 3.5540 ns | 0.0225 ns | 0.0210 ns | 0.48 | - | - | NA |
| HashSet_SetEquals | SetEquals | 13.3289 ns | 0.0397 ns | 0.0371 ns | 1.00 | - | - | NA |
| EnumSet_SetEquals | SetEquals | 0.1959 ns | 0.0036 ns | 0.0034 ns | 0.01 | - | - | NA |
| HashSet_UnionWith | UnionWith | 17.4155 ns | 0.1317 ns | 0.1232 ns | 1.00 | 0.0025 | 40 B | 1.00 |
| EnumSet_UnionWith | UnionWith | 0.9247 ns | 0.0054 ns | 0.0050 ns | 0.05 | - | - | 0.00 |

</details>

### `SmallEnumSet` Raw Tables

<details>
<summary><strong>SmallEnumSet — ContiguousSmallEnum</strong></summary>

| Method | Categories | Mean | Error | StdDev | Ratio | Gen0 | Allocated | Alloc Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| HashSet_AddAndRemove | AddAndRemove | 4.4604 ns | 0.0192 ns | 0.0179 ns | 1.000 | - | - | NA |
| EnumSet_AddAndRemove | AddAndRemove | 0.2003 ns | 0.0032 ns | 0.0030 ns | 0.045 | - | - | NA |
| SmallEnumSet_AddAndRemove | AddAndRemove | 0.0152 ns | 0.0052 ns | 0.0048 ns | 0.003 | - | - | NA |
| HashSet_Complement | Complement | 67.5762 ns | 0.4904 ns | 0.4587 ns | 1.000 | 0.0249 | 392 B | 1.00 |
| EnumSet_Complement | Complement | 3.2043 ns | 0.0426 ns | 0.0399 ns | 0.047 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_Complement | Complement | 0.0069 ns | 0.0057 ns | 0.0051 ns | 0.000 | - | - | 0.00 |
| HashSet_Construct | Construct | 29.2206 ns | 0.1331 ns | 0.1180 ns | 1.00 | 0.0214 | 336 B | 1.00 |
| EnumSet_Of | Construct | 4.4938 ns | 0.0291 ns | 0.0272 ns | 0.15 | 0.0025 | 40 B | 0.12 |
| EnumSet_CollectionExpression | Construct | 4.3715 ns | 0.0293 ns | 0.0274 ns | 0.15 | 0.0025 | 40 B | 0.12 |
| SmallEnumSet_Of | Construct | 1.2107 ns | 0.0112 ns | 0.0099 ns | 0.04 | - | - | 0.00 |
| SmallEnumSet_CollectionExpression | Construct | 1.2041 ns | 0.0140 ns | 0.0131 ns | 0.04 | - | - | 0.00 |
| HashSet_ContainsHit | ContainsHit | 0.5682 ns | 0.0053 ns | 0.0050 ns | 1.000 | - | - | NA |
| EnumSet_ContainsHit | ContainsHit | 0.1761 ns | 0.0028 ns | 0.0025 ns | 0.310 | - | - | NA |
| SmallEnumSet_ContainsHit | ContainsHit | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.000 | - | - | NA |
| HashSet_ContainsMiss | ContainsMiss | 0.3669 ns | 0.0041 ns | 0.0038 ns | 1.000 | - | - | NA |
| EnumSet_ContainsMiss | ContainsMiss | 0.1793 ns | 0.0043 ns | 0.0041 ns | 0.489 | - | - | NA |
| SmallEnumSet_ContainsMiss | ContainsMiss | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.000 | - | - | NA |
| HashSet_ContainsUndefined | ContainsUndefined | 0.6067 ns | 0.0042 ns | 0.0039 ns | 1.000 | - | - | NA |
| EnumSet_ContainsUndefined | ContainsUndefined | 0.1749 ns | 0.0036 ns | 0.0034 ns | 0.288 | - | - | NA |
| SmallEnumSet_ContainsUndefined | ContainsUndefined | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.000 | - | - | NA |
| HashSet_Except | Except | 64.1158 ns | 0.3825 ns | 0.3578 ns | 1.000 | 0.0249 | 392 B | 1.00 |
| EnumSet_Except | Except | 3.7502 ns | 0.0229 ns | 0.0203 ns | 0.058 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_Except | Except | 0.0084 ns | 0.0051 ns | 0.0048 ns | 0.000 | - | - | 0.00 |
| HashSet_Foreach | Foreach | 3.0897 ns | 0.0276 ns | 0.0258 ns | 1.00 | - | - | NA |
| EnumSet_Foreach | Foreach | 2.0995 ns | 0.0087 ns | 0.0082 ns | 0.68 | - | - | NA |
| SmallEnumSet_Foreach | Foreach | 2.7844 ns | 0.0238 ns | 0.0223 ns | 0.90 | - | - | NA |
| HashSet_Intersect | Intersect | 67.7458 ns | 0.5839 ns | 0.5176 ns | 1.000 | 0.0249 | 392 B | 1.00 |
| EnumSet_Intersect | Intersect | 6.3938 ns | 0.0886 ns | 0.0829 ns | 0.094 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_Intersect | Intersect | 0.0091 ns | 0.0043 ns | 0.0038 ns | 0.000 | - | - | 0.00 |
| HashSet_SetEquals | SetEquals | 13.4486 ns | 0.0333 ns | 0.0295 ns | 1.00 | - | - | NA |
| EnumSet_SetEquals | SetEquals | 0.2003 ns | 0.0031 ns | 0.0025 ns | 0.01 | - | - | NA |
| SmallEnumSet_SetEquals | SetEquals | 0.1962 ns | 0.0027 ns | 0.0024 ns | 0.01 | - | - | NA |
| HashSet_SymmetricExcept | SymmetricExcept | 71.8848 ns | 0.5022 ns | 0.4697 ns | 1.000 | 0.0249 | 392 B | 1.00 |
| EnumSet_SymmetricExcept | SymmetricExcept | 5.9838 ns | 0.0482 ns | 0.0451 ns | 0.083 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_SymmetricExcept | SymmetricExcept | 0.0138 ns | 0.0037 ns | 0.0035 ns | 0.000 | - | - | 0.00 |
| HashSet_Union | Union | 71.1895 ns | 0.4903 ns | 0.4586 ns | 1.000 | 0.0275 | 432 B | 1.00 |
| EnumSet_Union | Union | 3.7802 ns | 0.0253 ns | 0.0237 ns | 0.053 | 0.0025 | 40 B | 0.09 |
| SmallEnumSet_Union | Union | 0.0131 ns | 0.0042 ns | 0.0040 ns | 0.000 | - | - | 0.00 |

</details>

<details>
<summary><strong>SmallEnumSet — BoundedSparseEnum</strong></summary>

| Method | Categories | Mean | Error | StdDev | Ratio | RatioSD | Gen0 | Allocated | Alloc Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| HashSet_AddAndRemove | AddAndRemove | 4.3303 ns | 0.0277 ns | 0.0259 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_AddAndRemove | AddAndRemove | 0.3854 ns | 0.0040 ns | 0.0038 ns | 0.09 | 0.00 | - | - | NA |
| SmallEnumSet_AddAndRemove | AddAndRemove | 0.1945 ns | 0.0052 ns | 0.0043 ns | 0.04 | 0.00 | - | - | NA |
| HashSet_Complement | Complement | 65.4960 ns | 0.9206 ns | 0.8611 ns | 1.000 | 0.02 | 0.0249 | 392 B | 1.00 |
| EnumSet_Complement | Complement | 3.0310 ns | 0.0158 ns | 0.0148 ns | 0.046 | 0.00 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_Complement | Complement | 0.0101 ns | 0.0028 ns | 0.0026 ns | 0.000 | 0.00 | - | - | 0.00 |
| HashSet_Construct | Construct | 29.8937 ns | 0.3494 ns | 0.3268 ns | 1.00 | 0.01 | 0.0214 | 336 B | 1.00 |
| EnumSet_Of | Construct | 4.6838 ns | 0.0392 ns | 0.0366 ns | 0.16 | 0.00 | 0.0025 | 40 B | 0.12 |
| EnumSet_CollectionExpression | Construct | 4.7041 ns | 0.0271 ns | 0.0253 ns | 0.16 | 0.00 | 0.0025 | 40 B | 0.12 |
| SmallEnumSet_Of | Construct | 1.7286 ns | 0.0186 ns | 0.0174 ns | 0.06 | 0.00 | - | - | 0.00 |
| SmallEnumSet_CollectionExpression | Construct | 1.7435 ns | 0.0281 ns | 0.0262 ns | 0.06 | 0.00 | - | - | 0.00 |
| HashSet_ContainsHit | ContainsHit | 0.5694 ns | 0.0062 ns | 0.0058 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_ContainsHit | ContainsHit | 0.1765 ns | 0.0043 ns | 0.0041 ns | 0.31 | 0.01 | - | - | NA |
| SmallEnumSet_ContainsHit | ContainsHit | 0.1748 ns | 0.0030 ns | 0.0028 ns | 0.31 | 0.01 | - | - | NA |
| HashSet_ContainsMiss | ContainsMiss | 0.3626 ns | 0.0052 ns | 0.0048 ns | 1.00 | 0.02 | - | - | NA |
| EnumSet_ContainsMiss | ContainsMiss | 0.1744 ns | 0.0038 ns | 0.0036 ns | 0.48 | 0.01 | - | - | NA |
| SmallEnumSet_ContainsMiss | ContainsMiss | 0.1749 ns | 0.0030 ns | 0.0028 ns | 0.48 | 0.01 | - | - | NA |
| HashSet_ContainsUndefined | ContainsUndefined | 0.6005 ns | 0.0061 ns | 0.0054 ns | 1.000 | 0.01 | - | - | NA |
| EnumSet_ContainsUndefined | ContainsUndefined | 0.1777 ns | 0.0039 ns | 0.0037 ns | 0.296 | 0.01 | - | - | NA |
| SmallEnumSet_ContainsUndefined | ContainsUndefined | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.000 | 0.00 | - | - | NA |
| HashSet_Except | Except | 67.3072 ns | 0.7896 ns | 0.7386 ns | 1.000 | 0.02 | 0.0249 | 392 B | 1.00 |
| EnumSet_Except | Except | 3.7700 ns | 0.0475 ns | 0.0421 ns | 0.056 | 0.00 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_Except | Except | 0.0120 ns | 0.0025 ns | 0.0023 ns | 0.000 | 0.00 | - | - | 0.00 |
| HashSet_Foreach | Foreach | 3.2371 ns | 0.0098 ns | 0.0082 ns | 1.00 | 0.00 | - | - | NA |
| EnumSet_Foreach | Foreach | 2.1160 ns | 0.0091 ns | 0.0085 ns | 0.65 | 0.00 | - | - | NA |
| SmallEnumSet_Foreach | Foreach | 2.7999 ns | 0.0204 ns | 0.0170 ns | 0.86 | 0.01 | - | - | NA |
| HashSet_Intersect | Intersect | 70.7178 ns | 1.4668 ns | 1.8551 ns | 1.001 | 0.04 | 0.0249 | 392 B | 1.00 |
| EnumSet_Intersect | Intersect | 7.1263 ns | 0.1894 ns | 0.2462 ns | 0.101 | 0.00 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_Intersect | Intersect | 0.0222 ns | 0.0064 ns | 0.0060 ns | 0.000 | 0.00 | - | - | 0.00 |
| HashSet_SetEquals | SetEquals | 14.0261 ns | 0.1824 ns | 0.1706 ns | 1.00 | 0.02 | - | - | NA |
| EnumSet_SetEquals | SetEquals | 0.2282 ns | 0.0201 ns | 0.0188 ns | 0.02 | 0.00 | - | - | NA |
| SmallEnumSet_SetEquals | SetEquals | 0.1870 ns | 0.0096 ns | 0.0090 ns | 0.01 | 0.00 | - | - | NA |
| HashSet_SymmetricExcept | SymmetricExcept | 74.9109 ns | 1.5274 ns | 2.7929 ns | 1.001 | 0.05 | 0.0249 | 392 B | 1.00 |
| EnumSet_SymmetricExcept | SymmetricExcept | 6.3464 ns | 0.1799 ns | 0.3379 ns | 0.085 | 0.01 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_SymmetricExcept | SymmetricExcept | 0.0155 ns | 0.0088 ns | 0.0082 ns | 0.000 | 0.00 | - | - | 0.00 |
| HashSet_Union | Union | 74.9642 ns | 1.4343 ns | 1.2714 ns | 1.000 | 0.02 | 0.0275 | 432 B | 1.00 |
| EnumSet_Union | Union | 3.9747 ns | 0.1329 ns | 0.1364 ns | 0.053 | 0.00 | 0.0025 | 40 B | 0.09 |
| SmallEnumSet_Union | Union | 0.0221 ns | 0.0076 ns | 0.0071 ns | 0.000 | 0.00 | - | - | 0.00 |

</details>

<details>
<summary><strong>SmallEnumSet — UnboundedSparseEnum</strong></summary>

| Method | Categories | Mean | Error | StdDev | Median | Ratio | RatioSD | Gen0 | Allocated | Alloc Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| HashSet_AddAndRemove | AddAndRemove | 4.5452 ns | 0.0283 ns | 0.0265 ns | 4.5416 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_AddAndRemove | AddAndRemove | 0.5788 ns | 0.0081 ns | 0.0076 ns | 0.5810 ns | 0.13 | 0.00 | - | - | NA |
| SmallEnumSet_AddAndRemove | AddAndRemove | 0.3764 ns | 0.0036 ns | 0.0032 ns | 0.3775 ns | 0.08 | 0.00 | - | - | NA |
| HashSet_Complement | Complement | 71.7492 ns | 1.4931 ns | 2.3681 ns | 71.0139 ns | 1.001 | 0.04 | 0.0249 | 392 B | 1.00 |
| EnumSet_Complement | Complement | 3.5594 ns | 0.0543 ns | 0.0454 ns | 3.5717 ns | 0.050 | 0.00 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_Complement | Complement | 0.0130 ns | 0.0086 ns | 0.0081 ns | 0.0120 ns | 0.000 | 0.00 | - | - | 0.00 |
| HashSet_Construct | Construct | 28.3647 ns | 0.3475 ns | 0.3080 ns | 28.4107 ns | 1.00 | 0.01 | 0.0214 | 336 B | 1.00 |
| EnumSet_Of | Construct | 4.8470 ns | 0.1485 ns | 0.2562 ns | 4.7054 ns | 0.17 | 0.01 | 0.0025 | 40 B | 0.12 |
| EnumSet_CollectionExpression | Construct | 4.6393 ns | 0.0426 ns | 0.0399 ns | 4.6432 ns | 0.16 | 0.00 | 0.0025 | 40 B | 0.12 |
| SmallEnumSet_Of | Construct | 1.8691 ns | 0.0342 ns | 0.0320 ns | 1.8764 ns | 0.07 | 0.00 | - | - | 0.00 |
| SmallEnumSet_CollectionExpression | Construct | 1.8861 ns | 0.0402 ns | 0.0376 ns | 1.9027 ns | 0.07 | 0.00 | - | - | 0.00 |
| HashSet_ContainsHit | ContainsHit | 0.5966 ns | 0.0116 ns | 0.0109 ns | 0.5925 ns | 1.00 | 0.02 | - | - | NA |
| EnumSet_ContainsHit | ContainsHit | 0.3803 ns | 0.0041 ns | 0.0036 ns | 0.3805 ns | 0.64 | 0.01 | - | - | NA |
| SmallEnumSet_ContainsHit | ContainsHit | 0.2039 ns | 0.0039 ns | 0.0037 ns | 0.2036 ns | 0.34 | 0.01 | - | - | NA |
| HashSet_ContainsMiss | ContainsMiss | 0.6192 ns | 0.0123 ns | 0.0115 ns | 0.6183 ns | 1.00 | 0.03 | - | - | NA |
| EnumSet_ContainsMiss | ContainsMiss | 0.3870 ns | 0.0060 ns | 0.0056 ns | 0.3861 ns | 0.63 | 0.01 | - | - | NA |
| SmallEnumSet_ContainsMiss | ContainsMiss | 0.1974 ns | 0.0049 ns | 0.0046 ns | 0.1976 ns | 0.32 | 0.01 | - | - | NA |
| HashSet_ContainsUndefined | ContainsUndefined | 0.6232 ns | 0.0087 ns | 0.0081 ns | 0.6238 ns | 1.00 | 0.02 | - | - | NA |
| EnumSet_ContainsUndefined | ContainsUndefined | 0.2034 ns | 0.0056 ns | 0.0052 ns | 0.2037 ns | 0.33 | 0.01 | - | - | NA |
| SmallEnumSet_ContainsUndefined | ContainsUndefined | 0.2051 ns | 0.0119 ns | 0.0111 ns | 0.2059 ns | 0.33 | 0.02 | - | - | NA |
| HashSet_Except | Except | 65.9943 ns | 0.4268 ns | 0.3992 ns | 65.9524 ns | 1.000 | 0.01 | 0.0249 | 392 B | 1.00 |
| EnumSet_Except | Except | 3.9343 ns | 0.0377 ns | 0.0353 ns | 3.9433 ns | 0.060 | 0.00 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_Except | Except | 0.0022 ns | 0.0024 ns | 0.0022 ns | 0.0026 ns | 0.000 | 0.00 | - | - | 0.00 |
| HashSet_Foreach | Foreach | 3.2388 ns | 0.0177 ns | 0.0165 ns | 3.2380 ns | 1.00 | 0.01 | - | - | NA |
| EnumSet_Foreach | Foreach | 3.0525 ns | 0.0276 ns | 0.0258 ns | 3.0523 ns | 0.94 | 0.01 | - | - | NA |
| SmallEnumSet_Foreach | Foreach | 2.0479 ns | 0.0219 ns | 0.0205 ns | 2.0489 ns | 0.63 | 0.01 | - | - | NA |
| HashSet_Intersect | Intersect | 71.5601 ns | 1.4589 ns | 1.2933 ns | 71.1759 ns | 1.000 | 0.02 | 0.0249 | 392 B | 1.00 |
| EnumSet_Intersect | Intersect | 6.8151 ns | 0.1086 ns | 0.1015 ns | 6.7893 ns | 0.095 | 0.00 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_Intersect | Intersect | 0.0242 ns | 0.0048 ns | 0.0045 ns | 0.0232 ns | 0.000 | 0.00 | - | - | 0.00 |
| HashSet_SetEquals | SetEquals | 13.7774 ns | 0.2016 ns | 0.1885 ns | 13.8279 ns | 1.000 | 0.02 | - | - | NA |
| EnumSet_SetEquals | SetEquals | 0.1940 ns | 0.0064 ns | 0.0057 ns | 0.1939 ns | 0.014 | 0.00 | - | - | NA |
| SmallEnumSet_SetEquals | SetEquals | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.000 | 0.00 | - | - | NA |
| HashSet_SymmetricExcept | SymmetricExcept | 76.3314 ns | 0.4350 ns | 0.3856 ns | 76.3421 ns | 1.000 | 0.01 | 0.0249 | 392 B | 1.00 |
| EnumSet_SymmetricExcept | SymmetricExcept | 6.3570 ns | 0.0695 ns | 0.0650 ns | 6.3445 ns | 0.083 | 0.00 | 0.0025 | 40 B | 0.10 |
| SmallEnumSet_SymmetricExcept | SymmetricExcept | 0.0267 ns | 0.0054 ns | 0.0051 ns | 0.0273 ns | 0.000 | 0.00 | - | - | 0.00 |
| HashSet_Union | Union | 76.7237 ns | 1.5839 ns | 3.3755 ns | 75.5757 ns | 1.002 | 0.06 | 0.0275 | 432 B | 1.00 |
| EnumSet_Union | Union | 4.3579 ns | 0.1399 ns | 0.2982 ns | 4.2924 ns | 0.057 | 0.00 | 0.0025 | 40 B | 0.09 |
| SmallEnumSet_Union | Union | 0.0005 ns | 0.0015 ns | 0.0014 ns | 0.0000 ns | 0.000 | 0.00 | - | - | 0.00 |

</details>
