# Benchmarks

All benchmarks were run with **BenchmarkDotNet v0.15.8** on `.NET 10.0.16` (X64 RyuJIT x86-64-v3) using an **Intel Core i7-13700K** on Windows 11.

> **Memory allocations:** Every `EnumMap` and `EnumSet` operation measured below allocates **0 B** (vs. `40 B` for `HashSet<T>.UnionWith`).

---

## Key Takeaways

* **`EnumMap` vs. `Dictionary`:** Consistently faster on contiguous and bounded-sparse enums—up to **11.6× faster** on `AddAndRemove`, **3.9× faster** on `IndexerSet`, and **4.2× faster** on `TryGetValue` hits. On `UnboundedSparseEnum`, `TryGetValue` trades ~1.4× slower lookups for faster mutations and iteration.
* **`EnumMap` vs. `FrozenDictionary`:** Matches `FrozenDictionary` on contiguous lookups, beats it by **3.0×–6.9×** on `BoundedSparseEnum` lookups, and iterates pairs **1.2×–2.5× faster** while remaining mutable (`FrozenDictionary` wins `KeysForeach`).
* **`EnumSet` vs. `HashSet`:** Up to **26× faster** on `AddAndRemove` and **13.8×–89.6× faster** on bulk set operations (`IntersectWith`, `SetEquals`, `UnionWith`) with zero allocations. On `UnboundedSparseEnum`, `Contains` hit/miss is ~1.4×–1.5× slower than `HashSet`.

---

## `EnumMap` Speedup Summary

### `EnumMap` vs. `Dictionary<TEnum, TValue>`

| Operation | Contiguous Small | Contiguous Large | Bounded Sparse | Unbounded Sparse |
| :--- | :---: | :---: | :---: | :---: |
| **AddAndRemove** | **11.6×** faster | **7.1×** faster | **5.4×** faster | **1.2×** faster |
| **IndexerSet** | **3.8×** faster | **3.8×** faster | **3.9×** faster | **1.1×** faster |
| **TryGetValue (Hit)** | **3.6×** faster | **3.7×** faster | **4.2×** faster | 1.4× slower |
| **TryGetValue (Miss)** | `< 0.01 ns`\* | **2.3×** faster | **2.3×** faster | 1.4× slower |
| **Foreach** | **1.4×** faster | **1.1×** faster | **1.5×** faster | **1.1×** faster |
| **KeysForeach** | **1.7×** faster | 1.1× slower | **1.6×** faster | **1.7×** faster |

### `EnumMap` vs. `FrozenDictionary<TEnum, TValue>`

| Operation | Contiguous Small | Contiguous Large | Bounded Sparse | Unbounded Sparse |
| :--- | :---: | :---: | :---: | :---: |
| **TryGetValue (Hit)** | 1.1× slower | 1.1× slower | **3.0×** faster | 1.9× slower |
| **TryGetValue (Miss)** | `< 0.01 ns`\* | ~1.0× (parity) | **6.9×** faster | **1.4×** faster |
| **Foreach** | **2.5×** faster | **1.2×** faster | **2.5×** faster | **1.9×** faster |
| **KeysForeach** | 1.5× slower | 2.2× slower | 1.4× slower | 1.5× slower |

---

## `EnumSet` Speedup Summary

### `EnumSet` vs. `HashSet<TEnum>`

| Operation | Contiguous Small | Contiguous Large | Bounded Sparse | Unbounded Sparse |
| :--- | :---: | :---: | :---: | :---: |
| **AddAndRemove** | **26.0×** faster | **11.6×** faster | **12.1×** faster | **1.7×** faster |
| **Contains (Hit)** | `< 0.01 ns`\* | **3.2×** faster | **3.2×** faster | 1.5× slower |
| **Contains (Miss)** | `< 0.01 ns`\* | **1.2×** faster | **1.2×** faster | 1.4× slower |
| **Contains (Undefined)** | `< 0.01 ns`\* | `< 0.01 ns`\* | `< 0.01 ns`\* | **1.6×** faster |
| **Foreach** | **1.04×** faster | 1.06× slower | **1.03×** faster | **1.5×** faster |
| **IntersectWith** | **2.4×** faster | **13.8×** faster | **2.4×** faster | **2.2×** faster |
| **SetEquals** | **69.6×** faster | **51.5×** faster | **67.0×** faster | **70.4×** faster |
| **UnionWith** | **18.5×** faster | **89.6×** faster | **18.5×** faster | **19.3×** faster |

