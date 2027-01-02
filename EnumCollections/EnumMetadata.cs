using System;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace EnumCollections;

internal enum LookupMode
{
    Empty,
    Contiguous,
    SparseTable,
    PerfectHash,
    LinearProbe
}

internal readonly struct HashEntry(ulong key, int bit)
{
    internal readonly ulong Key = key;
    internal readonly int Bit = bit;
}

internal static class EnumMetadata<T> where T : struct, Enum
{
    internal const int MaxSparseTableRange = 512;
    private const ulong FibonacciMultiplier = 0x9E3779B97F4A7C15UL;
    private const ulong ImpossibleSentinelKey = 0x8000_0000_0000_0000UL;
    private const int MaxPerfectHashMultiplierAttempts = 128;

    internal static readonly TypeCode UnderlyingTypeCode = Type.GetTypeCode(typeof(T));
    private static readonly bool HasImpossibleSentinel = UnderlyingTypeCode is not (TypeCode.Int64 or TypeCode.UInt64);
    private static readonly ulong MinValue;
    private static readonly ulong ValueCount;
    private static readonly ulong SparseTableLength;
    private static readonly ulong HashMultiplier;
    private static readonly int HashShift;
    private static readonly int HashMask;

    internal static readonly T[] Values;
    internal static readonly bool IsLarge;
    internal static readonly int BucketCount;
    internal static readonly ulong LastBucketMask;
    internal static readonly LookupMode Mode;
    internal static readonly int[]? SparseTable;
    internal static readonly HashEntry[]? HashTable;

    private static bool IsSigned =>
        UnderlyingTypeCode is TypeCode.SByte or TypeCode.Int16 or TypeCode.Int32 or TypeCode.Int64;

    static EnumMetadata()
    {
        var distinct = Enum.GetValues<T>().Distinct();
        Values = IsSigned
            ? distinct.OrderBy(static v => unchecked((long)ToUInt64(v))).ToArray()
            : distinct.OrderBy(static v => ToUInt64(v)).ToArray();

        ValueCount = (ulong)Values.Length;
        IsLarge = Values.Length > 64;
        BucketCount = (Values.Length + 63) >> 6;

        if (Values.Length == 0)
        {
            LastBucketMask = 0UL;
            Mode = LookupMode.Empty;
            return;
        }

        var rem = Values.Length & 63;
        LastBucketMask = rem == 0 ? ulong.MaxValue : (1UL << rem) - 1;

        var minU64 = ToUInt64(Values[0]);
        var maxU64 = ToUInt64(Values[^1]);
        var span = unchecked(maxU64 - minU64);

        if (span == (ulong)(Values.Length - 1))
        {
            MinValue = minU64;
            Mode = LookupMode.Contiguous;
            return;
        }

        if (span <= MaxSparseTableRange)
        {
            MinValue = minU64;
            var table = new int[(int)span + 1];
            Array.Fill(table, -1);
            for (var i = 0; i < Values.Length; i++)
                table[(int)unchecked(ToUInt64(Values[i]) - minU64)] = i;
            SparseTable = table;
            SparseTableLength = (ulong)table.Length;
            Mode = LookupMode.SparseTable;
            return;
        }

        var keys = new ulong[Values.Length];
        for (var i = 0; i < Values.Length; i++)
            keys[i] = ToUInt64(Values[i]);

        var sentinelKey = HasImpossibleSentinel
            ? ImpossibleSentinelKey
            : FindSentinelKey(keys, unchecked(minU64 - 1));
        var tableSize2x = (int)BitOperations.RoundUpToPowerOf2((uint)Values.Length * 2);

        if (TryBuildPerfectHashTable(keys, sentinelKey, tableSize2x, out var hashTable, out var multiplier, out var shift)
            || TryBuildPerfectHashTable(keys, sentinelKey, tableSize2x * 2, out hashTable, out multiplier, out shift))
        {
            HashTable = hashTable;
            HashMultiplier = multiplier;
            HashShift = shift;
            Mode = LookupMode.PerfectHash;
            return;
        }

        HashTable = BuildLinearProbeTable(keys, sentinelKey, tableSize2x, out shift);
        HashMultiplier = FibonacciMultiplier;
        HashShift = shift;
        HashMask = tableSize2x - 1;
        Mode = LookupMode.LinearProbe;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static T GetValueAt(int bit)
    {
        if (Mode == LookupMode.Contiguous)
        {
            Debug.Assert((uint)bit < ValueCount);
            return FromUInt64(unchecked(MinValue + (ulong)(uint)bit));
        }

        Debug.Assert((uint)bit < (uint)Values.Length);
        return Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(Values), (nint)(uint)bit);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool TryGetBitPosition(T value, out int bitPosition)
    {
        if (Mode == LookupMode.Contiguous)
        {
            var offset = unchecked(ToUInt64(value) - MinValue);
            if (offset < ValueCount)
            {
                bitPosition = (int)offset;
                return true;
            }

            bitPosition = 0;
            return false;
        }

        if (Mode == LookupMode.SparseTable)
        {
            var offset = unchecked(ToUInt64(value) - MinValue);
            if (offset < SparseTableLength)
            {
                Debug.Assert(offset < (ulong)SparseTable!.Length);
                var bit = Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(SparseTable!), (nint)offset);
                if (bit >= 0)
                {
                    bitPosition = bit;
                    return true;
                }
            }

            bitPosition = 0;
            return false;
        }

        if (Mode == LookupMode.PerfectHash)
        {
            var u = ToUInt64(value);
            var idx = (nuint)(unchecked(u * HashMultiplier) >> HashShift);
            ref var entry = ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(HashTable!), idx);
            if (entry.Key == u && (HasImpossibleSentinel || entry.Bit >= 0))
            {
                bitPosition = entry.Bit;
                return true;
            }

            bitPosition = 0;
            return false;
        }