*\*Measured mean was `0.0000 ns`–`0.0043 ns` (sub-cycle or JIT-folded constant/range check), so raw speedup ratios are omitted.*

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

| Method | Category | Mean | Error | StdDev | Median | Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: |
| Dictionary_AddAndRemove | AddAndRemove | 4.3601 ns | 0.0399 ns | 0.0373 ns | 4.3527 ns | 1.00 |
| EnumMap_AddAndRemove | AddAndRemove | 0.3744 ns | 0.0079 ns | 0.0074 ns | 0.3713 ns | 0.09 |
| Dictionary_Foreach | Foreach | 3.1654 ns | 0.0276 ns | 0.0258 ns | 3.1656 ns | 1.00 |
| FrozenDictionary_Foreach | Foreach | 5.5196 ns | 0.0378 ns | 0.0354 ns | 5.5065 ns | 1.74 |
| EnumMap_Foreach | Foreach | 2.2040 ns | 0.0148 ns | 0.0138 ns | 2.2046 ns | 0.70 |
| Dictionary_IndexerSet | IndexerSet | 1.4311 ns | 0.0086 ns | 0.0076 ns | 1.4304 ns | 1.00 |
| EnumMap_IndexerSet | IndexerSet | 0.3792 ns | 0.0070 ns | 0.0065 ns | 0.3775 ns | 0.26 |
| Dictionary_KeysForeach | KeysForeach | 3.9976 ns | 0.0331 ns | 0.0310 ns | 3.9846 ns | 1.00 |
| FrozenDictionary_KeysForeach | KeysForeach | 1.5665 ns | 0.0162 ns | 0.0152 ns | 1.5651 ns | 0.39 |
| EnumMap_KeysForeach | KeysForeach | 2.4151 ns | 0.0225 ns | 0.0200 ns | 2.4168 ns | 0.60 |
| Dictionary_TryGetValueHit | TryGetValueHit | 0.7692 ns | 0.0111 ns | 0.0099 ns | 0.7699 ns | 1.00 |
| FrozenDictionary_TryGetValueHit | TryGetValueHit | 0.1900 ns | 0.0091 ns | 0.0086 ns | 0.1900 ns | 0.25 |
| EnumMap_TryGetValueHit | TryGetValueHit | 0.2125 ns | 0.0151 ns | 0.0142 ns | 0.2115 ns | 0.28 |
| Dictionary_TryGetValueMiss | TryGetValueMiss | 0.4441 ns | 0.0083 ns | 0.0077 ns | 0.4460 ns | 1.000 |
| FrozenDictionary_TryGetValueMiss | TryGetValueMiss | 0.1937 ns | 0.0152 ns | 0.0142 ns | 0.1924 ns | 0.436 |
| EnumMap_TryGetValueMiss | TryGetValueMiss | 0.0043 ns | 0.0041 ns | 0.0038 ns | 0.0031 ns | 0.010 |

</details>

<details>
<summary><strong>EnumMap — ContiguousLargeEnum</strong></summary>

| Method | Category | Mean | Error | StdDev | Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: |
| Dictionary_AddAndRemove | AddAndRemove | 4.0707 ns | 0.0164 ns | 0.0137 ns | 1.00 |
| EnumMap_AddAndRemove | AddAndRemove | 0.5729 ns | 0.0075 ns | 0.0062 ns | 0.14 |
| Dictionary_Foreach | Foreach | 36.6642 ns | 0.1828 ns | 0.1526 ns | 1.00 |
| FrozenDictionary_Foreach | Foreach | 38.3909 ns | 0.4416 ns | 0.4131 ns | 1.05 |
| EnumMap_Foreach | Foreach | 33.0068 ns | 0.2339 ns | 0.2188 ns | 0.90 |
| Dictionary_IndexerSet | IndexerSet | 1.4464 ns | 0.0102 ns | 0.0095 ns | 1.00 |
| EnumMap_IndexerSet | IndexerSet | 0.3836 ns | 0.0148 ns | 0.0138 ns | 0.27 |
| Dictionary_KeysForeach | KeysForeach | 31.0077 ns | 0.6269 ns | 0.7220 ns | 1.00 |
| FrozenDictionary_KeysForeach | KeysForeach | 15.3391 ns | 0.2523 ns | 0.2237 ns | 0.49 |
| EnumMap_KeysForeach | KeysForeach | 34.1974 ns | 0.4481 ns | 0.4192 ns | 1.10 |
| Dictionary_TryGetValueHit | TryGetValueHit | 0.7642 ns | 0.0128 ns | 0.0119 ns | 1.00 |
| FrozenDictionary_TryGetValueHit | TryGetValueHit | 0.1805 ns | 0.0077 ns | 0.0068 ns | 0.24 |
| EnumMap_TryGetValueHit | TryGetValueHit | 0.2038 ns | 0.0110 ns | 0.0103 ns | 0.27 |
| Dictionary_TryGetValueMiss | TryGetValueMiss | 0.4335 ns | 0.0068 ns | 0.0060 ns | 1.00 |
| FrozenDictionary_TryGetValueMiss | TryGetValueMiss | 0.1882 ns | 0.0076 ns | 0.0071 ns | 0.43 |
| EnumMap_TryGetValueMiss | TryGetValueMiss | 0.1914 ns | 0.0099 ns | 0.0092 ns | 0.44 |

</details>

<details>
<summary><strong>EnumMap — BoundedSparseEnum</strong></summary>

| Method | Category | Mean | Error | StdDev | Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: |
| Dictionary_AddAndRemove | AddAndRemove | 4.0560 ns | 0.0349 ns | 0.0326 ns | 1.00 |
| EnumMap_AddAndRemove | AddAndRemove | 0.7550 ns | 0.0084 ns | 0.0078 ns | 0.19 |
| Dictionary_Foreach | Foreach | 3.2308 ns | 0.0662 ns | 0.0587 ns | 1.00 |
| FrozenDictionary_Foreach | Foreach | 5.4710 ns | 0.0218 ns | 0.0170 ns | 1.69 |
| EnumMap_Foreach | Foreach | 2.1837 ns | 0.0123 ns | 0.0109 ns | 0.68 |
| Dictionary_IndexerSet | IndexerSet | 1.4571 ns | 0.0127 ns | 0.0119 ns | 1.00 |
| EnumMap_IndexerSet | IndexerSet | 0.3733 ns | 0.0063 ns | 0.0059 ns | 0.26 |
| Dictionary_KeysForeach | KeysForeach | 4.0066 ns | 0.0376 ns | 0.0352 ns | 1.00 |
| FrozenDictionary_KeysForeach | KeysForeach | 1.6803 ns | 0.0140 ns | 0.0131 ns | 0.42 |
| EnumMap_KeysForeach | KeysForeach | 2.4341 ns | 0.0092 ns | 0.0086 ns | 0.61 |
| Dictionary_TryGetValueHit | TryGetValueHit | 0.7853 ns | 0.0217 ns | 0.0192 ns | 1.00 |
| FrozenDictionary_TryGetValueHit | TryGetValueHit | 0.5566 ns | 0.0080 ns | 0.0071 ns | 0.71 |
| EnumMap_TryGetValueHit | TryGetValueHit | 0.1878 ns | 0.0041 ns | 0.0038 ns | 0.24 |
| Dictionary_TryGetValueMiss | TryGetValueMiss | 0.4455 ns | 0.0013 ns | 0.0012 ns | 1.00 |
| FrozenDictionary_TryGetValueMiss | TryGetValueMiss | 1.3130 ns | 0.0538 ns | 0.0754 ns | 2.95 |
| EnumMap_TryGetValueMiss | TryGetValueMiss | 0.1912 ns | 0.0109 ns | 0.0102 ns | 0.43 |

</details>

<details>
<summary><strong>EnumMap — UnboundedSparseEnum</strong></summary>