        if (Mode == LookupMode.LinearProbe)
            return TryGetBitPositionLinearProbe(ToUInt64(value), out bitPosition);

        bitPosition = 0;
        return false;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool TryGetBitPositionLinearProbe(ulong u, out int bitPosition)
    {
        var table = HashTable!;
        ref var start = ref MemoryMarshal.GetArrayDataReference(table);
        var mask = (nuint)HashMask;
        var idx = (nuint)(unchecked(u * HashMultiplier) >> HashShift);

        while (true)
        {
            ref var entry = ref Unsafe.Add(ref start, idx);
            if (entry.Bit < 0)
            {
                bitPosition = 0;
                return false;
            }

            if (entry.Key == u)
            {
                bitPosition = entry.Bit;
                return true;
            }

            idx = (idx + 1) & mask;
        }
    }

    private static ulong FindSentinelKey(ReadOnlySpan<ulong> keys, ulong start)
    {
        var candidate = start;
        while (keys.IndexOf(candidate) >= 0)
            candidate = unchecked(candidate - 1);
        return candidate;
    }

    private static bool TryBuildPerfectHashTable(
        ulong[] keys,
        ulong sentinelKey,
        int tableSize,
        out HashEntry[]? table,
        out ulong multiplier,
        out int shift)
    {
        shift = 64 - BitOperations.TrailingZeroCount((uint)tableSize);
        var seen = new int[tableSize];
        var state = FibonacciMultiplier;

        for (var attempt = 0; attempt < MaxPerfectHashMultiplierAttempts; attempt++)
        {
            ulong candidate;
            if (attempt == 0)
            {
                candidate = FibonacciMultiplier;
            }
            else
            {
                state = unchecked(state + FibonacciMultiplier);
                var z = state;
                z = unchecked((z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL);
                z = unchecked((z ^ (z >> 27)) * 0x94D049BB133111EBUL);
                candidate = (z ^ (z >> 31)) | 1UL;
            }

            var stamp = attempt + 1;
            var collision = false;
            for (var i = 0; i < keys.Length; i++)
            {
                var idx = (int)(unchecked(keys[i] * candidate) >> shift);
                if (seen[idx] == stamp)
                {
                    collision = true;
                    break;
                }

                seen[idx] = stamp;
            }

            if (!collision)
            {
                var result = new HashEntry[tableSize];
                Array.Fill(result, new HashEntry(sentinelKey, -1));
                for (var i = 0; i < keys.Length; i++)
                {
                    var idx = (int)(unchecked(keys[i] * candidate) >> shift);
                    result[idx] = new HashEntry(keys[i], i);
                }

                table = result;
                multiplier = candidate;
                return true;
            }
        }

        table = null;
        multiplier = 0;
        shift = 0;
        return false;
    }

    private static HashEntry[] BuildLinearProbeTable(
        ulong[] keys,
        ulong sentinelKey,
        int tableSize,
        out int shift)
    {
        shift = 64 - BitOperations.TrailingZeroCount((uint)tableSize);
        var mask = tableSize - 1;
        var table = new HashEntry[tableSize];
        Array.Fill(table, new HashEntry(sentinelKey, -1));

        for (var i = 0; i < keys.Length; i++)
        {
            var idx = (int)(unchecked(keys[i] * FibonacciMultiplier) >> shift);
            while (table[idx].Bit >= 0)
                idx = (idx + 1) & mask;

            table[idx] = new HashEntry(keys[i], i);
        }

        return table;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static T FromUInt64(ulong value)
    {
        if (UnderlyingTypeCode == TypeCode.Int32)
        {
            var v = unchecked((int)value);
            return Unsafe.As<int, T>(ref v);
        }
        if (UnderlyingTypeCode == TypeCode.Byte)
        {
            var v = unchecked((byte)value);
            return Unsafe.As<byte, T>(ref v);
        }
        if (UnderlyingTypeCode == TypeCode.SByte)
        {
            var v = unchecked((sbyte)value);
            return Unsafe.As<sbyte, T>(ref v);
        }
        if (UnderlyingTypeCode == TypeCode.Int16)
        {
            var v = unchecked((short)value);
            return Unsafe.As<short, T>(ref v);
        }
        if (UnderlyingTypeCode == TypeCode.UInt16)
        {
            var v = unchecked((ushort)value);
            return Unsafe.As<ushort, T>(ref v);
        }
        if (UnderlyingTypeCode == TypeCode.UInt32)
        {
            var v = unchecked((uint)value);
            return Unsafe.As<uint, T>(ref v);
        }
        if (UnderlyingTypeCode == TypeCode.Int64)
        {
            var v = unchecked((long)value);
            return Unsafe.As<long, T>(ref v);
        }
        if (UnderlyingTypeCode == TypeCode.UInt64)
            return Unsafe.As<ulong, T>(ref value);

        throw new NotSupportedException($"Unsupported enum underlying type '{typeof(T).GetEnumUnderlyingType()}'.");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong ToUInt64(T value)
    {
        if (UnderlyingTypeCode == TypeCode.Int32)
            return unchecked((ulong)(long)Unsafe.As<T, int>(ref value));
        if (UnderlyingTypeCode == TypeCode.Byte)
            return Unsafe.As<T, byte>(ref value);
        if (UnderlyingTypeCode == TypeCode.SByte)
            return unchecked((ulong)(long)Unsafe.As<T, sbyte>(ref value));
        if (UnderlyingTypeCode == TypeCode.Int16)
            return unchecked((ulong)(long)Unsafe.As<T, short>(ref value));
        if (UnderlyingTypeCode == TypeCode.UInt16)
            return Unsafe.As<T, ushort>(ref value);
        if (UnderlyingTypeCode == TypeCode.UInt32)
            return Unsafe.As<T, uint>(ref value);
        if (UnderlyingTypeCode == TypeCode.Int64)
            return unchecked((ulong)Unsafe.As<T, long>(ref value));
        if (UnderlyingTypeCode == TypeCode.UInt64)
            return Unsafe.As<T, ulong>(ref value);

        throw new NotSupportedException($"Unsupported enum underlying type '{typeof(T).GetEnumUnderlyingType()}'.");
    }
}

internal static class EnumNameCache<T> where T : struct, Enum
{
    internal static readonly string[] Names = CreateNames();

    private static string[] CreateNames()
    {
        var values = EnumMetadata<T>.Values;
        var names = new string[values.Length];
        for (var i = 0; i < values.Length; i++)
            names[i] = values[i].ToString();
        return names;
    }
}