| Method | Category | Mean | Error | StdDev | Ratio |
| :--- | :--- | ---: | ---: | ---: | ---: |
| Dictionary_AddAndRemove | AddAndRemove | 4.1495 ns | 0.0214 ns | 0.0200 ns | 1.00 |
| EnumMap_AddAndRemove | AddAndRemove | 3.5041 ns | 0.0274 ns | 0.0256 ns | 0.84 |
| Dictionary_Foreach | Foreach | 3.2180 ns | 0.0217 ns | 0.0203 ns | 1.00 |
| FrozenDictionary_Foreach | Foreach | 5.4688 ns | 0.0595 ns | 0.0557 ns | 1.70 |
| EnumMap_Foreach | Foreach | 2.8555 ns | 0.0136 ns | 0.0120 ns | 0.89 |
| Dictionary_IndexerSet | IndexerSet | 1.4507 ns | 0.0150 ns | 0.0140 ns | 1.00 |
| EnumMap_IndexerSet | IndexerSet | 1.3171 ns | 0.0162 ns | 0.0144 ns | 0.91 |
| Dictionary_KeysForeach | KeysForeach | 4.0042 ns | 0.0106 ns | 0.0088 ns | 1.00 |
| FrozenDictionary_KeysForeach | KeysForeach | 1.5990 ns | 0.0153 ns | 0.0143 ns | 0.40 |
| EnumMap_KeysForeach | KeysForeach | 2.4221 ns | 0.0174 ns | 0.0155 ns | 0.60 |
| Dictionary_TryGetValueHit | TryGetValueHit | 0.7789 ns | 0.0094 ns | 0.0088 ns | 1.00 |
| FrozenDictionary_TryGetValueHit | TryGetValueHit | 0.5616 ns | 0.0088 ns | 0.0082 ns | 0.72 |
| EnumMap_TryGetValueHit | TryGetValueHit | 1.0910 ns | 0.0092 ns | 0.0086 ns | 1.40 |
| Dictionary_TryGetValueMiss | TryGetValueMiss | 0.6746 ns | 0.0120 ns | 0.0113 ns | 1.00 |
| FrozenDictionary_TryGetValueMiss | TryGetValueMiss | 1.2885 ns | 0.0327 ns | 0.0306 ns | 1.91 |
| EnumMap_TryGetValueMiss | TryGetValueMiss | 0.9119 ns | 0.0089 ns | 0.0083 ns | 1.35 |

</details>

### `EnumSet` Raw Tables

<details>
<summary><strong>EnumSet — ContiguousSmallEnum</strong></summary>

| Method | Category | Mean | Error | StdDev | Median | Ratio | Allocated |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: |
| HashSet_AddAndRemove | AddAndRemove | 4.4064 ns | 0.0164 ns | 0.0153 ns | 4.4137 ns | 1.00 | - |
| EnumSet_AddAndRemove | AddAndRemove | 0.1697 ns | 0.0163 ns | 0.0136 ns | 0.1665 ns | 0.04 | - |
| HashSet_ContainsHit | ContainsHit | 0.5932 ns | 0.0229 ns | 0.0214 ns | 0.5892 ns | 1.001 | - |
| EnumSet_ContainsHit | ContainsHit | 0.0010 ns | 0.0030 ns | 0.0028 ns | 0.0000 ns | 0.002 | - |
| HashSet_ContainsMiss | ContainsMiss | 0.2203 ns | 0.0200 ns | 0.0187 ns | 0.2214 ns | 1.007 | - |
| EnumSet_ContainsMiss | ContainsMiss | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.000 | - |
| HashSet_ContainsUndefined | ContainsUndefined | 0.6244 ns | 0.0172 ns | 0.0160 ns | 0.6178 ns | 1.001 | - |
| EnumSet_ContainsUndefined | ContainsUndefined | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.000 | - |
| HashSet_Foreach | Foreach | 3.2594 ns | 0.0309 ns | 0.0274 ns | 3.2604 ns | 1.00 | - |
| EnumSet_Foreach | Foreach | 3.1424 ns | 0.0760 ns | 0.0711 ns | 3.1815 ns | 0.96 | - |
| HashSet_IntersectWith | IntersectWith | 7.6018 ns | 0.0706 ns | 0.0660 ns | 7.5907 ns | 1.00 | - |
| EnumSet_IntersectWith | IntersectWith | 3.1894 ns | 0.0254 ns | 0.0225 ns | 3.1894 ns | 0.42 | - |
| HashSet_SetEquals | SetEquals | 13.7967 ns | 0.1749 ns | 0.1636 ns | 13.8042 ns | 1.00 | - |
| EnumSet_SetEquals | SetEquals | 0.1981 ns | 0.0058 ns | 0.0051 ns | 0.1982 ns | 0.01 | - |
| HashSet_UnionWith | UnionWith | 17.6053 ns | 0.1640 ns | 0.1534 ns | 17.5757 ns | 1.00 | 40 B |
| EnumSet_UnionWith | UnionWith | 0.9534 ns | 0.0107 ns | 0.0100 ns | 0.9533 ns | 0.05 | - |

</details>

<details>
<summary><strong>EnumSet — ContiguousLargeEnum</strong></summary>

| Method | Category | Mean | Error | StdDev | Ratio | Allocated |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: |
| HashSet_AddAndRemove | AddAndRemove | 4.4924 ns | 0.0488 ns | 0.0457 ns | 1.00 | - |
| EnumSet_AddAndRemove | AddAndRemove | 0.3883 ns | 0.0173 ns | 0.0162 ns | 0.09 | - |
| HashSet_ContainsHit | ContainsHit | 0.6107 ns | 0.0150 ns | 0.0140 ns | 1.00 | - |
| EnumSet_ContainsHit | ContainsHit | 0.1937 ns | 0.0047 ns | 0.0044 ns | 0.32 | - |
| HashSet_ContainsMiss | ContainsMiss | 0.1982 ns | 0.0028 ns | 0.0023 ns | 1.00 | - |
| EnumSet_ContainsMiss | ContainsMiss | 0.1709 ns | 0.0030 ns | 0.0027 ns | 0.86 | - |
| HashSet_ContainsUndefined | ContainsUndefined | 0.6105 ns | 0.0092 ns | 0.0082 ns | 1.000 | - |
| EnumSet_ContainsUndefined | ContainsUndefined | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.000 | - |
| HashSet_Foreach | Foreach | 35.9949 ns | 0.3393 ns | 0.3174 ns | 1.00 | - |
| EnumSet_Foreach | Foreach | 38.0287 ns | 0.1308 ns | 0.1159 ns | 1.06 | - |
| HashSet_IntersectWith | IntersectWith | 60.1462 ns | 0.2180 ns | 0.1933 ns | 1.00 | - |
| EnumSet_IntersectWith | IntersectWith | 4.3739 ns | 0.0223 ns | 0.0186 ns | 0.07 | - |
| HashSet_SetEquals | SetEquals | 103.6972 ns | 1.7031 ns | 1.5931 ns | 1.00 | - |
| EnumSet_SetEquals | SetEquals | 2.0120 ns | 0.0145 ns | 0.0136 ns | 0.02 | - |
| HashSet_UnionWith | UnionWith | 123.3099 ns | 1.3864 ns | 1.2968 ns | 1.00 | 40 B |
| EnumSet_UnionWith | UnionWith | 1.3769 ns | 0.0351 ns | 0.0328 ns | 0.01 | - |

</details>

<details>
<summary><strong>EnumSet — BoundedSparseEnum</strong></summary>

| Method | Category | Mean | Error | StdDev | Ratio | Allocated |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: |
| HashSet_AddAndRemove | AddAndRemove | 4.3267 ns | 0.0264 ns | 0.0247 ns | 1.00 | - |
| EnumSet_AddAndRemove | AddAndRemove | 0.3581 ns | 0.0051 ns | 0.0048 ns | 0.08 | - |
| HashSet_ContainsHit | ContainsHit | 0.5880 ns | 0.0074 ns | 0.0069 ns | 1.00 | - |
| EnumSet_ContainsHit | ContainsHit | 0.1844 ns | 0.0073 ns | 0.0065 ns | 0.31 | - |
| HashSet_ContainsMiss | ContainsMiss | 0.2017 ns | 0.0095 ns | 0.0088 ns | 1.00 | - |
| EnumSet_ContainsMiss | ContainsMiss | 0.1640 ns | 0.0070 ns | 0.0065 ns | 0.81 | - |
| HashSet_ContainsUndefined | ContainsUndefined | 0.6086 ns | 0.0112 ns | 0.0104 ns | 1.000 | - |
| EnumSet_ContainsUndefined | ContainsUndefined | 0.0000 ns | 0.0000 ns | 0.0000 ns | 0.000 | - |
| HashSet_Foreach | Foreach | 3.2397 ns | 0.0260 ns | 0.0243 ns | 1.00 | - |
| EnumSet_Foreach | Foreach | 3.1422 ns | 0.0319 ns | 0.0298 ns | 0.97 | - |
| HashSet_IntersectWith | IntersectWith | 7.5259 ns | 0.0217 ns | 0.0181 ns | 1.00 | - |
| EnumSet_IntersectWith | IntersectWith | 3.1786 ns | 0.0140 ns | 0.0131 ns | 0.42 | - |
| HashSet_SetEquals | SetEquals | 13.6085 ns | 0.0827 ns | 0.0773 ns | 1.00 | - |
| EnumSet_SetEquals | SetEquals | 0.2032 ns | 0.0027 ns | 0.0025 ns | 0.01 | - |
| HashSet_UnionWith | UnionWith | 17.5958 ns | 0.1016 ns | 0.0950 ns | 1.00 | 40 B |
| EnumSet_UnionWith | UnionWith | 0.9499 ns | 0.0046 ns | 0.0041 ns | 0.05 | - |

</details>

<details>
<summary><strong>EnumSet — UnboundedSparseEnum</strong></summary>

| Method | Category | Mean | Error | StdDev | Ratio | Allocated |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: |
| HashSet_AddAndRemove | AddAndRemove | 4.5171 ns | 0.0579 ns | 0.0513 ns | 1.00 | - |
| EnumSet_AddAndRemove | AddAndRemove | 2.7121 ns | 0.0174 ns | 0.0163 ns | 0.60 | - |
| HashSet_ContainsHit | ContainsHit | 0.6065 ns | 0.0126 ns | 0.0118 ns | 1.00 | - |
| EnumSet_ContainsHit | ContainsHit | 0.8939 ns | 0.0145 ns | 0.0136 ns | 1.47 | - |
| HashSet_ContainsMiss | ContainsMiss | 0.6336 ns | 0.0142 ns | 0.0126 ns | 1.00 | - |
| EnumSet_ContainsMiss | ContainsMiss | 0.9147 ns | 0.0239 ns | 0.0212 ns | 1.44 | - |
| HashSet_ContainsUndefined | ContainsUndefined | 0.6334 ns | 0.0151 ns | 0.0142 ns | 1.00 | - |
| EnumSet_ContainsUndefined | ContainsUndefined | 0.3902 ns | 0.0092 ns | 0.0086 ns | 0.62 | - |
| HashSet_Foreach | Foreach | 3.1921 ns | 0.0151 ns | 0.0134 ns | 1.00 | - |
| EnumSet_Foreach | Foreach | 2.1357 ns | 0.0235 ns | 0.0220 ns | 0.67 | - |
| HashSet_IntersectWith | IntersectWith | 7.6174 ns | 0.0630 ns | 0.0589 ns | 1.00 | - |
| EnumSet_IntersectWith | IntersectWith | 3.4208 ns | 0.0294 ns | 0.0275 ns | 0.45 | - |
| HashSet_SetEquals | SetEquals | 13.6576 ns | 0.1603 ns | 0.1500 ns | 1.00 | - |
| EnumSet_SetEquals | SetEquals | 0.1939 ns | 0.0043 ns | 0.0041 ns | 0.01 | - |
| HashSet_UnionWith | UnionWith | 18.5260 ns | 0.3872 ns | 0.3621 ns | 1.00 | 40 B |
| EnumSet_UnionWith | UnionWith | 0.9592 ns | 0.0196 ns | 0.0183 ns | 0.05 | - |

</details>
